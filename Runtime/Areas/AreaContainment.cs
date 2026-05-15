using System.Collections.Generic;
using Genix.Assets;
using Genix.Placement;
using UnityEngine;

namespace Genix.Areas
{
    internal sealed class AreaContainment
    {
        private readonly IReadOnlyList<SurfaceRegion> _floorRegions;
        private readonly IReadOnlyList<SurfaceRegion> _ceilingRegions;
        private readonly VoxelOccupancy _occupancy;
        private readonly SurfaceProjector _projector;
        private readonly AreaBuildSettings _settings;

        public bool ContainsVolume(OrientedBounds candidateBounds) =>
            _occupancy.ContainsVolume(candidateBounds);

        public bool ContainsVolumePoint(Vector3 position) =>
            _occupancy.ContainsVolumePoint(position);

        private bool ContainsFootprintPoint(Vector3 position, PlacementCandidate candidate)
        {
            if (!ContainsAreaPoint(position, candidate.PlacementType, candidate.VoxelLayer))
                return false;

            return !_settings.usePlacementSurfaceCheck ||
                   _projector.HasSurfaceAt(
                       position,
                       candidate.PlacementType,
                       candidate.VoxelLayer,
                       candidate.SurfaceCollider);
        }

        private bool ContainsAreaPoint(Vector3 position, PlacementType placementType, int? voxelLayer)
        {
            if (_occupancy.HasGrid(placementType))
                return _occupancy.ContainsPoint(position, placementType, voxelLayer);

            IReadOnlyList<SurfaceRegion> regions = placementType == PlacementType.Ceiling
                ? _ceilingRegions
                : _floorRegions;

            foreach (SurfaceRegion region in regions)
            {
                if (voxelLayer.HasValue && region.VoxelLayer != voxelLayer)
                    continue;

                if (region.ContainsXZ(position))
                    return true;
            }

            return false;
        }

        private static Vector3 NormalizeOrFallback(Vector3 value, Vector3 alternate, Vector3 fallback)
        {
            if (value.sqrMagnitude > 0.001f)
                return value.normalized;

            return alternate.sqrMagnitude > 0.001f ? alternate.normalized : fallback;
        }
    }
}
