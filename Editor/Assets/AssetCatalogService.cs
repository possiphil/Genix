using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Editor.Infrastructure;
using Genix.Semantics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Genix.Editor.Assets
{
    public static class AssetCatalogService
    {
        public static AssetCatalog GetOrCreate()
        {
            EnsureFolders();
            AssetCatalog catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>(ProjectContentPaths.AssetCatalog);

            if (catalog)
                return catalog;

            catalog = ScriptableObject.CreateInstance<AssetCatalog>();
            AssetDatabase.CreateAsset(catalog, ProjectContentPaths.AssetCatalog);
            Refresh();
            return catalog;
        }

        public static void Refresh()
        {
            EnsureFolders();
            AssetCatalog catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>(ProjectContentPaths.AssetCatalog);

            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<AssetCatalog>();
                AssetDatabase.CreateAsset(catalog, ProjectContentPaths.AssetCatalog);
            }

            catalog.SetAssets(AssetFileService.FindAssets<AssetDefinition>(ProjectContentPaths.AssetsRoot));
            catalog.SetTags(AssetFileService.FindAssets<SemanticTag>(ProjectContentPaths.AssetsRoot));
            catalog.SetCategories(AssetFileService.FindAssets<TagCategory>(ProjectContentPaths.AssetsRoot));
            catalog.SetAssetPools(AssetFileService.FindAssets<AssetPool>(ProjectContentPaths.AssetsRoot));
            catalog.RemoveMissingReferences();
            Save(catalog);
        }

        public static TagCategory CreateCategory(string displayName, bool allowMultipleTags = true)
        {
            string name = AssetFileService.CleanName(displayName, "New Category");
            TagCategory category = ScriptableObject.CreateInstance<TagCategory>();
            category.name = name;
            category.Initialize(allowMultipleTags);
            AssetDatabase.CreateAsset(category, AssetFileService.UniqueAssetPath(ProjectContentPaths.TagCategories, name));

            AssetCatalog catalog = GetOrCreate();
            catalog.AddCategory(category);
            Save(category, catalog);
            return category;
        }

        public static void RegisterAsset(AssetDefinition asset)
        {
            if (!asset)
                return;

            AssetCatalog catalog = GetOrCreate();
            catalog.AddAsset(asset);
            Save(catalog);
        }

        private static void EnsureFolders()
        {
            AssetFileService.EnsureFolders(ProjectContentPaths.AssetDefinitions, ProjectContentPaths.TagCategories, ProjectContentPaths.TagValues, ProjectContentPaths.AssetPools);
        }

        private static void Save(params Object[] assets)
        {
            foreach (Object asset in assets)
                AssetFileService.SetDirty(asset);

            AssetDatabase.SaveAssets();
        }

        private static void SaveAndRefresh()
        {
            AssetDatabase.SaveAssets();
            Refresh();
        }
    }
}
