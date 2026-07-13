using System;
using System.Collections.Generic;
using Genix.Areas;
using Genix.Core;
using Genix.Diagnostics;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;
using SfsAnchor = SpaceFoundationSystem.Anchor;
using SfsSpace = SpaceFoundationSystem.Space;

namespace Genix.SpaceFoundation.Editor
{
    internal static class SfsAreaBuilder
    {
        public static bool TryBuild(
            SfsSpace space,
            SfsAnchor anchor,
            SpatialSourceInfo sourceInfo,
            HashSet<Vector3Int> subspace,
            AreaBuildSettings settings,
            Predicate<Collider> isSourceCollider,
            out PlacementArea area,
            out string error)
        {
            float voxelSize = SfsFoundationUtility.GetVoxelSize(SfsFoundationUtility.Find(space, anchor));
            HashSet<Vector3Int> floorCells = VoxelSurfaceExtractor.GetHorizontalCells(subspace, Vector3Int.down);
            HashSet<Vector3Int> ceilingCells = VoxelSurfaceExtractor.GetHorizontalCells(subspace, Vector3Int.up);

            if (floorCells.Count == 0 && ceilingCells.Count == 0)
            {
                area = null;
                error = $"Location '{space.name}' has no detected target surface cells.";
                return false;
            }

            List<SurfaceRegion> floorRegions = AreaDecomposer.CreateHorizontalRegions(
                floorCells,
                voxelSize,
                settings.decompositionMode,
                SurfaceKind.Floor);
            List<SurfaceRegion> ceilingRegions = AreaDecomposer.CreateHorizontalRegions(
                ceilingCells,
                voxelSize,
                settings.decompositionMode,
                SurfaceKind.Ceiling);
            List<SurfaceRegion> wallRegions = VoxelSurfaceExtractor.CreateWallRegions(subspace, voxelSize);
            Bounds bounds = SurfaceRegionBounds.Calculate(floorRegions, wallRegions, ceilingRegions);

            Stopwatch occupancyStopwatch = Stopwatch.StartNew();
            area = new PlacementArea(
                sourceInfo,
                bounds,
                floorRegions,
                wallRegions,
                floorCells,
                voxelSize,
                settings,
                subspace,
                ceilingRegions,
                ceilingCells,
                isSourceCollider);
            error = string.Empty;
            return true;
        }

        private static PlacementTarget GetBuildTargets(AreaBuildSettings settings)
        {
            PlacementTarget targets = settings.placementTargets & PlacementTarget.All;
            return targets == PlacementTarget.None ? PlacementTarget.All : targets;
        }

        private static Bounds CalculateAreaBounds(
            VoxelCellMask subspace,
            float voxelSize,
            IReadOnlyList<SurfaceRegion> floorRegions,
            IReadOnlyList<SurfaceRegion> wallRegions,
            IReadOnlyList<SurfaceRegion> ceilingRegions)
        {
            Bounds subspaceBounds = CalculateSubspaceBounds(subspace, voxelSize);
            bool hasSurfaceBounds = floorRegions.Count > 0 ||
                                    wallRegions.Count > 0 ||
                                    ceilingRegions.Count > 0;

            if (!hasSurfaceBounds)
                return subspaceBounds;

            Bounds bounds = SurfaceRegionBounds.Calculate(floorRegions, wallRegions, ceilingRegions);

            if (subspace.Count > 0)
                Encapsulate(bounds, subspaceBounds, out bounds);

            return bounds;
        }

        private static void Encapsulate(Bounds bounds, Bounds other, out Bounds result)
        {
            result = bounds;
            result.Encapsulate(other.min);
            result.Encapsulate(other.max);
        }

        private static Bounds CalculateSubspaceBounds(VoxelCellMask subspace, float voxelSize)
        {
            if (!subspace.HasBounds)
                return new Bounds(Vector3.zero, Vector3.zero);

            Vector3Int min = subspace.Min;
            Vector3Int max = subspace.Max;
            Vector3 minWorld = new(min.x * voxelSize, min.y * voxelSize, min.z * voxelSize);
            Vector3 maxWorld = new((max.x + 1) * voxelSize, (max.y + 1) * voxelSize, (max.z + 1) * voxelSize);
            Bounds bounds = new((minWorld + maxWorld) * 0.5f, maxWorld - minWorld);
            return bounds;
        }
    }
}
