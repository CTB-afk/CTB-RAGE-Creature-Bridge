using System;
using System.Numerics;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Numerics
{
    public static class VectorExtensions
    {

        [MI(MO.AggressiveInlining)] public static Vector2 Floor(this Vector2 v)
        {
            return new Vector2(MathF.Floor(v.X), MathF.Floor(v.Y));
        }
        [MI(MO.AggressiveInlining)] public static Vector2 Ceiling(this Vector2 v)
        {
            return new Vector2(MathF.Ceiling(v.X), MathF.Ceiling(v.Y));
        }
        [MI(MO.AggressiveInlining)] public static Vector2 Frac(this Vector2 v)
        {
            return v - new Vector2(MathF.Floor(v.X), MathF.Floor(v.Y));
        }
        [MI(MO.AggressiveInlining)] public static Vector2 Mod(this Vector2 v, Vector2 m)
        {
            return new Vector2(v.X % m.X, v.Y % m.Y);
        }
        [MI(MO.AggressiveInlining)] public static Vector2 Round(this Vector2 v)
        {
            return new Vector2(MathF.Round(v.X), MathF.Round(v.Y));
        }
        [MI(MO.AggressiveInlining)] public static Vector2 XY(this Vector3 v)
        {
            return new Vector2(v.X, v.Y);
        }
        [MI(MO.AggressiveInlining)] public static Vector2 XY(this Vector4 v)
        {
            return new Vector2(v.X, v.Y);
        }

        [MI(MO.AggressiveInlining)] public static Vector3 XYZ(this Vector4 v)
        {
            return new Vector3(v.X, v.Y, v.Z);
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Round(this Vector3 v)
        {
            return new Vector3(MathF.Round(v.X), MathF.Round(v.Y), MathF.Round(v.Z));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 GetPerpVec(this Vector3 n)
        {
            //make a vector perpendicular to the given one
            float nx = MathF.Abs(n.X);
            float ny = MathF.Abs(n.Y);
            float nz = MathF.Abs(n.Z);
            if ((nx < ny) && (nx < nz))
            {
                return Vector3.Cross(n, Vector3.UnitX);
            }
            else if (ny < nz)
            {
                return Vector3.Cross(n, Vector3.UnitY);
            }
            else
            {
                return Vector3.Cross(n, Vector3.UnitZ);
            }
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Floor(this Vector3 v)
        {
            return new Vector3(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z));
        }
        [MI(MO.AggressiveInlining)] public static Vector3 Ceiling(this Vector3 v)
        {
            return new Vector3(MathF.Ceiling(v.X), MathF.Ceiling(v.Y), MathF.Ceiling(v.Z));
        }
        [MI(MO.AggressiveInlining)] public static Vector3 Frac(this Vector3 v)
        {
            return v - new Vector3(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z));
        }
        [MI(MO.AggressiveInlining)] public static Vector3 Mod(this Vector3 v, Vector3 m)
        {
            return new Vector3(v.X % m.X, v.Y % m.Y, v.Z % m.Z);
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Abs(this Vector3 v)
        {
            return new Vector3(MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Exp(this Vector3 v)
        {
            return new Vector3(MathF.Exp(v.X), MathF.Exp(v.Y), MathF.Exp(v.Z));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Sign(this Vector3 v)
        {
            return new Vector3(MathF.Sign(v.X), MathF.Sign(v.Y), MathF.Sign(v.Z));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Clamp(this Vector3 v, float min, float max)
        {
            return new Vector3(Math.Min(Math.Max(v.X, min), max), Math.Min(Math.Max(v.Y, min), max), Math.Min(Math.Max(v.Z, min), max));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Saturate(this Vector3 v)
        {
            return new Vector3(Math.Min(Math.Max(v.X, 0), 1), Math.Min(Math.Max(v.Y, 0), 1), Math.Min(Math.Max(v.Z, 0), 1));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Min(this Vector3 v, float f)
        {
            return new Vector3(Math.Min(v.X, f), Math.Min(v.Y, f), Math.Min(v.Z, f));
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Max(this Vector3 v, float f)
        {
            return new Vector3(Math.Max(v.X, f), Math.Max(v.Y, f), Math.Max(v.Z, f));
        }

        [MI(MO.AggressiveInlining)] public static int CompareTo(this Vector3 a, Vector3 b)
        {
            int c;
            c = a.X.CompareTo(b.X); if (c != 0) return c;
            c = a.Y.CompareTo(b.Y); if (c != 0) return c;
            c = a.Z.CompareTo(b.Z); if (c != 0) return c;
            return 0;
        }

        [MI(MO.AggressiveInlining)] public static Vector3 GetSafeNormal(this Vector3 v)
        {
            var ls = v.LengthSquared();
            if (ls == 1.0f) return v;
            if (ls < 1e-8f) return Vector3.Zero;
            var s = 1.0f / MathF.Sqrt(ls);
            return v * s;
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Select(this Vector3 control, Vector3 v1, Vector3 v2)
        {
            Vector3 r;
            r.X = (control.X == 0.0f) ? v1.X : v2.X;
            r.Y = (control.Y == 0.0f) ? v1.Y : v2.Y;
            r.Z = (control.Z == 0.0f) ? v1.Z : v2.Z;
            return r;
        }



        [MI(MO.AggressiveInlining)] public static Vector4 Floor(this Vector4 v)
        {
            return new Vector4(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z), MathF.Floor(v.W));
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Ceiling(this Vector4 v)
        {
            return new Vector4(MathF.Ceiling(v.X), MathF.Ceiling(v.Y), MathF.Ceiling(v.Z), MathF.Ceiling(v.W));
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Frac(this Vector4 v)
        {
            return v - new Vector4(MathF.Floor(v.X), MathF.Floor(v.Y), MathF.Floor(v.Z), MathF.Floor(v.W));
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Mod(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X % m.X, v.Y % m.Y, v.Z % m.Z, v.W % m.W);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Abs(this Vector4 v)
        {
            return new Vector4(MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z), MathF.Abs(v.W));
        }
        
        [MI(MO.AggressiveInlining)] public static Vector4 Exp(this Vector4 v)
        {
            return new Vector4(MathF.Exp(v.X), MathF.Exp(v.Y), MathF.Exp(v.Z), MathF.Exp(v.W));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Pow(this Vector4 v, float f)
        {
            return new Vector4(MathF.Pow(v.X, f), MathF.Pow(v.Y, f), MathF.Pow(v.Z, f), MathF.Pow(v.W, f));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Sign(this Vector4 v)
        {
            return new Vector4(MathF.Sign(v.X), MathF.Sign(v.Y), MathF.Sign(v.Z), MathF.Sign(v.W));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Clamp(this Vector4 v, float min, float max)
        {
            return new Vector4(Math.Min(Math.Max(v.X, min), max), Math.Min(Math.Max(v.Y, min), max), Math.Min(Math.Max(v.Z, min), max), Math.Min(Math.Max(v.W, min), max));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Saturate(this Vector4 v)
        {
            return new Vector4(Math.Min(Math.Max(v.X, 0), 1), Math.Min(Math.Max(v.Y, 0), 1), Math.Min(Math.Max(v.Z, 0), 1), Math.Min(Math.Max(v.W, 0), 1));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Min(this Vector4 v, float f)
        {
            return new Vector4(Math.Min(v.X, f), Math.Min(v.Y, f), Math.Min(v.Z, f), Math.Min(v.W, f));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Max(this Vector4 v, float f)
        {
            return new Vector4(Math.Max(v.X, f), Math.Max(v.Y, f), Math.Max(v.Z, f), Math.Max(v.W, f));
        }

        [MI(MO.AggressiveInlining)] public static Vector4 GreaterThan(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X > m.X ? 1 : 0, v.Y > m.Y ? 1 : 0, v.Z > m.Z ? 1 : 0, v.W > m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 GreaterEqual(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X >= m.X ? 1 : 0, v.Y >= m.Y ? 1 : 0, v.Z >= m.Z ? 1 : 0, v.W >= m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 LessThan(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X < m.X ? 1 : 0, v.Y < m.Y ? 1 : 0, v.Z < m.Z ? 1 : 0, v.W < m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 LessEqual(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X <= m.X ? 1 : 0, v.Y <= m.Y ? 1 : 0, v.Z <= m.Z ? 1 : 0, v.W <= m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Equal(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X == m.X ? 1 : 0, v.Y == m.Y ? 1 : 0, v.Z == m.Z ? 1 : 0, v.W == m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Vector4 NotEqual(this Vector4 v, Vector4 m)
        {
            return new Vector4(v.X != m.X ? 1 : 0, v.Y != m.Y ? 1 : 0, v.Z != m.Z ? 1 : 0, v.W != m.W ? 1 : 0);
        }

        [MI(MO.AggressiveInlining)] public static Quaternion ToQuaternion(this Vector4 v)
        {
            return new Quaternion(v.X, v.Y, v.Z, v.W);
        }

    }
}
