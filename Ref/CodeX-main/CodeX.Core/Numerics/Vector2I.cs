using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct Vector2I
    {
        public int X;
        public int Y;

        public Vector2I(int v)
        {
            X = v;
            Y = v;
        }
        public Vector2I(int x, int y)
        {
            X = x;
            Y = y;
        }
        public Vector2I(in Vector2 v)
        {
            X = (int)Math.Floor(v.X);
            Y = (int)Math.Floor(v.Y);
        }

        public override string ToString()
        {
            return X.ToString() + ", " + Y.ToString();
        }

        public Vector2 ToVector2()
        {
            return new Vector2(X, Y);
        }


        public static Vector2I operator +(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(a.X + b.X, a.Y + b.Y);
        }
        public static Vector2I operator -(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(a.X - b.X, a.Y - b.Y);
        }
        public static Vector2I operator *(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(a.X * b.X, a.Y * b.Y);
        }
        public static Vector2I operator /(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(a.X / b.X, a.Y / b.Y);
        }
        public static Vector2I operator +(in Vector2I a, int b)
        {
            return new Vector2I(a.X + b, a.Y + b);
        }
        public static Vector2I operator -(in Vector2I a, int b)
        {
            return new Vector2I(a.X - b, a.Y - b);
        }
        public static Vector2I operator *(in Vector2I a, int b)
        {
            return new Vector2I(a.X * b, a.Y * b);
        }
        public static Vector2I operator /(in Vector2I a, int b)
        {
            return new Vector2I(a.X / b, a.Y / b);
        }

        public static bool operator ==(in Vector2I a, in Vector2I b)
        {
            return (a.X == b.X) && (a.Y == b.Y);
        }
        public static bool operator !=(in Vector2I a, in Vector2I b)
        {
            return (a.X != b.X) || (a.Y != b.Y);
        }

        public static bool BoxesOverlap(in Vector2I min1, in Vector2I max1, in Vector2I min2, in Vector2I max2)
        {
            if (min1.X > max2.X) return false;
            if (max1.X < min2.X) return false;
            if (min1.Y > max2.Y) return false;
            if (max1.Y < min2.Y) return false;
            return true;
        }
        public static int BoxDistance(in Vector2I min, in Vector2I max, in Vector2I p)
        {
            var d1 = min.X - p.X;
            var d2 = p.X - max.X;
            var d3 = min.Y - p.Y;
            var d4 = p.Y - max.Y;
            var d5 = Math.Max(d1, d2);
            var d6 = Math.Max(d3, d4);
            var d7 = Math.Max(d5, d6);
            var d8 = Math.Max(d7, 0);
            return d8;
        }

        public static Vector2I Min(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));
        }
        public static Vector2I Max(in Vector2I a, in Vector2I b)
        {
            return new Vector2I(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }


        public override int GetHashCode()
        {
            return (X, Y).GetHashCode();
        }
        public override bool Equals(object obj)
        {
            if (obj is Vector2I vec)
            {
                return this == vec;
            }
            return false;
        }

    }
}
