using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct Vector3I
    {
        public int X;
        public int Y;
        public int Z;

        public Vector3I(int v)
        {
            X = v;
            Y = v;
            Z = v;
        }
        public Vector3I(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public Vector3I(in Vector3 v)
        {
            X = (int)Math.Floor(v.X);
            Y = (int)Math.Floor(v.Y);
            Z = (int)Math.Floor(v.Z);
        }

        public override string ToString()
        {
            return X.ToString() + ", " + Y.ToString() + ", " + Z.ToString();
        }

        public Vector3 ToVector3()
        {
            return new Vector3(X, Y, Z);
        }


        public static Vector3I operator +(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }
        public static Vector3I operator -(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }
        public static Vector3I operator *(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
        }
        public static Vector3I operator /(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(a.X / b.X, a.Y / b.Y, a.Z / b.Z);
        }
        public static Vector3I operator +(in Vector3I a, int b)
        {
            return new Vector3I(a.X + b, a.Y + b, a.Z + b);
        }
        public static Vector3I operator -(in Vector3I a, int b)
        {
            return new Vector3I(a.X - b, a.Y - b, a.Z - b);
        }
        public static Vector3I operator *(in Vector3I a, int b)
        {
            return new Vector3I(a.X * b, a.Y * b, a.Z * b);
        }
        public static Vector3I operator /(in Vector3I a, int b)
        {
            return new Vector3I(a.X / b, a.Y / b, a.Z / b);
        }

        public static bool operator ==(in Vector3I a, in Vector3I b)
        {
            return (a.X == b.X) && (a.Y == b.Y) && (a.Z == b.Z);
        }
        public static bool operator !=(in Vector3I a, in Vector3I b)
        {
            return (a.X != b.X) || (a.Y != b.Y) || (a.Z != b.Z);
        }

        public static bool BoxesOverlap(in Vector3I min1, in Vector3I max1, in Vector3I min2, in Vector3I max2)
        {
            if (min1.X > max2.X) return false;
            if (max1.X < min2.X) return false;
            if (min1.Y > max2.Y) return false;
            if (max1.Y < min2.Y) return false;
            if (min1.Z > max2.Z) return false;
            if (max1.Z < min2.Z) return false;
            return true;
        }
        public static int BoxDistance(in Vector3I min, in Vector3I max, in Vector3I p)
        {
            var d1 = min.X - p.X;
            var d2 = p.X - max.X;
            var d3 = min.Y - p.Y;
            var d4 = p.Y - max.Y;
            var d5 = min.Z - p.Z;
            var d6 = p.Z - max.Z;
            var d7 = Math.Max(d1, d2);
            var d8 = Math.Max(d3, d4);
            var d9 = Math.Max(d5, d6);
            var d10 = Math.Max(d7, d8);
            var d11 = Math.Max(d9, d10);
            var d12 = Math.Max(d11, 0);
            return d12;
        }

        public static Vector3I Min(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
        }
        public static Vector3I Max(in Vector3I a, in Vector3I b)
        {
            return new Vector3I(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
        }


        public override int GetHashCode()
        {
            return (X, Y, Z).GetHashCode();
        }
        public override bool Equals(object obj)
        {
            if (obj is Vector3I vec)
            {
                return this == vec;
            }
            return false;
        }

    }
}
