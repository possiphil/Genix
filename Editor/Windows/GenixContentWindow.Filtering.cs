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
