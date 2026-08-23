using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Semantics;
using Genix.Styles;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Infrastructure
{
    internal sealed class StarterContentBuildResult
    {
        public bool Success;
        public string Error = string.Empty;
        public int CreatedCount;
        public int ReusedCount;
        public GenerationPreset GenerationPreset;
    }

    /// <summary>Builds the editable assets used by the first-run designer workflow.</summary>
    internal static class StarterContentBuilder
    {
        internal const string Root = ProjectContentPaths.Root + "/Starter Content";
        internal const string DefinitionsRoot = ProjectContentPaths.AssetsRoot + "/Starter Content/Definitions";
        internal const string PoolsRoot = ProjectContentPaths.AssetsRoot + "/Starter Content/Pools";
        internal const string CategoriesRoot = ProjectContentPaths.AssetsRoot + "/Starter Content/Tags/Categories";
        internal const string TagsRoot = ProjectContentPaths.AssetsRoot + "/Starter Content/Tags/Values";
        internal const string PrefabsRoot = Root + "/Prefabs";
        internal const string MaterialsRoot = Root + "/Materials";
        internal const string ScenesRoot = Root + "/Scenes";
        internal const string StarterRoomScenePath = ScenesRoot + "/Starter Room.unity";
        internal const string StarterPresetPath = ProjectContentPaths.GenerationPresets + "/Starter Room.asset";

        private const int StarterObjectCount = 8;

        internal static readonly IReadOnlyList<string> StarterAssetNames = new[]
        {
            "Desk",
            "Monitor",
            "Keyboard",
            "Mouse",
            "Coffee Mug",
            "Chair",
            "Cargo Box",
            "Warning Sign",
            "Ceiling Light"
        };

        public static bool IsInstalled =>
            AssetDatabase.LoadAssetAtPath<GenerationPreset>(StarterPresetPath);

        internal static GenerationPresetSettings CreateGenerationSettings(
            AssetPool pool,
            StylePreset style)
        {
            return new GenerationPresetSettings(
                pool,
                style,
                StarterObjectCount,
                PlacementTarget.Floor | PlacementTarget.Wall | PlacementTarget.Ceiling,
                TargetDistributionMode.Random,
                TargetDistributionWeights.Default,
                AreaDecompositionMode.Fast,
                SurfaceDiscoveryMode.AllMatchingSurfacesInVolume,
                ~0,
                ~0,
                ~0,
                60f,
                60f,
                RelativePlacementSource.None,
                2f,
                ~0,
                false,
                12345,
                true,
                SupportDistributionSettings.Disabled);
        }

        private static void EnsureFolders()
        {
            AssetFileService.EnsureFolders(
                Root,
                DefinitionsRoot,
                PoolsRoot,
                CategoriesRoot,
                TagsRoot,
                PrefabsRoot,
                MaterialsRoot,
                ScenesRoot,
                ProjectContentPaths.StylePresets,
                ProjectContentPaths.GenerationPresets);
        }

        private static StarterTaxonomy BuildTaxonomy(StarterContentBuildResult result)
        {
            TagCategory environment = EnsureCategory("Environment", TagCategoryUsage.Asset, true, result);
            TagCategory support = EnsureCategory("Support Type", TagCategoryUsage.Surface, true, result);
            TagCategory role = EnsureCategory("Role", TagCategoryUsage.Asset, true, result);
            TagCategory function = EnsureCategory("Function", TagCategoryUsage.Asset, true, result);
            TagCategory theme = EnsureCategory("Theme", TagCategoryUsage.Asset, true, result);
            TagCategory size = EnsureCategory("Size", TagCategoryUsage.Asset, false, result);

            return new StarterTaxonomy
            {
                Indoor = EnsureTag("Indoor", environment, result),
                Outdoor = EnsureTag("Outdoor", environment, result),
                Floor = EnsureTag("Floor", support, result),
                Wall = EnsureTag("Wall", support, result),
                Ceiling = EnsureTag("Ceiling", support, result),
                Desktop = EnsureTag("Desktop", support, result),
                Shelf = EnsureTag("Shelf", support, result),
                Terrain = EnsureTag("Terrain", support, result),
                Path = EnsureTag("Path", support, result),
                Water = EnsureTag("Water", support, result),
                Prop = EnsureTag("Prop", role, result),
                Furniture = EnsureTag("Furniture", role, result),
                Decoration = EnsureTag("Decoration", role, result),
                Lighting = EnsureTag("Lighting", role, result),
                Signage = EnsureTag("Signage", role, result),
                Structure = EnsureTag("Structure", role, result),
                Vegetation = EnsureTag("Vegetation", role, result),
                Display = EnsureTag("Display", function, result),
                Utility = EnsureTag("Utility", function, result),
                FunctionPath = EnsureTag("Path", function, result),
                RestArea = EnsureTag("Rest Area", function, result),
                Natural = EnsureTag("Natural", theme, result),
                Industrial = EnsureTag("Industrial", theme, result),
                Minimal = EnsureTag("Minimal", theme, result),
                Urban = EnsureTag("Urban", theme, result),
                SciFi = EnsureTag("Sci-Fi", theme, result),
                Fantasy = EnsureTag("Fantasy", theme, result),
                Tiny = EnsureTag("Tiny", size, result),
                Small = EnsureTag("Small", size, result),
                Medium = EnsureTag("Medium", size, result),
                Large = EnsureTag("Large", size, result),
                Huge = EnsureTag("Huge", size, result)
            };
        }

        private static TagCategory EnsureCategory(
            string name,
            TagCategoryUsage usage,
            bool allowMultiple,
            StarterContentBuildResult result)
        {
            List<TagCategory> categories = AssetFileService.FindAssets<TagCategory>(ProjectContentPaths.AssetsRoot);
            TagCategory category = categories.FirstOrDefault(candidate =>
                candidate &&
                string.Equals(candidate.DisplayName, name, StringComparison.OrdinalIgnoreCase) &&
                IsCompatibleUsage(candidate, usage));
            if (category)
            {
                result.ReusedCount++;
                return category;
            }

            string assetName = categories.Any(candidate =>
                candidate && string.Equals(candidate.DisplayName, name, StringComparison.OrdinalIgnoreCase))
                ? $"Starter {name}"
                : name;
            string path = $"{CategoriesRoot}/{AssetFileService.SanitizeName(assetName)}.asset";
            category = AssetDatabase.LoadAssetAtPath<TagCategory>(path);
            if (category)
            {
                result.ReusedCount++;
                return category;
            }

            category = ScriptableObject.CreateInstance<TagCategory>();
            category.name = assetName;
            category.Initialize(allowMultiple, usage);
            AssetDatabase.CreateAsset(category, path);
            result.CreatedCount++;
            return category;
        }

        private static SemanticTag EnsureTag(
            string name,
            TagCategory category,
            StarterContentBuildResult result)
        {
            SemanticTag existing = AssetFileService.FindAssets<SemanticTag>(ProjectContentPaths.AssetsRoot)
                .FirstOrDefault(tag =>
                    tag && tag.Category == category &&
                    string.Equals(tag.DisplayName, name, StringComparison.OrdinalIgnoreCase));
            if (existing)
            {
                result.ReusedCount++;
                return existing;
            }

            string folder = $"{TagsRoot}/{AssetFileService.SanitizeName(category.DisplayName)}";
            AssetFileService.EnsureFolder(folder);
            string path = $"{folder}/{AssetFileService.SanitizeName(name)}.asset";
            SemanticTag tag = ScriptableObject.CreateInstance<SemanticTag>();
            tag.name = name;
            tag.Initialize(category);
            AssetDatabase.CreateAsset(tag, path);
            result.CreatedCount++;
            return tag;
        }

        private static bool IsCompatibleUsage(TagCategory category, TagCategoryUsage requested)
        {
            return requested switch
            {
                TagCategoryUsage.Asset => category.SupportsAssets,
                TagCategoryUsage.Surface => category.SupportsSurfaces,
                _ => category.SupportsAssets && category.SupportsSurfaces
            };
        }

        private sealed class StarterTaxonomy
        {
            public SemanticTag Indoor;
            public SemanticTag Outdoor;
            public SemanticTag Floor;
            public SemanticTag Wall;
            public SemanticTag Ceiling;
            public SemanticTag Desktop;
            public SemanticTag Shelf;
            public SemanticTag Terrain;
            public SemanticTag Path;
            public SemanticTag Water;
            public SemanticTag Prop;
            public SemanticTag Furniture;
            public SemanticTag Decoration;
            public SemanticTag Lighting;
            public SemanticTag Signage;
            public SemanticTag Structure;
            public SemanticTag Vegetation;
            public SemanticTag Display;
            public SemanticTag Utility;
            public SemanticTag FunctionPath;
            public SemanticTag RestArea;
            public SemanticTag Natural;
            public SemanticTag Industrial;
            public SemanticTag Minimal;
            public SemanticTag Urban;
            public SemanticTag SciFi;
            public SemanticTag Fantasy;
            public SemanticTag Tiny;
            public SemanticTag Small;
            public SemanticTag Medium;
            public SemanticTag Large;
            public SemanticTag Huge;
        }
    }
}
