using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CodeX.Core.Engine;
using SharpDX.WIC;

namespace CodeX.Core.Utilities
{
    public static class ImageUtil
    {

        public static Texture CreateTextureFromFile(string fileName)
        {
            var filedata = File.ReadAllBytes(fileName);
            using (var memstream = new MemoryStream(filedata))
            {
                using (var factory = new ImagingFactory2())
                {
                    using (var bitmapDecoder = new BitmapDecoder(factory, memstream, DecodeOptions.CacheOnDemand))
                    {
                        var source = new FormatConverter(factory);
                        var frame = bitmapDecoder.GetFrame(0);
                        var format = PixelFormat.Format32bppRGBA;
                        var dither = BitmapDitherType.None;
                        var paltype = BitmapPaletteType.Custom;

                        source.Initialize(frame, format, dither, null, 0.0, paltype);

                        var width = source.Size.Width;
                        var height = source.Size.Height;
                        var stride = width * 4;
                        var bytesize = height * stride;
                        var data = new byte[bytesize];

                        source.CopyPixels(data, stride);

                        var tex = new Texture();
                        tex.Format = TextureFormat.A8B8G8R8;//TODO: auto detect format from the file instead of only RGBA
                        tex.Width = (ushort)width;
                        tex.Height = (ushort)height;
                        tex.Depth = 1;
                        tex.Stride = (ushort)stride;
                        tex.MipLevels = 1;
                        tex.Data = data;
                        tex.Name = Path.GetFileNameWithoutExtension(fileName);

                        return tex;
                    }
                }
            }
        }
    }
}
