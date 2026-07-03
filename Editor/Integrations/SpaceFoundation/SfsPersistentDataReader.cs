using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SfsAnchor = SpaceFoundationSystem.Anchor;
using SfsChunkData = SpaceFoundationSystem.SpaceFoundationChunkData;
using SfsData = SpaceFoundationSystem.SpaceFoundationData;
using SfsFoundation = SpaceFoundationSystem.SpaceFoundation;
using SfsSpace = SpaceFoundationSystem.Space;

namespace Genix.SpaceFoundation.Editor
{
    internal static class SfsPersistentDataReader
    {

        private static Vector3Int ResolveSeed(
            SfsAnchor anchor,
            SfsFoundation foundation,
            string anchorId,
            Dictionary<Vector3Int, string> borderOwners,
            IReadOnlyList<Vector3Int> anchorBorders,
            VoxelBounds bounds)
        {
            Vector3Int seed = foundation.DetermineVoxelGridPosition(anchor.transform.position);

            if (VoxelFloodFill.IsValidSeed(seed, anchorId, borderOwners, bounds))
                return seed;

            if (TryReadSerializedAnchorPosition(foundation, anchorId, out seed) &&
                VoxelFloodFill.IsValidSeed(seed, anchorId, borderOwners, bounds))
            {
                return seed;
            }

            seed = Average(anchorBorders);

            if (VoxelFloodFill.IsValidSeed(seed, anchorId, borderOwners, bounds))
                return seed;

            return VoxelFloodFill.TryFindInteriorSeed(
                anchorBorders,
                anchorId,
                borderOwners,
                bounds,
                out seed)
                ? seed
                : anchorBorders[0];
        }

        private static bool TryReadSerializedAnchorPosition(
            SfsFoundation foundation,
            string anchorId,
            out Vector3Int position)
        {
            return TryReadSerializedAnchorPosition(foundation.data, anchorId, out position) ||
                   TryReadSerializedAnchorPosition(foundation.chunkMainData, anchorId, out position);
        }

        private static bool TryReadSerializedAnchorPosition(
            SfsData data,
            string anchorId,
            out Vector3Int position)
        {
            position = default;

            if (!data || data.anchorToVoxelPositionDict == null)
                return false;

            return data.anchorToVoxelPositionDict.ToDictionary().TryGetValue(anchorId, out position);
        }

        private static List<Vector3Int> GetAnchorBorders(
            Dictionary<Vector3Int, string> borderOwners,
            string anchorId)
        {
            List<Vector3Int> result = new();

            foreach (KeyValuePair<Vector3Int, string> entry in borderOwners)
            {
                if (entry.Value == anchorId)
                    result.Add(entry.Key);
            }

            return result;
        }

        private static Vector3Int Average(IReadOnlyList<Vector3Int> cells)
        {
            Vector3 sum = Vector3.zero;

            foreach (Vector3Int cell in cells)
                sum += (Vector3)cell;

            return Vector3Int.RoundToInt(sum / Mathf.Max(1, cells.Count));
        }
    }
}
