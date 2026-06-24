using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Semantics;
using UnityEngine;

namespace Genix.Editor.Generation
{
    internal static class GenerationAssetFilter
    {

        private static PlacementTarget GetRequestedTargets(GenerationRequest request)
        {
            if (request.GenerationMode == GenerationMode.TargetPlacement)
                return request.PlacementTargets & PlacementTarget.All;

            throw new ArgumentOutOfRangeException(nameof(request.GenerationMode));
        }

        private static bool MatchesTarget(AssetDefinition asset, PlacementTarget targets)
        {
            PlacementTarget assetTarget = asset.PlacementType switch
            {
                PlacementType.Floor => PlacementTarget.Floor,
                PlacementType.Wall => PlacementTarget.Wall,
                PlacementType.Ceiling => PlacementTarget.Ceiling,
                PlacementType.InsideSpace => PlacementTarget.InsideSpace,
                _ => PlacementTarget.None
            };
            return (targets & assetTarget) != 0;
        }

        private static bool MatchesSemanticTags(IAreaSource areaSource, AssetDefinition asset)
        {
            return SemanticTagMatcher.MatchesAssetRequirements(
                asset,
                areaSource?.SemanticTags,
                areaSource?.AnyTagCategories);
        }

        private static readonly (PlacementTarget Target, PlacementType Type)[] TargetMappings =
        {
            (PlacementTarget.Floor, PlacementType.Floor),
            (PlacementTarget.Wall, PlacementType.Wall),
            (PlacementTarget.Ceiling, PlacementType.Ceiling),
            (PlacementTarget.InsideSpace, PlacementType.InsideSpace)
        };
    }
}
