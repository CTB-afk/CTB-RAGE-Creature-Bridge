//dexy: ported from SharpDX to System.Numerics and fixed spelling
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

using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SharpDX.Mathematics.Interop;

namespace CodeX.Core.Numerics
{
    /// <summary>
    /// Represents a 32-bit colour (4 bytes) in the form of RGBA (in byte order: R, G, B, A).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Size = 4)]
    public struct Colour : IEquatable<Colour>, IFormattable
    {
        private const string toStringFormat = "A:{0} R:{1} G:{2} B:{3}";

        /// <summary>
        /// The red component of the colour.
        /// </summary>
        public byte R;

        /// <summary>
        /// The green component of the colour.
        /// </summary>
        public byte G;

        /// <summary>
        /// The blue component of the colour.
        /// </summary>
        public byte B;

        /// <summary>
        /// The alpha component of the colour.
        /// </summary>
        public byte A;

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="value">The value that will be assigned to all components.</param>
        public Colour(byte value)
        {
            A = R = G = B = value;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="value">The value that will be assigned to all components.</param>
        public Colour(float value)
        {
            A = R = G = B = ToByte(value);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        public Colour(byte red, byte green, byte blue, byte alpha)
        {
            R = red;
            G = green;
            B = blue;
            A = alpha;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.  Alpha is set to 255.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        public Colour(byte red, byte green, byte blue)
        {
            R = red;
            G = green;
            B = blue;
            A = 255;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.  Passed values are clamped within byte range.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        /// <param name="alpha">The alpha component of the colour</param>
        public Colour(int red, int green, int blue, int alpha)
        {
            R = ToByte(red);
            G = ToByte(green);
            B = ToByte(blue);
            A = ToByte(alpha);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.  Alpha is set to 255.  Passed values are clamped within byte range.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        public Colour(int red, int green, int blue)
            : this(red, green, blue, 255) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        public Colour(float red, float green, float blue, float alpha)
        {
            R = ToByte(red);
            G = ToByte(green);
            B = ToByte(blue);
            A = ToByte(alpha);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.  Alpha is set to 255.
        /// </summary>
        /// <param name="red">The red component of the colour.</param>
        /// <param name="green">The green component of the colour.</param>
        /// <param name="blue">The blue component of the colour.</param>
        public Colour(float red, float green, float blue)
        {
            R = ToByte(red);
            G = ToByte(green);
            B = ToByte(blue);
            A = 255;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="value">The red, green, blue, and alpha components of the colour.</param>
        public Colour(Vector4 value)
        {
            R = ToByte(value.X);
            G = ToByte(value.Y);
            B = ToByte(value.Z);
            A = ToByte(value.W);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="value">The red, green, and blue components of the colour.</param>
        /// <param name="alpha">The alpha component of the colour.</param>
        public Colour(Vector3 value, float alpha)
        {
            R = ToByte(value.X);
            G = ToByte(value.Y);
            B = ToByte(value.Z);
            A = ToByte(alpha);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct. Alpha is set to 255.
        /// </summary>
        /// <param name="value">The red, green, and blue components of the colour.</param>
        public Colour(Vector3 value)
        {
            R = ToByte(value.X);
            G = ToByte(value.Y);
            B = ToByte(value.Z);
            A = 255;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="rgba">A packed integer containing all four colour components in RGBA order.</param>
        public Colour(uint rgba)
        {
            A = (byte)((rgba >> 24) & 255);
            B = (byte)((rgba >> 16) & 255);
            G = (byte)((rgba >> 8) & 255);
            R = (byte)(rgba & 255);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="rgba">A packed integer containing all four colour components in RGBA order.</param>
        public Colour(int rgba)
        {
            A = (byte)((rgba >> 24) & 255);
            B = (byte)((rgba >> 16) & 255);
            G = (byte)((rgba >> 8) & 255);
            R = (byte)(rgba & 255);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="values">The values to assign to the red, green, and blue, alpha components of the colour. This must be an array with four elements.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="values"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="values"/> contains more or less than four elements.</exception>
        public Colour(float[] values)
        {
            if (values == null)
                throw new ArgumentNullException("values");
            if (values.Length != 4)
                throw new ArgumentOutOfRangeException("values", "There must be four and only four input values for Colour.");

            R = ToByte(values[0]);
            G = ToByte(values[1]);
            B = ToByte(values[2]);
            A = ToByte(values[3]);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Colour"/> struct.
        /// </summary>
        /// <param name="values">The values to assign to the alpha, red, green, and blue components of the colour. This must be an array with four elements.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="values"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="values"/> contains more or less than four elements.</exception>
        public Colour(byte[] values)
        {
            if (values == null)
                throw new ArgumentNullException("values");
            if (values.Length != 4)
                throw new ArgumentOutOfRangeException("values", "There must be four and only four input values for Colour.");

            R = values[0];
            G = values[1];
            B = values[2];
            A = values[3];
        }

        /// <summary>
        /// Gets or sets the component at the specified index.
        /// </summary>
        /// <value>The value of the alpha, red, green, or blue component, depending on the index.</value>
        /// <param name="index">The index of the component to access. Use 0 for the alpha component, 1 for the red component, 2 for the green component, and 3 for the blue component.</param>
        /// <returns>The value of the component at the specified index.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown when the <paramref name="index"/> is out of the range [0, 3].</exception>
        public byte this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return R;
                    case 1: return G;
                    case 2: return B;
                    case 3: return A;
                }

                throw new ArgumentOutOfRangeException("index", "Indices for Colour run from 0 to 3, inclusive.");
            }

            set
            {
                switch (index)
                {
                    case 0: R = value; break;
                    case 1: G = value; break;
                    case 2: B = value; break;
                    case 3: A = value; break;
                    default: throw new ArgumentOutOfRangeException("index", "Indices for Colour run from 0 to 3, inclusive.");
                }
            }
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public int ToBgra()
        {
            int value = B;
            value |= G << 8;
            value |= R << 16;
            value |= A << 24;

            return (int)value;
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public int ToRgba()
        {
            int value = R;
            value |= G << 8;
            value |= B << 16;
            value |= A << 24;

            return (int)value;
        }

        /// <summary>
        /// Converts the colour into a packed integer.
        /// </summary>
        /// <returns>A packed integer containing all four colour components.</returns>
        public int ToAbgr()
        {
            int value = A;
            value |= B << 8;
            value |= G << 16;
            value |= R << 24;

            return (int)value;
        }

        /// <summary>
        /// Converts the colour into a three component vector.
        /// </summary>
        /// <returns>A three component vector containing the red, green, and blue components of the colour.</returns>
        public Vector3 ToVector3()
        {
            return new Vector3(R / 255.0f, G / 255.0f, B / 255.0f);
        }

        /// <summary>
        /// Converts the colour into a three component colour.
        /// </summary>
        /// <returns>A three component colour containing the red, green, and blue components of the colour.</returns>
        //public Colour3 ToColour3()
        //{
        //    return new Colour3(R / 255.0f, G / 255.0f, B / 255.0f);
        //}

        /// <summary>
        /// Converts the colour into a four component vector.
        /// </summary>
        /// <returns>A four component vector containing all four colour components.</returns>
        public Vector4 ToVector4()
        {
            return new Vector4(R / 255.0f, G / 255.0f, B / 255.0f, A / 255.0f);
        }

        /// <summary>
        /// Creates an array containing the elements of the colour.
        /// </summary>
        /// <returns>A four-element array containing the components of the colour in RGBA order.</returns>
        public byte[] ToArray()
        {
            return new[] { R, G, B, A };
        }

        /// <summary>
        /// Gets the brightness.
        /// </summary>
        /// <returns>The Hue-Saturation-Brightness (HSB) brightness for this <see cref="Colour"/></returns>
        public float GetBrightness()
        {
            float r = (float)R / 255.0f;
            float g = (float)G / 255.0f;
            float b = (float)B / 255.0f;

            float max, min;

            max = r; min = r;

            if (g > max) max = g;
            if (b > max) max = b;

            if (g < min) min = g;
            if (b < min) min = b;

            return (max + min) / 2;
        }

        /// <summary>
        /// Gets the hue.
        /// </summary>
        /// <returns>The Hue-Saturation-Brightness (HSB) hue for this <see cref="Colour"/></returns>
        public float GetHue()
        {
            if (R == G && G == B)
                return 0; // 0 makes as good an UNDEFINED value as any

            float r = (float)R / 255.0f;
            float g = (float)G / 255.0f;
            float b = (float)B / 255.0f;

            float max, min;
            float delta;
            float hue = 0.0f;

            max = r; min = r;

            if (g > max) max = g;
            if (b > max) max = b;

            if (g < min) min = g;
            if (b < min) min = b;

            delta = max - min;

            if (r == max)
            {
                hue = (g - b) / delta;
            }
            else if (g == max)
            {
                hue = 2 + (b - r) / delta;
            }
            else if (b == max)
            {
                hue = 4 + (r - g) / delta;
            }
            hue *= 60;

            if (hue < 0.0f)
            {
                hue += 360.0f;
            }
            return hue;
        }

        /// <summary>
        /// Gets the saturation.
        /// </summary>
        /// <returns>The Hue-Saturation-Brightness (HSB) saturation for this <see cref="Colour"/></returns>
        public float GetSaturation()
        {
            float r = (float)R / 255.0f;
            float g = (float)G / 255.0f;
            float b = (float)B / 255.0f;

            float max, min;
            float l, s = 0;

            max = r; min = r;

            if (g > max) max = g;
            if (b > max) max = b;

            if (g < min) min = g;
            if (b < min) min = b;

            // if max == min, then there is no colour and
            // the saturation is zero.
            //
            if (max != min)
            {
                l = (max + min) / 2;

                if (l <= .5)
                {
                    s = (max - min) / (max + min);
                }
                else
                {
                    s = (max - min) / (2 - max - min);
                }
            }
            return s;
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <param name="result">When the method completes, completes the sum of the two colours.</param>
        public static void Add(ref Colour left, ref Colour right, out Colour result)
        {
            result.A = (byte)(left.A + right.A);
            result.R = (byte)(left.R + right.R);
            result.G = (byte)(left.G + right.G);
            result.B = (byte)(left.B + right.B);
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <returns>The sum of the two colours.</returns>
        public static Colour Add(Colour left, Colour right)
        {
            return new Colour(left.R + right.R, left.G + right.G, left.B + right.B, left.A + right.A);
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract.</param>
        /// <param name="result">WHen the method completes, contains the difference of the two colours.</param>
        public static void Subtract(ref Colour left, ref Colour right, out Colour result)
        {
            result.A = (byte)(left.A - right.A);
            result.R = (byte)(left.R - right.R);
            result.G = (byte)(left.G - right.G);
            result.B = (byte)(left.B - right.B);
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract</param>
        /// <returns>The difference of the two colours.</returns>
        public static Colour Subtract(Colour left, Colour right)
        {
            return new Colour(left.R - right.R, left.G - right.G, left.B - right.B, left.A - right.A);
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <param name="result">When the method completes, contains the modulated colour.</param>
        public static void Modulate(ref Colour left, ref Colour right, out Colour result)
        {
            result.A = (byte)(left.A * right.A / 255.0f);
            result.R = (byte)(left.R * right.R / 255.0f);
            result.G = (byte)(left.G * right.G / 255.0f);
            result.B = (byte)(left.B * right.B / 255.0f);
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <returns>The modulated colour.</returns>
        public static Colour Modulate(Colour left, Colour right)
        {
            return new Colour(left.R * right.R, left.G * right.G, left.B * right.B, left.A * right.A);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The colour to scale.</param>
        /// <param name="scale">The amount by which to scale.</param>
        /// <param name="result">When the method completes, contains the scaled colour.</param>
        public static void Scale(ref Colour value, float scale, out Colour result)
        {
            result.A = (byte)(value.A * scale);
            result.R = (byte)(value.R * scale);
            result.G = (byte)(value.G * scale);
            result.B = (byte)(value.B * scale);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The colour to scale.</param>
        /// <param name="scale">The amount by which to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static Colour Scale(Colour value, float scale)
        {
            return new Colour((byte)(value.R * scale), (byte)(value.G * scale), (byte)(value.B * scale), (byte)(value.A * scale));
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <param name="result">When the method completes, contains the negated colour.</param>
        public static void Negate(ref Colour value, out Colour result)
        {
            result.A = (byte)(255 - value.A);
            result.R = (byte)(255 - value.R);
            result.G = (byte)(255 - value.G);
            result.B = (byte)(255 - value.B);
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <returns>The negated colour.</returns>
        public static Colour Negate(Colour value)
        {
            return new Colour(255 - value.R, 255 - value.G, 255 - value.B, 255 - value.A);
        }

        /// <summary>
        /// Restricts a value to be within a specified range.
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum value.</param>
        /// <param name="max">The maximum value.</param>
        /// <param name="result">When the method completes, contains the clamped value.</param>
        public static void Clamp(ref Colour value, ref Colour min, ref Colour max, out Colour result)
        {
            byte alpha = value.A;
            alpha = (alpha > max.A) ? max.A : alpha;
            alpha = (alpha < min.A) ? min.A : alpha;

            byte red = value.R;
            red = (red > max.R) ? max.R : red;
            red = (red < min.R) ? min.R : red;

            byte green = value.G;
            green = (green > max.G) ? max.G : green;
            green = (green < min.G) ? min.G : green;

            byte blue = value.B;
            blue = (blue > max.B) ? max.B : blue;
            blue = (blue < min.B) ? min.B : blue;

            result = new Colour(red, green, blue, alpha);
        }

        /// <summary>
        /// Computes the premultiplied value of the provided colour.
        /// </summary>
        /// <param name="value">The non-premultiplied value.</param>
        /// <param name="result">The premultiplied result.</param>
        public static void Premultiply(ref Colour value, out Colour result)
        {
            var a = value.A / (255f * 255f);
            result.A = value.A;
            result.R = ToByte(value.R * a);
            result.G = ToByte(value.G * a);
            result.B = ToByte(value.B * a);
        }

        /// <summary>
        /// Computes the premultiplied value of the provided colour.
        /// </summary>
        /// <param name="value">The non-premultiplied value.</param>
        /// <returns>The premultiplied result.</returns>
        public static Colour Premultiply(Colour value)
        {
            Colour result;
            Premultiply(ref value, out result);
            return result;
        }

        /// <summary>
        /// Converts the colour from a packed BGRA integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in BGRA order</param>
        /// <returns>A colour.</returns>
        public static Colour FromBgra(int colour)
        {
            return new Colour((byte)((colour >> 16) & 255), (byte)((colour >> 8) & 255), (byte)(colour & 255), (byte)((colour >> 24) & 255));
        }

        /// <summary>
        /// Converts the colour from a packed BGRA integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in BGRA order</param>
        /// <returns>A colour.</returns>
        public static Colour FromBgra(uint colour)
        {
            return FromBgra(unchecked((int)colour));
        }

        /// <summary>
        /// Converts the colour from a packed ABGR integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in ABGR order</param>
        /// <returns>A colour.</returns>
        public static Colour FromAbgr(int colour)
        {
            return new Colour((byte)(colour >> 24), (byte)(colour >> 16), (byte)(colour >> 8), (byte)colour);
        }

        /// <summary>
        /// Converts the colour from a packed ABGR integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in ABGR order</param>
        /// <returns>A colour.</returns>
        public static Colour FromAbgr(uint colour)
        {
            return FromAbgr(unchecked((int)colour));
        }

        /// <summary>
        /// Converts the colour from a packed BGRA integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in RGBA order</param>
        /// <returns>A colour.</returns>
        public static Colour FromRgba(int colour)
        {
            return new Colour(colour);
        }

        /// <summary>
        /// Converts the colour from a packed BGRA integer.
        /// </summary>
        /// <param name="colour">A packed integer containing all four colour components in RGBA order</param>
        /// <returns>A colour.</returns>
        public static Colour FromRgba(uint colour)
        {
            return new Colour(colour);
        }

        /// <summary>
        /// Restricts a value to be within a specified range.
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum value.</param>
        /// <param name="max">The maximum value.</param>
        /// <returns>The clamped value.</returns>
        public static Colour Clamp(Colour value, Colour min, Colour max)
        {
            Colour result;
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
        public static void Lerp(ref Colour start, ref Colour end, float amount, out Colour result)
        {
            result.R = FloatUtil.Lerp(start.R, end.R, amount);
            result.G = FloatUtil.Lerp(start.G, end.G, amount);
            result.B = FloatUtil.Lerp(start.B, end.B, amount);
            result.A = FloatUtil.Lerp(start.A, end.A, amount);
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
        public static Colour Lerp(Colour start, Colour end, float amount)
        {
            Colour result;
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
        public static void SmoothStep(ref Colour start, ref Colour end, float amount, out Colour result)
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
        public static Colour SmoothStep(Colour start, Colour end, float amount)
        {
            Colour result;
            SmoothStep(ref start, ref end, amount, out result);
            return result;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <param name="result">When the method completes, contains an new colour composed of the largest components of the source colours.</param>
        public static void Max(ref Colour left, ref Colour right, out Colour result)
        {
            result.A = (left.A > right.A) ? left.A : right.A;
            result.R = (left.R > right.R) ? left.R : right.R;
            result.G = (left.G > right.G) ? left.G : right.G;
            result.B = (left.B > right.B) ? left.B : right.B;
        }

        /// <summary>
        /// Returns a colour containing the largest components of the specified colourss.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <returns>A colour containing the largest components of the source colours.</returns>
        public static Colour Max(Colour left, Colour right)
        {
            Colour result;
            Max(ref left, ref right, out result);
            return result;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <param name="result">When the method completes, contains an new colour composed of the smallest components of the source colours.</param>
        public static void Min(ref Colour left, ref Colour right, out Colour result)
        {
            result.A = (left.A < right.A) ? left.A : right.A;
            result.R = (left.R < right.R) ? left.R : right.R;
            result.G = (left.G < right.G) ? left.G : right.G;
            result.B = (left.B < right.B) ? left.B : right.B;
        }

        /// <summary>
        /// Returns a colour containing the smallest components of the specified colours.
        /// </summary>
        /// <param name="left">The first source colour.</param>
        /// <param name="right">The second source colour.</param>
        /// <returns>A colour containing the smallest components of the source colours.</returns>
        public static Colour Min(Colour left, Colour right)
        {
            Colour result;
            Min(ref left, ref right, out result);
            return result;
        }

        /// <summary>
        /// Adjusts the contrast of a colour.
        /// </summary>
        /// <param name="value">The colour whose contrast is to be adjusted.</param>
        /// <param name="contrast">The amount by which to adjust the contrast.</param>
        /// <param name="result">When the method completes, contains the adjusted colour.</param>
        public static void AdjustContrast(ref Colour value, float contrast, out Colour result)
        {
            result.A = value.A;
            result.R = ToByte(0.5f + contrast * (value.R / 255.0f - 0.5f));
            result.G = ToByte(0.5f + contrast * (value.G / 255.0f - 0.5f));
            result.B = ToByte(0.5f + contrast * (value.B / 255.0f - 0.5f));
        }

        /// <summary>
        /// Adjusts the contrast of a colour.
        /// </summary>
        /// <param name="value">The colour whose contrast is to be adjusted.</param>
        /// <param name="contrast">The amount by which to adjust the contrast.</param>
        /// <returns>The adjusted colour.</returns>
        public static Colour AdjustContrast(Colour value, float contrast)
        {
            return new Colour(
                ToByte(0.5f + contrast * (value.R / 255.0f - 0.5f)),
                ToByte(0.5f + contrast * (value.G / 255.0f - 0.5f)),
                ToByte(0.5f + contrast * (value.B / 255.0f - 0.5f)),
                value.A);
        }

        /// <summary>
        /// Adjusts the saturation of a colour.
        /// </summary>
        /// <param name="value">The colour whose saturation is to be adjusted.</param>
        /// <param name="saturation">The amount by which to adjust the saturation.</param>
        /// <param name="result">When the method completes, contains the adjusted colour.</param>
        public static void AdjustSaturation(ref Colour value, float saturation, out Colour result)
        {
            float grey = value.R / 255.0f * 0.2125f + value.G / 255.0f * 0.7154f + value.B / 255.0f * 0.0721f;

            result.A = value.A;
            result.R = ToByte(grey + saturation * (value.R / 255.0f - grey));
            result.G = ToByte(grey + saturation * (value.G / 255.0f - grey));
            result.B = ToByte(grey + saturation * (value.B / 255.0f - grey));
        }

        /// <summary>
        /// Adjusts the saturation of a colour.
        /// </summary>
        /// <param name="value">The colour whose saturation is to be adjusted.</param>
        /// <param name="saturation">The amount by which to adjust the saturation.</param>
        /// <returns>The adjusted colour.</returns>
        public static Colour AdjustSaturation(Colour value, float saturation)
        {
            float grey = value.R / 255.0f * 0.2125f + value.G / 255.0f * 0.7154f + value.B / 255.0f * 0.0721f;

            return new Colour(
                ToByte(grey + saturation * (value.R / 255.0f - grey)),
                ToByte(grey + saturation * (value.G / 255.0f - grey)),
                ToByte(grey + saturation * (value.B / 255.0f - grey)),
                value.A);
        }

        /// <summary>
        /// Adds two colours.
        /// </summary>
        /// <param name="left">The first colour to add.</param>
        /// <param name="right">The second colour to add.</param>
        /// <returns>The sum of the two colours.</returns>
        public static Colour operator +(Colour left, Colour right)
        {
            return new Colour(left.R + right.R, left.G + right.G, left.B + right.B, left.A + right.A);
        }

        /// <summary>
        /// Assert a colour (return it unchanged).
        /// </summary>
        /// <param name="value">The colour to assert (unchanged).</param>
        /// <returns>The asserted (unchanged) colour.</returns>
        public static Colour operator +(Colour value)
        {
            return value;
        }

        /// <summary>
        /// Subtracts two colours.
        /// </summary>
        /// <param name="left">The first colour to subtract.</param>
        /// <param name="right">The second colour to subtract.</param>
        /// <returns>The difference of the two colours.</returns>
        public static Colour operator -(Colour left, Colour right)
        {
            return new Colour(left.R - right.R, left.G - right.G, left.B - right.B, left.A - right.A);
        }

        /// <summary>
        /// Negates a colour.
        /// </summary>
        /// <param name="value">The colour to negate.</param>
        /// <returns>A negated colour.</returns>
        public static Colour operator -(Colour value)
        {
            return new Colour(-value.R, -value.G, -value.B, -value.A);
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="scale">The factor by which to scale the colour.</param>
        /// <param name="value">The colour to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static Colour operator *(float scale, Colour value)
        {
            return new Colour((byte)(value.R * scale), (byte)(value.G * scale), (byte)(value.B * scale), (byte)(value.A * scale));
        }

        /// <summary>
        /// Scales a colour.
        /// </summary>
        /// <param name="value">The factor by which to scale the colour.</param>
        /// <param name="scale">The colour to scale.</param>
        /// <returns>The scaled colour.</returns>
        public static Colour operator *(Colour value, float scale)
        {
            return new Colour((byte)(value.R * scale), (byte)(value.G * scale), (byte)(value.B * scale), (byte)(value.A * scale));
        }

        /// <summary>
        /// Modulates two colours.
        /// </summary>
        /// <param name="left">The first colour to modulate.</param>
        /// <param name="right">The second colour to modulate.</param>
        /// <returns>The modulated colour.</returns>
        public static Colour operator *(Colour left, Colour right)
        {
            return new Colour((byte)(left.R * right.R / 255.0f), (byte)(left.G * right.G / 255.0f), (byte)(left.B * right.B / 255.0f), (byte)(left.A * right.A / 255.0f));
        }

        /// <summary>
        /// Tests for equality between two objects.
        /// </summary>
        /// <param name="left">The first value to compare.</param>
        /// <param name="right">The second value to compare.</param>
        /// <returns><c>true</c> if <paramref name="left"/> has the same value as <paramref name="right"/>; otherwise, <c>false</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(Colour left, Colour right)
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
        public static bool operator !=(Colour left, Colour right)
        {
            return !left.Equals(ref right);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour"/> to <see cref="Colour3"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        //public static explicit operator Colour3(Colour value)
        //{
        //    return value.ToColour3();
        //}

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour"/> to <see cref="Vector3"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Vector3(Colour value)
        {
            return new Vector3(value.R / 255.0f, value.G / 255.0f, value.B / 255.0f);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour"/> to <see cref="Vector4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Vector4(Colour value)
        {
            return new Vector4(value.R / 255.0f, value.G / 255.0f, value.B / 255.0f, value.A / 255.0f);
        }

        /// <summary>
        /// Convert this instance to a <see cref="Colour4"/>
        /// </summary>
        /// <returns>The result of the conversion.</returns>
        public ColourF ToColourF()
        {
            return new ColourF(R / 255.0f, G / 255.0f, B / 255.0f, A / 255.0f);
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="Colour"/> to <see cref="Colour4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static implicit operator ColourF(Colour value)
        {
            return value.ToColourF();
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="Colour"/> to <see cref="RawColor4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static implicit operator RawColor4(Colour value)
        {
            return value.ToColourF();
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="Colour"/> to <see cref="RawColour4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static implicit operator RawColorBGRA(Colour value)
        {
            return new RawColorBGRA(value.B, value.G, value.R, value.A);
        }

        /// <summary>
        /// Performs an implicit conversion from <see cref="Colour"/> to nullable <see cref="RawColor4"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static implicit operator RawColor4?(Colour value)
        {
            return value.ToColourF();
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector3"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Colour(Vector3 value)
        {
            return new Colour(value.X, value.Y, value.Z, 1.0f);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour3"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        //public static explicit operator Colour(Colour3 value)
        //{
        //    return new Colour(value.Red, value.Green, value.Blue, 1.0f);
        //}

        /// <summary>
        /// Performs an explicit conversion from <see cref="Vector4"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Colour(Vector4 value)
        {
            return new Colour(value.X, value.Y, value.Z, value.W);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="Colour4"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result of the conversion.</returns>
        public static explicit operator Colour(ColourF value)
        {
            return new Colour(value.Red, value.Green, value.Blue, value.Alpha);
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="System.Int32"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>
        /// The result of the conversion.
        /// </returns>
        public static explicit operator int(Colour value)
        {
            return value.ToRgba();
        }

        /// <summary>
        /// Performs an explicit conversion from <see cref="System.Int32"/> to <see cref="Colour"/>.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>
        /// The result of the conversion.
        /// </returns>
        public static explicit operator Colour(int value)
        {
            return new Colour(value);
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
        /// <param name="format">The format to apply to each channel element (byte).</param>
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
            return string.Format(formatProvider, toStringFormat, A, R, G, B);
        }

        /// <summary>
        /// Returns a <see cref="System.String"/> that represents this instance.
        /// </summary>
        /// <param name="format">The format to apply to each channel element (byte).</param>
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
                                 A.ToString(format, formatProvider),
                                 R.ToString(format, formatProvider),
                                 G.ToString(format, formatProvider),
                                 B.ToString(format, formatProvider));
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
                var hashCode = R.GetHashCode();
                hashCode = (hashCode * 397) ^ G.GetHashCode();
                hashCode = (hashCode * 397) ^ B.GetHashCode();
                hashCode = (hashCode * 397) ^ A.GetHashCode();
                return hashCode;
            }
        }

        /// <summary>
        /// Determines whether the specified <see cref="Colour"/> is equal to this instance.
        /// </summary>
        /// <param name="other">The <see cref="Colour"/> to compare with this instance.</param>
        /// <returns>
        /// <c>true</c> if the specified <see cref="Colour"/> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(ref Colour other)
        {
            return R == other.R && G == other.G && B == other.B && A == other.A;
        }

        /// <summary>
        /// Determines whether the specified <see cref="Colour"/> is equal to this instance.
        /// </summary>
        /// <param name="other">The <see cref="Colour"/> to compare with this instance.</param>
        /// <returns>
        /// <c>true</c> if the specified <see cref="Colour"/> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(Colour other)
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
            if (!(value is Colour))
                return false;

            var strongValue = (Colour)value;
            return Equals(ref strongValue);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte ToByte(float component)
        {
            var value = (int)(component * 255.0f);
            return ToByte(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte ToByte(int value)
        {
            return (byte)(value < 0 ? 0 : value > 255 ? 255 : value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ToFloat(byte value)
        {
            return value / 255.0f;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Colour FromHSB(float hue, float saturation, float brightness, int alpha = 255)
        {
            var f = ColourF.FromHSB(hue, saturation, brightness);
            var c = new Colour(f.Red, f.Green, f.Blue);
            c.A = (byte)alpha;
            return c;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Colour FromHSL(float hue, float saturation, float lightness, int alpha = 255)
        {
            var f = ColourF.FromHSL(hue, saturation, lightness);
            var c = new Colour(f.Red, f.Green, f.Blue);
            c.A = (byte)alpha;
            return c;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 ToHSB()
        {
            return ToColourF().ToHSB();
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 ToHSL()
        {
            return ToColourF().ToHSL();
        }



        public string ToHexString()
        {
            var u = (uint)(A | (B << 8) | (G << 16) | (R << 24));
            var s = u.ToString("X").PadLeft(8, '0');
            return s;
        }
        public string ToHexRGBString()
        {
            var u = (uint)(B | (G << 8) | (R << 16));
            var s = u.ToString("X").PadLeft(6, '0');
            return s;
        }

        public static Colour FromHexString(string str)
        {
            uint.TryParse(str, NumberStyles.AllowHexSpecifier, null, out var u);
            var c = FromAbgr(u);
            return c;
        }
        public static Colour FromHexRGBString(string str)
        {
            var rstr = str.Length > 1 ? str.Substring(0, 2) : "00";
            var gstr = str.Length > 3 ? str.Substring(2, 2) : "00";
            var bstr = str.Length > 5 ? str.Substring(4, 2) : "00";
            int.TryParse(rstr, NumberStyles.AllowHexSpecifier, null, out var r);
            int.TryParse(gstr, NumberStyles.AllowHexSpecifier, null, out var g);
            int.TryParse(bstr, NumberStyles.AllowHexSpecifier, null, out var b);
            var a = 255;
            var c = new Colour(r, g, b, a);
            return c;
        }



        /// <summary>
        /// Zero colour.
        /// </summary>
        public static readonly Colour Zero = Colour.FromBgra(0x00000000);

        /// <summary>
        /// Transparent colour.
        /// </summary>
        public static readonly Colour Transparent = Colour.FromBgra(0x00000000);

        /// <summary>
        /// AliceBlue colour.
        /// </summary>
        public static readonly Colour AliceBlue = Colour.FromBgra(0xFFF0F8FF);

        /// <summary>
        /// AntiqueWhite colour.
        /// </summary>
        public static readonly Colour AntiqueWhite = Colour.FromBgra(0xFFFAEBD7);

        /// <summary>
        /// Aqua colour.
        /// </summary>
        public static readonly Colour Aqua = Colour.FromBgra(0xFF00FFFF);

        /// <summary>
        /// Aquamarine colour.
        /// </summary>
        public static readonly Colour Aquamarine = Colour.FromBgra(0xFF7FFFD4);

        /// <summary>
        /// Azure colour.
        /// </summary>
        public static readonly Colour Azure = Colour.FromBgra(0xFFF0FFFF);

        /// <summary>
        /// Beige colour.
        /// </summary>
        public static readonly Colour Beige = Colour.FromBgra(0xFFF5F5DC);

        /// <summary>
        /// Bisque colour.
        /// </summary>
        public static readonly Colour Bisque = Colour.FromBgra(0xFFFFE4C4);

        /// <summary>
        /// Black colour.
        /// </summary>
        public static readonly Colour Black = Colour.FromBgra(0xFF000000);

        /// <summary>
        /// BlanchedAlmond colour.
        /// </summary>
        public static readonly Colour BlanchedAlmond = Colour.FromBgra(0xFFFFEBCD);

        /// <summary>
        /// Blue colour.
        /// </summary>
        public static readonly Colour Blue = Colour.FromBgra(0xFF0000FF);

        /// <summary>
        /// BlueViolet colour.
        /// </summary>
        public static readonly Colour BlueViolet = Colour.FromBgra(0xFF8A2BE2);

        /// <summary>
        /// Brown colour.
        /// </summary>
        public static readonly Colour Brown = Colour.FromBgra(0xFFA52A2A);

        /// <summary>
        /// BurlyWood colour.
        /// </summary>
        public static readonly Colour BurlyWood = Colour.FromBgra(0xFFDEB887);

        /// <summary>
        /// CadetBlue colour.
        /// </summary>
        public static readonly Colour CadetBlue = Colour.FromBgra(0xFF5F9EA0);

        /// <summary>
        /// Chartreuse colour.
        /// </summary>
        public static readonly Colour Chartreuse = Colour.FromBgra(0xFF7FFF00);

        /// <summary>
        /// Chocolate colour.
        /// </summary>
        public static readonly Colour Chocolate = Colour.FromBgra(0xFFD2691E);

        /// <summary>
        /// Coral colour.
        /// </summary>
        public static readonly Colour Coral = Colour.FromBgra(0xFFFF7F50);

        /// <summary>
        /// CornflowerBlue colour.
        /// </summary>
        public static readonly Colour CornflowerBlue = Colour.FromBgra(0xFF6495ED);

        /// <summary>
        /// Cornsilk colour.
        /// </summary>
        public static readonly Colour Cornsilk = Colour.FromBgra(0xFFFFF8DC);

        /// <summary>
        /// Crimson colour.
        /// </summary>
        public static readonly Colour Crimson = Colour.FromBgra(0xFFDC143C);

        /// <summary>
        /// Cyan colour.
        /// </summary>
        public static readonly Colour Cyan = Colour.FromBgra(0xFF00FFFF);

        /// <summary>
        /// DarkBlue colour.
        /// </summary>
        public static readonly Colour DarkBlue = Colour.FromBgra(0xFF00008B);

        /// <summary>
        /// DarkCyan colour.
        /// </summary>
        public static readonly Colour DarkCyan = Colour.FromBgra(0xFF008B8B);

        /// <summary>
        /// DarkGoldenrod colour.
        /// </summary>
        public static readonly Colour DarkGoldenrod = Colour.FromBgra(0xFFB8860B);

        /// <summary>
        /// DarkGray colour.
        /// </summary>
        public static readonly Colour DarkGray = Colour.FromBgra(0xFFA9A9A9);

        /// <summary>
        /// DarkGreen colour.
        /// </summary>
        public static readonly Colour DarkGreen = Colour.FromBgra(0xFF006400);

        /// <summary>
        /// DarkKhaki colour.
        /// </summary>
        public static readonly Colour DarkKhaki = Colour.FromBgra(0xFFBDB76B);

        /// <summary>
        /// DarkMagenta colour.
        /// </summary>
        public static readonly Colour DarkMagenta = Colour.FromBgra(0xFF8B008B);

        /// <summary>
        /// DarkOliveGreen colour.
        /// </summary>
        public static readonly Colour DarkOliveGreen = Colour.FromBgra(0xFF556B2F);

        /// <summary>
        /// DarkOrange colour.
        /// </summary>
        public static readonly Colour DarkOrange = Colour.FromBgra(0xFFFF8C00);

        /// <summary>
        /// DarkOrchid colour.
        /// </summary>
        public static readonly Colour DarkOrchid = Colour.FromBgra(0xFF9932CC);

        /// <summary>
        /// DarkRed colour.
        /// </summary>
        public static readonly Colour DarkRed = Colour.FromBgra(0xFF8B0000);

        /// <summary>
        /// DarkSalmon colour.
        /// </summary>
        public static readonly Colour DarkSalmon = Colour.FromBgra(0xFFE9967A);

        /// <summary>
        /// DarkSeaGreen colour.
        /// </summary>
        public static readonly Colour DarkSeaGreen = Colour.FromBgra(0xFF8FBC8B);

        /// <summary>
        /// DarkSlateBlue colour.
        /// </summary>
        public static readonly Colour DarkSlateBlue = Colour.FromBgra(0xFF483D8B);

        /// <summary>
        /// DarkSlateGray colour.
        /// </summary>
        public static readonly Colour DarkSlateGray = Colour.FromBgra(0xFF2F4F4F);

        /// <summary>
        /// DarkTurquoise colour.
        /// </summary>
        public static readonly Colour DarkTurquoise = Colour.FromBgra(0xFF00CED1);

        /// <summary>
        /// DarkViolet colour.
        /// </summary>
        public static readonly Colour DarkViolet = Colour.FromBgra(0xFF9400D3);

        /// <summary>
        /// DeepPink colour.
        /// </summary>
        public static readonly Colour DeepPink = Colour.FromBgra(0xFFFF1493);

        /// <summary>
        /// DeepSkyBlue colour.
        /// </summary>
        public static readonly Colour DeepSkyBlue = Colour.FromBgra(0xFF00BFFF);

        /// <summary>
        /// DimGray colour.
        /// </summary>
        public static readonly Colour DimGray = Colour.FromBgra(0xFF696969);

        /// <summary>
        /// DodgerBlue colour.
        /// </summary>
        public static readonly Colour DodgerBlue = Colour.FromBgra(0xFF1E90FF);

        /// <summary>
        /// Firebrick colour.
        /// </summary>
        public static readonly Colour Firebrick = Colour.FromBgra(0xFFB22222);

        /// <summary>
        /// FloralWhite colour.
        /// </summary>
        public static readonly Colour FloralWhite = Colour.FromBgra(0xFFFFFAF0);

        /// <summary>
        /// ForestGreen colour.
        /// </summary>
        public static readonly Colour ForestGreen = Colour.FromBgra(0xFF228B22);

        /// <summary>
        /// Fuchsia colour.
        /// </summary>
        public static readonly Colour Fuchsia = Colour.FromBgra(0xFFFF00FF);

        /// <summary>
        /// Gainsboro colour.
        /// </summary>
        public static readonly Colour Gainsboro = Colour.FromBgra(0xFFDCDCDC);

        /// <summary>
        /// GhostWhite colour.
        /// </summary>
        public static readonly Colour GhostWhite = Colour.FromBgra(0xFFF8F8FF);

        /// <summary>
        /// Gold colour.
        /// </summary>
        public static readonly Colour Gold = Colour.FromBgra(0xFFFFD700);

        /// <summary>
        /// Goldenrod colour.
        /// </summary>
        public static readonly Colour Goldenrod = Colour.FromBgra(0xFFDAA520);

        /// <summary>
        /// Gray colour.
        /// </summary>
        public static readonly Colour Gray = Colour.FromBgra(0xFF808080);

        /// <summary>
        /// Green colour.
        /// </summary>
        public static readonly Colour Green = Colour.FromBgra(0xFF008000);

        /// <summary>
        /// GreenYellow colour.
        /// </summary>
        public static readonly Colour GreenYellow = Colour.FromBgra(0xFFADFF2F);

        /// <summary>
        /// Honeydew colour.
        /// </summary>
        public static readonly Colour Honeydew = Colour.FromBgra(0xFFF0FFF0);

        /// <summary>
        /// HotPink colour.
        /// </summary>
        public static readonly Colour HotPink = Colour.FromBgra(0xFFFF69B4);

        /// <summary>
        /// IndianRed colour.
        /// </summary>
        public static readonly Colour IndianRed = Colour.FromBgra(0xFFCD5C5C);

        /// <summary>
        /// Indigo colour.
        /// </summary>
        public static readonly Colour Indigo = Colour.FromBgra(0xFF4B0082);

        /// <summary>
        /// Ivory colour.
        /// </summary>
        public static readonly Colour Ivory = Colour.FromBgra(0xFFFFFFF0);

        /// <summary>
        /// Khaki colour.
        /// </summary>
        public static readonly Colour Khaki = Colour.FromBgra(0xFFF0E68C);

        /// <summary>
        /// Lavender colour.
        /// </summary>
        public static readonly Colour Lavender = Colour.FromBgra(0xFFE6E6FA);

        /// <summary>
        /// LavenderBlush colour.
        /// </summary>
        public static readonly Colour LavenderBlush = Colour.FromBgra(0xFFFFF0F5);

        /// <summary>
        /// LawnGreen colour.
        /// </summary>
        public static readonly Colour LawnGreen = Colour.FromBgra(0xFF7CFC00);

        /// <summary>
        /// LemonChiffon colour.
        /// </summary>
        public static readonly Colour LemonChiffon = Colour.FromBgra(0xFFFFFACD);

        /// <summary>
        /// LightBlue colour.
        /// </summary>
        public static readonly Colour LightBlue = Colour.FromBgra(0xFFADD8E6);

        /// <summary>
        /// LightCoral colour.
        /// </summary>
        public static readonly Colour LightCoral = Colour.FromBgra(0xFFF08080);

        /// <summary>
        /// LightCyan colour.
        /// </summary>
        public static readonly Colour LightCyan = Colour.FromBgra(0xFFE0FFFF);

        /// <summary>
        /// LightGoldenrodYellow colour.
        /// </summary>
        public static readonly Colour LightGoldenrodYellow = Colour.FromBgra(0xFFFAFAD2);

        /// <summary>
        /// LightGray colour.
        /// </summary>
        public static readonly Colour LightGray = Colour.FromBgra(0xFFD3D3D3);

        /// <summary>
        /// LightGreen colour.
        /// </summary>
        public static readonly Colour LightGreen = Colour.FromBgra(0xFF90EE90);

        /// <summary>
        /// LightPink colour.
        /// </summary>
        public static readonly Colour LightPink = Colour.FromBgra(0xFFFFB6C1);

        /// <summary>
        /// LightSalmon colour.
        /// </summary>
        public static readonly Colour LightSalmon = Colour.FromBgra(0xFFFFA07A);

        /// <summary>
        /// LightSeaGreen colour.
        /// </summary>
        public static readonly Colour LightSeaGreen = Colour.FromBgra(0xFF20B2AA);

        /// <summary>
        /// LightSkyBlue colour.
        /// </summary>
        public static readonly Colour LightSkyBlue = Colour.FromBgra(0xFF87CEFA);

        /// <summary>
        /// LightSlateGray colour.
        /// </summary>
        public static readonly Colour LightSlateGray = Colour.FromBgra(0xFF778899);

        /// <summary>
        /// LightSteelBlue colour.
        /// </summary>
        public static readonly Colour LightSteelBlue = Colour.FromBgra(0xFFB0C4DE);

        /// <summary>
        /// LightYellow colour.
        /// </summary>
        public static readonly Colour LightYellow = Colour.FromBgra(0xFFFFFFE0);

        /// <summary>
        /// Lime colour.
        /// </summary>
        public static readonly Colour Lime = Colour.FromBgra(0xFF00FF00);

        /// <summary>
        /// LimeGreen colour.
        /// </summary>
        public static readonly Colour LimeGreen = Colour.FromBgra(0xFF32CD32);

        /// <summary>
        /// Linen colour.
        /// </summary>
        public static readonly Colour Linen = Colour.FromBgra(0xFFFAF0E6);

        /// <summary>
        /// Magenta colour.
        /// </summary>
        public static readonly Colour Magenta = Colour.FromBgra(0xFFFF00FF);

        /// <summary>
        /// Maroon colour.
        /// </summary>
        public static readonly Colour Maroon = Colour.FromBgra(0xFF800000);

        /// <summary>
        /// MediumAquamarine colour.
        /// </summary>
        public static readonly Colour MediumAquamarine = Colour.FromBgra(0xFF66CDAA);

        /// <summary>
        /// MediumBlue colour.
        /// </summary>
        public static readonly Colour MediumBlue = Colour.FromBgra(0xFF0000CD);

        /// <summary>
        /// MediumOrchid colour.
        /// </summary>
        public static readonly Colour MediumOrchid = Colour.FromBgra(0xFFBA55D3);

        /// <summary>
        /// MediumPurple colour.
        /// </summary>
        public static readonly Colour MediumPurple = Colour.FromBgra(0xFF9370DB);

        /// <summary>
        /// MediumSeaGreen colour.
        /// </summary>
        public static readonly Colour MediumSeaGreen = Colour.FromBgra(0xFF3CB371);

        /// <summary>
        /// MediumSlateBlue colour.
        /// </summary>
        public static readonly Colour MediumSlateBlue = Colour.FromBgra(0xFF7B68EE);

        /// <summary>
        /// MediumSpringGreen colour.
        /// </summary>
        public static readonly Colour MediumSpringGreen = Colour.FromBgra(0xFF00FA9A);

        /// <summary>
        /// MediumTurquoise colour.
        /// </summary>
        public static readonly Colour MediumTurquoise = Colour.FromBgra(0xFF48D1CC);

        /// <summary>
        /// MediumVioletRed colour.
        /// </summary>
        public static readonly Colour MediumVioletRed = Colour.FromBgra(0xFFC71585);

        /// <summary>
        /// MidnightBlue colour.
        /// </summary>
        public static readonly Colour MidnightBlue = Colour.FromBgra(0xFF191970);

        /// <summary>
        /// MintCream colour.
        /// </summary>
        public static readonly Colour MintCream = Colour.FromBgra(0xFFF5FFFA);

        /// <summary>
        /// MistyRose colour.
        /// </summary>
        public static readonly Colour MistyRose = Colour.FromBgra(0xFFFFE4E1);

        /// <summary>
        /// Moccasin colour.
        /// </summary>
        public static readonly Colour Moccasin = Colour.FromBgra(0xFFFFE4B5);

        /// <summary>
        /// NavajoWhite colour.
        /// </summary>
        public static readonly Colour NavajoWhite = Colour.FromBgra(0xFFFFDEAD);

        /// <summary>
        /// Navy colour.
        /// </summary>
        public static readonly Colour Navy = Colour.FromBgra(0xFF000080);

        /// <summary>
        /// OldLace colour.
        /// </summary>
        public static readonly Colour OldLace = Colour.FromBgra(0xFFFDF5E6);

        /// <summary>
        /// Olive colour.
        /// </summary>
        public static readonly Colour Olive = Colour.FromBgra(0xFF808000);

        /// <summary>
        /// OliveDrab colour.
        /// </summary>
        public static readonly Colour OliveDrab = Colour.FromBgra(0xFF6B8E23);

        /// <summary>
        /// Orange colour.
        /// </summary>
        public static readonly Colour Orange = Colour.FromBgra(0xFFFFA500);

        /// <summary>
        /// OrangeRed colour.
        /// </summary>
        public static readonly Colour OrangeRed = Colour.FromBgra(0xFFFF4500);

        /// <summary>
        /// Orchid colour.
        /// </summary>
        public static readonly Colour Orchid = Colour.FromBgra(0xFFDA70D6);

        /// <summary>
        /// PaleGoldenrod colour.
        /// </summary>
        public static readonly Colour PaleGoldenrod = Colour.FromBgra(0xFFEEE8AA);

        /// <summary>
        /// PaleGreen colour.
        /// </summary>
        public static readonly Colour PaleGreen = Colour.FromBgra(0xFF98FB98);

        /// <summary>
        /// PaleTurquoise colour.
        /// </summary>
        public static readonly Colour PaleTurquoise = Colour.FromBgra(0xFFAFEEEE);

        /// <summary>
        /// PaleVioletRed colour.
        /// </summary>
        public static readonly Colour PaleVioletRed = Colour.FromBgra(0xFFDB7093);

        /// <summary>
        /// PapayaWhip colour.
        /// </summary>
        public static readonly Colour PapayaWhip = Colour.FromBgra(0xFFFFEFD5);

        /// <summary>
        /// PeachPuff colour.
        /// </summary>
        public static readonly Colour PeachPuff = Colour.FromBgra(0xFFFFDAB9);

        /// <summary>
        /// Peru colour.
        /// </summary>
        public static readonly Colour Peru = Colour.FromBgra(0xFFCD853F);

        /// <summary>
        /// Pink colour.
        /// </summary>
        public static readonly Colour Pink = Colour.FromBgra(0xFFFFC0CB);

        /// <summary>
        /// Plum colour.
        /// </summary>
        public static readonly Colour Plum = Colour.FromBgra(0xFFDDA0DD);

        /// <summary>
        /// PowderBlue colour.
        /// </summary>
        public static readonly Colour PowderBlue = Colour.FromBgra(0xFFB0E0E6);

        /// <summary>
        /// Purple colour.
        /// </summary>
        public static readonly Colour Purple = Colour.FromBgra(0xFF800080);

        /// <summary>
        /// Red colour.
        /// </summary>
        public static readonly Colour Red = Colour.FromBgra(0xFFFF0000);

        /// <summary>
        /// RosyBrown colour.
        /// </summary>
        public static readonly Colour RosyBrown = Colour.FromBgra(0xFFBC8F8F);

        /// <summary>
        /// RoyalBlue colour.
        /// </summary>
        public static readonly Colour RoyalBlue = Colour.FromBgra(0xFF4169E1);

        /// <summary>
        /// SaddleBrown colour.
        /// </summary>
        public static readonly Colour SaddleBrown = Colour.FromBgra(0xFF8B4513);

        /// <summary>
        /// Salmon colour.
        /// </summary>
        public static readonly Colour Salmon = Colour.FromBgra(0xFFFA8072);

        /// <summary>
        /// SandyBrown colour.
        /// </summary>
        public static readonly Colour SandyBrown = Colour.FromBgra(0xFFF4A460);

        /// <summary>
        /// SeaGreen colour.
        /// </summary>
        public static readonly Colour SeaGreen = Colour.FromBgra(0xFF2E8B57);

        /// <summary>
        /// SeaShell colour.
        /// </summary>
        public static readonly Colour SeaShell = Colour.FromBgra(0xFFFFF5EE);

        /// <summary>
        /// Sienna colour.
        /// </summary>
        public static readonly Colour Sienna = Colour.FromBgra(0xFFA0522D);

        /// <summary>
        /// Silver colour.
        /// </summary>
        public static readonly Colour Silver = Colour.FromBgra(0xFFC0C0C0);

        /// <summary>
        /// SkyBlue colour.
        /// </summary>
        public static readonly Colour SkyBlue = Colour.FromBgra(0xFF87CEEB);

        /// <summary>
        /// SlateBlue colour.
        /// </summary>
        public static readonly Colour SlateBlue = Colour.FromBgra(0xFF6A5ACD);

        /// <summary>
        /// SlateGray colour.
        /// </summary>
        public static readonly Colour SlateGray = Colour.FromBgra(0xFF708090);

        /// <summary>
        /// Snow colour.
        /// </summary>
        public static readonly Colour Snow = Colour.FromBgra(0xFFFFFAFA);

        /// <summary>
        /// SpringGreen colour.
        /// </summary>
        public static readonly Colour SpringGreen = Colour.FromBgra(0xFF00FF7F);

        /// <summary>
        /// SteelBlue colour.
        /// </summary>
        public static readonly Colour SteelBlue = Colour.FromBgra(0xFF4682B4);

        /// <summary>
        /// Tan colour.
        /// </summary>
        public static readonly Colour Tan = Colour.FromBgra(0xFFD2B48C);

        /// <summary>
        /// Teal colour.
        /// </summary>
        public static readonly Colour Teal = Colour.FromBgra(0xFF008080);

        /// <summary>
        /// Thistle colour.
        /// </summary>
        public static readonly Colour Thistle = Colour.FromBgra(0xFFD8BFD8);

        /// <summary>
        /// Tomato colour.
        /// </summary>
        public static readonly Colour Tomato = Colour.FromBgra(0xFFFF6347);

        /// <summary>
        /// Turquoise colour.
        /// </summary>
        public static readonly Colour Turquoise = Colour.FromBgra(0xFF40E0D0);

        /// <summary>
        /// Violet colour.
        /// </summary>
        public static readonly Colour Violet = Colour.FromBgra(0xFFEE82EE);

        /// <summary>
        /// Wheat colour.
        /// </summary>
        public static readonly Colour Wheat = Colour.FromBgra(0xFFF5DEB3);

        /// <summary>
        /// White colour.
        /// </summary>
        public static readonly Colour White = Colour.FromBgra(0xFFFFFFFF);

        /// <summary>
        /// WhiteSmoke colour.
        /// </summary>
        public static readonly Colour WhiteSmoke = Colour.FromBgra(0xFFF5F5F5);

        /// <summary>
        /// Yellow colour.
        /// </summary>
        public static readonly Colour Yellow = Colour.FromBgra(0xFFFFFF00);

        /// <summary>
        /// YellowGreen colour.
        /// </summary>
        public static readonly Colour YellowGreen = Colour.FromBgra(0xFF9ACD32);
    }
}
