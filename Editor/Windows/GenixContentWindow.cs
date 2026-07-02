using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Editor.Drawers;
using Genix.Editor.Utilities;
using Genix.Extensions;
using Genix.Semantics;
using Genix.Editor.TargetAreas;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow : EditorWindow
    {

        private enum AssetSortMode
        {
            AlphabeticalAscending,
            AlphabeticalDescending,
            SizeDescending,
            SizeAscending,
            PlacementType,
            TagCountDescending,
            TagCountAscending
        }

        private enum CategorySortMode
        {
            AlphabeticalAscending,
            AlphabeticalDescending,
            TagCountDescending,
            TagCountAscending,
            Mode
        }

        private enum TagSortMode
        {
            AlphabeticalAscending,
            AlphabeticalDescending,
            CategoryAscending,
            CategoryDescending
        }

        private enum PoolSortMode
        {
            AlphabeticalAscending,
            AlphabeticalDescending,
            AssetCountDescending,
            AssetCountAscending,
            Mode
        }

        private enum PoolAssetStateFilter
        {
            All,
            HasAssets,
            Empty
        }

        private readonly List<GameObject> _prefabsToCreate = new();
        private readonly Dictionary<TagCategory, List<SemanticTag>> _assetCategoryFilters = new();
        private readonly LocationPanelHost _locationPanel = new();
    }
}
