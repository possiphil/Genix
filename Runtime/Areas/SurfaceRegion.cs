using UnityEngine;

namespace Genix.Areas
{
    public sealed class SurfaceRegion
    {
        private const float Thickness = 0.02f;

        public string Name { get; }
        public SurfaceKind Kind { get; }
        public Bounds Bounds { get; }
        public Vector3 Normal { get; }
        public Vector3 WallStart { get; }
        public Vector3 WallEnd { get; }
        public int? VoxelLayer { get; }
        public float SurfaceY { get; }

        public bool ContainsXZ(Vector3 position, float padding = 0.001f)
        {
            return position.x >= Bounds.min.x - padding &&
                   position.x <= Bounds.max.x + padding &&
                   position.z >= Bounds.min.z - padding &&
                   position.z <= Bounds.max.z + padding;
        }
    }
}
