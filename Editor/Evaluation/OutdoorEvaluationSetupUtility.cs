using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Evaluation
{
    /// <summary>Builds the reproducible semantic configuration used by the outdoor thesis evaluation.</summary>
    internal static class OutdoorEvaluationSetupUtility
    {
        internal const string ScenePath =
            "Packages/com.possiphil.genix/Evaluation/Scenes/RealWorld/OutdoorEnvironment.unity";
        internal const string PoolPath = "Assets/Genix/Assets/Pools/EvalOutdoorPool.asset";
        internal const string PresetPath = "Assets/Genix/Generation Presets/OutdoorEval.asset";

        private const string RequestAssetPath = "Assets/Genix/Evaluations/OutdoorSetup.request.txt";
        private const string TriggerAssetPath = "Assets/Genix/Evaluations/OutdoorSetupTrigger.cs";
        private const string DefinitionFolder = "Assets/Genix/Assets/Definitions";
        private const string TagFolder = "Assets/Genix/Assets/Tags/Values";
        private const string CategoryFolder = "Assets/Genix/Assets/Tags/Categories";
        private const string NaturalStylePath = "Assets/Genix/Presets/Natural.asset";
        private const string WaterPlacementMeshPath =
            "Assets/Genix/Evaluations/Generated/Outdoor Water Placement Region.asset";
        private const string SemanticRootName = "Genix Outdoor Semantics";
        private const int SetupRevision = 10;
        private const int RequestedObjectCount = 60;
        private const int FloorCount = 54;
        private const int WallCount = 6;
        private const int MaximumBollardStationCount = 6;
        private const int MaximumBollardCount = MaximumBollardStationCount * 2;
        private const float BollardSpacing = 5f;
        private const float BollardPathOffset = 2.15f;
        private const int WaterGridResolution = 32;
        private const float MinimumWaterDepth = 0.2f;

        private static readonly string[] TemperateTreeNames =
        {
            "Big Bare Tree",
            "Bushy Tree",
            "Eiche",
            "Pine Tree",
            "Small Bare Tree1",
            "Small Bare Tree2",
            "Tall Tree",
            "Tree"
        };

        private static readonly string[] PalmTreeNames =
        {
            "Big Palm Tree1",
            "Big Palm Tree2",
            "Small Palm Tree"
        };

        private static readonly string[] BushNames =
        {
            "SmallBush1",
            "SmallBush2",
            "MediumBush1",
            "MediumBush2",
            "MediumBush3",
            "LargeBush1",
            "LargeBush2"
        };

        private static readonly string[] GroundRockNames =
        {
            "Small Ground Rock",
            "Medium Ground Rock",
            "Large Ground Rock",
            "Boulder"
        };

        private static GameObject FindSceneObject(Scene scene, string name) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Select(transform => transform.gameObject)
            .FirstOrDefault(gameObject => gameObject.name == name);

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
        }

        private static bool SaveLoadedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty && string.IsNullOrWhiteSpace(scene.path))
                    return false;
            }

            return EditorSceneManager.SaveOpenScenes();
        }

        private static void SetEnum<T>(SerializedObject serialized, string name, T value) where T : struct, Enum =>
            serialized.FindProperty(name).enumValueIndex = Convert.ToInt32(value);

        private static void SetFloat(SerializedObject serialized, string name, float value) =>
            serialized.FindProperty(name).floatValue = value;

        private static void SetBool(SerializedObject serialized, string name, bool value) =>
            serialized.FindProperty(name).boolValue = value;

    }
}
