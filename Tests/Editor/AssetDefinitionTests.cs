using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Orientation;
using Genix.Semantics;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.SemanticsArea)]
    public sealed class AssetDefinitionTests
    {
        private GameObject _prefab;
        private AssetDefinition _asset;
        private TagCategory _category;
        private SemanticTag _tag;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("Prefab");
            _asset = ScriptableObject.CreateInstance<AssetDefinition>();
            _asset.Initialize(_prefab, new Vector3(2f, 3f, 4f), new Vector3(1f, 0f, -1f));
            _category = ScriptableObject.CreateInstance<TagCategory>();
            _category.Initialize();
            _tag = ScriptableObject.CreateInstance<SemanticTag>();
            _tag.Initialize(_category);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_tag);
            Object.DestroyImmediate(_category);
            Object.DestroyImmediate(_asset);
            Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void InitializeStoresPrefabBoundsAndOffset()
        {
            Assert.That(_asset.Prefab, Is.SameAs(_prefab));
            Assert.That(_asset.BoundsSize, Is.EqualTo(new Vector3(2f, 3f, 4f)));
            Assert.That(_asset.BoundsCenterOffset, Is.EqualTo(new Vector3(1f, 0f, -1f)));
            Assert.That(_asset.Footprint, Is.EqualTo(new Vector2(2f, 4f)));
        }

        [Test]
        public void SetBoundsSizeClampsEveryAxis()
        {
            _asset.SetBoundsSize(new Vector3(-1f, 0f, 0.005f));

            Assert.That(_asset.BoundsSize, Is.EqualTo(Vector3.one * 0.01f));
        }

        [Test]
        public void BoundsCenterAndSurfaceLimitsExposeSanitizedValues()
        {
            _asset.SetBoundsCenterOffset(new Vector3(3f, 2f, 1f));
            SerializedObject serializedAsset = new(_asset);
            serializedAsset.FindProperty("maxSurfaceHeightDifference").floatValue = -2f;
            serializedAsset.FindProperty("minSurfaceSupport").floatValue = 2f;
            serializedAsset.FindProperty("surfaceSinkOffset").floatValue = -3f;
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(_asset.BoundsCenterOffset, Is.EqualTo(new Vector3(3f, 2f, 1f)));
            Assert.That(_asset.MaxSurfaceHeightDifference, Is.Zero);
            Assert.That(_asset.MinSurfaceSupport, Is.EqualTo(1f));
            Assert.That(_asset.SurfaceSinkOffset, Is.Zero);
        }

        private static AssetDefinition CreateTemporaryAsset(
            string name,
            PlacementType placementType,
            OrientationMode orientationMode)
        {
            GameObject prefab = new(name + " Prefab");
            AssetDefinition asset = ScriptableObject.CreateInstance<AssetDefinition>();
            asset.name = name;
            asset.Initialize(prefab, Vector3.one);

            SerializedObject serializedAsset = new(asset);
            serializedAsset.FindProperty("placementType").enumValueIndex = (int)placementType;
            serializedAsset.FindProperty("orientationMode").enumValueIndex = (int)orientationMode;
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static void DestroyTemporaryAsset(AssetDefinition asset)
        {
            if (!asset)
                return;

            GameObject prefab = asset.Prefab;
            Object.DestroyImmediate(asset);
            if (prefab)
                Object.DestroyImmediate(prefab);
        }
    }
}
