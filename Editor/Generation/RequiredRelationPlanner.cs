using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Extensions;
using Genix.Placement;
using Genix.Profiling;

namespace Genix.Editor.Generation
{
    /// <summary>Plans mandatory per-anchor dependents as complete, budgeted local compositions.</summary>
    internal sealed class RequiredRelationPlanner
    {
        private const int MaximumRequiredBranchAttempts = 32;

        private readonly GenerationContext _context;
        private readonly IReadOnlyList<AssetDefinition> _assets;
        private readonly Dictionary<AssetDefinition, List<AssetDefinition>> _dependentsByAnchor = new();
        private readonly Dictionary<AssetDefinition, int> _closureCosts = new();
        private readonly HashSet<AssetDefinition> _cyclicAssets = new();
        private readonly Dictionary<LocalPoolKey, CandidatePool> _localCandidatePools = new();
        private readonly List<string> _failures = new();
        private string _lastRollbackFailure = string.Empty;
        private string _lastRequiredFailureDetail = string.Empty;

        public bool HasFailures => _failures.Count > 0;
        public string FailureSummary => _failures.Count == 0
            ? string.Empty
            : $" Required relations not completed: {string.Join("; ", _failures.Distinct())}.";
        public string LastRollbackSummary => string.IsNullOrEmpty(_lastRollbackFailure)
            ? string.Empty
            : $" Required composition rolled back: {_lastRollbackFailure}.";

        public RequiredRelationPlanner(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets)
        {
            _context = context;
            _assets = assets != null
                ? assets.Where(asset => asset && asset.Prefab).Distinct().ToList()
                : Array.Empty<AssetDefinition>();
            BuildGraph();
        }

        public bool CanStart(AssetDefinition asset, int remainingSlots) =>
            asset && !_cyclicAssets.Contains(asset) && GetClosureCost(asset) <= remainingSlots;

        private bool TryPlanRequiredAsset(
            AssetDefinition asset,
            RelativeAnchor anchor,
            Func<PlacementType, CandidatePool> getPool,
            GeneratedObjectNamer namer,
            IDiagnosticsSink diagnostics,
            IGenerationProfiler profiler,
            out PlannedObject plannedObject)
        {
            plannedObject = default;
            CandidatePool pool = getPool?.Invoke(asset.PlacementType);
            Dictionary<RejectionReason, int> rejectionCheckpoint = CaptureRejectionCounts(diagnostics);

            object previousRequiredAnchor = _context.RequiredAssetRelationAnchorIdentity;
            _context.RequiredAssetRelationAnchorIdentity = anchor.Identity;
            try
            {
                string objectName = namer.Next(asset);
                PlacementCandidate candidate = default;
                CandidatePool localPool = GetLocalPool(asset, anchor, diagnostics, profiler);
                bool found = localPool.Count > 0 && PlacementSolver.TryGetValidCandidate(
                    _context,
                    asset,
                    localPool,
                    out candidate,
                    diagnostics,
                    objectName,
                    profiler);
                if (!found)
                {
                    found = pool != null && pool.Count > 0 && PlacementSolver.TryGetValidCandidate(
                        _context,
                        asset,
                        pool,
                        out candidate,
                        diagnostics,
                        objectName,
                        profiler,
                        seed => RelativeAnchorProvider.IsPotentialSeedForAnchor(_context, seed, asset, anchor));
                }

                if (!found)
                {
                    _lastRequiredFailureDetail = FormatRejectionDelta(diagnostics, rejectionCheckpoint);
                    return false;
                }

                _lastRequiredFailureDetail = string.Empty;
                _context.Plan.Add(asset, candidate, objectName, anchor.Identity);
                plannedObject = _context.Plan.Objects[_context.Plan.Count - 1];
                return true;
            }
            finally
            {
                _context.RequiredAssetRelationAnchorIdentity = previousRequiredAnchor;
            }
        }

        private CandidatePool GetLocalPool(
            AssetDefinition asset,
            RelativeAnchor anchor,
            IDiagnosticsSink diagnostics,
            IGenerationProfiler profiler)
        {
            LocalPoolKey key = new(asset, anchor.Identity);
            if (_localCandidatePools.TryGetValue(key, out CandidatePool pool))
                return pool;

            List<CandidateSeed> seeds = RequiredRelationCandidateFactory.Create(
                _context,
                asset,
                anchor,
                profiler);
            diagnostics.RecordCandidatePool(seeds.Count, seeds);
            pool = new CandidatePool(seeds);
            _localCandidatePools[key] = pool;
            return pool;
        }

        private void BuildGraph()
        {
            foreach (AssetDefinition anchor in _assets)
            {
                List<AssetDefinition> dependents = _assets
                    .Where(dependent => IsMandatoryGeneratedDependent(dependent, anchor))
                    .OrderBy(dependent => dependent.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (dependents.Count > 0)
                    _dependentsByAnchor[anchor] = dependents;
            }

            foreach (AssetDefinition asset in _assets)
                ComputeClosureCost(asset, new HashSet<AssetDefinition>());
        }

        private bool IsMandatoryGeneratedDependent(AssetDefinition dependent, AssetDefinition anchor)
        {
            AssetRelativePlacementRule rule = dependent.AssetRelativePlacement;
            return rule?.IsConfigured == true &&
                   rule.HasMinimumPerAnchor &&
                   rule.Source is AssetRelativeAnchorSource.Any or AssetRelativeAnchorSource.GeneratedObjects &&
                   rule.Matches(anchor, anchor.SemanticTags);
        }

        private int GetClosureCost(AssetDefinition asset) =>
            _closureCosts.TryGetValue(asset, out int cost) ? cost : int.MaxValue;

        private int ComputeClosureCost(AssetDefinition asset, HashSet<AssetDefinition> ancestry)
        {
            if (_closureCosts.TryGetValue(asset, out int cached))
                return cached;
            if (!ancestry.Add(asset))
            {
                foreach (AssetDefinition cyclic in ancestry)
                    _cyclicAssets.Add(cyclic);
                return int.MaxValue;
            }

            long cost = 1;
            if (_dependentsByAnchor.TryGetValue(asset, out List<AssetDefinition> dependents))
            {
                foreach (AssetDefinition dependent in dependents)
                {
                    int dependentCost = ComputeClosureCost(dependent, ancestry);
                    if (dependentCost == int.MaxValue)
                    {
                        cost = int.MaxValue;
                        break;
                    }

                    cost += (long)dependent.AssetRelativePlacement.MinimumPerAnchor * dependentCost;
                    if (cost >= int.MaxValue)
                    {
                        cost = int.MaxValue;
                        break;
                    }
                }
            }

            ancestry.Remove(asset);
            int resolved = (int)cost;
            _closureCosts[asset] = resolved;
            return resolved;
        }

        private static bool IsEligibleGroupMember(
            AssetDefinition asset,
            AssetPoolAnchorGroupLimit group,
            RelativeAnchor anchor)
        {
            if (!group.MatchesMember(asset))
                return false;

            AssetRelativePlacementRule relation = asset.AssetRelativePlacement;
            return relation?.IsConfigured == true && anchor.Matches(relation);
        }

        private void AddFailure(AssetDefinition dependent, RelativeAnchor anchor, int missing)
        {
            string detail = string.IsNullOrEmpty(_lastRequiredFailureDetail)
                ? string.Empty
                : $" ({_lastRequiredFailureDetail})";
            _failures.Add($"{dependent.AssetName} {Math.Max(1, missing)} missing at {anchor.Name}{detail}");
        }

        private static Dictionary<RejectionReason, int> CaptureRejectionCounts(IDiagnosticsSink diagnostics) =>
            diagnostics is DiagnosticsRecorder recorder
                ? recorder.Diagnostics.CandidateRejectionCounts.ToDictionary(entry => entry.Key, entry => entry.Value)
                : null;

        private static string FormatRejectionDelta(
            IDiagnosticsSink diagnostics,
            IReadOnlyDictionary<RejectionReason, int> checkpoint)
        {
            if (checkpoint == null || diagnostics is not DiagnosticsRecorder recorder)
                return string.Empty;

            KeyValuePair<RejectionReason, int> top = recorder.Diagnostics.CandidateRejectionCounts
                .Select(entry => new KeyValuePair<RejectionReason, int>(
                    entry.Key,
                    entry.Value - (checkpoint.TryGetValue(entry.Key, out int previous) ? previous : 0)))
                .Where(entry => entry.Value > 0)
                .OrderByDescending(entry => entry.Value)
                .FirstOrDefault();
            return top.Value > 0 ? $"{top.Key.ToDisplayName()}: {top.Value}" : string.Empty;
        }

        private void AddGroupFailure(
            AssetPoolAnchorGroupLimit group,
            RelativeAnchor anchor,
            int missing)
        {
            string tagName = group.MemberTag ? group.MemberTag.DisplayName : "asset group";
            _failures.Add($"{tagName} group {Math.Max(1, missing)} missing at {anchor.Name}");
        }

        private readonly struct LocalPoolKey : IEquatable<LocalPoolKey>
        {
            private readonly AssetDefinition _asset;
            private readonly object _anchorIdentity;

            public LocalPoolKey(AssetDefinition asset, object anchorIdentity)
            {
                _asset = asset;
                _anchorIdentity = anchorIdentity;
            }

            public bool Equals(LocalPoolKey other) =>
                _asset == other._asset && Equals(_anchorIdentity, other._anchorIdentity);

            public override bool Equals(object obj) => obj is LocalPoolKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((_asset ? _asset.GetHashCode() : 0) * 397) ^
                           (_anchorIdentity?.GetHashCode() ?? 0);
                }
            }
        }
    }
}
