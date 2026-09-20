using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public class Texture : BaseObject, MetaNode
    {
        public TexturePack Pack { get; set; }
        public TextureSampler Sampler { get; set; }
        public TextureFormat Format { get; set; }
        public ushort Width { get; set; }
        public ushort Height { get; set; }
        public ushort Depth { get; set; } = 1;
        public ushort Stride { get; set; }
        public bool IsCube { get; set; }
        public bool AutoGenMips { get; set; }//this is still TODO
        public byte MipLevels { get; set; }
        public byte[] Data { get; set; }
        public SceneView SourceView { get; set; }//for use when this texture is a render target
        public bool ImmediateLoad;//only use for tiny textures that are essential


        public static Texture Create(string name, ushort width, ushort height, TextureFormat format, byte[] data, bool genmips)
        {
            var dxfmt = TextureFormats.GetDXGIFormat(format);
            TextureFormats.ComputePitch(dxfmt, width, height, out var rowPitch, out _, 0);

            var t = new Texture();
            t.Name = name;
            t.Format = format;
            t.Sampler = genmips ? TextureSampler.AnisotropicWrap : TextureSampler.LinearWrap;
            t.Width = width;
            t.Height = height;
            t.Depth = 1;
            t.Stride = (ushort)rowPitch;
            t.MipLevels = 1;
            t.Data = data;

            if (genmips)
            {
                DDSIO.GenerateMips(t);
            }

            return t;
        }
        public static Texture CreateOnePx(Colour colour)
        {
            return Create("OnePixel", 1, 1, TextureFormat.A8B8G8R8, colour.ToArray(), false);
        }
        public static Texture CreateChecker(ushort tilecount, ushort tilesize, uint colourA = 0xFF000000, uint colourB = 0xFFFFFFFF)
        {
            //(tile count is per side)
            var size = (ushort)(tilecount * tilesize);
            var pc = size * size;
            var bc = pc * 4;
            var data = new byte[bc];

            for (int i = 0; i < pc; i++)
            {
                var o = i * 4;
                var x = i % size;
                var y = i / size;
                var tile = (x/tilesize) + (y/tilesize)*(tilecount+1);
                BufferUtil.WriteUint(data, o, ((tile & 1) == 0) ? colourA : colourB);
            }

            return Create($"Checker{tilecount}", size, size, TextureFormat.A8B8G8R8, data, true);
        }
        public static Texture Create(string name, ushort width, ushort height, Func<int, int, uint> genfunc, bool mips = true)
        {
            var pc = width * height;
            var bc = pc * 4;
            var data = new byte[bc];

            var processors = Environment.ProcessorCount;
            if ((pc < 16) && (processors > 2))
            {
                for (int i = 0; i < pc; i++)
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var v = genfunc(x, y);
                    BufferUtil.WriteUint(data, o, v);
                }
            }
            else
            {
                var po = new ParallelOptions() { MaxDegreeOfParallelism = Math.Max(4, processors - 2) };
                Parallel.For(0, pc, po, (i) =>
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var v = genfunc(x, y);
                    BufferUtil.WriteUint(data, o, v);
                });
            }

            return Create(name, width, height, TextureFormat.A8B8G8R8, data, mips);
        }
        public static Texture Create(string name, ushort width, ushort height, Func<Vector2, Colour> genfunc, bool mips = true)
        {
            var pc = width * height;
            var bc = pc * 4;
            var data = new byte[bc];
            var uvf = Vector2.One / new Vector2(width, height);

            var processors = Environment.ProcessorCount;
            if ((pc < 16) && (processors > 2))
            {
                for (int i = 0; i < pc; i++)
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var c = genfunc(u);
                    BufferUtil.WriteColour(data, o, ref c);
                }
            }
            else
            {
                var po = new ParallelOptions() { MaxDegreeOfParallelism = Math.Max(4, processors - 2) };
                Parallel.For(0, pc, po, (i) =>
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var c = genfunc(u);
                    BufferUtil.WriteColour(data, o, ref c);
                });
            }

            return Create(name, width, height, TextureFormat.A8B8G8R8, data, mips);
        }
        public static Texture Create(string name, ushort width, ushort height, Func<Vector2, float> genfunc)
        {
            var pc = width * height;
            var bc = pc * 4;
            var data = new byte[bc];
            var uvf = Vector2.One / new Vector2(width, height);

            var processors = Environment.ProcessorCount;
            if ((pc < 16) && (processors > 2))
            {
                for (int i = 0; i < pc; i++)
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var f = genfunc(u);
                    BufferUtil.WriteSingle(data, o, f);
                }
            }
            else
            {
                var po = new ParallelOptions() { MaxDegreeOfParallelism = Math.Max(4, processors - 2) };
                Parallel.For(0, pc, po, (i) =>
                {
                    var o = i * 4;
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var f = genfunc(u);
                    BufferUtil.WriteSingle(data, o, f);
                });
            }

            return Create(name, width, height, TextureFormat.R32F, data, false);
        }
        public static Texture Create(string name, ushort width, ushort height, Func<Vector2, byte> genfunc)
        {
            var pc = width * height;
            var bc = pc;
            var data = new byte[bc];
            var uvf = Vector2.One / new Vector2(width, height);

            var processors = Environment.ProcessorCount;
            if ((pc < 16) && (processors > 2))
            {
                for (int i = 0; i < pc; i++)
                {
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var b = genfunc(u);
                    data[i] = b;
                }
            }
            else
            {
                var po = new ParallelOptions() { MaxDegreeOfParallelism = Math.Max(4, processors - 2) };
                Parallel.For(0, pc, po, (i) =>
                {
                    var x = i % width;
                    var y = i / width;
                    var u = new Vector2(x, y) * uvf;
                    var b = genfunc(u);
                    data[i] = b;
                });
            }

            return Create(name, width, height, TextureFormat.A8, data, false);
        }
        public static Texture CreateRGNormalmap(Texture t, bool hToA = false, bool hToB = true)
        {
            //this will create RG normals using the red channel as the height input (or A if A8 format)
            if (t == null) return null;

            var srcbpp = 4;
            switch (t.Format)
            {
                case TextureFormat.A8B8G8R8: srcbpp = 4; break;
                case TextureFormat.A8: srcbpp = 1; break;
                default: return null;
            }

            var src = t.Data;
            var width = t.Width;
            var height = t.Height;
            var pc = width * height;
            var bc = pc * 4;
            var data = new byte[bc];

            var lx = width - 1;
            var ly = height - 1;
            var processors = Environment.ProcessorCount;
            var po = new ParallelOptions() { MaxDegreeOfParallelism = Math.Max(4, processors - 2) };
            Parallel.For(0, pc, po, (i) =>
            {
                var x = i % width;
                var y = i / width;
                var s = src[i * srcbpp];
                var xn = (x > 0) ? (x - 1) : lx;
                var xp = (x < lx) ? (x + 1) : 0;
                var yn = (y > 0) ? (y - 1) : ly;
                var yp = (y < ly) ? (y + 1) : 0;
                var ixn = (y * width) + xn;
                var ixp = (y * width) + xp;
                var iyn = (yn * width) + x;
                var iyp = (yp * width) + x;
                var sxn = src[ixn * srcbpp];
                var sxp = src[ixp * srcbpp];
                var syn = src[iyn * srcbpp];
                var syp = src[iyp * srcbpp];
                var dx = (sxp - sxn);
                var dy = (syp - syn);
                Colour c;
                c.R = (byte)Math.Min(255, Math.Max(0, dx + 128));
                c.G = (byte)Math.Min(255, Math.Max(0, dy + 128));
                c.B = hToB ? s : (byte)0;
                c.A = hToA ? s : (byte)255;
                BufferUtil.WriteColour(data, i * 4, ref c);
            });

            return Create(t.Name, width, height, TextureFormat.A8B8G8R8, data, true);
        }
        public static Texture CreateRGBFromA8(Texture t)
        {
            //just for assistance in visualising A8 textures, put A into output RGB
            if (t == null) return null;
            if (t.Format != TextureFormat.A8) return null;

            var src = t.Data;
            var width = t.Width;
            var height = t.Height;
            var pc = width * height;
            var bc = pc * 4;
            var data = new byte[bc];
            for (var i = 0; i < pc; i++)
            {
                var s = src[i];
                var c = new Colour(s, s, s, (byte)255);
                BufferUtil.WriteColour(data, i * 4, ref c);
            }

            return Create(t.Name, width, height, TextureFormat.A8B8G8R8, data, true);
        }


        public ColourF SampleABGR8(in Vector2 coord, TextureSamplerFilter type = TextureSamplerFilter.Linear)
        {
            if (Data == null) return default;
            if (Format != TextureFormat.A8B8G8R8) return default;//only for uncompressed!
            if (type == TextureSamplerFilter.Point)
            {
                var uv = coord * new Vector2(Width, Height);
                var iuv = uv.Floor();
                var x0 = ((int)iuv.X) % Width;
                var y0 = ((int)iuv.Y) % Height;
                int i00 = (x0 + y0 * Width) * 4;
                var f00 = BufferUtil.ReadColour(Data, i00).ToColourF();
                return f00;
            }
            if (type == TextureSamplerFilter.Linear)
            {
                var uv = coord * new Vector2(Width, Height);
                var iuv = uv.Floor();
                var fuv = uv - iuv;
                var buv = Vector2.One - fuv;
                var x0 = ((int)iuv.X) % Width;
                var y0 = ((int)iuv.Y) % Height;
                if (x0 < 0) x0 += Width;
                if (y0 < 0) y0 += Height;
                int x1 = (x0 + 1) % Width;
                int y1 = (y0 + 1) % Height;
                int i00 = (x0 + y0 * Width) * 4;
                int i01 = (x0 + y1 * Width) * 4;
                int i10 = (x1 + y0 * Width) * 4;
                int i11 = (x1 + y1 * Width) * 4;
                var f00 = BufferUtil.ReadColour(Data, i00).ToColourF();
                var f01 = BufferUtil.ReadColour(Data, i01).ToColourF();
                var f10 = BufferUtil.ReadColour(Data, i10).ToColourF();
                var f11 = BufferUtil.ReadColour(Data, i11).ToColourF();
                var bx0 = (f00 * buv.X) + (f10 * fuv.X);
                var bx1 = (f01 * buv.X) + (f11 * fuv.X);
                var by0 = (bx0 * buv.Y) + (bx1 * fuv.Y);
                return by0;
            }
            return default;
        }
        public float SampleA8(in Vector2 coord, TextureSamplerFilter type = TextureSamplerFilter.Linear)
        {
            if (Data == null) return default;
            if (Format != TextureFormat.A8) return default;//only for uncompressed!
            if (type == TextureSamplerFilter.Point)
            {
                var uv = coord * new Vector2(Width, Height);
                var iuv = uv.Floor();
                var x0 = ((int)iuv.X) % Width;
                var y0 = ((int)iuv.Y) % Height;
                int i00 = (x0 + y0 * Width);
                var f00 = Colour.ToFloat(Data[i00]);
                return f00;
            }
            if (type == TextureSamplerFilter.Linear)
            {
                var uv = coord * new Vector2(Width, Height);
                var iuv = uv.Floor();
                var fuv = uv - iuv;
                var buv = Vector2.One - fuv;
                var x0 = ((int)iuv.X) % Width;
                var y0 = ((int)iuv.Y) % Height;
                if (x0 < 0) x0 += Width;
                if (y0 < 0) y0 += Height;
                int x1 = (x0 + 1) % Width;
                int y1 = (y0 + 1) % Height;
                int i00 = (x0 + y0 * Width);
                int i01 = (x0 + y1 * Width);
                int i10 = (x1 + y0 * Width);
                int i11 = (x1 + y1 * Width);
                var f00 = Colour.ToFloat(Data[i00]);
                var f01 = Colour.ToFloat(Data[i01]);
                var f10 = Colour.ToFloat(Data[i10]);
                var f11 = Colour.ToFloat(Data[i11]);
                var bx0 = (f00 * buv.X) + (f10 * fuv.X);
                var bx1 = (f01 * buv.X) + (f11 * fuv.X);
                var by0 = (bx0 * buv.Y) + (bx1 * fuv.Y);
                return by0;
            }
            return default;
        }
        public double SampleA8(double u, double v)
        {
            //high precision linear interpolation
            if (Data == null) return default;
            if (Format != TextureFormat.A8) return default;//only for uncompressed!
            var uvx = u * Width;
            var uvy = v * Height;
            var iuvx = Math.Floor(uvx);
            var iuvy = Math.Floor(uvy);
            var fuvx = uvx - iuvx;
            var fuvy = uvy - iuvy;
            var buvx = 1.0 - fuvx;
            var buvy = 1.0 - fuvy;
            var x0 = ((int)iuvx) % Width;
            var y0 = ((int)iuvy) % Height;
            if (x0 < 0) x0 += Width;
            if (y0 < 0) y0 += Height;
            int x1 = (x0 + 1) % Width;
            int y1 = (y0 + 1) % Height;
            int i00 = (x0 + y0 * Width);
            int i01 = (x0 + y1 * Width);
            int i10 = (x1 + y0 * Width);
            int i11 = (x1 + y1 * Width);
            var f00 = Colour.ToFloat(Data[i00]);
            var f01 = Colour.ToFloat(Data[i01]);
            var f10 = Colour.ToFloat(Data[i10]);
            var f11 = Colour.ToFloat(Data[i11]);
            var bx0 = (f00 * buvx) + (f10 * fuvx);
            var bx1 = (f01 * buvx) + (f11 * fuvx);
            var by0 = (bx0 * buvy) + (bx1 * fuvy);
            return by0;
        }
        public double SampleA8Bicubic(double u, double v)
        {
            //high precision bicubic interpolation
            if (Data == null) return default;
            if (Format != TextureFormat.A8) return default;
            var uvx = u * Width;
            var uvy = v * Height;
            var iuvx = Math.Floor(uvx);
            var iuvy = Math.Floor(uvy);
            var fuvx = uvx - iuvx;
            var fuvy = uvy - iuvy;
            var x0 = (((int)iuvx) - 1) % Width;//need a 4x4 sample grid starting at iuv-1
            var y0 = (((int)iuvy) - 1) % Height;
            if (x0 < 0) x0 += Width;
            if (y0 < 0) y0 += Height;
            var x1 = (x0 + 1) % Width;
            var x2 = (x0 + 2) % Width;
            var x3 = (x0 + 3) % Width;
            var iy0 = (y0) * Width;
            var iy1 = ((y0 + 1) % Height) * Width;
            var iy2 = ((y0 + 2) % Height) * Width;
            var iy3 = ((y0 + 3) % Height) * Width;
            Matrix4x4 patch;
            patch.M11 = Colour.ToFloat(Data[iy0 + x0]);//ideally this texture should be float32 already,
            patch.M21 = Colour.ToFloat(Data[iy0 + x1]);//to save doing all this float converting
            patch.M31 = Colour.ToFloat(Data[iy0 + x2]);
            patch.M41 = Colour.ToFloat(Data[iy0 + x3]);
            patch.M12 = Colour.ToFloat(Data[iy1 + x0]);
            patch.M22 = Colour.ToFloat(Data[iy1 + x1]);
            patch.M32 = Colour.ToFloat(Data[iy1 + x2]);
            patch.M42 = Colour.ToFloat(Data[iy1 + x3]);
            patch.M13 = Colour.ToFloat(Data[iy2 + x0]);
            patch.M23 = Colour.ToFloat(Data[iy2 + x1]);
            patch.M33 = Colour.ToFloat(Data[iy2 + x2]);
            patch.M43 = Colour.ToFloat(Data[iy2 + x3]);
            patch.M14 = Colour.ToFloat(Data[iy3 + x0]);
            patch.M24 = Colour.ToFloat(Data[iy3 + x1]);
            patch.M34 = Colour.ToFloat(Data[iy3 + x2]);
            patch.M44 = Colour.ToFloat(Data[iy3 + x3]);
            var h = Matrix4x4Ext.BicubicInterpolate(patch, fuvx, fuvy);
            return h;
        }
        public float SampleA8Bicubic(float u, float v)
        {
            //standard precision bicubic interpolation
            if (Data == null) return default;
            if (Format != TextureFormat.A8) return default;
            var uvx = u * Width;
            var uvy = v * Height;
            var iuvx = MathF.Floor(uvx);
            var iuvy = MathF.Floor(uvy);
            var fuvx = uvx - iuvx;
            var fuvy = uvy - iuvy;
            var x0 = (((int)iuvx) - 1) % Width;//need a 4x4 sample grid starting at iuv-1
            var y0 = (((int)iuvy) - 1) % Height;
            if (x0 < 0) x0 += Width;
            if (y0 < 0) y0 += Height;
            var x1 = (x0 + 1) % Width;
            var x2 = (x0 + 2) % Width;
            var x3 = (x0 + 3) % Width;
            var iy0 = (y0) * Width;
            var iy1 = ((y0 + 1) % Height) * Width;
            var iy2 = ((y0 + 2) % Height) * Width;
            var iy3 = ((y0 + 3) % Height) * Width;
            Matrix4x4 patch;
            patch.M11 = Colour.ToFloat(Data[iy0 + x0]);//ideally this texture should be float32 already,
            patch.M21 = Colour.ToFloat(Data[iy0 + x1]);//to save doing all this float converting
            patch.M31 = Colour.ToFloat(Data[iy0 + x2]);
            patch.M41 = Colour.ToFloat(Data[iy0 + x3]);
            patch.M12 = Colour.ToFloat(Data[iy1 + x0]);
            patch.M22 = Colour.ToFloat(Data[iy1 + x1]);
            patch.M32 = Colour.ToFloat(Data[iy1 + x2]);
            patch.M42 = Colour.ToFloat(Data[iy1 + x3]);
            patch.M13 = Colour.ToFloat(Data[iy2 + x0]);
            patch.M23 = Colour.ToFloat(Data[iy2 + x1]);
            patch.M33 = Colour.ToFloat(Data[iy2 + x2]);
            patch.M43 = Colour.ToFloat(Data[iy2 + x3]);
            patch.M14 = Colour.ToFloat(Data[iy3 + x0]);
            patch.M24 = Colour.ToFloat(Data[iy3 + x1]);
            patch.M34 = Colour.ToFloat(Data[iy3 + x2]);
            patch.M44 = Colour.ToFloat(Data[iy3 + x3]);
            var h = Matrix4x4Ext.BicubicInterpolate(patch, fuvx, fuvy);
            return h;
        }

        public virtual void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            if (string.IsNullOrEmpty(Name) == false)
            {
                var dds = reader.ReadExternal(Name + ".dds");
                var tex = (dds != null) ? DDSIO.GetTexture(dds) : null;
                if (tex != null)
                {
                    Format = tex.Format;
                    Width = tex.Width;
                    Height = tex.Height;
                    Depth = tex.Depth;
                    Stride = tex.Stride;
                    MipLevels = tex.MipLevels;
                    Data = tex.Data;
                }
            }
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            if (string.IsNullOrEmpty(Name) == false)
            {
                writer.WriteString("Name", Name);
                var dds = (Data != null) ? DDSIO.GetDDSFile(this) : null;
                if (dds != null)
                {
                    writer.WriteExternal(Name + ".dds", dds);
                }
            }
        }
    }

    public enum TextureFormat : uint
    {
        Unknown = 0,

        // fourCC
        BC1 = 71, //BC1_UNorm //DXT1
        BC2 = 74, //BC2_UNorm //DXT3
        BC3 = 77, //BC3_UNorm //DXT5
        BC4 = 80, //BC4_UNorm //ATI1
        BC5 = 83, //BC5_UNorm //ATI2
        BC6H = 95,//BC6H_Uf16
        BC7 = 98, //BC7_UNorm
        
        BC1SRGB = 72,//BC1_UNorm_SRgb
        BC2SRGB = 75,//BC2_UNorm_SRgb
        BC3SRGB = 78,//BC3_UNorm_SRgb
        BC7SRGB = 99,//BC7_UNorm_SRgb

        //uncompressed
        L8 = 61, //R8_UNorm
        A8 = 65, //A8_UNorm
        R8G8U = 49,
        A1R5G5B5 = 86, //B5G5R5A1_UNorm
        A8R8G8B8 = 87, //B8G8R8A8_UNorm
        A8B8G8R8 = 28, //R8G8B8A8_UNorm

        A8R8G8B8SRGB = 91,//B8G8R8A8_UNorm_SRgb
        A8B8G8R8SRGB = 29,//R8G8B8A8_UNorm_SRgb

        R11G11B10F = 26, //R11G11B10_FLOAT
        R10G10B10A2 = 24, //R10G10B10A2_UNorm
        R16G16B16A16F = 10, //R16G16B16A16_Float
        R16G16B16A16U = 11, //R16G16B16A16_UNorm
        R16F = 54, //R16_Float
        R16U = 56, //R16_UNorm

        R32G32B32A32F = 2, //R32G32B32A32_Float
        R32F = 41,
        R32UI = 42,
    }

    public static class TextureFormats
    {
        public static Format GetDXGIFormat(TextureFormat fmt)
        {
            switch (fmt)
            {
                // compressed
                case TextureFormat.BC1: return Format.BC1_UNorm;
                case TextureFormat.BC2: return Format.BC2_UNorm;
                case TextureFormat.BC3: return Format.BC3_UNorm;
                case TextureFormat.BC4: return Format.BC4_UNorm;
                case TextureFormat.BC5: return Format.BC5_UNorm;
                case TextureFormat.BC6H: return Format.BC6H_Uf16;
                case TextureFormat.BC7: return Format.BC7_UNorm;

                case TextureFormat.BC1SRGB: return Format.BC1_UNorm_SRgb;
                case TextureFormat.BC2SRGB: return Format.BC2_UNorm_SRgb;
                case TextureFormat.BC3SRGB: return Format.BC3_UNorm_SRgb;
                case TextureFormat.BC7SRGB: return Format.BC7_UNorm_SRgb;

                // uncompressed
                case TextureFormat.L8: return Format.R8_UNorm;
                case TextureFormat.A8: return Format.A8_UNorm;
                case TextureFormat.R8G8U: return Format.R8G8_UNorm;
                case TextureFormat.A1R5G5B5: return Format.B5G5R5A1_UNorm;
                case TextureFormat.A8R8G8B8: return Format.B8G8R8A8_UNorm;
                case TextureFormat.A8B8G8R8: return Format.R8G8B8A8_UNorm;

                case TextureFormat.A8R8G8B8SRGB: return Format.B8G8R8A8_UNorm_SRgb;
                case TextureFormat.A8B8G8R8SRGB: return Format.R8G8B8A8_UNorm_SRgb;

                case TextureFormat.R11G11B10F: return Format.R11G11B10_Float;
                case TextureFormat.R10G10B10A2: return Format.R10G10B10A2_UNorm;
                case TextureFormat.R16G16B16A16F: return Format.R16G16B16A16_Float;
                case TextureFormat.R16G16B16A16U: return Format.R16G16B16A16_UNorm;
                case TextureFormat.R16F: return Format.R16_Float;
                case TextureFormat.R16U: return Format.R16_UNorm;

                case TextureFormat.R32G32B32A32F: return Format.R32G32B32A32_Float;
                case TextureFormat.R32F: return Format.R32_Float;
                case TextureFormat.R32UI: return Format.R32_UInt;

                default: return Format.Unknown;
            }
        }


        public static void ComputePitch(Format fmt, int width, int height, out int rowPitch, out int slicePitch, uint flags)
        {
            int nbw, nbh;
            switch (fmt)
            {
                case Format.BC1_Typeless:
                case Format.BC1_UNorm:
                case Format.BC1_UNorm_SRgb:
                case Format.BC4_Typeless:
                case Format.BC4_UNorm:
                case Format.BC4_SNorm:
                    nbw = Math.Max(1, (width + 3) / 4);
                    nbh = Math.Max(1, (height + 3) / 4);
                    rowPitch = nbw * 8;
                    slicePitch = rowPitch * nbh;
                    break;
                case Format.BC2_Typeless:
                case Format.BC2_UNorm:
                case Format.BC2_UNorm_SRgb:
                case Format.BC3_Typeless:
                case Format.BC3_UNorm:
                case Format.BC3_UNorm_SRgb:
                case Format.BC5_Typeless:
                case Format.BC5_UNorm:
                case Format.BC5_SNorm:
                case Format.BC6H_Typeless:
                case Format.BC6H_Uf16:
                case Format.BC6H_Sf16:
                case Format.BC7_Typeless:
                case Format.BC7_UNorm:
                case Format.BC7_UNorm_SRgb:
                    nbw = Math.Max(1, (width + 3) / 4);
                    nbh = Math.Max(1, (height + 3) / 4);
                    rowPitch = nbw * 16;
                    slicePitch = rowPitch * nbh;
                    break;

                case Format.R8G8_B8G8_UNorm:
                case Format.G8R8_G8B8_UNorm:
                case Format.YUY2:
                    rowPitch = ((width + 1) >> 1) * 4;
                    slicePitch = rowPitch * height;
                    break;

                case Format.Y210:
                case Format.Y216:
                    rowPitch = ((width + 1) >> 1) * 8;
                    slicePitch = rowPitch * height;
                    break;

                case Format.NV12:
                case Format.Opaque420:
                    rowPitch = ((width + 1) >> 1) * 2;
                    slicePitch = rowPitch * (height + ((height + 1) >> 1));
                    break;

                case Format.P010:
                case Format.P016:
                    //case Format.XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT:
                    //case Format.XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS:
                    //case Format.XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT:
                    rowPitch = ((width + 1) >> 1) * 4;
                    slicePitch = rowPitch * (height + ((height + 1) >> 1));
                    break;

                case Format.NV11:
                    rowPitch = ((width + 3) >> 2) * 4;
                    slicePitch = rowPitch * height * 2;
                    break;

                //case Format.WIN10_DXGI_FORMAT_P208:
                //    rowPitch = ((width + 1) >> 1) * 2;
                //    slicePitch = rowPitch * height * 2;
                //    break;

                //case Format.WIN10_DXGI_FORMAT_V208:
                //    rowPitch = width;
                //    slicePitch = rowPitch * (height + (((height + 1) >> 1) * 2));
                //    break;

                //case Format.WIN10_DXGI_FORMAT_V408:
                //    rowPitch = width;
                //    slicePitch = rowPitch * (height + ((height >> 1) * 4));
                //    break;

                default:
                    int bpp = FormatHelper.SizeOfInBytes(fmt) * 8;
                    // Default byte alignment
                    rowPitch = (width * bpp + 7) / 8;
                    slicePitch = rowPitch * height;
                    break;
            }
        }

    }





    public struct TextureSampler
    {
        private uint Value;

        public TextureSamplerFilter Filter
        {
            get
            {
                return (TextureSamplerFilter)(Value & 0xF);
            }
            set
            {
                Value = (Value & 0xFFF0) + (((uint)value) & 0xF);
            }
        }
        public TextureAddressMode ModeU
        {
            get
            {
                return (TextureAddressMode)((Value >> 4) & 0xF);
            }
            set
            {
                Value = (Value & 0xFF0F) + ((((uint)value) & 0xF) << 4);
            }
        }
        public TextureAddressMode ModeV
        {
            get
            {
                return (TextureAddressMode)((Value >> 8) & 0xF);
            }
            set
            {
                Value = (Value & 0xF0FF) + ((((uint)value) & 0xF) << 8);
            }
        }
        public TextureAddressMode ModeW
        {
            get
            {
                return (TextureAddressMode)((Value >> 12) & 0xF);
            }
            set
            {
                Value = (Value & 0x0FFF) + ((((uint)value) & 0xF) << 12);
            }
        }

        public static TextureSampler PointWrap = Create(TextureSamplerFilter.Point, TextureAddressMode.Wrap);
        public static TextureSampler PointClamp = Create(TextureSamplerFilter.Point, TextureAddressMode.Clamp);
        public static TextureSampler PointMirror = Create(TextureSamplerFilter.Point, TextureAddressMode.Mirror);
        public static TextureSampler LinearWrap = Create(TextureSamplerFilter.Linear, TextureAddressMode.Wrap);
        public static TextureSampler LinearClamp = Create(TextureSamplerFilter.Linear, TextureAddressMode.Clamp);
        public static TextureSampler LinearMirror = Create(TextureSamplerFilter.Linear, TextureAddressMode.Mirror);
        public static TextureSampler AnisotropicWrap = Create(TextureSamplerFilter.Anisotropic, TextureAddressMode.Wrap);
        public static TextureSampler AnisotropicClamp = Create(TextureSamplerFilter.Anisotropic, TextureAddressMode.Clamp);
        public static TextureSampler AnisotropicMirror = Create(TextureSamplerFilter.Anisotropic, TextureAddressMode.Mirror);

        public static TextureSampler Create(TextureSamplerFilter filter, TextureAddressMode modeU, TextureAddressMode modeV, TextureAddressMode modeW)
        {
            var t = new TextureSampler()
            {
                Filter = filter,
                ModeU = modeU,
                ModeV = modeV,
                ModeW = modeW,
            };
            return t;
        }
        public static TextureSampler Create(TextureSamplerFilter filter, TextureAddressMode mode)
        {
            var t = new TextureSampler()
            {
                Filter = filter,
                ModeU = mode,
                ModeV = mode,
                ModeW = mode,
            };
            return t;
        }

        //public override bool Equals(object obj)
        //{
        //    return Value.Equals(obj);
        //}
        //public override int GetHashCode()
        //{
        //    return Value.GetHashCode();
        //}
        public override string ToString()
        {
            return Filter.ToString() + ", " + ModeU.ToString() + ", " + ModeV.ToString() + ", " + ModeW.ToString();
        }
    }

    public enum TextureSamplerFilter
    {
        Point = 0,
        Linear = 1,
        Anisotropic = 2,
    }

    [TC(typeof(EXP))] public class TexturePack : FilePack
    {
        public Dictionary<string, Texture> Textures { get; set; }

        public TexturePack() : base(null) { }
        public TexturePack(GameArchiveFileInfo info) : base(info)
        { }

        public override void Load(byte[] data)
        {
            //TODO
        }
        public override byte[] Save()
        {
            //TODO
            return null;
        }
        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
        }

        public virtual void BuildFromTextureList(List<Texture> textures)
        {
            Textures = new Dictionary<string, Texture>();
            foreach (var tex in textures)
            {
                Textures[tex.Name] = tex;
                tex.Pack = this;
            }
        }
    }

}
