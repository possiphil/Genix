using System;
using System.Collections.Generic;
using Genix.Core;
using UnityEngine;

namespace Genix.Placement
{
    internal static class CandidateSeedFactory
    {

        private static string CreateCacheKey(GenerationContext context, PlacementTarget? targets)
        {
            if (context == null || !context.UseRandomSeed)
                return string.Empty;

            Bounds bounds = context.TargetBounds;
            Genix.Styles.StyleSettings settings = context.StyleSettings;

            return string.Join("|",
                context.Area.SourceInfo.SourceId,
                context.Area.SourceInfo.SourceName,
                context.GenerationMode,
                targets ?? context.PlacementTargets,
                context.Count,
                context.RandomSeed,
                context.Area.SurfaceSettingsCacheKey,
                VectorKey(bounds.center),
                VectorKey(bounds.size),
                settings.algorithm,
                settings.candidates.multiplier,
                settings.candidates.minimumCount,
                settings.candidates.shuffle,
                FloatKey(settings.grid.cellSize),
                FloatKey(settings.grid.jitterAmount),
                settings.cluster.count,
                FloatKey(settings.cluster.radius),
                settings.cluster.useMinCenterDistance,
                FloatKey(settings.cluster.minCenterDistance),
                FloatKey(settings.poisson.minDistance),
                settings.poisson.attempts);
        }

        private static string VectorKey(Vector3 value) =>
            $"{FloatKey(value.x)},{FloatKey(value.y)},{FloatKey(value.z)}";

        private static int FloatKey(float value) => Mathf.RoundToInt(value * 10_000f);
    }

    internal sealed class CandidateSeedCacheEntry
    {
        public IReadOnlyList<CandidateSeed> Seeds { get; }
        public ulong RandomStateAfterGeneration { get; }

        public CandidateSeedCacheEntry(IEnumerable<CandidateSeed> seeds, ulong randomStateAfterGeneration)
        {
            Seeds = new List<CandidateSeed>(seeds);
            RandomStateAfterGeneration = randomStateAfterGeneration;
        }
    }

    internal static class CandidateSeedCache
    {
        private const int MaxEntries = 32;
        private static readonly Dictionary<string, CandidateSeedCacheEntry> Entries = new();

        public static bool TryGet(string key, out CandidateSeedCacheEntry entry)
        {
            if (string.IsNullOrEmpty(key))
            {
                entry = null;
                return false;
            }

            return Entries.TryGetValue(key, out entry);
        }

        public static void Store(string key, IEnumerable<CandidateSeed> seeds, ulong randomState)
        {
            if (string.IsNullOrEmpty(key) || seeds == null)
                return;

            if (Entries.Count >= MaxEntries && !Entries.ContainsKey(key))
                Entries.Clear();

            Entries[key] = new CandidateSeedCacheEntry(seeds, randomState);
        }

        public static void Clear() => Entries.Clear();
    }
}
