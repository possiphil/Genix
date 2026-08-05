using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Genix.SpaceFoundation.Editor
{
    /// <summary>Converts authoring requests into deterministic voxel-cell geometry without modifying a Unity scene.</summary>
    internal static class SfsAuthoringPlanner
    {
        private const int MaxAxisCells = 100000;
        private const int MaxGridLocations = 10000;

        public static Vector3Int WorldSizeToCells(Vector3 worldSize, float voxelSize)
        {
            return new Vector3Int(
                Mathf.Max(1, Mathf.CeilToInt(worldSize.x / voxelSize)),
                Mathf.Max(1, Mathf.CeilToInt(worldSize.y / voxelSize)),
                Mathf.Max(1, Mathf.CeilToInt(worldSize.z / voxelSize)));
        }

        private static bool TryCreateBounded(
            SfsAuthoringRequest request,
            float voxelSize,
            out SfsAuthoringPlan plan,
            out string error)
        {
            Vector3Int cells = ResolveBoundedCells(request, voxelSize);
            if (!ValidateCells(cells, out error))
            {
                plan = null;
                return false;
            }

            Vector3Int start = CenteredStart(request.Center, cells, voxelSize);
            plan = CreateBasePlan(request, voxelSize, cells);
            AddOuterShell(plan, start, cells, "Boundary");
            AddLocation(plan, request, start, cells, "Location 1", plan.Name, voxelSize);
            SetActualMetrics(plan, start, cells, voxelSize);
            error = string.Empty;
            return true;
        }

        private static SfsAuthoringPlan CreateBasePlan(
            SfsAuthoringRequest request,
            float voxelSize,
            Vector3Int totalCells)
        {
            return new SfsAuthoringPlan
            {
                Name = string.IsNullOrWhiteSpace(request.Name) ? "SFS Layout" : request.Name.Trim(),
                LayoutType = request.LayoutType,
                VoxelSize = voxelSize,
                RequestedCenter = request.Center,
                RequestedSize = request.LayoutType == SfsAuthoringLayoutType.BoundedLocation
                    ? request.SizeMode == SfsAuthoringSizeMode.VoxelCounts
                        ? (Vector3)request.VoxelCounts * voxelSize
                        : request.WorldSize
                    : (Vector3)totalCells * voxelSize
            };
        }

        private static void AddLocation(
            SfsAuthoringPlan plan,
            SfsAuthoringRequest request,
            Vector3Int min,
            Vector3Int size,
            string interiorName,
            string anchorName,
            float voxelSize)
        {
            plan.InteriorVolumes.Add(new SfsAuthoringCellVolume(interiorName, min, size));
            Vector3Int anchorCell = min + new Vector3Int(
                (size.x - 1) / 2,
                (size.y - 1) / 2,
                (size.z - 1) / 2);
            float autoRange = ((Vector3)size * voxelSize).magnitude * 0.5f + voxelSize * 2f;
            plan.Anchors.Add(new SfsAuthoringAnchorPlan(
                anchorName,
                anchorCell,
                ResolveAnchorRange(request, autoRange)));
            plan.LocationCount++;
        }

        private static void AddOuterShell(
            SfsAuthoringPlan plan,
            Vector3Int min,
            Vector3Int size,
            string prefix)
        {
            Vector3Int outerMin = min - Vector3Int.one;
            Vector3Int outerSize = size + Vector3Int.one * 2;
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Left", outerMin, new Vector3Int(1, outerSize.y, outerSize.z)));
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Right", new Vector3Int(min.x + size.x, outerMin.y, outerMin.z), new Vector3Int(1, outerSize.y, outerSize.z)));
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Bottom", outerMin, new Vector3Int(outerSize.x, 1, outerSize.z)));
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Top", new Vector3Int(outerMin.x, min.y + size.y, outerMin.z), new Vector3Int(outerSize.x, 1, outerSize.z)));
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Back", outerMin, new Vector3Int(outerSize.x, outerSize.y, 1)));
            plan.Delimiters.Add(new SfsAuthoringCellVolume($"{prefix} Front", new Vector3Int(outerMin.x, outerMin.y, min.z + size.z), new Vector3Int(outerSize.x, outerSize.y, 1)));
        }

        private static Vector3Int ResolveBoundedCells(SfsAuthoringRequest request, float voxelSize)
        {
            return request.SizeMode == SfsAuthoringSizeMode.VoxelCounts
                ? request.VoxelCounts
                : WorldSizeToCells(request.WorldSize, voxelSize);
        }

        private static Vector3Int CenteredStart(Vector3 center, Vector3Int totalCells, float voxelSize)
        {
            return new Vector3Int(
                Mathf.RoundToInt(center.x / voxelSize - (totalCells.x - 1) * 0.5f),
                Mathf.RoundToInt(center.y / voxelSize - (totalCells.y - 1) * 0.5f),
                Mathf.RoundToInt(center.z / voxelSize - (totalCells.z - 1) * 0.5f));
        }

        private static void SetActualMetrics(
            SfsAuthoringPlan plan,
            Vector3Int start,
            Vector3Int totalCells,
            float voxelSize)
        {
            plan.ActualCenter = (Vector3)start * voxelSize + (Vector3)(totalCells - Vector3Int.one) * (voxelSize * 0.5f);
            plan.ActualSize = (Vector3)totalCells * voxelSize;
        }

        private static float ResolveAnchorRange(SfsAuthoringRequest request, float automatic)
        {
            return request.AutomaticAnchorRange ? automatic : Mathf.Max(0.01f, request.AnchorRangeOverride);
        }

        private static bool ValidateCells(Vector3Int cells, out string error)
        {
            if (cells.x < 1 || cells.y < 1 || cells.z < 1)
            {
                error = "Every axis must contain at least one voxel cell.";
                return false;
            }

            if (cells.x > MaxAxisCells || cells.y > MaxAxisCells || cells.z > MaxAxisCells)
            {
                error = $"No axis may exceed {MaxAxisCells} voxel cells.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool IsFinitePositive(float value) =>
            value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        private static bool Fail(string message, out SfsAuthoringPlan plan, out string error)
        {
            plan = null;
            error = message;
            return false;
        }
    }
}
