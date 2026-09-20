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
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Numerics
{
    public static class MatrixExtensions
    {
        //System.Numerics.Matrix4x4 is nice and all, but it's missing some fundamental things.

        [MI(MO.AggressiveInlining)] public static Vector4 Row1(this Matrix4x4 m)
        {
            return new Vector4(m.M11, m.M12, m.M13, m.M14);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Row2(this Matrix4x4 m)
        {
            return new Vector4(m.M21, m.M22, m.M23, m.M24);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Row3(this Matrix4x4 m)
        {
            return new Vector4(m.M31, m.M32, m.M33, m.M34);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Row4(this Matrix4x4 m)
        {
            return new Vector4(m.M41, m.M42, m.M43, m.M44);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Column1(this Matrix4x4 m)
        {
            return new Vector4(m.M11, m.M21, m.M31, m.M41);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Column2(this Matrix4x4 m)
        {
            return new Vector4(m.M12, m.M22, m.M32, m.M42);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Column3(this Matrix4x4 m)
        {
            return new Vector4(m.M13, m.M23, m.M33, m.M43);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Column4(this Matrix4x4 m)
        {
            return new Vector4(m.M14, m.M24, m.M34, m.M44);
        }

        [MI(MO.AggressiveInlining)] public static void Row1(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M11 = v.X;
            m.M12 = v.Y;
            m.M13 = v.Z;
            m.M14 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Row2(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M21 = v.X;
            m.M22 = v.Y;
            m.M23 = v.Z;
            m.M24 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Row3(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M31 = v.X;
            m.M32 = v.Y;
            m.M33 = v.Z;
            m.M34 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Row4(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M41 = v.X;
            m.M42 = v.Y;
            m.M43 = v.Z;
            m.M44 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Row(this ref Matrix4x4 m, in Vector4 v, int r)
        {
            switch (r)
            {
                case 0: Row1(ref m, v); break;
                case 1: Row2(ref m, v); break;
                case 2: Row3(ref m, v); break;
                case 3: Row4(ref m, v); break;
            }
        }
        [MI(MO.AggressiveInlining)] public static void Column1(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M11 = v.X;
            m.M21 = v.Y;
            m.M31 = v.Z;
            m.M41 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Column2(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M12 = v.X;
            m.M22 = v.Y;
            m.M32 = v.Z;
            m.M42 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Column3(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M13 = v.X;
            m.M23 = v.Y;
            m.M33 = v.Z;
            m.M43 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Column4(this ref Matrix4x4 m, in Vector4 v)
        {
            m.M14 = v.X;
            m.M24 = v.Y;
            m.M34 = v.Z;
            m.M44 = v.W;
        }
        [MI(MO.AggressiveInlining)] public static void Column(this ref Matrix4x4 m, in Vector4 v, int c)
        {
            switch (c)
            {
                case 0: Column1(ref m, v); break;
                case 1: Column2(ref m, v); break;
                case 2: Column3(ref m, v); break;
                case 3: Column4(ref m, v); break;
            }
        }

        [MI(MO.AggressiveInlining)] public static Vector3 Scale(this Matrix4x4 m)
        {
            return new Vector3(m.M11, m.M22, m.M33);
        }
        [MI(MO.AggressiveInlining)] public static void Scale(this ref Matrix4x4 m, in Vector3 v)
        {
            m.M11 = v.X;
            m.M22 = v.Y;
            m.M33 = v.Z;
        }

        [MI(MO.AggressiveInlining)] public static Matrix4x4 Abs(this Matrix4x4 m)
        {
            return new Matrix4x4(
                MathF.Abs(m.M11),
                MathF.Abs(m.M12),
                MathF.Abs(m.M13),
                MathF.Abs(m.M14),
                MathF.Abs(m.M21),
                MathF.Abs(m.M22),
                MathF.Abs(m.M23),
                MathF.Abs(m.M24),
                MathF.Abs(m.M31),
                MathF.Abs(m.M32),
                MathF.Abs(m.M33),
                MathF.Abs(m.M34),
                MathF.Abs(m.M41),
                MathF.Abs(m.M42),
                MathF.Abs(m.M43),
                MathF.Abs(m.M44)
                );
        }


        [MI(MO.AggressiveInlining)] public static Vector3 MultiplyW(this Matrix4x4 m, in Vector3 v)
        {
            float x = (((m.M11 * v.X) + (m.M21 * v.Y)) + (m.M31 * v.Z)) + m.M41;
            float y = (((m.M12 * v.X) + (m.M22 * v.Y)) + (m.M32 * v.Z)) + m.M42;
            float z = (((m.M13 * v.X) + (m.M23 * v.Y)) + (m.M33 * v.Z)) + m.M43;
            float w = (((m.M14 * v.X) + (m.M24 * v.Y)) + (m.M34 * v.Z)) + m.M44;
            float iw = 1.0f / Math.Abs(w);
            return new Vector3(x * iw, y * iw, z * iw);
        }
        [MI(MO.AggressiveInlining)] public static Vector3 Multiply(this Matrix4x4 m, in Vector3 v)
        {
            float x = (((m.M11 * v.X) + (m.M21 * v.Y)) + (m.M31 * v.Z)) + m.M41;
            float y = (((m.M12 * v.X) + (m.M22 * v.Y)) + (m.M32 * v.Z)) + m.M42;
            float z = (((m.M13 * v.X) + (m.M23 * v.Y)) + (m.M33 * v.Z)) + m.M43;
            return new Vector3(x, y, z);
            //this quick mul ignores W...
        }
        [MI(MO.AggressiveInlining)] public static Vector3 MultiplyRot(this Matrix4x4 m, in Vector3 v)
        {
            float x = (((m.M11 * v.X) + (m.M21 * v.Y)) + (m.M31 * v.Z));// + m.M41;
            float y = (((m.M12 * v.X) + (m.M22 * v.Y)) + (m.M32 * v.Z));// + m.M42;
            float z = (((m.M13 * v.X) + (m.M23 * v.Y)) + (m.M33 * v.Z));// + m.M43;
            return new Vector3(x, y, z);
            //this quick mul ignores W and translation...
        }

        [MI(MO.AggressiveInlining)] public static Vector4 Multiply(this Matrix4x4 m, in Vector4 v)
        {
            float x = (((m.M11 * v.X) + (m.M21 * v.Y)) + (m.M31 * v.Z)) + m.M41;
            float y = (((m.M12 * v.X) + (m.M22 * v.Y)) + (m.M32 * v.Z)) + m.M42;
            float z = (((m.M13 * v.X) + (m.M23 * v.Y)) + (m.M33 * v.Z)) + m.M43;
            float w = (((m.M14 * v.X) + (m.M24 * v.Y)) + (m.M34 * v.Z)) + m.M44;
            return new Vector4(x, y, z, w);
        }

        [MI(MO.AggressiveInlining)] public static Quaternion ToQuaternion(this Matrix4x4 m)
        {
            var rmat = m;
            rmat.Translation = Vector3.Zero;//this probably isn't necessary
            return Quaternion.CreateFromRotationMatrix(rmat);
        }

        [MI(MO.AggressiveInlining)] public static bool Decompose(this Matrix4x4 m, out Vector3 scale, out Quaternion rotation, out Vector3 translation)
        {
            /// <summary>
            /// Decomposes a matrix into a scale, rotation, and translation.
            /// </summary>
            /// <param name="scale">When the method completes, contains the scaling component of the decomposed matrix.</param>
            /// <param name="rotation">When the method completes, contains the rotation component of the decomposed matrix.</param>
            /// <param name="translation">When the method completes, contains the translation component of the decomposed matrix.</param>
            /// <remarks>
            /// This method is designed to decompose an SRT transformation matrix only.
            /// </remarks>
            //Source: Unknown
            //References: http://www.gamedev.net/community/forums/topic.asp?topic_id=441695

            //Get the translation.
            translation.X = m.M41;
            translation.Y = m.M42;
            translation.Z = m.M43;

            //Scaling is the length of the rows.
            scale.X = MathF.Sqrt((m.M11 * m.M11) + (m.M12 * m.M12) + (m.M13 * m.M13));
            scale.Y = MathF.Sqrt((m.M21 * m.M21) + (m.M22 * m.M22) + (m.M23 * m.M23));
            scale.Z = MathF.Sqrt((m.M31 * m.M31) + (m.M32 * m.M32) + (m.M33 * m.M33));

            //If any of the scaling factors are zero, than the rotation matrix can not exist.
            if (FloatUtil.IsZero(scale.X) ||
                FloatUtil.IsZero(scale.Y) ||
                FloatUtil.IsZero(scale.Z))
            {
                rotation = Quaternion.Identity;
                return false;
            }

            //The rotation is the left over matrix after dividing out the scaling.
            var rotationmatrix = new Matrix4x4();
            rotationmatrix.M11 = m.M11 / scale.X;
            rotationmatrix.M12 = m.M12 / scale.X;
            rotationmatrix.M13 = m.M13 / scale.X;

            rotationmatrix.M21 = m.M21 / scale.Y;
            rotationmatrix.M22 = m.M22 / scale.Y;
            rotationmatrix.M23 = m.M23 / scale.Y;

            rotationmatrix.M31 = m.M31 / scale.Z;
            rotationmatrix.M32 = m.M32 / scale.Z;
            rotationmatrix.M33 = m.M33 / scale.Z;

            rotationmatrix.M44 = 1f;

            rotation = Quaternion.CreateFromRotationMatrix(rotationmatrix);

            return true;
        }

        [MI(MO.AggressiveInlining)] public static float[] ToArray(this Matrix4x4 m)
        {
            return new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44 };
        }


    }

    public static class Matrix4x4Ext
    {

        [MI(MO.AggressiveInlining)] public static Matrix4x4 Invert(in Matrix4x4 m)
        {
            Matrix4x4.Invert(m, out var r);
            return r;
        }

        [MI(MO.AggressiveInlining)] public static Matrix4x4 FromArray(float[] values)
        {
            if (values == null)
                throw new ArgumentNullException("values");
            if (values.Length != 16)
                throw new ArgumentOutOfRangeException("values", "There must be sixteen and only sixteen input values for Matrix.");

            var m = new Matrix4x4();
            m.M11 = values[0];
            m.M12 = values[1];
            m.M13 = values[2];
            m.M14 = values[3];

            m.M21 = values[4];
            m.M22 = values[5];
            m.M23 = values[6];
            m.M24 = values[7];

            m.M31 = values[8];
            m.M32 = values[9];
            m.M33 = values[10];
            m.M34 = values[11];

            m.M41 = values[12];
            m.M42 = values[13];
            m.M43 = values[14];
            m.M44 = values[15];

            return m;
        }

        [MI(MO.AggressiveInlining)] public static void Transformation(ref Vector3 scaling, ref Quaternion rotation, ref Vector3 translation, out Matrix4x4 result)
        {
            result = Matrix4x4.CreateScale(scaling) * Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(translation);
        }
        [MI(MO.AggressiveInlining)] public static Matrix4x4 Transformation(Vector3 scaling, Quaternion rotation, Vector3 translation)
        {
            Transformation(ref scaling, ref rotation, ref translation, out var result);
            return result;
        }

        [MI(MO.AggressiveInlining)] public static void TransformCoordinate(ref Vector3 coordinate, ref Matrix4x4 transform, out Vector3 result)
        {
            Vector4 vector = default(Vector4);
            vector.X = coordinate.X * transform.M11 + coordinate.Y * transform.M21 + coordinate.Z * transform.M31 + transform.M41;
            vector.Y = coordinate.X * transform.M12 + coordinate.Y * transform.M22 + coordinate.Z * transform.M32 + transform.M42;
            vector.Z = coordinate.X * transform.M13 + coordinate.Y * transform.M23 + coordinate.Z * transform.M33 + transform.M43;
            vector.W = 1f / (coordinate.X * transform.M14 + coordinate.Y * transform.M24 + coordinate.Z * transform.M34 + transform.M44);
            result = new Vector3(vector.X * vector.W, vector.Y * vector.W, vector.Z * vector.W);
        }
        [MI(MO.AggressiveInlining)] public static Vector3 TransformCoordinate(Vector3 coordinate, Matrix4x4 transform)
        {
            TransformCoordinate(ref coordinate, ref transform, out var result);
            return result;
        }



        [MI(MO.AggressiveInlining)] public static float BicubicInterpolate(in Matrix4x4 h, float x, float y)
        {
            //TODO: improve performance by using Vector4?
	        var x1 = FloatUtil.CatmullRom(h.M11, h.M21, h.M31, h.M41, x);
            var x2 = FloatUtil.CatmullRom(h.M12, h.M22, h.M32, h.M42, x);
            var x3 = FloatUtil.CatmullRom(h.M13, h.M23, h.M33, h.M43, x);
            var x4 = FloatUtil.CatmullRom(h.M14, h.M24, h.M34, h.M44, x);
            var y1 = FloatUtil.CatmullRom(x1, x2, x3, x4, y);
	        return y1;
        }
        [MI(MO.AggressiveInlining)] public static float BicubicInterpolate(in Matrix4x4 h, float x, float y, out float dx, out float dy)
        {
            var x1 = FloatUtil.CatmullRom(h.M11, h.M21, h.M31, h.M41, x, out var dx1);
            var x2 = FloatUtil.CatmullRom(h.M12, h.M22, h.M32, h.M42, x, out var dx2);
            var x3 = FloatUtil.CatmullRom(h.M13, h.M23, h.M33, h.M43, x, out var dx3);
            var x4 = FloatUtil.CatmullRom(h.M14, h.M24, h.M34, h.M44, x, out var dx4);
            var v1 = FloatUtil.CatmullRom(x1, x2, x3, x4, y, out dy);
	        dx = FloatUtil.CatmullRom(dx1, dx2, dx3, dx4, y); //TODO: check that this is actually correct!!!!
	        return v1;
            //var x1 = FloatUtil.CatmullRom(h.M11, h.M21, h.M31, h.M41, x);
            //var x2 = FloatUtil.CatmullRom(h.M12, h.M22, h.M32, h.M42, x);
            //var x3 = FloatUtil.CatmullRom(h.M13, h.M23, h.M33, h.M43, x);
            //var x4 = FloatUtil.CatmullRom(h.M14, h.M24, h.M34, h.M44, x);
            //var y1 = FloatUtil.CatmullRom(h.M11, h.M12, h.M13, h.M14, y);
            //var y2 = FloatUtil.CatmullRom(h.M21, h.M22, h.M23, h.M24, y);
            //var y3 = FloatUtil.CatmullRom(h.M31, h.M32, h.M33, h.M34, y);
            //var y4 = FloatUtil.CatmullRom(h.M41, h.M42, h.M43, h.M44, y);
            //var v1 = FloatUtil.CatmullRom(y1, y2, y3, y4, x, out dx);
            //var v2 = FloatUtil.CatmullRom(x1, x2, x3, x4, y, out dy);
            //return v2;
        }
        [MI(MO.AggressiveInlining)] public static double BicubicInterpolate(in Matrix4x4 h, double x, double y)
        {
	        var x1 = FloatUtil.CatmullRom(h.M11, h.M21, h.M31, h.M41, x);
            var x2 = FloatUtil.CatmullRom(h.M12, h.M22, h.M32, h.M42, x);
            var x3 = FloatUtil.CatmullRom(h.M13, h.M23, h.M33, h.M43, x);
            var x4 = FloatUtil.CatmullRom(h.M14, h.M24, h.M34, h.M44, x);
            var y1 = FloatUtil.CatmullRom(x1, x2, x3, x4, y);
	        return y1;
        }
        [MI(MO.AggressiveInlining)] public static double BicubicInterpolate(in Matrix4x4 h, double x, double y, out double dx, out double dy)
        {
            var x1 = FloatUtil.CatmullRom(h.M11, h.M21, h.M31, h.M41, x, out var dx1);
            var x2 = FloatUtil.CatmullRom(h.M12, h.M22, h.M32, h.M42, x, out var dx2);
            var x3 = FloatUtil.CatmullRom(h.M13, h.M23, h.M33, h.M43, x, out var dx3);
            var x4 = FloatUtil.CatmullRom(h.M14, h.M24, h.M34, h.M44, x, out var dx4);
            var v1 = FloatUtil.CatmullRom(x1, x2, x3, x4, y, out dy);
	        dx = FloatUtil.CatmullRom(dx1, dx2, dx3, dx4, y);
	        return v1;
        }



        /// <summary>
        /// Creates a left-handed, look-at matrix.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <param name="result">When the method completes, contains the created look-at matrix.</param>
        public static void LookAtLH(ref Vector3 eye, ref Vector3 target, ref Vector3 up, out Matrix4x4 result)
        {
            Vector3 xaxis, yaxis, zaxis;
            zaxis = Vector3.Normalize(Vector3.Subtract(target, eye));
            xaxis = Vector3.Normalize(Vector3.Cross(up, zaxis));
            yaxis = Vector3.Cross(zaxis, xaxis);

            result = Matrix4x4.Identity;
            result.M11 = xaxis.X; result.M21 = xaxis.Y; result.M31 = xaxis.Z;
            result.M12 = yaxis.X; result.M22 = yaxis.Y; result.M32 = yaxis.Z;
            result.M13 = zaxis.X; result.M23 = zaxis.Y; result.M33 = zaxis.Z;

            result.M41 = Vector3.Dot(xaxis, eye);
            result.M42 = Vector3.Dot(yaxis, eye);
            result.M43 = Vector3.Dot(zaxis, eye);

            result.M41 = -result.M41;
            result.M42 = -result.M42;
            result.M43 = -result.M43;
        }

        /// <summary>
        /// Creates a left-handed, look-at matrix.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <returns>The created look-at matrix.</returns>
        public static Matrix4x4 LookAtLH(Vector3 eye, Vector3 target, Vector3 up)
        {
            Matrix4x4 result;
            LookAtLH(ref eye, ref target, ref up, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, look-at matrix.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <param name="result">When the method completes, contains the created look-at matrix.</param>
        public static void LookAtRH(ref Vector3 eye, ref Vector3 target, ref Vector3 up, out Matrix4x4 result)
        {
            Vector3 xaxis, yaxis, zaxis;
            zaxis = Vector3.Normalize(Vector3.Subtract(eye, target));
            xaxis = Vector3.Normalize(Vector3.Cross(up, zaxis));
            yaxis = Vector3.Cross(zaxis, xaxis);

            result = Matrix4x4.Identity;
            result.M11 = xaxis.X; result.M21 = xaxis.Y; result.M31 = xaxis.Z;
            result.M12 = yaxis.X; result.M22 = yaxis.Y; result.M32 = yaxis.Z;
            result.M13 = zaxis.X; result.M23 = zaxis.Y; result.M33 = zaxis.Z;

            result.M41 = Vector3.Dot(xaxis, eye);
            result.M42 = Vector3.Dot(yaxis, eye);
            result.M43 = Vector3.Dot(zaxis, eye);

            result.M41 = -result.M41;
            result.M42 = -result.M42;
            result.M43 = -result.M43;
        }

        /// <summary>
        /// Creates a right-handed, look-at matrix.
        /// </summary>
        /// <param name="eye">The position of the viewer's eye.</param>
        /// <param name="target">The camera look-at target.</param>
        /// <param name="up">The camera's up vector.</param>
        /// <returns>The created look-at matrix.</returns>
        public static Matrix4x4 LookAtRH(Vector3 eye, Vector3 target, Vector3 up)
        {
            Matrix4x4 result;
            LookAtRH(ref eye, ref target, ref up, out result);
            return result;
        }

        /// <summary>
        /// Creates a left-handed, orthographic projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void OrthoLH(float width, float height, float znear, float zfar, out Matrix4x4 result)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;

            OrthoOffCenterLH(-halfWidth, halfWidth, -halfHeight, halfHeight, znear, zfar, out result);
        }

        /// <summary>
        /// Creates a left-handed, orthographic projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 OrthoLH(float width, float height, float znear, float zfar)
        {
            Matrix4x4 result;
            OrthoLH(width, height, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, orthographic projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void OrthoRH(float width, float height, float znear, float zfar, out Matrix4x4 result)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;

            OrthoOffCenterRH(-halfWidth, halfWidth, -halfHeight, halfHeight, znear, zfar, out result);
        }

        /// <summary>
        /// Creates a right-handed, orthographic projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 OrthoRH(float width, float height, float znear, float zfar)
        {
            Matrix4x4 result;
            OrthoRH(width, height, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a left-handed, customized orthographic projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void OrthoOffCenterLH(float left, float right, float bottom, float top, float znear, float zfar, out Matrix4x4 result)
        {
            float zRange = 1.0f / (zfar - znear);

            result = Matrix4x4.Identity;
            result.M11 = 2.0f / (right - left);
            result.M22 = 2.0f / (top - bottom);
            result.M33 = zRange;
            result.M41 = (left + right) / (left - right);
            result.M42 = (top + bottom) / (bottom - top);
            result.M43 = -znear * zRange;
        }

        /// <summary>
        /// Creates a left-handed, customized orthographic projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 OrthoOffCenterLH(float left, float right, float bottom, float top, float znear, float zfar)
        {
            Matrix4x4 result;
            OrthoOffCenterLH(left, right, bottom, top, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, customized orthographic projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void OrthoOffCenterRH(float left, float right, float bottom, float top, float znear, float zfar, out Matrix4x4 result)
        {
            OrthoOffCenterLH(left, right, bottom, top, znear, zfar, out result);
            result.M33 *= -1.0f;
        }

        /// <summary>
        /// Creates a right-handed, customized orthographic projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 OrthoOffCenterRH(float left, float right, float bottom, float top, float znear, float zfar)
        {
            Matrix4x4 result;
            OrthoOffCenterRH(left, right, bottom, top, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a left-handed, perspective projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveLH(float width, float height, float znear, float zfar, out Matrix4x4 result)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;

            PerspectiveOffCenterLH(-halfWidth, halfWidth, -halfHeight, halfHeight, znear, zfar, out result);
        }

        /// <summary>
        /// Creates a left-handed, perspective projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveLH(float width, float height, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveLH(width, height, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, perspective projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveRH(float width, float height, float znear, float zfar, out Matrix4x4 result)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;

            PerspectiveOffCenterRH(-halfWidth, halfWidth, -halfHeight, halfHeight, znear, zfar, out result);
        }

        /// <summary>
        /// Creates a right-handed, perspective projection matrix.
        /// </summary>
        /// <param name="width">Width of the viewing volume.</param>
        /// <param name="height">Height of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveRH(float width, float height, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveRH(width, height, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a left-handed, perspective projection matrix based on a field of view.
        /// </summary>
        /// <param name="fov">Field of view in the y direction, in radians.</param>
        /// <param name="aspect">Aspect ratio, defined as view space width divided by height.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveFovLH(float fov, float aspect, float znear, float zfar, out Matrix4x4 result)
        {
            float yScale = (float)(1.0f / Math.Tan(fov * 0.5f));
            float q = zfar / (zfar - znear);

            result = new Matrix4x4();
            result.M11 = yScale / aspect;
            result.M22 = yScale;
            result.M33 = q;
            result.M34 = 1.0f;
            result.M43 = -q * znear;
        }

        /// <summary>
        /// Creates a left-handed, perspective projection matrix based on a field of view.
        /// </summary>
        /// <param name="fov">Field of view in the y direction, in radians.</param>
        /// <param name="aspect">Aspect ratio, defined as view space width divided by height.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveFovLH(float fov, float aspect, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveFovLH(fov, aspect, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, perspective projection matrix based on a field of view.
        /// </summary>
        /// <param name="fov">Field of view in the y direction, in radians.</param>
        /// <param name="aspect">Aspect ratio, defined as view space width divided by height.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveFovRH(float fov, float aspect, float znear, float zfar, out Matrix4x4 result)
        {
            float yScale = (float)(1.0f / Math.Tan(fov * 0.5f));
            float q = zfar / (znear - zfar);

            result = new Matrix4x4();
            result.M11 = yScale / aspect;
            result.M22 = yScale;
            result.M33 = q;
            result.M34 = -1.0f;
            result.M43 = q * znear;
        }

        /// <summary>
        /// Creates a right-handed, perspective projection matrix based on a field of view.
        /// </summary>
        /// <param name="fov">Field of view in the y direction, in radians.</param>
        /// <param name="aspect">Aspect ratio, defined as view space width divided by height.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveFovRH(float fov, float aspect, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveFovRH(fov, aspect, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a left-handed, customized perspective projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveOffCenterLH(float left, float right, float bottom, float top, float znear, float zfar, out Matrix4x4 result)
        {
            float zRange = zfar / (zfar - znear);

            result = new Matrix4x4();
            result.M11 = 2.0f * znear / (right - left);
            result.M22 = 2.0f * znear / (top - bottom);
            result.M31 = (left + right) / (left - right);
            result.M32 = (top + bottom) / (bottom - top);
            result.M33 = zRange;
            result.M34 = 1.0f;
            result.M43 = -znear * zRange;
        }

        /// <summary>
        /// Creates a left-handed, customized perspective projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveOffCenterLH(float left, float right, float bottom, float top, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveOffCenterLH(left, right, bottom, top, znear, zfar, out result);
            return result;
        }

        /// <summary>
        /// Creates a right-handed, customized perspective projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <param name="result">When the method completes, contains the created projection matrix.</param>
        public static void PerspectiveOffCenterRH(float left, float right, float bottom, float top, float znear, float zfar, out Matrix4x4 result)
        {
            PerspectiveOffCenterLH(left, right, bottom, top, znear, zfar, out result);
            result.M31 *= -1.0f;
            result.M32 *= -1.0f;
            result.M33 *= -1.0f;
            result.M34 *= -1.0f;
        }

        /// <summary>
        /// Creates a right-handed, customized perspective projection matrix.
        /// </summary>
        /// <param name="left">Minimum x-value of the viewing volume.</param>
        /// <param name="right">Maximum x-value of the viewing volume.</param>
        /// <param name="bottom">Minimum y-value of the viewing volume.</param>
        /// <param name="top">Maximum y-value of the viewing volume.</param>
        /// <param name="znear">Minimum z-value of the viewing volume.</param>
        /// <param name="zfar">Maximum z-value of the viewing volume.</param>
        /// <returns>The created projection matrix.</returns>
        public static Matrix4x4 PerspectiveOffCenterRH(float left, float right, float bottom, float top, float znear, float zfar)
        {
            Matrix4x4 result;
            PerspectiveOffCenterRH(left, right, bottom, top, znear, zfar, out result);
            return result;
        }

    }

}
