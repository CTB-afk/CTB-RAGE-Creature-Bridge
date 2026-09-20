//dexy: imported some SharpDX matrix functions here
// Copyright (c) 2010-2014 SharpDX - Alexandre Mutel
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
// -----------------------------------------------------------------------------
// Original code from SlimMath project. http://code.google.com/p/slimmath/
// Greetings to SlimDX Group. Original code published with the following license:
// -----------------------------------------------------------------------------
/*
* Copyright (c) 2007-2011 SlimDX Group
* 
* Permission is hereby granted, free of charge, to any person obtaining a copy
* of this software and associated documentation files (the "Software"), to deal
* in the Software without restriction, including without limitation the rights
* to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
* copies of the Software, and to permit persons to whom the Software is
* furnished to do so, subject to the following conditions:
* 
* The above copyright notice and this permission notice shall be included in
* all copies or substantial portions of the Software.
* 
* THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
* IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
* FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
* AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
* LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
* OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
* THE SOFTWARE.
*/

using System;
using System.Numerics;

namespace CodeX.Core.Numerics
{
    public static class QuaternionExtensions
    {

        public static Vector3 Multiply(this Quaternion a, in Vector3 b)
        {
            float axx = a.X * 2.0f;
            float ayy = a.Y * 2.0f;
            float azz = a.Z * 2.0f;
            float awxx = a.W * axx;
            float awyy = a.W * ayy;
            float awzz = a.W * azz;
            float axxx = a.X * axx;
            float axyy = a.X * ayy;
            float axzz = a.X * azz;
            float ayyy = a.Y * ayy;
            float ayzz = a.Y * azz;
            float azzz = a.Z * azz;
            return new Vector3(((b.X * ((1.0f - ayyy) - azzz)) + (b.Y * (axyy - awzz))) + (b.Z * (axzz + awyy)),
                        ((b.X * (axyy + awzz)) + (b.Y * ((1.0f - axxx) - azzz))) + (b.Z * (ayzz - awxx)),
                        ((b.X * (axzz - awyy)) + (b.Y * (ayzz + awxx))) + (b.Z * ((1.0f - axxx) - ayyy)));
        }
        public static Vector3D Multiply(this Quaternion a, in Vector3D b)
        {
            double ax = (double)a.X;
            double ay = (double)a.Y;
            double az = (double)a.Z;
            double aw = (double)a.W;
            double axx = ax * 2.0;
            double ayy = ay * 2.0;
            double azz = az * 2.0;
            double awxx = aw * axx;
            double awyy = aw * ayy;
            double awzz = aw * azz;
            double axxx = ax * axx;
            double axyy = ax * ayy;
            double axzz = ax * azz;
            double ayyy = ay * ayy;
            double ayzz = ay * azz;
            double azzz = az * azz;
            return new Vector3D(((b.X * ((1.0 - ayyy) - azzz)) + (b.Y * (axyy - awzz))) + (b.Z * (axzz + awyy)),
                ((b.X * (axyy + awzz)) + (b.Y * ((1.0 - axxx) - azzz))) + (b.Z * (ayzz - awxx)),
                ((b.X * (axzz - awyy)) + (b.Y * (ayzz + awxx))) + (b.Z * ((1.0 - axxx) - ayyy)));
        }

        public static Matrix4x4 ToMatrix(this Quaternion q)
        {
            float xx = q.X * q.X;
            float yy = q.Y * q.Y;
            float zz = q.Z * q.Z;
            float xy = q.X * q.Y;
            float zw = q.Z * q.W;
            float zx = q.Z * q.X;
            float yw = q.Y * q.W;
            float yz = q.Y * q.Z;
            float xw = q.X * q.W;
            Matrix4x4 result = new Matrix4x4();
            result.M11 = 1.0f - (2.0f * (yy + zz));
            result.M12 = 2.0f * (xy + zw);
            result.M13 = 2.0f * (zx - yw);
            result.M14 = 0.0f;
            result.M21 = 2.0f * (xy - zw);
            result.M22 = 1.0f - (2.0f * (zz + xx));
            result.M23 = 2.0f * (yz + xw);
            result.M24 = 0.0f;
            result.M31 = 2.0f * (zx + yw);
            result.M32 = 2.0f * (yz - xw);
            result.M33 = 1.0f - (2.0f * (yy + xx));
            result.M34 = 0.0f;
            result.M41 = 0.0f;
            result.M42 = 0.0f;
            result.M43 = 0.0f;
            result.M44 = 1.0f;
            return result;
        }

        public static Vector4 ToVector4(this Quaternion q)
        {
            return new Vector4(q.X, q.Y, q.Z, q.W);
        }

        public static Quaternion FastLerp(in Quaternion a, in Quaternion b, float v)
        {
            var r = new Quaternion();
            var vi = 1.0f - v;
            r.X = vi * a.X + v * b.X;
            r.Y = vi * a.Y + v * b.Y;
            r.Z = vi * a.Z + v * b.Z;
            r.W = vi * a.W + v * b.W;
            return Quaternion.Normalize(r);
        }



    }

    public static class QuaternionExt
    {

        /// <summary>
        /// Creates a left-handed, look-at quaternion.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <param name="result">When the method completes, contains the created look-at quaternion.</param>
        public static void LookAtLH(ref Vector3 eye, ref Vector3 target, ref Vector3 up, out Quaternion result)
        {
            Matrix3x3 matrix;
            Matrix3x3.LookAtLH(ref eye, ref target, ref up, out matrix);
            result = Quaternion.CreateFromRotationMatrix((Matrix4x4)matrix);
        }

        /// <summary>
        /// Creates a left-handed, look-at quaternion.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <returns>The created look-at quaternion.</returns>
        public static Quaternion LookAtLH(Vector3 eye, Vector3 target, Vector3 up)
        {
            Quaternion result;
            LookAtLH(ref eye, ref target, ref up, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, look-at quaternion.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <param name="result">When the method completes, contains the created look-at quaternion.</param>
        public static void LookAtRH(ref Vector3 eye, ref Vector3 target, ref Vector3 up, out Quaternion result)
        {
            Matrix3x3 matrix;
            Matrix3x3.LookAtRH(ref eye, ref target, ref up, out matrix);
            result = Quaternion.CreateFromRotationMatrix((Matrix4x4)matrix);
        }

        /// <summary>
        /// Creates a right-handed, look-at quaternion.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <returns>The created look-at quaternion.</returns>
        public static Quaternion LookAtRH(Vector3 eye, Vector3 target, Vector3 up)
        {
            Quaternion result;
            LookAtRH(ref eye, ref target, ref up, out result);
            return result;
        }


        public static Quaternion CreateFromBasis(in Vector3 x, in Vector3 y, in Vector3 z)
        {
            var m = Matrix4x4.Identity;
            m.Column1(new Vector4(x, 0));
            m.Column2(new Vector4(y, 0));
            m.Column3(new Vector4(z, 0));
            var q = Quaternion.CreateFromRotationMatrix(m);
            return q;
        }


        public static Quaternion CreateFromEulerAnglesRad(in Vector3 e)
        {
            //return Quaternion.CreateFromYawPitchRoll(e.Y, e.X, e.Z);

            //wikipedia version
            var r = e.X * 0.5f;
            var p = e.Y * 0.5f;
            var y = e.Z * 0.5f;
            var cr = MathF.Cos(r);
            var sr = MathF.Sin(r);
            var cp = MathF.Cos(p);
            var sp = MathF.Sin(p);
            var cy = MathF.Cos(y);
            var sy = MathF.Sin(y);
            Quaternion q;
            q.W = cr * cp * cy + sr * sp * sy;
            q.X = sr * cp * cy - cr * sp * sy;
            q.Y = cr * sp * cy + sr * cp * sy;
            q.Z = cr * cp * sy - sr * sp * cy;
            return q;
        }
        public static Vector3 GetEulerAnglesRad(in Quaternion q)
        {
            //wikipedia version
            var sinr_cosp = 2.0f * (q.W * q.X + q.Y * q.Z);// roll (x-axis rotation)
            var cosr_cosp = 1.0f - 2.0f * (q.X * q.X + q.Y * q.Y);
            var roll = MathF.Atan2(sinr_cosp, cosr_cosp);
            var sinp = MathF.Sqrt(1.0f + 2.0f * (q.W * q.Y - q.X * q.Z));// pitch (y-axis rotation)
            var cosp = MathF.Sqrt(1.0f - 2.0f * (q.W * q.Y - q.X * q.Z));
            var pitch = 2.0f * MathF.Atan2(sinp, cosp) - MathF.PI / 2.0f;
            var siny_cosp = 2.0f * (q.W * q.Z + q.X * q.Y);// yaw (z-axis rotation)
            var cosy_cosp = 1.0f - 2.0f * (q.Y * q.Y + q.Z * q.Z);
            var yaw = MathF.Atan2(siny_cosp, cosy_cosp);
            return new Vector3(roll, pitch, yaw);


            //var x = q.X;
            //var y = q.Y;
            //var z = q.Z;
            //var w = q.W;
            //var xx = x * x;
            //var yy = y * y;
            //var zz = z * z;
            //var ww = w * w;
            //var ls = xx + yy + zz + ww;
            //var st = x * w - y * z;
            //var sv = ls * 0.499f;
            //if (st > sv)
            //{
            //    return new Vector3(90, MathF.Atan2(y, x) * 2.0f, 0);
            //}
            //else if (st < -sv)
            //{
            //    return new Vector3(-90, MathF.Atan2(y, x) * -2.0f, 0);
            //}
            //else
            //{
            //    return new Vector3(
            //        MathF.Asin(2.0f * st),
            //        MathF.Atan2(2.0f * (y * w + x * z), 1.0f - 2.0f * (xx + yy)),
            //        MathF.Atan2(2.0f * (x * y + z * w), 1.0f - 2.0f * (xx + zz))
            //        );
            //}
        }
        public static Vector3 GetEulerAnglesDeg(in Quaternion q)
        {
            return GetEulerAnglesRad(q) * FloatUtil.RadToDegMult;
        }
        public static Quaternion CreateFromEulerAnglesDeg(in Vector3 e)
        {
            return CreateFromEulerAnglesRad(e * FloatUtil.DegToRadMult);
        }

    }
}
