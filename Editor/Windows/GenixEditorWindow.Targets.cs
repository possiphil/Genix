using System;
using System.Collections.Generic;
using Genix.Core;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow
    {

        private PlacementTarget GetEffectivePlacementTargets()
        {
            return NormalizePlacementTargets(_placementTargets);
        }

        private static PlacementTarget NormalizePlacementTargets(PlacementTarget placementTargets)
        {
            return placementTargets & PlacementTarget.All;
        }

        private static int GetSelectedTargetCount(PlacementTarget targets)
        {
            targets = NormalizePlacementTargets(targets);
            int count = 0;

            if ((targets & PlacementTarget.Floor) != 0)
                count++;

            if ((targets & PlacementTarget.Wall) != 0)
                count++;

            if ((targets & PlacementTarget.Ceiling) != 0)
                count++;

            if ((targets & PlacementTarget.InsideSpace) != 0)
                count++;

            return count;
        }

        private void DrawPlacementTargetDropdown()
        {
            _placementTargets = NormalizePlacementTargets(_placementTargets);

            Rect controlRect = EditorGUILayout.GetControlRect();
            Rect dropdownRect = EditorGUI.PrefixLabel(controlRect, new GUIContent("Placement Targets"));

            if (!EditorGUI.DropdownButton(dropdownRect, new GUIContent(GetPlacementTargetLabel(_placementTargets)), FocusType.Keyboard))
                return;

            PopupWindow.Show(
                dropdownRect,
                new PlacementTargetPopup(
                    _placementTargets,
                    dropdownRect.width,
                    SetPlacementTargets));
        }

        private void SetPlacementTargets(PlacementTarget targets)
        {
            _placementTargets = NormalizePlacementTargets(targets);
            Repaint();
        }

        private static string GetPlacementTargetLabel(PlacementTarget targets)
        {
            targets = NormalizePlacementTargets(targets);

            if (targets == PlacementTarget.All)
                return "Any";

            if (targets == PlacementTarget.None)
                return "Select Target";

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

        private sealed class PlacementTargetPopup : PopupWindowContent
        {
            private const float RowHeight = 20f;
            private const float VerticalPadding = 4f;

            private readonly float _width;
            private readonly Action<PlacementTarget> _onChanged;

            private PlacementTarget _targets;

            public PlacementTargetPopup(
                PlacementTarget targets,
                float width,
                Action<PlacementTarget> onChanged)
            {
                _targets = NormalizePlacementTargets(targets);
                _width = width;
                _onChanged = onChanged;
            }

            public override Vector2 GetWindowSize()
            {
                return new Vector2(_width, VerticalPadding * 2f + RowHeight * 6f);
            }

            public override void OnGUI(Rect rect)
            {
                GUILayout.Space(VerticalPadding);

                DrawRow("None", _targets == PlacementTarget.None, SelectNone);
                DrawRow("Any", _targets == PlacementTarget.All, SelectAny);
                DrawTargetRow("Floor", PlacementTarget.Floor);
                DrawTargetRow("Wall", PlacementTarget.Wall);
                DrawTargetRow("Ceiling", PlacementTarget.Ceiling);
                DrawTargetRow("Inside Space", PlacementTarget.InsideSpace);
            }

            private void DrawTargetRow(string label, PlacementTarget target)
            {
                DrawRow(label, (_targets & target) != 0, () => ToggleTarget(target));
            }

            private void SelectAny()
            {
                SetTargets(PlacementTarget.All);
            }

            private void SelectNone()
            {
                SetTargets(PlacementTarget.None);
            }

            private void ToggleTarget(PlacementTarget target)
            {
                PlacementTarget updatedTargets = (_targets & target) != 0
                    ? _targets & ~target
                    : _targets | target;

                SetTargets(updatedTargets);
            }

            private void SetTargets(PlacementTarget targets)
            {
                _targets = NormalizePlacementTargets(targets);
                _onChanged?.Invoke(_targets);
                editorWindow.Repaint();
            }

            private static void DrawRow(string label, bool selected, Action onClick)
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
        }

    }
}
