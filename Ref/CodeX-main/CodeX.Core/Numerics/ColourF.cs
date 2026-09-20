//dexy: ported from SharpDX to System.Numerics and fixed spelling (was: Color4)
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
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SharpDX.Mathematics.Interop;

namespace CodeX.Core.Numerics
{
    /// <summary>
    /// Represents a colour in the form of rgba.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct ColourF : IEquatable<ColourF>, IFormattable
    {
        private const string toStringFormat = "Alpha:{0} Red:{1} Green:{2} Blue:{3}";

        /// <summary>
        /// The Black colour (0, 0, 0, 1).
        /// </summary>
        public static readonly ColourF Black = new ColourF(0.0f, 0.0f, 0.0f, 1.0f);

        /// <summary>
        /// The White colour (1, 1, 1, 1).
        /// </summary>
        public static readonly ColourF White = new ColourF(1.0f, 1.0f, 1.0f, 1.0f);

        /// <summary>
        /// The red component of the colour.
        /// </summary>
        public float Red;

        /// <summary>
        /// The green component of the colour.
        /// </summary>
        public float Green;

        /// <summary>
        /// The blue component of the colour.
        /// </summary>
        public float Blue;

        /// <summary>
        /// The alpha component of the colour.
        /// </summary>
        public float Alpha;

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="value">The value that will be assigned to all components.</param>
        public ColourF(float value)
        {
            Alpha = Red = Green = Blue = value;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        public ColourF(float red, float green, float blue, float alpha)
        {
            Red = red;
            Green = green;
            Blue = blue;
            Alpha = alpha;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="value">The red, green, blue, and alpha components of the colour.</param>
        public ColourF(Vector4 value)
        {
            Red = value.X;
            Green = value.Y;
            Blue = value.Z;
            Alpha = value.W;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="value">The red, green, and blue components of the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        public ColourF(Vector3 value, float alpha)
        {
            Red = value.X;
            Green = value.Y;
            Blue = value.Z;
            Alpha = alpha;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="rgba">A packed integer containing all four colour components in RGBA order.</param>
        public ColourF(uint rgba)
        {
            Alpha = ((rgba >> 24) & 255) / 255.0f;
            Blue = ((rgba >> 16) & 255) / 255.0f;
            Green = ((rgba >> 8) & 255) / 255.0f;
            Red = (rgba & 255) / 255.0f;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="rgba">A packed integer containing all four colour components in RGBA order.</param>
        public ColourF(int rgba)
        {
            Alpha = ((rgba >> 24) & 255) / 255.0f;
            Blue = ((rgba >> 16) & 255) / 255.0f;
            Green = ((rgba >> 8) & 255) / 255.0f;
            Red = (rgba & 255) / 255.0f;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="values">The values to assign to the red, green, blue, and alpha components of the colour. This must be an array with four elements.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="values"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="values"/> contains more or less than four elements.</exception>
        public ColourF(float[] values)
        {
            if (values == null)
                throw new ArgumentNullException("values");
            if (values.Length != 4)
                throw new ArgumentOutOfRangeException("values", "There must be four and only four input values for Colour4.");

            Red = values[0];
            Green = values[1];
            Blue = values[2];
            Alpha = values[3];
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ColourF"/> struct.
        /// </summary>
        /// <param name="colour"><see cref="Colour3"/> used to initialize the colour.</param>
        //public Colour4(Colour3 colour)
        //{
        //    Red = colour.Red;
        //    Green = colour.Green;
        //    Blue = colour.Blue;
        //    Alpha = 1.0f;
        //}

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour4"/> struct.
        /// </summary>
        /// <param name="colour"><see cref="Colour3"/> used to initialize the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        //public Colour4(Colour3 colour, float alpha)
        //{
        //    Red = colour.Red;
        //    Green = colour.Green;
        //    Blue = colour.Blue;
        //    Alpha = alpha;
        //}

        /// <summary>
        /// Gets or sets the component at the specified index.
        /// </summary>
        /// <value>The value of the red, green, blue, and alpha components, depending on the index.</value>
        /// <param name="index">The index of the component to access. Use 0 for the alpha component, 1 for the red component, 2 for the green component, and 3 for the blue component.</param>
        /// <returns>The value of the component at the specified index.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown when the <paramref name="index"/> is out of the range [0, 3].</exception>
        public float this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return Red;
                    case 1: return Green;
                    case 2: return Blue;
                    case 3: return Alpha;
                }

                throw new ArgumentOutOfRangeException("index", "Indices for Colour4 run from 0 to 3, inclusive.");
            }

            set
            {
                switch (index)
                {
                    case 0: Red = value; break;
                    case 1: Green = value; break;
                    case 2: Blue = value; break;
                    case 3: Alpha = value; break;
                    default: throw new ArgumentOutOfRangeException("index", "Indices for Colour4 run from 0 to 3, inclusive.");
                }
            }
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public int ToBgra()
        {
            uint a = (uint)(Alpha * 255.0f) & 255;
            uint r = (uint)(Red * 255.0f) & 255;
            uint g = (uint)(Green * 255.0f) & 255;
            uint b = (uint)(Blue * 255.0f) & 255;

            uint value = b;
            value |= g << 8;
            value |= r << 16;
            value |= a << 24;

            return (int)value;
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public void ToBgra(out byte r, out byte g, out byte b, out byte a)
        {
            a = (byte)(Alpha * 255.0f);
            r = (byte)(Red * 255.0f);
            g = (byte)(Green * 255.0f);
            b = (byte)(Blue * 255.0f);
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public int ToRgba()
        {
            uint a = (uint)(Alpha * 255.0f) & 255;
            uint r = (uint)(Red * 255.0f) & 255;
            uint g = (uint)(Green * 255.0f) & 255;
            uint b = (uint)(Blue * 255.0f) & 255;

            uint value = r;
            value |= g << 8;
            value |= b << 16;
            value |= a << 24;

            return (int)value;
        }

        /// <summary>
        /// Converts the colour into a three component vector.
        /// </summary>
        /// <returns>A three component vector containing the red, green, and blue components of the colour.</returns>
        public Vector3 ToVector3()
        {
            return new Vector3(Red, Green, Blue);
        }

        /// <summary>
        /// Converts the colour into a four component vector.
        /// </summary>
        /// <returns>A four component vector containing all four colour components.</returns>
        public Vector4 ToVector4()
        {
            return new Vector4(Red, Green, Blue, Alpha);
        }

        /// <summary>
        /// Creates an array containing the elements of the colour.
        /// </summary>
        /// <returns>A four-element array containing the components of the colour.</returns>
        public float[] ToArray()
        {
            return new float[] { Red, Green, Blue, Alpha };
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <param name="result">When the method completes, completes the sum of the two colours.</param>
        public static void Add(ref ColourF left, ref ColourF right, out ColourF result)
        {
            result.Alpha = left.Alpha + right.Alpha;
            result.Red = left.Red + right.Red;
            result.Green = left.Green + right.Green;
            result.Blue = left.Blue + right.Blue;
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <returns>The sum of the two colours.</returns>
        public static ColourF Add(ColourF left, ColourF right)
        {
            return new ColourF(left.Red + right.Red, left.Green + right.Green, left.Blue + right.Blue, left.Alpha + right.Alpha);
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract.</param>
        /// <param name="result">WHen the method completes, contains the difference of the two colours.</param>
        public static void Subtract(ref ColourF left, ref ColourF right, out ColourF result)
        {
            result.Alpha = left.Alpha - right.Alpha;
            result.Red = left.Red - right.Red;
            result.Green = left.Green - right.Green;
            result.Blue = left.Blue - right.Blue;
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract</param>
        /// <returns>The difference of the two colours.</returns>
        public static ColourF Subtract(ColourF left, ColourF right)
        {
            return new ColourF(left.Red - right.Red, left.Green - right.Green, left.Blue - right.Blue, left.Alpha - right.Alpha);
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <param name="result">When the method completes, contains the modulated colour.</param>
        public static void Modulate(ref ColourF left, ref ColourF right, out ColourF result)
        {
            result.Alpha = left.Alpha * right.Alpha;
            result.Red = left.Red * right.Red;
            result.Green = left.Green * right.Green;
            result.Blue = left.Blue * right.Blue;
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <returns>The modulated colour.</returns>
        public static ColourF Modulate(ColourF left, ColourF right)
        {
            return new ColourF(left.Red * right.Red, left.Green * right.Green, left.Blue * right.Blue, left.Alpha * right.Alpha);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The colour to scale.</param>
        /// <param name="scale">The amount by which to scale.</param>
        /// <param name="result">When the method completes, contains the scaled colour.</param>
        public static void Scale(ref ColourF value, float scale, out ColourF result)
        {
            result.Alpha = value.Alpha * scale;
            result.Red = value.Red * scale;
            result.Green = value.Green * scale;
            result.Blue = value.Blue * scale;
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The colour to scale.</param>
        /// <param name="scale">The amount by which to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static ColourF Scale(ColourF value, float scale)
        {
            return new ColourF(value.Red * scale, value.Green * scale, value.Blue * scale, value.Alpha * scale);
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <param name="result">When the method completes, contains the negated colour.</param>
        public static void Negate(ref ColourF value, out ColourF result)
        {
            result.Alpha = 1.0f - value.Alpha;
            result.Red = 1.0f - value.Red;
            result.Green = 1.0f - value.Green;
            result.Blue = 1.0f - value.Blue;
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <returns>The negated colour.</returns>
        public static ColourF Negate(ColourF value)
        {
            return new ColourF(1.0f - value.Red, 1.0f - value.Green, 1.0f - value.Blue, 1.0f - value.Alpha);
        }

        /// <summary>
        /// Restricts a value to be within a specified range.
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum value.</param>
        /// <param name="max">The maximum value.</param>
        /// <param name="result">When the method completes, contains the clamped value.</param>
        public static void Clamp(ref ColourF value, ref ColourF min, ref ColourF max, out ColourF result)
        {
            float alpha = value.Alpha;
            alpha = (alpha > max.Alpha) ? max.Alpha : alpha;
            alpha = (alpha < min.Alpha) ? min.Alpha : alpha;

            float red = value.Red;
            red = (red > max.Red) ? max.Red : red;
            red = (red < min.Red) ? min.Red : red;

            float green = value.Green;
            green = (green > max.Green) ? max.Green : green;
            green = (green < min.Green) ? min.Green : green;

            float blue = value.Blue;
            blue = (blue > max.Blue) ? max.Blue : blue;
            blue = (blue < min.Blue) ? min.Blue : blue;

            result = new ColourF(red, green, blue, alpha);
        }

        /// <summary>
        /// Restricts a value to be within a specified range.
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum value.</param>
        /// <param name="max">The maximum value.</param>
        /// <returns>The clamped value.</returns>
        public static ColourF Clamp(ColourF value, ColourF min, ColourF max)
        {
            ColourF result;
            Clamp(ref value, ref min, ref max, out result);
            return result;
        }

        /// <summary>
        /// Performs a linear interpolation between two colours.
        /// </summary>
        /// <param name="start">Start colour.</param>
        /// <param name="end">End colour.</param>
        /// <param name="amount">Value between 0 and 1 indicating the weight of <paramref name="end"/>.</param>
        /// <param name="result">When the method completes, contains the linear interpolation of the two colours.</param>
        /// <remarks>
        /// Passing <paramref name="amount"/> a value of 0 will cause <paramref name="start"/> to be returned; a value of 1 will cause <paramref name="end"/> to be returned. 
        /// </remarks>
        public static void Lerp(ref ColourF start, ref ColourF end, float amount, out ColourF result)
        {
            result.Red = FloatUtil.Lerp(start.Red, end.Red, amount);
            result.Green = FloatUtil.Lerp(start.Green, end.Green, amount);
            result.Blue = FloatUtil.Lerp(start.Blue, end.Blue, amount);
            result.Alpha = FloatUtil.Lerp(start.Alpha, end.Alpha, amount);
        }

        /// <summary>
        /// Performs a linear interpolation between two colours.
        /// </summary>
        /// <param name="start">Start colour.</param>
        /// <param name="end">End colour.</param>
        /// <param name="amount">Value between 0 and 1 indicating the weight of <paramref name="end"/>.</param>
        /// <returns>The linear interpolation of the two colours.</returns>
        /// <remarks>
        /// Passing <paramref name="amount"/> a value of 0 will cause <paramref name="start"/> to be returned; a value of 1 will cause <paramref name="end"/> to be returned. 
        /// </remarks>
        public static ColourF Lerp(ColourF start, ColourF end, float amount)
        {
            ColourF result;
            Lerp(ref start, ref end, amount, out result);
            return result;
        }

        /// <summary>
        /// Performs a cubic interpolation between two colours.
        /// </summary>
        /// <param name="start">Start colour.</param>
        /// <param name="end">End colour.</param>
        /// <param name="amount">Value between 0 and 1 indicating the weight of <paramref name="end"/>.</param>
        /// <param name="result">When the method completes, contains the cubic interpolation of the two colours.</param>
        public static void SmoothStep(ref ColourF start, ref ColourF end, float amount, out ColourF result)
        {
            amount = FloatUtil.SmoothStep(amount);
            Lerp(ref start, ref end, amount, out result);
        }

        /// <summary>
        /// Performs a cubic interpolation between two colours.
        /// </summary>
        /// <param name="start">Start colour.</param>
        /// <param name="end">End colour.</param>
        /// <param name="amount">Value between 0 and 1 indicating the weight of <paramref name="end"/>.</param>
        /// <returns>The cubic interpolation of the two colours.</returns>
        public static ColourF SmoothStep(ColourF start, ColourF end, float amount)
        {
            ColourF result;
            SmoothStep(ref start, ref end, amount, out result);
            return result;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <param name="result">When the method completes, contains an new colour composed of the largest components of the source colours.</param>
        public static void Max(ref ColourF left, ref ColourF right, out ColourF result)
        {
            result.Alpha = (left.Alpha > right.Alpha) ? left.Alpha : right.Alpha;
            result.Red = (left.Red > right.Red) ? left.Red : right.Red;
            result.Green = (left.Green > right.Green) ? left.Green : right.Green;
            result.Blue = (left.Blue > right.Blue) ? left.Blue : right.Blue;
        }

        /// <summary>
        /// Returns a colour containing the largest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <returns>A colour containing the largest components of the source colours.</returns>
        public static ColourF Max(ColourF left, ColourF right)
        {
            ColourF result;
            Max(ref left, ref right, out result);
            return result;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <param name="result">When the method completes, contains an new colour composed of the smallest components of the source colours.</param>
        public static void Min(ref ColourF left, ref ColourF right, out ColourF result)
        {
            result.Alpha = (left.Alpha < right.Alpha) ? left.Alpha : right.Alpha;
            result.Red = (left.Red < right.Red) ? left.Red : right.Red;
            result.Green = (left.Green < right.Green) ? left.Green : right.Green;
            result.Blue = (left.Blue < right.Blue) ? left.Blue : right.Blue;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <returns>A colour containing the smallest components of the source colours.</returns>
        public static ColourF Min(ColourF left, ColourF right)
        {
            ColourF result;
            Min(ref left, ref right, out result);
            return result;
        }

        /// <summary>
        /// Adjusts the contrast of a colour.
        /// </summary>
        /// <param name="value">The colour whose contrast is to be adjusted.</param>
        /// <param name="contrast">The amount by which to adjust the contrast.</param>
        /// <param name="result">When the method completes, contains the adjusted colour.</param>
        public static void AdjustContrast(ref ColourF value, float contrast, out ColourF result)
        {
            result.Alpha = value.Alpha;
            result.Red = 0.5f + contrast * (value.Red - 0.5f);
            result.Green = 0.5f + contrast * (value.Green - 0.5f);
            result.Blue = 0.5f + contrast * (value.Blue - 0.5f);
        }

        /// <summary>
        /// Adjusts the contrast of a colour.
        /// </summary>
        /// <param name="value">The colour whose contrast is to be adjusted.</param>
        /// <param name="contrast">The amount by which to adjust the contrast.</param>
        /// <returns>The adjusted colour.</returns>
        public static ColourF AdjustContrast(ColourF value, float contrast)
        {
            return new ColourF(
                0.5f + contrast * (value.Red - 0.5f),
                0.5f + contrast * (value.Green - 0.5f),
                0.5f + contrast * (value.Blue - 0.5f),
                value.Alpha);
        }

        /// <summary>
        /// Adjusts the saturation of a colour.
        /// </summary>
        /// <param name="value">The colour whose saturation is to be adjusted.</param>
        /// <param name="saturation">The amount by which to adjust the saturation.</param>
        /// <param name="result">When the method completes, contains the adjusted colour.</param>
        public static void AdjustSaturation(ref ColourF value, float saturation, out ColourF result)
        {
            float grey = value.Red * 0.2125f + value.Green * 0.7154f + value.Blue * 0.0721f;

            result.Alpha = value.Alpha;
            result.Red = grey + saturation * (value.Red - grey);
            result.Green = grey + saturation * (value.Green - grey);
            result.Blue = grey + saturation * (value.Blue - grey);
        }

        /// <summary>
        /// Adjusts the saturation of a colour.
        /// </summary>
        /// <param name="value">The colour whose saturation is to be adjusted.</param>
        /// <param name="saturation">The amount by which to adjust the saturation.</param>
        /// <returns>The adjusted colour.</returns>
        public static ColourF AdjustSaturation(ColourF value, float saturation)
        {
            float grey = value.Red * 0.2125f + value.Green * 0.7154f + value.Blue * 0.0721f;

            return new ColourF(
                grey + saturation * (value.Red - grey),
                grey + saturation * (value.Green - grey),
                grey + saturation * (value.Blue - grey),
                value.Alpha);
        }

        /// <summary>
        /// Computes the premultiplied value of the provided colour.
        /// </summary>
        /// <param name="value">The non-premultiplied value.</param>
        /// <param name="result">The premultiplied result.</param>
        public static void Premultiply(ref ColourF value, out ColourF result)
        {
            result.Alpha = value.Alpha;
            result.Red = value.Red * value.Alpha;
            result.Green = value.Green * value.Alpha;
            result.Blue = value.Blue * value.Alpha;
        }

        /// <summary>
        /// Computes the premultiplied value of the provided colour.
        /// </summary>
        /// <param name="value">The non-premultiplied value.</param>
        /// <returns>The premultiplied result.</returns>
        public static ColourF Premultiply(ColourF value)
        {
            ColourF result;
            Premultiply(ref value, out result);
            return result;
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <returns>The sum of the two colours.</returns>
        public static ColourF operator +(ColourF left, ColourF right)
        {
            return new ColourF(left.Red + right.Red, left.Green + right.Green, left.Blue + right.Blue, left.Alpha + right.Alpha);
        }

        /// <summary>
        /// Assert a colour (return it unchanged).
        /// </summary>
        /// <param name="value">The colour to assert (unchanged).</param>
        /// <returns>The asserted (unchanged) colour.</returns>
        public static ColourF operator +(ColourF value)
        {
            return value;
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract.</param>
        /// <returns>The difference of the two colours.</returns>
        public static ColourF operator -(ColourF left, ColourF right)
        {
            return new ColourF(left.Red - right.Red, left.Green - right.Green, left.Blue - right.Blue, left.Alpha - right.Alpha);
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <returns>A negated colour.</returns>
        public static ColourF operator -(ColourF value)
        {
            return new ColourF(-value.Red, -value.Green, -value.Blue, -value.Alpha);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="scale">The factor by which to scale the colour.</param>
        /// <param name="value">The colour to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static ColourF operator *(float scale, ColourF value)
        {
            return new ColourF(value.Red * scale, value.Green * scale, value.Blue * scale, value.Alpha * scale);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The factor by which to scale the colour.</param>
        /// <param name="scale">The colour to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static ColourF operator *(ColourF value, float scale)
        {
            return new ColourF(value.Red * scale, value.Green * scale, value.Blue * scale, value.Alpha * scale);
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <returns>The modulated colour.</returns>
        public static ColourF operator *(ColourF left, ColourF right)
        {
            return new ColourF(left.Red * right.Red, left.Green * right.Green, left.Blue * right.Blue, left.Alpha * right.Alpha);
        }

        /// <summary>
        /// Tests for equality between two objects.
        /// </summary>
        /// <param name="left">The first value to compare.</param>
        /// <param name="right">The second value to compare.</param>
        /// <returns><c>true</c> if <paramref name="left"/> has the same value as <paramref name="right"/>; otherwise, <c>false</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(ColourF left, ColourF right)
        {
            return left.Equals(ref right);
        }

        /// <summary>
        /// Tests for inequality between two objects.
        /// </summary>
        /// <param name="left">The first value to compare.</param>
        /// <param name="right">The second value to compare.</param>
        /// <returns><c>true</c> if <paramref name="left"/> has a different value than <paramref name="right"/>; otherwise, <c>false</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(ColourF left, ColourF right)
        {
            return !left.Equals(ref right);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="ColourF"/> to <see cref="Colour3"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        //public static explicit operator Colour3(Colour4 value)
        //{
        //    return new Colour3(value.Red, value.Green, value.Blue);
        //}

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour4"/> to <see cref="Vector3"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Vector3(ColourF value)
        {
            return new Vector3(value.Red, value.Green, value.Blue);
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="ColourF"/> to <see cref="Vector4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static implicit operator Vector4(ColourF value)
        {
            return new Vector4(value.Red, value.Green, value.Blue, value.Alpha);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector3"/> to <see cref="ColourF"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator ColourF(Vector3 value)
        {
            return new ColourF(value.X, value.Y, value.Z, 1.0f);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector4"/> to <see cref="ColourF"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator ColourF(Vector4 value)
        {
            return new ColourF(value.X, value.Y, value.Z, value.W);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector3"/> to <see cref="ColourF"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        //public static explicit operator Colour4(ColourBGRA value)
        //{
        //    return new Colour4(value.R, value.G, value.B, value.A);
        //}

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector4"/> to <see cref="Colour4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        //public static explicit operator ColourBGRA(Colour4 value)
        //{
        //    return new ColourBGRA(value.Red, value.Green, value.Blue, value.Alpha);
        //}

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour4"/> to <see cref="System.Int32"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>
        /// The result of the conversion.
        /// </returns>
        public static explicit operator int(ColourF value)
        {
            return value.ToRgba();
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="System.Int32"/> to <see cref="ColourF"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>
        /// The result of the conversion.
        /// </returns>
        public static explicit operator ColourF(int value)
        {
            return new ColourF(value);
        }

        /// <summary>
        /// Returns a <see cref="System.String"/> that represents this instance.
        /// </summary>
        /// <returns>
        /// A <see cref="System.String"/> that represents this instance.
        /// </returns>
        public override string ToString()
        {
            return ToString(CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Returns a <see cref="System.String"/> that represents this instance.
        /// </summary>
        /// <param name="format">The format to apply to each channel (float).</param>
        /// <returns>
        /// A <see cref="System.String"/> that represents this instance.
        /// </returns>
        public string ToString(string format)
        {
            return ToString(format, CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Returns a <see cref="System.String"/> that represents this instance.
        /// </summary>
        /// <param name="formatProvider">The format provider.</param>
        /// <returns>
        /// A <see cref="System.String"/> that represents this instance.
        /// </returns>
        public string ToString(IFormatProvider formatProvider)
        {
            return string.Format(formatProvider, toStringFormat, Alpha, Red, Green, Blue);
        }

        /// <summary>
        /// Returns a <see cref="System.String"/> that represents this instance.
        /// </summary>
        /// <param name="format">The format to apply to each channel (float).</param>
        /// <param name="formatProvider">The format provider.</param>
        /// <returns>
        /// A <see cref="System.String"/> that represents this instance.
        /// </returns>
        public string ToString(string format, IFormatProvider formatProvider)
        {
            if (format == null)
                return ToString(formatProvider);

            return string.Format(formatProvider,
                                 toStringFormat,
                                 Alpha.ToString(format, formatProvider),
                                 Red.ToString(format, formatProvider),
                                 Green.ToString(format, formatProvider),
                                 Blue.ToString(format, formatProvider));
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table. 
        /// </returns>
        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = Red.GetHashCode();
                hashCode = (hashCode * 397) ^ Green.GetHashCode();
                hashCode = (hashCode * 397) ^ Blue.GetHashCode();
                hashCode = (hashCode * 397) ^ Alpha.GetHashCode();
                return hashCode;
            }
        }

        /// <summary>
        /// Determines whether the specified <see cref="ColourF"/> is equal to this instance.
        /// </summary>
        /// <param name="other">The <see cref="ColourF"/> to compare with this instance.</param>
        /// <returns>
        /// <c>true</c> if the specified <see cref="ColourF"/> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(ref ColourF other)
        {
            return Alpha == other.Alpha && Red == other.Red && Green == other.Green && Blue == other.Blue;
        }

        /// <summary>
        /// Determines whether the specified <see cref="ColourF"/> is equal to this instance.
        /// </summary>
        /// <param name="other">The <see cref="ColourF"/> to compare with this instance.</param>
        /// <returns>
        /// <c>true</c> if the specified <see cref="ColourF"/> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(ColourF other)
        {
            return Equals(ref other);
        }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object"/> is equal to this instance.
        /// </summary>
        /// <param name="value">The <see cref="System.Object"/> to compare with this instance.</param>
        /// <returns>
        /// <c>true</c> if the specified <see cref="System.Object"/> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object value)
        {
            if (!(value is ColourF))
                return false;

            var strongValue = (ColourF)value;
            return Equals(ref strongValue);
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="ColourF"/> to <see cref="RawColor4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public unsafe static implicit operator RawColor4(ColourF value)
        {
            return *(RawColor4*)&value;
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="RawColor4"/> to <see cref="ColourF"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public unsafe static implicit operator ColourF(RawColor4 value)
        {
            return *(ColourF*)&value;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ColourF FromHSB(float hue, float saturation, float brightness, float alpha = 1.0f)
        {
            var h = Math.Max(0, Math.Min(360.0f, hue));
            var s = Math.Max(0, Math.Min(1.0f, saturation));
            var b = Math.Max(0, Math.Min(1.0f, brightness));
            var a = Math.Max(0, Math.Min(1.0f, alpha));
            if (Math.Abs(s) < 1e-6f) return new ColourF(b, b, b, a);
            var sectorPos = h / 60.0f; // the argb wheel consists of 6 sectors. Figure out which sector you're in.
            var sectorNum = (int)MathF.Floor(sectorPos);
            var sectorFrac = sectorPos - sectorNum;
            var p = b * (1.0f - s); // calculate values for the three axes of the argb.
            var q = b * (1.0f - (s * sectorFrac));
            var t = b * (1.0f - (s * (1.0f - sectorFrac)));
            switch (sectorNum) // assign the fractional colors to r, g, and b based on the sector the angle is in.
            {
                case 0: return new ColourF(b, t, p, a);
                case 1: return new ColourF(q, b, p, a);
                case 2: return new ColourF(p, b, t, a);
                case 3: return new ColourF(p, q, b, a);
                case 4: return new ColourF(t, p, b, a);
                case 5: return new ColourF(b, p, q, a);
            }
            return new ColourF(b, t, p, a);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ColourF FromHSL(float hue, float saturation, float lightness, float alpha = 1.0f)
        {
            var h = Math.Max(0, Math.Min(360.0f, hue));
            var s = Math.Max(0, Math.Min(1.0f, saturation));
            var l = Math.Max(0, Math.Min(1.0f, lightness));
            var a = Math.Max(0, Math.Min(1.0f, alpha));
            if (Math.Abs(s) < 1e-6f) return new ColourF(l, l, l, a);
            var q = (l < 0.5f) ? (l * (1 + s)) : ((l + s) - (l * s));
            var p = (2 * l) - q;
            var hk = h / 360.0f;
            var one3 = 1.0f / 3.0f;
            var two3 = 2.0f / 3.0f;
            var r = hk + one3;
            var g = hk;
            var b = hk - one3;
            if (r < 0) r += 1;
            if (r > 1) r -= 1;
            if (g < 0) g += 1;
            if (g > 1) g -= 1;
            if (b < 0) b += 1;
            if (b > 1) b -= 1;
            r = ((r * 6) < 1) ? p + ((q - p) * 6 * r) :
                ((r * 2) < 1) ? q :
                ((r * 3) < 2) ? p + ((q - p) * (two3 - r) * 6) : p;
            g = ((g * 6) < 1) ? p + ((q - p) * 6 * g) :
                ((g * 2) < 1) ? q :
                ((g * 3) < 2) ? p + ((q - p) * (two3 - g) * 6) : p;
            b = ((b * 6) < 1) ? p + ((q - p) * 6 * b) :
                ((b * 2) < 1) ? q :
                ((b * 3) < 2) ? p + ((q - p) * (two3 - b) * 6) : p;
            return new ColourF(r, g, b, alpha);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 ToHSB()
        {
            var r = Red;
            var g = Green;
            var b = Blue;
            var max = Math.Max(Math.Max(r, g), b);
            var min = Math.Min(Math.Min(r, g), b);
            var rng = max - min;
            var h = (Math.Abs(rng) < 1e-6f) ? 0 :
                    (Math.Abs(max - r) < 1e-6f) ?
                        ((60 * (g - b)) / rng) + ((g >= b) ? 0 : 360) :
                    (Math.Abs(max - g) < 1e-6f) ?
                        ((60 * (b - r)) / rng) + 120 :
                    (Math.Abs(max - b) < 1e-6f) ?
                        ((60 * (r - g)) / rng) + 240 : 0;
            var s = (Math.Abs(max) < 1e-6f) ? 0 : 1 - (min / max);
            return new Vector3(FloatUtil.Clamp(h, 0, 360), FloatUtil.Saturate(s), FloatUtil.Saturate(max));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 ToHSL()
        {
            var r = Red;
            var g = Green;
            var b = Blue;
            var max = Math.Max(Math.Max(r, g), b);
            var min = Math.Min(Math.Min(r, g), b);
            var rng = max - min;
            var tot = max + min;
            var h = (Math.Abs(rng) < 1e-6f) ? 0 :
                    (Math.Abs(max - r) < 1e-6f) ?
                        ((60 * (g - b)) / rng) + ((g >= b) ? 0 : 360) :
                    (Math.Abs(max - g) < 1e-6f) ?
                        ((60 * (b - r)) / rng) + 120 :
                    (Math.Abs(max - b) < 1e-6f) ?
                        ((60 * (r - g)) / rng) + 240 : 0;
            var l = tot / 2;
            var s = ((Math.Abs(l) < 1e-6f) || (Math.Abs(rng) < 1e-6f)) ? 0 :
                    ((l > 0) && (l <= 0.5f)) ? rng / tot :
                    (l > 0.5f) ? rng / (2 - tot) : 0;
            return new Vector3(FloatUtil.Clamp(h, 0, 360), FloatUtil.Saturate(s), FloatUtil.Saturate(max));
        }

    }
}
