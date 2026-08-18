using System.Collections.Generic;
using System.Linq;
using Genix.Editor.Evaluation;
using Genix.Layouts;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.Integration)]
    [Category(GenixTestCategories.WorkflowArea)]
    public sealed class GenerationEvaluationTests
    {
        [Test]
        public void SuiteCreatesStableDistinctTwentySeedSample()
        {
            GenerationEvaluationSuite first = ScriptableObject.CreateInstance<GenerationEvaluationSuite>();
            GenerationEvaluationSuite second = ScriptableObject.CreateInstance<GenerationEvaluationSuite>();

            try
            {
                Assert.That(first.RunsPerScenario, Is.EqualTo(20));
                Assert.That(first.Seeds.Count, Is.GreaterThanOrEqualTo(20));
                Assert.That(first.Seeds.Take(20).Distinct().Count(), Is.EqualTo(20));
                Assert.That(second.Seeds.Take(20), Is.EqualTo(first.Seeds.Take(20)));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void SuiteConfiguresExactDeterministicCampaign()
        {
            GenerationEvaluationSuite suite = ScriptableObject.CreateInstance<GenerationEvaluationSuite>();

            try
            {
                suite.ConfigureCampaign(3, 4, new[] { 17, -29, 43 });

                Assert.That(suite.RunsPerScenario, Is.EqualTo(3));
                Assert.That(suite.SettleFrames, Is.EqualTo(4));
                Assert.That(suite.Seeds, Is.EqualTo(new[] { 17, -29, 43 }));
            }
            finally
            {
                Object.DestroyImmediate(suite);
            }
        }

        [Test]
        public void SuiteRejectsIncompleteOrDuplicateCampaignSeeds()
        {
            GenerationEvaluationSuite suite = ScriptableObject.CreateInstance<GenerationEvaluationSuite>();

            try
            {
                Assert.Throws<System.ArgumentException>(() =>
                    suite.ConfigureCampaign(3, 2, new[] { 1, 2 }));
                Assert.Throws<System.ArgumentException>(() =>
                    suite.ConfigureCampaign(3, 2, new[] { 1, 2, 1 }));
            }
            finally
            {
                Object.DestroyImmediate(suite);
            }
        }

        [Test]
        public void ThesisSuiteUsesFrozenSummativeSeedBlock()
        {
            int[] expected =
            {
                -1851488837, 594494322, -1423066958, -1689967793, -625522695,
                2068292989, 1927287721, 1647605635, 1950899649, -2114452199,
                -1439182028, 1518213276, -1260957334, -2118255369, -96239834,
                559500117, 239994572, 476828007, -1364768060, -1207775653
            };

            Assert.That(ThesisEvaluationSuiteFactory.FinalRunsPerScenario, Is.EqualTo(20));
            Assert.That(ThesisEvaluationSuiteFactory.FinalSettleFrames, Is.EqualTo(2));
            Assert.That(ThesisEvaluationSuiteFactory.FinalSeeds, Is.EqualTo(expected));
        }

        [Test]
        public void ReportRoundTripRetainsAutomaticAndVisualObservations()
        {
            GenerationEvaluationReport report = ScriptableObject.CreateInstance<GenerationEvaluationReport>();
            GenerationEvaluationRunRecord run = new()
            {
                scenario = "Office",
                seed = 42,
                generationSucceeded = true,
                visualRating = EvaluationVisualRating.Acceptable,
                visualNotes = "Minor visible issue",
                eligibleAssetNames = new List<string> { "Monitor", "Wall Coat Rack", "Chair" },
                expectedSupportNames = new List<string> { "Desktop" },
                assetCounts = new List<GenerationEvaluationCountRecord>
                {
                    new() { name = "Monitor", count = 4 },
                    new() { name = "Wall Coat Rack", count = 1 }
                },
                supportCounts = new List<GenerationEvaluationCountRecord>
                {
                    new() { name = "Desktop", count = 4 }
                },
                checks = new List<GenerationEvaluationCheckRecord>
                {
                    new() { name = "Containment", status = EvaluationCheckStatus.Passed }
                }
            };

            try
            {
                report.Initialize(new GenerationEvaluationCampaignResult
                {
                    suiteName = "Thesis",
                    suiteDependencyHash = "dependency-hash",
                    runScope = "RunAll",
                    selectedScenarioIndex = -1,
                    expectedRunCount = 20,
                    campaignCompleted = true,
                    campaignCancelled = false,
                    runs = new List<GenerationEvaluationRunRecord> { run }
                });

                GenerationEvaluationCampaignResult restored = report.ToCampaign();
                Assert.That(restored.suiteName, Is.EqualTo("Thesis"));
                Assert.That(restored.suiteDependencyHash, Is.EqualTo("dependency-hash"));
                Assert.That(restored.runScope, Is.EqualTo("RunAll"));
                Assert.That(restored.selectedScenarioIndex, Is.EqualTo(-1));
                Assert.That(restored.expectedRunCount, Is.EqualTo(20));
                Assert.That(restored.campaignCompleted, Is.True);
                Assert.That(restored.campaignCancelled, Is.False);
                Assert.That(restored.runs, Has.Count.EqualTo(1));
                Assert.That(restored.runs[0].AutomaticChecksPassed, Is.True);
                Assert.That(restored.runs[0].visualRating, Is.EqualTo(EvaluationVisualRating.Acceptable));
                Assert.That(restored.runs[0].visualNotes, Is.EqualTo("Minor visible issue"));
                Assert.That(restored.runs[0].assetCounts, Has.Count.EqualTo(2));
                Assert.That(restored.runs[0].assetCounts[1].name, Is.EqualTo("Wall Coat Rack"));
                Assert.That(restored.runs[0].assetCounts[1].count, Is.EqualTo(1));
                Assert.That(restored.runs[0].eligibleAssetNames, Does.Contain("Chair"));
                Assert.That(restored.runs[0].supportCounts.Single().name, Is.EqualTo("Desktop"));
            }
            finally
            {
                Object.DestroyImmediate(report);
            }
        }

        [Test]
        public void ScenarioCoverageRetainsExpectedItemsThatWereNeverPlaced()
        {
            GenerationEvaluationRunRecord[] runs =
            {
                new()
                {
                    eligibleAssetNames = new List<string> { "Tablet", "Warning Sign" },
                    assetCounts = new List<GenerationEvaluationCountRecord>
                    {
                        new() { name = "Tablet", count = 2 }
                    }
                },
                new()
                {
                    eligibleAssetNames = new List<string> { "Tablet", "Warning Sign" },
                    assetCounts = new List<GenerationEvaluationCountRecord>
                    {
                        new() { name = "Tablet", count = 1 }
                    }
                }
            };

            IReadOnlyList<GenerationEvaluationCoverageRecord> coverage =
                GenerationEvaluationCoverage.BuildAssetCoverage(runs);
            GenerationEvaluationCoverageRecord tablet = coverage.Single(item => item.name == "Tablet");
            GenerationEvaluationCoverageRecord warning = coverage.Single(item => item.name == "Warning Sign");

            Assert.That(tablet.runsPresent, Is.EqualTo(2));
            Assert.That(tablet.totalCount, Is.EqualTo(3));
            Assert.That(warning.runsPresent, Is.Zero);
            Assert.That(warning.totalRuns, Is.EqualTo(2));
        }

        [Test]
        public void AutomaticVerdictDistinguishesPassIncompleteAndFailure()
        {
            GenerationEvaluationRunRecord run = new()
            {
                generationSucceeded = true,
                checks = new List<GenerationEvaluationCheckRecord>
                {
                    new() { status = EvaluationCheckStatus.Passed },
                    new() { status = EvaluationCheckStatus.NotApplicable }
                }
            };

            Assert.That(run.AutomaticVerdict, Is.EqualTo(EvaluationAutomaticVerdict.Incomplete));
            Assert.That(run.AutomaticChecksPassed, Is.False);
            run.checks.RemoveAt(1);
            Assert.That(run.AutomaticVerdict, Is.EqualTo(EvaluationAutomaticVerdict.Passed));
            Assert.That(run.AutomaticChecksPassed, Is.True);
            run.checks.Add(new GenerationEvaluationCheckRecord { status = EvaluationCheckStatus.Failed });
            Assert.That(run.AutomaticVerdict, Is.EqualTo(EvaluationAutomaticVerdict.Failed));
            Assert.That(run.AutomaticChecksPassed, Is.False);
            run.checks.RemoveAt(run.checks.Count - 1);
            run.generationSucceeded = false;
            Assert.That(run.AutomaticVerdict, Is.EqualTo(EvaluationAutomaticVerdict.Failed));
            Assert.That(run.AutomaticChecksPassed, Is.False);
            run.generationSucceeded = true;
            run.checks.Clear();
            Assert.That(run.AutomaticVerdict, Is.EqualTo(EvaluationAutomaticVerdict.Incomplete));
        }

        [Test]
        public void MissingContextEmitsUnavailableSpatialSourceIntegrityRecord()
        {
            using GenerationTestScene scene = new();
            GenerationEvaluationScenario scenario = GenerationEvaluationScenario.Create(
                "Missing context",
                EvaluationScenarioKind.Isolated,
                null,
                null,
                enabledChecks: EvaluationCheckSet.SpatialSourceIntegrity);

            List<GenerationEvaluationCheckRecord> checks = GenerationResultEvaluator.Evaluate(
                scenario,
                scene.CreateRequest(),
                null);

            Assert.That(checks, Has.Count.EqualTo(1));
            Assert.That(checks[0].name, Is.EqualTo("Spatial Source Integrity"));
            Assert.That(checks[0].status, Is.EqualTo(EvaluationCheckStatus.NotApplicable));
        }

        [Test]
        public void CampaignCompletionRejectsPartialCancelledAndErroredRuns()
        {
            Assert.That(GenerationEvaluationRunner.IsCampaignComplete(20, 20, false, string.Empty), Is.True);
            Assert.That(GenerationEvaluationRunner.IsCampaignComplete(19, 20, false, string.Empty), Is.False);
            Assert.That(GenerationEvaluationRunner.IsCampaignComplete(20, 20, true, string.Empty), Is.False);
            Assert.That(GenerationEvaluationRunner.IsCampaignComplete(20, 20, false, "runner error"), Is.False);
            Assert.That(GenerationEvaluationRunner.IsCampaignComplete(0, 0, false, string.Empty), Is.False);
        }

        [Test]
        public void VisualReviewEvidenceRequiresRetainedLayoutAndNonPassNote()
        {
            GenerationEvaluationRunRecord run = new()
            {
                visualRating = EvaluationVisualRating.Acceptable,
                visualNotes = string.Empty
            };

            Assert.That(run.HasLayoutReference, Is.False);
            Assert.That(run.VisualReviewCompleted, Is.False);
            Assert.That(run.VisualReviewNoteValid, Is.False);
            Assert.That(run.HasInvalidVisualReviewEvidence, Is.True);

            run.layoutAssetPath = "Assets/Missing Evaluation Layout.asset";
            run.visualNotes = "Containment: Chair intersects the target boundary.";

            Assert.That(run.HasLayoutReference, Is.True);
            Assert.That(run.VisualReviewCompleted, Is.True);
            Assert.That(run.VisualReviewNoteValid, Is.True);
            Assert.That(run.HasMissingLayoutAsset, Is.True);
            Assert.That(run.VisualReviewEvidenceValid, Is.False);
            Assert.That(run.HasInvalidVisualReviewEvidence, Is.True);
        }

        [Test]
        public void LayoutReferenceResolvesByGuidAndLoadsOnlyOnDemand()
        {
            const string path = "Assets/__GenixEvaluationLayoutReferenceTest.asset";
            SavedLayout layout = ScriptableObject.CreateInstance<SavedLayout>();
            AssetDatabase.CreateAsset(layout, path);

            try
            {
                GenerationEvaluationRunRecord run = new()
                {
                    layoutAssetPath = path,
                    layoutGuid = AssetDatabase.AssetPathToGUID(path)
                };

                Assert.That(run.HasMissingLayoutAsset, Is.False);
                Assert.That(run.ResolvedLayoutAssetPath, Is.EqualTo(path));
                Assert.That(run.LoadLayout(), Is.SameAs(layout));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void SummarySeparatesReviewableReviewedAndInvalidEvidence()
        {
            GenerationEvaluationRunRecord[] runs =
            {
                new()
                {
                    scenario = "Review",
                    scenarioKind = "Isolated",
                    layoutAssetPath = "Assets/Missing Pass Layout.asset",
                    visualRating = EvaluationVisualRating.Pass
                },
                new()
                {
                    scenario = "Review",
                    scenarioKind = "Isolated",
                    layoutAssetPath = "Assets/Missing Acceptable Layout.asset",
                    visualRating = EvaluationVisualRating.Acceptable,
                    visualNotes = string.Empty
                },
                new()
                {
                    scenario = "Review",
                    scenarioKind = "Isolated",
                    visualRating = EvaluationVisualRating.NotReviewed
                }
            };

            string[] lines = GenerationEvaluationExporter.CreateSummaryCsv(runs)
                .Trim()
                .Split('\n');
            string[] headings = lines[0].TrimEnd('\r').Split(',');
            string[] values = lines[1].TrimEnd('\r').Split(',');
            Dictionary<string, string> row = headings
                .Zip(values, (heading, value) => new { heading, value })
                .ToDictionary(item => item.heading, item => item.value);

            Assert.That(row["visual_reviewable"], Is.EqualTo("2"));
            Assert.That(row["visual_reviewed"], Is.EqualTo("2"));
            Assert.That(row["visual_valid"], Is.EqualTo("0"));
            Assert.That(row["visual_invalid_evidence"], Is.EqualTo("2"));
            Assert.That(row["visual_missing_required_notes"], Is.EqualTo("1"));
            Assert.That(row["visual_missing_layout_assets"], Is.EqualTo("2"));
            Assert.That(row["visual_unbacked_ratings"], Is.EqualTo("0"));
            Assert.That(row["visual_pass"], Is.EqualTo("1"));
            Assert.That(row["visual_acceptable"], Is.EqualTo("1"));
            Assert.That(row["visual_fail"], Is.EqualTo("0"));
        }

        [Test]
        public void ScenarioRetainsExpectedBestEffortCompletionInterval()
        {
            GenerationEvaluationScenario scenario = GenerationEvaluationScenario.Create(
                "Capacity limited",
                EvaluationScenarioKind.Isolated,
                null,
                null,
                completionRatio: 0.05f,
                maximumCompletion: 0.25f);

            Assert.That(scenario.MinimumCompletionRatio, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(scenario.MaximumCompletionRatio, Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void ScenarioClampsMaximumCompletionToMinimum()
        {
            GenerationEvaluationScenario scenario = GenerationEvaluationScenario.Create(
                "Invalid interval",
                EvaluationScenarioKind.Isolated,
                null,
                null,
                completionRatio: 0.7f,
                maximumCompletion: 0.2f);

            Assert.That(scenario.MaximumCompletionRatio, Is.EqualTo(0.7f).Within(0.0001f));
        }
    }
}
