using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Editor.Infrastructure;
using Genix.Layouts;
using UnityEditor;

namespace Genix.Editor.Layouts
{
    internal static class LayoutRepository
    {
        public static SavedLayout[] LoadAll()
        {
            if (!AssetDatabase.IsValidFolder(ProjectContentPaths.Layouts))
                return Array.Empty<SavedLayout>();

            return AssetDatabase
                .FindAssets($"t:{nameof(SavedLayout)}", new[] { ProjectContentPaths.Layouts })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<SavedLayout>)
                .Where(layout => layout)
                .OrderByDescending(layout => layout.Favorite)
                .ThenByDescending(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                .ThenBy(layout => layout.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public static SavedLayout[] LoadForArea(IAreaSource areaSource)
        {
            return areaSource == null
                ? Array.Empty<SavedLayout>()
                : LoadAll().Where(layout => MatchesArea(layout, areaSource)).ToArray();
        }

        public static bool MatchesArea(SavedLayout layout, IAreaSource areaSource)
        {
            if (!layout || areaSource == null)
                return false;

            string sourceId = areaSource.SourceInfo.SourceId;
            return !string.IsNullOrWhiteSpace(sourceId)
                ? string.Equals(layout.TargetAreaId, sourceId, StringComparison.Ordinal)
                : string.Equals(
                    layout.TargetAreaName,
                    areaSource.SourceInfo.SourceName,
                    StringComparison.OrdinalIgnoreCase);
        }
    }
}
