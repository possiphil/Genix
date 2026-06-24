using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Placement;

namespace Genix.Editor.Generation
{
    internal static class GenerationEngine
    {

        private static GenerationOutcome BuildRandomPlan(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets,
            PlacementTarget usableTargets,
            GeneratedObjectNamer namer,
            IDiagnosticsSink diagnostics)
        {
            CandidatePool candidates = PlacementSolver.CreateCandidatePool(context, diagnostics, usableTargets);

            for (int i = 0; i < context.Count; i++)
            {
                if (TryPlanAsset(context, assets, candidates, namer, diagnostics))
                    continue;

                string reason = "No remaining sampled position fits any valid asset.";
                return context.BestEffort && context.Plan.Count > 0
                    ? GenerationOutcome.Partial(
                        context.Plan.Count,
                        $"Best Effort planned {context.Plan.Count} of {context.Count} requested objects. {reason}")
                    : GenerationOutcome.Failed(context.Plan.Count, reason);
            }

            return GenerationOutcome.Completed(context.Plan.Count);
        }

        private static bool TryPlanAsset(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets,
            CandidatePool candidates,
            GeneratedObjectNamer namer,
            IDiagnosticsSink diagnostics)
        {
            bool found = PlacementSolver.TryGetValidCandidateForAnyAsset(
                context,
                assets,
                candidates,
                namer.Next,
                out AssetDefinition asset,
                out PlacementCandidate candidate,
                out string objectName,
                diagnostics);

            if (found)
                context.Plan.Add(asset, candidate, objectName);

            return found;
        }
    }

    internal readonly struct GenerationOutcome
    {
        public bool ShouldApply { get; }
        public bool IsComplete { get; }
        public int PlacedCount { get; }
        public string Message { get; }

        private GenerationOutcome(bool shouldApply, bool isComplete, int placedCount, string message)
        {
            ShouldApply = shouldApply;
            IsComplete = isComplete;
            PlacedCount = placedCount;
            Message = message;
        }

        public static GenerationOutcome Completed(int count) =>
            new(true, true, count, string.Empty);

        public static GenerationOutcome Partial(int count, string message) =>
            new(true, false, count, message);

        public static GenerationOutcome Failed(string message) =>
            Failed(0, message);

        public static GenerationOutcome Failed(int count, string message) =>
            new(false, false, count, message);
    }
}
