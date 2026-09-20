using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public struct Vector3S
    {
        public short X { get; set; }
        public short Y { get; set; }
        public short Z { get; set; }

        public Vector3S(short x, short y, short z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public Vector3S(in Vector3 v)
        {
            X = (short)v.X;
            Y = (short)v.Y;
            Z = (short)v.Z;
        }

        public Vector3 Vector
        {
            get { return new Vector3(X, Y, Z); }
            set { X = (short)value.X; Y = (short)value.Y; Z = (short)value.Z; }
        }
        public Vector3 ToVector3()
        {
            float iv = 1.0f / short.MaxValue;
            return new Vector3(X * iv, Y * iv, Z * iv);
        }
        public Vector3 ToVector3(in Vector3 q)
        {
            return new Vector3(X * q.X, Y * q.Y, Z * q.Z);
        }
        public override string ToString()
        {
            return ToVector3().ToString();
        }
    }
}
