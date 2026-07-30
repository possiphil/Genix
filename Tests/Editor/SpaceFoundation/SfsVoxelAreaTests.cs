using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Diagnostics;
using Genix.SpaceFoundation.Editor;
using NUnit.Framework;
using UnityEngine;
using SfsAnchor = SpaceFoundationSystem.Anchor;
using SfsFoundation = SpaceFoundationSystem.SpaceFoundation;
using SfsSpace = SpaceFoundationSystem.Space;

namespace Genix.Tests.SpaceFoundation
{
    [Category("Genix.Preset.Quick")]
    [Category("Genix.Preset.Full")]
    [Category("Genix.Area.Spatial")]
    public sealed class SfsVoxelAreaTests
    {
        private readonly List<UnityEngine.Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object value in _objects)
            {
                if (value)
                    UnityEngine.Object.DestroyImmediate(value);
            }

            _objects.Clear();
        }

        [Test]
        public void FloodFillIncludesOwnedBoundaryButDoesNotCrossForeignBoundary()
        {
            const string anchorId = "target";
            Dictionary<Vector3Int, string> borderOwners = new()
            {
                [new Vector3Int(-1, 0, 0)] = anchorId,
                [new Vector3Int(1, 0, 0)] = "other"
            };
            VoxelBounds bounds = new(new Vector3Int(-1, 0, 0), new Vector3Int(1, 0, 0));

            HashSet<Vector3Int> result = VoxelFloodFill.Fill(
                Vector3Int.zero,
                anchorId,
                borderOwners,
                bounds);

            Assert.That(result.Contains(Vector3Int.zero), Is.True);
            Assert.That(result.Contains(new Vector3Int(-1, 0, 0)), Is.True);
            Assert.That(result.Contains(new Vector3Int(1, 0, 0)), Is.False);
        }

        [Test]
        public void InteriorSeedSearchReturnsUnownedCellAdjacentToTargetBoundary()
        {
            const string anchorId = "target";
            Vector3Int border = Vector3Int.zero;
            Dictionary<Vector3Int, string> borderOwners = new()
            {
                [border] = anchorId
            };
            VoxelBounds bounds = new(Vector3Int.one * -1, Vector3Int.one);

            bool found = VoxelFloodFill.TryFindInteriorSeed(
                new[] { border },
                anchorId,
                borderOwners,
                bounds,
                out Vector3Int seed);

            Assert.That(found, Is.True);
            Assert.That(bounds.Contains(seed), Is.True);
            Assert.That(borderOwners.ContainsKey(seed), Is.False);
            Assert.That((seed - border).sqrMagnitude, Is.EqualTo(1));
        }

        [Test]
        public void AdjacentCellsExposeOnlyOuterWallsAndMergeCollinearFaces()
        {
            VoxelCellMask mask = new(new[]
            {
                Vector3Int.zero,
                Vector3Int.right
            });

            VoxelSurfaceExtractor.VoxelSurfaceExtraction extraction =
                VoxelSurfaceExtractor.ExtractSurfaces(mask, 2f, true, true, true);

            Assert.That(extraction.FloorCells.Count, Is.EqualTo(2));
            Assert.That(extraction.CeilingCells.Count, Is.EqualTo(2));
            Assert.That(extraction.WallRegions.Count, Is.EqualTo(4));
            Assert.That(
                extraction.WallRegions.Count(region =>
                    Mathf.Approximately(Vector3.Distance(region.WallStart, region.WallEnd), 4f)),
                Is.EqualTo(2));
        }

        [Test]
        public void SurfaceExtractionHonorsRequestedKinds()
        {
            VoxelCellMask mask = new(new[] { Vector3Int.zero });

            VoxelSurfaceExtractor.VoxelSurfaceExtraction extraction =
                VoxelSurfaceExtractor.ExtractSurfaces(mask, 1f, false, true, false);

            Assert.That(extraction.FloorCells, Is.Empty);
            Assert.That(extraction.CeilingCells, Is.EquivalentTo(new[] { Vector3Int.zero }));
            Assert.That(extraction.WallRegions, Is.Empty);
        }

        [Test]
        public void PersistentCacheKeyIsIndependentOfBorderDictionaryOrder()
        {
            SfsFoundation foundation = CreateFoundation();
            Dictionary<Vector3Int, string> firstBorders = new()
            {
                [Vector3Int.zero] = "target",
                [Vector3Int.right] = "target",
                [Vector3Int.up] = "other"
            };
            Dictionary<Vector3Int, string> reversedBorders = firstBorders
                .Reverse()
                .ToDictionary(entry => entry.Key, entry => entry.Value);

            PersistentSubspaceCacheKey first = CreateCacheKey(foundation, firstBorders);
            PersistentSubspaceCacheKey reversed = CreateCacheKey(foundation, reversedBorders);

            Assert.That(first, Is.EqualTo(reversed));
            Assert.That(first.ToStableString(), Is.EqualTo(reversed.ToStableString()));
        }

        [Test]
        public void PersistentCacheKeyChangesWithVoxelSize()
        {
            SfsFoundation foundation = CreateFoundation();
            Dictionary<Vector3Int, string> borders = new() { [Vector3Int.zero] = "target" };
            foundation.voxelSize = 1f;
            PersistentSubspaceCacheKey first = CreateCacheKey(foundation, borders);
            foundation.voxelSize = 2f;
            PersistentSubspaceCacheKey second = CreateCacheKey(foundation, borders);

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void PersistentCacheKeyChangesWithBorderOwnership()
        {
            SfsFoundation foundation = CreateFoundation();
            PersistentSubspaceCacheKey first = CreateCacheKey(
                foundation,
                new Dictionary<Vector3Int, string> { [Vector3Int.zero] = "target" });
            PersistentSubspaceCacheKey second = CreateCacheKey(
                foundation,
                new Dictionary<Vector3Int, string> { [Vector3Int.zero] = "other" });

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void PreciseAreaDecompositionPreservesMissingCells()
        {
            HashSet<Vector3Int> cells = new()
            {
                new Vector3Int(0, 0, 0),
                new Vector3Int(1, 0, 0),
                new Vector3Int(0, 0, 1)
            };

            List<SurfaceRegion> regions = AreaDecomposer.CreateHorizontalRegions(
                cells,
                2f,
                AreaDecompositionMode.Precise,
                SurfaceKind.Floor);

            Assert.That(regions, Has.Count.EqualTo(2));
            Assert.That(regions.Any(region => region.ContainsXZ(new Vector3(3f, 0f, 3f))), Is.False);
            Assert.That(regions.Sum(region => region.Bounds.size.x * region.Bounds.size.z), Is.EqualTo(12f).Within(0.001f));
        }

        [Test]
        public void FastAreaDecompositionUsesOneBoundingRegionPerLayer()
        {
            HashSet<Vector3Int> cells = new()
            {
                new Vector3Int(0, 0, 0),
                new Vector3Int(1, 0, 0),
                new Vector3Int(0, 0, 1)
            };

            List<SurfaceRegion> regions = AreaDecomposer.CreateHorizontalRegions(
                cells,
                2f,
                AreaDecompositionMode.Fast,
                SurfaceKind.Floor);

            Assert.That(regions, Has.Count.EqualTo(1));
            Assert.That(regions[0].ContainsXZ(new Vector3(3f, 0f, 3f)), Is.True);
            Assert.That(regions[0].VoxelLayer, Is.EqualTo(0));
        }

        [Test]
        public void CeilingDecompositionUsesTopOfVoxelLayer()
        {
            List<SurfaceRegion> regions = AreaDecomposer.CreateHorizontalRegions(
                new HashSet<Vector3Int> { new(2, 3, 4) },
                2f,
                AreaDecompositionMode.Precise,
                SurfaceKind.Ceiling);

            Assert.That(regions, Has.Count.EqualTo(1));
            Assert.That(regions[0].SurfaceY, Is.EqualTo(8f));
            Assert.That(regions[0].Normal, Is.EqualTo(Vector3.down));
            Assert.That(regions[0].VoxelLayer, Is.EqualTo(3));
        }

        [Test]
        public void SubspaceCacheAssetRoundTripsCompressedCellsAndHonorsMinimumCount()
        {
            SfsSubspaceCacheAsset cache = ScriptableObject.CreateInstance<SfsSubspaceCacheAsset>();
            _objects.Add(cache);
            HashSet<Vector3Int> cells = new()
            {
                new Vector3Int(-2, 1, 4),
                new Vector3Int(-1, 1, 4),
                new Vector3Int(0, 1, 4),
                new Vector3Int(5, 2, -3)
            };

            cache.Store("subspace", cells, maxEntries: 4, maxCells: 100);

            Assert.That(cache.TryGet("subspace", 4, out HashSet<Vector3Int> restored), Is.True);
            Assert.That(restored, Is.EquivalentTo(cells));
            Assert.That(cache.TryGet("subspace", 5, out _), Is.False);
        }

        [Test]
        public void SubspaceCacheAssetEvictsOldestEntryAtCapacity()
        {
            SfsSubspaceCacheAsset cache = ScriptableObject.CreateInstance<SfsSubspaceCacheAsset>();
            _objects.Add(cache);

            cache.Store("first", new HashSet<Vector3Int> { Vector3Int.zero }, 1, 10);
            cache.Store("second", new HashSet<Vector3Int> { Vector3Int.one }, 1, 10);

            Assert.That(cache.Contains("first", 1), Is.False);
            Assert.That(cache.Contains("second", 1), Is.True);
        }

        [Test]
        public void SubspaceCacheAssetHonorsCellBudgetAndClear()
        {
            SfsSubspaceCacheAsset cache = ScriptableObject.CreateInstance<SfsSubspaceCacheAsset>();
            _objects.Add(cache);
            HashSet<Vector3Int> cells = new() { Vector3Int.zero, Vector3Int.one };

            cache.Store("oversized", cells, maxEntries: 4, maxCells: 1);
            Assert.That(cache.Contains("oversized", 1), Is.False);

            cache.Store("kept", new HashSet<Vector3Int> { Vector3Int.zero }, 4, 1);
            cache.Clear();
            Assert.That(cache.Contains("kept", 1), Is.False);
        }

        [Test]
        public void InvalidPersistentCacheKeyIsRejectedWithoutCreatingAssets()
        {
            PersistentSubspaceCacheKey invalid = default;

            Assert.That(invalid.IsValid, Is.False);
            Assert.That(PersistentSubspaceCache.Contains(invalid, 1), Is.False);
            Assert.That(PersistentSubspaceCache.TryGet(invalid, 1, out _), Is.False);
            Assert.That(
                PersistentSubspaceCache.Store(invalid, new HashSet<Vector3Int> { Vector3Int.zero }),
                Is.EqualTo(PersistentSubspaceCacheStoreResult.NotStored));
        }

        private SfsFoundation CreateFoundation()
        {
            GameObject value = CreateGameObject("SFS Cache Key Test");
            return value.AddComponent<SfsFoundation>();
        }

        private SfsSpace CreateSpace(float voxelSize)
        {
            SfsFoundation foundation = CreateFoundation();
            foundation.voxelSize = voxelSize;
            GameObject value = new("SFS Space Test");
            value.transform.SetParent(foundation.transform);
            value.AddComponent<MeshCollider>();
            _objects.Add(value);
            return value.AddComponent<SfsSpace>();
        }

        private GameObject CreateGameObject(string name)
        {
            GameObject value = new(name);
            _objects.Add(value);
            return value;
        }

        private static PlacementArea CreateSimpleArea(string id, AreaBuildSettings settings)
        {
            return new PlacementArea(
                new SpatialSourceInfo("SFS", id, id),
                new Bounds(Vector3.zero, Vector3.one),
                new[] { SurfaceRegion.CreateFloor(id, -0.5f, 0.5f, -0.5f, 0.5f, -0.5f) },
                null,
                null,
                1f,
                settings);
        }

        private static PersistentSubspaceCacheKey CreateCacheKey(
            SfsFoundation foundation,
            Dictionary<Vector3Int, string> borderOwners)
        {
            List<Vector3Int> borders = borderOwners.Keys.ToList();
            VoxelBounds bounds = VoxelBounds.From(borders);
            PersistentSubspaceData data = new(
                foundation,
                "target",
                borderOwners,
                borders,
                borders[0],
                bounds);
            return PersistentSubspaceCacheKey.Create(data);
        }
    }
}
