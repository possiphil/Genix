using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Placement;
using Genix.Placement.Providers;
using Genix.Sampling;
using Genix.Tests.Framework;
using NUnit.Framework;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.PlacementArea)]
    public sealed class CandidateProviderTests
    {
        private GenerationTestScene _scene;

        [SetUp]
        public void SetUp()
        {
            CandidateSeedCache.Clear();
            _scene = new GenerationTestScene();
        }

        [TearDown]
        public void TearDown()
        {
            CandidateSeedCache.Clear();
            _scene.Dispose();
        }

        [Test]
        public void FloorProviderSamplesExtractedFloorRegion()
        {
            GenerationContext context = CreateContext(PlacementTarget.Floor);

            var seeds = new HorizontalSurfaceCandidateProvider(4, 4, 4)
                .CreateCandidateSeeds(context);

            Assert.That(seeds, Has.Count.EqualTo(4));
            Assert.That(seeds.All(seed => seed.PlacementType == PlacementType.Floor), Is.True);
            Assert.That(seeds.All(seed => seed.Position.y == _scene.Area.WorldBounds.min.y), Is.True);
        }

        [Test]
        public void CeilingProviderSamplesExtractedCeilingRegion()
        {
            GenerationContext context = CreateContext(PlacementTarget.Ceiling);

            var seeds = new CeilingCandidateProvider(4, 4, 4)
                .CreateCandidateSeeds(context);

            Assert.That(seeds, Has.Count.EqualTo(4));
            Assert.That(seeds.All(seed => seed.PlacementType == PlacementType.Ceiling), Is.True);
            Assert.That(seeds.All(seed => seed.Position.y == _scene.Area.WorldBounds.max.y), Is.True);
        }

        [Test]
        public void WallProviderSamplesExplicitWallSpan()
        {
            GenerationContext context = CreateContext(PlacementTarget.Wall);

            var seeds = new WallCandidateProvider(5, 5, 5)
                .CreateCandidateSeeds(context);

            Assert.That(seeds, Has.Count.EqualTo(5));
            Assert.That(seeds.All(seed => seed.PlacementType == PlacementType.Wall), Is.True);
            Assert.That(seeds.All(seed => seed.SurfaceNormal == UnityEngine.Vector3.forward), Is.True);
        }

        [TestCase(SamplingAlgorithm.Random)]
        [TestCase(SamplingAlgorithm.Grid)]
        [TestCase(SamplingAlgorithm.JitteredGrid)]
        [TestCase(SamplingAlgorithm.Cluster)]
        [TestCase(SamplingAlgorithm.BridsonPoissonDisk)]
        public void InsideSpaceProviderKeepsSeedsWithinArea(SamplingAlgorithm algorithm)
        {
            GenerationContext context = CreateContext(PlacementTarget.InsideSpace, algorithm);

            var seeds = new InsideSpaceCandidateProvider(3, 3, 3)
                .CreateCandidateSeeds(context);

            Assert.That(seeds, Is.Not.Empty);
            Assert.That(seeds.All(seed => seed.PlacementType == PlacementType.InsideSpace), Is.True);
            Assert.That(seeds.All(seed => _scene.Area.ContainsVolumePoint(seed.Position)), Is.True);
        }

        [Test]
        public void CombinedProviderEmitsEveryRequestedPlacementType()
        {
            GenerationContext context = CreateContext(PlacementTarget.All);

            var seeds = new PlacementTargetCandidateProvider(
                    PlacementTarget.All,
                    requestedCount: 8,
                    minimumCandidateCount: 8,
                    candidateCount: 8)
                .CreateCandidateSeeds(context);

            Assert.That(seeds.Select(seed => seed.PlacementType).Distinct(), Is.EquivalentTo(new[]
            {
                PlacementType.Floor,
                PlacementType.Wall,
                PlacementType.Ceiling,
                PlacementType.InsideSpace
            }));
        }

        private GenerationContext CreateContext(
            PlacementTarget targets,
            SamplingAlgorithm algorithm = SamplingAlgorithm.Random,
            bool useFixedSeed = true)
        {
            GenerationRequest request = _scene.CreateRequest(
                count: 8,
                targets: targets,
                algorithm: algorithm);

            if (!useFixedSeed)
            {
                request = new GenerationRequest(
                    request.AreaSource,
                    request.AssetPool,
                    request.ObjectCount,
                    request.PlacementTargets,
                    request.TargetDistributionMode,
                    request.TargetDistributionWeights,
                    request.StyleSettings,
                    request.AreaBuildSettings,
                    request.RelativePlacement,
                    request.StyleName,
                    useFixedSeed: false,
                    randomSeed: request.RandomSeed,
                    bestEffort: request.BestEffort,
                    detailedDiagnostics: request.DetailedDiagnostics);
            }

            return _scene.CreateContext(request);
        }
    }
}
