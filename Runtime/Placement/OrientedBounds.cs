using UnityEngine;

namespace Genix.Placement
{
    public readonly struct OrientedBounds
    {
        public Vector3 Center { get; }
        public Vector3 Size { get; }
        public Quaternion Rotation { get; }

        public Vector3 Extents => Size * 0.5f;
        public Vector3 Right => Rotation * Vector3.right;
        public Vector3 Up => Rotation * Vector3.up;
        public Vector3 Forward => Rotation * Vector3.forward;

        public OrientedBounds(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Center = center;
            Size = new Vector3(
                Mathf.Max(0.01f, size.x),
                Mathf.Max(0.01f, size.y),
                Mathf.Max(0.01f, size.z));
            Rotation = rotation;
        }

        public Bounds ToLocalBounds()
        {
            return new Bounds(Center, Size);
        }

        public Bounds ToAxisAlignedBounds()
        {
            Vector3 extents = Extents;
            Vector3 right = Right;
            Vector3 up = Up;
            Vector3 forward = Forward;

            Vector3 axisAlignedExtents = new(
                Mathf.Abs(right.x) * extents.x + Mathf.Abs(up.x) * extents.y + Mathf.Abs(forward.x) * extents.z,
                Mathf.Abs(right.y) * extents.x + Mathf.Abs(up.y) * extents.y + Mathf.Abs(forward.y) * extents.z,
                Mathf.Abs(right.z) * extents.x + Mathf.Abs(up.z) * extents.y + Mathf.Abs(forward.z) * extents.z);

            return new Bounds(Center, axisAlignedExtents * 2f);
        }
    }
}
