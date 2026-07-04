using System;
using System.Collections.Generic;
using Genix.Areas;
using UnityEngine;

namespace Genix.SpaceFoundation.Editor
{
    internal static class AreaDecomposer
    {

        private static List<SurfaceRegion> CreateLayerBounds(
            HashSet<Vector3Int> cells,
            float voxelSize,
            Func<string, float, float, float, float, float, int?, SurfaceRegion> createRegion,
            string label,
            int yOffset)
        {
            Dictionary<int, LayerExtents> layers = new();

            foreach (Vector3Int cell in cells)
            {
                LayerExtents extents = layers.TryGetValue(cell.y, out LayerExtents existing)
                    ? existing
                    : new LayerExtents(cell.x, cell.x, cell.z, cell.z);
                extents.Encapsulate(cell);
                layers[cell.y] = extents;
            }

            List<SurfaceRegion> regions = new();

            foreach (KeyValuePair<int, LayerExtents> layer in layers)
            {
                LayerExtents extents = layer.Value;
                regions.Add(createRegion(
                    $"{label} y={layer.Key}",
                    extents.MinX * voxelSize,
                    (extents.MaxX + 1) * voxelSize,
                    extents.MinZ * voxelSize,
                    (extents.MaxZ + 1) * voxelSize,
                    (layer.Key + yOffset) * voxelSize,
                    layer.Key));
            }

            return regions;
        }

        private static Dictionary<int, HashSet<Vector2Int>> GroupByLayer(IEnumerable<Vector3Int> cells)
        {
            Dictionary<int, HashSet<Vector2Int>> layers = new();

            foreach (Vector3Int cell in cells)
            {
                if (!layers.TryGetValue(cell.y, out HashSet<Vector2Int> layer))
                {
                    layer = new HashSet<Vector2Int>();
                    layers[cell.y] = layer;
                }

                layer.Add(new Vector2Int(cell.x, cell.z));
            }

            return layers;
        }

        private struct LayerExtents
        {
            public int MinX;
            public int MaxX;
            public int MinZ;
            public int MaxZ;

            public LayerExtents(int minX, int maxX, int minZ, int maxZ)
            {
                MinX = minX;
                MaxX = maxX;
                MinZ = minZ;
                MaxZ = maxZ;
            }

            public void Encapsulate(Vector3Int cell)
            {
                MinX = Mathf.Min(MinX, cell.x);
                MaxX = Mathf.Max(MaxX, cell.x);
                MinZ = Mathf.Min(MinZ, cell.z);
                MaxZ = Mathf.Max(MaxZ, cell.z);
            }
        }
    }
}
