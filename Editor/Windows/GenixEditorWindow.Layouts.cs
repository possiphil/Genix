using System;
using System.Linq;
using Genix.Areas;
using Genix.Core;
using Genix.Editor.Layouts;
using Genix.Extensions;
using Genix.Layouts;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow
    {

        private static GUIStyle GetLayoutHeaderButtonStyle()
        {
            return new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 0, 0)
            };
        }

        private SavedLayout[] GetLayoutsForSelectedArea(IAreaSource areaSource)
        {
            if (areaSource == null)
                return Array.Empty<SavedLayout>();

            return _generatedLayouts
                .Where(layout => LayoutWorkflow.MatchesArea(layout, areaSource))
                .ToArray();
        }

        private static string GetLayoutMetaLabel(SavedLayout layout)
        {
            string poolName = layout.AssetPool ? layout.AssetPool.name : "No Asset Pool";
            string styleName = string.IsNullOrWhiteSpace(layout.StyleName) ? "No Style" : layout.StyleName;
            string targets = layout.GenerationMode == GenerationMode.TargetPlacement
                ? $" | {GetPlacementTargetLabel(layout.PlacementTargets)} | {layout.TargetDistributionMode.ToDisplayName()}{GetLayoutWeightLabel(layout)}"
                : string.Empty;
            Vector3 size = layout.Bounds.size;
            string boundsSize = $" | Bounds {size.x:0.##} x {size.y:0.##} x {size.z:0.##}";

            return $"{layout.ObjectCount} objects | {layout.GenerationMode.ToDisplayName()}{targets}{boundsSize} | {poolName} | {styleName} | {layout.CreatedAt}";
        }

        private static string GetLayoutWeightLabel(SavedLayout layout)
        {
            if (layout.TargetDistributionMode != TargetDistributionMode.Weighted)
                return string.Empty;

            TargetDistributionWeights weights = layout.TargetDistributionWeights;
            return $" ({weights.Floor}/{weights.Wall}/{weights.Ceiling}/{weights.InsideSpace})";
        }

        private static string GetLayoutAssetSummary(SavedLayout layout)
        {
            if (layout.AssetSummaries == null || layout.AssetSummaries.Count == 0)
                return string.Empty;

            const int maxShown = 4;

            string[] labels = layout.AssetSummaries
                .Take(maxShown)
                .Select(summary => $"{summary.AssetName} x{summary.Count}")
                .ToArray();

            int remaining = layout.AssetSummaries.Count - labels.Length;

            return remaining > 0
                ? $"{string.Join(", ", labels)} +{remaining} more"
                : string.Join(", ", labels);
        }

    }
}
