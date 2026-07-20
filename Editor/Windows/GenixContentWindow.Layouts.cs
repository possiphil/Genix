using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Editor.Layouts;
using Genix.Layouts;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow
    {
        private void DrawLayoutsTab()
        {
            DrawLayoutFilters();

            EditorGUILayout.Space(4f);

            List<SavedLayout> layouts = GetFilteredLayouts();

            DrawLayoutList(layouts);
        }

        private void DrawLayoutFilters()
        {
            DrawSectionHeader("Filters", () =>
            {
                if (GUILayout.Button("Clear", GUILayout.Width(60f)))
                    ClearLayoutFilters();
            });

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _layoutSearch = EditorGUILayout.TextField("Search", _layoutSearch);
                _layoutScopeFilter = DrawLayoutScopePopup(_layoutScopeFilter);

                if (_layoutScopeFilter == LayoutScopeFilter.CurrentTargetArea)
                    _layoutTargetAreaSelector.Draw("Target Area");
            }
        }

        private List<SavedLayout> GetFilteredLayouts()
        {
            IEnumerable<SavedLayout> layouts = _layoutScopeFilter switch
            {
                LayoutScopeFilter.CurrentTargetArea => LayoutWorkflow.LoadLayoutsForArea(CreateLayoutAreaSource()),
                LayoutScopeFilter.AllScenes => LayoutWorkflow.LoadLayouts(),
                _ => LayoutWorkflow.LoadLayoutsForCurrentScene()
            };

            layouts = layouts
                .Where(layout => layout)
                .Where(MatchesLayoutSearch);

            return SortLayouts(layouts);
        }

        private void DrawLayoutList(IReadOnlyList<SavedLayout> layouts)
        {
            DrawSectionHeader($"Layouts ({layouts.Count})", () =>
            {
                DrawLayoutSortDropdown();

                using (new EditorGUI.DisabledScope(!_selectedLayout || _selectedLayout.Locked))
                {
                    if (GUILayout.Button("Delete", GUILayout.Width(60f)))
                        DeleteSelectedLayout();
                }
            });

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Height(ListHeight)))
            {
                _layoutListScroll = EditorGUILayout.BeginScrollView(_layoutListScroll);

                if (layouts.Count == 0)
                {
                    EditorGUILayout.HelpBox("No layouts match the current filters.", MessageType.Info);
                }
                else
                {
                    foreach (SavedLayout layout in layouts)
                        DrawLayoutListItem(layout);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawLayoutListItem(SavedLayout layout)
        {
            bool selected = GetSelectedObject() == layout;
            GUIStyle style = selected ? EditorStyles.helpBox : GUIStyle.none;

            using (new EditorGUILayout.VerticalScope(style))
            {
                Rect rowRect = EditorGUILayout.GetControlRect(false, 40f);

                if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
                    SelectObject(layout);

                Rect titleRect = new(rowRect.x, rowRect.y, rowRect.width, 18f);
                Rect infoRect = new(rowRect.x, rowRect.y + 18f, rowRect.width, 18f);

                EditorGUI.LabelField(titleRect, layout.DisplayName, EditorStyles.boldLabel);
                EditorGUI.LabelField(infoRect, GetLayoutListInfo(layout));
            }

            EditorGUILayout.Space(2f);
        }

        private void DrawLayoutActionButtons(SavedLayout layout)
        {
            IAreaSource areaSource = CreateLayoutAreaSource();
            bool canApply = areaSource != null && LayoutWorkflow.MatchesArea(layout, areaSource);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Preview A"))
                    PreviewContentLayout(layout, LayoutPreviewSlot.A);

                if (GUILayout.Button("Preview B"))
                    PreviewContentLayout(layout, LayoutPreviewSlot.B);

                if (GUILayout.Button("Clear Preview"))
                    LayoutWorkflow.ClearPreview();

                using (new EditorGUI.DisabledScope(!canApply))
                {
                    if (GUILayout.Button("Apply"))
                        ApplyContentLayout(layout, areaSource);
                }

                using (new EditorGUI.DisabledScope(layout.Locked))
                {
                    if (GUILayout.Button(layout.Locked ? "Locked" : "Delete"))
                        DeleteSelectedLayout();
                }
            }

            if (areaSource != null && !canApply)
            {
                EditorGUILayout.HelpBox(
                    "This layout belongs to a different scene or target area than the selected apply target.",
                    MessageType.Info);
            }
        }

        private void DrawLayoutApplyTargetSelector()
        {
            EditorGUILayout.LabelField("Apply Target", EditorStyles.boldLabel);
            _layoutTargetAreaSelector.Draw("Target Area");
        }

        private void PreviewContentLayout(SavedLayout layout, LayoutPreviewSlot slot)
        {
            if (!LayoutWorkflow.PreviewLayout(layout, slot, out string error))
                Debug.LogWarning(error);
        }

        private void ApplyContentLayout(SavedLayout layout, IAreaSource areaSource)
        {
            if (areaSource == null)
                return;

            bool confirmed = EditorUtility.DisplayDialog(
                "Apply Layout",
                $"Replace the currently generated objects for '{areaSource.SourceInfo.SourceName}' with layout '{layout.DisplayName}'?",
                "Apply",
                "Cancel");

            if (!confirmed)
                return;

            if (!LayoutWorkflow.ApplyLayout(layout, areaSource, out string error))
            {
                Debug.LogWarning(error);
                return;
            }

            Debug.Log($"Applied Genix layout '{layout.DisplayName}' to '{areaSource.SourceInfo.SourceName}'.");
        }

        private void DeleteSelectedLayout()
        {
            if (!_selectedLayout)
                return;

            bool confirmed = EditorUtility.DisplayDialog(
                "Delete Layout",
                $"Delete layout '{_selectedLayout.DisplayName}' and its saved prefab?",
                "Delete",
                "Cancel");

            if (!confirmed)
                return;

            SavedLayout layout = _selectedLayout;
            _selectedLayout = null;
            DestroySelectedObjectEditor();

            if (!LayoutWorkflow.DeleteLayout(layout, out string error))
                Debug.LogWarning(error);

            Repaint();
        }

        private void DrawLayoutSortDropdown()
        {
            LayoutSortMode[] modes =
            {
                LayoutSortMode.NewestFirst,
                LayoutSortMode.OldestFirst,
                LayoutSortMode.NameAscending,
                LayoutSortMode.NameDescending,
                LayoutSortMode.TargetArea,
                LayoutSortMode.ObjectCountDescending,
                LayoutSortMode.ObjectCountAscending
            };

            string[] labels =
            {
                "Newest First",
                "Oldest First",
                "Name Ascending",
                "Name Descending",
                "Target Area",
                "Object Count Descending",
                "Object Count Ascending"
            };

            _layoutSortMode = DrawSortDropdown(_layoutSortMode, modes, labels);
        }

        private static LayoutScopeFilter DrawLayoutScopePopup(LayoutScopeFilter current)
        {
            LayoutScopeFilter[] modes =
            {
                LayoutScopeFilter.CurrentScene,
                LayoutScopeFilter.CurrentTargetArea,
                LayoutScopeFilter.AllScenes
            };

            string[] labels =
            {
                "Current Scene",
                "Current Target Area",
                "All Scenes"
            };

            int selectedIndex = Array.IndexOf(modes, current);

            if (selectedIndex < 0)
                selectedIndex = 0;

            selectedIndex = EditorGUILayout.Popup("Scope", selectedIndex, labels);
            return modes[Mathf.Clamp(selectedIndex, 0, modes.Length - 1)];
        }

        private void ClearLayoutFilters()
        {
            _layoutSearch = string.Empty;
            _layoutScopeFilter = LayoutScopeFilter.CurrentScene;
            _layoutSortMode = LayoutSortMode.NewestFirst;
        }

        private bool MatchesLayoutSearch(SavedLayout layout)
        {
            if (string.IsNullOrWhiteSpace(_layoutSearch))
                return true;

            string search = _layoutSearch.Trim();

            return layout.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   (layout.TargetAreaName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   (layout.SceneName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   (layout.StyleName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   layout.AssetPool && layout.AssetPool.name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                   layout.AssetSummaries.Any(summary => (summary.AssetName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        private List<SavedLayout> SortLayouts(IEnumerable<SavedLayout> layouts)
        {
            return _layoutSortMode switch
            {
                LayoutSortMode.OldestFirst => layouts
                    .OrderBy(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                LayoutSortMode.NameAscending => layouts
                    .OrderBy(layout => layout.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                LayoutSortMode.NameDescending => layouts
                    .OrderByDescending(layout => layout.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                LayoutSortMode.TargetArea => layouts
                    .OrderBy(layout => layout.TargetAreaName, StringComparer.OrdinalIgnoreCase)
                    .ThenByDescending(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                LayoutSortMode.ObjectCountDescending => layouts
                    .OrderByDescending(layout => layout.ObjectCount)
                    .ThenByDescending(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                LayoutSortMode.ObjectCountAscending => layouts
                    .OrderBy(layout => layout.ObjectCount)
                    .ThenByDescending(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                _ => layouts
                    .OrderByDescending(layout => layout.Favorite)
                    .ThenByDescending(layout => layout.CreatedAt, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(layout => layout.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };
        }

        private IAreaSource CreateLayoutAreaSource()
        {
            return _layoutTargetAreaSelector.CreateAreaSource();
        }

        private static string GetLayoutListInfo(SavedLayout layout)
        {
            return $"{GetLayoutSceneLabel(layout)}    {GetLayoutTargetLabel(layout)}    {layout.ObjectCount} objects    {layout.CreatedAt}";
        }

        private static string GetLayoutSceneLabel(SavedLayout layout)
        {
            return string.IsNullOrWhiteSpace(layout.SceneName) ? "Unknown Scene" : layout.SceneName;
        }

        private static string GetLayoutTargetLabel(SavedLayout layout)
        {
            return string.IsNullOrWhiteSpace(layout.TargetAreaName) ? "Unknown Target Area" : layout.TargetAreaName;
        }
    }
}
