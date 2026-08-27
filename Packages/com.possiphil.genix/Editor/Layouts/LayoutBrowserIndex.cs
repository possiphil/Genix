using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Genix.Editor.Infrastructure;
using Genix.Layouts;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Layouts
{
    /// <summary>A non-blocking snapshot used by the Content window's layout browser.</summary>
    internal readonly struct LayoutBrowserSnapshot
    {
        public LayoutBrowserSnapshot(LayoutBrowserIndexEntry[] entries, bool isLoading, float progress)
        {
            Entries = entries ?? Array.Empty<LayoutBrowserIndexEntry>();
            IsLoading = isLoading;
            Progress = Mathf.Clamp01(progress);
        }

        public LayoutBrowserIndexEntry[] Entries { get; }
        public bool IsLoading { get; }
        public float Progress { get; }
    }

    [Serializable]
    internal sealed class LayoutBrowserIndexEntry
    {
        [SerializeField] private string assetPath;
        [SerializeField] private string scenePath;
        [SerializeField] private string displayName;
        [SerializeField] private string notes;
        [SerializeField] private bool favorite;
        [SerializeField] private bool locked;
        [SerializeField] private string sceneName;
        [SerializeField] private string targetAreaId;
        [SerializeField] private string targetAreaName;
        [SerializeField] private string styleName;
        [SerializeField] private string assetPoolName;
        [SerializeField] private int objectCount;
        [SerializeField] private string createdAt;
        [SerializeField] private List<string> assetNames = new();

        public string AssetPath => assetPath;
        public string DisplayName => displayName ?? string.Empty;
        public string Notes => notes ?? string.Empty;
        public bool Favorite => favorite;
        public bool Locked => locked;
        public string SceneName => sceneName ?? string.Empty;
        public string TargetAreaName => targetAreaName ?? string.Empty;
        public string StyleName => styleName ?? string.Empty;
        public string AssetPoolName => assetPoolName ?? string.Empty;
        public int ObjectCount => objectCount;
        public string CreatedAt => createdAt ?? string.Empty;
        public IReadOnlyList<string> AssetNames => assetNames != null
            ? assetNames
            : Array.Empty<string>();

        public static LayoutBrowserIndexEntry FromLayout(SavedLayout layout, string path)
        {
            return new LayoutBrowserIndexEntry
            {
                assetPath = path ?? string.Empty,
                scenePath = layout ? layout.ScenePath ?? string.Empty : string.Empty,
                displayName = layout ? layout.DisplayName ?? string.Empty : string.Empty,
                notes = layout ? layout.Notes ?? string.Empty : string.Empty,
                favorite = layout && layout.Favorite,
                locked = layout && layout.Locked,
                sceneName = layout ? layout.SceneName ?? string.Empty : string.Empty,
                targetAreaId = layout ? layout.TargetAreaId ?? string.Empty : string.Empty,
                targetAreaName = layout ? layout.TargetAreaName ?? string.Empty : string.Empty,
                styleName = layout ? layout.StyleName ?? string.Empty : string.Empty,
                assetPoolName = layout && layout.AssetPool ? layout.AssetPool.name : string.Empty,
                objectCount = layout ? layout.ObjectCount : 0,
                createdAt = layout ? layout.CreatedAt ?? string.Empty : string.Empty,
                assetNames = layout
                    ? layout.AssetSummaries
                        .Select(summary => summary.AssetName ?? string.Empty)
                        .Where(name => !string.IsNullOrWhiteSpace(name))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList()
                    : new List<string>()
            };
        }

        public SavedLayout LoadAsset() =>
            AssetDatabase.LoadAssetAtPath<SavedLayout>(assetPath);

        public bool MatchesScene(string path) =>
            string.Equals(scenePath, path ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        public bool MatchesArea(string path, string areaId, string areaName)
        {
            if (!MatchesScene(path))
                return false;

            return !string.IsNullOrWhiteSpace(areaId)
                ? string.Equals(targetAreaId, areaId, StringComparison.Ordinal)
                : string.Equals(targetAreaName, areaName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }

    [FilePath("Library/Genix/LayoutBrowserIndex.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class LayoutBrowserIndexStore : ScriptableSingleton<LayoutBrowserIndexStore>
    {
        [SerializeField] private int schemaVersion;
        [SerializeField] private bool complete;
        [SerializeField] private List<LayoutBrowserIndexEntry> entries = new();

        public bool IsCurrent(int expectedSchemaVersion) =>
            complete && schemaVersion == expectedSchemaVersion;

        public IReadOnlyList<LayoutBrowserIndexEntry> Entries => entries;

        public void Replace(int newSchemaVersion, IEnumerable<LayoutBrowserIndexEntry> newEntries)
        {
            schemaVersion = newSchemaVersion;
            complete = true;
            entries = newEntries?.Where(entry => entry != null).ToList() ?? new List<LayoutBrowserIndexEntry>();
            Save(true);
        }

        public void ApplyChanges(
            IEnumerable<string> removedPaths,
            IEnumerable<LayoutBrowserIndexEntry> changedEntries)
        {
            HashSet<string> removed = new(
                removedPaths?.Where(IsLayoutAssetPath) ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            if (removed.Count > 0)
                entries.RemoveAll(entry => entry == null || removed.Contains(entry.AssetPath));

            foreach (LayoutBrowserIndexEntry changedEntry in changedEntries ?? Array.Empty<LayoutBrowserIndexEntry>())
            {
                if (changedEntry == null || !IsLayoutAssetPath(changedEntry.AssetPath))
                    continue;

                entries.RemoveAll(entry => entry != null &&
                    string.Equals(entry.AssetPath, changedEntry.AssetPath, StringComparison.OrdinalIgnoreCase));
                entries.Add(changedEntry);
            }

            Save(true);
        }

        public void MarkStale()
        {
            complete = false;
            entries.Clear();
            Save(true);
        }

        private static bool IsLayoutAssetPath(string path) =>
            !string.IsNullOrWhiteSpace(path) &&
            path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) &&
            (path.Equals(ProjectContentPaths.Layouts, StringComparison.OrdinalIgnoreCase) ||
             path.StartsWith(ProjectContentPaths.Layouts + "/", StringComparison.OrdinalIgnoreCase));
    }
}
