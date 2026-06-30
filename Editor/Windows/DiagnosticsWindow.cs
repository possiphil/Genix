using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Diagnostics;
using Genix.Editor.Genix.Editor.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed class DiagnosticsWindow : EditorWindow
    {
        private enum ReportFilter
        {
            Summary,
            Detailed
        }

        private enum ReportSortMode
        {
            NewestFirst,
            OldestFirst,
            TargetAscending,
            TargetDescending,
            PlacedCountDescending,
            PlacedCountAscending,
            Style
        }

        private const float ReportListHeight = 180f;

        private ReportFilter _filter = ReportFilter.Summary;
        private ReportSortMode _sortMode = ReportSortMode.NewestFirst;
        private DiagnosticsReport _selectedReport;
        private UnityEditor.Editor _selectedReportEditor;

        private Vector2 _listScroll;
        private Vector2 _detailsScroll;

        [MenuItem("Tools/Genix/Diagnostics", false, 10)]
        public static void Open()
        {
            DiagnosticsWindow window = GetWindow<DiagnosticsWindow>("Genix Diagnostics");

            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            DiagnosticsCatalogService.Refresh();
        }

        private static int DrawToolbarTabsWithRightBorder(
            int selectedIndex,
            string[] labels,
            float width)
        {
            Rect toolbarRect = GUILayoutUtility.GetRect(
                width,
                width,
                EditorGUIUtility.singleLineHeight,
                EditorGUIUtility.singleLineHeight,
                EditorStyles.toolbarButton);

            selectedIndex = GUI.Toolbar(
                toolbarRect,
                selectedIndex,
                labels,
                EditorStyles.toolbarButton);

            DrawToolbarRightBorder(toolbarRect);

            return selectedIndex;
        }

        private static void DrawToolbarRightBorder(Rect toolbarRect)
        {
            Rect lineRect = new(
                toolbarRect.xMax - 1f,
                toolbarRect.y - 1f,
                1f,
                toolbarRect.height + 3f);

            EditorGUI.DrawRect(lineRect, new Color(0f, 0f, 0f, 0.55f));
        }

        private DiagnosticsMode GetSelectedDiagnosticsMode()
        {
            return _filter == ReportFilter.Summary
                ? DiagnosticsMode.Summary
                : DiagnosticsMode.Detailed;
        }
    }
}
