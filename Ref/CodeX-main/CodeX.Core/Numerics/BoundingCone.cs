using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct BoundingCone //TODO: flesh this out
    {
        public Vector3 PointA;
        public float RadiusA;
        public Vector3 PointB;
        public float RadiusB;
        public bool Capped;
    }
}
