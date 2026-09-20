using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct Vector3D
    {
        public double X;
        public double Y;
        public double Z;

        public Vector3D(double d)
        {
            X = d;
            Y = d;
            Z = d;
        }
        public Vector3D(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public Vector3D(in Vector3 v)
        {
            X = v.X;
            Y = v.Y;
            Z = v.Z;
        }

        public static Vector3D operator +(in Vector3D a, in Vector3D b)
        {
            return new Vector3D { X = a.X + b.X, Y = a.Y + b.Y, Z = a.Z + b.Z };
        }
        public static Vector3D operator -(in Vector3D a, in Vector3D b)
        {
            return new Vector3D { X = a.X - b.X, Y = a.Y - b.Y, Z = a.Z - b.Z };
        }
        public static Vector3D operator *(in Vector3D a, in Vector3D b)
        {
            return new Vector3D { X = a.X * b.X, Y = a.Y * b.Y, Z = a.Z * b.Z };
        }
        public static Vector3D operator /(in Vector3D a, in Vector3D b)
        {
            return new Vector3D { X = a.X / b.X, Y = a.Y / b.Y, Z = a.Z / b.Z };
        }
        public static Vector3D operator +(in Vector3D a, double b)
        {
            return new Vector3D { X = a.X + b, Y = a.Y + b, Z = a.Z + b };
        }
        public static Vector3D operator -(in Vector3D a, double b)
        {
            return new Vector3D { X = a.X - b, Y = a.Y - b, Z = a.Z - b };
        }
        public static Vector3D operator *(in Vector3D a, double b)
        {
            return new Vector3D { X = a.X * b, Y = a.Y * b, Z = a.Z * b };
        }
        public static Vector3D operator /(in Vector3D a, double b)
        {
            return new Vector3D { X = a.X / b, Y = a.Y / b, Z = a.Z / b };
        }
        public static Vector3D operator +(double a, in Vector3D b)
        {
            return new Vector3D { X = a + b.X, Y = a + b.Y, Z = a + b.Z };
        }
        public static Vector3D operator -(double a, in Vector3D b)
        {
            return new Vector3D { X = a - b.X, Y = a - b.Y, Z = a - b.Z };
        }
        public static Vector3D operator *(double a, in Vector3D b)
        {
            return new Vector3D { X = a * b.X, Y = a * b.Y, Z = a * b.Z };
        }
        public static Vector3D operator /(double a, in Vector3D b)
        {
            return new Vector3D { X = a / b.X, Y = a / b.Y, Z = a / b.Z };
        }
        public static Vector3D operator -(in Vector3D value)
        {
            return Zero - value;
        }
        public static bool operator ==(in Vector3D a, in Vector3D b)
        {
            return (a.X == b.X) && (a.Y == b.Y) && (a.Z == b.Z);
        }
        public static bool operator !=(in Vector3D a, in Vector3D b)
        {
            return (a.X != b.X) || (a.Y != b.Y) || (a.Z != b.Z);
        }


        public Vector3 ToVector3()
        {
            return new Vector3((float)X, (float)Y, (float)Z);
        }
        public Vector3 ToVector3(double scale)
        {
            return new Vector3((float)(X * scale), (float)(Y * scale), (float)(Z * scale));
        }
        public Vector3 RelativeTo(in Vector3D v, float scale)
        {
            return new Vector3((float)(X - v.X) * scale, (float)(Y - v.Y) * scale, (float)(Z - v.Z) * scale);
        }
        public void Add(in Vector3 v, float scale)
        {
            X += (v.X * scale);
            Y += (v.Y * scale);
            Z += (v.Z * scale);
        }
        public void Subtract(in Vector3 v, float scale)
        {
            X -= (v.X * scale);
            Y -= (v.Y * scale);
            Z -= (v.Z * scale);
        }
        public bool IsInBoundingCube(in Vector3D size)
        {
            if (X > size.X || X < -size.X) return false;
            if (Y > size.Y || Y < -size.Y) return false;
            if (Z > size.Z || Z < -size.Z) return false;
            return true;
        }
        public float DistanceTo(in Vector3D p, float scale)
        {
            return RelativeTo(p, scale).Length();
        }
        public double Length()
        {
            return Math.Sqrt((X * X) + (Y * Y) + (Z * Z));
        }
        public double LengthSq()
        {
            return (X * X) + (Y * Y) + (Z * Z);
        }
        public double Component(int component)
        {
            switch (component)
            {
                case 0: return X;
                case 1: return Y;
                case 2: return Z;
            }
            return X;
        }

        public static Vector3D Floor(in Vector3D v)
        {
            return new Vector3D(Math.Floor(v.X), Math.Floor(v.Y), Math.Floor(v.Z));
        }
        public static Vector3D Frac(in Vector3D v)
        {
            return new Vector3D(v.X - Math.Floor(v.X), v.Y - Math.Floor(v.Y), v.Z - Math.Floor(v.Z));
        }
        public static Vector3D Round(in Vector3D v)
        {
            return new Vector3D(Math.Round(v.X), Math.Round(v.Y), Math.Round(v.Z));
        }
        public static double Length(in Vector3D v)
        {
            return Math.Sqrt((v.X * v.X) + (v.Y * v.Y) + (v.Z * v.Z));
        }
        public static double LengthSq(in Vector3D v)
        {
            return (v.X * v.X) + (v.Y * v.Y) + (v.Z * v.Z);
        }
        public static double Distance(in Vector3D a, in Vector3D b)
        {
            double x = b.X - a.X;
            double y = b.Y - a.Y;
            double z = b.Z - a.Z;
            return Math.Sqrt((x * x) + (y * y) + (z * z));
        }
        public static double DistanceSq(in Vector3D a, in Vector3D b)
        {
            double x = b.X - a.X;
            double y = b.Y - a.Y;
            double z = b.Z - a.Z;
            return (x * x) + (y * y) + (z * z);
        }
        public static double Dot(in Vector3D a, in Vector3D b)
        {
            return ((a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z));
        }
        public static Vector3D Normalize(in Vector3D v)
        {
            double il = 1.0 / Math.Sqrt((v.X * v.X) + (v.Y * v.Y) + (v.Z * v.Z));
            return new Vector3D(v.X * il, v.Y * il, v.Z * il);
        }
        public static Vector3D Cross(in Vector3D a, in Vector3D b)
        {
            return new Vector3D((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
        }
        public static Vector3D Rotate(in Vector3D v, in Vector3D axis, double angle)
        {
            double x = axis.X;
            double y = axis.Y;
            double z = axis.Z;
            double sina = Math.Sin(angle);
            double cosa = Math.Cos(angle);
            double xx = x * x;
            double yy = y * y;
            double zz = z * z;
            double xy = x * y;
            double xz = x * z;
            double yz = y * z;
            double xsina = x * sina;
            double ysina = y * sina;
            double zsina = z * sina;
            double xycosa = xy - (xy * cosa);
            double xzcosa = xz - (xz * cosa);
            double yzcosa = yz - (yz * cosa);
            double m11 = xx + (cosa * (1.0f - xx));
            double m12 = xycosa + zsina;
            double m13 = xzcosa - ysina;
            double m21 = xycosa - zsina;
            double m22 = yy + (cosa * (1.0f - yy));
            double m23 = yzcosa + xsina;
            double m31 = xzcosa + ysina;
            double m32 = yzcosa - xsina;
            double m33 = zz + (cosa * (1.0f - zz));
            return new Vector3D(
                (((m11 * v.X) + (m21 * v.Y)) + (m31 * v.Z)),
                (((m12 * v.X) + (m22 * v.Y)) + (m32 * v.Z)),
                (((m13 * v.X) + (m23 * v.Y)) + (m33 * v.Z))
            );
        }
        public static Vector3D Abs(in Vector3D v)
        {
            return new Vector3D(Math.Abs(v.X), Math.Abs(v.Y), Math.Abs(v.Z));
        }
        public static Vector3D Sign(in Vector3D v)
        {
            return new Vector3D(Math.Sign(v.X), Math.Sign(v.Y), Math.Sign(v.Z));
        }
        public static Vector3D Clamp(in Vector3D v, in Vector3D top, in Vector3D bot)
        {
            return new Vector3D(Math.Max(Math.Min(v.X, top.X), bot.X), Math.Max(Math.Min(v.Y, top.Y), bot.Y), Math.Max(Math.Min(v.Z, top.Z), bot.Z));
        }

        public static readonly Vector3D Zero = new Vector3D(0);
        public static readonly Vector3D One = new Vector3D(1.0);
        public static readonly Vector3D UnitX = new Vector3D(1.0, 0.0, 0.0);
        public static readonly Vector3D UnitY = new Vector3D(0.0, 1.0, 0.0);
        public static readonly Vector3D UnitZ = new Vector3D(0.0, 0.0, 1.0);


        public override int GetHashCode()
        {
            return (X, Y, Z).GetHashCode();
        }
        public override bool Equals(object obj)
        {
            if (obj is Vector3D vec)
            {
                return this == vec;
            }
            return false;
        }


        public override string ToString()
        {
            return X.ToString() + ", " + Y.ToString() + ", " + Z.ToString();
        }
    }
}
