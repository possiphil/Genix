using System.Collections.Generic;
using System.Linq;
using Genix.Core;
using Genix.Diagnostics;
using Genix.Extensions;
using Genix.Sampling;
using Genix.Styles;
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

        private static void DrawStyleSettings(StyleSettings settings)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                DrawStat("Algorithm", settings.algorithm.ToAlgorithmName());

                if (ShouldDrawCandidateSettings(settings.algorithm))
                    DrawCandidateSettings(settings);

                DrawPlacementSettings(settings);
                DrawRelevantAlgorithmSettings(settings);
            }
        }

        private static bool ShouldDrawCandidateSettings(SamplingAlgorithm algorithm)
        {
            return algorithm is SamplingAlgorithm.Random or SamplingAlgorithm.Cluster or SamplingAlgorithm.BridsonPoissonDisk;
        }

        private static void DrawCandidateSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Candidates", EditorStyles.boldLabel);

            DrawStat("Multiplier", settings.candidates.multiplier.ToString());
            DrawStat("Minimum Count", settings.candidates.minimumCount.ToString());
            DrawStat("Shuffle", settings.candidates.shuffle ? "Enabled" : "Disabled");
        }

        private static void DrawPlacementSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Placement", EditorStyles.boldLabel);

            DrawStat("Fixed Clearance", settings.placement.useFixedObjectClearance ? "Enabled" : "Disabled");

            if (settings.placement.useFixedObjectClearance)
                DrawStat("Distance", settings.placement.fixedObjectDistance.ToString("0.###"));
        }

        private static void DrawRelevantAlgorithmSettings(StyleSettings settings)
        {
            switch (settings.algorithm)
            {
                case SamplingAlgorithm.Grid:
                    DrawGridSettings(settings);
                    break;

                case SamplingAlgorithm.JitteredGrid:
                    DrawJitteredGridSettings(settings);
                    break;

                case SamplingAlgorithm.Cluster:
                    DrawClusterSettings(settings);
                    break;

                case SamplingAlgorithm.BridsonPoissonDisk:
                    DrawPoissonSettings(settings);
                    break;
            }
        }

        private static void DrawGridSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Grid", EditorStyles.boldLabel);

            DrawStat("Cell Size", settings.grid.cellSize.ToString("0.###"));
        }

        private static void DrawJitteredGridSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Jittered Grid", EditorStyles.boldLabel);

            DrawStat("Cell Size", settings.grid.cellSize.ToString("0.###"));
            DrawStat("Jitter", settings.grid.jitterAmount.ToString("0.###"));
        }

        private static void DrawClusterSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Cluster", EditorStyles.boldLabel);

            DrawStat("Count", settings.cluster.count.ToString());
            DrawStat("Radius", settings.cluster.radius.ToString("0.###"));
            DrawStat("Center Spacing", settings.cluster.useMinCenterDistance ? "Enabled" : "Disabled");

            if (settings.cluster.useMinCenterDistance)
                DrawStat("Min Distance", settings.cluster.minCenterDistance.ToString("0.###"));
        }

        private static void DrawPoissonSettings(StyleSettings settings)
        {
            EditorGUILayout.Space(2f);
            EditorGUILayout.LabelField("Poisson Disk", EditorStyles.boldLabel);

            DrawStat("Min Distance", settings.poisson.minDistance.ToString("0.###"));
            DrawStat("Attempts", settings.poisson.attempts.ToString());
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
