using System.Collections.Generic;
using System.Linq;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Extensions;
using Genix.Sampling;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Diagnostics
{
    public sealed class DiagnosticsPanel
    {
        private bool _showDiagnostics = true;
        private bool _showStyleSettings;
        private bool _showPlacedObjects;
        private bool _showRejectedObjects;
        private bool _showSceneViewOptions;

        private static void DrawTargetBudgetSummary(GenerationDiagnostics diagnostics)
        {
            if (diagnostics.TargetBudgets.Count == 0)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (TargetBudgetDiagnostic budget in diagnostics.TargetBudgets)
                    DrawStat(budget.PlacementType.ToDisplayName(), $"{budget.PlacedCount}/{budget.TargetCount}");
            }
        }

        private static string FormatPlacementTargets(PlacementTarget targets)
        {
            targets &= PlacementTarget.All;

            if (targets == PlacementTarget.All)
                return "Any";

            if (targets == PlacementTarget.None)
                return "None";

            List<string> labels = new();

            if ((targets & PlacementTarget.Floor) != 0)
                labels.Add("Floor");

            if ((targets & PlacementTarget.Wall) != 0)
                labels.Add("Wall");

            if ((targets & PlacementTarget.Ceiling) != 0)
                labels.Add("Ceiling");

            if ((targets & PlacementTarget.InsideSpace) != 0)
                labels.Add("Inside Space");

            return string.Join(", ", labels);
        }

        private static string FormatTargetWeights(TargetDistributionWeights weights)
        {
            return $"Floor {weights.Floor}, Wall {weights.Wall}, Ceiling {weights.Ceiling}, Inside Space {weights.InsideSpace}";
        }

        private void DrawSceneViewOptions(GenerationDiagnostics diagnostics)
        {
            EditorGUILayout.Space(4f);

            _showSceneViewOptions = EditorGUILayout.Foldout(_showSceneViewOptions, "Scene View", true);

            if (!_showSceneViewOptions)
                return;

            bool isClustered = diagnostics.SamplingAlgorithm == SamplingAlgorithm.Cluster;
            bool isGridBased = diagnostics.SamplingAlgorithm is SamplingAlgorithm.Grid or SamplingAlgorithm.JitteredGrid;

            EditorGUI.BeginChangeCheck();

            using (new EditorGUI.IndentLevelScope())
            {
                DiagnosticsStore.ShowTargetBounds = EditorGUILayout.Toggle("Show Bounds", DiagnosticsStore.ShowTargetBounds);

                DiagnosticsStore.ShowGrid = isGridBased && EditorGUILayout.Toggle("Show Grid", DiagnosticsStore.ShowGrid);

                DiagnosticsStore.ShowCandidateSeeds = EditorGUILayout.Toggle("Show Candidates", DiagnosticsStore.ShowCandidateSeeds);
                DiagnosticsStore.ShowAcceptedCandidates = EditorGUILayout.Toggle("Show Accepted", DiagnosticsStore.ShowAcceptedCandidates);
                DiagnosticsStore.ShowRejectedCandidates = EditorGUILayout.Toggle("Show Rejected", DiagnosticsStore.ShowRejectedCandidates);

                DiagnosticsStore.ShowClusters = isClustered && EditorGUILayout.Toggle("Show Clusters", DiagnosticsStore.ShowClusters);
            }

            if (EditorGUI.EndChangeCheck())
                SceneView.RepaintAll();
        }

        private static void DrawStat(string label, string value)
        {
            EditorGUILayout.LabelField(label, value);
        }
    }
}
