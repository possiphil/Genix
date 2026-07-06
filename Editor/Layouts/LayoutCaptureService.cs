using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Editor.Genix.Editor.Assets;
using Genix.Layouts;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Genix.Editor.Layouts
{
    internal static class LayoutCaptureService
    {

        private static PlacementTarget ResolvePlacementTargets(
            IReadOnlyList<Transform> generatedObjects,
            PlacementTarget fallback)
        {
            PlacementTarget result = PlacementTarget.None;
            Dictionary<GameObject, PlacementTarget> prefabTargets = null;

            foreach (Transform generatedObject in generatedObjects.Where(item => item))
            {
                GeneratedObjectMetadata metadata = generatedObject.GetComponent<GeneratedObjectMetadata>();

                if (metadata && metadata.PlacementTarget != PlacementTarget.None)
                {
                    result |= metadata.PlacementTarget;
                    continue;
                }

                prefabTargets ??= CreatePrefabTargetLookup();
                GameObject sourcePrefab = PrefabUtility.GetCorrespondingObjectFromSource(generatedObject.gameObject);

                if (sourcePrefab && prefabTargets.TryGetValue(sourcePrefab, out PlacementTarget target))
                    result |= target;
            }

            result &= PlacementTarget.All;
            return result != PlacementTarget.None ? result : fallback & PlacementTarget.All;
        }

        private static Dictionary<GameObject, PlacementTarget> CreatePrefabTargetLookup()
        {
            AssetCatalog catalog = AssetCatalogService.GetOrCreate();
            Dictionary<GameObject, PlacementTarget> lookup = new();

            if (!catalog)
                return lookup;

            foreach (AssetDefinition asset in catalog.Assets.Where(asset => asset && asset.Prefab))
            {
                lookup[asset.Prefab] = asset.PlacementType switch
                {
                    PlacementType.Floor => PlacementTarget.Floor,
                    PlacementType.Wall => PlacementTarget.Wall,
                    PlacementType.Ceiling => PlacementTarget.Ceiling,
                    PlacementType.InsideSpace => PlacementTarget.InsideSpace,
                    _ => PlacementTarget.None
                };
            }

            return lookup;
        }

        private static List<LayoutAssetSummary> CreateAssetSummaries(
            IReadOnlyList<Transform> generatedObjects)
        {
            Dictionary<string, AssetSummary> summaries = new();

            foreach (Transform generatedObject in generatedObjects)
            {
                GameObject prefab = PrefabUtility.GetCorrespondingObjectFromSource(generatedObject.gameObject);
                string assetName = prefab ? prefab.name : generatedObject.name;
                string key = prefab ? AssetDatabase.GetAssetPath(prefab) : generatedObject.name;

                if (!summaries.TryGetValue(key, out AssetSummary summary))
                {
                    summary = new AssetSummary(assetName, prefab);
                    summaries.Add(key, summary);
                }

                summary.Count++;
            }

            return summaries.Values
                .OrderBy(summary => summary.Name, StringComparer.OrdinalIgnoreCase)
                .Select(summary => new LayoutAssetSummary(summary.Name, summary.Count, summary.Prefab))
                .ToList();
        }

        private sealed class AssetSummary
        {
            public string Name { get; }
            public GameObject Prefab { get; }
            public int Count { get; set; }

            public AssetSummary(string name, GameObject prefab)
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Generated Object" : name;
                Prefab = prefab;
            }
        }
    }
}
