using System.Collections.Generic;
using System.Linq;
using Genix.Editor.Evaluation;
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
    }
}
