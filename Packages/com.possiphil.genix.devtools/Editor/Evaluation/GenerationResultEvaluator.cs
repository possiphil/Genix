using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Editor.Generation;
using Genix.Editor.Assets;
using Genix.Layouts;
using Genix.Placement;
using Genix.Semantics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Evaluation
{
    /// <summary>Evaluates generated production metadata without changing generation decisions.</summary>
    internal static partial class GenerationResultEvaluator
    {
        private const float BoundsTolerance = 0.002f;
        private const float FacingTolerance = 1f;

        private sealed class GeneratedEntry
        {
            public Transform Root { get; set; }
            public GeneratedObjectMetadata Metadata { get; set; }
            public AssetDefinition Asset => Metadata ? Metadata.AssetDefinition : null;
            public PlacementSurfaceDescriptor Support => Metadata ? Metadata.SupportSurface : null;
            public OrientedBounds Bounds { get; set; }
            public OrientedBounds ContainmentBounds { get; set; }
            public Quaternion PlacementRotation { get; set; }
        }

        public static List<GenerationEvaluationCheckRecord> Evaluate(
            GenerationEvaluationScenario scenario,
            GenerationRequest request,
            GenerationDiagnostics diagnostics)
        {
            List<GenerationEvaluationCheckRecord> records = new();
            List<GeneratedEntry> entries = CollectEntries(request.AreaSource);
            EvaluationCheckSet enabled = scenario.Checks;

            AddIfEnabled(records, enabled, EvaluationCheckSet.Completion,
                EvaluateCompletion(scenario, request, diagnostics, entries.Count));
            AddIfEnabled(records, enabled, EvaluationCheckSet.Metadata,
                EvaluateMetadata(entries));

            if (!TryCreateContext(
                    request,
                    entries,
                    out GenerationContext context,
                    out List<AssetDefinition> resolvedAssets,
                    out string contextError))
            {
                AddUnavailable(records, enabled, EvaluationCheckSet.SpatialSourceIntegrity,
                    "Spatial Source Integrity", contextError);
                AddUnavailable(records, enabled, EvaluationCheckSet.TargetContainment, "Target Containment", contextError);
                AddUnavailable(records, enabled, EvaluationCheckSet.AssetRelations, "Asset Relations", contextError);
                AddUnavailable(records, enabled, EvaluationCheckSet.ExclusionRegions, "Exclusion Regions", contextError);
            }
            else
            {
                AddIfEnabled(records, enabled, EvaluationCheckSet.SpatialSourceIntegrity,
                    EvaluateSpatialSource(request.AreaSource));
                AddIfEnabled(records, enabled, EvaluationCheckSet.TargetContainment,
                    EvaluateContainment(context.Area, entries));
                AddIfEnabled(records, enabled, EvaluationCheckSet.AssetRelations,
                    EvaluateRelations(context, resolvedAssets, entries));
                AddIfEnabled(records, enabled, EvaluationCheckSet.ExclusionRegions,
                    EvaluateExclusions(context.Area, entries));
            }

            AddIfEnabled(records, enabled, EvaluationCheckSet.NonOverlap,
                EvaluateGeneratedOverlap(entries));
            AddIfEnabled(records, enabled, EvaluationCheckSet.SupportSemantics,
                EvaluateSupportSemantics(entries));
            AddIfEnabled(records, enabled, EvaluationCheckSet.PlacementLimits,
                EvaluateLimits(request.AssetPool, entries));
            AddIfEnabled(records, enabled, EvaluationCheckSet.SamplingSpacing,
                EvaluateSamplingSpacing(request, diagnostics));

            if (context != null)
            {
                AddIfEnabled(records, enabled, EvaluationCheckSet.RelativePlacement,
                    EvaluateRelativePlacement(context, entries));
            }
            else
            {
                AddUnavailable(records, enabled, EvaluationCheckSet.RelativePlacement,
                    "Relative Placement", contextError);
            }

            return records;
        }


        private static GenerationEvaluationCheckRecord EvaluateSupportSemantics(
            IReadOnlyList<GeneratedEntry> entries)
        {
            int violations = 0;

            foreach (GeneratedEntry entry in entries)
            {
                if (!entry.Asset || entry.Asset.PlacementType == PlacementType.InsideSpace)
                    continue;

                PlacementSurfaceDescriptor support = entry.Support;
                if (support && !support.AcceptsAsset(entry.Asset))
                {
                    violations++;
                    continue;
                }

                if (entry.Asset.ForbiddenSupportAnyCategories.Count > 0 ||
                    entry.Asset.RequiredSupportNoneCategories.Count > 0)
                {
                    violations++;
                    continue;
                }

                if (entry.Asset.ForbiddenSupportTags.Any(tag => support && support.HasTag(tag)))
                {
                    violations++;
                    continue;
                }

                if (!PlacementSupportRules.MatchesRequiredSupportTags(entry.Asset, support))
                    violations++;
            }

            return Record(
                "Support Semantics",
                violations == 0,
                violations,
                violations == 0
                    ? "Every generated object uses a compatible semantic support."
                    : $"{violations} generated objects use an incompatible or missing semantic support.");
        }

        private static GenerationEvaluationCheckRecord EvaluateSpatialSource(IAreaSource areaSource)
        {
            if (areaSource is not IAreaSourceEvaluationStatus status)
                return Unavailable("Spatial Source Integrity", "The selected area provider does not expose source integrity.");

            return Record(
                "Spatial Source Integrity",
                status.UsedAuthoritativeSpatialData,
                status.UsedAuthoritativeSpatialData ? 0 : 1,
                status.SpatialDataStatusMessage);
        }

        private static GenerationEvaluationCheckRecord EvaluateExclusions(
            PlacementArea area,
            IReadOnlyList<GeneratedEntry> entries)
        {
            IReadOnlyList<PlacementExclusionRegion> regions = PlacementExclusionRegion.Collect(area.WorldBounds);
            int violations = entries.Count(entry => entry.Asset && regions.Any(region =>
                region.Intersects(entry.Bounds, entry.Asset.PlacementType, entry.Asset) ||
                entry.Asset.ReserveClearance && region.Intersects(
                    entry.Asset.CreateClearanceBounds(entry.Root.position, entry.Root.rotation),
                    entry.Asset.PlacementType,
                    entry.Asset)));
            return Record(
                "Exclusion Regions",
                violations == 0,
                violations,
                regions.Count == 0
                    ? "No active exclusion region intersects this target."
                    : violations == 0
                        ? $"All generated object and clearance volumes remain outside {regions.Count} active exclusion regions."
                        : $"{violations} generated object or clearance volumes intersect an active exclusion region.");
        }

        private static GenerationEvaluationCheckRecord EvaluateLimits(
            AssetPool pool,
            IReadOnlyList<GeneratedEntry> entries)
        {
            int violations = 0;
            Dictionary<AssetDefinition, int> counts = entries
                .Where(entry => entry.Asset)
                .GroupBy(entry => entry.Asset)
                .ToDictionary(group => group.Key, group => group.Count());

            foreach ((AssetDefinition asset, int count) in counts)
            {
                if (asset.LimitPlacements && count > asset.MaxPlacements)
                    violations++;
            }

            if (pool)
            {
                foreach (AssetPoolTagLimit limit in pool.TagPlacementLimits.Where(limit => limit?.IsConfigured == true))
                {
                    int count = entries.Count(entry => entry.Asset && limit.Matches(entry.Asset));
                    if (count < limit.MinPlacements || count > limit.MaxPlacements)
                        violations++;
                }
            }

            foreach (IGrouping<PlacementSurfaceDescriptor, GeneratedEntry> group in entries
                         .Where(entry => entry.Support)
                         .GroupBy(entry => entry.Support))
            {
                PlacementSurfaceDescriptor support = group.Key;
                if (support.LimitCapacity && group.Count() > support.MaxCapacity)
                    violations++;

                foreach (PlacementSurfaceCapacityRule rule in support.AssetCapacityRules.Where(rule => rule?.IsConfigured == true))
                {
                    if (group.Count(entry => rule.Matches(entry.Asset)) > rule.MaxCapacity)
                        violations++;
                }
            }

            return Record(
                "Placement Limits",
                violations == 0,
                violations,
                violations == 0
                    ? "Asset, tag-group, and support-surface limits are satisfied."
                    : $"{violations} asset, tag-group, or support-surface limits are violated.");
        }
        private static bool TryCreateContext(
            GenerationRequest request,
            IReadOnlyCollection<GeneratedEntry> entries,
            out GenerationContext context,
            out List<AssetDefinition> assets,
            out string error)
        {
            context = null;
            assets = null;
            error = string.Empty;

            if (!GenerationAssetFilter.TryResolve(
                    request,
                    AssetCatalogService.GetOrCreate(),
                    out assets,
                    out error))
            {
                return false;
            }

            try
            {
                Transform parent = entries.FirstOrDefault()?.Root?.parent;
                context = GenerationContextFactory.Create(request, parent, assets);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static List<GeneratedEntry> CollectEntries(IAreaSource areaSource)
        {
            List<GeneratedEntry> entries = new();
            if (!GeneratedHierarchy.TryGet(areaSource, out Transform parent))
                return entries;

            foreach (Transform child in parent)
            {
                GeneratedObjectMetadata metadata = child ? child.GetComponent<GeneratedObjectMetadata>() : null;
                AssetDefinition asset = metadata ? metadata.AssetDefinition : null;
                Quaternion placementRotation = asset
                    ? asset.RemovePrefabRotationOffset(child.rotation)
                    : child.rotation;
                OrientedBounds bounds = asset
                    ? new OrientedBounds(
                        child.position + placementRotation * asset.BoundsCenterOffset,
                        asset.BoundsSize,
                        placementRotation)
                    : new OrientedBounds(child.position, Vector3.one * 0.01f, placementRotation);
                OrientedBounds containmentBounds = asset
                    ? RemoveSurfaceSink(bounds, placementRotation, metadata.PlacementTarget, asset.SurfaceSinkOffset)
                    : bounds;
                entries.Add(new GeneratedEntry
                {
                    Root = child,
                    Metadata = metadata,
                    Bounds = bounds,
                    ContainmentBounds = containmentBounds,
                    PlacementRotation = placementRotation
                });
            }

            return entries;
        }

        private static void AddIfEnabled(
            ICollection<GenerationEvaluationCheckRecord> records,
            EvaluationCheckSet enabled,
            EvaluationCheckSet flag,
            GenerationEvaluationCheckRecord record)
        {
            if ((enabled & flag) != 0)
                records.Add(record);
        }

        private static void AddUnavailable(
            ICollection<GenerationEvaluationCheckRecord> records,
            EvaluationCheckSet enabled,
            EvaluationCheckSet flag,
            string name,
            string reason)
        {
            if ((enabled & flag) != 0)
                records.Add(Unavailable(name, reason));
        }

        private static GenerationEvaluationCheckRecord Record(
            string name,
            bool passed,
            int violations,
            string message) => new()
        {
            name = name,
            status = passed ? EvaluationCheckStatus.Passed : EvaluationCheckStatus.Failed,
            violations = Mathf.Max(0, violations),
            message = message ?? string.Empty
        };

        private static GenerationEvaluationCheckRecord Unavailable(string name, string reason) => new()
        {
            name = name,
            status = EvaluationCheckStatus.NotApplicable,
            message = reason ?? string.Empty
        };
    }
}
