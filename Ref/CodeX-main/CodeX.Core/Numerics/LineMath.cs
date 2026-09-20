using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace CodeX.Core.Numerics
{
    public static class LineMath
    {

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float PointSegmentDistance(ref Vector3 v, ref Vector3 a, ref Vector3 b)
        {
            //https://stackoverflow.com/questions/4858264/find-the-distance-from-a-3d-point-to-a-line-segment
            Vector3 ab = b - a;
            Vector3 av = v - a;

            if (Vector3.Dot(av, ab) <= 0.0f)// Point is lagging behind start of the segment, so perpendicular distance is not viable.
            {
                return av.Length();         // Use distance to start of segment instead.
            }

            Vector3 bv = v - b;
            if (Vector3.Dot(bv, ab) >= 0.0f)// Point is advanced past the end of the segment, so perpendicular distance is not viable.
            {
                return bv.Length();         // Use distance to end of the segment instead.
            }

            return Vector3.Cross(ab, av).Length() / ab.Length();// Perpendicular distance of point to segment.
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float PointSegmentDistance(in Vector2 v, in Vector2 a, in Vector2 b)
        {
            var ab = b - a;
            var av = v - a;
            var l2 = ab.LengthSquared();
            if (l2 == 0) return av.Length();
            var t = FloatUtil.Saturate(Vector2.Dot(av, ab) / l2);
            var p = a + t * ab;
            return (p - v).Length();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 PointSegmentNormal(ref Vector3 v, ref Vector3 a, ref Vector3 b)
        {
            Vector3 ab = b - a;
            Vector3 av = v - a;

            if (Vector3.Dot(av, ab) <= 0.0f)
            {
                return Vector3.Normalize(av);
            }

            Vector3 bv = v - b;
            if (Vector3.Dot(bv, ab) >= 0.0f)
            {
                return Vector3.Normalize(bv);
            }

            return Vector3.Normalize(Vector3.Cross(Vector3.Cross(ab, av), ab));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float PointRayDist(ref Vector3 p, ref Vector3 ro, ref Vector3 rd)
        {
            return Vector3.Cross(rd, p - ro).Length();
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2 QuadraticBezier(float t, in Vector2 a, in Vector2 b, in Vector2 c)
        {
            var t2 = t * t;
            var mt = 1 - t;
            var mt2 = mt * mt;
            var mt3 = mt * t * 2;
            return a * mt2 + b * mt3 + c * t2;
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DistanceFieldTest(in Vector2 s, in Vector2 p1, in Vector2 p2, out int winding)
        {
            //utility function to help in calculating distance field textures.
            //finds the distance from a sample point to a line segment,
            //outputting a winding value for use to determine if the sample point is inside or outside a shape.
            var d = PointSegmentDistance(s, p1, p2);
            winding = 0;
            var d1 = p1 - s;
            var d2 = p2 - s;
            if ((d1.Y > 0) != (d2.Y > 0))//this segment crosses the y-axis (relative to s) 
            {
                var yr = (0 - d1.Y) / (d2.Y - d1.Y);//how far along the line is the intersection?
                var xr = d1.X + (d2.X - d1.X) * yr;//where on the x axis is the intersection?
                if (xr > 0)
                {
                    winding = (d2.Y > d1.Y) ? 1 : -1;
                }
            }
            return d;
        }

    }
}
