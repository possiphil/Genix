using System.Collections.Generic;
using UnityEngine;

namespace Genix.SpaceFoundation.Editor
{
    internal static class VoxelSurfaceExtractor
    {
        public static HashSet<Vector3Int> GetHorizontalCells(
            HashSet<Vector3Int> subspace,
            Vector3Int outsideDirection)
        {
            HashSet<Vector3Int> result = new();

            foreach (Vector3Int voxel in subspace)
            {
                if (!subspace.Contains(voxel + outsideDirection))
                    result.Add(voxel);
            }

            return result;
        }
    }
}
