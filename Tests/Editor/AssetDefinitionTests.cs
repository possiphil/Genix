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

        [Test]
        public void AddTagIsIdempotentAndRemoveTagRestoresEmptyState()
        {
            _asset.AddTag(_tag);
            _asset.AddTag(_tag);

            Assert.That(_asset.SemanticTags, Is.EqualTo(new[] { _tag }));
            Assert.That(_asset.HasTag(_tag), Is.True);

            _asset.RemoveTag(_tag);
            Assert.That(_asset.HasTag(_tag), Is.False);
        }

        [Test]
        public void HasAnyTagTreatsEmptyRequirementsAsMatch()
        {
            Assert.That(_asset.HasAnyTag(null), Is.True);
            Assert.That(_asset.HasAnyTag(System.Array.Empty<SemanticTag>()), Is.True);
        }

        [Test]
        public void HasAnyTagRequiresAtLeastOneMatchingNonEmptyRequirement()
        {
            TagCategory otherCategory = ScriptableObject.CreateInstance<TagCategory>();
            SemanticTag otherTag = ScriptableObject.CreateInstance<SemanticTag>();
            otherCategory.Initialize();
            otherTag.Initialize(otherCategory);

            try
            {
                _asset.AddTag(_tag);
                Assert.That(_asset.HasAnyTag(new[] { otherTag, _tag }), Is.True);
                Assert.That(_asset.HasAnyTag(new[] { otherTag }), Is.False);
                Assert.That(_asset.HasAnyTagCategory(_category), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(otherTag);
                Object.DestroyImmediate(otherCategory);
            }
        }

        [Test]
        public void HasTagInCategoryUsesTagCategory()
        {
            _asset.AddTag(_tag);

            Assert.That(_asset.HasTagInCategory(_category), Is.True);
            Assert.That(_asset.HasTagInCategory(null), Is.False);
        }

        [Test]
        public void AssetCatalogKeepsDistinctValidEntries()
        {
            AssetCatalog catalog = ScriptableObject.CreateInstance<AssetCatalog>();
            AssetPool pool = ScriptableObject.CreateInstance<AssetPool>();

            try
            {
                catalog.SetAssets(new[] { _asset, _asset, null });
                catalog.SetTags(new[] { _tag, _tag, null });
                catalog.SetCategories(new[] { _category, _category, null });
                catalog.SetAssetPools(new[] { pool, pool, null });

                Assert.That(catalog.Assets, Is.EqualTo(new[] { _asset }));
                Assert.That(catalog.Tags, Is.EqualTo(new[] { _tag }));
                Assert.That(catalog.Categories, Is.EqualTo(new[] { _category }));
                Assert.That(catalog.AssetPools, Is.EqualTo(new[] { pool }));
            }
            finally
            {
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void AssetCatalogAddMethodsAreIdempotent()
        {
            AssetCatalog catalog = ScriptableObject.CreateInstance<AssetCatalog>();
            AssetPool pool = ScriptableObject.CreateInstance<AssetPool>();

            try
            {
                catalog.AddAsset(_asset);
                catalog.AddAsset(_asset);
                catalog.AddTag(_tag);
                catalog.AddTag(_tag);
                catalog.AddCategory(_category);
                catalog.AddCategory(_category);
                catalog.AddAssetPool(pool);
                catalog.AddAssetPool(pool);

                Assert.That(catalog.Assets, Has.Count.EqualTo(1));
                Assert.That(catalog.Tags, Has.Count.EqualTo(1));
                Assert.That(catalog.Categories, Has.Count.EqualTo(1));
                Assert.That(catalog.AssetPools, Has.Count.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CatalogCleanupRemovesDestroyedReferencesFromNestedAssetsAndPools()
        {
            AssetCatalog catalog = ScriptableObject.CreateInstance<AssetCatalog>();
            AssetPool pool = ScriptableObject.CreateInstance<AssetPool>();
            AssetDefinition temporary = CreateTemporaryAsset("Temporary", PlacementType.Floor, OrientationMode.None);
            SemanticTag temporaryTag = ScriptableObject.CreateInstance<SemanticTag>();
            temporaryTag.Initialize(_category);
            temporary.AddTag(temporaryTag);
            pool.AddStaticAsset(temporary);
            catalog.SetAssets(new[] { temporary });
            catalog.SetTags(new[] { temporaryTag });
            catalog.SetCategories(new[] { _category });
            catalog.SetAssetPools(new[] { pool });

            Object.DestroyImmediate(temporaryTag);
            DestroyTemporaryAsset(temporary);
            catalog.RemoveMissingReferences();

            Assert.That(catalog.Assets, Is.Empty);
            Assert.That(catalog.Tags, Is.Empty);
            Assert.That(pool.StaticAssets, Is.Empty);
            Object.DestroyImmediate(pool);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void SemanticTagCanMoveBetweenCategories()
        {
            TagCategory other = ScriptableObject.CreateInstance<TagCategory>();
            other.Initialize();

            try
            {
                _tag.name = "Forest";
                _tag.SetCategory(other);

                Assert.That(_tag.DisplayName, Is.EqualTo("Forest"));
                Assert.That(_tag.Category, Is.SameAs(other));
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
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
