using System;
using Genix.Assets;
using Genix.Placement;
using Genix.Semantics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.SpaceFoundation.Editor
{
    /// <summary>Creates and opens the optional first-run room that accompanies Starter Content.</summary>
    public static class StarterRoomSceneBuilder
    {
        private const string ScenePath = "Assets/Genix/Starter Content/Scenes/Starter Room.unity";
        private const string DeskPrefabPath = "Assets/Genix/Starter Content/Prefabs/Desk.prefab";
        private const string DeskDefinitionPath = "Assets/Genix/Assets/Starter Content/Definitions/Desk.asset";
        private const string WallMaterialPath = "Assets/Genix/Starter Content/Materials/Wall.mat";
        private const string FloorMaterialPath = "Assets/Genix/Starter Content/Materials/Floor.mat";
        private const float VoxelSize = 1f;
        private const float SurfaceThickness = 0.2f;

        private static void BuildRoomGeometry(
            Transform layout,
            Bounds bounds,
            Material floorMaterial,
            Material wallMaterial,
            SemanticTag floorTag,
            SemanticTag wallTag,
            SemanticTag ceilingTag)
        {
            GameObject geometry = new("Geometry");
            geometry.transform.SetParent(layout, false);

            float halfThickness = SurfaceThickness * 0.5f;
            CreateSurface(
                geometry.transform,
                "Floor",
                new Vector3(bounds.center.x, bounds.min.y - halfThickness, bounds.center.z),
                new Vector3(bounds.size.x, SurfaceThickness, bounds.size.z),
                floorMaterial,
                floorTag);
            CreateSurface(
                geometry.transform,
                "Ceiling",
                new Vector3(bounds.center.x, bounds.max.y + halfThickness, bounds.center.z),
                new Vector3(bounds.size.x, SurfaceThickness, bounds.size.z),
                wallMaterial,
                ceilingTag);
            CreateSurface(
                geometry.transform,
                "Wall Left",
                new Vector3(bounds.min.x - halfThickness, bounds.center.y, bounds.center.z),
                new Vector3(SurfaceThickness, bounds.size.y, bounds.size.z),
                wallMaterial,
                wallTag);
            CreateSurface(
                geometry.transform,
                "Wall Right",
                new Vector3(bounds.max.x + halfThickness, bounds.center.y, bounds.center.z),
                new Vector3(SurfaceThickness, bounds.size.y, bounds.size.z),
                wallMaterial,
                wallTag);
            CreateSurface(
                geometry.transform,
                "Wall Back",
                new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - halfThickness),
                new Vector3(bounds.size.x, bounds.size.y, SurfaceThickness),
                wallMaterial,
                wallTag);
            CreateSurface(
                geometry.transform,
                "Wall Front",
                new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + halfThickness),
                new Vector3(bounds.size.x, bounds.size.y, SurfaceThickness),
                wallMaterial,
                wallTag);
        }

        private static void BuildDesk(
            Scene scene,
            Transform layout,
            Bounds roomBounds,
            GameObject prefab,
            AssetDefinition definition)
        {
            GameObject desk = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (!desk)
                throw new InvalidOperationException("Unity could not instantiate the Starter Content desk.");

            desk.name = "Desk";
            desk.transform.SetParent(layout, true);
            desk.transform.position = new Vector3(roomBounds.center.x, roomBounds.min.y, roomBounds.center.z);
            desk.transform.rotation = Quaternion.identity;

            PlacementSurfaceDescriptor desktop = desk.GetComponentInChildren<PlacementSurfaceDescriptor>(true);
            AssetRelationAnchor anchor = desk.AddComponent<AssetRelationAnchor>();
            anchor.SetRepresentedAsset(definition);
            anchor.SetSupportSurface(desktop);
        }

        private static void BuildLightingAndCamera(Bounds roomBounds)
        {
            GameObject lightObject = new("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraObject.transform.position = roomBounds.center + new Vector3(6.5f, 4.5f, 6.5f);
            cameraObject.transform.rotation = Quaternion.LookRotation(
                roomBounds.center - cameraObject.transform.position,
                Vector3.up);
        }

        private static GameObject CreateSurface(
            Transform parent,
            string name,
            Vector3 worldCenter,
            Vector3 size,
            Material material,
            SemanticTag tag)
        {
            GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
            surface.name = name;
            surface.transform.SetParent(parent, true);
            surface.transform.position = worldCenter;
            surface.transform.rotation = Quaternion.identity;
            surface.transform.localScale = size;

            if (surface.TryGetComponent(out Renderer renderer))
                renderer.sharedMaterial = material;

            surface.AddComponent<PlacementSurfaceDescriptor>().SetSurfaceTags(new[] { tag });
            return surface;
        }

        private static SemanticTag FindTag(string categoryName, string tagName)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(SemanticTag)}", new[] { "Assets/Genix" }))
            {
                SemanticTag tag = AssetDatabase.LoadAssetAtPath<SemanticTag>(AssetDatabase.GUIDToAssetPath(guid));
                if (tag && tag.Category &&
                    string.Equals(tag.Category.DisplayName, categoryName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(tag.DisplayName, tagName, StringComparison.OrdinalIgnoreCase))
                {
                    return tag;
                }
            }

            return null;
        }
    }
}
