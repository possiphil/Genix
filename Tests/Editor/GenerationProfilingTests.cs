using System;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Placement;
using Genix.Profiling;
using Genix.Sampling;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.PerformanceArea)]
    public sealed class GenerationProfilingTests
    {
        [Test]
        public void PhaseTimesAccumulateAndIgnoreNegativeDurations()
        {
            GenerationProfile profile = new();

            profile.AddPhaseTime(GenerationProfilePhase.Planning, 4f);
            profile.AddPhaseTime(GenerationProfilePhase.Planning, 6f);
            profile.AddPhaseTime(GenerationProfilePhase.Planning, -100f);

            Assert.That(profile.GetPhaseTime(GenerationProfilePhase.Planning), Is.EqualTo(10f));
            Assert.That(profile.GetPhaseTime(GenerationProfilePhase.Apply), Is.Zero);
        }

        [Test]
        public void AreaBuildStepsAccumulateDurationAndCalls()
        {
            GenerationProfile profile = new();

            profile.AddAreaBuildStep(AreaBuildProfileStep.VoxelScan, 3f, 2);
            profile.AddAreaBuildStep(AreaBuildProfileStep.VoxelScan, 5f, 4);

            GenerationAreaBuildStepProfile step = profile.AreaBuildSteps.Single();
            Assert.That(step.Milliseconds, Is.EqualTo(8f));
            Assert.That(step.Calls, Is.EqualTo(6));
        }

        [Test]
        public void PlanningStepsAreSortedByDescendingDuration()
        {
            GenerationProfile profile = new();
            profile.AddPlanningStep(PlanningProfileStep.AssetOrder, 2f);
            profile.AddPlanningStep(PlanningProfileStep.CandidateBuild, 8f);

            Assert.That(profile.GetSortedPlanningSteps().First().Step, Is.EqualTo(PlanningProfileStep.CandidateBuild));
        }

        [Test]
        public void TargetProfileTracksProjectionHitsAndMisses()
        {
            GenerationTargetProfile target = new(PlacementType.Floor);

            target.AddProjection(true, 2f);
            target.AddProjection(false, 3f);

            Assert.That(target.ProjectionAttempts, Is.EqualTo(2));
            Assert.That(target.ProjectionHits, Is.EqualTo(1));
            Assert.That(target.ProjectionMisses, Is.EqualTo(1));
            Assert.That(target.ProjectionMilliseconds, Is.EqualTo(5f));
        }

        [Test]
        public void TargetProfileTracksRaycastCallsAndMultipleHits()
        {
            GenerationTargetProfile target = new(PlacementType.Floor);

            target.AddRaycast(3, 1.5f);
            target.AddRaycast(-2, -1f);

            Assert.That(target.RaycastCalls, Is.EqualTo(2));
            Assert.That(target.RaycastHits, Is.EqualTo(3));
            Assert.That(target.RaycastMilliseconds, Is.EqualTo(1.5f));
        }

        [Test]
        public void TargetProfileSeparatesAcceptedAndRejectedAttempts()
        {
            GenerationTargetProfile target = new(PlacementType.InsideSpace);

            target.AddAssetAttempt(true, RejectionReason.None, 2f);
            target.AddAssetAttempt(false, RejectionReason.OverlapsFixed, 3f);
            target.AddAssetAttempt(false, RejectionReason.OverlapsFixed, -1f);

            Assert.That(target.AssetAttempts, Is.EqualTo(3));
            Assert.That(target.AcceptedAttempts, Is.EqualTo(1));
            Assert.That(target.RejectedAttempts, Is.EqualTo(2));
            Assert.That(target.ValidationMilliseconds, Is.EqualTo(5f));
            Assert.That(target.RejectionCounts[RejectionReason.OverlapsFixed], Is.EqualTo(2));
        }

        [Test]
        public void ValidationStepsAccumulateCallsAndClampDurations()
        {
            GenerationTargetProfile target = new(PlacementType.Floor);

            target.AddValidationStep(ValidationProfileStep.SurfaceFit, 4f);
            target.AddValidationStep(ValidationProfileStep.SurfaceFit, -2f);

            ValidationStepProfile step = target.ValidationSteps.Single();
            Assert.That(step.Calls, Is.EqualTo(2));
            Assert.That(step.Milliseconds, Is.EqualTo(4f));
        }

        [Test]
        public void PlanningUnattributedSubtractsCandidateGenerationFromIteration()
        {
            GenerationProfile profile = new();
            profile.AddPhaseTime(GenerationProfilePhase.CandidateGeneration, 20f);
            profile.AddPlanningStep(PlanningProfileStep.CandidateIteration, 70f);
            profile.AddPlanningStep(PlanningProfileStep.CandidateBuild, 30f);

            profile.RecordPlanningUnattributedTime(100f);

            Assert.That(profile.PlanningUnattributedMilliseconds, Is.EqualTo(20f));
        }

        [Test]
        public void ManagedRuntimeStatsClampInvalidValues()
        {
            GenerationProfile profile = new();

            profile.RecordManagedRuntimeStats(-1, 2, 3, -10, 50);

            Assert.That(profile.HasManagedRuntimeStats, Is.True);
            Assert.That(profile.GarbageCollectionsGen0, Is.Zero);
            Assert.That(profile.GarbageCollectionsGen1, Is.EqualTo(2));
            Assert.That(profile.ManagedMemoryBeforeBytes, Is.Zero);
            Assert.That(profile.ManagedMemoryAfterBytes, Is.EqualTo(50));
            Assert.That(profile.ManagedMemoryDeltaBytes, Is.EqualTo(50));
        }

        [Test]
        public void ProfileInitializationCopiesGenerationContextMetadata()
        {
            using GenerationTestScene scene = new(sourceName: "Profile Area");
            GenerationContext context = scene.CreateContext(scene.CreateRequest(
                count: 7,
                targets: PlacementTarget.All,
                algorithm: SamplingAlgorithm.Grid,
                seed: 88));
            GenerationProfile profile = new();

            profile.Initialize(context, " ", dryRun: true);

            Assert.That(profile.TargetName, Is.EqualTo("Profile Area"));
            Assert.That(profile.StyleName, Is.EqualTo("Grid Sampling"));
            Assert.That(profile.RunType, Is.EqualTo("Preview Run"));
            Assert.That(profile.PlacementTargets, Is.EqualTo("Any"));
            Assert.That(profile.SamplingAlgorithm, Is.EqualTo("Grid Sampling"));
            Assert.That(profile.RequestedObjectCount, Is.EqualTo(7));
            Assert.That(profile.RandomSeed, Is.EqualTo(88));
            Assert.That(profile.UseFixedSeed, Is.True);
        }

        [Test]
        public void ProfileInitializationIgnoresMissingContext()
        {
            GenerationProfile profile = new();

            Assert.DoesNotThrow(() => profile.Initialize(null, "Natural", dryRun: false));
            Assert.That(profile.TargetName, Is.Empty);
            Assert.That(profile.RequestedObjectCount, Is.Zero);
        }
    }
}
