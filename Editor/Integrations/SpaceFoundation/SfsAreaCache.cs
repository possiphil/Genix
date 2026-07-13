using System;
using System.Collections.Generic;
using System.IO;
using Genix.Areas;
using Genix.Core;
using Genix.Extensions;
using UnityEditor;
using UnityEngine;
using SfsAnchor = SpaceFoundationSystem.Anchor;
using SfsFoundation = SpaceFoundationSystem.SpaceFoundation;
using SfsSpace = SpaceFoundationSystem.Space;

namespace Genix.SpaceFoundation.Editor
{
    internal static class SfsAreaCache
    {
        private const int CacheVersion = 6;
        private const int MaxEntries = 2;
        private const int MaxPersistentEntries = 8;
        private const int MaxPersistentSurfaceCells = 500_000;
        private const string CacheFolderPath = "Assets/Genix/Cache";
        private const string CacheAssetPath = CacheFolderPath + "/SfsAreaCache.asset";

        private static readonly List<Entry> Entries = new();

        public static bool TryGetMemory(
            SfsSpace space,
            SfsAnchor anchor,
            AreaBuildSettings settings,
            float voxelSize,
            out PlacementArea area)
        {
            area = null;

            if (!TryCreateStableSourceKey(space, anchor, out string sourceKey))
                return false;

            string memoryKey = CreateMemoryKey(sourceKey, settings, voxelSize);

            for (int i = 0; i < Entries.Count; i++)
            {
                Entry entry = Entries[i];

                if (entry.MemoryKey != memoryKey)
                    continue;

                area = entry.Area;
                Entries.RemoveAt(i);
                Entries.Insert(0, entry);
                return area != null;
            }

            return false;
        }

        private static string CreateSourceKey(
            SfsSpace space,
            SfsAnchor anchor,
            SfsSubspaceResolutionInfo subspaceInfo,
            int subspaceCellCount,
            float voxelSize)
        {
            return !string.IsNullOrWhiteSpace(subspaceInfo.CacheKey)
                ? subspaceInfo.CacheKey
                : CreateFallbackSourceKey(space, anchor, subspaceCellCount, voxelSize);
        }

        private static bool TryCreateStableSourceKey(
            SfsSpace space,
            SfsAnchor anchor,
            out string sourceKey)
        {
            sourceKey = string.Empty;

            if (!SfsPersistentDataReader.TryRead(space, anchor, out PersistentSubspaceData data))
                return TryCreateLiveSnapshotSourceKey(space, anchor, out sourceKey);

            PersistentSubspaceCacheKey key = PersistentSubspaceCacheKey.Create(data);

            if (!key.IsValid)
                return TryCreateLiveSnapshotSourceKey(space, anchor, out sourceKey);

            sourceKey = key.ToStableString();
            return true;
        }

        private static bool TryCreateLiveSnapshotSourceKey(
            SfsSpace space,
            SfsAnchor anchor,
            out string sourceKey)
        {
            sourceKey = string.Empty;

            if (!anchor)
                return false;

            string anchorId = anchor.GetUniqueId();
            SfsFoundation foundation = SfsFoundationUtility.Find(space, anchor);

            if (string.IsNullOrWhiteSpace(anchorId) || !foundation)
                return false;

            PersistentSubspaceCacheKey key = PersistentSubspaceCacheKey.CreateLiveSnapshot(foundation, anchorId);

            if (!key.IsValid)
                return false;

            sourceKey = key.ToStableString();
            return true;
        }

        private static string CreateKey(
            string sourceKey,
            AreaBuildSettings settings,
            int subspaceCellCount,
            float voxelSize)
        {
            return string.Join("|",
                CreateMemoryKey(sourceKey, settings, voxelSize),
                subspaceCellCount);
        }

        private static string CreateMemoryKey(
            string sourceKey,
            AreaBuildSettings settings,
            float voxelSize)
        {
            PlacementTarget targets = settings.placementTargets & PlacementTarget.All;

            if (targets == PlacementTarget.None)
                targets = PlacementTarget.All;

            return string.Join("|",
                CacheVersion,
                sourceKey,
                Mathf.RoundToInt(voxelSize * 100_000f),
                settings.decompositionMode,
                settings.EffectiveSurfaceDiscoveryMode,
                settings.placementSurfaceLayers.value,
                settings.floorSurfaceLayers.value,
                settings.wallSurfaceLayers.value,
                settings.ceilingSurfaceLayers.value,
                Mathf.RoundToInt(settings.floorNormalYThreshold * 1000f),
                Mathf.RoundToInt(settings.ceilingNormalYThreshold * 1000f),
                targets);
        }

        private static string CreateFallbackSourceKey(
            SfsSpace space,
            SfsAnchor anchor,
            int subspaceCellCount,
            float voxelSize)
        {
            SfsFoundation foundation = SfsFoundationUtility.Find(space, anchor);
            string foundationId = foundation
                ? $"{foundation.GetLocalObjectId()}:{foundation.assetName}"
                : "missing-foundation";
            string anchorId = anchor ? anchor.GetUniqueId() : string.Empty;

            return $"{foundationId}|{anchorId}|live|{subspaceCellCount}|{Mathf.RoundToInt(voxelSize * 100_000f)}";
        }

        private static void TrimMemory()
        {
            while (Entries.Count > MaxEntries)
                Entries.RemoveAt(Entries.Count - 1);
        }

        private readonly struct Entry
        {
            public string Key { get; }
            public string MemoryKey { get; }
            public PlacementArea Area { get; }

            public Entry(string key, string memoryKey, PlacementArea area)
            {
                Key = key;
                MemoryKey = memoryKey;
                Area = area;
            }
        }
    }
}
