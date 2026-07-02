using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Semantics;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow
    {
        private List<AssetDefinition> GetFilteredAssets(AssetCatalog catalog)
        {
            List<AssetDefinition> assets = catalog.Assets
                .Where(asset => asset)
                .Where(MatchesAssetSearch)
                .Where(MatchesAssetPlacementTypeFilter)
                .Where(MatchesAssetOrientationModeFilter)
                .Where(MatchesAssetCategoryFilters)
                .ToList();

            return SortAssets(catalog, assets);
        }

        private List<AssetDefinition> SortAssets(AssetCatalog catalog, IEnumerable<AssetDefinition> assets)
        {
            return _assetSortMode switch
            {
                AssetSortMode.AlphabeticalDescending => assets
                    .OrderByDescending(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                AssetSortMode.SizeDescending => assets
                    .OrderByDescending(GetAssetBoundsVolume)
                    .ThenBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                AssetSortMode.SizeAscending => assets
                    .OrderBy(GetAssetBoundsVolume)
                    .ThenBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                AssetSortMode.PlacementType => assets
                    .OrderBy(asset => asset.PlacementType.ToString(), StringComparer.OrdinalIgnoreCase)
                    .ThenBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                AssetSortMode.TagCountDescending => assets
                    .OrderByDescending(asset => GetAssetSemanticTagCount(catalog, asset))
                    .ThenBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                AssetSortMode.TagCountAscending => assets
                    .OrderBy(asset => GetAssetSemanticTagCount(catalog, asset))
                    .ThenBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                _ => assets
                    .OrderBy(asset => asset.AssetName, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };
        }

        private static float GetAssetBoundsVolume(AssetDefinition asset)
        {
            Vector3 size = asset.BoundsSize;
            return Mathf.Max(0.01f, size.x) * Mathf.Max(0.01f, size.y) * Mathf.Max(0.01f, size.z);
        }

        private static int GetAssetSemanticTagCount(AssetCatalog catalog, AssetDefinition asset)
        {
            int count = asset.SemanticTags.Count(tag => tag);

            if (!catalog)
                return count;

            foreach (TagCategory category in asset.AnyTagCategories.Where(category => category).Distinct())
                count += catalog.Tags.Count(tag => tag && tag.Category == category);

            return count;
        }

        private bool MatchesAssetSearch(AssetDefinition asset)
        {
            if (string.IsNullOrWhiteSpace(_assetSearch))
                return true;

            string search = _assetSearch.Trim();

            return asset.AssetName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   asset.Prefab && asset.Prefab.name.Contains(search, StringComparison.OrdinalIgnoreCase);
        }

        private bool MatchesAssetPlacementTypeFilter(AssetDefinition asset)
        {
            return !_filterByPlacementType || asset.PlacementType == _placementTypeFilter;
        }

        private bool MatchesAssetOrientationModeFilter(AssetDefinition asset)
        {
            return !_filterByOrientationMode || asset.OrientationMode == _orientationModeFilter;
        }

        private bool MatchesAssetCategoryFilters(AssetDefinition asset)
        {
            foreach (KeyValuePair<TagCategory, List<SemanticTag>> filter in _assetCategoryFilters)
            {
                List<SemanticTag> selectedTags = filter.Value
                    .Where(tag => tag && tag.Category == filter.Key)
                    .Distinct()
                    .ToList();

                if (selectedTags.Count == 0)
                    continue;

                bool matchesCategory = SemanticTagMatcher.MatchesFilterTags(asset, filter.Key, selectedTags);

                if (!matchesCategory)
                    return false;
            }

            return true;
        }

    }
}
