using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Assets;
using Genix.Editor.UI;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    public sealed partial class AssetDefinitionEditor
    {

        private static void DrawAssetTagField(
            SerializedProperty property,
            string fieldLabel,
            string tooltip)
        {
            SemanticTag current = property.objectReferenceValue as SemanticTag;
            string label = current ? current.DisplayName : "Select Asset Tag";
            Rect rect = EditorGUILayout.GetControlRect();
            rect = EditorGUI.PrefixLabel(rect, new GUIContent(fieldLabel, tooltip));

            if (!EditorGUI.DropdownButton(rect, new GUIContent(label), FocusType.Keyboard))
                return;

            GenericMenu menu = new();
            menu.AddItem(new GUIContent("None"), !current, () =>
            {
                property.serializedObject.Update();
                property.objectReferenceValue = null;
                property.serializedObject.ApplyModifiedProperties();
            });
            menu.AddSeparator(string.Empty);

            AssetCatalog catalog = AssetCatalogService.GetOrCreate();
            foreach (SemanticTag tag in catalog.Tags
                         .Where(tag => tag && tag.SupportsAssets)
                         .OrderBy(tag => tag.Category.DisplayName)
                         .ThenBy(tag => tag.DisplayName))
            {
                SemanticTag captured = tag;
                menu.AddItem(
                    new GUIContent($"{tag.Category.DisplayName}/{tag.DisplayName}"),
                    current == tag,
                    () =>
                    {
                        property.serializedObject.Update();
                        property.objectReferenceValue = captured;
                        property.serializedObject.ApplyModifiedProperties();
                    });
            }

            menu.DropDown(rect);
        }
    }
}

