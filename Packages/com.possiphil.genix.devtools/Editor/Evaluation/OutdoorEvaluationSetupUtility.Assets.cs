using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Assets;
using Genix.Geometry;
using Genix.Placement;
using Genix.Semantics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Evaluation
{
    internal static partial class OutdoorEvaluationSetupUtility
    {

        private static SemanticTag GetOrCreateTag(string categoryName, string name, TagCategory category)
        {
            string folder = $"{TagFolder}/{categoryName}";
            EnsureFolder(folder);
            string path = $"{folder}/{name}.asset";
            SemanticTag tag = AssetDatabase.LoadAssetAtPath<SemanticTag>(path);
            if (!tag)
            {
                tag = ScriptableObject.CreateInstance<SemanticTag>();
                tag.name = name;
                tag.Initialize(category);
                AssetDatabase.CreateAsset(tag, path);
            }
            else
            {
                tag.SetCategory(category);
            }

            EditorUtility.SetDirty(tag);
            AssetCatalog catalog = AssetCatalogService.GetOrCreate();
            catalog.AddTag(tag);
            EditorUtility.SetDirty(catalog);
            return tag;
        }

        private static void SetEnum<T>(SerializedObject serialized, string name, T value) where T : struct, Enum =>
            serialized.FindProperty(name).enumValueIndex = Convert.ToInt32(value);

        private static void SetFloat(SerializedObject serialized, string name, float value) =>
            serialized.FindProperty(name).floatValue = value;

        private static void SetBool(SerializedObject serialized, string name, bool value) =>
            serialized.FindProperty(name).boolValue = value;
    }
}

