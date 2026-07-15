using Genix.Assets;
using Genix.Core;
using Genix.Sampling;
using Genix.Geometry;
using UnityEngine;

namespace Genix.Placement
{
    public static class PlacementValidator
    {
        public static bool IsValidCandidate(PlacementCandidate candidate, Bounds candidateBounds, GenerationContext context)
        {
            return TryValidateCandidate(candidate, candidateBounds, context, out _, out _);
        }

        public static bool TryValidateCandidate(
            PlacementCandidate candidate,
            Bounds candidateBounds,
            GenerationContext context,
            out RejectionReason rejectionReason,
            out string relatedObjectName)
        {
            return TryValidateCandidate(candidate, candidateBounds, context, null, out rejectionReason, out relatedObjectName);
        }

        public static bool TryValidateCandidate(
            PlacementCandidate candidate,
            Bounds candidateBounds,
            GenerationContext context,
            AssetDefinition asset,
            out RejectionReason rejectionReason,
            out string relatedObjectName)
        {
            OrientedBounds orientedBounds = new(candidateBounds.center, candidateBounds.size, candidate.Rotation);

            return TryValidateCandidate(
                candidate,
                orientedBounds,
                context,
                asset,
                out rejectionReason,
                out relatedObjectName);
        }

        public static bool TryValidateCandidate(
            PlacementCandidate candidate,
            OrientedBounds candidateBounds,
            GenerationContext context,
            AssetDefinition asset,
            out RejectionReason rejectionReason,
            out string relatedObjectName)
        {
            rejectionReason = RejectionReason.None;
            relatedObjectName = string.Empty;
            Bounds axisAlignedBounds = candidateBounds.ToAxisAlignedBounds();
            bool isWallPlacement = candidate.PlacementType == PlacementType.Wall;
            bool isInsideSpacePlacement = candidate.PlacementType == PlacementType.InsideSpace;

            if (!FitsTargetHeight(axisAlignedBounds, context.TargetBounds))
            {
                rejectionReason = RejectionReason.ExceedsTargetHeight;
                return false;
            }

            if (!isWallPlacement && !isInsideSpacePlacement && asset)
            {
                if (!context.Area.ContainsPlacementFootprint(candidate, asset))
                {
                    rejectionReason = RejectionReason.OutsideTargetArea;
                    return false;
                }
            }
            else if (!isWallPlacement && !isInsideSpacePlacement && !context.Area.ContainsFootprint(axisAlignedBounds))
            {
                rejectionReason = RejectionReason.OutsideTargetArea;
                return false;
            }

            if (!context.Area.ContainsPlacementVolume(candidateBounds))
            {
                rejectionReason = RejectionReason.OutsideTargetVolume;
                return false;
            }

            if (TryFindOverlappingGeneratedObject(candidateBounds, context, out relatedObjectName))
            {
                rejectionReason = RejectionReason.OverlapsGenerated;
                return false;
            }

            if (TryFindOverlappingFixedObject(candidate, candidateBounds, context, out relatedObjectName))
            {
                rejectionReason = RejectionReason.OverlapsFixed;
                return false;
            }

            if (TryFindTooCloseFixedObject(candidate, candidateBounds, context, out relatedObjectName))
            {
                rejectionReason = RejectionReason.TooCloseToFixed;
                return false;
            }

            if (TryFindTooCloseGeneratedObject(axisAlignedBounds, context, out relatedObjectName))
            {
                rejectionReason = RejectionReason.TooCloseToGenerated;
                return false;
            }

            if (!RelativeAnchorProvider.IsCandidateInRange(candidate, context, out relatedObjectName))
            {
                rejectionReason = RejectionReason.OutsideRelativeRadius;
                return false;
            }

            return true;
        }

        private static bool TryFindOverlappingFixedObject(
            PlacementCandidate candidate,
            OrientedBounds candidateBounds,
            GenerationContext context,
            out string relatedObjectName)
        {
            relatedObjectName = string.Empty;

            OrientedBounds obstacleBounds = CreateObstacleBounds(candidate, candidateBounds);

            Collider[] hits = Physics.OverlapBox(
                obstacleBounds.Center,
                obstacleBounds.Extents,
                obstacleBounds.Rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            foreach (Collider hit in hits)
            {
                if (ShouldIgnoreFixedCollider(hit, candidate, context))
                    continue;

                relatedObjectName = hit.name;
                return true;
            }

            return false;
        }

        private static bool TryFindTooCloseFixedObject(
            PlacementCandidate candidate,
            OrientedBounds candidateBounds,
            GenerationContext context,
            out string relatedObjectName)
        {
            relatedObjectName = string.Empty;

            if (!context.StyleSettings.placement.useFixedObjectClearance)
                return false;

            float minDistance = context.StyleSettings.placement.fixedObjectDistance;

            if (minDistance <= 0f)
                return false;

            OrientedBounds obstacleBounds = CreateObstacleBounds(candidate, candidateBounds, minDistance);

            Collider[] hits = Physics.OverlapBox(
                obstacleBounds.Center,
                obstacleBounds.Extents,
                obstacleBounds.Rotation,
                ~0,
                QueryTriggerInteraction.Ignore);

            foreach (Collider hit in hits)
            {
                if (ShouldIgnoreFixedCollider(hit, candidate, context))
                    continue;

                relatedObjectName = hit.name;
                return true;
            }

            return false;
        }

        private static OrientedBounds CreateObstacleBounds(
            PlacementCandidate candidate,
            OrientedBounds candidateBounds,
            float horizontalExpansion = 0f)
        {
            if (candidate.PlacementType == PlacementType.Wall)
            {
                Vector3 expandedSize = candidateBounds.Size + Vector3.one * (horizontalExpansion * 2f);
                return new OrientedBounds(
                    candidateBounds.Center,
                    expandedSize,
                    candidateBounds.Rotation);
            }

            Vector3 size = new(
                candidateBounds.Size.x + horizontalExpansion * 2f,
                candidateBounds.Size.y,
                candidateBounds.Size.z + horizontalExpansion * 2f);

            return new OrientedBounds(candidateBounds.Center, size, candidateBounds.Rotation);
        }

        private static bool ShouldIgnoreFixedCollider(Collider collider, PlacementCandidate candidate, GenerationContext context)
        {
            if (!collider)
                return true;

            if (HasDontSaveHideFlags(collider.transform))
                return true;

            if (collider == candidate.SurfaceCollider)
                return true;

            if (context.GeneratedParent && collider.transform.IsChildOf(context.GeneratedParent))
                return true;

            if (context.AreaSource.IsSourceCollider(collider))
                return true;

            return false;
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

        private static bool FitsTargetHeight(Bounds candidateBounds, Bounds targetBounds)
        {
            return candidateBounds.min.y >= targetBounds.min.y &&
                   candidateBounds.max.y <= targetBounds.max.y;
        }

        private static bool TryFindOverlappingGeneratedObject(
            OrientedBounds candidateBounds,
            GenerationContext context,
            out string relatedObjectName)
        {
            relatedObjectName = string.Empty;

            Bounds axisAlignedBounds = candidateBounds.ToAxisAlignedBounds();

            foreach (PlannedObject plannedObject in context.Plan.Query(axisAlignedBounds))
            {
                if (!candidateBounds.Intersects(plannedObject.Bounds))
                    continue;

                relatedObjectName = plannedObject.ObjectName;
                return true;
            }

            SceneObjectIndex generatedSceneObjects = context.GeneratedSceneObjects;

            if (generatedSceneObjects == null || generatedSceneObjects.Count == 0)
                return false;

            foreach (SceneObjectIndex.Entry sceneObject in generatedSceneObjects.Query(axisAlignedBounds))
            {
                if (!BoundsOverlap(candidateBounds, sceneObject.Bounds))
                    continue;

                relatedObjectName = sceneObject.ObjectName;
                return true;
            }

            return false;
        }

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

            foreach (PlannedObject plannedObject in context.Plan.QueryHorizontalSpacing(candidateBounds, minDistance))
            {
                if (!IsCloserThanMinDistance(
                        candidateBounds.center,
                        plannedObject.Bounds.Center,
                        minDistance))
                {
                    continue;
                }

                relatedObjectName = plannedObject.ObjectName;
                return true;
            }

            return false;
        }

        private static bool TryFindTooCloseGeneratedSceneObject(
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

            SceneObjectIndex generatedSceneObjects = context.GeneratedSceneObjects;

            if (generatedSceneObjects == null || generatedSceneObjects.Count == 0)
                return false;

            Bounds verticalBounds = generatedSceneObjects.HasBounds
                ? generatedSceneObjects.Bounds
                : context.TargetBounds;
            Bounds queryBounds = CreateHorizontalSpacingQueryBounds(
                candidateBounds,
                minDistance,
                verticalBounds);

            foreach (SceneObjectIndex.Entry sceneObject in generatedSceneObjects.Query(queryBounds))
            {
                if (!IsCloserThanMinDistance(candidateBounds, sceneObject.Bounds, minDistance))
                    continue;

                relatedObjectName = sceneObject.ObjectName;
                return true;
            }

            return false;
        }

        private static Bounds CreateHorizontalSpacingQueryBounds(
            Bounds candidateBounds,
            float minDistance,
            Bounds verticalBounds)
        {
            float expansion = minDistance * 2f;
            Vector3 min = candidateBounds.min;
            Vector3 max = candidateBounds.max;

            min.x -= expansion;
            min.z -= expansion;
            max.x += expansion;
            max.z += expansion;

            if (verticalBounds.size.y > 0f)
            {
                min.y = Mathf.Min(min.y, verticalBounds.min.y);
                max.y = Mathf.Max(max.y, verticalBounds.max.y);
            }

            Bounds queryBounds = default;
            queryBounds.SetMinMax(min, max);
            return queryBounds;
        }

        private static bool IsCloserThanMinDistance(Bounds a, Bounds b, float minDistance)
        {
            return IsCloserThanMinDistance(a.center, b.center, minDistance);
        }

        private static bool IsCloserThanMinDistance(Vector3 a, Vector3 b, float minDistance)
        {
            float minDistanceSquared = minDistance * minDistance;

            float dx = a.x - b.x;
            float dz = a.z - b.z;

            return dx * dx + dz * dz < minDistanceSquared;
        }

        private static bool BoundsOverlap(OrientedBounds a, Bounds b)
        {
            return a.Intersects(b);
        }
    }
}
