using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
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

    }
}
