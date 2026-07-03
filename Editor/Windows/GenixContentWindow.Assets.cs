using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Genix.Editor.Common;
using Genix.Editor.Utilities;
using Genix.Extensions;
using Genix.Orientation;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow
    {



        private void DrawAssetFilters(AssetCatalog catalog)
        {
            DrawSectionHeader("Filters", () =>
            {
                if (GUILayout.Button("Clear", GUILayout.Width(60f)))
                    ClearAssetFilters();
            });

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _assetSearch = EditorGUILayout.TextField("Search", _assetSearch);

                _filterByPlacementType = EditorGUILayout.Toggle("Filter By Placement Type", _filterByPlacementType);

                if (_filterByPlacementType)
                {
                    using (new EditorGUI.IndentLevelScope())
                        _placementTypeFilter = (PlacementType)EditorGUILayout.EnumPopup("Placement Type", _placementTypeFilter);
                }

                _filterByOrientationMode = EditorGUILayout.Toggle("Filter By Orientation Mode", _filterByOrientationMode);

                if (_filterByOrientationMode)
                {
                    using (new EditorGUI.IndentLevelScope())
                        _orientationModeFilter = (OrientationMode)EditorGUILayout.EnumPopup("Orientation Mode", _orientationModeFilter);
                }

                DrawCategoryAssetFilters(catalog);
            }
        }

        private void DrawCategoryAssetFilters(AssetCatalog catalog)
        {
            foreach (TagCategory category in catalog.Categories
                         .Where(category => category)
                         .OrderBy(category => category.DisplayName))
            {
                DrawCategoryAssetFilter(catalog, category);
            }
        }

        private void DrawCategoryAssetFilter(AssetCatalog catalog, TagCategory category)
        {
            List<SemanticTag> tags = catalog.Tags
                .Where(tag => tag && tag.Category == category)
                .OrderBy(tag => tag.DisplayName)
                .ToList();

            IReadOnlyList<SemanticTag> selectedTags = GetSelectedCategoryFilterTags(category);

            TagSelectionField.Draw(
                category.DisplayName,
                category,
                tags,
                selectedTags,
                newSelection => SetCategoryFilter(category, newSelection),
                forceMultiSelect: true,
                showNoneOption: false);
        }

        private IReadOnlyList<SemanticTag> GetSelectedCategoryFilterTags(TagCategory category)
        {
            if (!category)
                return Array.Empty<SemanticTag>();

            if (!_assetCategoryFilters.TryGetValue(category, out List<SemanticTag> selectedTags))
                return Array.Empty<SemanticTag>();

            return selectedTags
                .Where(tag => tag && tag.Category == category)
                .Distinct()
                .ToList();
        }

    }
}
