using System;
using System.Collections.Generic;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Profiling;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Genix.Placement
{
    public static class PlacementSolver
    {
        public static void ClearCandidateCache()
        {
            CandidateSeedCache.Clear();
        }

        public static void ClearSceneObjectCache()
        {
            SceneObjectIndex.ClearCache();
        }

        public static CandidatePool CreateCandidatePool(
            GenerationContext context,
            IDiagnosticsSink diagnostics = null,
            PlacementTarget? targets = null,
            IGenerationProfiler profiler = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            profiler ??= NullGenerationProfiler.Instance;
            return CandidateSeedFactory.CreatePool(context, diagnostics, targets, profiler);
        }

        public static Dictionary<PlacementType, CandidatePool> CreateCandidatePoolsByPlacementType(
            GenerationContext context,
            IDiagnosticsSink diagnostics = null,
            PlacementTarget? targets = null,
            IGenerationProfiler profiler = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            profiler ??= NullGenerationProfiler.Instance;
            return CandidateSeedFactory.CreatePoolsByPlacementType(context, diagnostics, targets, profiler);
        }

        public static bool TryGetValidCandidate(
            GenerationContext context,
            AssetDefinition asset,
            CandidatePool candidates,
            out PlacementCandidate candidate,
            IDiagnosticsSink diagnostics = null,
            string generatedObjectName = "",
            IGenerationProfiler profiler = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            profiler ??= NullGenerationProfiler.Instance;

            while (true)
            {
                long iterationStart = StartPlanningStep(profiler);
                bool hasSeed = candidates.TryTakeNext(out CandidateSeed seed);

                if (hasSeed)
                {
                    diagnostics.RecordTestedCandidateSeed(seed.Position);
                    profiler.RecordTestedSeed(seed.PlacementType);
                }

                StopAndRecordPlanningStep(profiler, PlanningProfileStep.CandidateIteration, iterationStart);

                if (!hasSeed)
                    break;

                if (asset && asset.PlacementType != seed.PlacementType)
                    continue;

                if (TryEvaluateAsset(
                        context,
                        asset,
                        seed,
                        null,
                        generatedObjectName,
                        diagnostics,
                        profiler,
                        out candidate,
                        out _,
                        out _))
                {
                    return true;
                }
            }

            candidate = default;
            return false;
        }

        public static bool TryGetValidCandidateForAnyAsset(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets,
            CandidatePool candidates,
            Func<AssetDefinition, string> createObjectName,
            out AssetDefinition selectedAsset,
            out PlacementCandidate candidate,
            out string generatedObjectName,
            IDiagnosticsSink diagnostics = null,
            IGenerationProfiler profiler = null,
            AssetAttemptPlanner.Catalog attemptCatalog = null,
            List<AssetDefinition> remainingBuffer = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            profiler ??= NullGenerationProfiler.Instance;
            selectedAsset = null;
            candidate = default;
            generatedObjectName = string.Empty;

            if (context == null || assets == null || assets.Count == 0 || candidates == null)
                return false;

            if (attemptCatalog == null)
            {
                long catalogStart = StartPlanningStep(profiler);
                attemptCatalog = AssetAttemptPlanner.CreateCatalog(assets);
                StopAndRecordPlanningStep(profiler, PlanningProfileStep.AssetCatalog, catalogStart);
            }

            List<AssetDefinition> remaining = remainingBuffer ?? new List<AssetDefinition>();
            remaining.Clear();

            while (true)
            {
                long iterationStart = StartPlanningStep(profiler);
                bool hasSeed = candidates.TryTakeNext(out CandidateSeed seed);

                if (hasSeed)
                {
                    diagnostics.RecordTestedCandidateSeed(seed.Position);
                    profiler.RecordTestedSeed(seed.PlacementType);
                }

                StopAndRecordPlanningStep(profiler, PlanningProfileStep.CandidateIteration, iterationStart);

                if (!hasSeed)
                    break;

                long orderStart = StartPlanningStep(profiler);
                attemptCatalog.CreateOrder(
                    seed.PlacementType,
                    context.Random,
                    remaining);
                StopAndRecordPlanningStep(profiler, PlanningProfileStep.AssetOrder, orderStart);
                int remainingIndex = 0;

                while (remainingIndex < remaining.Count)
                {
                    AssetDefinition asset = remaining[remainingIndex];
                    remainingIndex++;

                    if (TryEvaluateAsset(
                            context,
                            asset,
                            seed,
                            createObjectName,
                            string.Empty,
                            diagnostics,
                            profiler,
                            out PlacementCandidate attempt,
                            out RejectionReason rejection,
                            out string objectName))
                    {
                        selectedAsset = asset;
                        candidate = attempt;
                        generatedObjectName = objectName;
                        return true;
                    }

                    long pruningStart = StartPlanningStep(profiler);
                    attemptCatalog.PruneDominated(
                        remaining,
                        remainingIndex,
                        seed.PlacementType,
                        asset,
                        rejection);
                    StopAndRecordPlanningStep(profiler, PlanningProfileStep.AssetPruning, pruningStart);
                }
            }

            return false;
        }

        private static bool TryEvaluateAsset(
            GenerationContext context,
            AssetDefinition asset,
            CandidateSeed seed,
            Func<AssetDefinition, string> createObjectName,
            string generatedObjectName,
            IDiagnosticsSink diagnostics,
            IGenerationProfiler profiler,
            out PlacementCandidate candidate,
            out RejectionReason pruningReason,
            out string resolvedObjectName)
        {
            candidate = default;
            pruningReason = RejectionReason.None;
            resolvedObjectName = string.Empty;

            if (!asset || !asset.Prefab)
                return false;

            string objectName = string.IsNullOrWhiteSpace(generatedObjectName)
                ? asset.AssetName
                : generatedObjectName;
            int rotationCount = CandidateFactory.GetRotationAttemptCount(context, asset, seed.PlacementType);
            float yawBase = CandidateFactory.UsesRandomYaw(context, asset, seed.PlacementType)
                ? context.Random.Range(0f, 360f)
                : 0f;

            for (int rotationIndex = 0; rotationIndex < rotationCount; rotationIndex++)
            {
                long candidateBuildStart = StartPlanningStep(profiler);
                PlacementCandidate attempt = CandidateFactory.Create(
                    seed,
                    context,
                    asset,
                    rotationIndex,
                    rotationCount,
                    yawBase,
                    profiler);
                OrientedBounds bounds = CandidateFactory.GetBounds(attempt, asset);
                StopAndRecordPlanningStep(profiler, PlanningProfileStep.CandidateBuild, candidateBuildStart);

                Stopwatch validationStopwatch = profiler.IsEnabled ? Stopwatch.StartNew() : null;
                bool isValid = PlacementValidator.TryValidateCandidate(
                        attempt,
                        bounds,
                        context,
                        asset,
                        out RejectionReason rejection,
                        out string relatedObjectName,
                        profiler);
                validationStopwatch?.Stop();
                profiler.RecordAssetAttempt(
                    seed.PlacementType,
                    isValid,
                    isValid ? RejectionReason.None : rejection,
                    validationStopwatch != null ? (float)validationStopwatch.Elapsed.TotalMilliseconds : 0f);

                if (isValid)
                {
                    diagnostics.RecordCandidate(
                        asset.AssetName,
                        objectName,
                        attempt,
                        bounds.ToLocalBounds(),
                        true,
                        RejectionReason.None);
                    diagnostics.RecordPlacement(asset, objectName, attempt);
                    candidate = attempt;
                    return true;
                }

                diagnostics.RecordCandidate(
                    asset.AssetName,
                    objectName,
                    attempt,
                    bounds.ToLocalBounds(),
                    false,
                    rejection,
                    relatedObjectName);

                if (pruningReason == RejectionReason.None)
                    pruningReason = rejection;
            }

            return false;
        }

        private static long StartValidationStep(IGenerationProfiler profiler) =>
            profiler is { IsEnabled: true } ? Stopwatch.GetTimestamp() : 0L;

        private static float StopAndRecordValidationStep(
            IGenerationProfiler profiler,
            PlacementType placementType,
            ValidationProfileStep step,
            long startTimestamp)
        {
            if (profiler is not { IsEnabled: true } || startTimestamp <= 0L)
                return 0f;

            float milliseconds = (float)((Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency);
            profiler.RecordValidationStep(placementType, step, milliseconds);
            return milliseconds;
        }

        private static long StartPlanningStep(IGenerationProfiler profiler) =>
            profiler is { IsEnabled: true } ? Stopwatch.GetTimestamp() : 0L;

        private static void StopAndRecordPlanningStep(
            IGenerationProfiler profiler,
            PlanningProfileStep step,
            long startTimestamp)
        {
            if (profiler is not { IsEnabled: true } || startTimestamp <= 0L)
                return;

            float milliseconds = (float)((Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency);
            profiler.RecordPlanningStep(step, milliseconds);
        }
    }
}
