using System;
using System.Collections.Generic;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Placement;
using Genix.Sampling;
using Genix.Sampling.ClusterSampling;
using Genix.Sampling.GridSampling;
using Genix.Sampling.PoissonSampling;
using Genix.Semantics;
using Genix.Styles;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.PlacementArea)]
    public sealed class PlacementPipelineTests
    {
        private readonly List<UnityEngine.Object> _objects = new();
        private GameObject _areaRoot;
        private GameObject _generatedRoot;
        private AssetPool _pool;
        private StubAreaSource _areaSource;
        private PlacementArea _area;

        [SetUp]
        public void SetUp()
        {
            _areaRoot = CreateGameObject("Area Root");
            _generatedRoot = CreateGameObject("Generated Root");
            _pool = ScriptableObject.CreateInstance<AssetPool>();
            _pool.Initialize("Pool", AssetPoolMode.Static);
            _objects.Add(_pool);
            _areaSource = new StubAreaSource(_areaRoot.transform);
            AreaBuildSettings areaSettings = new(
                AreaDecompositionMode.Precise,
                ~0,
                surfaceDiscoveryMode: SurfaceDiscoveryMode.SfsBoundaries);
            _area = new PlacementArea(
                new SpatialSourceInfo("Test", "Area", "placement-tests"),
                new Bounds(new Vector3(0f, 2.5f, 0f), new Vector3(10f, 5f, 10f)),
                new[] { SurfaceRegion.CreateFloor("Floor", -5f, 5f, -5f, 5f, 0f) },
                new[]
                {
                    SurfaceRegion.CreateWall(
                        "Wall",
                        new Vector3(-5f, 0f, -5f),
                        new Vector3(5f, 0f, -5f),
                        5f,
                        Vector3.forward)
                },
                settings: areaSettings,
                ceilingRegions: new[] { SurfaceRegion.CreateCeiling("Ceiling", -5f, 5f, -5f, 5f, 5f) });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object value in _objects)
            {
                if (value)
                    UnityEngine.Object.DestroyImmediate(value);
            }

            _objects.Clear();
            PlacementSolver.ClearCandidateCache();
            PlacementSolver.ClearSceneObjectCache();
        }

        [Test]
        public void CandidateFactoryRaisesFloorAssetByHalfItsHeight()
        {
            AssetDefinition asset = CreateAsset("Floor", PlacementType.Floor, new Vector3(2f, 4f, 2f));
            GenerationContext context = CreateContext(SamplingAlgorithm.Random);
            CandidateSeed seed = new(Vector3.zero, Quaternion.identity, surfaceNormal: Vector3.up, placementType: PlacementType.Floor);

            PlacementCandidate candidate = CandidateFactory.Create(seed, context, asset, 0, 1, 0f);

            Assert.That(candidate.Position, Is.EqualTo(new Vector3(0f, 2f, 0f)));
            Assert.That(candidate.SurfaceNormal, Is.EqualTo(Vector3.up));
            Assert.That(candidate.PlacementType, Is.EqualTo(PlacementType.Floor));
        }

        [Test]
        public void CandidateFactoryOffsetsWallByDepthAndPlacementHeight()
        {
            AssetDefinition asset = CreateAsset("Wall", PlacementType.Wall, new Vector3(2f, 3f, 4f));
            SetSerialized(asset, "placementHeight", 1.5f);
            GenerationContext context = CreateContext(SamplingAlgorithm.Random, PlacementTarget.Wall);
            CandidateSeed seed = new(
                new Vector3(1f, 2f, 3f),
                Quaternion.identity,
                surfaceNormal: Vector3.back,
                placementType: PlacementType.Wall);

            PlacementCandidate candidate = CandidateFactory.Create(seed, context, asset, 0, 1, 0f);

            Assert.That(candidate.Position, Is.EqualTo(new Vector3(1f, 3.5f, 1f)));
            Assert.That(Vector3.Dot(candidate.Rotation * Vector3.up, Vector3.back), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Vector3.Dot(candidate.Rotation * Vector3.forward, Vector3.back), Is.EqualTo(0f).Within(0.0001f));
        }

        [TestCase(PlacementType.Wall, 1)]
        [TestCase(PlacementType.Floor, 8)]
        [TestCase(PlacementType.InsideSpace, 8)]
        public void RotationAttemptCountMatchesPlacementPolicy(PlacementType placementType, int expected)
        {
            AssetDefinition asset = CreateAsset("Asset", placementType, Vector3.one);
            GenerationContext context = CreateContext(SamplingAlgorithm.Random, ToTarget(placementType));

            Assert.That(CandidateFactory.GetRotationAttemptCount(context, asset, placementType), Is.EqualTo(expected));
        }

        private GenerationContext CreateContext(
            SamplingAlgorithm algorithm,
            PlacementTarget targets = PlacementTarget.Floor,
            float poissonDistance = 1f,
            RelativePlacementSettings relativePlacement = null,
            PlacementSettings placementSettings = default,
            SceneObjectIndex fixedObjects = null,
            SceneObjectIndex generatedObjects = null,
            PlacementArea area = null)
        {
            StyleSettings style = new(
                string.Empty,
                algorithm,
                placementSettings,
                new CandidateSettings(2, 1, false),
                new GridSettings(1f, 0f),
                new ClusterSettings(2, 1f),
                new PoissonSettings(poissonDistance, 30));
            GenerationRequest request = new(
                _areaSource,
                _pool,
                10,
                targets,
                TargetDistributionMode.Random,
                TargetDistributionWeights.Default,
                style,
                default,
                relativePlacement,
                useFixedSeed: true,
                randomSeed: 123);
            return new GenerationContext(
                request,
                _generatedRoot.transform,
                area ?? _area,
                0f,
                null,
                generatedObjects ?? SceneObjectIndex.Empty,
                fixedObjects ?? SceneObjectIndex.Empty);
        }

        private AssetDefinition CreateAsset(string name, PlacementType placementType, Vector3 size)
        {
            GameObject prefab = CreateGameObject(name + " Prefab");
            AssetDefinition asset = ScriptableObject.CreateInstance<AssetDefinition>();
            asset.name = name;
            asset.Initialize(prefab, size);
            SetSerialized(asset, "placementType", placementType);
            _pool.AddStaticAsset(asset);
            _objects.Add(asset);
            return asset;
        }

        private GameObject CreateGameObject(string name)
        {
            GameObject value = new(name);
            _objects.Add(value);
            return value;
        }

        private GameObject CreateFixedBox(string name, Vector3 position)
        {
            GameObject value = CreateGameObject(name);
            value.transform.position = position;
            value.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            return value;
        }

        private static PlacementCandidate FloorCandidate(Vector3 surfacePosition) => new(
            surfacePosition + Vector3.up * 0.5f,
            Quaternion.identity,
            surfaceNormal: Vector3.up,
            placementType: PlacementType.Floor);

        private static PlacementTarget ToTarget(PlacementType placementType) => placementType switch
        {
            PlacementType.Wall => PlacementTarget.Wall,
            PlacementType.Ceiling => PlacementTarget.Ceiling,
            PlacementType.InsideSpace => PlacementTarget.InsideSpace,
            _ => PlacementTarget.Floor
        };

        private static void SetSerialized<T>(AssetDefinition asset, string propertyName, T value)
        {
            SerializedObject serialized = new(asset);
            SerializedProperty property = serialized.FindProperty(propertyName);

            switch (value)
            {
                case Enum enumValue:
                    property.enumValueIndex = Convert.ToInt32(enumValue);
                    break;
                case float floatValue:
                    property.floatValue = floatValue;
                    break;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class StubAreaSource : IAreaSource
        {
            public SpatialSourceInfo SourceInfo { get; } = new("Test", "Area", "placement-tests");
            public Transform ParentTransform { get; }
            public IReadOnlyList<SemanticTag> SemanticTags => Array.Empty<SemanticTag>();
            public IReadOnlyList<TagCategory> AnyTagCategories => Array.Empty<TagCategory>();

            public StubAreaSource(Transform parentTransform)
            {
                ParentTransform = parentTransform;
            }

            public bool IsSourceCollider(Collider collider) => false;

            public bool TryBuildArea(AreaBuildSettings settings, out PlacementArea area, out string error)
            {
                area = null;
                error = "Not used.";
                return false;
            }
        }
    }
}
