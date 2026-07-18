using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow
    {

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
    }
}
