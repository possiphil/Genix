using Genix.Assets;
using Genix.Semantics;
using UnityEngine;

namespace Genix.Placement
{
    /// <summary>Evaluates asset-specific semantic, direction, and capacity rules for a sampled support surface.</summary>
    public static class PlacementSupportRules
    {
        /// <summary>Finds the descriptor that owns a sampled surface collider.</summary>
        public static PlacementSurfaceDescriptor GetDescriptor(Collider surfaceCollider) =>
            surfaceCollider ? surfaceCollider.GetComponentInParent<PlacementSurfaceDescriptor>() : null;

        /// <summary>Returns the usable preferred direction projected onto the sampled surface plane.</summary>
        public static bool TryGetPreferredForward(
            CandidateSeed seed,
            PlacementSurfaceDescriptor descriptor,
            out Vector3 preferredForward)
        {
            preferredForward = default;

            if (!descriptor ||
                !descriptor.UsePreferredForward ||
                seed.PlacementType is PlacementType.Wall or PlacementType.InsideSpace)
            {
                return false;
            }

            Vector3 normal = seed.SurfaceNormal.sqrMagnitude > 0.001f
                ? seed.SurfaceNormal.normalized
                : seed.PlacementType == PlacementType.Ceiling ? Vector3.down : Vector3.up;
            preferredForward = Vector3.ProjectOnPlane(descriptor.PreferredForward, normal);

            if (preferredForward.sqrMagnitude <= 0.001f)
                return false;

            preferredForward.Normalize();
            return true;
        }

        private static bool IsSurfaceTag(SemanticTag tag) =>
            tag && tag.Category && tag.Category.SupportsSurfaces;
    }
}
