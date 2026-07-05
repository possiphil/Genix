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
    }
}
