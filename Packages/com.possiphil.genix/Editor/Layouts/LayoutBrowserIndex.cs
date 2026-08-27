using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
}
