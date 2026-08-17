using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Editor.Generation;
using Genix.Editor.Genix.Editor.Assets;
using Genix.Layouts;
using Genix.Placement;
using Genix.Semantics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Evaluation
{
    /// <summary>Evaluates generated production metadata without changing generation decisions.</summary>
    internal static class GenerationResultEvaluator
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

        private static GenerationEvaluationCheckRecord EvaluateCompletion(
            GenerationEvaluationScenario scenario,
            GenerationRequest request,
            GenerationDiagnostics diagnostics,
            int generatedCount)
        {
            int placed = diagnostics?.PlacedObjectCount ?? generatedCount;
            float ratio = request.ObjectCount > 0 ? placed / (float)request.ObjectCount : 0f;
            bool passed = ratio + 0.0001f >= scenario.MinimumCompletionRatio &&
                          ratio - 0.0001f <= scenario.MaximumCompletionRatio;
            return Record(
                "Completion",
                passed,
                passed ? 0 : 1,
                $"Placed {placed} of {request.ObjectCount} ({ratio:P1}); accepted interval " +
                $"{scenario.MinimumCompletionRatio:P0}-{scenario.MaximumCompletionRatio:P0}.");
        }

        private static GenerationEvaluationCheckRecord EvaluateMetadata(IReadOnlyList<GeneratedEntry> entries)
        {
            int violations = entries.Count(entry => !entry.Metadata || !entry.Asset || !entry.Asset.Prefab);
            return Record(
                "Generated Metadata",
                violations == 0,
                violations,
                violations == 0
                    ? $"All {entries.Count} generated roots retain asset and placement metadata."
                    : $"{violations} generated roots have incomplete metadata or asset references.");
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

        private static void AddDetail(ICollection<string> details, string detail)
        {
            if (details.Count < 8)
                details.Add(detail);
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
