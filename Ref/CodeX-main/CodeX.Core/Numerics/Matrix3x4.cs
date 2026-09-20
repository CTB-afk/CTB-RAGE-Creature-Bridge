using System;
using System.ComponentModel;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public struct Matrix3x4
    {
        //compared to Matrix4x4, these are actually columns
        public Vector4 Row1;
        public Vector4 Row2;
        public Vector4 Row3;

        public Vector4 _Row1 => Row1;
        public Vector4 _Row2 => Row2;
        public Vector4 _Row3 => Row3;

        public Vector3 Translation
        {
            get => new Vector3(Row1.W, Row2.W, Row3.W);
            set
            {
                Row1.W = value.X;
                Row2.W = value.Y;
                Row3.W = value.Z;
            }
        }
        public Vector3 Scale
        {
            get => new Vector3(Row1.X, Row2.Y, Row3.Z);
            set
            {
                Row1.X = value.X;
                Row2.Y = value.Y;
                Row3.Z = value.Z;
            }
        }
        public Quaternion Orientation
        {
            get => ToQuaternion();
            set
            {
                To4x4().Decompose(out var s, out _, out var p);
                var m = Matrix4x4Ext.Transformation(s, value, p);
                Row1 = m.Column1();
                Row2 = m.Column2();
                Row3 = m.Column3();
            }
        }

        public Matrix3x4(in Vector4 r1, in Vector4 r2, in Vector4 r3)
        {
            Row1 = r1;
            Row2 = r2;
            Row3 = r3;
        }
        public Matrix3x4(Vector4[] a)
        {
            if ((a != null) && (a.Length == 3))
            {
                Row1 = a[0];
                Row2 = a[1];
                Row3 = a[2];
            }
            else
            {
                Row1 = new Vector4(1, 0, 0, 0);
                Row2 = new Vector4(0, 1, 0, 0);
                Row3 = new Vector4(0, 0, 1, 0);
            }
        }
        public Matrix3x4(float[] a)
        {
            if ((a != null) && (a.Length == 12))
            {
                Row1 = new Vector4(a[0], a[1], a[2], a[3]);
                Row2 = new Vector4(a[4], a[5], a[6], a[7]);
                Row3 = new Vector4(a[8], a[9], a[10], a[11]);
            }
            else
            {
                Row1 = new Vector4(1, 0, 0, 0);
                Row2 = new Vector4(0, 1, 0, 0);
                Row3 = new Vector4(0, 0, 1, 0);
            }
        }
        public Matrix3x4(in Vector3 c1, in Vector3 c2, in Vector3 c3, in Vector3 c4)
        {
            Row1 = new Vector4(c1.X, c2.X, c3.X, c4.X);
            Row2 = new Vector4(c1.Y, c2.Y, c3.Y, c4.Y);
            Row3 = new Vector4(c1.Z, c2.Z, c3.Z, c4.Z);
        }
        public Matrix3x4(in Matrix4x4 m)
        {
            Row1 = m.Column1();
            Row2 = m.Column2();
            Row3 = m.Column3();
        }
        public float[] ToArray()
        {
            return new[] { Row1.X, Row1.Y, Row1.Z, Row1.W, Row2.X, Row2.Y, Row2.Z, Row2.W, Row3.X, Row3.Y, Row3.Z, Row3.W };
        }
        public Matrix4x4 To4x4()
        {
            return new Matrix4x4(
                Row1.X, Row2.X, Row3.X, 0,
                Row1.Y, Row2.Y, Row3.Y, 0,
                Row1.Z, Row2.Z, Row3.Z, 0,
                Row1.W, Row2.W, Row3.W, 1
                );
        }
        public Quaternion ToQuaternion()
        {
            To4x4().Decompose(out _, out var o, out _);
            return o;
        }


        public Vector3 Transform(in Vector3 v)
        {
            float x = (((Row1.X * v.X) + (Row1.Y * v.Y)) + (Row1.Z * v.Z)) + Row1.W;
            float y = (((Row2.X * v.X) + (Row2.Y * v.Y)) + (Row2.Z * v.Z)) + Row2.W;
            float z = (((Row3.X * v.X) + (Row3.Y * v.Y)) + (Row3.Z * v.Z)) + Row3.W;
            return new Vector3(x, y, z);
        }
        public Vector3 Rotate(in Vector3 v)
        {
            float x = (((Row1.X * v.X) + (Row1.Y * v.Y)) + (Row1.Z * v.Z));
            float y = (((Row2.X * v.X) + (Row2.Y * v.Y)) + (Row2.Z * v.Z));
            float z = (((Row3.X * v.X) + (Row3.Y * v.Y)) + (Row3.Z * v.Z));
            return new Vector3(x, y, z);
        }

        public Vector3 TransformInv(in Vector3 v)
        {
            //this is a fast inverse transform that assumes the rotation part is regular
            var t = v - new Vector3(Row1.W, Row2.W, Row3.W);
            var x = (((Row1.X * t.X) + (Row2.X * t.Y)) + (Row3.X * t.Z));
            var y = (((Row1.Y * t.X) + (Row2.Y * t.Y)) + (Row3.Y * t.Z));
            var z = (((Row1.Z * t.X) + (Row2.Z * t.Y)) + (Row3.Z * t.Z));
            return new Vector3(x, y, z);
        }
        public Vector3 RotateInv(in Vector3 v)
        {
            //this is a fast inverse transform that assumes the rotation part is regular
            var x = (((Row1.X * v.X) + (Row2.X * v.Y)) + (Row3.X * v.Z));
            var y = (((Row1.Y * v.X) + (Row2.Y * v.Y)) + (Row3.Y * v.Z));
            var z = (((Row1.Z * v.X) + (Row2.Z * v.Y)) + (Row3.Z * v.Z));
            return new Vector3(x, y, z);
        }


        public bool IsIdentity()
        {
            if (Row1 != Vector4.UnitX) return false;
            if (Row2 != Vector4.UnitY) return false;
            if (Row3 != Vector4.UnitZ) return false;
            return true;
        }

        public static readonly Matrix3x4 Identity = new Matrix3x4(new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 1, 0));

        public static Matrix3x4 CreateTranslation(in Vector3 t)
        {
            return new Matrix3x4(new Vector4(1, 0, 0, t.X), new Vector4(0, 1, 0, t.Y), new Vector4(0, 0, 1, t.Z));
        }
        public static Matrix3x4 CreateScale(in Vector3 s)
        {
            return new Matrix3x4(new Vector4(s.X, 0, 0, 0), new Vector4(0, s.Y, 0, 0), new Vector4(0, 0, s.Z, 0));
        }
        public static Matrix3x4 CreateTransform(in Vector3 p, in Vector3 s)
        {
            return new Matrix3x4(new Vector4(s.X, 0, 0, p.X), new Vector4(0, s.Y, 0, p.Y), new Vector4(0, 0, s.Z, p.Z));
        }
        public static Matrix3x4 CreateTransform(in Vector3 p, in Quaternion o)
        {
            var m = Matrix4x4.CreateFromQuaternion(o);
            m.Translation = p;
            return new Matrix3x4(m);
        }


        public static bool operator ==(in Matrix3x4 a, in Matrix3x4 b)
        {
            return (a.Row1 == b.Row1) && (a.Row2 == b.Row2) && (a.Row3 == b.Row3);
        }
        public static bool operator !=(in Matrix3x4 a, in Matrix3x4 b)
        {
            return (a.Row1 != b.Row1) || (a.Row2 != b.Row2) || (a.Row3 != b.Row3);
        }
        public override int GetHashCode()
        {
            return (Row1, Row2, Row3).GetHashCode();
        }
        public override bool Equals(object obj)
        {
            if (obj is Matrix3x4 mat)
            {
                return this == mat;
            }
            return false;
        }

        public override string ToString()
        {
            return $"{Row1}, {Row2}, {Row3}";
        }
    }

}
