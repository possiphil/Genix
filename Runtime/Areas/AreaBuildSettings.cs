using System;
using Genix.Core;
using UnityEngine;

namespace Genix.Areas
{
    public enum SurfaceDiscoveryMode
    {
        SfsBoundaries,
        NearSfsBoundaries,
        AllMatchingSurfacesInVolume
    }

    [Serializable]
    public struct AreaBuildSettings
    {
        public AreaDecompositionMode decompositionMode;
        public bool usePlacementSurfaceCheck;
        public LayerMask placementSurfaceLayers;
        public float surfaceRaycastHeight;
        public float surfaceRaycastDistance;
        public float minSurfaceNormalY;
        public float floorNormalYThreshold;
        public float ceilingNormalYThreshold;

        public AreaBuildSettings(
            AreaDecompositionMode decompositionMode,
            bool usePlacementSurfaceCheck,
            LayerMask placementSurfaceLayers,
            LayerMask floorSurfaceLayers = default,
            LayerMask wallSurfaceLayers = default,
            LayerMask ceilingSurfaceLayers = default,
            float surfaceRaycastHeight = 100f,
            float surfaceRaycastDistance = 250f,
            float minSurfaceNormalY = 0.65f,
            float floorNormalYThreshold = 0.5f,
            float ceilingNormalYThreshold = -0.5f,
            PlacementTarget placementTargets = PlacementTarget.All,
            AreaBuildProfile profile = null,
            SurfaceDiscoveryMode surfaceDiscoveryMode = SurfaceDiscoveryMode.AllMatchingSurfacesInVolume)
        {
            this.decompositionMode = decompositionMode;
            this.usePlacementSurfaceCheck = usePlacementSurfaceCheck;
            this.placementSurfaceLayers = placementSurfaceLayers;
            this.surfaceRaycastHeight = surfaceRaycastHeight;
            this.surfaceRaycastDistance = surfaceRaycastDistance;
            this.minSurfaceNormalY = minSurfaceNormalY;
            this.floorNormalYThreshold = Mathf.Clamp(floorNormalYThreshold, -1f, 1f);
            this.ceilingNormalYThreshold = Mathf.Clamp(ceilingNormalYThreshold, -1f, 1f);
        }
    }
}
