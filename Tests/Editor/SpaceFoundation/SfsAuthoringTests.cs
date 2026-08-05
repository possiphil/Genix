using System.Collections.Generic;
using System.Linq;
using Genix.SpaceFoundation.Editor;
using NUnit.Framework;
using SpaceFoundationSystem;
using UnityEditor;
using UnityEngine;

namespace Genix.Tests.SpaceFoundation
{
    [Category("Genix.Preset.Quick")]
    [Category("Genix.Preset.Full")]
    [Category("Genix.Area.Spatial")]
    public sealed class SfsAuthoringTests
    {
        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object value in _objects)
            {
                if (value)
                    Object.DestroyImmediate(value);
            }

            _objects.Clear();
        }

        [Test]
        public void WorldSizesRoundUpWithoutShrinkingRequestedInterior()
        {
            Vector3Int cells = SfsAuthoringPlanner.WorldSizeToCells(new Vector3(10f, 4f, 11f), 3f);

            Assert.That(cells, Is.EqualTo(new Vector3Int(4, 2, 4)));
            Assert.That((Vector3)cells * 3f, Is.EqualTo(new Vector3(12f, 6f, 12f)));
        }

        [Test]
        public void BoundedLocationUsesExactVoxelCountsAndSixBoundaryVolumes()
        {
            SfsAuthoringRequest request = CreateRequest(SfsAuthoringLayoutType.BoundedLocation);
            request.SizeMode = SfsAuthoringSizeMode.VoxelCounts;
            request.VoxelCounts = new Vector3Int(10, 5, 8);

            bool created = SfsAuthoringPlanner.TryCreate(request, 2f, out SfsAuthoringPlan plan, out string error);

            Assert.That(created, Is.True, error);
            Assert.That(plan.ActualSize, Is.EqualTo(new Vector3(20f, 10f, 16f)));
            Assert.That(plan.InteriorVolumes, Has.Count.EqualTo(1));
            Assert.That(plan.Delimiters, Has.Count.EqualTo(6));
            Assert.That(plan.Anchors, Has.Count.EqualTo(1));
            Assert.That(plan.InteriorVolumes[0].Size, Is.EqualTo(request.VoxelCounts));
            Assert.That(VolumesOverlap(plan.InteriorVolumes[0], plan.Delimiters[0]), Is.False);
        }

        [Test]
        public void BoundedWorldSizeReportsSnappedActualCenterAndRoundedSize()
        {
            SfsAuthoringRequest request = CreateRequest(SfsAuthoringLayoutType.BoundedLocation);
            request.SizeMode = SfsAuthoringSizeMode.WorldUnits;
            request.Center = new Vector3(0.6f, 0f, -0.6f);
            request.WorldSize = new Vector3(10f, 10f, 10f);

            bool created = SfsAuthoringPlanner.TryCreate(request, 3f, out SfsAuthoringPlan plan, out string error);

            Assert.That(created, Is.True, error);
            Assert.That(plan.ActualSize, Is.EqualTo(Vector3.one * 12f));
            Assert.That(Vector3.Distance(plan.RequestedCenter, plan.ActualCenter), Is.LessThanOrEqualTo(3f * 0.8661f));
        }

        private SpaceFoundationSystem.SpaceFoundation CreateFoundation(float voxelSize)
        {
            GameObject gameObject = new("SFS Authoring Test Foundation");
            _objects.Add(gameObject);
            SpaceFoundationSystem.SpaceFoundation foundation = gameObject.AddComponent<SpaceFoundationSystem.SpaceFoundation>();
            foundation.voxelSize = voxelSize;
            return foundation;
        }

        private static SfsAuthoringRequest CreateRequest(SfsAuthoringLayoutType layoutType)
        {
            return new SfsAuthoringRequest
            {
                Name = "Test Layout",
                LayoutType = layoutType,
                Center = Vector3.zero,
                WorldSize = new Vector3(10f, 4f, 10f),
                VoxelCounts = new Vector3Int(10, 4, 10),
                UniformRoomCells = new Vector3Int(10, 4, 10),
                GridCounts = Vector3Int.one,
                SeparatorCells = Vector3Int.one,
                FootprintDimensions = new Vector2Int(4, 4),
                FootprintTileCells = new Vector2Int(2, 2),
                FootprintHeightCells = 4
            };
        }

        private static void Set(List<int> target, params int[] values)
        {
            target.Clear();
            target.AddRange(values);
        }

        private static bool VolumesOverlap(SfsAuthoringCellVolume first, SfsAuthoringCellVolume second)
        {
            Vector3Int firstMax = first.Min + first.Size - Vector3Int.one;
            Vector3Int secondMax = second.Min + second.Size - Vector3Int.one;
            return first.Min.x <= secondMax.x && firstMax.x >= second.Min.x &&
                   first.Min.y <= secondMax.y && firstMax.y >= second.Min.y &&
                   first.Min.z <= secondMax.z && firstMax.z >= second.Min.z;
        }

        private static IEnumerable<Vector3Int> EnumerateCells(IEnumerable<SfsAuthoringCellVolume> volumes)
        {
            HashSet<Vector3Int> cells = new();
            foreach (SfsAuthoringCellVolume volume in volumes)
            for (int z = 0; z < volume.Size.z; z++)
            for (int y = 0; y < volume.Size.y; y++)
            for (int x = 0; x < volume.Size.x; x++)
                cells.Add(volume.Min + new Vector3Int(x, y, z));
            return cells;
        }
    }
}
