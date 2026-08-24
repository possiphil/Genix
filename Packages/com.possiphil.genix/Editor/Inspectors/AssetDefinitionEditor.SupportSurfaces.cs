using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Assets;
using Genix.Editor.Common;
using Genix.Editor.UI;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    public sealed partial class AssetDefinitionEditor
    {

        private void DrawSupportTagList(
            SerializedProperty property,
            SerializedProperty specialCategories,
            bool isRequired,
            string title,
            string tooltip)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(new GUIContent(title, tooltip), EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(
                           property.arraySize == 0 && specialCategories.arraySize == 0))
                {
                    if (GUILayout.Button(new GUIContent(
                            "Reset",
                            isRequired
                                ? "Reset every category to Any."
                                : "Reset every category to None."), GUILayout.Width(52f)))
                    {
                        property.ClearArray();
                        specialCategories.ClearArray();
                        GUI.FocusControl(null);
                    }
                }
            }

            AssetCatalog catalog = AssetCatalogService.GetOrCreate();
            List<TagCategory> categories = catalog.Categories
                .Where(category => category && category.SupportsSurfaces)
                .OrderBy(category => category.DisplayName)
                .ToList();

            if (categories.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Create a tag category with Usage set to Surface or Asset and Surface before assigning support tags.",
                    MessageType.Warning);
                return;
            }

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (TagCategory category in categories)
                {
                    List<SemanticTag> availableTags = catalog.Tags
                        .Where(tag => tag && tag.Category == category)
                        .OrderBy(tag => tag.DisplayName)
                        .ToList();
                    List<SemanticTag> selectedTags = GetTags(property)
                        .Where(tag => tag.Category == category)
                        .ToList();
                    bool specialSelected = ContainsCategory(specialCategories, category);
                    bool anySelected = isRequired
                        ? !specialSelected && selectedTags.Count == 0
                        : specialSelected;

                    TagSelectionField.Draw(
                        category.DisplayName,
                        category,
                        availableTags,
                        selectedTags,
                        null,
                        forceMultiSelect: true,
                        anySelected: anySelected,
                        onChangedWithSpecialSelection: (tags, specialSelection) =>
                            SetSupportSelection(
                                property,
                                specialCategories,
                                category,
                                tags,
                                specialSelection,
                                isRequired),
                        showNoneOption: true,
                        showAnyOption: true);
                }
            }
        }

        private static bool ContainsCategory(SerializedProperty property, TagCategory category) =>
            GetCategories(property).Contains(category);

        private void SetSupportSelection(
            SerializedProperty property,
            SerializedProperty specialCategories,
            TagCategory category,
            IReadOnlyList<SemanticTag> selectedTags,
            TagSelectionField.SpecialSelection specialSelection,
            bool isRequired)
        {
            serializedObject.Update();

            for (int i = property.arraySize - 1; i >= 0; i--)
            {
                SemanticTag existing = property.GetArrayElementAtIndex(i).objectReferenceValue as SemanticTag;

                if (!existing || existing.Category == category)
                    property.DeleteArrayElementAtIndex(i);
            }

            for (int i = specialCategories.arraySize - 1; i >= 0; i--)
            {
                TagCategory existing = specialCategories
                    .GetArrayElementAtIndex(i).objectReferenceValue as TagCategory;

                if (!existing || existing == category)
                    specialCategories.DeleteArrayElementAtIndex(i);
            }

            bool selectSpecialCategory = selectedTags.Count == 0 &&
                                         (isRequired
                                             ? specialSelection == TagSelectionField.SpecialSelection.None
                                             : specialSelection == TagSelectionField.SpecialSelection.Any);

            if (selectSpecialCategory)
            {
                int specialIndex = specialCategories.arraySize;
                specialCategories.InsertArrayElementAtIndex(specialIndex);
                specialCategories.GetArrayElementAtIndex(specialIndex).objectReferenceValue = category;
            }

            foreach (SemanticTag tag in selectedTags.Where(tag => tag && tag.Category == category).Distinct())
            {
                int index = property.arraySize;
                property.InsertArrayElementAtIndex(index);
                property.GetArrayElementAtIndex(index).objectReferenceValue = tag;
            }

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }
}
