using Genix.Assets;
using Genix.Core;
using Genix.Orientation;
using UnityEngine;

namespace Genix.Placement
{
    public static class CandidateFactory
    {
        private const int RandomRotationAttempts = 8;

        public static OrientedBounds GetBounds(PlacementCandidate candidate, AssetDefinition asset) =>
            new(candidate.Position, AssetAttemptPlanner.Dimensions(asset), candidate.Rotation);

        private static bool FacesRelativeAnchor(GenerationContext context, AssetDefinition asset)
        {
            return asset.OrientationMode == OrientationMode.FaceTarget &&
                   context.RelativePlacement.IsEnabled;
        }

        private static Quaternion AlignToSurface(Quaternion rotation, Vector3 surfaceNormal)
        {
            Vector3 forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, surfaceNormal);

            if (forward.sqrMagnitude <= 0.001f)
                forward = Vector3.ProjectOnPlane(Vector3.forward, surfaceNormal);

            if (forward.sqrMagnitude <= 0.001f)
                forward = Vector3.ProjectOnPlane(Vector3.right, surfaceNormal);

            return Quaternion.LookRotation(forward.normalized, surfaceNormal);
        }
    }
}
