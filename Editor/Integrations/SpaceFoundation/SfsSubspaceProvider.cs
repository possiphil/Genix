using System.Collections.Generic;
using UnityEngine;
using SfsAnchor = SpaceFoundationSystem.Anchor;
using SfsSpace = SpaceFoundationSystem.Space;

namespace Genix.SpaceFoundation.Editor
{
    internal static class SfsSubspaceProvider
    {
        private const int MaxFloodFillCells = 2_000_000;

        public static HashSet<Vector3Int> Resolve(SfsSpace space, SfsAnchor anchor)
        {
            HashSet<Vector3Int> liveSubspace = anchor.GetSubspace();

            if (liveSubspace != null && liveSubspace.Count > 0)
                return liveSubspace;

            if (!SfsPersistentDataReader.TryRead(space, anchor, out PersistentSubspaceData data) ||
                data.Bounds.CellCount > MaxFloodFillCells)
            {
                return null;
            }

            PersistentSubspaceCacheKey key = PersistentSubspaceCacheKey.Create(data);

            if (PersistentSubspaceCache.TryGet(key, data.AnchorBorders.Count, out HashSet<Vector3Int> cached))
                return cached;

            HashSet<Vector3Int> subspace = VoxelFloodFill.Fill(
                data.Seed,
                data.AnchorId,
                data.BorderOwners,
                data.Bounds);

            if (subspace.Count < data.AnchorBorders.Count)
                return null;

            PersistentSubspaceCache.Store(key, subspace);
            return subspace;
        }
    }

    internal readonly struct SfsSubspaceResolutionInfo
    {
        public SfsSubspaceResolutionSource Source { get; }
        public int CellCount { get; }
        public long BoundsCellCount { get; }
        public long CacheMilliseconds { get; }
        public long FloodFillMilliseconds { get; }
        public long StoreMilliseconds { get; }
        public long TotalMilliseconds { get; }
        public PersistentSubspaceCacheStoreResult StoreResult { get; }
        public string CacheKey { get; }
        public bool HasValue { get; }

        private SfsSubspaceResolutionInfo(
            SfsSubspaceResolutionSource source,
            int cellCount,
            long boundsCellCount,
            long cacheMilliseconds,
            long floodFillMilliseconds,
            long storeMilliseconds,
            long totalMilliseconds,
            PersistentSubspaceCacheStoreResult storeResult,
            string cacheKey = "")
        {
            Source = source;
            CellCount = cellCount;
            BoundsCellCount = boundsCellCount;
            CacheMilliseconds = cacheMilliseconds;
            FloodFillMilliseconds = floodFillMilliseconds;
            StoreMilliseconds = storeMilliseconds;
            TotalMilliseconds = totalMilliseconds;
            StoreResult = storeResult;
            CacheKey = cacheKey ?? string.Empty;
            HasValue = true;
        }

        public static SfsSubspaceResolutionInfo Live(
            int cellCount,
            long storeMilliseconds,
            long totalMilliseconds,
            PersistentSubspaceCacheStoreResult storeResult,
            string cacheKey) =>
            new(
                SfsSubspaceResolutionSource.Live,
                cellCount,
                cellCount,
                0L,
                0L,
                storeMilliseconds,
                totalMilliseconds,
                storeResult,
                cacheKey);

        public static SfsSubspaceResolutionInfo CacheHit(
            PersistentSubspaceCacheSource cacheSource,
            int cellCount,
            long boundsCellCount,
            long cacheMilliseconds,
            long totalMilliseconds,
            string cacheKey)
        {
            SfsSubspaceResolutionSource source = cacheSource == PersistentSubspaceCacheSource.Persistent
                ? SfsSubspaceResolutionSource.PersistentCache
                : SfsSubspaceResolutionSource.MemoryCache;

            return new SfsSubspaceResolutionInfo(
                source,
                cellCount,
                boundsCellCount,
                cacheMilliseconds,
                0L,
                0L,
                totalMilliseconds,
                PersistentSubspaceCacheStoreResult.NotStored,
                cacheKey);
        }

        public static SfsSubspaceResolutionInfo FloodFill(
            int cellCount,
            long boundsCellCount,
            long cacheMilliseconds,
            long floodFillMilliseconds,
            long storeMilliseconds,
            long totalMilliseconds,
            PersistentSubspaceCacheStoreResult storeResult,
            string cacheKey) =>
            new(
                SfsSubspaceResolutionSource.FloodFill,
                cellCount,
                boundsCellCount,
                cacheMilliseconds,
                floodFillMilliseconds,
                storeMilliseconds,
                totalMilliseconds,
                storeResult,
                cacheKey);

        public static SfsSubspaceResolutionInfo Failed(
            SfsSubspaceResolutionSource source,
            long totalMilliseconds,
            long boundsCellCount = 0L,
            int cellCount = 0,
            long floodFillMilliseconds = 0L,
            long cacheMilliseconds = 0L,
            string cacheKey = "") =>
            new(
                source,
                cellCount,
                boundsCellCount,
                cacheMilliseconds,
                floodFillMilliseconds,
                0L,
                totalMilliseconds,
                PersistentSubspaceCacheStoreResult.NotStored,
                cacheKey);
    }

    internal enum SfsSubspaceResolutionSource
    {
        Live,
        MemoryCache,
        PersistentCache,
        FloodFill,
        MissingPersistentData,
        BoundsTooLarge,
        FloodFillFailed
    }
}
