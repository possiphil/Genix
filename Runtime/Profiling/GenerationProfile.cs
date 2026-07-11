using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Placement;
using Genix.Sampling;
using UnityEngine;

namespace Genix.Profiling
{
    public enum GenerationProfilePhase
    {
        AssetFilter,
        AreaBuild,
        CandidateGeneration,
        Planning,
        Apply,
        Total,
        ContextSetup,
        PreviewPlanCopy,
        PreviewDiagnosticsHandoff,
        PreviewCleanup,
        PreviewLog
    }

    public enum ValidationProfileStep
    {
        Height,
        PlannedSpacing,
        SurfaceFit,
        Footprint,
        Volume,
        GeneratedOverlap,
        FixedOverlap,
        FixedSpacing,
        GeneratedSceneSpacing,
        Relative
    }

    public enum PlanningProfileStep
    {
        UsableTargetSelection,
        TargetSelection,
        AssetCatalog,
        AssetOrder,
        AssetPruning,
        CandidateIteration,
        CandidateBuild,
        CandidateValidation,
        DiagnosticsRecording,
        ObjectNaming,
        PlanRecording,
        TargetBudgetRecording
    }

    public sealed class GenerationAreaBuildStepProfile
    {
        public AreaBuildProfileStep Step { get; }
        public int Calls { get; private set; }
        public float Milliseconds { get; private set; }

        public GenerationAreaBuildStepProfile(AreaBuildProfileStep step)
        {
            Step = step;
        }

        public void Add(float milliseconds, int calls)
        {
            Calls += Mathf.Max(0, calls);
            Milliseconds += Mathf.Max(0f, milliseconds);
        }
    }

    public sealed class GenerationPlanningStepProfile
    {
        public PlanningProfileStep Step { get; }
        public int Calls { get; private set; }
        public float Milliseconds { get; private set; }

        public GenerationPlanningStepProfile(PlanningProfileStep step)
        {
            Step = step;
        }

        public void Add(float milliseconds, int calls)
        {
            Calls += Mathf.Max(0, calls);
            Milliseconds += Mathf.Max(0f, milliseconds);
        }
    }

    public sealed class GenerationTargetProfile
    {
        private readonly Dictionary<RejectionReason, int> _rejectionCounts = new();
        private readonly Dictionary<ValidationProfileStep, ValidationStepProfile> _validationSteps = new();

        public PlacementType PlacementType { get; }
        public int RawSamples { get; private set; }
        public int CandidateSeeds { get; private set; }
        public int TestedSeeds { get; private set; }
        public int ProjectionAttempts { get; private set; }
        public int ProjectionHits { get; private set; }
        public int ProjectionMisses { get; private set; }
        public int RaycastCalls { get; private set; }
        public int RaycastHits { get; private set; }
        public int AssetAttempts { get; private set; }
        public int AcceptedAttempts { get; private set; }
        public int RejectedAttempts { get; private set; }
        public float SeedGenerationMilliseconds { get; private set; }
        public float SamplingMilliseconds { get; private set; }
        public float ProjectionMilliseconds { get; private set; }
        public float RaycastMilliseconds { get; private set; }
        public float ValidationMilliseconds { get; private set; }
        public IReadOnlyDictionary<RejectionReason, int> RejectionCounts => _rejectionCounts;
        public IReadOnlyCollection<ValidationStepProfile> ValidationSteps => _validationSteps.Values;

        public GenerationTargetProfile(PlacementType placementType)
        {
            PlacementType = placementType;
        }

        public void AddRawSamples(int count) => RawSamples += Mathf.Max(0, count);
        public void AddCandidateSeeds(int count) => CandidateSeeds += Mathf.Max(0, count);
        public void AddTestedSeed() => TestedSeeds++;
        public void AddSeedGenerationTime(float milliseconds) => SeedGenerationMilliseconds += Mathf.Max(0f, milliseconds);
        public void AddSamplingTime(float milliseconds) => SamplingMilliseconds += Mathf.Max(0f, milliseconds);

        public void AddProjection(bool hit, float milliseconds)
        {
            ProjectionAttempts++;

            if (hit)
                ProjectionHits++;
            else
                ProjectionMisses++;

            ProjectionMilliseconds += Mathf.Max(0f, milliseconds);
        }

        public void AddRaycast(int hitCount, float milliseconds)
        {
            RaycastCalls++;
            RaycastHits += Mathf.Max(0, hitCount);
            RaycastMilliseconds += Mathf.Max(0f, milliseconds);
        }

        public void AddAssetAttempt(bool accepted, RejectionReason rejectionReason, float validationMilliseconds)
        {
            AssetAttempts++;
            ValidationMilliseconds += Mathf.Max(0f, validationMilliseconds);

            if (accepted)
            {
                AcceptedAttempts++;
                return;
            }

            RejectedAttempts++;

            if (!_rejectionCounts.TryGetValue(rejectionReason, out int count))
                count = 0;

            _rejectionCounts[rejectionReason] = count + 1;
        }

        public void AddValidationStep(ValidationProfileStep step, float milliseconds)
        {
            if (!_validationSteps.TryGetValue(step, out ValidationStepProfile profile))
            {
                profile = new ValidationStepProfile(step);
                _validationSteps[step] = profile;
            }

            profile.Add(milliseconds);
        }
    }

    public sealed class ValidationStepProfile
    {
        public ValidationProfileStep Step { get; }
        public int Calls { get; private set; }
        public float Milliseconds { get; private set; }

        public ValidationStepProfile(ValidationProfileStep step)
        {
            Step = step;
        }

        public void Add(float milliseconds)
        {
            Calls++;
            Milliseconds += Mathf.Max(0f, milliseconds);
        }
    }
}
