using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct Vector3L
    {
        public long X;
        public long Y;
        public long Z;

        public Vector3L(long l)
        {
            X = l;
            Y = l;
            Z = l;
        }
        public Vector3L(long x, long y, long z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public Vector3L(in Vector3 v)
        {
            X = (long)v.X;
            Y = (long)v.Y;
            Z = (long)v.Z;
        }
        public Vector3L(in Vector3I v)
        {
            X = v.X;
            Y = v.Y;
            Z = v.Z;
        }
        public Vector3L(in Vector3D v)
        {
            X = (long)v.X;
            Y = (long)v.Y;
            Z = (long)v.Z;
        }

        public static Vector3L operator +(in Vector3L a, in Vector3L b)
        {
            return new Vector3L { X = a.X + b.X, Y = a.Y + b.Y, Z = a.Z + b.Z };
        }
        public static Vector3L operator -(in Vector3L a, in Vector3L b)
        {
            return new Vector3L { X = a.X - b.X, Y = a.Y - b.Y, Z = a.Z - b.Z };
        }
        public static Vector3L operator *(in Vector3L a, in Vector3L b)
        {
            return new Vector3L(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
        }
        public static Vector3L operator /(in Vector3L a, in Vector3L b)
        {
            return new Vector3L(a.X / b.X, a.Y / b.Y, a.Z / b.Z);
        }
        public static Vector3L operator +(in Vector3L a, long b)
        {
            return new Vector3L(a.X + b, a.Y + b, a.Z + b);
        }
        public static Vector3L operator -(in Vector3L a, long b)
        {
            return new Vector3L(a.X - b, a.Y - b, a.Z - b);
        }
        public static Vector3L operator *(in Vector3L a, long b)
        {
            return new Vector3L(a.X * b, a.Y * b, a.Z * b);
        }
        public static Vector3L operator /(in Vector3L a, long b)
        {
            return new Vector3L(a.X / b, a.Y / b, a.Z / b);
        }
        public static Vector3L operator %(in Vector3L a, long b)
        {
            return new Vector3L(a.X % b, a.Y % b, a.Z % b);
        }
        public static bool operator ==(in Vector3L a, in Vector3L b)
        {
            return (a.X == b.X) && (a.Y == b.Y) && (a.Z == b.Z);
        }
        public static bool operator !=(in Vector3L a, in Vector3L b)
        {
            return (a.X != b.X) || (a.Y != b.Y) || (a.Z != b.Z);
        }


        public Vector3 ToVector3()
        {
            return new Vector3(X, Y, Z);
        }
        public Vector3D ToVector3D()
        {
            return new Vector3D(X, Y, Z);
        }
        public Vector3 RelativeTo(in Vector3L v, float scale)
        {
            return new Vector3((X - v.X) * scale, (Y - v.Y) * scale, (Z - v.Z) * scale);
        }
        public Vector3D RelativeTo(in Vector3L v, double scale)
        {
            return new Vector3D((X - v.X) * scale, (Y - v.Y) * scale, (Z - v.Z) * scale);
        }
        public Vector3L RelativeTo(in Vector3L v)
        {
            return new Vector3L { X = X - v.X, Y = Y - v.Y, Z = Z - v.Z };
        }
        public void Add(in Vector3 v, float scale)
        {
            X += (long)(v.X * scale);
            Y += (long)(v.Y * scale);
            Z += (long)(v.Z * scale);
        }
        public void Add(in Vector3D v, float scale)
        {
            double dscale = (double)scale;
            X += (long)(v.X * dscale);
            Y += (long)(v.Y * dscale);
            Z += (long)(v.Z * dscale);
        }
        public void Subtract(in Vector3 v, float scale)
        {
            X -= (long)(v.X * scale);
            Y -= (long)(v.Y * scale);
            Z -= (long)(v.Z * scale);
        }
        public float DistanceTo(in Vector3L v, float scale)
        {
            return new Vector3((X - v.X) * scale, (Y - v.Y) * scale, (Z - v.Z) * scale).Length();
        }

        public uint Hash32()
        {
            uint h = (uint)X;
            h = (h << 1) + (uint)(X >> 32);
            h = (h << 1) + (uint)Y;
            h = (h << 1) + (uint)(Y >> 32);
            h = (h << 1) + (uint)Z;
            h = (h << 1) + (uint)(Z >> 32);
            return h;
        }
        public ulong Hash64()
        {
            ulong h = (ulong)X;
            h = (h << 1) + (ulong)Y;
            h = (h << 2) + (ulong)Z;
            return h;
        }
        public long MakeSeed(long parentSeed)
        {
            long s = parentSeed;
            s = (s << 1) + X;
            s = (s << 2) + Y;
            s = (s << 3) + Z;
            return s;
        }

        public static Vector3L Min(in Vector3L a, in Vector3L b)
        {
            return new Vector3L(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
        }
        public static Vector3L Max(in Vector3L a, in Vector3L b)
        {
            return new Vector3L(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
        }

        public static readonly Vector3L Zero = new Vector3L(0);

        public override string ToString()
        {
            return X.ToString() + ", " + Y.ToString() + ", " + Z.ToString();
        }

        public override int GetHashCode()
        {
            return (X, Y, Z).GetHashCode();
        }
        public override bool Equals(object obj)
        {
            if (obj is Vector3L vec)
            {
                return this == vec;
            }
            return false;
        }


        public bool IsInBoundingCube(in Vector3L size)
        {
            if ((X > size.X) || (X < -size.X)) return false;
            if ((Y > size.Y) || (Y < -size.Y)) return false;
            if ((Z > size.Z) || (Z < -size.Z)) return false;
            return true;
        }

    }
}
