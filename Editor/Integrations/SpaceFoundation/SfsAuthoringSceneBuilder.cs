using System;
using System.Collections.Generic;
using System.Linq;
using SpaceFoundationSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.SpaceFoundation.Editor
{
    /// <summary>Creates undoable SFS scene objects from validated voxel-cell plans.</summary>
    internal static class SfsAuthoringSceneBuilder
    {
        public const string DelimiterLayerName = "SFS Delimiter";
        public const string SpaceLayerName = "SFS Space";

        public static SpaceFoundationSystem.SpaceFoundation FindSingleFoundation()
        {
            SpaceFoundationSystem.SpaceFoundation[] foundations = FindFoundations();
            return foundations.Length == 1 ? foundations[0] : null;
        }

        public static SpaceFoundationSystem.SpaceFoundation[] FindFoundations() =>
            Object.FindObjectsByType<SpaceFoundationSystem.SpaceFoundation>(FindObjectsInactive.Include);

        public static SpaceFoundationSystem.SpaceFoundation CreateFoundation(float voxelSize, Transform parent = null)
        {
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Create Space Foundation");

            GameObject gameObject = new("Space Foundation");
            Undo.RegisterCreatedObjectUndo(gameObject, "Create Space Foundation");
            if (parent)
                Undo.SetTransformParent(gameObject.transform, parent, "Parent Space Foundation");

            SpaceFoundationSystem.SpaceFoundation foundation = Undo.AddComponent<SpaceFoundationSystem.SpaceFoundation>(gameObject);
            foundation.voxelSize = Mathf.Max(0.001f, voxelSize);
            ConfigureFoundationLayerMask(foundation, out _);
            EditorUtility.SetDirty(foundation);
            Selection.activeGameObject = gameObject;
            Undo.CollapseUndoOperations(undoGroup);
            return foundation;
        }

        public static bool ConfigureFoundationLayerMask(
            SpaceFoundationSystem.SpaceFoundation foundation,
            out string error)
        {
            if (!foundation)
            {
                error = "No Space Foundation is selected.";
                return false;
            }

            if (!EnsureLayer(DelimiterLayerName, out int layer, out error))
                return false;

            int requiredMask = 1 << layer;
            if ((foundation.delimitingLayerMask.value & requiredMask) != requiredMask)
            {
                Undo.RecordObject(foundation, "Configure SFS Delimiter Layer");
                foundation.delimitingLayerMask |= requiredMask;
                EditorUtility.SetDirty(foundation);
            }

            return true;
        }

        public static bool EnsureLayer(string layerName, out int layer, out string error)
        {
            layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0)
            {
                error = string.Empty;
                return true;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets.Length == 0)
            {
                error = $"Unity's TagManager could not be opened to create the '{layerName}' layer.";
                return false;
            }

            SerializedObject tagManager = new(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty candidate = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(candidate.stringValue))
                    continue;

                candidate.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                layer = i;
                error = string.Empty;
                return true;
            }

            error = $"No free user layer is available for '{layerName}'.";
            return false;
        }

        public static void RunCompute()
        {
            if (!EditorApplication.ExecuteMenuItem("SFS/Compute Graph"))
                Debug.LogError("The SFS Compute Graph command is unavailable.");
        }
    }
}
