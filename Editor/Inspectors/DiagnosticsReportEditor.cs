using System;
using System.Collections.Generic;
using Genix.Editor.Diagnostics;
using Genix.Diagnostics;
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
