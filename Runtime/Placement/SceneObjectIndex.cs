using System.Collections.Generic;
using Genix.Areas;
using Genix.Core;
using Genix.Geometry;
using UnityEngine;

namespace Genix.Placement
{
    internal sealed class SceneObjectIndex
    {
        private const int MaxCachedEntries = 16;

        private static readonly Dictionary<string, SceneObjectIndex> GeneratedCache = new();
        private static readonly Dictionary<string, SceneObjectIndex> FixedCache = new();

        private readonly List<Entry> _entries = new();
        private readonly SpatialBoundsIndex _spatialIndex = new();
        private Bounds _bounds;
        private bool _hasBounds;

        public static SceneObjectIndex Empty { get; } = new();
        public int Count => _entries.Count;
        public bool HasBounds => _hasBounds;
        public Bounds Bounds => _hasBounds ? _bounds : default;

        public static SceneObjectIndex CollectGenerated(Transform generatedParent)
        {
            SceneObjectIndex index = new();

            if (!generatedParent)
                return index;

            foreach (Transform child in generatedParent)
            {
                if (!child ||
                    !BoundsUtility.TryGetRendererBounds(child, out Bounds bounds))
                {
                    continue;
                }

                index.Add(new Entry(bounds, child.name, null));
            }

            return index;
        }

        public static SceneObjectIndex CollectFixed(
            IAreaSource areaSource,
            Transform generatedParent)
        {
            return CollectFixed(areaSource, generatedParent, default, 0f, false);
        }

        public static SceneObjectIndex CollectFixed(
            IAreaSource areaSource,
            Transform generatedParent,
            Bounds targetBounds,
            float boundsExpansion)
        {
            return CollectFixed(areaSource, generatedParent, targetBounds, boundsExpansion, true);
        }

        private static SceneObjectIndex CollectFixed(
            IAreaSource areaSource,
            Transform generatedParent,
            Bounds targetBounds,
            float boundsExpansion,
            bool hasTargetBounds)
        {
            SceneObjectIndex index = new();
            Bounds searchBounds = targetBounds;

            if (hasTargetBounds)
                searchBounds.Expand(Mathf.Max(0f, boundsExpansion) * 2f);

            foreach (Collider collider in Object.FindObjectsByType<Collider>())
            {
                if (!IsUsableFixedCollider(collider, areaSource, generatedParent))
                    continue;

                Bounds colliderBounds = collider.bounds;

                if (hasTargetBounds && !colliderBounds.Intersects(searchBounds))
                    continue;

                index.Add(new Entry(colliderBounds, collider.name, collider));
            }

            return index;
        }

        public IEnumerable<Entry> Query(Bounds bounds)
        {
            foreach (int index in _spatialIndex.Query(bounds))
                yield return _entries[index];
        }

        private void Add(Entry entry)
        {
            _entries.Add(entry);
            _spatialIndex.Add(entry.Bounds, _entries.Count - 1);

            if (!_hasBounds)
            {
                _bounds = entry.Bounds;
                _hasBounds = true;
            }
            else
            {
                _bounds.Encapsulate(entry.Bounds);
            }
        }

        private static bool IsUsableFixedCollider(
            Collider collider,
            IAreaSource areaSource,
            Transform generatedParent)
        {
            if (!collider ||
                !collider.enabled ||
                collider.isTrigger ||
                !collider.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (HasDontSaveHideFlags(collider.transform))
                return false;

            if (generatedParent && collider.transform.IsChildOf(generatedParent))
                return false;

            return areaSource?.IsSourceCollider(collider) != true;
        }

        private static bool HasDontSaveHideFlags(Transform transform)
        {
            while (transform)
            {
                if ((transform.gameObject.hideFlags & HideFlags.DontSave) != 0)
                    return true;

                transform = transform.parent;
            }

            return false;
        }

        private static int Quantize(float value) =>
            Mathf.RoundToInt(value * 1000f);

        internal readonly struct Entry
        {
            public Bounds Bounds { get; }
            public string ObjectName { get; }
            public Collider Collider { get; }

            public Entry(Bounds bounds, string objectName, Collider collider)
            {
                Bounds = bounds;
                ObjectName = string.IsNullOrWhiteSpace(objectName) ? "Scene Object" : objectName;
                Collider = collider;
            }
        }
    }
}
