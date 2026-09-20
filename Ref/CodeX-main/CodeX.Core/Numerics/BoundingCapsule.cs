using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct BoundingCapsule
    {
        public Vector3 PointA;
        public Vector3 PointB;
        public float Radius;

        public BoundingCapsule(Vector3 a, Vector3 b, float r)
        {
            PointA = a;
            PointB = b;
            Radius = r;
        }
        public BoundingCapsule(float r, float h)
        {
            PointA = Vector3.Zero;
            PointB = new Vector3(0, h, 0);
            Radius = r;
        }

        public Vector3 Normal(ref Vector3 position)
        {
            Vector3 ba = PointB - PointA;
            Vector3 pa = position - PointA;
            float h = Math.Min(Math.Max(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba), 0.0f), 1.0f);
            return Vector3.Normalize((pa - h * ba) / Radius);
        }

    }
}
