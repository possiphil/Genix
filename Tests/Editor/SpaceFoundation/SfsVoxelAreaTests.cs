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
