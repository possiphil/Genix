using System;
using System.Collections.Generic;
using Genix.Assets;
using Genix.Layouts;
using Genix.Profiling;
using UnityEngine;

namespace Genix.Areas
{
    internal sealed class SurfaceProjector
    {
        private const int InitialRaycastBufferSize = 64;
        private const float BoundaryTolerance = 0.1f;
        private const float FootprintBoundsTolerance = 0.001f;
        private const float FullSurfaceSupportThreshold = 0.9999f;
        private const float TerrainCoordinateTolerance = 0.0001f;

        private readonly Bounds _worldBounds;
        private readonly IReadOnlyList<SurfaceRegion> _floorRegions;
        private readonly IReadOnlyList<SurfaceRegion> _ceilingRegions;
        private readonly VoxelOccupancy _occupancy;
        private readonly AreaBuildSettings _settings;
        private readonly Predicate<Collider> _isSourceCollider;

        public SurfaceProjector(
            Bounds worldBounds,
            IReadOnlyList<SurfaceRegion> floorRegions,
            IReadOnlyList<SurfaceRegion> ceilingRegions,
            VoxelOccupancy occupancy,
            AreaBuildSettings settings,
            Predicate<Collider> isSourceCollider)
        {
            _worldBounds = worldBounds;
            _floorRegions = floorRegions;
            _ceilingRegions = ceilingRegions;
            _occupancy = occupancy;
            _settings = settings;
            _isSourceCollider = isSourceCollider;
        }

        public bool TryProjectToFloor(Vector3 position, SurfaceRegion targetRegion, out SurfacePoint point)
        {
            if (targetRegion != null && !targetRegion.ContainsXZ(position))
            {
                point = default;
                return false;
            }

            if (_settings.usePlacementSurfaceCheck)
            {
                return TryFindFloor(
                    position,
                    null,
                    targetRegion,
                    targetRegion?.VoxelLayer,
                    out point);
            }

            return TryProjectToRegion(position, targetRegion, _floorRegions, Vector3.up, out point);
        }

        public bool TryProjectToCeiling(Vector3 position, SurfaceRegion targetRegion, out SurfacePoint point)
        {
            if (targetRegion != null && !targetRegion.ContainsXZ(position))
            {
                point = default;
                return false;
            }

            if (_settings.usePlacementSurfaceCheck)
            {
                return TryFindCeiling(
                    position,
                    null,
                    targetRegion,
                    targetRegion?.VoxelLayer,
                    out point);
            }

            return TryProjectToRegion(position, targetRegion, _ceilingRegions, Vector3.down, out point);
        }

        public bool TryProjectToWall(
            Vector3 position,
            Vector3 inwardNormal,
            int? targetVoxelLayer,
            out SurfacePoint point)
        {
            inwardNormal = inwardNormal.sqrMagnitude > 0.001f
                ? inwardNormal.normalized
                : Vector3.forward;

            if (!_settings.usePlacementSurfaceCheck)
            {
                point = new SurfacePoint(position, inwardNormal, null, targetVoxelLayer);
                return true;
            }

            return TryFindWall(position, inwardNormal, targetVoxelLayer, out point);
        }

        public bool HasFloorSurfaceAt(Vector3 position) =>
            TryFindFloor(position, null, null, null, out _);

        public bool HasSurfaceAt(
            Vector3 position,
            PlacementType placementType,
            int? voxelLayer,
            Collider expectedSurfaceCollider,
            IGenerationProfiler profiler = null)
        {
            return placementType == PlacementType.Ceiling
                ? TryFindCeiling(position, expectedSurfaceCollider, null, voxelLayer, out _)
                : TryFindFloor(position, expectedSurfaceCollider, null, voxelLayer, out _);
        }

        private static bool TryProjectToRegion(
            Vector3 position,
            SurfaceRegion targetRegion,
            IReadOnlyList<SurfaceRegion> regions,
            Vector3 normal,
            out SurfacePoint point)
        {
            if (targetRegion != null)
            {
                point = new SurfacePoint(
                    new Vector3(position.x, targetRegion.SurfaceY, position.z),
                    normal,
                    null,
                    targetRegion.VoxelLayer);
                return true;
            }

            foreach (SurfaceRegion region in regions)
            {
                if (!region.ContainsXZ(position))
                    continue;

                point = new SurfacePoint(
                    new Vector3(position.x, region.SurfaceY, position.z),
                    normal,
                    null,
                    region.VoxelLayer);
                return true;
            }

            point = default;
            return false;
        }

        private bool TryFindFloor(
            Vector3 position,
            Collider expectedCollider,
            SurfaceRegion targetRegion,
            int? targetVoxelLayer,
            out SurfacePoint point,
            IGenerationProfiler profiler = null)
        {
            point = default;
            bool requireRegionMatch = _settings.UsesBoundarySurfaceProjection;

            if (_settings.GetSurfaceLayers(PlacementType.Floor).value == 0 ||
                requireRegionMatch &&
                !HasMatchingRegion(position, targetRegion, targetVoxelLayer, _floorRegions))
            {
                return false;
            }

            float originY = _worldBounds.max.y + Mathf.Max(0.01f, _settings.surfaceRaycastHeight);
            Ray ray = new(new Vector3(position.x, originY, position.z), Vector3.down);

            foreach (RaycastHit hit in GetSortedHits(ray, _settings.surfaceRaycastDistance))
            {
                if (!IsUsableHit(hit, expectedCollider) ||
                    SurfaceClassifier.Classify(hit.normal, _settings) != PlacementType.Floor ||
                    hit.point.y < _worldBounds.min.y - 0.1f ||
                    hit.point.y > _worldBounds.max.y + _settings.surfaceRaycastHeight ||
                    !IsSurfaceFacingAreaVolume(hit.point, hit.normal) ||
                    !TryGetMatchingRegion(
                        hit.point,
                        targetRegion,
                        targetVoxelLayer,
                        _floorRegions,
                        out SurfaceRegion matchedRegion))
                {
                    continue;
                }

                point = new SurfacePoint(hit.point, hit.normal, hit.collider, matchedRegion?.VoxelLayer);
                return true;
            }

            return false;
        }


        private bool TryFindTerrainFloor(
            Vector3 position,
            Collider expectedCollider,
            out SurfacePoint point)
        {
            point = default;

            if (expectedCollider is not TerrainCollider terrainCollider ||
                !IsLayerIncluded(terrainCollider.gameObject.layer, _settings.GetSurfaceLayers(PlacementType.Floor)) ||
                ShouldIgnoreCollider(terrainCollider) ||
                !TryGetTerrainSurfacePoint(position, terrainCollider, out Vector3 surfacePosition, out Vector3 normal))
            {
                return false;
            }

            float raycastHeight = Mathf.Max(0.01f, _settings.surfaceRaycastHeight);
            float originY = position.y + raycastHeight;
            float distance = Mathf.Max(0.01f, _settings.surfaceRaycastDistance);

            if (surfacePosition.y > originY + BoundaryTolerance ||
                surfacePosition.y < originY - distance - BoundaryTolerance ||
                surfacePosition.y < _worldBounds.min.y - BoundaryTolerance ||
                surfacePosition.y > _worldBounds.max.y + BoundaryTolerance ||
                SurfaceClassifier.Classify(normal, _settings) != PlacementType.Floor ||
                !IsSurfaceFacingAreaVolume(surfacePosition, normal))
            {
                return false;
            }

            point = new SurfacePoint(surfacePosition, normal, terrainCollider, null);
            return true;
        }

        private static bool TryGetTerrainSurfacePoint(
            Vector3 position,
            TerrainCollider terrainCollider,
            out Vector3 surfacePosition,
            out Vector3 normal)
        {
            surfacePosition = default;
            normal = default;

            if (!terrainCollider)
                return false;

            TerrainData terrainData = terrainCollider.terrainData;

            if (!terrainData)
                return false;

            Vector3 terrainSize = terrainData.size;

            if (terrainSize.x <= 0f || terrainSize.z <= 0f)
                return false;

            Transform terrainTransform = terrainCollider.transform;
            Vector3 local = terrainTransform.InverseTransformPoint(position);
            float normalizedX = local.x / terrainSize.x;
            float normalizedZ = local.z / terrainSize.z;

            if (normalizedX < -TerrainCoordinateTolerance ||
                normalizedX > 1f + TerrainCoordinateTolerance ||
                normalizedZ < -TerrainCoordinateTolerance ||
                normalizedZ > 1f + TerrainCoordinateTolerance)
            {
                return false;
            }

            normalizedX = Mathf.Clamp01(normalizedX);
            normalizedZ = Mathf.Clamp01(normalizedZ);
            float localX = Mathf.Clamp(local.x, 0f, terrainSize.x);
            float localZ = Mathf.Clamp(local.z, 0f, terrainSize.z);
            float localY = terrainData.GetInterpolatedHeight(normalizedX, normalizedZ);
            surfacePosition = terrainTransform.TransformPoint(new Vector3(localX, localY, localZ));
            Vector3 localNormal = terrainData.GetInterpolatedNormal(normalizedX, normalizedZ);
            normal = terrainTransform.TransformDirection(localNormal).normalized;

            return normal.sqrMagnitude > 0.001f;
        }

        private static bool IsLayerIncluded(int layer, LayerMask mask) =>
            (mask.value & (1 << layer)) != 0;
        private bool TryFindCeiling(
            Vector3 position,
            Collider expectedCollider,
            SurfaceRegion targetRegion,
            int? targetVoxelLayer,
            out SurfacePoint point,
            IGenerationProfiler profiler = null)
        {
            point = default;
            bool requireRegionMatch = _settings.UsesBoundarySurfaceProjection;

            if (_settings.GetSurfaceLayers(PlacementType.Ceiling).value == 0 ||
                requireRegionMatch &&
                !HasMatchingRegion(position, targetRegion, targetVoxelLayer, _ceilingRegions))
            {
                return false;
            }

            float raycastHeight = Mathf.Max(0.01f, _settings.surfaceRaycastHeight);
            float originY = (targetRegion?.SurfaceY ?? position.y) - raycastHeight;
            Ray ray = new(new Vector3(position.x, originY, position.z), Vector3.up);

            foreach (RaycastHit hit in GetSortedHits(ray, _settings.surfaceRaycastDistance))
            {
                if (!IsUsableHit(hit, expectedCollider) ||
                    SurfaceClassifier.Classify(hit.normal, _settings) != PlacementType.Ceiling ||
                    hit.point.y < _worldBounds.min.y - _settings.surfaceRaycastHeight ||
                    hit.point.y > _worldBounds.max.y + 0.1f ||
                    !IsSurfaceFacingAreaVolume(hit.point, hit.normal) ||
                    !TryGetMatchingRegion(
                        hit.point,
                        targetRegion,
                        targetVoxelLayer,
                        _ceilingRegions,
                        out SurfaceRegion matchedRegion))
                {
                    continue;
                }

                point = new SurfacePoint(hit.point, hit.normal, hit.collider, matchedRegion?.VoxelLayer);
                return true;
            }

            return false;
        }

        private bool TryFindWall(
            Vector3 position,
            Vector3 inwardNormal,
            int? targetVoxelLayer,
            out SurfacePoint point,
            IGenerationProfiler profiler = null)
        {
            float offset = _occupancy.CellSize > 0f
                ? Mathf.Max(0.05f, _occupancy.CellSize * 0.5f)
                : 0.5f;
            float configuredDistance = Mathf.Max(0.01f, _settings.surfaceRaycastDistance);
            float desiredDistance = _occupancy.CellSize > 0f
                ? Mathf.Max(1f, _occupancy.CellSize * 4f)
                : Mathf.Min(configuredDistance, 5f);
            float distance = Mathf.Min(configuredDistance, desiredDistance);

            return TryFindWallAlongRay(
                       position + inwardNormal * offset,
                       -inwardNormal,
                       distance,
                       inwardNormal,
                       targetVoxelLayer,
                       out point,
                       profiler) ||
                   TryFindWallAlongRay(
                       position - inwardNormal * offset,
                       inwardNormal,
                       distance,
                       inwardNormal,
                       targetVoxelLayer,
                       out point,
                       profiler);
        }

        private bool TryFindWallAlongRay(
            Vector3 origin,
            Vector3 direction,
            float distance,
            Vector3 inwardNormal,
            int? targetVoxelLayer,
            out SurfacePoint point,
            IGenerationProfiler profiler = null)
        {
            point = default;

            foreach (RaycastHit hit in GetSortedHits(new Ray(origin, direction), distance))
            {
                if (!IsUsableHit(hit, null) ||
                    SurfaceClassifier.Classify(hit.normal, _settings) != PlacementType.Wall)
                {
                    continue;
                }

                Vector3 surfaceNormal = hit.normal.normalized;

                if (Vector3.Dot(surfaceNormal, inwardNormal) < 0f)
                    surfaceNormal = -surfaceNormal;

                if (Vector3.Dot(surfaceNormal, inwardNormal) < 0.25f ||
                    hit.point.y < _worldBounds.min.y - 0.1f ||
                    hit.point.y > _worldBounds.max.y + 0.1f ||
                    !IsSurfaceFacingAreaVolume(hit.point, surfaceNormal))
                {
                    continue;
                }

                point = new SurfacePoint(hit.point, surfaceNormal, hit.collider, targetVoxelLayer);
                return true;
            }

            return false;
        }

        private RaycastHit[] GetSortedHits(Ray ray, float distance)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                ray,
                Mathf.Max(0.01f, distance),
                _settings.placementSurfaceLayers,
                QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
            return hits;
        }

        private bool IsUsableHit(RaycastHit hit, Collider expectedCollider)
        {
            return hit.collider &&
                   (!expectedCollider || hit.collider == expectedCollider) &&
                   !ShouldIgnoreCollider(hit.collider);
        }

        private static bool HasMatchingRegion(
            Vector3 position,
            SurfaceRegion targetRegion,
            int? targetVoxelLayer,
            IReadOnlyList<SurfaceRegion> regions)
        {
            if (targetRegion != null)
                return targetRegion.ContainsXZ(position);

            foreach (SurfaceRegion region in regions)
            {
                if (targetVoxelLayer.HasValue && region.VoxelLayer != targetVoxelLayer)
                    continue;

                if (region.ContainsXZ(position))
                    return true;
            }

            return false;
        }

        private bool TryGetMatchingRegion(
            Vector3 hitPoint,
            SurfaceRegion targetRegion,
            int? targetVoxelLayer,
            IReadOnlyList<SurfaceRegion> regions,
            out SurfaceRegion matchedRegion)
        {
            matchedRegion = null;

            if (targetRegion != null)
            {
                if (!targetRegion.ContainsXZ(hitPoint))
                    return false;

                matchedRegion = targetRegion;
                return true;
            }

            foreach (SurfaceRegion region in regions)
            {
                if (targetVoxelLayer.HasValue && region.VoxelLayer != targetVoxelLayer)
                    continue;

                if (!region.ContainsXZ(hitPoint))
                    continue;

                matchedRegion = region;
                return true;
            }

            return false;
        }

        private bool IsSurfaceFacingAreaVolume(Vector3 surfacePoint, Vector3 surfaceNormal)
        {
            if (!_occupancy.HasVolumeCells)
                return true;

            Vector3 normal = surfaceNormal.sqrMagnitude > 0.001f
                ? surfaceNormal.normalized
                : Vector3.up;
            float offset = Mathf.Max(0.02f, _occupancy.CellSize * 0.1f);
            return _occupancy.ContainsVolumePoint(surfacePoint + normal * offset);
        }

        private bool ShouldIgnoreCollider(Collider collider)
        {
            if (!collider || HasDontSaveHideFlags(collider.transform))
                return true;

            if (collider.GetComponentInParent<GeneratedObjectMetadata>())
                return true;

            return _isSourceCollider?.Invoke(collider) == true;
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
    }
}
