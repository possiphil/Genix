using Genix.Core;
using Genix.Sampling;
using Genix.Geometry;
using UnityEngine;

namespace Genix.Placement
{
    public static class PlacementValidator
    {

        private static bool TryFindTooCloseGeneratedObject(
            Bounds candidateBounds,
            GenerationContext context,
            out string relatedObjectName)
        {
            relatedObjectName = string.Empty;

            if (context.StyleSettings.algorithm != SamplingAlgorithm.BridsonPoissonDisk)
                return false;

            float minDistance = context.StyleSettings.poisson.minDistance;

            if (minDistance <= 0f)
                return false;

            foreach (PlannedObject plannedObject in context.Plan.Objects)
            {
                if (!IsCloserThanMinDistance(
                        candidateBounds,
                        plannedObject.Bounds.ToAxisAlignedBounds(),
                        minDistance))
                {
                    continue;
                }

                relatedObjectName = plannedObject.ObjectName;
                return true;
            }

            foreach (Transform child in context.GeneratedParent)
            {
                if (!BoundsUtility.TryGetRendererBounds(child, out Bounds objectBounds))
                    continue;

                if (!IsCloserThanMinDistance(candidateBounds, objectBounds, minDistance))
                    continue;

                relatedObjectName = child.name;
                return true;
            }

            return false;
        }

        private static bool IsCloserThanMinDistance(Bounds a, Bounds b, float minDistance)
        {
            float minDistanceSquared = minDistance * minDistance;

            float dx = a.center.x - b.center.x;
            float dz = a.center.z - b.center.z;

            return dx * dx + dz * dz < minDistanceSquared;
        }
    }
}
