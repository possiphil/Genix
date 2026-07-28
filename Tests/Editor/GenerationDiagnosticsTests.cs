using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Placement;
using Genix.Sampling;
using Genix.Styles;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.WorkflowArea)]
    public sealed class GenerationDiagnosticsTests
    {
        [Test]
        public void ConstructorPreservesRunConfigurationAndCreatesUniqueId()
        {
            GenerationDiagnostics diagnostics = CreateDiagnostics();

            Assert.That(diagnostics.RunId, Is.Not.Empty);
            Assert.That(diagnostics.TargetName, Is.EqualTo("Area"));
            Assert.That(diagnostics.StyleName, Is.EqualTo("Natural"));
            Assert.That(diagnostics.RequestedObjectCount, Is.EqualTo(20));
            Assert.That(diagnostics.CaptureMode, Is.EqualTo(DiagnosticsMode.Summary));
            Assert.That(diagnostics.StopReason, Is.Empty);
        }

        [Test]
        public void CandidateOutcomeCountersStayConsistent()
        {
            GenerationDiagnostics diagnostics = CreateDiagnostics();

            diagnostics.RecordCandidateOutcome(true, RejectionReason.None);
            diagnostics.RecordCandidateOutcome(false, RejectionReason.OutsideTargetArea);
            diagnostics.RecordCandidateOutcome(false, RejectionReason.OutsideTargetArea);

            Assert.That(diagnostics.TestedCandidateCount, Is.EqualTo(3));
            Assert.That(diagnostics.AcceptedCandidateCount, Is.EqualTo(1));
            Assert.That(diagnostics.RejectedCandidateCount, Is.EqualTo(2));
            Assert.That(diagnostics.CandidateRejectionCounts[RejectionReason.OutsideTargetArea], Is.EqualTo(2));
            Assert.That(diagnostics.TopRejectionReason, Does.Contain("2"));
        }

        [Test]
        public void AcceptedOutcomesDoNotCreateRejectionEntries()
        {
            GenerationDiagnostics diagnostics = CreateDiagnostics();

            diagnostics.RecordCandidateOutcome(true, RejectionReason.None);

            Assert.That(diagnostics.CandidateRejectionCounts, Is.Empty);
            Assert.That(diagnostics.TopRejectionReason, Is.Empty);
        }

        [Test]
        public void LegacyCandidateDetailsStillProvideTopRejection()
        {
            GenerationDiagnostics diagnostics = CreateDiagnostics();
            diagnostics.Candidates.Add(new CandidateDiagnostic(
                "asset",
                "object",
                Vector3.zero,
                Quaternion.identity,
                new Bounds(Vector3.zero, Vector3.one),
                PlacementType.Floor,
                false,
                RejectionReason.OverlapsFixed,
                "Obstacle"));

            Assert.That(diagnostics.HasCandidateOutcomeCounts, Is.False);
            Assert.That(diagnostics.TopRejectionReason, Does.Contain("Overlaps Fixed"));
        }

        [Test]
        public void EnsureCapacityClampsNegativeValuesAndGrowsLists()
        {
            GenerationDiagnostics diagnostics = CreateDiagnostics();

            Assert.DoesNotThrow(() => diagnostics.EnsureCapacity(-10, 12, 5));
            Assert.That(diagnostics.Placements.Capacity, Is.GreaterThanOrEqualTo(12));
            Assert.That(diagnostics.TargetBudgets.Capacity, Is.GreaterThanOrEqualTo(5));
        }

        [TestCase(-1, -2, 0, 0)]
        [TestCase(4, 3, 4, 3)]
        public void TargetBudgetDiagnosticClampsNegativeCounts(int target, int placed, int expectedTarget, int expectedPlaced)
        {
            TargetBudgetDiagnostic budget = new(PlacementType.Wall, target, placed);

            Assert.That(budget.TargetCount, Is.EqualTo(expectedTarget));
            Assert.That(budget.PlacedCount, Is.EqualTo(expectedPlaced));
        }

        private static GenerationDiagnostics CreateDiagnostics(
            SamplingAlgorithm algorithm = SamplingAlgorithm.Random,
            string styleName = "Natural") => new(
            "Area",
            styleName,
            new StyleSettings { algorithm = algorithm },
            PlacementTarget.Floor,
            TargetDistributionMode.Random,
            TargetDistributionWeights.Default,
            algorithm,
            new Bounds(Vector3.zero, Vector3.one * 10f),
            20,
            true,
            42,
            true,
            RelativePlacementSettings.Disabled,
            DiagnosticsMode.Summary);
    }
}
