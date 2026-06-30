using System;
using System.Collections.Generic;
using Genix.Editor.Diagnostics;
using Genix.Diagnostics;
using Genix.Extensions;
using Genix.Sampling;
using Genix.Styles;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    [CustomEditor(typeof(DiagnosticsReport))]
    public sealed class DiagnosticsReportEditor : UnityEditor.Editor
    {
        private enum CandidateEntryDisplayMode
        {
            Tested,
            Accepted,
            Rejected
        }

        private bool _showStyleSettings;
        private bool _showPlacedObjects;
        private bool _showRejectedCandidates;
        private bool _showSceneViewOptions;

        private bool _showRejectedObjects;
        private bool _showGeneratedCandidates;
        private bool _showTestedCandidates;
        private bool _showAcceptedCandidates;
        private bool _showUnusedCandidates;

        private void OnDisable()
        {
            DiagnosticsReport report = target as DiagnosticsReport;

            if (report)
                DiagnosticsPreview.ClearIfCurrent(report);
        }

        private void DrawRunSummary(DiagnosticsReport report)
        {
            DrawStat("Created At", report.CreatedAt);
            DrawStat("Run ID", ShortenRunId(report.RunId));
            DrawStat("Target", report.TargetName);
            DrawStat("Mode", report.GenerationMode);
            DrawStat("Best Effort", report.BestEffort ? "Enabled" : "Disabled");

            if (report.UseRandomSeed)
                DrawStat("Seed", report.RandomSeed.ToString());

            if (!string.IsNullOrWhiteSpace(report.PlacementTargets) &&
                !string.Equals(report.PlacementTargets, "None", StringComparison.OrdinalIgnoreCase))
            {
                DrawStat("Targets", report.PlacementTargets);
                DrawStat("Distribution", report.TargetDistributionMode);

                if (string.Equals(report.TargetDistributionMode, "Weighted", StringComparison.OrdinalIgnoreCase))
                    DrawStat("Weights", report.TargetDistributionWeights);

                if (!string.IsNullOrWhiteSpace(report.RelativeSource))
                {
                    DrawStat("Relative To", report.RelativeSource);
                    DrawStat("Relative Radius", report.RelativeRadius.ToString("0.##"));
                }

                DrawTargetBudgetEntries(report.TargetBudgets);
            }

            _showStyleSettings = DrawFoldoutStat(
                _showStyleSettings,
                "Style",
                report.StyleName);

            if (_showStyleSettings)
                DrawStyleSettings(report.StyleSettings);

            DrawStat("Requested Objects", report.RequestedObjectCount.ToString());

            _showPlacedObjects = DrawFoldoutStat(
                _showPlacedObjects,
                "Placed Objects",
                report.PlacedObjectCount.ToString());

            if (_showPlacedObjects)
                DrawCountEntries(report.PlacedObjects, "No objects placed.");

            _showRejectedObjects = DrawFoldoutStat(
                _showRejectedObjects,
                "Rejected Attempts",
                report.RejectedCandidates.ToString());

            if (_showRejectedObjects)
                DrawCountEntries(report.RejectionReasons, "No rejected attempts.");
        }

        private static void DrawTargetBudgetEntries(
            IReadOnlyList<DiagnosticsReport.TargetBudgetEntry> entries)
        {
            if (entries == null || entries.Count == 0)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (DiagnosticsReport.TargetBudgetEntry entry in entries)
                    DrawStat(entry.Target, $"{entry.PlacedCount}/{entry.TargetCount}");
            }
        }

        private void DrawSceneViewOptions(DiagnosticsReport report)
        {
            EditorGUILayout.Space(4f);

            _showSceneViewOptions = EditorGUILayout.Foldout(_showSceneViewOptions, "Scene View", true);

            if (!_showSceneViewOptions)
                return;

            EditorGUI.BeginChangeCheck();

            using (new EditorGUI.IndentLevelScope())
            {
                DiagnosticsPreview.ShowBounds = EditorGUILayout.Toggle(
                    "Show Bounds",
                    DiagnosticsPreview.ShowBounds);

                if (report.SupportsGrid)
                {
                    DiagnosticsPreview.ShowGrid = EditorGUILayout.Toggle(
                        "Show Grid",
                        DiagnosticsPreview.ShowGrid);
                }
                else
                {
                    DiagnosticsPreview.ShowGrid = false;
                }

                DiagnosticsPreview.ShowCandidateSeeds = EditorGUILayout.Toggle(
                    "Show Candidates",
                    DiagnosticsPreview.ShowCandidateSeeds);

                DiagnosticsPreview.ShowAccepted = EditorGUILayout.Toggle(
                    "Show Accepted",
                    DiagnosticsPreview.ShowAccepted);

                DiagnosticsPreview.ShowRejected = EditorGUILayout.Toggle(
                    "Show Rejected",
                    DiagnosticsPreview.ShowRejected);

                if (report.SupportsClusters)
                {
                    DiagnosticsPreview.ShowClusters = EditorGUILayout.Toggle(
                        "Show Clusters",
                        DiagnosticsPreview.ShowClusters);
                }
                else
                {
                    DiagnosticsPreview.ShowClusters = false;
                }
            }

            if (EditorGUI.EndChangeCheck())
                SceneView.RepaintAll();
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
            return algorithm is
                SamplingAlgorithm.Random or
                SamplingAlgorithm.Cluster or
                SamplingAlgorithm.BridsonPoissonDisk;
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

        private static void DrawCountEntries(
            IReadOnlyList<DiagnosticsReport.CountEntry> entries,
            string emptyMessage)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                if (entries.Count == 0)
                {
                    EditorGUILayout.LabelField(emptyMessage);
                    return;
                }

                foreach (DiagnosticsReport.CountEntry entry in entries)
                    DrawStat(entry.Label, entry.Count.ToString());
            }
        }

        private static void DrawStat(string label, string value)
        {
            EditorGUILayout.LabelField(label, value);
        }

        private static bool DrawFoldoutStat(bool expanded, string label, string value)
        {
            Rect rowRect = EditorGUILayout.GetControlRect();
            Rect indentedRect = EditorGUI.IndentedRect(rowRect);

            float labelWidth = EditorGUIUtility.labelWidth - (indentedRect.x - rowRect.x) + 2f;
            Rect labelRect = new(indentedRect.x, indentedRect.y, labelWidth, indentedRect.height);
            Rect valueRect = new(indentedRect.x + labelWidth, indentedRect.y, indentedRect.width - labelWidth, indentedRect.height);

            expanded = EditorGUI.Foldout(labelRect, expanded, label, true);
            EditorGUI.LabelField(valueRect, value);

            return expanded;
        }

        private static string GetReportTitle(DiagnosticsReport report)
        {
            return report.IsDetailed
                ? "Genix Diagnostics Detailed Report"
                : "Genix Diagnostics Summary";
        }

        private static string ShortenRunId(string runId)
        {
            if (string.IsNullOrEmpty(runId))
                return "-";

            return runId.Length <= 8 ? runId : runId.Substring(0, 8);
        }
    }
}
