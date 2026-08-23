using System;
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
    }
}
