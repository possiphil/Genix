using System;
using System.Collections.Generic;
using System.Linq;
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
}
