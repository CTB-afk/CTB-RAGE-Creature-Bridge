using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct BoundingCylinder
    {
        public Vector3 PointA;
        public Vector3 PointB;
        public float Radius;

        public BoundingCylinder(Vector3 a, Vector3 b, float r)
        {
            PointA = a;
            PointB = b;
            Radius = r;
        }
        public BoundingCylinder(float r, float h)
        {
            PointA = Vector3.Zero;
            PointB = new Vector3(0, h, 0);
            Radius = r;
        }
    }
}
