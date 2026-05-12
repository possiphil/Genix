using UnityEngine;

namespace Genix.Geometry
{
    public static class BoundsUtility
    {
        public static bool TryGetRendererBounds(
            Transform root,
            out Bounds bounds,
            bool includeInactive = false,
            bool requireEnabled = true)
        {
            bounds = default;

            if (!root)
                return false;

            bool hasBounds = false;

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(includeInactive))
            {
                if (!renderer || requireEnabled && !renderer.enabled)
                    continue;

                Encapsulate(renderer.bounds, ref bounds, ref hasBounds);
            }

            return hasBounds;
        }

        private static void Encapsulate(Bounds value, ref Bounds bounds, ref bool hasBounds)
        {
            if (!hasBounds)
            {
                bounds = value;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(value);
            }
        }
    }
}
