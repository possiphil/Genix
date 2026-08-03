using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Genix.Editor.Assets;
using Genix.Editor.Genix.Editor.Common;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    /// <summary>Provides guided semantic surface, facing, and capacity authoring.</summary>
    [CustomEditor(typeof(PlacementSurfaceDescriptor))]
    public sealed class PlacementSurfaceDescriptorEditor : UnityEditor.Editor
    {
        private SerializedProperty _surfaceTags;
        private SerializedProperty _noneTagCategories;
        private SerializedProperty _usePreferredForward;
        private SerializedProperty _limitCapacity;
        private SerializedProperty _maxCapacity;

        private void DrawSurfaceTags()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Surface Tags", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(
                           _surfaceTags.arraySize == 0 && _noneTagCategories.arraySize == 0))
                {
                    if (GUILayout.Button(new GUIContent(
                            "Reset",
                            "Reset every surface category to its default Any selection."), GUILayout.Width(52f)))
                    {
                        _surfaceTags.ClearArray();
                        _noneTagCategories.ClearArray();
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
                    "Create a tag category with Usage set to Surface or Asset and Surface before assigning surface tags.",
                    MessageType.Info);
                return;
            }

            foreach (TagCategory category in categories)
            {
                List<SemanticTag> availableTags = catalog.Tags
                    .Where(tag => tag && tag.Category == category)
                    .OrderBy(tag => tag.DisplayName)
                    .ToList();
                List<SemanticTag> selectedTags = GetTagsInCategory(category);

                TagSelectionField.Draw(
                    category.DisplayName,
                    category,
                    availableTags,
                    selectedTags,
                    null,
                    forceMultiSelect: true,
                    anySelected: ((PlacementSurfaceDescriptor)target).AcceptsAnyTag(category),
                    onChangedWithSpecialSelection: (tags, specialSelection) =>
                        SetCategorySelection(
                            category,
                            tags,
                            specialSelection == TagSelectionField.SpecialSelection.None),
                    showNoneOption: true,
                    showAnyOption: true);
            }
        }

        private List<SemanticTag> GetTagsInCategory(TagCategory category)
        {
            List<SemanticTag> tags = new();

            for (int i = 0; i < _surfaceTags.arraySize; i++)
            {
                SemanticTag tag = _surfaceTags.GetArrayElementAtIndex(i).objectReferenceValue as SemanticTag;

                if (tag && tag.Category == category)
                    tags.Add(tag);
            }

            return tags;
        }

        private void SetCategorySelection(
            TagCategory category,
            IReadOnlyList<SemanticTag> selectedTags,
            bool selectNone)
        {
            PlacementSurfaceDescriptor descriptor = (PlacementSurfaceDescriptor)target;
            Undo.RecordObject(descriptor, "Change Surface Tags");
            descriptor.SetCategorySelection(category, selectedTags, selectNone);
            EditorUtility.SetDirty(descriptor);
            serializedObject.Update();
        }
    }
}
