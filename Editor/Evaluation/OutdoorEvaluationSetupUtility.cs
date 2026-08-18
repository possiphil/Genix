using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Editor.Genix.Editor.Assets;
using Genix.Geometry;
using Genix.Orientation;
using Genix.Placement;
using Genix.Semantics;
using Genix.Styles;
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

        private static AssetPool GetOrCreatePool(
            IReadOnlyList<AssetDefinition> assets,
            SemanticTag signage,
            SemanticTag furniture,
            SemanticTag vehicle,
            SemanticTag camping)
        {
            AssetPool pool = AssetDatabase.LoadAssetAtPath<AssetPool>(PoolPath);
            if (!pool)
            {
                pool = ScriptableObject.CreateInstance<AssetPool>();
                pool.Initialize("Eval Outdoor Pool", AssetPoolMode.Static);
                AssetDatabase.CreateAsset(pool, PoolPath);
            }

            pool.Initialize("Eval Outdoor Pool", AssetPoolMode.Static);
            SetObjectArray(new SerializedObject(pool), "staticAssets", assets.Cast<UnityEngine.Object>());

            AssetPoolTagLimit signLimit = new();
            signLimit.Configure(signage, 3, 3);
            AssetPoolTagLimit benchLimit = new();
            benchLimit.Configure(furniture, 2, 2);
            AssetPoolTagLimit vehicleLimit = new();
            vehicleLimit.Configure(vehicle, 1, 1);
            AssetPoolTagLimit campLimit = new();
            campLimit.Configure(camping, 1, 1);
            pool.SetTagPlacementLimits(new[]
            {
                signLimit,
                benchLimit,
                vehicleLimit,
                campLimit
            });
            pool.SetAnchorGroupLimits(Array.Empty<AssetPoolAnchorGroupLimit>());
            EditorUtility.SetDirty(pool);
            return pool;
        }

        private static GenerationPreset GetOrCreatePreset(AssetPool pool, SemanticTag water)
        {
            StylePreset style = AssetDatabase.LoadAssetAtPath<StylePreset>(NaturalStylePath);
            if (!style)
                throw new InvalidOperationException("Natural style preset is missing.");

            SupportDistributionSettings supportDistribution = new(
                true,
                1,
                new[]
                {
                    new SupportDistributionRule(water, SupportDistributionRuleMode.ExactCount, 8)
                });
            LayerMask placementLayer = 1 << 8;
            GenerationPresetSettings settings = new(
                pool,
                style,
                RequestedObjectCount,
                PlacementTarget.Floor | PlacementTarget.Wall,
                TargetDistributionMode.Weighted,
                new TargetDistributionWeights(FloorCount, WallCount, 0, 0),
                AreaDecompositionMode.Fast,
                SurfaceDiscoveryMode.AllMatchingSurfacesInVolume,
                placementLayer,
                placementLayer,
                placementLayer,
                45f,
                60f,
                RelativePlacementSource.None,
                2f,
                ~0,
                true,
                12345,
                true,
                supportDistribution);

            GenerationPreset preset = AssetDatabase.LoadAssetAtPath<GenerationPreset>(PresetPath);
            if (!preset)
            {
                preset = ScriptableObject.CreateInstance<GenerationPreset>();
                preset.name = "OutdoorEval";
                AssetDatabase.CreateAsset(preset, PresetPath);
            }

            preset.Apply(settings);
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static void ConfigureDefinition(
            AssetDefinition definition,
            IEnumerable<SemanticTag> semanticTags,
            SemanticTag requiredSupport,
            PlacementType placementType,
            OrientationMode orientation,
            SurfaceFitMode fit,
            SurfaceAlignmentMode alignment,
            float maxHeightDifference,
            float minimumSupport,
            bool randomYaw,
            bool randomRoll = false,
            SurfaceHeightMode heightMode = SurfaceHeightMode.Average,
            float sinkOffset = 0f)
        {
            SerializedObject serialized = new(definition);
            SetObjectArray(serialized, "semanticTags", semanticTags.Cast<UnityEngine.Object>(), apply: false);
            SetObjectArray(serialized, "anyTagCategories", Array.Empty<UnityEngine.Object>(), apply: false);
            SetEnum(serialized, "placementType", placementType);
            SetEnum(serialized, "orientationMode", orientation);
            SetEnum(serialized, "surfaceFitMode", fit);
            SetEnum(serialized, "surfaceAlignmentMode", alignment);
            SetEnum(serialized, "surfaceHeightMode", heightMode);
            SetEnum(serialized, "wallVerticalPlacementMode", WallVerticalPlacementMode.FullWall);
            SetFloat(serialized, "placementHeight", 0f);
            SetFloat(serialized, "maxSurfaceHeightDifference", maxHeightDifference);
            SetFloat(serialized, "minSurfaceSupport", minimumSupport);
            SetFloat(serialized, "surfaceSinkOffset", sinkOffset);
            SetBool(serialized, "randomYawRotation", randomYaw);
            SetBool(serialized, "randomPitchRotation", false);
            SetBool(serialized, "randomRollRotation", randomRoll);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            definition.SetRequiredSupportTags(new[] { requiredSupport });
            definition.SetForbiddenSupportTags(Array.Empty<SemanticTag>());
            definition.SetRequiredSupportNoneCategories(Array.Empty<TagCategory>());
            definition.SetForbiddenSupportAnyCategories(Array.Empty<TagCategory>());
            definition.SetSpacingRules(Array.Empty<AssetSpacingRule>());
            definition.SetPlacementLimit(false, 1);
            definition.SetWallProximity(WallProximityMode.AnyDistance, 0f);
            definition.AssetRelativePlacement.Disable();
            definition.AssetRelativePlacement.DisablePathStations();
            definition.AssetRelativePlacement.SetCardinality(AssetRelativeCardinalityMode.Unlimited, 1);
            definition.PathPlacement.Disable();
            definition.RemoveMissingTags();
            EditorUtility.SetDirty(definition);
        }

        private static void ConfigureSurface(GameObject gameObject, SemanticTag supportTag)
        {
            PlacementSurfaceDescriptor descriptor = gameObject.GetComponent<PlacementSurfaceDescriptor>() ??
                                                    gameObject.AddComponent<PlacementSurfaceDescriptor>();
            descriptor.SetSurfaceTags(new[] { supportTag });
            descriptor.SetAllowedAssetTags(Array.Empty<SemanticTag>());
            descriptor.SetForbiddenAssetTags(Array.Empty<SemanticTag>());
            descriptor.SetCapacity(false, 0);
            descriptor.SetAssetCapacityRules(Array.Empty<PlacementSurfaceCapacityRule>());
            EditorUtility.SetDirty(descriptor);
        }

        private static void RemoveSurfaceDescriptor(GameObject gameObject)
        {
            foreach (PlacementSurfaceDescriptor descriptor in
                     gameObject.GetComponents<PlacementSurfaceDescriptor>())
            {
                UnityEngine.Object.DestroyImmediate(descriptor);
            }
        }

        private static void RemoveExclusionRegions(GameObject gameObject)
        {
            foreach (PlacementExclusionRegion region in gameObject.GetComponents<PlacementExclusionRegion>())
                UnityEngine.Object.DestroyImmediate(region);
        }

        private static void CreateWaterPlacementRegion(
            Transform parent,
            Terrain terrain,
            Collider water,
            SemanticTag supportTag,
            int layer)
        {
            Bounds waterBounds = water.bounds;
            Bounds terrainBounds = new(
                terrain.transform.position + terrain.terrainData.size * 0.5f,
                terrain.terrainData.size);
            const float edgeInset = 0.35f;
            float minimumX = waterBounds.min.x + edgeInset;
            float maximumX = waterBounds.max.x - edgeInset;
            float minimumZ = waterBounds.min.z + edgeInset;
            float maximumZ = waterBounds.max.z - edgeInset;
            float surfaceY = waterBounds.max.y;
            Vector3 origin = new(waterBounds.center.x, surfaceY + 0.03f, waterBounds.center.z);

            List<Vector3> vertices = new();
            List<int> triangles = new();
            for (int z = 0; z < WaterGridResolution; z++)
            {
                float z0 = Mathf.Lerp(minimumZ, maximumZ, z / (float)WaterGridResolution);
                float z1 = Mathf.Lerp(minimumZ, maximumZ, (z + 1f) / WaterGridResolution);
                for (int x = 0; x < WaterGridResolution; x++)
                {
                    float x0 = Mathf.Lerp(minimumX, maximumX, x / (float)WaterGridResolution);
                    float x1 = Mathf.Lerp(minimumX, maximumX, (x + 1f) / WaterGridResolution);
                    if (!IsExposedWaterCell(terrain, terrainBounds, surfaceY, x0, x1, z0, z1))
                        continue;

                    int first = vertices.Count;
                    vertices.Add(new Vector3(x0 - origin.x, 0f, z0 - origin.z));
                    vertices.Add(new Vector3(x1 - origin.x, 0f, z0 - origin.z));
                    vertices.Add(new Vector3(x0 - origin.x, 0f, z1 - origin.z));
                    vertices.Add(new Vector3(x1 - origin.x, 0f, z1 - origin.z));
                    triangles.Add(first);
                    triangles.Add(first + 2);
                    triangles.Add(first + 1);
                    triangles.Add(first + 1);
                    triangles.Add(first + 2);
                    triangles.Add(first + 3);
                }
            }

            if (triangles.Count == 0)
                throw new InvalidOperationException("Outdoor Water exposes no stable continuous placement region.");

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WaterPlacementMeshPath);
            if (!mesh)
            {
                mesh = new Mesh { name = "Outdoor Water Placement Region" };
                AssetDatabase.CreateAsset(mesh, WaterPlacementMeshPath);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            GameObject region = new("Water Placement Region");
            region.layer = layer;
            region.transform.SetParent(parent, true);
            region.transform.SetPositionAndRotation(origin, Quaternion.identity);
            MeshCollider regionCollider = region.AddComponent<MeshCollider>();
            regionCollider.sharedMesh = mesh;
            regionCollider.convex = false;
            ConfigureSurface(region, supportTag);
        }

        private static bool IsExposedWaterCell(
            Terrain terrain,
            Bounds terrainBounds,
            float surfaceY,
            float x0,
            float x1,
            float z0,
            float z1)
        {
            return IsExposedWaterPoint(terrain, terrainBounds, surfaceY, x0, z0) &&
                   IsExposedWaterPoint(terrain, terrainBounds, surfaceY, x1, z0) &&
                   IsExposedWaterPoint(terrain, terrainBounds, surfaceY, x0, z1) &&
                   IsExposedWaterPoint(terrain, terrainBounds, surfaceY, x1, z1);
        }

        private static bool IsExposedWaterPoint(
            Terrain terrain,
            Bounds terrainBounds,
            float surfaceY,
            float x,
            float z)
        {
            if (x < terrainBounds.min.x || x > terrainBounds.max.x ||
                z < terrainBounds.min.z || z > terrainBounds.max.z)
            {
                return false;
            }

            Vector3 point = new(x, surfaceY, z);
            float terrainY = terrain.SampleHeight(point) + terrain.transform.position.y;
            return surfaceY - terrainY >= MinimumWaterDepth;
        }

        private static void ConfigureBridgeExclusion(
            GameObject path,
            IReadOnlyCollection<Transform> pathSegments,
            Transform semanticRoot)
        {
            HashSet<Transform> segments = new(pathSegments);
            Transform[] bridgeRoots = path.transform
                .Cast<Transform>()
                .Where(child => !segments.Contains(child))
                .ToArray();

            Bounds combined = default;
            bool hasBounds = false;
            foreach (Transform bridgeRoot in bridgeRoots)
            {
                RemoveSurfaceDescriptor(bridgeRoot.gameObject);
                if (!BoundsUtility.TryGetRendererBounds(bridgeRoot, out Bounds bounds, true, false))
                    continue;

                if (!hasBounds)
                {
                    combined = bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(bounds);
                }
            }

            if (!hasBounds)
                return;

            GameObject exclusionObject = new("Bridge Exclusion Region");
            exclusionObject.transform.SetParent(semanticRoot, true);
            exclusionObject.transform.SetPositionAndRotation(combined.center, Quaternion.identity);
            PlacementExclusionRegion exclusion = exclusionObject.AddComponent<PlacementExclusionRegion>();
            exclusion.ConfigureBox(
                Vector3.zero,
                combined.size + new Vector3(0.4f, 0.4f, 0.4f),
                PlacementTarget.Floor | PlacementTarget.Wall);
            exclusion.SetExemptAssetTags(Array.Empty<SemanticTag>());
            EditorUtility.SetDirty(exclusion);
        }

        private static Vector3 GetTerrainPoint(Terrain terrain, Vector3 position)
        {
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            return position;
        }

        private static float GetTerrainSteepness(Terrain terrain, Vector3 position)
        {
            Vector3 local = position - terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            return terrain.terrainData.GetSteepness(
                Mathf.Clamp01(local.x / Mathf.Max(0.01f, size.x)),
                Mathf.Clamp01(local.z / Mathf.Max(0.01f, size.z)));
        }

        private static Dictionary<string, AssetDefinition> LoadDefinitions(IEnumerable<string> names)
        {
            Dictionary<string, AssetDefinition> definitions = new(StringComparer.Ordinal);
            List<string> missing = new();
            foreach (string name in names.Distinct())
            {
                AssetDefinition definition = AssetDatabase.LoadAssetAtPath<AssetDefinition>(
                    $"{DefinitionFolder}/{name}.asset");
                if (definition)
                    definitions[name] = definition;
                else
                    missing.Add(name);
            }

            if (missing.Count > 0)
                throw new InvalidOperationException($"Missing Outdoor Genix assets: {string.Join(", ", missing)}.");

            return definitions;
        }

        private static SemanticTag ResolveSizeTag(
            AssetDefinition definition,
            IReadOnlyDictionary<string, SemanticTag> tags)
        {
            float largest = Mathf.Max(definition.BoundsSize.x, definition.BoundsSize.y, definition.BoundsSize.z);
            string key = largest switch
            {
                < 0.75f => "Tiny",
                < 1.5f => "Small",
                < 3f => "Medium",
                < 6f => "Large",
                _ => "Huge"
            };
            return tags[key];
        }

        private static TagCategory LoadCategory(string name)
        {
            TagCategory category = AssetDatabase.LoadAssetAtPath<TagCategory>($"{CategoryFolder}/{name}.asset");
            return category ? category : throw new InvalidOperationException($"Tag category '{name}' is missing.");
        }

        private static SemanticTag LoadTag(string category, string name)
        {
            SemanticTag tag = AssetDatabase.LoadAssetAtPath<SemanticTag>($"{TagFolder}/{category}/{name}.asset");
            return tag ? tag : throw new InvalidOperationException($"Semantic tag '{category}/{name}' is missing.");
        }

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

        private static void SetObjectArray(
            SerializedObject serialized,
            string propertyName,
            IEnumerable<UnityEngine.Object> values,
            bool apply = true)
        {
            SerializedProperty property = serialized.FindProperty(propertyName) ??
                                          throw new InvalidOperationException(
                                              $"Serialized property '{propertyName}' is missing on {serialized.targetObject.name}.");
            UnityEngine.Object[] normalized = values?.Where(value => value).Distinct().ToArray() ??
                                                Array.Empty<UnityEngine.Object>();
            property.arraySize = normalized.Length;
            for (int i = 0; i < normalized.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = normalized[i];

            if (apply)
                serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum<T>(SerializedObject serialized, string name, T value) where T : struct, Enum =>
            serialized.FindProperty(name).enumValueIndex = Convert.ToInt32(value);

        private static void SetFloat(SerializedObject serialized, string name, float value) =>
            serialized.FindProperty(name).floatValue = value;

        private static void SetBool(SerializedObject serialized, string name, bool value) =>
            serialized.FindProperty(name).boolValue = value;

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException($"Invalid Unity asset folder '{path}'.");

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

    }
}
