using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Genix.Editor.Common
{
    public static class TagSelectionField
    {
        public enum SpecialSelection
        {
            None,
            Any
        }

        private static string GetSelectionLabel(IReadOnlyList<SemanticTag> selection, bool anySelected, bool showNoneOption)
        {
            if (anySelected)
                return "Any";

            return selection.Count switch
            {
                0 => showNoneOption ? "None" : "Any",
                1 => selection[0].DisplayName,
                2 => $"{selection[0].DisplayName}, {selection[1].DisplayName}",
                _ => $"{selection.Count} selected"
            };
        }

        private static void NotifyChanged(Action<IReadOnlyList<SemanticTag>> onChanged, Action<IReadOnlyList<SemanticTag>, SpecialSelection> onChangedWithSpecialSelection,
            IReadOnlyList<SemanticTag> selectedTags, SpecialSelection specialSelection)
        {
            if (onChangedWithSpecialSelection != null)
            {
                onChangedWithSpecialSelection(selectedTags, specialSelection);
                return;
            }

            onChanged?.Invoke(selectedTags);
        }

        private sealed class TagSelectionPopup : PopupWindowContent
        {
            private const float RowHeight = 20f;
            private const float VerticalPadding = 4f;
            private const float MaxHeight = 260f;

            private readonly List<SemanticTag> _tags;
            private readonly List<SemanticTag> _selection;
            private bool _anySelected;
            private readonly Action<IReadOnlyList<SemanticTag>> _onChanged;
            private readonly Action<IReadOnlyList<SemanticTag>, SpecialSelection> _onChangedWithSpecialSelection;
            private readonly bool _showNoneOption;
            private readonly float _width;

            private Vector2 _scroll;

            public TagSelectionPopup(IReadOnlyList<SemanticTag> tags, IReadOnlyList<SemanticTag> selection, bool anySelected, Action<IReadOnlyList<SemanticTag>> onChanged,
                Action<IReadOnlyList<SemanticTag>, SpecialSelection> onChangedWithSpecialSelection, bool showNoneOption, float width)
            {
                _tags = tags.Where(tag => tag).ToList();
                _selection = selection.Where(tag => tag).ToList();
                _anySelected = anySelected;
                _onChanged = onChanged;
                _onChangedWithSpecialSelection = onChangedWithSpecialSelection;
                _showNoneOption = showNoneOption;
                _width = Mathf.Max(180f, width);
            }

            public override Vector2 GetWindowSize()
            {
                int specialRows = _showNoneOption ? 2 : 1;
                float targetHeight = VerticalPadding * 2f + (_tags.Count + specialRows) * RowHeight;
                return new Vector2(_width, Mathf.Min(MaxHeight, targetHeight));
            }

            public override void OnGUI(Rect rect)
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll);

                if (_showNoneOption)
                    DrawRow("None", !_anySelected && _selection.Count == 0, SelectNone);

                bool anyRowSelected = _showNoneOption ? _anySelected : _selection.Count == 0;

                DrawRow("Any", anyRowSelected, SelectAny);

                foreach (SemanticTag tag in _tags)
                    DrawTagRow(tag);

                EditorGUILayout.EndScrollView();
            }

            private void DrawTagRow(SemanticTag tag)
            {
                bool isSelected = _selection.Contains(tag);

                DrawRow(tag.DisplayName, isSelected, () =>
                {
                    if (isSelected)
                        _selection.Remove(tag);
                    else
                        _selection.Add(tag);

                    _anySelected = false;
                    NotifyChanged(SpecialSelection.None);
                    editorWindow.Repaint();
                });
            }

            private void SelectNone()
            {
                _selection.Clear();
                _anySelected = false;

                NotifyChanged(SpecialSelection.None);
                editorWindow.Repaint();
            }

            private void SelectAny()
            {
                _selection.Clear();
                _anySelected = true;

                NotifyChanged(SpecialSelection.Any);
                editorWindow.Repaint();
            }

            private void DrawRow(string label, bool selected, Action onClick)
            {
                Rect rowRect = EditorGUILayout.GetControlRect(false, RowHeight);

                if (rowRect.Contains(Event.current.mousePosition))
                    EditorGUI.DrawRect(rowRect, new Color(1f, 1f, 1f, 0.08f));

                if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
                    onClick?.Invoke();

                Rect checkRect = new(rowRect.x + 6f, rowRect.y, 18f, rowRect.height);
                Rect labelRect = new(rowRect.x + 26f, rowRect.y, rowRect.width - 32f, rowRect.height);

                if (selected)
                    GUI.Label(checkRect, "✓");

                GUI.Label(labelRect, label);
            }

            private void NotifyChanged(SpecialSelection specialSelection)
            {
                TagSelectionField.NotifyChanged(_onChanged, _onChangedWithSpecialSelection, _selection.ToArray(), specialSelection);
            }
        }
    }
}
