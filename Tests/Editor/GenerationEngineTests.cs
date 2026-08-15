using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Editor.Generation;
using Genix.Layouts;
using Genix.Placement;
using Genix.Sampling;
using Genix.Semantics;
using Genix.Styles;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEngine;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.Integration)]
    [Category(GenixTestCategories.WorkflowArea)]
    public sealed class GenerationEngineTests
    {
        private GenerationTestScene _scene;

        [SetUp]
        public void SetUp() => _scene = new GenerationTestScene();

        [TearDown]
        public void TearDown() => _scene.Dispose();

        [Test]
        public void RandomPlanCompletesRequestedCount()
        {
            AssetDefinition asset = _scene.CreateAsset("Floor");
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(count: 6));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { asset },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.ShouldApply, Is.True, outcome.Message);
            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(outcome.PlacedCount, Is.EqualTo(6));
            Assert.That(context.Plan.Count, Is.EqualTo(6));
            Assert.That(context.Plan.Objects, Has.All.Matches<PlannedObject>(item =>
                item.Asset == asset && item.Candidate.PlacementType == PlacementType.Floor));
        }

        [Test]
        public void PlacementLimitStopsAtConfiguredAssetMaximum()
        {
            AssetDefinition asset = _scene.CreateAsset("Unique Smoke Detector");
            asset.SetPlacementLimit(true, 1);
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(count: 4));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { asset },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.ShouldApply, Is.True, outcome.Message);
            Assert.That(outcome.IsComplete, Is.False);
            Assert.That(outcome.PlacedCount, Is.EqualTo(1));
            Assert.That(context.Plan.GetAssetCount(asset), Is.EqualTo(1));
            Assert.That(outcome.Message, Does.Contain("Max Placements"));
        }

        [Test]
        public void ImpossibleRequestReportsExhaustedCandidateBudget()
        {
            AssetDefinition asset = _scene.CreateAsset(
                "Oversized Floor Asset",
                PlacementType.Floor,
                Vector3.one * 100f);
            GenerationRequest template = _scene.CreateRequest(count: 2, bestEffort: true);
            StyleSettings style = template.StyleSettings;
            style.candidates = new CandidateSettings(multiplier: 2, minimumCount: 1, shuffle: false);
            GenerationRequest request = new(
                template.AreaSource,
                template.AssetPool,
                template.ObjectCount,
                template.PlacementTargets,
                template.TargetDistributionMode,
                template.TargetDistributionWeights,
                style,
                template.AreaBuildSettings,
                template.RelativePlacement,
                template.StyleName,
                template.UseFixedSeed,
                template.RandomSeed,
                template.BestEffort,
                template.DetailedDiagnostics,
                template.SupportDistribution);
            GenerationContext context = _scene.CreateContext(request);

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { asset },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.ShouldApply, Is.False);
            Assert.That(outcome.Message, Does.Contain("Candidate search budget exhausted"));
            Assert.That(outcome.Message, Does.Contain("4 candidates"));
        }

        [Test]
        public void PlacementLimitCountsExistingGeneratedObjectsAcrossRuns()
        {
            AssetDefinition asset = _scene.CreateAsset("Persistent Smoke Detector");
            asset.SetPlacementLimit(true, 1);
            GameObject existing = _scene.Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            existing.name = "Existing Smoke Detector";
            existing.transform.SetParent(_scene.GeneratedRoot.transform);
            existing.AddComponent<GeneratedObjectMetadata>()
                .Initialize(PlacementType.Floor, null, asset);
            SceneObjectIndex generated = SceneObjectIndex.CollectGenerated(_scene.GeneratedRoot.transform);
            GenerationRequest request = _scene.CreateRequest(count: 1);
            GenerationContext context = new(
                request,
                _scene.GeneratedRoot.transform,
                _scene.Area,
                0f,
                null,
                generated,
                SceneObjectIndex.Empty);

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { asset },
                NullDiagnosticsSink.Instance);

            Assert.That(generated.GetAssetCount(asset), Is.EqualTo(1));
            Assert.That(outcome.ShouldApply, Is.False);
            Assert.That(outcome.PlacedCount, Is.Zero);
            Assert.That(context.Plan.Count, Is.Zero);
            Assert.That(outcome.Message, Does.Contain("Max Placements"));
        }

        [Test]
        public void SharedTagCountSelectsExactlyOneVariantInLargerPool()
        {
            SemanticTag coatRack = CreateAssetTag("Coat Rack Choice");
            AssetDefinition standing = _scene.CreateAsset(
                "Standing Coat Rack",
                PlacementType.Floor,
                Vector3.one * 0.25f);
            AssetDefinition wall = _scene.CreateAsset(
                "Wall Coat Rack",
                PlacementType.Wall,
                Vector3.one * 0.25f);
            AssetDefinition filler = _scene.CreateAsset(
                "Office Filler",
                PlacementType.Floor,
                Vector3.one * 0.25f);
            standing.AddTag(coatRack);
            wall.AddTag(coatRack);
            AssetPoolTagLimit choice = new();
            choice.Configure(coatRack, 1, 1);
            _scene.Pool.SetTagPlacementLimits(new[] { choice });
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(
                count: 5,
                targets: PlacementTarget.Floor | PlacementTarget.Wall,
                seed: 412));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { standing, wall, filler },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(context.Plan.GetAssetTagCount(coatRack), Is.EqualTo(1));
            Assert.That(
                context.Plan.GetAssetCount(standing) + context.Plan.GetAssetCount(wall),
                Is.EqualTo(1));
        }

        [Test]
        public void SharedTagCountIncludesExistingVariantAcrossRuns()
        {
            SemanticTag coatRack = CreateAssetTag("Persistent Coat Rack Choice");
            AssetDefinition standing = _scene.CreateAsset(
                "Existing Standing Coat Rack",
                PlacementType.Floor,
                Vector3.one * 0.25f);
            AssetDefinition wall = _scene.CreateAsset(
                "Candidate Wall Coat Rack",
                PlacementType.Wall,
                Vector3.one * 0.25f);
            AssetDefinition filler = _scene.CreateAsset(
                "Persistent Office Filler",
                PlacementType.Floor,
                Vector3.one * 0.25f);
            standing.AddTag(coatRack);
            wall.AddTag(coatRack);
            AssetPoolTagLimit choice = new();
            choice.Configure(coatRack, 1, 1);
            _scene.Pool.SetTagPlacementLimits(new[] { choice });

            GameObject existing = _scene.Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            existing.transform.SetParent(_scene.GeneratedRoot.transform);
            existing.AddComponent<GeneratedObjectMetadata>()
                .Initialize(PlacementType.Floor, null, standing);
            SceneObjectIndex generated = SceneObjectIndex.CollectGenerated(_scene.GeneratedRoot.transform);
            GenerationRequest request = _scene.CreateRequest(
                count: 2,
                targets: PlacementTarget.Floor | PlacementTarget.Wall,
                seed: 913);
            GenerationContext context = new(
                request,
                _scene.GeneratedRoot.transform,
                _scene.Area,
                0f,
                null,
                generated,
                SceneObjectIndex.Empty);

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { standing, wall, filler },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(context.Plan.GetAssetCount(filler), Is.EqualTo(2));
            Assert.That(context.Plan.GetAssetTagCount(coatRack), Is.Zero);
        }

        [Test]
        public void SharedTagCountReportsMissingRequiredVariant()
        {
            SemanticTag coatRack = CreateAssetTag("Impossible Coat Rack Choice");
            AssetDefinition wall = _scene.CreateAsset(
                "Wall-Only Coat Rack",
                PlacementType.Wall,
                Vector3.one * 0.25f);
            AssetDefinition filler = _scene.CreateAsset(
                "Floor-Only Office Filler",
                PlacementType.Floor,
                Vector3.one * 0.25f);
            wall.AddTag(coatRack);
            AssetPoolTagLimit choice = new();
            choice.Configure(coatRack, 1, 1);
            _scene.Pool.SetTagPlacementLimits(new[] { choice });
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(
                count: 2,
                targets: PlacementTarget.Floor,
                seed: 177));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { wall, filler },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.False);
            Assert.That(outcome.PlacedCount, Is.EqualTo(1));
            Assert.That(outcome.Message, Does.Contain("Impossible Coat Rack Choice 0/1"));
        }

        [Test]
        public void FixedSeedProducesSamePlanAfterCandidateCacheClear()
        {
            AssetDefinition asset = _scene.CreateAsset("Deterministic Floor");
            GenerationRequest request = _scene.CreateRequest(count: 5, seed: 9876);
            GenerationContext first = _scene.CreateContext(request);
            GenerationEngine.BuildPlan(first, new[] { asset }, NullDiagnosticsSink.Instance);
            Vector3[] firstPositions = first.Plan.Objects.Select(item => item.Candidate.Position).ToArray();
            Quaternion[] firstRotations = first.Plan.Objects.Select(item => item.Candidate.Rotation).ToArray();
            PlacementSolver.ClearCandidateCache();
            GenerationContext second = _scene.CreateContext(request);

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                second,
                new[] { asset },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(second.Plan.Objects.Select(item => item.Candidate.Position), Is.EqualTo(firstPositions));
            Assert.That(second.Plan.Objects.Select(item => item.Candidate.Rotation), Is.EqualTo(firstRotations));
        }

        [Test]
        public void SameRunAssetDependenciesUnlockAndPlanInOrder()
        {
            AssetDefinition monitor = _scene.CreateAsset("Monitor", size: Vector3.one * 0.25f);
            AssetDefinition keyboard = _scene.CreateAsset("Keyboard", size: Vector3.one * 0.25f);
            AssetDefinition mouse = _scene.CreateAsset("Mouse", size: Vector3.one * 0.25f);
            keyboard.AssetRelativePlacement.ConfigureAsset(
                monitor,
                AssetRelativeAnchorSource.GeneratedObjects,
                AssetRelativeSide.Any,
                0f,
                100f,
                AssetRelativeFacing.Any);
            mouse.AssetRelativePlacement.ConfigureAsset(
                keyboard,
                AssetRelativeAnchorSource.GeneratedObjects,
                AssetRelativeSide.Any,
                0f,
                100f,
                AssetRelativeFacing.Any);
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(count: 3, seed: 9281));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { mouse, keyboard, monitor },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(
                context.Plan.Objects.Select(item => item.Asset),
                Is.EqualTo(new[] { monitor, keyboard, mouse }));
        }

        [Test]
        public void CircularSameRunAssetDependenciesReportAnchorProblem()
        {
            AssetDefinition first = _scene.CreateAsset("First", size: Vector3.one * 0.25f);
            AssetDefinition second = _scene.CreateAsset("Second", size: Vector3.one * 0.25f);
            first.AssetRelativePlacement.ConfigureAsset(
                second,
                AssetRelativeAnchorSource.GeneratedObjects,
                AssetRelativeSide.Any,
                0f,
                2f,
                AssetRelativeFacing.Any);
            second.AssetRelativePlacement.ConfigureAsset(
                first,
                AssetRelativeAnchorSource.GeneratedObjects,
                AssetRelativeSide.Any,
                0f,
                2f,
                AssetRelativeFacing.Any);
            GenerationContext context = _scene.CreateContext(_scene.CreateRequest(count: 1));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { first, second },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.ShouldApply, Is.False);
            Assert.That(outcome.Message, Does.Contain("missing or circular asset-relative anchors"));
        }

        [Test]
        public void BalancedDistributionHonorsPerTargetBudgets()
        {
            AssetDefinition floor = _scene.CreateAsset("Balanced Floor", PlacementType.Floor);
            AssetDefinition inside = _scene.CreateAsset("Balanced Inside", PlacementType.InsideSpace);
            GenerationRequest request = _scene.CreateRequest(
                count: 6,
                targets: PlacementTarget.Floor | PlacementTarget.InsideSpace,
                distribution: TargetDistributionMode.Balanced);
            GenerationContext context = _scene.CreateContext(request);

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { floor, inside },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.IsComplete, Is.True, outcome.Message);
            Assert.That(
                context.Plan.Objects.Count(item => item.Candidate.PlacementType == PlacementType.Floor),
                Is.EqualTo(3));
            Assert.That(
                context.Plan.Objects.Count(item => item.Candidate.PlacementType == PlacementType.InsideSpace),
                Is.EqualTo(3));
        }

        [Test]
        public void BuildPlanFailsWhenNoAssetMatchesSelectedTarget()
        {
            AssetDefinition floor = _scene.CreateAsset("Floor Only", PlacementType.Floor);
            GenerationContext context = _scene.CreateContext(
                _scene.CreateRequest(targets: PlacementTarget.Wall));

            GenerationOutcome outcome = GenerationEngine.BuildPlan(
                context,
                new[] { floor },
                NullDiagnosticsSink.Instance);

            Assert.That(outcome.ShouldApply, Is.False);
            Assert.That(outcome.PlacedCount, Is.Zero);
            Assert.That(outcome.Message, Does.Contain("No selected placement target"));
        }

        private void CreateRelationAnchor(string name, AssetDefinition asset, Vector3 position)
        {
            GameObject anchorObject = _scene.CreateGameObject(name);
            anchorObject.transform.position = position;
            AssetRelationAnchor anchor = anchorObject.AddComponent<AssetRelationAnchor>();
            anchor.SetRepresentedAsset(asset);
            anchor.SetCustomBounds(true, Vector3.zero, Vector3.one);
        }

        private void CreateSupportedRelationAnchor(string name, AssetDefinition asset, Vector3 position)
        {
            GameObject anchorObject = _scene.CreateGameObject(name);
            anchorObject.transform.position = position;
            BoxCollider collider = anchorObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(2f, 0.1f, 1f);
            PlacementSurfaceDescriptor surface = anchorObject.AddComponent<PlacementSurfaceDescriptor>();
            AssetRelationAnchor anchor = anchorObject.AddComponent<AssetRelationAnchor>();
            anchor.SetRepresentedAsset(asset);
            anchor.SetSupportSurface(surface);
            anchor.SetCustomBounds(true, Vector3.zero, collider.size);
        }

        private SemanticTag CreateAssetTag(string name)
        {
            TagCategory category = _scene.Track(ScriptableObject.CreateInstance<TagCategory>());
            category.name = name + " Category";
            category.Initialize(categoryUsage: TagCategoryUsage.Asset);
            SemanticTag tag = _scene.Track(ScriptableObject.CreateInstance<SemanticTag>());
            tag.name = name;
            tag.Initialize(category);
            return tag;
        }
    }
}
