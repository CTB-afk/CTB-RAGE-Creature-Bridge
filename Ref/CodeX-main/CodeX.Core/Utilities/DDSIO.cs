/*
	Copyright(c) 2015 Neodymium

	Permission is hereby granted, free of charge, to any person obtaining a copy
	of this software and associated documentation files (the "Software"), to deal
	in the Software without restriction, including without limitation the rights
	to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
	copies of the Software, and to permit persons to whom the Software is
	furnished to do so, subject to the following conditions:

	The above copyright notice and this permission notice shall be included in
	all copies or substantial portions of the Software.

	THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
	IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
	FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
	AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
	LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
	OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
	THE SOFTWARE.
*/

//DDSIO: stolen and translated




// #region License
// /*
// Microsoft Public License (Ms-PL)
// MonoGame - Copyright © 2009 The MonoGame Team
// 
// All rights reserved.
// 
// This license governs use of the accompanying software. If you use the software, you accept this license. If you do not
// accept the license, do not use the software.
// 
// 1. Definitions
// The terms "reproduce," "reproduction," "derivative works," and "distribution" have the same meaning here as under 
// U.S. copyright law.
// 
// A "contribution" is the original software, or any additions or changes to the software.
// A "contributor" is any person that distributes its contribution under this license.
// "Licensed patents" are a contributor's patent claims that read directly on its contribution.
// 
// 2. Grant of Rights
// (A) Copyright Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, 
// each contributor grants you a non-exclusive, worldwide, royalty-free copyright license to reproduce its contribution, prepare derivative works of its contribution, and distribute its contribution or any derivative works that you create.
// (B) Patent Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, 
// each contributor grants you a non-exclusive, worldwide, royalty-free license under its licensed patents to make, have made, use, sell, offer for sale, import, and/or otherwise dispose of its contribution in the software or derivative works of the contribution in the software.
// 
// 3. Conditions and Limitations
// (A) No Trademark License- This license does not grant you rights to use any contributors' name, logo, or trademarks.
// (B) If you bring a patent claim against any contributor over patents that you claim are infringed by the software, 
// your patent license from such contributor to the software ends automatically.
// (C) If you distribute any portion of the software, you must retain all copyright, patent, trademark, and attribution 
// notices that are present in the software.
// (D) If you distribute any portion of the software in source code form, you may do so only under this license by including 
// a complete copy of this license with your distribution. If you distribute any portion of the software in compiled or object 
// code form, you may only do so under a license that complies with this license.
// (E) The software is licensed "as-is." You bear the risk of using it. The contributors give no express warranties, guarantees
// or conditions. You may have additional consumer rights under your local laws which this license cannot change. To the extent
// permitted under your local laws, the contributors exclude the implied warranties of merchantability, fitness for a particular
// purpose and non-infringement.
// */
// #endregion License

//DecompressDXT: ripped from MonoGame - todo: reinterpret to remove stupid license



//additional dds importing code modified from: https://gist.github.com/spazzarama/2710d020d1d615cde20c607711655167
// DDSTextureLoader Ported to C# by Justin Stenning, March 2017
//--------------------------------------------------------------------------------------
// File: DDSTextureLoader.cpp
//
// Functions for loading a DDS texture and creating a Direct3D runtime resource for it
//
// Note these functions are useful as a light-weight runtime loader for DDS files. For
// a full-featured DDS file reader, writer, and texture processing pipeline see
// the 'Texconv' sample and the 'DirectXTex' library.
//
// THIS CODE AND INFORMATION IS PROVIDED "AS IS" WITHOUT WARRANTY OF
// ANY KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO
// THE IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
//
// Copyright (c) Microsoft Corporation. All rights reserved.
//
// http://go.microsoft.com/fwlink/?LinkId=248926
// http://go.microsoft.com/fwlink/?LinkId=248929
//--------------------------------------------------------------------------------------


using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Utilities
{
    public static class DDSIO
    {


        public static byte[] GetPixels(Texture texture, int mip, int arrslice = 0, uint rgbamask = 0xFFFFFFFF, bool gammaCorrection = false)
        {
            //dexyfex version
            var format = GetDXGIFormat(texture.Format);
            var img = GetImageStruct(texture, format);
            var images = GetMipmapImages(img, format);
            var meta = GetImageMetadata(img, format);

            if (meta.dimension != TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D)
                throw new Exception("Can only GetPixels from Texture2D.");


            var slicemip = arrslice * img.MipMapLevels + mip;
            var i0 = images[Math.Min(Math.Max(slicemip, 0), images.Length - 1)];

            int ddsRowPitch, ddsSlicePitch;
            DXTex.ComputePitch(meta.format, i0.width, i0.height, out ddsRowPitch, out ddsSlicePitch, 0);

            if (i0.slicePitch == ddsSlicePitch)
            { }
            else
            { }

            int w = i0.width;
            int h = i0.height;
            int imglen = i0.slicePitch;// h * i0.rowPitch;
            byte[] imgdata = new byte[imglen];
            byte[] px = null;// = new byte[w * h * 4];

            if (i0.pixels + imglen > img.Data.Length)
            { throw new Exception("Mipmap not in texture!"); }

            Buffer.BlockCopy(img.Data, i0.pixels, imgdata, 0, imglen);

            bool swaprb = true;

            switch (format)
            {
                // compressed
                case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM: // TextureFormat.D3DFMT_DXT1
                case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                    px = DecompressDxt1(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM: // TextureFormat.D3DFMT_DXT3
                case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                    px = DecompressDxt3(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM: // TextureFormat.D3DFMT_DXT5
                case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                    px = DecompressDxt5(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM: // TextureFormat.D3DFMT_ATI1
                    px = DecompressBC4(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM: // TextureFormat.D3DFMT_ATI2
                    px = DecompressBC5(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16:
                    px = DecompressBC6(imgdata, w, h);//BC6 TODO!!
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM: // TextureFormat.D3DFMT_BC7
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                    px = DecompressBC7(imgdata, w, h);
                    break;

                // uncompressed
                case DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM: // TextureFormat.D3DFMT_A1R5G5B5
                    px = ConvertBGR5A1ToRGBA8(imgdata, w, h); //needs testing
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_A8_UNORM:       // TextureFormat.D3DFMT_A8
                    px = ConvertA8ToRGBA8(imgdata, w, h);
                    swaprb = false;
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM_SRGB:
                case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM: // TextureFormat.D3DFMT_A8B8G8R8
                    px = imgdata;
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_R8_UNORM:       // TextureFormat.D3DFMT_L8
                    px = ConvertR8ToRGBA8(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM_SRGB:
                case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM: // TextureFormat.D3DFMT_A8R8G8B8
                    px = imgdata;
                    swaprb = false;
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM:
                    px = ConvertR8G8ToRGBA8(imgdata, w, h);
                    break;

                case DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM: // TextureFormat.R10G10B10A2
                    px = ConvertRGB10A2ToRGBA8(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT: // TextureFormat.R16G16B16A16F
                case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM: // TextureFormat.R16G16B16A16U
                    px = ConvertRGBA16ToRGBA8(imgdata, w, h);
                    break;
                case DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT: // TextureFormat.R16F
                case DXGI_FORMAT.DXGI_FORMAT_R16_UNORM: // TextureFormat.R16U
                    px = ConvertR16ToRGBA8(imgdata, w, h);
                    break;

                case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT:
                    px = ConvertRGBA32FToRGBA8(imgdata, w, h);
                    break;

                case DXGI_FORMAT.DXGI_FORMAT_R11G11B10_FLOAT:
                    px = ConvertR11G11B10FToRGBA8(imgdata, w, h);
                    break;

                default:
                    break; //shouldn't get here...
            }

            if (px != null)
            {
                int pxc = px.Length / 4;// w * h;
                if (swaprb)
                {
                    for (int i = 0; i < pxc; i++)
                    {
                        int ib = i * 4;
                        byte p2 = px[ib + 2];
                        px[ib + 2] = px[ib];
                        px[ib] = p2;
                    }
                }
                if (gammaCorrection)
                {
                    bool needsCorrection = false;
                    switch (format)
                    {
                        case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM_SRGB:
                        case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM_SRGB:
                            needsCorrection = true;
                            break;
                    }
                    if (needsCorrection)
                    {
                        for (int i = 0; i < pxc; i++)
                        {
                            var i4 = i * 4;
                            var c = BufferUtil.ReadColour(px, i4);
                            var v = (Vector4)c;
                            var corrected = v.Pow(2.2f);
                            var cc = (Colour)corrected;//crunch.. say sorry to those dark values
                            cc.A = c.A;//keep the original alpha
                            BufferUtil.WriteColour(px, i4, ref cc);
                        }
                    }
                }
                if (rgbamask != 0xFFFFFFFF)
                {
                    var maskr = ((rgbamask >> 24) & 0xFF);
                    var maskg = ((rgbamask >> 16) & 0xFF);
                    var maskb = ((rgbamask >> 8) & 0xFF);
                    var maska = (rgbamask & 0xFF);
                    var numsources = 0;//how many channels to use as source
                    var chsource = 0;//index of source channel to use
                    if (maskr > 0) { numsources++; chsource = 2; }
                    if (maskg > 0) { numsources++; chsource = 1; }
                    if (maskb > 0) { numsources++; chsource = 0; }
                    if (maska > 0) { numsources++; chsource = 3; }
                    var fillalpha = (numsources != 4);//replace alpha channel with 0xFF
                    var mono = (numsources == 1);
                    for (int i = 0; i < pxc; i++)
                    {
                        var ib = i * 4;
                        if (mono)
                        {
                            var src = px[ib + chsource];
                            px[ib] = src;
                            px[ib + 1] = src;
                            px[ib + 2] = src;
                            px[ib + 3] = 0xFF;
                        }
                        else
                        {
                            px[ib] = (byte)(px[ib] & maskr);
                            px[ib + 1] = (byte)(px[ib + 1] & maskg);
                            px[ib + 2] = (byte)(px[ib + 2] & maskb);
                            px[ib + 3] = fillalpha ? (byte)0xFF : (byte)(px[ib + 2] & maska);
                        }
                    }
                }
            }


            return px;
        }



        public static byte[] GetDDSFile(Texture texture)
        {
            var format = GetDXGIFormat(texture.Format);
            ImageStruct img = GetImageStruct(texture, format);
            Image[] images = GetMipmapImages(img, format);
            TexMetadata meta = GetImageMetadata(img, format);




            MemoryStream ms = new MemoryStream();
            BinaryWriter bw = new BinaryWriter(ms);

            int nimages = images.Length;// img.MipMapLevels;

            // Create DDS Header
            int required;
            if (!DXTex._EncodeDDSHeader(meta, 0, bw, out required))
            {
                throw new Exception("Couldn't make DDS header");
            }

            // Write images
            switch (meta.dimension)
            {
                case TEX_DIMENSION.TEX_DIMENSION_TEXTURE1D:
                case TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D:
                    {
                        int index = 0;
                        for (int item = 0; item < meta.arraySize; ++item)
                        {
                            for (int level = 0; level < meta.mipLevels; ++level, ++index)
                            {
                                if (index >= nimages)
                                    throw new Exception("Tried to write mip out of range");
                                if (images[index].rowPitch <= 0)
                                    throw new Exception("Invalid row pitch.");
                                if (images[index].slicePitch <= 0)
                                    throw new Exception("Invalid slice pitch.");
                                //if (images[index].pixels)
                                //    return E_POINTER;

                                int ddsRowPitch, ddsSlicePitch;
                                DXTex.ComputePitch(meta.format, images[index].width, images[index].height, out ddsRowPitch, out ddsSlicePitch, 0);// CP_FLAGS.CP_FLAGS_NONE);

                                if (images[index].slicePitch == ddsSlicePitch)
                                {
                                    int lengt = ddsSlicePitch;
                                    if (images[index].pixels + ddsSlicePitch > img.Data.Length)
                                    {
                                        lengt = img.Data.Length - images[index].pixels;
                                        if (lengt <= 0)
                                        {
                                            //throw new Exception("Not enough data to read...");
                                        }
                                    }
                                    if (lengt > 0)
                                    {
                                        bw.Write(img.Data, images[index].pixels, lengt);
                                    }
                                }
                                else
                                {
                                    int rowPitch = images[index].rowPitch;
                                    if (rowPitch < ddsRowPitch)
                                    {
                                        // DDS uses 1-byte alignment, so if this is happening then the input pitch isn't actually a full line of data
                                        throw new Exception("Input pitch isn't a full line of data");
                                    }

                                    int sPtr = images[index].pixels;

                                    int lines = DXTex.ComputeScanlines(meta.format, images[index].height);
                                    for (int j = 0; j < lines; ++j)
                                    {
                                        bw.Write(img.Data, sPtr, ddsRowPitch);
                                        sPtr += rowPitch;
                                    }
                                }
                            }
                        }
                    }
                    break;

                case TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D:
                    {
                        if (meta.arraySize != 1)
                            throw new Exception("Texture3D must have arraySize == 1"); //return null;// E_FAIL;

                        int d = meta.depth;

                        int index = 0;
                        for (int level = 0; level < meta.mipLevels; ++level)
                        {
                            for (int slice = 0; slice < d; ++slice, ++index)
                            {
                                if (index >= nimages)
                                    throw new Exception("Tried to write mip out of range");
                                if (images[index].rowPitch <= 0)
                                    throw new Exception("Invalid row pitch.");
                                if (images[index].slicePitch <= 0)
                                    throw new Exception("Invalid slice pitch.");
                                //if (!images[index].pixels)
                                //    return E_POINTER;

                                int ddsRowPitch, ddsSlicePitch;
                                DXTex.ComputePitch(meta.format, images[index].width, images[index].height, out ddsRowPitch, out ddsSlicePitch, 0);// CP_FLAGS_NONE);

                                if (images[index].slicePitch == ddsSlicePitch)
                                {
                                    bw.Write(img.Data, images[index].pixels, ddsSlicePitch);
                                }
                                else
                                {
                                    int rowPitch = images[index].rowPitch;
                                    if (rowPitch < ddsRowPitch)
                                    {
                                        // DDS uses 1-byte alignment, so if this is happening then the input pitch isn't actually a full line of data
                                        throw new Exception("Input pitch isn't a full line of data");
                                    }

                                    int sPtr = images[index].pixels;

                                    int lines = DXTex.ComputeScanlines(meta.format, images[index].height);
                                    for (int j = 0; j < lines; ++j)
                                    {
                                        bw.Write(img.Data, sPtr, ddsRowPitch);
                                        sPtr += rowPitch;
                                    }
                                }
                            }

                            if (d > 1)
                                d >>= 1;
                        }
                    }
                    break;

                default:
                    throw new Exception("Unsupported texture dimension");
            }


            byte[] buff = ms.GetBuffer();
            byte[] outbuf = new byte[ms.Length]; //need to copy to the right size buffer for File.WriteAllBytes().
            Array.Copy(buff, outbuf, outbuf.Length);

            return outbuf;
        }


        public static Texture GetTexture(byte[] ddsfile)
        {
            var ms = new MemoryStream(ddsfile);
            var br = new BinaryReader(ms);

            var header = new DDS_HEADER();
            var header10 = new DDS_HEADER_DXT10();
            var useheader10 = false;

            if (!DXTex._ReadDDSHeader(br, out header, out header10, out useheader10))
            { return null; }

            var width = header.dwWidth;
            var height = header.dwHeight;
            var depth = header.dwDepth;
            var mipCount = header.dwMipMapCount;
            if (mipCount == 0)
            {
                mipCount = 1;
            }

            TEX_DIMENSION resDim = 0;
            uint arraySize = 1;
            DXGI_FORMAT format = DXGI_FORMAT.DXGI_FORMAT_UNKNOWN;
            bool isCubeMap = false;

            if (useheader10)
            {
                arraySize = header10.arraySize;
                format = header10.dxgiFormat;
                resDim = (TEX_DIMENSION)header10.resourceDimension;

                if (arraySize == 0) throw new Exception("ArraySize was 0! This isn't supported...");
                switch (format)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_AI44:
                    case DXGI_FORMAT.DXGI_FORMAT_IA44:
                    case DXGI_FORMAT.DXGI_FORMAT_P8:
                    case DXGI_FORMAT.DXGI_FORMAT_A8P8:
                        throw new NotSupportedException(string.Format("{0} DXGI format is not supported", format.ToString()));
                    default:
                        if (DXTex.BitsPerPixel(format) == 0)
                            throw new NotSupportedException(string.Format("{0} DXGI format is not supported", format.ToString()));
                        break;
                }
                switch (resDim)
                {
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE1D:
                        if ((header.dwFlags & DXTex.DDS_HEIGHT) > 0 && height != 1) throw new NotSupportedException("1D texture's height wasn't 1!");
                        height = 1; // D3DX writes 1D textures with a fixed Height of 1
                        depth = arraySize;
                        break;
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D:
                        if ((header10.miscFlag & (uint)TEX_MISC_FLAG.TEX_MISC_TEXTURECUBE) > 0) { arraySize *= 6; isCubeMap = true; }
                        depth = arraySize;
                        break;
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D:
                        if ((header.dwFlags & DXTex.DDS_HEADER_FLAGS_VOLUME) == 0) throw new ArgumentException("3D texture without volume flag!");
                        if (arraySize > 1) throw new ArgumentException("3D texture with ArraySize > 1!");
                        break;
                    default: throw new ArgumentException("Unknown resource dimension!");
                }
            }
            else
            {
                format = header.ddspf.GetDXGIFormat();

                if (format == DXGI_FORMAT.DXGI_FORMAT_UNKNOWN) throw new ArgumentException("Unknown DDS format.");
                if ((header.dwFlags & DXTex.DDS_HEADER_FLAGS_VOLUME) > 0)
                {
                    resDim = TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D;
                }
                else
                {
                    if ((header.dwCaps2 & DXTex.DDS_CUBEMAP) > 0)
                    {
                        if ((header.dwCaps2 & DXTex.DDS_CUBEMAP_ALLFACES) != DXTex.DDS_CUBEMAP_ALLFACES) throw new ArgumentException("Not all faces in cubemap exist!");//requires all 6 faces
                        arraySize = 6;
                        isCubeMap = true;
                    }
                    depth = arraySize;
                    resDim = TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D;
                    // Note there's no way for a legacy Direct3D 9 DDS to express a '1D' texture
                }
                if (DXTex.BitsPerPixel(format) == 0) throw new Exception(string.Format("{0} DXGI format is not supported", format.ToString()));
            }

            if (isCubeMap)
            { }



            var brem = ms.Length - ms.Position;
            var ddsdata = br.ReadBytes((int)brem);



            DXTex.ComputePitch(format, (int)width, (int)height, out int rowPitch, out int slicePitch, 0);
            var stride = slicePitch / height;

            var miph = (int)height;
            var mipw = (int)width;
            var totlen = 0;
            for (int i = 0; i < mipCount; i++)
            {
                DXTex.ComputePitch(format, mipw, miph, out var miprowPitch, out var mipslicePitch, 0);
                var mipscanlines = DXTex.ComputeScanlines(format, miph);
                if (miprowPitch * mipscanlines != mipslicePitch)
                { }
                mipw /= 2;
                miph /= 2;
                totlen += mipslicePitch;
            }
            totlen *= (int)arraySize;

            if (ddsdata.Length != totlen)
            { }


            var tex = new Texture();
            tex.Width = (ushort)width;
            tex.Height = (ushort)height;
            tex.Depth = (ushort)depth;
            tex.MipLevels = (byte)mipCount;
            tex.Format = GetTextureFormat(format);
            tex.Stride = (ushort)stride;
            tex.Data = ddsdata;

            return tex;
        }




        public static TextureFormat GetTextureFormat(DXGI_FORMAT f)
        {
            switch (f)
            {
                // compressed
                case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM: return TextureFormat.BC1;
                case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM: return TextureFormat.BC2;
                case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM: return TextureFormat.BC3;
                case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM: return TextureFormat.BC4;
                case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM: return TextureFormat.BC5;
                case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16: return TextureFormat.BC6H;
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM: return TextureFormat.BC7;

                case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB: return TextureFormat.BC1SRGB;
                case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB: return TextureFormat.BC2SRGB;
                case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB: return TextureFormat.BC3SRGB;
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB: return TextureFormat.BC7SRGB;

                // uncompressed
                case DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM: return TextureFormat.A1R5G5B5;
                case DXGI_FORMAT.DXGI_FORMAT_A8_UNORM: return TextureFormat.A8;
                case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM: return TextureFormat.A8B8G8R8;
                case DXGI_FORMAT.DXGI_FORMAT_R8_UNORM: return TextureFormat.L8;
                case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM: return TextureFormat.A8R8G8B8;
                case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM: return TextureFormat.A8R8G8B8;
                case DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM: return TextureFormat.R8G8U;

                case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM_SRGB: return TextureFormat.A8R8G8B8SRGB;
                case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM_SRGB: return TextureFormat.A8B8G8R8SRGB;

                case DXGI_FORMAT.DXGI_FORMAT_R11G11B10_FLOAT: return TextureFormat.R11G11B10F;
                case DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM: return TextureFormat.R10G10B10A2;
                case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT: return TextureFormat.R16G16B16A16F;
                case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM: return TextureFormat.R16G16B16A16U; 
                case DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT: return TextureFormat.R16F;
                case DXGI_FORMAT.DXGI_FORMAT_R16_UNORM: return TextureFormat.R16U;

                case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT: return TextureFormat.R32G32B32A32F;
                case DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT: return TextureFormat.R32F;
                case DXGI_FORMAT.DXGI_FORMAT_R32_UINT: return TextureFormat.R32UI;

                default:
                    return (TextureFormat)0;
            }
        }

        public static DXGI_FORMAT GetDXGIFormat(TextureFormat f)
        {
            switch (f)
            {
                // compressed
                case TextureFormat.BC1: return DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM;
                case TextureFormat.BC2: return DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM;
                case TextureFormat.BC3: return DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM;
                case TextureFormat.BC4: return DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM;
                case TextureFormat.BC5: return DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM;
                case TextureFormat.BC6H: return DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16;
                case TextureFormat.BC7: return DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM;

                case TextureFormat.BC1SRGB: return DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB;
                case TextureFormat.BC2SRGB: return DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB;
                case TextureFormat.BC3SRGB: return DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB;
                case TextureFormat.BC7SRGB: return DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB;

                // uncompressed
                case TextureFormat.A1R5G5B5: return DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM;
                case TextureFormat.A8: return DXGI_FORMAT.DXGI_FORMAT_A8_UNORM;
                case TextureFormat.A8B8G8R8: return DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM;
                case TextureFormat.L8: return DXGI_FORMAT.DXGI_FORMAT_R8_UNORM;
                case TextureFormat.A8R8G8B8: return DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM;
                case TextureFormat.R8G8U: return DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM;

                case TextureFormat.A8B8G8R8SRGB: return DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM_SRGB;
                case TextureFormat.A8R8G8B8SRGB: return DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM_SRGB;

                case TextureFormat.R11G11B10F: return DXGI_FORMAT.DXGI_FORMAT_R11G11B10_FLOAT;
                case TextureFormat.R10G10B10A2: return DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM;
                case TextureFormat.R16G16B16A16F: return DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT;
                case TextureFormat.R16G16B16A16U: return DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM;
                case TextureFormat.R16F: return DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT;
                case TextureFormat.R16U: return DXGI_FORMAT.DXGI_FORMAT_R16_UNORM;

                case TextureFormat.R32G32B32A32F: return DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT;
                case TextureFormat.R32F: return DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT;
                case TextureFormat.R32UI: return DXGI_FORMAT.DXGI_FORMAT_R32_UINT;

                default:
                    return DXGI_FORMAT.DXGI_FORMAT_UNKNOWN;
            }
        }

        private static ImageStruct GetImageStruct(Texture texture, DXGI_FORMAT format)
        {
            ImageStruct img = new ImageStruct();
            img.Data = texture.Data;
            img.Width = texture.Width;
            img.Height = texture.Height;
            img.Depth = texture.Depth;
            img.MipMapLevels = texture.MipLevels;
            img.Format = (int)format;
            return img;
        }

        private static Image[] GetMipmapImages(ImageStruct img, DXGI_FORMAT format)
        {
            Image[] images = new Image[img.MipMapLevels * img.Depth];

            int buf = 0;
            int div = 1;
            int add = 0;
            for (int n = 0; n < img.Depth; n++)
            {
                for (int i = 0; i < img.MipMapLevels; i++)
                {
                    int j = n * img.MipMapLevels + i;
                    images[j].width = img.Width / div;
                    images[j].height = img.Height / div;
                    images[j].format = format; //(DXGI_FORMAT)img.Format;
                    images[j].pixels = buf + add;

                    DXTex.ComputePitch(images[j].format, images[j].width, images[j].height, out images[j].rowPitch, out images[j].slicePitch, 0);

                    add += images[j].slicePitch;
                    div *= 2;
                }
                div = 1;
            }

            return images;
        }

        private static TexMetadata GetImageMetadata(ImageStruct img, DXGI_FORMAT format)
        {
            TexMetadata meta = new TexMetadata();
            meta.width = img.Width;
            meta.height = img.Height;
            meta.depth = 1;
            meta.arraySize = img.Depth; //tex arrays have arraySize in the Depth
            meta.mipLevels = img.MipMapLevels;
            meta.miscFlags = 0; // ???
            meta.miscFlags2 = 0; // ???
            meta.format = format; //(DXGI_FORMAT)img.Format;
            meta.dimension = TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D;
            return meta;
        }


        public struct TexMetadata
        {
            public int width;
            public int height;     // Should be 1 for 1D textures
            public int depth;      // Should be 1 for 1D or 2D textures
            public int arraySize;  // For cubemap, this is a multiple of 6
            public int mipLevels;
            public uint miscFlags;
            public uint miscFlags2;
            public DXGI_FORMAT format;
            public TEX_DIMENSION dimension;

            // Returns size_t(-1) to indicate an out-of-range error
            public int ComputeIndex(int mip, int item, int slice)
            {
                if (mip >= mipLevels)
                    return -1;

                switch (dimension)
                {
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE1D:
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D:
                        if (slice > 0)
                            return -1;

                        if (item >= arraySize)
                            return -1;

                        return (item * (mipLevels) + mip);

                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D:
                        if (item > 0)
                        {
                            // No support for arrays of volumes
                            return -1;
                        }
                        else
                        {
                            int index = 0;
                            int d = depth;

                            for (int level = 0; level < mip; ++level)
                            {
                                index += d;
                                if (d > 1)
                                    d >>= 1;
                            }

                            if (slice >= d)
                                return -1;

                            index += slice;

                            return index;
                        }
                    //break;

                    default:
                        return -1;
                }
            }

            // Helper for miscFlags
            public bool IsCubemap()
            {
                return (miscFlags & (uint)TEX_MISC_FLAG.TEX_MISC_TEXTURECUBE) != 0;
            }

            public bool IsPMAlpha()
            {
                return ((miscFlags2 & (uint)TEX_MISC_FLAG.TEX_MISC2_ALPHA_MODE_MASK) == (uint)TEX_ALPHA_MODE.TEX_ALPHA_MODE_PREMULTIPLIED);
            }
            // Helpers for miscFlags2
            //public void SetAlphaMode(TEX_ALPHA_MODE mode)
            //{
            //    miscFlags2 = (miscFlags2 & ~TEX_MISC2_ALPHA_MODE_MASK) | static_cast<uint32_t>(mode);
            //}

            // Helper for dimension
            public bool IsVolumemap()
            {
                return (dimension == TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D);
            }
        }

        public struct Image
        {
            public int width;
            public int height;
            public DXGI_FORMAT format;
            public int rowPitch;
            public int slicePitch;
            public int pixels; //offset into data array...
        };

        public static class DXTex
        {
            public static void ComputePitch(DXGI_FORMAT fmt, int width, int height, out int rowPitch, out int slicePitch, uint flags)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM:
                        assert(IsCompressed(fmt));
                        {
                            int nbw = Math.Max(1, (width + 3) / 4);
                            int nbh = Math.Max(1, (height + 3) / 4);
                            rowPitch = nbw * 8;

                            slicePitch = rowPitch * nbh;
                        }
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_BC2_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_SF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                        assert(IsCompressed(fmt));
                        {
                            int nbw = Math.Max(1, (width + 3) / 4);
                            int nbh = Math.Max(1, (height + 3) / 4);
                            rowPitch = nbw * 16;

                            slicePitch = rowPitch * nbh;
                        }
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_B8G8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_G8R8_G8B8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_YUY2:
                        assert(IsPacked(fmt));
                        rowPitch = ((width + 1) >> 1) * 4;
                        slicePitch = rowPitch * height;
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_Y210:
                    case DXGI_FORMAT.DXGI_FORMAT_Y216:
                        assert(IsPacked(fmt));
                        rowPitch = ((width + 1) >> 1) * 8;
                        slicePitch = rowPitch * height;
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_NV12:
                    case DXGI_FORMAT.DXGI_FORMAT_420_OPAQUE:
                        assert(IsPlanar(fmt));
                        rowPitch = ((width + 1) >> 1) * 2;
                        slicePitch = rowPitch * (height + ((height + 1) >> 1));
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_P010:
                    case DXGI_FORMAT.DXGI_FORMAT_P016:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT:
                        assert(IsPlanar(fmt));
                        rowPitch = ((width + 1) >> 1) * 4;
                        slicePitch = rowPitch * (height + ((height + 1) >> 1));
                        break;

                    case DXGI_FORMAT.DXGI_FORMAT_NV11:
                        assert(IsPlanar(fmt));
                        rowPitch = ((width + 3) >> 2) * 4;
                        slicePitch = rowPitch * height * 2;
                        break;

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_P208:
                        assert(IsPlanar(fmt));
                        rowPitch = ((width + 1) >> 1) * 2;
                        slicePitch = rowPitch * height * 2;
                        break;

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V208:
                        assert(IsPlanar(fmt));
                        rowPitch = width;
                        slicePitch = rowPitch * (height + (((height + 1) >> 1) * 2));
                        break;

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V408:
                        assert(IsPlanar(fmt));
                        rowPitch = width;
                        slicePitch = rowPitch * (height + ((height >> 1) * 4));
                        break;

                    default:
                        assert(IsValid(fmt));
                        assert(!IsCompressed(fmt) && !IsPacked(fmt) && !IsPlanar(fmt));
                        {

                            int bpp;

                            if ((flags & (uint)CP_FLAGS.CP_FLAGS_24BPP) != 0)
                                bpp = 24;
                            else if ((flags & (uint)CP_FLAGS.CP_FLAGS_16BPP) != 0)
                                bpp = 16;
                            else if ((flags & (uint)CP_FLAGS.CP_FLAGS_8BPP) != 0)
                                bpp = 8;
                            else
                                bpp = BitsPerPixel(fmt);

                            if ((flags & (uint)(CP_FLAGS.CP_FLAGS_LEGACY_DWORD | CP_FLAGS.CP_FLAGS_PARAGRAPH | CP_FLAGS.CP_FLAGS_YMM | CP_FLAGS.CP_FLAGS_ZMM | CP_FLAGS.CP_FLAGS_PAGE4K)) != 0)
                            {
                                if ((flags & (uint)CP_FLAGS.CP_FLAGS_PAGE4K) != 0)
                                {
                                    rowPitch = ((width * bpp + 32767) / 32768) * 4096;
                                    slicePitch = rowPitch * height;
                                }
                                else if ((flags & (uint)CP_FLAGS.CP_FLAGS_ZMM) != 0)
                                {
                                    rowPitch = ((width * bpp + 511) / 512) * 64;
                                    slicePitch = rowPitch * height;
                                }
                                else if ((flags & (uint)CP_FLAGS.CP_FLAGS_YMM) != 0)
                                {
                                    rowPitch = ((width * bpp + 255) / 256) * 32;
                                    slicePitch = rowPitch * height;
                                }
                                else if ((flags & (uint)CP_FLAGS.CP_FLAGS_PARAGRAPH) != 0)
                                {
                                    rowPitch = ((width * bpp + 127) / 128) * 16;
                                    slicePitch = rowPitch * height;
                                }
                                else // DWORD alignment
                                {
                                    // Special computation for some incorrectly created DDS files based on
                                    // legacy DirectDraw assumptions about pitch alignment
                                    rowPitch = ((width * bpp + 31) / 32) * 4;// sizeof(uint32_t);
                                    slicePitch = rowPitch * height;
                                }
                            }
                            else
                            {
                                // Default byte alignment
                                rowPitch = (width * bpp + 7) / 8;
                                slicePitch = rowPitch * height;
                            }
                        }
                        break;
                }
            }

            public static bool IsCompressed(DXGI_FORMAT fmt)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_SF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                        return true;

                    default:
                        return false;
                }
            }

            public static bool IsPlanar(DXGI_FORMAT fmt)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_NV12:      // 4:2:0 8-bit
                    case DXGI_FORMAT.DXGI_FORMAT_P010:      // 4:2:0 10-bit
                    case DXGI_FORMAT.DXGI_FORMAT_P016:      // 4:2:0 16-bit
                    case DXGI_FORMAT.DXGI_FORMAT_420_OPAQUE:// 4:2:0 8-bit
                    case DXGI_FORMAT.DXGI_FORMAT_NV11:      // 4:1:1 8-bit

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_P208: // 4:2:2 8-bit
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V208: // 4:4:0 8-bit
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V408: // 4:4:4 8-bit
                                                             // These are JPEG Hardware decode formats (DXGI 1.4)

                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT:
                        // These are Xbox One platform specific types
                        return true;

                    default:
                        return false;
                }

            }

            public static bool IsPacked(DXGI_FORMAT fmt)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_B8G8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_G8R8_G8B8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_YUY2: // 4:2:2 8-bit
                    case DXGI_FORMAT.DXGI_FORMAT_Y210: // 4:2:2 10-bit
                    case DXGI_FORMAT.DXGI_FORMAT_Y216: // 4:2:2 16-bit
                        return true;

                    default:
                        return false;
                }
            }

            public static void assert(bool b)
            {
                if (!b)
                {
                    throw new Exception();
                }
            }



            public static bool IsValid(DXGI_FORMAT fmt)
            {
                return (((int)fmt) >= 1 && ((int)fmt) <= 190);
            }
            public static bool IsPalettized(DXGI_FORMAT fmt)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_AI44:
                    case DXGI_FORMAT.DXGI_FORMAT_IA44:
                    case DXGI_FORMAT.DXGI_FORMAT_P8:
                    case DXGI_FORMAT.DXGI_FORMAT_A8P8:
                        return true;

                    default:
                        return false;
                }
            }


            public static int BitsPerPixel(DXGI_FORMAT fmt)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_SINT:
                        return 128;

                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32B32_SINT:
                        return 96;

                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G32_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32G8X24_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_D32_FLOAT_S8X24_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT_X8X24_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_X32_TYPELESS_G8X24_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_Y416:
                    case DXGI_FORMAT.DXGI_FORMAT_Y210:
                    case DXGI_FORMAT.DXGI_FORMAT_Y216:
                        return 64;

                    case DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R11G11B10_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16G16_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_D32_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R32_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R24G8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_D24_UNORM_S8_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R24_UNORM_X8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_X24_TYPELESS_G8_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R9G9B9E5_SHAREDEXP:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_B8G8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_G8R8_G8B8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R10G10B10_XR_BIAS_A2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_AYUV:
                    case DXGI_FORMAT.DXGI_FORMAT_Y410:
                    case DXGI_FORMAT.DXGI_FORMAT_YUY2:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R10G10B10_7E3_A2_FLOAT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R10G10B10_6E4_A2_FLOAT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R10G10B10_SNORM_A2_UNORM:
                        return 32;

                    case DXGI_FORMAT.DXGI_FORMAT_P010:
                    case DXGI_FORMAT.DXGI_FORMAT_P016:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT:
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V408:
                        return 24;

                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8G8_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT:
                    case DXGI_FORMAT.DXGI_FORMAT_D16_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R16_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_B5G6R5_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_A8P8:
                    case DXGI_FORMAT.DXGI_FORMAT_B4G4R4A4_UNORM:
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_P208:
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V208:
                        return 16;

                    case DXGI_FORMAT.DXGI_FORMAT_NV12:
                    case DXGI_FORMAT.DXGI_FORMAT_420_OPAQUE:
                    case DXGI_FORMAT.DXGI_FORMAT_NV11:
                        return 12;

                    case DXGI_FORMAT.DXGI_FORMAT_R8_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_R8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8_UINT:
                    case DXGI_FORMAT.DXGI_FORMAT_R8_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_R8_SINT:
                    case DXGI_FORMAT.DXGI_FORMAT_A8_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_AI44:
                    case DXGI_FORMAT.DXGI_FORMAT_IA44:
                    case DXGI_FORMAT.DXGI_FORMAT_P8:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R4G4_UNORM:
                        return 8;

                    case DXGI_FORMAT.DXGI_FORMAT_R1_UNORM:
                        return 1;

                    case DXGI_FORMAT.DXGI_FORMAT_BC1_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM:
                        return 4;

                    case DXGI_FORMAT.DXGI_FORMAT_BC2_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_SF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                        return 8;

                    default:
                        return 0;
                }
            }



            public static int ComputeScanlines(DXGI_FORMAT fmt, int height)
            {
                switch (fmt)
                {
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_UF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC6H_SF16:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_TYPELESS:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM:
                    case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                        assert(IsCompressed(fmt));
                        return Math.Max(1, (height + 3) / 4);

                    case DXGI_FORMAT.DXGI_FORMAT_NV11:
                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_P208:
                        assert(IsPlanar(fmt));
                        return height * 2;

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V208:
                        assert(IsPlanar(fmt));
                        return height + (((height + 1) >> 1) * 2);

                    case DXGI_FORMAT.WIN10_DXGI_FORMAT_V408:
                        assert(IsPlanar(fmt));
                        return height + ((height >> 1) * 4);

                    case DXGI_FORMAT.DXGI_FORMAT_NV12:
                    case DXGI_FORMAT.DXGI_FORMAT_P010:
                    case DXGI_FORMAT.DXGI_FORMAT_P016:
                    case DXGI_FORMAT.DXGI_FORMAT_420_OPAQUE:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS:
                    case DXGI_FORMAT.XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT:
                        assert(IsPlanar(fmt));
                        return height + ((height + 1) >> 1);

                    default:
                        assert(IsValid(fmt));
                        assert(!IsCompressed(fmt) && !IsPlanar(fmt));
                        return height;
                }
            }





            public static uint DDS_HEADER_FLAGS_TEXTURE = 0x00001007; // DDSD_CAPS | DDSD_HEIGHT | DDSD_WIDTH | DDSD_PIXELFORMAT 
            public static uint DDS_HEADER_FLAGS_MIPMAP = 0x00020000;  // DDSD_MIPMAPCOUNT
            public static uint DDS_HEADER_FLAGS_VOLUME = 0x00800000;  // DDSD_DEPTH
            public static uint DDS_HEADER_FLAGS_PITCH = 0x00000008; // DDSD_PITCH
            public static uint DDS_HEADER_FLAGS_LINEARSIZE = 0x00080000;  // DDSD_LINEARSIZE

            public static uint DDS_HEIGHT = 0x00000002; // DDSD_HEIGHT
            public static uint DDS_WIDTH = 0x00000004; // DDSD_WIDTH

            public static uint DDS_SURFACE_FLAGS_TEXTURE = 0x00001000; // DDSCAPS_TEXTURE
            public static uint DDS_SURFACE_FLAGS_MIPMAP = 0x00400008; // DDSCAPS_COMPLEX | DDSCAPS_MIPMAP
            public static uint DDS_SURFACE_FLAGS_CUBEMAP = 0x00000008; // DDSCAPS_COMPLEX

            public static uint DDS_CUBEMAP_POSITIVEX = 0x00000600; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_POSITIVEX
            public static uint DDS_CUBEMAP_NEGATIVEX = 0x00000a00; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_NEGATIVEX
            public static uint DDS_CUBEMAP_POSITIVEY = 0x00001200; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_POSITIVEY
            public static uint DDS_CUBEMAP_NEGATIVEY = 0x00002200; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_NEGATIVEY
            public static uint DDS_CUBEMAP_POSITIVEZ = 0x00004200; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_POSITIVEZ
            public static uint DDS_CUBEMAP_NEGATIVEZ = 0x00008200; // DDSCAPS2_CUBEMAP | DDSCAPS2_CUBEMAP_NEGATIVEZ

            public static uint DDS_CUBEMAP_ALLFACES = (DDS_CUBEMAP_POSITIVEX | DDS_CUBEMAP_NEGATIVEX |
                               DDS_CUBEMAP_POSITIVEY | DDS_CUBEMAP_NEGATIVEY |
                               DDS_CUBEMAP_POSITIVEZ | DDS_CUBEMAP_NEGATIVEZ);

            public static uint DDS_CUBEMAP = 0x00000200; // DDSCAPS2_CUBEMAP

            public static uint DDS_FLAGS_VOLUME = 0x00200000; // DDSCAPS2_VOLUME

            public static uint DDS_MAGIC = 0x20534444; // "DDS "



            //-------------------------------------------------------------------------------------
            // Encodes DDS file header (magic value, header, optional DX10 extended header)
            //-------------------------------------------------------------------------------------
            public static bool _EncodeDDSHeader(TexMetadata metadata, uint flags, BinaryWriter bw, out int required)
            {
                //const uint MAX_HEADER_SIZE = sizeof(uint) + 31*4/*sizeof(DDS_HEADER)*/ + 5*4/*sizeof(DDS_HEADER_DXT10)*/;
                //byte header[MAX_HEADER_SIZE];

                required = 0;
                if (!IsValid(metadata.format))
                    return false;

                if (IsPalettized(metadata.format))
                    return false;// HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED);

                if (metadata.arraySize > 1)
                {
                    if ((metadata.arraySize != 6) || (metadata.dimension != TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D) || !(metadata.IsCubemap()))
                    {
                        // Texture1D arrays, Texture2D arrays, and Cubemap arrays must be stored using 'DX10' extended header
                        flags |= (uint)DDS_FLAGS.DDS_FLAGS_FORCE_DX10_EXT;
                    }
                }

                if ((flags & (uint)DDS_FLAGS.DDS_FLAGS_FORCE_DX10_EXT_MISC2)!=0)
                {
                    flags |= (uint)DDS_FLAGS.DDS_FLAGS_FORCE_DX10_EXT;
                }

                DDS_PIXELFORMAT ddpf = new DDS_PIXELFORMAT(0);
                if (!((flags & (uint)DDS_FLAGS.DDS_FLAGS_FORCE_DX10_EXT)!=0))
                {
                    switch (metadata.format)
                    {
                        case DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A8B8G8R8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16G16_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_G16R16; break;
                        case DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A8L8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_L16; break;
                        case DXGI_FORMAT.DXGI_FORMAT_R8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_L8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_A8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_R8G8_B8G8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_R8G8_B8G8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_G8R8_G8B8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_G8R8_G8B8; break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_DXT1; break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM: ddpf = metadata.IsPMAlpha() ? (DDS_PIXELFORMAT.DDSPF_DXT2) : (DDS_PIXELFORMAT.DDSPF_DXT3); break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM: ddpf = metadata.IsPMAlpha() ? (DDS_PIXELFORMAT.DDSPF_DXT4) : (DDS_PIXELFORMAT.DDSPF_DXT5); break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_BC4_UNORM; break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM: ddpf = DDS_PIXELFORMAT.DDSPF_BC4_SNORM; break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_BC5_UNORM; break;
                        case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM: ddpf = DDS_PIXELFORMAT.DDSPF_BC5_SNORM; break;
                        case DXGI_FORMAT.DXGI_FORMAT_B5G6R5_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_R5G6B5; break;
                        case DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A1R5G5B5; break;
                        case DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A8R8G8B8; break; // DXGI 1.1
                        case DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_X8R8G8B8; break; // DXGI 1.1
                        case DXGI_FORMAT.DXGI_FORMAT_B4G4R4A4_UNORM: ddpf = DDS_PIXELFORMAT.DDSPF_A4R4G4B4; break; // DXGI 1.2
                        case DXGI_FORMAT.DXGI_FORMAT_YUY2: ddpf = DDS_PIXELFORMAT.DDSPF_YUY2; break; // DXGI 1.2

                        // Legacy D3DX formats using D3DFMT enum value as FourCC
                        case DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 116;  // D3DFMT_A32B32G32R32F
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 113;  // D3DFMT_A16B16G16R16F
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 36;  // D3DFMT_A16B16G16R16
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_SNORM:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 110;  // D3DFMT_Q16W16V16U16
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R32G32_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 115;  // D3DFMT_G32R32F
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16G16_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 112;  // D3DFMT_G16R16F
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 114;  // D3DFMT_R32F
                            break;
                        case DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT:
                            ddpf.dwSize = 32/*sizeof(DDS_PIXELFORMAT)*/; ddpf.dwFlags = DDS_PIXELFORMAT.DDS_FOURCC; ddpf.dwFourCC = 111;  // D3DFMT_R16F
                            break;
                    }
                }

                int sizeofddsheader = 31 * 4;
                int sizeofddsheader10 = 5 * 4;

                required = 4/*sizeof(uint32_t)*/ + sizeofddsheader/*sizeof(DDS_HEADER)*/;

                if (ddpf.dwSize == 0)
                    required += sizeofddsheader10;// sizeof(DDS_HEADER_DXT10);

                //if (!pDestination)
                //    return S_OK;

                //if (maxsize < required)
                //    return E_NOT_SUFFICIENT_BUFFER;

                //*reinterpret_cast<uint32_t*>(pDestination) = DDS_MAGIC;
                //bw.Write(DDS_MAGIC);

                var header = new DDS_HEADER();
                //auto header = reinterpret_cast<DDS_HEADER*>(reinterpret_cast<uint8_t*>(pDestination) + sizeof(uint32_t));
                //assert(header);

                //memset(header, 0, sizeof(DDS_HEADER));
                header.dwSize = (uint)sizeofddsheader;// sizeof(DDS_HEADER);
                header.dwFlags = DDS_HEADER_FLAGS_TEXTURE;
                header.dwCaps = DDS_SURFACE_FLAGS_TEXTURE;

                if (metadata.mipLevels > 0)
                {
                    header.dwFlags |= DDS_HEADER_FLAGS_MIPMAP;

//# ifdef _M_X64
//                    if (metadata.mipLevels > 0xFFFFFFFF)
//                        return E_INVALIDARG;
//#endif

                    header.dwMipMapCount = (uint)(metadata.mipLevels);

                    if (header.dwMipMapCount > 1)
                        header.dwCaps |= DDS_SURFACE_FLAGS_MIPMAP;
                }

                switch (metadata.dimension)
                {
                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE1D:
//# ifdef _M_X64
//                        if (metadata.width > 0xFFFFFFFF)
//                            return E_INVALIDARG;
//#endif

                        header.dwWidth = (uint)(metadata.width);
                        header.dwHeight = header.dwDepth = 1;
                        break;

                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D:
//# ifdef _M_X64
//                        if (metadata.height > 0xFFFFFFFF
//                             || metadata.width > 0xFFFFFFFF)
//                            return E_INVALIDARG;
//#endif

                        header.dwHeight = (uint)(metadata.height);
                        header.dwWidth = (uint)(metadata.width);
                        header.dwDepth = 1;

                        if (metadata.IsCubemap())
                        {
                            header.dwCaps |= DDS_SURFACE_FLAGS_CUBEMAP;
                            header.dwCaps2 |= DDS_CUBEMAP_ALLFACES;
                        }
                        break;

                    case TEX_DIMENSION.TEX_DIMENSION_TEXTURE3D:
//# ifdef _M_X64
//                        if (metadata.height > 0xFFFFFFFF
//                             || metadata.width > 0xFFFFFFFF
//                             || metadata.depth > 0xFFFFFFFF)
//                            return E_INVALIDARG;
//#endif

                        header.dwFlags |= DDS_HEADER_FLAGS_VOLUME;
                        header.dwCaps2 |= DDS_FLAGS_VOLUME;
                        header.dwHeight = (uint)(metadata.height);
                        header.dwWidth = (uint)(metadata.width);
                        header.dwDepth = (uint)(metadata.depth);
                        break;

                    default:
                        return false;// E_FAIL;
                }

                int rowPitch, slicePitch;
                ComputePitch(metadata.format, metadata.width, metadata.height, out rowPitch, out slicePitch, 0);// (uint)CP_FLAGS.CP_FLAGS_NONE);

//# ifdef _M_X64
//                if (slicePitch > 0xFFFFFFFF
//                     || rowPitch > 0xFFFFFFFF)
//                    return E_FAIL;
//#endif

                if (IsCompressed(metadata.format))
                {
                    header.dwFlags |= DDS_HEADER_FLAGS_LINEARSIZE;
                    header.dwPitchOrLinearSize = (uint)(slicePitch);
                }
                else
                {
                    header.dwFlags |= DDS_HEADER_FLAGS_PITCH;
                    header.dwPitchOrLinearSize = (uint)(rowPitch);
                }

                var ext = new DDS_HEADER_DXT10();
                if (ddpf.dwSize == 0)
                {
                    header.ddspf = DDS_PIXELFORMAT.DDSPF_DX10;
                    //memcpy_s(&header->ddspf, sizeof(header->ddspf), &DDSPF_DX10, sizeof(DDS_PIXELFORMAT) );

                    //auto ext = reinterpret_cast<DDS_HEADER_DXT10*>(reinterpret_cast<uint8_t*>(header) + sizeof(DDS_HEADER));
                    //assert(ext);
                    //var ext = new DDS_HEADER_DXT10();

                    //memset(ext, 0, sizeof(DDS_HEADER_DXT10));
                    ext.dxgiFormat = metadata.format;
                    ext.resourceDimension = (uint)metadata.dimension;

//# ifdef _M_X64
//                    if (metadata.arraySize > 0xFFFFFFFF)
//                        return E_INVALIDARG;
//#endif

                    //static_assert(TEX_MISC_TEXTURECUBE == DDS_RESOURCE_MISC_TEXTURECUBE, "DDS header mismatch");

                    ext.miscFlag = metadata.miscFlags & ~((uint)TEX_MISC_FLAG.TEX_MISC_TEXTURECUBE);

                    if ((metadata.miscFlags & (uint)TEX_MISC_FLAG.TEX_MISC_TEXTURECUBE)!=0)
                    {
                        ext.miscFlag |= (uint)TEX_MISC_FLAG.TEX_MISC_TEXTURECUBE;
                        assert((metadata.arraySize % 6) == 0);
                        ext.arraySize = (uint)(metadata.arraySize / 6);
                    }
                    else
                    {
                        ext.arraySize = (uint)(metadata.arraySize);
                    }

                    //static_assert(TEX_MISC2_ALPHA_MODE_MASK == DDS_MISC_FLAGS2_ALPHA_MODE_MASK, "DDS header mismatch");
                    //static_assert(TEX_ALPHA_MODE_UNKNOWN == DDS_ALPHA_MODE_UNKNOWN, "DDS header mismatch");
                    //static_assert(TEX_ALPHA_MODE_STRAIGHT == DDS_ALPHA_MODE_STRAIGHT, "DDS header mismatch");
                    //static_assert(TEX_ALPHA_MODE_PREMULTIPLIED == DDS_ALPHA_MODE_PREMULTIPLIED, "DDS header mismatch");
                    //static_assert(TEX_ALPHA_MODE_OPAQUE == DDS_ALPHA_MODE_OPAQUE, "DDS header mismatch");
                    //static_assert(TEX_ALPHA_MODE_CUSTOM == DDS_ALPHA_MODE_CUSTOM, "DDS header mismatch");

                    if ((flags & (uint)DDS_FLAGS.DDS_FLAGS_FORCE_DX10_EXT_MISC2)!=0)
                    {
                        // This was formerly 'reserved'. D3DX10 and D3DX11 will fail if this value is anything other than 0
                        ext.miscFlags2 = metadata.miscFlags2;
                    }
                }
                else
                {
                    header.ddspf = ddpf;
                    //memcpy_s(&header.ddspf, sizeof(header.ddspf), &ddpf, sizeof(ddpf) );
                }


                //magic write
                bw.Write(DDS_MAGIC);

                //write header
                bw.Write(header.dwSize);
                bw.Write(header.dwFlags);
                bw.Write(header.dwHeight);
                bw.Write(header.dwWidth);
                bw.Write(header.dwPitchOrLinearSize);
                bw.Write(header.dwDepth); // only if DDS_HEADER_FLAGS_VOLUME is set in dwFlags
                bw.Write(header.dwMipMapCount);

                //public uint dwReserved1[11]; //x11
                for (int i = 0; i < 11; i++) bw.Write(0);

                //bw.Write(header.ddspf);
                bw.Write(header.ddspf.dwSize);
                bw.Write(header.ddspf.dwFlags);
                bw.Write(header.ddspf.dwFourCC);
                bw.Write(header.ddspf.dwRGBBitCount);
                bw.Write(header.ddspf.dwRBitMask);
                bw.Write(header.ddspf.dwGBitMask);
                bw.Write(header.ddspf.dwBBitMask);
                bw.Write(header.ddspf.dwABitMask);

                bw.Write(header.dwCaps);
                bw.Write(header.dwCaps2);
                bw.Write(header.dwCaps3);
                bw.Write(header.dwCaps4);
                bw.Write(header.dwReserved2);


                if (ddpf.dwSize == 0)
                {
                    //write ext
                    bw.Write((uint)ext.dxgiFormat);
                    bw.Write(ext.resourceDimension);
                    bw.Write(ext.miscFlag); // see DDS_RESOURCE_MISC_FLAG
                    bw.Write(ext.arraySize);
                    bw.Write(ext.miscFlags2); // see DDS_MISC_FLAGS2
                }

                return true; //S_OK
            }


            public static bool _ReadDDSHeader(BinaryReader br, out DDS_HEADER header, out DDS_HEADER_DXT10 header10, out bool useheader10)
            {
                var magic = br.ReadUInt32();
                if (magic != DDS_MAGIC)
                {
                    throw new Exception("Invalid DDS magic!");
                }

                //var header = new DDS_HEADER();
                //var header10 = new DDS_HEADER_DXT10();
                int sizeofddsheader = 31 * 4;
                int sizeofddspixelformat = 8 * 4;

                header.dwSize = br.ReadUInt32();
                header.dwFlags = br.ReadUInt32();
                header.dwHeight = br.ReadUInt32();
                header.dwWidth = br.ReadUInt32();
                header.dwPitchOrLinearSize = br.ReadUInt32();
                header.dwDepth = br.ReadUInt32(); // only if DDS_HEADER_FLAGS_VOLUME is set in dwFlags
                header.dwMipMapCount = br.ReadUInt32();

                //public uint dwReserved1[11]; //x11
                for (int i = 0; i < 11; i++) br.ReadUInt32();

                header.ddspf.dwSize = br.ReadUInt32();
                header.ddspf.dwFlags = br.ReadUInt32();
                header.ddspf.dwFourCC = br.ReadUInt32();
                header.ddspf.dwRGBBitCount = br.ReadUInt32();
                header.ddspf.dwRBitMask = br.ReadUInt32();
                header.ddspf.dwGBitMask = br.ReadUInt32();
                header.ddspf.dwBBitMask = br.ReadUInt32();
                header.ddspf.dwABitMask = br.ReadUInt32();

                header.dwCaps = br.ReadUInt32();
                header.dwCaps2 = br.ReadUInt32();
                header.dwCaps3 = br.ReadUInt32();
                header.dwCaps4 = br.ReadUInt32();
                header.dwReserved2 = br.ReadUInt32();



                if(((DDS_PIXELFORMAT.DDS_FOURCC & header.ddspf.dwFlags) > 0) && 
                    (DDS_PIXELFORMAT.MAKEFOURCC('D', 'X', '1', '0') == header.ddspf.dwFourCC))
                {
                    header10.dxgiFormat = (DXGI_FORMAT)br.ReadUInt32();
                    header10.resourceDimension = br.ReadUInt32();
                    header10.miscFlag = br.ReadUInt32(); // see DDS_RESOURCE_MISC_FLAG
                    header10.arraySize = br.ReadUInt32();
                    header10.miscFlags2 = br.ReadUInt32(); // see DDS_MISC_FLAGS2
                    useheader10 = true;
                }
                else
                {
                    header10 = new DDS_HEADER_DXT10();
                    useheader10 = false;
                }

                if (header.dwSize != sizeofddsheader || header.ddspf.dwSize != sizeofddspixelformat)
                {
                    throw new Exception("Invalid DDS header size");
                }


                return true;
            }


        }

        public enum CP_FLAGS : uint
        {
            CP_FLAGS_NONE = 0x0,      // Normal operation
            CP_FLAGS_LEGACY_DWORD = 0x1,      // Assume pitch is DWORD aligned instead of BYTE aligned
            CP_FLAGS_PARAGRAPH = 0x2,      // Assume pitch is 16-byte aligned instead of BYTE aligned
            CP_FLAGS_YMM = 0x4,      // Assume pitch is 32-byte aligned instead of BYTE aligned
            CP_FLAGS_ZMM = 0x8,      // Assume pitch is 64-byte aligned instead of BYTE aligned
            CP_FLAGS_PAGE4K = 0x200,    // Assume pitch is 4096-byte aligned instead of BYTE aligned
            CP_FLAGS_24BPP = 0x10000,  // Override with a legacy 24 bits-per-pixel format size
            CP_FLAGS_16BPP = 0x20000,  // Override with a legacy 16 bits-per-pixel format size
            CP_FLAGS_8BPP = 0x40000,  // Override with a legacy 8 bits-per-pixel format size
        }


        public class ImageStruct
        {
            public int Width;
            public int Height;
            public int Depth;
            //property int Stride;
            public int Format;
            public int MipMapLevels;
            public byte[] Data;

            int GetRowPitch()
            {
                int rowPitch;
                int slicePitch;
                DXTex.ComputePitch((DXGI_FORMAT)Format, Width, Height, out rowPitch, out slicePitch, 0);
                return rowPitch;
            }

            int GetSlicePitch()
            {
                int rowPitch;
                int slicePitch;
                DXTex.ComputePitch((DXGI_FORMAT)Format, Width, Height, out rowPitch, out slicePitch, 0);
                return slicePitch;
            }


        }

        public enum DXGI_FORMAT : uint
        {
            DXGI_FORMAT_UNKNOWN = 0,
            DXGI_FORMAT_R32G32B32A32_TYPELESS = 1,
            DXGI_FORMAT_R32G32B32A32_FLOAT = 2,
            DXGI_FORMAT_R32G32B32A32_UINT = 3,
            DXGI_FORMAT_R32G32B32A32_SINT = 4,
            DXGI_FORMAT_R32G32B32_TYPELESS = 5,
            DXGI_FORMAT_R32G32B32_FLOAT = 6,
            DXGI_FORMAT_R32G32B32_UINT = 7,
            DXGI_FORMAT_R32G32B32_SINT = 8,
            DXGI_FORMAT_R16G16B16A16_TYPELESS = 9,
            DXGI_FORMAT_R16G16B16A16_FLOAT = 10,
            DXGI_FORMAT_R16G16B16A16_UNORM = 11,
            DXGI_FORMAT_R16G16B16A16_UINT = 12,
            DXGI_FORMAT_R16G16B16A16_SNORM = 13,
            DXGI_FORMAT_R16G16B16A16_SINT = 14,
            DXGI_FORMAT_R32G32_TYPELESS = 15,
            DXGI_FORMAT_R32G32_FLOAT = 16,
            DXGI_FORMAT_R32G32_UINT = 17,
            DXGI_FORMAT_R32G32_SINT = 18,
            DXGI_FORMAT_R32G8X24_TYPELESS = 19,
            DXGI_FORMAT_D32_FLOAT_S8X24_UINT = 20,
            DXGI_FORMAT_R32_FLOAT_X8X24_TYPELESS = 21,
            DXGI_FORMAT_X32_TYPELESS_G8X24_UINT = 22,
            DXGI_FORMAT_R10G10B10A2_TYPELESS = 23,
            DXGI_FORMAT_R10G10B10A2_UNORM = 24,
            DXGI_FORMAT_R10G10B10A2_UINT = 25,
            DXGI_FORMAT_R11G11B10_FLOAT = 26,
            DXGI_FORMAT_R8G8B8A8_TYPELESS = 27,
            DXGI_FORMAT_R8G8B8A8_UNORM = 28,
            DXGI_FORMAT_R8G8B8A8_UNORM_SRGB = 29,
            DXGI_FORMAT_R8G8B8A8_UINT = 30,
            DXGI_FORMAT_R8G8B8A8_SNORM = 31,
            DXGI_FORMAT_R8G8B8A8_SINT = 32,
            DXGI_FORMAT_R16G16_TYPELESS = 33,
            DXGI_FORMAT_R16G16_FLOAT = 34,
            DXGI_FORMAT_R16G16_UNORM = 35,
            DXGI_FORMAT_R16G16_UINT = 36,
            DXGI_FORMAT_R16G16_SNORM = 37,
            DXGI_FORMAT_R16G16_SINT = 38,
            DXGI_FORMAT_R32_TYPELESS = 39,
            DXGI_FORMAT_D32_FLOAT = 40,
            DXGI_FORMAT_R32_FLOAT = 41,
            DXGI_FORMAT_R32_UINT = 42,
            DXGI_FORMAT_R32_SINT = 43,
            DXGI_FORMAT_R24G8_TYPELESS = 44,
            DXGI_FORMAT_D24_UNORM_S8_UINT = 45,
            DXGI_FORMAT_R24_UNORM_X8_TYPELESS = 46,
            DXGI_FORMAT_X24_TYPELESS_G8_UINT = 47,
            DXGI_FORMAT_R8G8_TYPELESS = 48,
            DXGI_FORMAT_R8G8_UNORM = 49,
            DXGI_FORMAT_R8G8_UINT = 50,
            DXGI_FORMAT_R8G8_SNORM = 51,
            DXGI_FORMAT_R8G8_SINT = 52,
            DXGI_FORMAT_R16_TYPELESS = 53,
            DXGI_FORMAT_R16_FLOAT = 54,
            DXGI_FORMAT_D16_UNORM = 55,
            DXGI_FORMAT_R16_UNORM = 56,
            DXGI_FORMAT_R16_UINT = 57,
            DXGI_FORMAT_R16_SNORM = 58,
            DXGI_FORMAT_R16_SINT = 59,
            DXGI_FORMAT_R8_TYPELESS = 60,
            DXGI_FORMAT_R8_UNORM = 61,
            DXGI_FORMAT_R8_UINT = 62,
            DXGI_FORMAT_R8_SNORM = 63,
            DXGI_FORMAT_R8_SINT = 64,
            DXGI_FORMAT_A8_UNORM = 65,
            DXGI_FORMAT_R1_UNORM = 66,
            DXGI_FORMAT_R9G9B9E5_SHAREDEXP = 67,
            DXGI_FORMAT_R8G8_B8G8_UNORM = 68,
            DXGI_FORMAT_G8R8_G8B8_UNORM = 69,
            DXGI_FORMAT_BC1_TYPELESS = 70,
            DXGI_FORMAT_BC1_UNORM = 71,
            DXGI_FORMAT_BC1_UNORM_SRGB = 72,
            DXGI_FORMAT_BC2_TYPELESS = 73,
            DXGI_FORMAT_BC2_UNORM = 74,
            DXGI_FORMAT_BC2_UNORM_SRGB = 75,
            DXGI_FORMAT_BC3_TYPELESS = 76,
            DXGI_FORMAT_BC3_UNORM = 77,
            DXGI_FORMAT_BC3_UNORM_SRGB = 78,
            DXGI_FORMAT_BC4_TYPELESS = 79,
            DXGI_FORMAT_BC4_UNORM = 80,
            DXGI_FORMAT_BC4_SNORM = 81,
            DXGI_FORMAT_BC5_TYPELESS = 82,
            DXGI_FORMAT_BC5_UNORM = 83,
            DXGI_FORMAT_BC5_SNORM = 84,
            DXGI_FORMAT_B5G6R5_UNORM = 85,
            DXGI_FORMAT_B5G5R5A1_UNORM = 86,
            DXGI_FORMAT_B8G8R8A8_UNORM = 87,
            DXGI_FORMAT_B8G8R8X8_UNORM = 88,
            DXGI_FORMAT_R10G10B10_XR_BIAS_A2_UNORM = 89,
            DXGI_FORMAT_B8G8R8A8_TYPELESS = 90,
            DXGI_FORMAT_B8G8R8A8_UNORM_SRGB = 91,
            DXGI_FORMAT_B8G8R8X8_TYPELESS = 92,
            DXGI_FORMAT_B8G8R8X8_UNORM_SRGB = 93,
            DXGI_FORMAT_BC6H_TYPELESS = 94,
            DXGI_FORMAT_BC6H_UF16 = 95,
            DXGI_FORMAT_BC6H_SF16 = 96,
            DXGI_FORMAT_BC7_TYPELESS = 97,
            DXGI_FORMAT_BC7_UNORM = 98,
            DXGI_FORMAT_BC7_UNORM_SRGB = 99,
            DXGI_FORMAT_AYUV = 100,
            DXGI_FORMAT_Y410 = 101,
            DXGI_FORMAT_Y416 = 102,
            DXGI_FORMAT_NV12 = 103,
            DXGI_FORMAT_P010 = 104,
            DXGI_FORMAT_P016 = 105,
            DXGI_FORMAT_420_OPAQUE = 106,
            DXGI_FORMAT_YUY2 = 107,
            DXGI_FORMAT_Y210 = 108,
            DXGI_FORMAT_Y216 = 109,
            DXGI_FORMAT_NV11 = 110,
            DXGI_FORMAT_AI44 = 111,
            DXGI_FORMAT_IA44 = 112,
            DXGI_FORMAT_P8 = 113,
            DXGI_FORMAT_A8P8 = 114,
            DXGI_FORMAT_B4G4R4A4_UNORM = 115,
            DXGI_FORMAT_FORCE_UINT = 0xffffffff,


            XBOX_DXGI_FORMAT_R10G10B10_7E3_A2_FLOAT = 116,
            XBOX_DXGI_FORMAT_R10G10B10_6E4_A2_FLOAT = 117,
            XBOX_DXGI_FORMAT_D16_UNORM_S8_UINT = 118,
            XBOX_DXGI_FORMAT_R16_UNORM_X8_TYPELESS = 119,
            XBOX_DXGI_FORMAT_X16_TYPELESS_G8_UINT = 120,

            WIN10_DXGI_FORMAT_P208 = 130,
            WIN10_DXGI_FORMAT_V208 = 131,
            WIN10_DXGI_FORMAT_V408 = 132,

            XBOX_DXGI_FORMAT_R10G10B10_SNORM_A2_UNORM = 189,
            XBOX_DXGI_FORMAT_R4G4_UNORM = 190,


        }

        public enum TEX_DIMENSION : uint
        { // Subset here matches D3D10_RESOURCE_DIMENSION and D3D11_RESOURCE_DIMENSION
            TEX_DIMENSION_TEXTURE1D = 2,
            TEX_DIMENSION_TEXTURE2D = 3,
            TEX_DIMENSION_TEXTURE3D = 4,
        }

        public enum TEX_MISC_FLAG : long // Subset here matches D3D10_RESOURCE_MISC_FLAG and D3D11_RESOURCE_MISC_FLAG
        {
            TEX_MISC_TEXTURECUBE = 0x4L,
            TEX_MISC2_ALPHA_MODE_MASK = 0x7L,
        }

        public enum TEX_ALPHA_MODE    // Matches DDS_ALPHA_MODE, encoded in MISC_FLAGS2
        {
            TEX_ALPHA_MODE_UNKNOWN = 0,
            TEX_ALPHA_MODE_STRAIGHT = 1,
            TEX_ALPHA_MODE_PREMULTIPLIED = 2,
            TEX_ALPHA_MODE_OPAQUE = 3,
            TEX_ALPHA_MODE_CUSTOM = 4,
        }


        public struct DDS_HEADER
        {
            public uint dwSize;
            public uint dwFlags;
            public uint dwHeight;
            public uint dwWidth;
            public uint dwPitchOrLinearSize;
            public uint dwDepth; // only if DDS_HEADER_FLAGS_VOLUME is set in dwFlags
            public uint dwMipMapCount;
            //public uint dwReserved1[11]; //x11
            public DDS_PIXELFORMAT ddspf;
            public uint dwCaps;
            public uint dwCaps2;
            public uint dwCaps3;
            public uint dwCaps4;
            public uint dwReserved2;
        };

        public struct DDS_HEADER_DXT10
        {
            public DXGI_FORMAT dxgiFormat;
            public uint resourceDimension;
            public uint miscFlag; // see DDS_RESOURCE_MISC_FLAG
            public uint arraySize;
            public uint miscFlags2; // see DDS_MISC_FLAGS2
        };

        public struct DDS_PIXELFORMAT
        {
            public uint dwSize;
            public uint dwFlags;
            public uint dwFourCC;
            public uint dwRGBBitCount;
            public uint dwRBitMask;
            public uint dwGBitMask;
            public uint dwBBitMask;
            public uint dwABitMask;

            public DDS_PIXELFORMAT(uint val)
            {
                dwSize = val;
                dwFlags = val;
                dwFourCC = val;
                dwRGBBitCount = val;
                dwRBitMask = val;
                dwGBitMask = val;
                dwBBitMask = val;
                dwABitMask = val;
            }
            public DDS_PIXELFORMAT(uint size, uint flags, uint fourcc, uint rgbbitcount, uint rmask, uint gmask, uint bmask, uint amask)
            {
                dwSize = size;
                dwFlags = flags;
                dwFourCC = fourcc;
                dwRGBBitCount = rgbbitcount;
                dwRBitMask = rmask;
                dwGBitMask = gmask;
                dwBBitMask = bmask;
                dwABitMask = amask;
            }


            public static uint MAKEFOURCC(char ch0, char ch1, char ch2, char ch3)
            {
                return
                    ((uint)(byte)(ch0) | ((uint)(byte)(ch1) << 8) |
                    ((uint)(byte)(ch2) << 16) | ((uint)(byte)(ch3) << 24));
            }
            public static uint DDS_FOURCC = 0x00000004; // DDPF_FOURCC
            public static uint DDS_RGB = 0x00000040;  // DDPF_RGB
            public static uint DDS_RGBA = 0x00000041;  // DDPF_RGB | DDPF_ALPHAPIXELS
            public static uint DDS_LUMINANCE = 0x00020000; // DDPF_LUMINANCE
            public static uint DDS_LUMINANCEA = 0x00020001;  // DDPF_LUMINANCE | DDPF_ALPHAPIXELS
            public static uint DDS_ALPHA = 0x00000002; // DDPF_ALPHA
            public static uint DDS_PAL8 = 0x00000020;  // DDPF_PALETTEINDEXED8


            public static DDS_PIXELFORMAT DDSPF_DXT1 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D','X','T','1'), 0, 0, 0, 0, 0 );
            public static DDS_PIXELFORMAT DDSPF_DXT2 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D', 'X', 'T', '2'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_DXT3 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D','X','T','3'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_DXT4 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D','X','T','4'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_DXT5 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D','X','T','5'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_BC4_UNORM = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('B','C','4','U'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_BC4_SNORM = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('B','C','4','S'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_BC5_UNORM = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('B','C','5','U'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_BC5_SNORM = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('B','C','5','S'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_R8G8_B8G8 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('R','G','B','G'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_G8R8_G8B8 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('G','R','G','B'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_YUY2 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('Y','U','Y','2'), 0, 0, 0, 0, 0);
            public static DDS_PIXELFORMAT DDSPF_A8R8G8B8 = new DDS_PIXELFORMAT(32, DDS_RGBA, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000);
            public static DDS_PIXELFORMAT DDSPF_X8R8G8B8 = new DDS_PIXELFORMAT(32, DDS_RGB,  0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0x00000000);
            public static DDS_PIXELFORMAT DDSPF_A8B8G8R8 = new DDS_PIXELFORMAT(32, DDS_RGBA, 0, 32, 0x000000ff, 0x0000ff00, 0x00ff0000, 0xff000000);
            public static DDS_PIXELFORMAT DDSPF_X8B8G8R8 = new DDS_PIXELFORMAT(32, DDS_RGB,  0, 32, 0x000000ff, 0x0000ff00, 0x00ff0000, 0x00000000);
            public static DDS_PIXELFORMAT DDSPF_G16R16 = new DDS_PIXELFORMAT(32, DDS_RGB,  0, 32, 0x0000ffff, 0xffff0000, 0x00000000, 0x00000000);
            public static DDS_PIXELFORMAT DDSPF_R5G6B5 = new DDS_PIXELFORMAT(32, DDS_RGB, 0, 16, 0x0000f800, 0x000007e0, 0x0000001f, 0x00000000);
            public static DDS_PIXELFORMAT DDSPF_A1R5G5B5 = new DDS_PIXELFORMAT(32, DDS_RGBA, 0, 16, 0x00007c00, 0x000003e0, 0x0000001f, 0x00008000);
            public static DDS_PIXELFORMAT DDSPF_A4R4G4B4 = new DDS_PIXELFORMAT(32, DDS_RGBA, 0, 16, 0x00000f00, 0x000000f0, 0x0000000f, 0x0000f000);
            public static DDS_PIXELFORMAT DDSPF_R8G8B8 = new DDS_PIXELFORMAT(32, DDS_RGB, 0, 24, 0x00ff0000, 0x0000ff00, 0x000000ff, 0x00000000);
            public static DDS_PIXELFORMAT DDSPF_L8 = new DDS_PIXELFORMAT(32, DDS_LUMINANCE, 0,  8, 0xff, 0x00, 0x00, 0x00);
            public static DDS_PIXELFORMAT DDSPF_L16 = new DDS_PIXELFORMAT(32, DDS_LUMINANCE, 0, 16, 0xffff, 0x0000, 0x0000, 0x0000);
            public static DDS_PIXELFORMAT DDSPF_A8L8 = new DDS_PIXELFORMAT(32, DDS_LUMINANCEA, 0, 16, 0x00ff, 0x0000, 0x0000, 0xff00);
            public static DDS_PIXELFORMAT DDSPF_A8 = new DDS_PIXELFORMAT(32, DDS_ALPHA, 0, 8, 0x00, 0x00, 0x00, 0xff);

            // D3DFMT_A2R10G10B10/D3DFMT_A2B10G10R10 should be written using DX10 extension to avoid D3DX 10:10:10:2 reversal issue

            // This indicates the DDS_HEADER_DXT10 extension is present (the format is in dxgiFormat)
            public static DDS_PIXELFORMAT DDSPF_DX10 = new DDS_PIXELFORMAT(32, DDS_FOURCC, MAKEFOURCC('D','X','1','0'), 0, 0, 0, 0, 0);





            private bool ISBITMASK(uint r, uint g, uint b, uint a)
            {
                return ((dwRBitMask == r) && (dwGBitMask == g) && (dwBBitMask == b) && (dwABitMask == a));
            }

            public DXGI_FORMAT GetDXGIFormat()
            {

                if ((dwFlags & DDS_RGB) > 0)
                {
                    // Note that sRGB formats are written using the "DX10" extended header

                    switch (dwRGBBitCount)
                    {
                        case 32:
                            if (ISBITMASK(0x000000ff, 0x0000ff00, 0x00ff0000, 0xff000000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM;
                            }

                            if (ISBITMASK(0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_B8G8R8A8_UNORM;
                            }

                            if (ISBITMASK(0x00ff0000, 0x0000ff00, 0x000000ff, 0x00000000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_B8G8R8X8_UNORM;
                            }

                            // No DXGI format maps to ISBITMASK(0x000000ff, 0x0000ff00, 0x00ff0000, 0x00000000) aka D3DFMT_X8B8G8R8

                            // Note that many common DDS reader/writers (including D3DX) swap the
                            // the RED/BLUE masks for 10:10:10:2 formats. We assumme
                            // below that the 'backwards' header mask is being used since it is most
                            // likely written by D3DX. The more robust solution is to use the 'DX10'
                            // header extension and specify the DXGI_FORMAT_R10G10B10A2_UNORM format directly

                            // For 'correct' writers, this should be 0x000003ff, 0x000ffc00, 0x3ff00000 for RGB data
                            if (ISBITMASK(0x3ff00000, 0x000ffc00, 0x000003ff, 0xc0000000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_R10G10B10A2_UNORM;
                            }

                            // No DXGI format maps to ISBITMASK(0x000003ff, 0x000ffc00, 0x3ff00000, 0xc0000000) aka D3DFMT_A2R10G10B10

                            if (ISBITMASK(0x0000ffff, 0xffff0000, 0x00000000, 0x00000000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_R16G16_UNORM;
                            }

                            if (ISBITMASK(0xffffffff, 0x00000000, 0x00000000, 0x00000000))
                            {
                                // Only 32-bit color channel format in D3D9 was R32F
                                return DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT; // D3DX writes this out as a FourCC of 114
                            }
                            break;

                        case 24:
                            // No 24bpp DXGI formats aka D3DFMT_R8G8B8
                            break;

                        case 16:
                            if (ISBITMASK(0x7c00, 0x03e0, 0x001f, 0x8000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_B5G5R5A1_UNORM;
                            }
                            if (ISBITMASK(0xf800, 0x07e0, 0x001f, 0x0000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_B5G6R5_UNORM;
                            }

                            // No DXGI format maps to ISBITMASK(0x7c00, 0x03e0, 0x001f, 0x0000) aka D3DFMT_X1R5G5B5
                            if (ISBITMASK(0x0f00, 0x00f0, 0x000f, 0xf000))
                            {
                                return DXGI_FORMAT.DXGI_FORMAT_B4G4R4A4_UNORM;
                            }

                            // No DXGI format maps to ISBITMASK(0x0f00, 0x00f0, 0x000f, 0x0000) aka D3DFMT_X4R4G4B4

                            // No 3:3:2, 3:3:2:8, or paletted DXGI formats aka D3DFMT_A8R3G3B2, D3DFMT_R3G3B2, D3DFMT_P8, D3DFMT_A8P8, etc.
                            break;
                    }
                }
                else if ((dwFlags & DDS_LUMINANCE) > 0)
                {
                    if (8 == dwRGBBitCount)
                    {
                        if (ISBITMASK(0x000000ff, 0x00000000, 0x00000000, 0x00000000))
                        {
                            return DXGI_FORMAT.DXGI_FORMAT_R8_UNORM; // D3DX10/11 writes this out as DX10 extension
                        }

                        // No DXGI format maps to ISBITMASK(0x0f, 0x00, 0x00, 0xf0) aka D3DFMT_A4L4
                    }

                    if (16 == dwRGBBitCount)
                    {
                        if (ISBITMASK(0x0000ffff, 0x00000000, 0x00000000, 0x00000000))
                        {
                            return DXGI_FORMAT.DXGI_FORMAT_R16_UNORM; // D3DX10/11 writes this out as DX10 extension
                        }
                        if (ISBITMASK(0x000000ff, 0x00000000, 0x00000000, 0x0000ff00))
                        {
                            return DXGI_FORMAT.DXGI_FORMAT_R8G8_UNORM; // D3DX10/11 writes this out as DX10 extension
                        }
                    }
                }
                else if ((dwFlags & DDS_ALPHA) > 0)
                {
                    if (8 == dwRGBBitCount)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_A8_UNORM;
                    }
                }
                else if ((dwFlags & DDS_FOURCC) > 0)
                {
                    if (MAKEFOURCC('D', 'X', 'T', '1') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM;
                    }
                    if (MAKEFOURCC('D', 'X', 'T', '3') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM;
                    }
                    if (MAKEFOURCC('D', 'X', 'T', '5') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM;
                    }

                    // While pre-mulitplied alpha isn't directly supported by the DXGI formats,
                    // they are basically the same as these BC formats so they can be mapped
                    if (MAKEFOURCC('D', 'X', 'T', '2') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC2_UNORM;
                    }
                    if (MAKEFOURCC('D', 'X', 'T', '4') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM;
                    }

                    if (MAKEFOURCC('A', 'T', 'I', '1') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM;
                    }
                    if (MAKEFOURCC('B', 'C', '4', 'U') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM;
                    }
                    if (MAKEFOURCC('B', 'C', '4', 'S') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC4_SNORM;
                    }

                    if (MAKEFOURCC('A', 'T', 'I', '2') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM;
                    }
                    if (MAKEFOURCC('B', 'C', '5', 'U') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC5_UNORM;
                    }
                    if (MAKEFOURCC('B', 'C', '5', 'S') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM;
                    }

                    // BC6H and BC7 are written using the "DX10" extended header

                    if (MAKEFOURCC('R', 'G', 'B', 'G') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_R8G8_B8G8_UNORM;
                    }
                    if (MAKEFOURCC('G', 'R', 'G', 'B') == dwFourCC)
                    {
                        return DXGI_FORMAT.DXGI_FORMAT_G8R8_G8B8_UNORM;
                    }

                    // Check for D3DFORMAT enums being set here
                    switch (dwFourCC)
                    {
                        case 36: // D3DFMT_A16B16G16R16
                            return DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM;

                        case 110: // D3DFMT_Q16W16V16U16
                            return DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_SNORM;

                        case 111: // D3DFMT_R16F
                            return DXGI_FORMAT.DXGI_FORMAT_R16_FLOAT;

                        case 112: // D3DFMT_G16R16F
                            return DXGI_FORMAT.DXGI_FORMAT_R16G16_FLOAT;

                        case 113: // D3DFMT_A16B16G16R16F
                            return DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT;

                        case 114: // D3DFMT_R32F
                            return DXGI_FORMAT.DXGI_FORMAT_R32_FLOAT;

                        case 115: // D3DFMT_G32R32F
                            return DXGI_FORMAT.DXGI_FORMAT_R32G32_FLOAT;

                        case 116: // D3DFMT_A32B32G32R32F
                            return DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT;
                    }
                }

                return DXGI_FORMAT.DXGI_FORMAT_UNKNOWN;
            }


        };

        public enum DDS_FLAGS : uint
        {
            DDS_FLAGS_NONE = 0x0,

            DDS_FLAGS_LEGACY_DWORD = 0x1,
            // Assume pitch is DWORD aligned instead of BYTE aligned (used by some legacy DDS files)

            DDS_FLAGS_NO_LEGACY_EXPANSION = 0x2,
            // Do not implicitly convert legacy formats that result in larger pixel sizes (24 bpp, 3:3:2, A8L8, A4L4, P8, A8P8) 

            DDS_FLAGS_NO_R10B10G10A2_FIXUP = 0x4,
            // Do not use work-around for long-standing D3DX DDS file format issue which reversed the 10:10:10:2 color order masks

            DDS_FLAGS_FORCE_RGB = 0x8,
            // Convert DXGI 1.1 BGR formats to DXGI_FORMAT_R8G8B8A8_UNORM to avoid use of optional WDDM 1.1 formats

            DDS_FLAGS_NO_16BPP = 0x10,
            // Conversions avoid use of 565, 5551, and 4444 formats and instead expand to 8888 to avoid use of optional WDDM 1.2 formats

            DDS_FLAGS_EXPAND_LUMINANCE = 0x20,
            // When loading legacy luminance formats expand replicating the color channels rather than leaving them packed (L8, L16, A8L8)

            DDS_FLAGS_FORCE_DX10_EXT = 0x10000,
            // Always use the 'DX10' header extension for DDS writer (i.e. don't try to write DX9 compatible DDS files)

            DDS_FLAGS_FORCE_DX10_EXT_MISC2 = 0x20000,
            // DDS_FLAGS_FORCE_DX10_EXT including miscFlags2 information (result may not be compatible with D3DX10 or D3DX11)
        };





















        internal static byte[] DecompressDxt1(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressDxt1(imageStream, width, height);
        }

        internal static byte[] DecompressDxt1(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressDxt1Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressDxt1Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            ushort c0 = imageReader.ReadUInt16();
            ushort c1 = imageReader.ReadUInt16();

            byte r0, g0, b0;
            byte r1, g1, b1;
            ConvertRgb565ToRgb888(c0, out r0, out g0, out b0);
            ConvertRgb565ToRgb888(c1, out r1, out g1, out b1);

            uint lookupTable = imageReader.ReadUInt32();

            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    byte r = 0, g = 0, b = 0, a = 255;
                    uint index = (lookupTable >> 2 * (4 * blockY + blockX)) & 0x03;

                    if (c0 > c1)
                    {
                        switch (index)
                        {
                            case 0:
                                r = r0;
                                g = g0;
                                b = b0;
                                break;
                            case 1:
                                r = r1;
                                g = g1;
                                b = b1;
                                break;
                            case 2:
                                r = (byte)((2 * r0 + r1) / 3);
                                g = (byte)((2 * g0 + g1) / 3);
                                b = (byte)((2 * b0 + b1) / 3);
                                break;
                            case 3:
                                r = (byte)((r0 + 2 * r1) / 3);
                                g = (byte)((g0 + 2 * g1) / 3);
                                b = (byte)((b0 + 2 * b1) / 3);
                                break;
                        }
                    }
                    else
                    {
                        switch (index)
                        {
                            case 0:
                                r = r0;
                                g = g0;
                                b = b0;
                                break;
                            case 1:
                                r = r1;
                                g = g1;
                                b = b1;
                                break;
                            case 2:
                                r = (byte)((r0 + r1) / 2);
                                g = (byte)((g0 + g1) / 2);
                                b = (byte)((b0 + b1) / 2);
                                break;
                            case 3:
                                r = 0;
                                g = 0;
                                b = 0;
                                a = 0;
                                break;
                        }
                    }

                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = g;
                        imageData[offset + 2] = b;
                        imageData[offset + 3] = a;
                    }
                }
            }
        }


        internal static byte[] DecompressDxt3(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressDxt3(imageStream, width, height);
        }

        internal static byte[] DecompressDxt3(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressDxt3Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressDxt3Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            byte a0 = imageReader.ReadByte();
            byte a1 = imageReader.ReadByte();
            byte a2 = imageReader.ReadByte();
            byte a3 = imageReader.ReadByte();
            byte a4 = imageReader.ReadByte();
            byte a5 = imageReader.ReadByte();
            byte a6 = imageReader.ReadByte();
            byte a7 = imageReader.ReadByte();

            ushort c0 = imageReader.ReadUInt16();
            ushort c1 = imageReader.ReadUInt16();

            byte r0, g0, b0;
            byte r1, g1, b1;
            ConvertRgb565ToRgb888(c0, out r0, out g0, out b0);
            ConvertRgb565ToRgb888(c1, out r1, out g1, out b1);

            uint lookupTable = imageReader.ReadUInt32();

            int alphaIndex = 0;
            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    byte r = 0, g = 0, b = 0, a = 0;

                    uint index = (lookupTable >> 2 * (4 * blockY + blockX)) & 0x03;

                    switch (alphaIndex)
                    {
                        case 0:
                            a = (byte)((a0 & 0x0F) | ((a0 & 0x0F) << 4));
                            break;
                        case 1:
                            a = (byte)((a0 & 0xF0) | ((a0 & 0xF0) >> 4));
                            break;
                        case 2:
                            a = (byte)((a1 & 0x0F) | ((a1 & 0x0F) << 4));
                            break;
                        case 3:
                            a = (byte)((a1 & 0xF0) | ((a1 & 0xF0) >> 4));
                            break;
                        case 4:
                            a = (byte)((a2 & 0x0F) | ((a2 & 0x0F) << 4));
                            break;
                        case 5:
                            a = (byte)((a2 & 0xF0) | ((a2 & 0xF0) >> 4));
                            break;
                        case 6:
                            a = (byte)((a3 & 0x0F) | ((a3 & 0x0F) << 4));
                            break;
                        case 7:
                            a = (byte)((a3 & 0xF0) | ((a3 & 0xF0) >> 4));
                            break;
                        case 8:
                            a = (byte)((a4 & 0x0F) | ((a4 & 0x0F) << 4));
                            break;
                        case 9:
                            a = (byte)((a4 & 0xF0) | ((a4 & 0xF0) >> 4));
                            break;
                        case 10:
                            a = (byte)((a5 & 0x0F) | ((a5 & 0x0F) << 4));
                            break;
                        case 11:
                            a = (byte)((a5 & 0xF0) | ((a5 & 0xF0) >> 4));
                            break;
                        case 12:
                            a = (byte)((a6 & 0x0F) | ((a6 & 0x0F) << 4));
                            break;
                        case 13:
                            a = (byte)((a6 & 0xF0) | ((a6 & 0xF0) >> 4));
                            break;
                        case 14:
                            a = (byte)((a7 & 0x0F) | ((a7 & 0x0F) << 4));
                            break;
                        case 15:
                            a = (byte)((a7 & 0xF0) | ((a7 & 0xF0) >> 4));
                            break;
                    }
                    ++alphaIndex;

                    switch (index)
                    {
                        case 0:
                            r = r0;
                            g = g0;
                            b = b0;
                            break;
                        case 1:
                            r = r1;
                            g = g1;
                            b = b1;
                            break;
                        case 2:
                            r = (byte)((2 * r0 + r1) / 3);
                            g = (byte)((2 * g0 + g1) / 3);
                            b = (byte)((2 * b0 + b1) / 3);
                            break;
                        case 3:
                            r = (byte)((r0 + 2 * r1) / 3);
                            g = (byte)((g0 + 2 * g1) / 3);
                            b = (byte)((b0 + 2 * b1) / 3);
                            break;
                    }

                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = g;
                        imageData[offset + 2] = b;
                        imageData[offset + 3] = a;
                    }
                }
            }
        }


        internal static byte[] DecompressDxt5(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressDxt5(imageStream, width, height);
        }

        internal static byte[] DecompressDxt5(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressDxt5Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressDxt5Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            byte alpha0 = imageReader.ReadByte();
            byte alpha1 = imageReader.ReadByte();

            ulong alphaMask = (ulong)imageReader.ReadByte();
            alphaMask += (ulong)imageReader.ReadByte() << 8;
            alphaMask += (ulong)imageReader.ReadByte() << 16;
            alphaMask += (ulong)imageReader.ReadByte() << 24;
            alphaMask += (ulong)imageReader.ReadByte() << 32;
            alphaMask += (ulong)imageReader.ReadByte() << 40;

            ushort c0 = imageReader.ReadUInt16();
            ushort c1 = imageReader.ReadUInt16();

            byte r0, g0, b0;
            byte r1, g1, b1;
            ConvertRgb565ToRgb888(c0, out r0, out g0, out b0);
            ConvertRgb565ToRgb888(c1, out r1, out g1, out b1);

            uint lookupTable = imageReader.ReadUInt32();

            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    byte r = 0, g = 0, b = 0, a = 255;
                    uint index = (lookupTable >> 2 * (4 * blockY + blockX)) & 0x03;

                    uint alphaIndex = (uint)((alphaMask >> 3 * (4 * blockY + blockX)) & 0x07);
                    if (alphaIndex == 0)
                    {
                        a = alpha0;
                    }
                    else if (alphaIndex == 1)
                    {
                        a = alpha1;
                    }
                    else if (alpha0 > alpha1)
                    {
                        a = (byte)(((8 - alphaIndex) * alpha0 + (alphaIndex - 1) * alpha1) / 7);
                    }
                    else if (alphaIndex == 6)
                    {
                        a = 0;
                    }
                    else if (alphaIndex == 7)
                    {
                        a = 0xff;
                    }
                    else
                    {
                        a = (byte)(((6 - alphaIndex) * alpha0 + (alphaIndex - 1) * alpha1) / 5);
                    }

                    switch (index)
                    {
                        case 0:
                            r = r0;
                            g = g0;
                            b = b0;
                            break;
                        case 1:
                            r = r1;
                            g = g1;
                            b = b1;
                            break;
                        case 2:
                            r = (byte)((2 * r0 + r1) / 3);
                            g = (byte)((2 * g0 + g1) / 3);
                            b = (byte)((2 * b0 + b1) / 3);
                            break;
                        case 3:
                            r = (byte)((r0 + 2 * r1) / 3);
                            g = (byte)((g0 + 2 * g1) / 3);
                            b = (byte)((b0 + 2 * b1) / 3);
                            break;
                    }

                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = g;
                        imageData[offset + 2] = b;
                        imageData[offset + 3] = a;
                    }
                }
            }
        }

        private static void ConvertRgb565ToRgb888(ushort color, out byte r, out byte g, out byte b)
        {
            int temp;
            temp = (color >> 11) * 255 + 16;
            r = (byte)((temp / 32 + temp) / 32);
            temp = ((color & 0x07E0) >> 5) * 255 + 32;
            g = (byte)((temp / 64 + temp) / 64);
            temp = (color & 0x001F) * 255 + 16;
            b = (byte)((temp / 32 + temp) / 32);
        }

        private static void ConvertBgra5551ToRgba8(ushort color, out byte r, out byte g, out byte b, out byte a)
        {
            //added by dexy
            int temp;
            temp = ((color >> 11) & 0x1F) * 255 + 16;
            r = (byte)((temp / 32 + temp) / 32);
            temp = ((color >> 6) & 0x1F) * 255 + 32;
            g = (byte)((temp / 32 + temp) / 32);
            temp = ((color >> 1) & 0x1F) * 255 + 16;
            b = (byte)((temp / 32 + temp) / 32);
            a = (byte)((color & 1) * 255);
        }




        //these ones added by dexy - based on DecompressDxt

        internal static byte[] DecompressBC4(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressBC4(imageStream, width, height);
        }

        internal static byte[] DecompressBC4(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressBC4Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressBC4Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            byte r0 = imageReader.ReadByte();
            byte r1 = imageReader.ReadByte();

            ulong rMask = (ulong)imageReader.ReadByte();
            rMask += (ulong)imageReader.ReadByte() << 8;
            rMask += (ulong)imageReader.ReadByte() << 16;
            rMask += (ulong)imageReader.ReadByte() << 24;
            rMask += (ulong)imageReader.ReadByte() << 32;
            rMask += (ulong)imageReader.ReadByte() << 40;

            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    byte r = 255;

                    uint rIndex = (uint)((rMask >> 3 * (4 * blockY + blockX)) & 0x07);
                    if (rIndex == 0)
                    {
                        r = r0;
                    }
                    else if (rIndex == 1)
                    {
                        r = r1;
                    }
                    else if (r0 > r1)
                    {
                        r = (byte)(((8 - rIndex) * r0 + (rIndex - 1) * r1) / 7);
                    }
                    else if (rIndex == 6)
                    {
                        r = 0;
                    }
                    else if (rIndex == 7)
                    {
                        r = 0xff;
                    }
                    else
                    {
                        r = (byte)(((6 - rIndex) * r0 + (rIndex - 1) * r1) / 5);
                    }

                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = 0;
                        imageData[offset + 2] = 0;
                        imageData[offset + 3] = 255;
                    }
                }
            }
        }


        internal static byte[] DecompressBC5(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressBC5(imageStream, width, height);
        }

        internal static byte[] DecompressBC5(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressBC5Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressBC5Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            byte r0 = imageReader.ReadByte();
            byte r1 = imageReader.ReadByte();

            ulong rMask = (ulong)imageReader.ReadByte();
            rMask += (ulong)imageReader.ReadByte() << 8;
            rMask += (ulong)imageReader.ReadByte() << 16;
            rMask += (ulong)imageReader.ReadByte() << 24;
            rMask += (ulong)imageReader.ReadByte() << 32;
            rMask += (ulong)imageReader.ReadByte() << 40;

            byte g0 = imageReader.ReadByte();
            byte g1 = imageReader.ReadByte();

            ulong gMask = (ulong)imageReader.ReadByte();
            gMask += (ulong)imageReader.ReadByte() << 8;
            gMask += (ulong)imageReader.ReadByte() << 16;
            gMask += (ulong)imageReader.ReadByte() << 24;
            gMask += (ulong)imageReader.ReadByte() << 32;
            gMask += (ulong)imageReader.ReadByte() << 40;

            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    byte r = 255;
                    uint rIndex = (uint)((rMask >> 3 * (4 * blockY + blockX)) & 0x07);
                    if (rIndex == 0)
                    {
                        r = r0;
                    }
                    else if (rIndex == 1)
                    {
                        r = r1;
                    }
                    else if (r0 > r1)
                    {
                        r = (byte)(((8 - rIndex) * r0 + (rIndex - 1) * r1) / 7);
                    }
                    else if (rIndex == 6)
                    {
                        r = 0;
                    }
                    else if (rIndex == 7)
                    {
                        r = 0xff;
                    }
                    else
                    {
                        r = (byte)(((6 - rIndex) * r0 + (rIndex - 1) * r1) / 5);
                    }


                    byte g = 255;
                    uint gIndex = (uint)((gMask >> 3 * (4 * blockY + blockX)) & 0x07);
                    if (gIndex == 0)
                    {
                        r = r0;
                    }
                    else if (gIndex == 1)
                    {
                        r = r1;
                    }
                    else if (r0 > r1)
                    {
                        r = (byte)(((8 - gIndex) * r0 + (gIndex - 1) * r1) / 7);
                    }
                    else if (gIndex == 6)
                    {
                        r = 0;
                    }
                    else if (gIndex == 7)
                    {
                        r = 0xff;
                    }
                    else
                    {
                        r = (byte)(((6 - gIndex) * r0 + (gIndex - 1) * r1) / 5);
                    }


                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = g;
                        imageData[offset + 2] = 0;
                        imageData[offset + 3] = 255;
                    }
                }
            }
        }


        internal static byte[] DecompressBC6(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressBC6(imageStream, width, height);
        }

        internal static byte[] DecompressBC6(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressBC6Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressBC6Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            //TODO!
            //https://github.com/microsoft/DirectXTex/blob/main/DirectXTex/BC6HBC7.cpp

            /*
            byte r0 = imageReader.ReadByte();
            byte r1 = imageReader.ReadByte();
            ulong rMask = (ulong)imageReader.ReadByte();
            rMask += (ulong)imageReader.ReadByte() << 8;
            rMask += (ulong)imageReader.ReadByte() << 16;
            rMask += (ulong)imageReader.ReadByte() << 24;
            rMask += (ulong)imageReader.ReadByte() << 32;
            rMask += (ulong)imageReader.ReadByte() << 40;
            byte g0 = imageReader.ReadByte();
            byte g1 = imageReader.ReadByte();
            ulong gMask = (ulong)imageReader.ReadByte();
            gMask += (ulong)imageReader.ReadByte() << 8;
            gMask += (ulong)imageReader.ReadByte() << 16;
            gMask += (ulong)imageReader.ReadByte() << 24;
            gMask += (ulong)imageReader.ReadByte() << 32;
            gMask += (ulong)imageReader.ReadByte() << 40;

            for (int blockY = 0; blockY < 4; blockY++)
            {
                for (int blockX = 0; blockX < 4; blockX++)
                {
                    //...

                    int px = (x << 2) + blockX;
                    int py = (y << 2) + blockY;
                    if ((px < width) && (py < height))
                    {
                        int offset = ((py * width) + px) << 2;
                        imageData[offset] = r;
                        imageData[offset + 1] = g;
                        imageData[offset + 2] = b;
                        imageData[offset + 3] = a;
                    }
                }
            }
        
            */
        }


        internal static byte[] DecompressBC7(byte[] imageData, int width, int height)
        {
            using (MemoryStream imageStream = new MemoryStream(imageData))
                return DecompressBC7(imageStream, width, height);
        }

        internal static byte[] DecompressBC7(Stream imageStream, int width, int height)
        {
            byte[] imageData = new byte[width * height * 4];

            using (BinaryReader imageReader = new BinaryReader(imageStream))
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        DecompressBC7Block(imageReader, x, y, blockCountX, width, height, imageData);
                    }
                }
            }

            return imageData;
        }

        private static void DecompressBC7Block(BinaryReader imageReader, int x, int y, int blockCountX, int width, int height, byte[] imageData)
        {
            //https://github.com/microsoft/DirectXTex/blob/main/DirectXTex/BC6HBC7.cpp

            var b0 = imageReader.ReadUInt64();
            var b1 = imageReader.ReadUInt64();

            const int numChannels = 4;
            const int weightMax = 64;
            const int weightShift = 6;
            const int weightRound = 32;
            const int numPixelsPerBlock = 16;

            byte readBit(ref int bit)
            {
                if (bit >= 128) { return 0; }
                var v = (bit < 64) ? (byte)((b0 >> bit) & 1) : (byte)((b1 >> (bit - 64)) & 1);
                bit++;
                return v;
            }
            byte readBits(ref int bit, int num)
            {
                if (num <= 0) return 0;
                if (num > 8) return 0;
                if ((bit + num) > 128) { bit += num; return 0; }
                var bi2 = bit - 64;
                var mask = (1u << num) - 1;
                var v0 = (byte)((bit > 63) ? 0 : ((b0 >> bit) & mask));
                var v1 = (byte)((bi2 > 63) ? 0 : ((bi2 > 0) ? (b1 >> bi2) : (b1 << -bi2)) & mask);
                var v = (byte)(v0 | v1);
                bit += num;
                return v;
            }

            byte unquantizeByte(byte comp, int prec)
            {
                var comp2 = ((uint)comp << (8 - prec));
                return (byte)(comp2 | (comp2 >> prec));
            }
            LDRColour unquantize(LDRColour c, LDRColour rgbaPrec)
            {
                var q = new LDRColour();
                q.R = unquantizeByte(c.R, rgbaPrec.R);
                q.G = unquantizeByte(c.G, rgbaPrec.G);
                q.B = unquantizeByte(c.B, rgbaPrec.B);
                q.A = (rgbaPrec.A > 0) ? unquantizeByte(c.A, rgbaPrec.A) : (byte)0xFF;
                return q;
            }
            bool isFixUpOffset(int partitions, int shape, int offset)
            {
                for (int p = 0; p <= partitions; p++)
                {
                    if (offset == BC7_FixUp[partitions, shape, p])
                    {
                        return true;
                    }
                }
                return false;
            }
            LDRColour interpolate(LDRColour c0, LDRColour c1, int wc, int wa, int wcprec, int waprec)
            {
                var r = new LDRColour();
                int[] cweights = null;
                switch (wcprec)
                {
                    case 2: cweights = BC7_Weights2; break;
                    case 3: cweights = BC7_Weights3; break;
                    case 4: cweights = BC7_Weights4; break;
                }
                if (cweights != null)
                {
                    var bcw = (uint)cweights[wc];
                    var icw = (uint)weightMax - bcw; 
                    r.R = (byte)(((c0.R * icw) + (c1.R * bcw) + weightRound) >> weightShift);
                    r.G = (byte)(((c0.G * icw) + (c1.G * bcw) + weightRound) >> weightShift);
                    r.B = (byte)(((c0.B * icw) + (c1.B * bcw) + weightRound) >> weightShift);
                }
                int[] aweights = null;
                switch (waprec)
                {
                    case 2: aweights = BC7_Weights2; break;
                    case 3: aweights = BC7_Weights3; break;
                    case 4: aweights = BC7_Weights4; break;
                }
                if (aweights != null)
                {
                    var baw = (uint)aweights[wa];
                    var iaw = (uint)weightMax - baw;
                    r.A = (byte)(((c0.A * iaw) + (c1.A * baw) + weightRound) >> weightShift);
                }
                return r;
            }


            int first = 0;
            while ((first < 128) && (readBit(ref first) == 0)) { }
            var mode = (byte)(first - 1);

            if (mode < 8)
            {
                var partitions = BC7_Partitions[mode];
                var partitionBits = BC7_PartitionBits[mode];
                var rotationBits = BC7_RotationBits[mode];
                var indexModeBits = BC7_IndexModeBits[mode];
                var indexPrec = BC7_IndexPrec[mode];
                var indexPrec2 = BC7_IndexPrec2[mode];
                var rgbaPrec = BC7_RGBAPrec[mode];
                var rgbaPrecWithP = BC7_RGBAPrecWithP[mode];
                var pBits = BC7_PBits[mode];
                var numEndPts = (byte)((partitions + 1u) << 1);
                var startBit = mode + 1;
                var shape = readBits(ref startBit, partitionBits);
                var rotation = readBits(ref startBit, rotationBits);
                var indexMode = readBits(ref startBit, indexModeBits);
                var c = new BC7_TempData1();
                var p = 0u;
                var w1 = new BC7_TempData2();
                var w2 = new BC7_TempData2();
                for (int i = 0; i < numEndPts; i++)
                {
                    c.SetR(i, readBits(ref startBit, rgbaPrec.R));
                }
                for (int i = 0; i < numEndPts; i++)
                {
                    c.SetG(i, readBits(ref startBit, rgbaPrec.G));
                }
                for (int i = 0; i < numEndPts; i++)
                {
                    c.SetB(i, readBits(ref startBit, rgbaPrec.B));
                }
                for (int i = 0; i < numEndPts; i++)
                {
                    c.SetA(i, (rgbaPrec.A > 0) ? readBits(ref startBit, rgbaPrec.A) : (byte)0xFF);
                }
                for (int i = 0; i < pBits; i++)
                {
                    p = BitUtil.SetBit(p, readBit(ref startBit));
                }
                if (pBits != 0)
                {
                    for (int i = 0; i < numEndPts; i++)
                    {
                        var pi = i * pBits / numEndPts;
                        var ppi = BitUtil.IsBitSet(p, pi) ? 1u : 0u;
                        for (var ch = 0; ch < numChannels; ch++)
                        {
                            if (rgbaPrec.Get(ch) != rgbaPrecWithP.Get(ch))
                            {
                                var v = (uint)(c.Get(i, ch) << 1) | ppi;
                                c.Set(i, ch, (byte)v);
                            }
                        }
                    }
                }
                for (int i = 0; i < numEndPts; i++)
                {
                    var unq = unquantize(c.Get(i), rgbaPrecWithP);
                    c.Set(i, unq);
                }
                for (int i = 0; i < numPixelsPerBlock; i++)
                {
                    var numBits = isFixUpOffset(partitions, shape, i) ? (indexPrec - 1) : indexPrec;
                    var bits = readBits(ref startBit, numBits);
                    w1.Set(i, bits);
                }
                if (indexPrec2 != 0)
                {
                    for (int i = 0; i < numPixelsPerBlock; i++)
                    {
                        var numBits = (i != 0) ? indexPrec2 : (indexPrec2 - 1);
                        var bits = readBits(ref startBit, numBits);
                        w2.Set(i, bits);
                    }
                }
                for (int i = 0; i < numPixelsPerBlock; i++)
                {
                    var region = BC7_PartitionTable[partitions, shape, i];
                    var r0 = region << 1;
                    var r1 = r0 + 1;
                    var c0 = c.Get(r0);
                    var c1 = c.Get(r1);
                    var w1i = w1.Get(i);
                    var w2i = w2.Get(i);
                    LDRColour outPixel;
                    if (indexPrec2 == 0)
                    {
                        outPixel = interpolate(c0, c1, w1i, w1i, indexPrec, indexPrec);
                    }
                    else if (indexMode == 0)
                    {
                        outPixel = interpolate(c0, c1, w1i, w2i, indexPrec, indexPrec2);
                    }
                    else
                    {
                        outPixel = interpolate(c0, c1, w2i, w1i, indexPrec2, indexPrec);
                    }
                    byte t;
                    switch (rotation)
                    {
                        case 1: t = outPixel.R; outPixel.R = outPixel.A; outPixel.A = t; break;
                        case 2: t = outPixel.G; outPixel.G = outPixel.A; outPixel.A = t; break;
                        case 3: t = outPixel.B; outPixel.B = outPixel.A; outPixel.A = t; break;
                    }


                    var blockX = i % 4;
                    var blockY = i / 4;
                    var px = (x << 2) + blockX;
                    var py = (y << 2) + blockY;
                    var offset = ((py * width) + px) << 2;
                    imageData[offset] = outPixel.R;
                    imageData[offset + 1] = outPixel.G;
                    imageData[offset + 2] = outPixel.B;
                    imageData[offset + 3] = outPixel.A;
                }
            }
            else
            { }
        }

        private static byte[] BC7_Partitions =      { 2, 1, 2, 1, 0, 0, 0, 1 };
        private static byte[] BC7_PartitionBits =   { 4, 6, 6, 6, 0, 0, 0, 6 };
        private static byte[] BC7_PBits =           { 6, 2, 0, 4, 0, 0, 2, 4 };
        private static byte[] BC7_RotationBits =    { 0, 0, 0, 0, 2, 2, 0, 0 };
        private static byte[] BC7_IndexModeBits =   { 0, 0, 0, 0, 1, 0, 0, 0 };
        private static byte[] BC7_IndexPrec =       { 3, 3, 2, 2, 2, 2, 4, 2 };
        private static byte[] BC7_IndexPrec2 =      { 0, 0, 0, 0, 3, 2, 0, 0 };
        private static LDRColour[] BC7_RGBAPrec =
        {
            new LDRColour(4,4,4,0),
            new LDRColour(6,6,6,0),
            new LDRColour(5,5,5,0),
            new LDRColour(7,7,7,0),
            new LDRColour(5,5,5,6),
            new LDRColour(7,7,7,8),
            new LDRColour(7,7,7,7),
            new LDRColour(5,5,5,5),
        };
        private static LDRColour[] BC7_RGBAPrecWithP =
        {
            new LDRColour(5,5,5,0),
            new LDRColour(7,7,7,0),
            new LDRColour(5,5,5,0),
            new LDRColour(8,8,8,0),
            new LDRColour(5,5,5,6),
            new LDRColour(7,7,7,8),
            new LDRColour(8,8,8,8),
            new LDRColour(6,6,6,6),
        };
        private struct BC7_TempData1
        {
            private LDRColour c0;
            private LDRColour c1;
            private LDRColour c2;
            private LDRColour c3;
            private LDRColour c4;
            private LDRColour c5;

            public LDRColour Get(int i)
            {
                switch (i)
                {
                    case 0: return c0;
                    case 1: return c1;
                    case 2: return c2;
                    case 3: return c3;
                    case 4: return c4;
                    case 5: return c5;
                    default: return new LDRColour();
                }
            }
            public void Set(int i, LDRColour v)
            {
                switch (i)
                {
                    case 0: c0 = v; break;
                    case 1: c1 = v; break;
                    case 2: c2 = v; break;
                    case 3: c3 = v; break;
                    case 4: c4 = v; break;
                    case 5: c5 = v; break;
                    default:
                        break;
                }
            }
            public void SetR(int i, byte r)
            {
                switch (i)
                {
                    case 0: c0.R = r; break;
                    case 1: c1.R = r; break;
                    case 2: c2.R = r; break;
                    case 3: c3.R = r; break;
                    case 4: c4.R = r; break;
                    case 5: c5.R = r; break;
                    default:
                        break;
                }
            }
            public void SetG(int i, byte g)
            {
                switch (i)
                {
                    case 0: c0.G = g; break;
                    case 1: c1.G = g; break;
                    case 2: c2.G = g; break;
                    case 3: c3.G = g; break;
                    case 4: c4.G = g; break;
                    case 5: c5.G = g; break;
                    default:
                        break;
                }
            }
            public void SetB(int i, byte b)
            {
                switch (i)
                {
                    case 0: c0.B = b; break;
                    case 1: c1.B = b; break;
                    case 2: c2.B = b; break;
                    case 3: c3.B = b; break;
                    case 4: c4.B = b; break;
                    case 5: c5.B = b; break;
                    default:
                        break;
                }
            }
            public void SetA(int i, byte a)
            {
                switch (i)
                {
                    case 0: c0.A = a; break;
                    case 1: c1.A = a; break;
                    case 2: c2.A = a; break;
                    case 3: c3.A = a; break;
                    case 4: c4.A = a; break;
                    case 5: c5.A = a; break;
                    default:
                        break;
                }
            }
            public void Set(int i, int ch, byte v)
            {
                switch (ch)
                {
                    case 0: SetR(i, v); break;
                    case 1: SetG(i, v); break;
                    case 2: SetB(i, v); break;
                    case 3: SetA(i, v); break;
                    default:
                        break;
                }
            }
            public byte Get(int i, int ch)
            {
                switch (ch)
                {
                    case 0: return GetR(i);
                    case 1: return GetG(i);
                    case 2: return GetB(i);
                    case 3: return GetA(i);
                    default: return 0;
                }
            }
            public byte GetR(int i)
            {
                switch (i)
                {
                    case 0: return c0.R;
                    case 1: return c1.R;
                    case 2: return c2.R;
                    case 3: return c3.R;
                    case 4: return c4.R;
                    case 5: return c5.R;
                    default: return 0;
                }
            }
            public byte GetG(int i)
            {
                switch (i)
                {
                    case 0: return c0.G;
                    case 1: return c1.G;
                    case 2: return c2.G;
                    case 3: return c3.G;
                    case 4: return c4.G;
                    case 5: return c5.G;
                    default: return 0;
                }
            }
            public byte GetB(int i)
            {
                switch (i)
                {
                    case 0: return c0.B;
                    case 1: return c1.B;
                    case 2: return c2.B;
                    case 3: return c3.B;
                    case 4: return c4.B;
                    case 5: return c5.B;
                    default: return 0;
                }
            }
            public byte GetA(int i)
            {
                switch (i)
                {
                    case 0: return c0.A;
                    case 1: return c1.A;
                    case 2: return c2.A;
                    case 3: return c3.A;
                    case 4: return c4.A;
                    case 5: return c5.A;
                    default: return 0;
                }
            }
        }
        private struct BC7_TempData2
        {
            public byte b00;
            public byte b01;
            public byte b02;
            public byte b03;
            public byte b04;
            public byte b05;
            public byte b06;
            public byte b07;
            public byte b08;
            public byte b09;
            public byte b10;
            public byte b11;
            public byte b12;
            public byte b13;
            public byte b14;
            public byte b15;
            public byte Get(int i)
            {
                switch (i)
                {
                    default:return 0;
                    case 0: return b00;
                    case 1: return b01;
                    case 2: return b02;
                    case 3: return b03;
                    case 4: return b04;
                    case 5: return b05;
                    case 6: return b06;
                    case 7: return b07;
                    case 8: return b08;
                    case 9: return b09;
                    case 10: return b10;
                    case 11: return b11;
                    case 12: return b12;
                    case 13: return b13;
                    case 14: return b14;
                    case 15: return b15;
                }
            }
            public void Set(int i, byte v)
            {
                switch (i)
                {
                    case 0: b00 = v; break;
                    case 1: b01 = v; break;
                    case 2: b02 = v; break;
                    case 3: b03 = v; break;
                    case 4: b04 = v; break;
                    case 5: b05 = v; break;
                    case 6: b06 = v; break;
                    case 7: b07 = v; break;
                    case 8: b08 = v; break;
                    case 9: b09 = v; break;
                    case 10: b10 = v; break;
                    case 11: b11 = v; break;
                    case 12: b12 = v; break;
                    case 13: b13 = v; break;
                    case 14: b14 = v; break;
                    case 15: b15 = v; break;
                }
            }
        }
        private static byte[,,] BC7_FixUp =
        {
            {   // No fix-ups for 1st subset for BC6H or BC7
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },
                { 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 },{ 0, 0, 0 }
            },
            {   // BC6H/BC7 Partition Set Fixups for 2 Subsets
                { 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0,15, 0 },{ 0, 2, 0 },{ 0, 8, 0 },{ 0, 2, 0 },
                { 0, 2, 0 },{ 0, 8, 0 },{ 0, 8, 0 },{ 0,15, 0 },
                { 0, 2, 0 },{ 0, 8, 0 },{ 0, 2, 0 },{ 0, 2, 0 },
                { 0, 8, 0 },{ 0, 8, 0 },{ 0, 2, 0 },{ 0, 2, 0 },
                // BC7 Partition Set Fixups for 2 Subsets (second-half)
                { 0,15, 0 },{ 0,15, 0 },{ 0, 6, 0 },{ 0, 8, 0 },
                { 0, 2, 0 },{ 0, 8, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0, 2, 0 },{ 0, 8, 0 },{ 0, 2, 0 },{ 0, 2, 0 },
                { 0, 2, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0, 6, 0 },
                { 0, 6, 0 },{ 0, 2, 0 },{ 0, 6, 0 },{ 0, 8, 0 },
                { 0,15, 0 },{ 0,15, 0 },{ 0, 2, 0 },{ 0, 2, 0 },
                { 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },{ 0,15, 0 },
                { 0,15, 0 },{ 0, 2, 0 },{ 0, 2, 0 },{ 0,15, 0 }
            },
            {   // BC7 Partition Set Fixups for 3 Subsets
                { 0, 3,15 },{ 0, 3, 8 },{ 0,15, 8 },{ 0,15, 3 },
                { 0, 8,15 },{ 0, 3,15 },{ 0,15, 3 },{ 0,15, 8 },
                { 0, 8,15 },{ 0, 8,15 },{ 0, 6,15 },{ 0, 6,15 },
                { 0, 6,15 },{ 0, 5,15 },{ 0, 3,15 },{ 0, 3, 8 },
                { 0, 3,15 },{ 0, 3, 8 },{ 0, 8,15 },{ 0,15, 3 },
                { 0, 3,15 },{ 0, 3, 8 },{ 0, 6,15 },{ 0,10, 8 },
                { 0, 5, 3 },{ 0, 8,15 },{ 0, 8, 6 },{ 0, 6,10 },
                { 0, 8,15 },{ 0, 5,15 },{ 0,15,10 },{ 0,15, 8 },
                { 0, 8,15 },{ 0,15, 3 },{ 0, 3,15 },{ 0, 5,10 },
                { 0, 6,10 },{ 0,10, 8 },{ 0, 8, 9 },{ 0,15,10 },
                { 0,15, 6 },{ 0, 3,15 },{ 0,15, 8 },{ 0, 5,15 },
                { 0,15, 3 },{ 0,15, 6 },{ 0,15, 6 },{ 0,15, 8 },
                { 0, 3,15 },{ 0,15, 3 },{ 0, 5,15 },{ 0, 5,15 },
                { 0, 5,15 },{ 0, 8,15 },{ 0, 5,15 },{ 0,10,15 },
                { 0, 5,15 },{ 0,10,15 },{ 0, 8,15 },{ 0,13,15 },
                { 0,15, 3 },{ 0,12,15 },{ 0, 3,15 },{ 0, 3, 8 }
            }
        };
        private static byte[,,] BC7_PartitionTable =
        {
            {   // 1 Region case has no subsets (all 0)
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }
            },
            {   // BC6H/BC7 Partition Set for 2 Subsets
                { 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1 }, // Shape 0
                { 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1 }, // Shape 1
                { 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1 }, // Shape 2
                { 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 1, 1, 1 }, // Shape 3
                { 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 1 }, // Shape 4
                { 0, 0, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1 }, // Shape 5
                { 0, 0, 0, 1, 0, 0, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1 }, // Shape 6
                { 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 0, 1, 1, 1 }, // Shape 7
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1 }, // Shape 8
                { 0, 0, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, // Shape 9
                { 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 1, 1 }, // Shape 10
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 1 }, // Shape 11
                { 0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, // Shape 12
                { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 }, // Shape 13
                { 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, // Shape 14
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1 }, // Shape 15
                { 0, 0, 0, 0, 1, 0, 0, 0, 1, 1, 1, 0, 1, 1, 1, 1 }, // Shape 16
                { 0, 1, 1, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, // Shape 17
                { 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 1, 1, 0 }, // Shape 18
                { 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 0, 1, 0, 0, 0, 0 }, // Shape 19
                { 0, 0, 1, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, // Shape 20
                { 0, 0, 0, 0, 1, 0, 0, 0, 1, 1, 0, 0, 1, 1, 1, 0 }, // Shape 21
                { 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 1, 0, 0 }, // Shape 22
                { 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 0, 1 }, // Shape 23
                { 0, 0, 1, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0 }, // Shape 24
                { 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 1, 0, 0 }, // Shape 25
                { 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0 }, // Shape 26
                { 0, 0, 1, 1, 0, 1, 1, 0, 0, 1, 1, 0, 1, 1, 0, 0 }, // Shape 27
                { 0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 1, 0, 1, 0, 0, 0 }, // Shape 28
                { 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0 }, // Shape 29
                { 0, 1, 1, 1, 0, 0, 0, 1, 1, 0, 0, 0, 1, 1, 1, 0 }, // Shape 30
                { 0, 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 1, 0, 0 }, // Shape 31 
                { 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1 }, // Shape 32  // BC7 Partition Set for 2 Subsets (second-half)
                { 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1 }, // Shape 33
                { 0, 1, 0, 1, 1, 0, 1, 0, 0, 1, 0, 1, 1, 0, 1, 0 }, // Shape 34
                { 0, 0, 1, 1, 0, 0, 1, 1, 1, 1, 0, 0, 1, 1, 0, 0 }, // Shape 35
                { 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0 }, // Shape 36
                { 0, 1, 0, 1, 0, 1, 0, 1, 1, 0, 1, 0, 1, 0, 1, 0 }, // Shape 37
                { 0, 1, 1, 0, 1, 0, 0, 1, 0, 1, 1, 0, 1, 0, 0, 1 }, // Shape 38
                { 0, 1, 0, 1, 1, 0, 1, 0, 1, 0, 1, 0, 0, 1, 0, 1 }, // Shape 39
                { 0, 1, 1, 1, 0, 0, 1, 1, 1, 1, 0, 0, 1, 1, 1, 0 }, // Shape 40
                { 0, 0, 0, 1, 0, 0, 1, 1, 1, 1, 0, 0, 1, 0, 0, 0 }, // Shape 41
                { 0, 0, 1, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, 0, 0 }, // Shape 42
                { 0, 0, 1, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 0, 0 }, // Shape 43
                { 0, 1, 1, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0, 1, 1, 0 }, // Shape 44
                { 0, 0, 1, 1, 1, 1, 0, 0, 1, 1, 0, 0, 0, 0, 1, 1 }, // Shape 45
                { 0, 1, 1, 0, 0, 1, 1, 0, 1, 0, 0, 1, 1, 0, 0, 1 }, // Shape 46
                { 0, 0, 0, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0 }, // Shape 47
                { 0, 1, 0, 0, 1, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 }, // Shape 48
                { 0, 0, 1, 0, 0, 1, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0 }, // Shape 49
                { 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 1, 0, 0, 1, 0 }, // Shape 50
                { 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 1, 0, 0, 1, 0, 0 }, // Shape 51
                { 0, 1, 1, 0, 1, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1 }, // Shape 52
                { 0, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 0, 1, 0, 0, 1 }, // Shape 53
                { 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 1, 1, 1, 0, 0 }, // Shape 54
                { 0, 0, 1, 1, 1, 0, 0, 1, 1, 1, 0, 0, 0, 1, 1, 0 }, // Shape 55
                { 0, 1, 1, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 0, 0, 1 }, // Shape 56
                { 0, 1, 1, 0, 0, 0, 1, 1, 0, 0, 1, 1, 1, 0, 0, 1 }, // Shape 57
                { 0, 1, 1, 1, 1, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 1 }, // Shape 58
                { 0, 0, 0, 1, 1, 0, 0, 0, 1, 1, 1, 0, 0, 1, 1, 1 }, // Shape 59
                { 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1 }, // Shape 60
                { 0, 0, 1, 1, 0, 0, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0 }, // Shape 61
                { 0, 0, 1, 0, 0, 0, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0 }, // Shape 62
                { 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 1, 1, 0, 1, 1, 1 }  // Shape 63
            },
            {   // BC7 Partition Set for 3 Subsets
                { 0, 0, 1, 1, 0, 0, 1, 1, 0, 2, 2, 1, 2, 2, 2, 2 }, // Shape 0
                { 0, 0, 0, 1, 0, 0, 1, 1, 2, 2, 1, 1, 2, 2, 2, 1 }, // Shape 1
                { 0, 0, 0, 0, 2, 0, 0, 1, 2, 2, 1, 1, 2, 2, 1, 1 }, // Shape 2
                { 0, 2, 2, 2, 0, 0, 2, 2, 0, 0, 1, 1, 0, 1, 1, 1 }, // Shape 3
                { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 1, 1, 2, 2 }, // Shape 4
                { 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 2, 2, 0, 0, 2, 2 }, // Shape 5
                { 0, 0, 2, 2, 0, 0, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1 }, // Shape 6
                { 0, 0, 1, 1, 0, 0, 1, 1, 2, 2, 1, 1, 2, 2, 1, 1 }, // Shape 7
                { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2 }, // Shape 8
                { 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2 }, // Shape 9
                { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2 }, // Shape 10
                { 0, 0, 1, 2, 0, 0, 1, 2, 0, 0, 1, 2, 0, 0, 1, 2 }, // Shape 11
                { 0, 1, 1, 2, 0, 1, 1, 2, 0, 1, 1, 2, 0, 1, 1, 2 }, // Shape 12
                { 0, 1, 2, 2, 0, 1, 2, 2, 0, 1, 2, 2, 0, 1, 2, 2 }, // Shape 13
                { 0, 0, 1, 1, 0, 1, 1, 2, 1, 1, 2, 2, 1, 2, 2, 2 }, // Shape 14
                { 0, 0, 1, 1, 2, 0, 0, 1, 2, 2, 0, 0, 2, 2, 2, 0 }, // Shape 15
                { 0, 0, 0, 1, 0, 0, 1, 1, 0, 1, 1, 2, 1, 1, 2, 2 }, // Shape 16
                { 0, 1, 1, 1, 0, 0, 1, 1, 2, 0, 0, 1, 2, 2, 0, 0 }, // Shape 17
                { 0, 0, 0, 0, 1, 1, 2, 2, 1, 1, 2, 2, 1, 1, 2, 2 }, // Shape 18
                { 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 1, 1, 1, 1 }, // Shape 19
                { 0, 1, 1, 1, 0, 1, 1, 1, 0, 2, 2, 2, 0, 2, 2, 2 }, // Shape 20
                { 0, 0, 0, 1, 0, 0, 0, 1, 2, 2, 2, 1, 2, 2, 2, 1 }, // Shape 21
                { 0, 0, 0, 0, 0, 0, 1, 1, 0, 1, 2, 2, 0, 1, 2, 2 }, // Shape 22
                { 0, 0, 0, 0, 1, 1, 0, 0, 2, 2, 1, 0, 2, 2, 1, 0 }, // Shape 23
                { 0, 1, 2, 2, 0, 1, 2, 2, 0, 0, 1, 1, 0, 0, 0, 0 }, // Shape 24
                { 0, 0, 1, 2, 0, 0, 1, 2, 1, 1, 2, 2, 2, 2, 2, 2 }, // Shape 25
                { 0, 1, 1, 0, 1, 2, 2, 1, 1, 2, 2, 1, 0, 1, 1, 0 }, // Shape 26
                { 0, 0, 0, 0, 0, 1, 1, 0, 1, 2, 2, 1, 1, 2, 2, 1 }, // Shape 27
                { 0, 0, 2, 2, 1, 1, 0, 2, 1, 1, 0, 2, 0, 0, 2, 2 }, // Shape 28
                { 0, 1, 1, 0, 0, 1, 1, 0, 2, 0, 0, 2, 2, 2, 2, 2 }, // Shape 29
                { 0, 0, 1, 1, 0, 1, 2, 2, 0, 1, 2, 2, 0, 0, 1, 1 }, // Shape 30
                { 0, 0, 0, 0, 2, 0, 0, 0, 2, 2, 1, 1, 2, 2, 2, 1 }, // Shape 31
                { 0, 0, 0, 0, 0, 0, 0, 2, 1, 1, 2, 2, 1, 2, 2, 2 }, // Shape 32
                { 0, 2, 2, 2, 0, 0, 2, 2, 0, 0, 1, 2, 0, 0, 1, 1 }, // Shape 33
                { 0, 0, 1, 1, 0, 0, 1, 2, 0, 0, 2, 2, 0, 2, 2, 2 }, // Shape 34
                { 0, 1, 2, 0, 0, 1, 2, 0, 0, 1, 2, 0, 0, 1, 2, 0 }, // Shape 35
                { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 0, 0, 0, 0 }, // Shape 36
                { 0, 1, 2, 0, 1, 2, 0, 1, 2, 0, 1, 2, 0, 1, 2, 0 }, // Shape 37
                { 0, 1, 2, 0, 2, 0, 1, 2, 1, 2, 0, 1, 0, 1, 2, 0 }, // Shape 38
                { 0, 0, 1, 1, 2, 2, 0, 0, 1, 1, 2, 2, 0, 0, 1, 1 }, // Shape 39
                { 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 0, 0, 0, 0, 1, 1 }, // Shape 40
                { 0, 1, 0, 1, 0, 1, 0, 1, 2, 2, 2, 2, 2, 2, 2, 2 }, // Shape 41
                { 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 2, 1, 2, 1, 2, 1 }, // Shape 42
                { 0, 0, 2, 2, 1, 1, 2, 2, 0, 0, 2, 2, 1, 1, 2, 2 }, // Shape 43
                { 0, 0, 2, 2, 0, 0, 1, 1, 0, 0, 2, 2, 0, 0, 1, 1 }, // Shape 44
                { 0, 2, 2, 0, 1, 2, 2, 1, 0, 2, 2, 0, 1, 2, 2, 1 }, // Shape 45
                { 0, 1, 0, 1, 2, 2, 2, 2, 2, 2, 2, 2, 0, 1, 0, 1 }, // Shape 46
                { 0, 0, 0, 0, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1 }, // Shape 47
                { 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 2, 2, 2, 2 }, // Shape 48
                { 0, 2, 2, 2, 0, 1, 1, 1, 0, 2, 2, 2, 0, 1, 1, 1 }, // Shape 49
                { 0, 0, 0, 2, 1, 1, 1, 2, 0, 0, 0, 2, 1, 1, 1, 2 }, // Shape 50
                { 0, 0, 0, 0, 2, 1, 1, 2, 2, 1, 1, 2, 2, 1, 1, 2 }, // Shape 51
                { 0, 2, 2, 2, 0, 1, 1, 1, 0, 1, 1, 1, 0, 2, 2, 2 }, // Shape 52
                { 0, 0, 0, 2, 1, 1, 1, 2, 1, 1, 1, 2, 0, 0, 0, 2 }, // Shape 53
                { 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 2, 2, 2, 2 }, // Shape 54
                { 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 1, 2, 2, 1, 1, 2 }, // Shape 55
                { 0, 1, 1, 0, 0, 1, 1, 0, 2, 2, 2, 2, 2, 2, 2, 2 }, // Shape 56
                { 0, 0, 2, 2, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 2, 2 }, // Shape 57
                { 0, 0, 2, 2, 1, 1, 2, 2, 1, 1, 2, 2, 0, 0, 2, 2 }, // Shape 58
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 1, 2 }, // Shape 59
                { 0, 0, 0, 2, 0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0, 1 }, // Shape 60
                { 0, 2, 2, 2, 1, 2, 2, 2, 0, 2, 2, 2, 1, 2, 2, 2 }, // Shape 61
                { 0, 1, 0, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, // Shape 62
                { 0, 1, 1, 1, 2, 0, 1, 1, 2, 2, 0, 1, 2, 2, 2, 0 }  // Shape 63
            }
        };
        private static int[] BC7_Weights2 = { 0, 21, 43, 64 };
        private static int[] BC7_Weights3 = { 0, 9, 18, 27, 37, 46, 55, 64 };
        private static int[] BC7_Weights4 = { 0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64 };


        private static byte[] ConvertA8ToRGBA8(byte[] imgdata, int w, int h)
        {
            var px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i++)
            {
                byte av = imgdata[i];
                int pxi = i * 4;
                if (pxi < pxmax)
                {
                    px[pxi] = av;
                    px[pxi + 1] = av;
                    px[pxi + 2] = av;
                    px[pxi + 3] = 255;
                }
            }
            return px;
        }
        private static byte[] ConvertR8ToRGBA8(byte[] imgdata, int w, int h)
        {
            var px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i++)
            {
                byte av = imgdata[i];
                int pxi = i * 4;
                if (pxi < pxmax)
                {
                    px[pxi] = av;
                    px[pxi + 1] = 0;
                    px[pxi + 2] = 0;
                    px[pxi + 3] = 255;
                }
            }
            return px;
        }
        private static byte[] ConvertR8G8ToRGBA8(byte[] imgdata, int w, int h)
        {
            var px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i+= 2)
            {
                byte v0 = imgdata[i];
                byte v1 = imgdata[i+1];
                int pxi = i * 2;
                if (pxi < pxmax)
                {
                    px[pxi] = v0;
                    px[pxi + 1] = v1;
                    px[pxi + 2] = 0;
                    px[pxi + 3] = 255;
                }
            }
            return px;
        }
        private static byte[] ConvertBGR5A1ToRGBA8(byte[] imgdata, int w, int h)
        {
            var px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i+=2)
            {
                byte v0 = imgdata[i];
                byte v1 = imgdata[i + 1];
                ushort vu = (ushort)(v1 * 255 + v0);
                int pxi = i * 2;//check this? was:4
                if (pxi < pxmax)
                {
                    ConvertBgra5551ToRgba8(vu, out px[pxi], out px[pxi + 1], out px[pxi + 2], out px[pxi + 3]);
                }
            }
            return px;
        }
        private static byte[] ConvertRGB10A2ToRGBA8(byte[] imgdata, int w, int h)
        {
            var px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i += 4)
            {
                byte v0 = imgdata[i];
                byte v1 = imgdata[i + 1];
                byte v2 = imgdata[i + 2];
                byte v3 = imgdata[i + 3];
                uint vu = (uint)((v3<<24) + (v2<<16) + (v1<<8) + v0);
                int pxi = i;
                if (pxi < pxmax)
                {
                    px[pxi + 0] = (byte)((((vu >> 00) & 0x3FF) / 1023.0f) * 255.0f);
                    px[pxi + 1] = (byte)((((vu >> 10) & 0x3FF) / 1023.0f) * 255.0f);
                    px[pxi + 2] = (byte)((((vu >> 20) & 0x3FF) / 1023.0f) * 255.0f);
                    px[pxi + 3] = (byte)((((vu >> 30) & 0x3) / 3.0f) * 255.0f);
                }
            }
            return px;
        }
        private static byte[] ConvertRGBA16ToRGBA8(byte[] imgdata, int w, int h)
        {
            byte[] px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i += 8)
            {
                int pxi = i / 2;
                if (pxi < pxmax)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        int ii = i + c * 2;
                        byte v0 = imgdata[ii];
                        byte v1 = imgdata[ii + 1];
                        ushort vu = (ushort)((v1<<8) + v0);
                        px[pxi + c] = (byte)((vu / 65535.0f) * 255.0f);
                    }
                }
            }
            return px;
        }
        private static byte[] ConvertR16ToRGBA8(byte[] imgdata, int w, int h)
        {
            byte[] px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i += 2)
            {
                int pxi = i * 2;
                if (pxi < pxmax)
                {
                    byte v0 = imgdata[i];
                    byte v1 = imgdata[i + 1];
                    ushort vu = (ushort)((v1 << 8) + v0);
                    byte av = (byte)((vu / 65535.0f) * 255.0f);
                    px[pxi] = av;
                    px[pxi + 1] = av;
                    px[pxi + 2] = av;
                    px[pxi + 3] = 255;
                }
            }
            return px;
        }
        private static byte[] ConvertRGBA32FToRGBA8(byte[] imgdata, int w, int h)
        {
            byte[] px = new byte[w * h * 4];
            var pxmax = px.Length - 3;
            for (int i = 0; i < imgdata.Length; i += 16)
            {
                int pxi = i / 4;
                if (pxi < pxmax)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        int ii = i + c * 4;
                        var fv = BufferUtil.ReadSingle(imgdata, ii);
                        px[pxi + c] = (byte)(Math.Min(fv, 1.0f) * 255.0f);
                    }
                }
            }
            return px;
        }
        private static byte[] ConvertR11G11B10FToRGBA8(byte[] imgdata, int w, int h)
        {
            byte[] px = new byte[w * h * 4];
            for (int i = 0; i < imgdata.Length; i += 4)
            {
                var v = BufferUtil.ReadUint(imgdata, i);
                float r = (v & 0x7FF) / 2047.0f;
                float g = ((v >> 11) & 0x7FF) / 2047.0f;
                float b = ((v >> 22) & 0x3FF) / 1023.0f;
                px[i + 0] = (byte)(r * 255);
                px[i + 1] = (byte)(g * 255);
                px[i + 2] = (byte)(b * 255);
                px[i + 3] = 255;
            }
            return px;
        }









        private static bool IsPowerOfTwo(uint n)
        {
            if (n == 0) return false;
            return (n & (n - 1)) == 0;
        }

        public static void GenerateMips(Texture tex)
        {
            if (tex == null) return;
            if (tex.Format != TextureFormat.A8B8G8R8) throw new Exception("Generating mips is only supported for RGBA8 format!");
            if (IsPowerOfTwo(tex.Width) == false) throw new Exception("Couldn't generate mips: Texture width isn't a power of two!");
            if (IsPowerOfTwo(tex.Height) == false) throw new Exception("Couldn't generate mips: Texture height isn't a power of two!");

            var width = tex.Width;
            var height = tex.Height;
            var data = tex.Data;

            var mips = new List<byte[]>();
            mips.Add(data);
            var src = data;
            var cw = (uint)width;
            var ch = (uint)height;
            var totsiz = (uint)data.Length;
            while (true)
            {
                var srcstrid = (int)cw * 4;

                cw = cw / 2;
                ch = ch / 2;
                if (cw < 4) break;
                if (ch < 4) break;

                var pxc = cw * ch;
                var cmipsiz = pxc * 4;
                var cmip = new byte[cmipsiz];

                for (int i = 0; i < pxc; i++)
                {
                    var i4 = i * 4;
                    var cx = i % (int)cw;
                    var cy = i / (int)cw;
                    var sb = cx * 8 + cy * srcstrid * 2;
                    var c0 = BufferUtil.ReadStruct<LDRColour>(src, sb);
                    var c1 = BufferUtil.ReadStruct<LDRColour>(src, sb + 4);
                    var c2 = BufferUtil.ReadStruct<LDRColour>(src, srcstrid + sb);
                    var c3 = BufferUtil.ReadStruct<LDRColour>(src, srcstrid + sb + 4);
                    var a = (uint)(c0.A + c1.A + c2.A + c3.A);
                    if (a >= 1020)
                    {
                        cmip[i4+0] = (byte)(((c0.R + c1.R + c2.R + c3.R) / 4) & 0xFF);
                        cmip[i4+1] = (byte)(((c0.G + c1.G + c2.G + c3.G) / 4) & 0xFF);
                        cmip[i4+2] = (byte)(((c0.B + c1.B + c2.B + c3.B) / 4) & 0xFF);
                        cmip[i4+3] = (byte)(0xFF);
                    }
                    else
                    {
                        var thresh = 0x3F;
                        var tr = 0u;
                        var tg = 0u;
                        var tb = 0u;
                        var ta = a / 4;
                        var tc = 0u;
                        if (c0.A > thresh) 
                        {
                            tr += c0.R;
                            tg += c0.G;
                            tb += c0.B;
                            tc++;
                        }
                        if (c1.A > thresh)
                        {
                            tr += c1.R;
                            tg += c1.G;
                            tb += c1.B;
                            tc++;
                        }
                        if (c2.A > thresh)
                        {
                            tr += c2.R;
                            tg += c2.G;
                            tb += c2.B;
                            tc++;
                        }
                        if (c3.A > thresh)
                        {
                            tr += c3.R;
                            tg += c3.G;
                            tb += c3.B;
                            tc++;
                        }
                        if (tc == 0)
                        {
                            tr = (uint)(c0.R + c1.R + c2.R + c3.R) / 4;
                            tg = (uint)(c0.G + c1.G + c2.G + c3.G) / 4;
                            tb = (uint)(c0.B + c1.B + c2.B + c3.B) / 4;
                            ta = 0;
                        }
                        else if (tc > 1)
                        {
                            tr = tr / tc;
                            tg = tg / tc;
                            tb = tb / tc;
                        }
                        cmip[i4 + 0] = (byte)(tr & 0xFF);
                        cmip[i4 + 1] = (byte)(tg & 0xFF);
                        cmip[i4 + 2] = (byte)(tb & 0xFF);
                        cmip[i4 + 3] = (byte)(ta & 0xFF);
                    }
                }

                mips.Add(cmip);
                totsiz += cmipsiz;
                src = cmip;
            }

            var dst = ConcatenateMips(mips);

            tex.MipLevels = (byte)mips.Count;
            tex.Data = dst;
        }





        private static BC1Block CompressBC1Block(HDRColour[] src, bool colourKey, float threshold)
        {

            uint steps;
            if (colourKey) // Determine if we need to colorkey this block
            {
                uint keyCount = 0;
                for (var i = 0; i < 16; i++)
                {
                    if (src[i].A <= threshold) keyCount++;
                }
                if (keyCount == 16)
                {
                    return new BC1Block(0, 0xFFFF, 0xFFFFFFFF);
                }
                steps = (keyCount > 0) ? 3u : 4u;
            }
            else
            {
                steps = 4u;
            }


            // Quantize block to R56B5, using Floyd Stienberg error diffusion.  This
            // increases the chance that colors will map directly to the quantized
            // axis endpoints.
            var colour = new BC1_TempData();
            for (var i = 0; i < 16; i++)
            {
                var clr = new HDRColour();
                clr.R = (float)((int)(src[i].R * 31.0f + 0.5f)) * (1.0f / 31.0f) * BC1_Luminance.R;
                clr.G = (float)((int)(src[i].G * 63.0f + 0.5f)) * (1.0f / 63.0f) * BC1_Luminance.G;
                clr.B = (float)((int)(src[i].B * 31.0f + 0.5f)) * (1.0f / 31.0f) * BC1_Luminance.B;
                clr.A = 1.0f;
                colour.Set(i, ref clr);
            }

            BC1_OptimiseRGB(out var ColourA, out var ColourB, ref colour, steps);

            var ColourC = new HDRColour();
            var ColourD = new HDRColour();
            ColourC.R = ColourA.R * BC1_LuminanceInv.R;
            ColourC.G = ColourA.G * BC1_LuminanceInv.G;
            ColourC.B = ColourA.B * BC1_LuminanceInv.B;
            ColourC.A = ColourA.A;
            ColourD.R = ColourB.R * BC1_LuminanceInv.R;
            ColourD.G = ColourB.G * BC1_LuminanceInv.G;
            ColourD.B = ColourB.B * BC1_LuminanceInv.B;
            ColourD.A = ColourB.A;
            var wColorA = BC1_Encode565(ref ColourC);
            var wColorB = BC1_Encode565(ref ColourD);
            if ((steps == 4) && (wColorA == wColorB))
            {
                return new BC1Block(wColorA, wColorB, 0);
            }
            BC1_Decode565(ref ColourC, wColorA);
            BC1_Decode565(ref ColourD, wColorB);
            ColourA.R = ColourC.R * BC1_Luminance.R;
            ColourA.G = ColourC.G * BC1_Luminance.G;
            ColourA.B = ColourC.B * BC1_Luminance.B;
            ColourB.R = ColourD.R * BC1_Luminance.R;
            ColourB.G = ColourD.G * BC1_Luminance.G;
            ColourB.B = ColourD.B * BC1_Luminance.B;


            // Calculate color steps
            var Step = new BC1_TempData();
            var pBC = new BC1Block();
            if ((steps == 3) == (wColorA <= wColorB))
            {
                pBC.RGB0 = wColorA;
                pBC.RGB1 = wColorB;
                Step.Set(0, ref ColourA);
                Step.Set(1, ref ColourB);
            }
            else
            {
                pBC.RGB0 = wColorB;
                pBC.RGB1 = wColorA;
                Step.Set(0, ref ColourB);
                Step.Set(1, ref ColourA);
            }
            uint[] pSteps;
            if (steps == 3)
            {
                pSteps = BC1_pSteps3;
                //BC1_HDRLerp(ref Step, 2, 0, 1, 0.5f);
            }
            else
            {
                pSteps = BC1_pSteps4;
                //BC1_HDRLerp(ref Step, 2, 0, 1, 1.0f / 3.0f);
                //BC1_HDRLerp(ref Step, 3, 0, 1, 2.0f / 3.0f);
            }

            // Calculate color direction
            var Dir = new HDRColour();
            var step0 = Step.Get(0);
            var step1 = Step.Get(1);
            Dir.R = step1.R - step0.R;
            Dir.G = step1.G - step0.G;
            Dir.B = step1.B - step0.B;
            Dir.A = 0.0f;
            var fSteps = (float)(steps - 1);
            var fScale = (wColorA != wColorB) ? (fSteps / (Dir.R * Dir.R + Dir.G * Dir.G + Dir.B * Dir.B)) : 0.0f;
            Dir.R *= fScale;
            Dir.G *= fScale;
            Dir.B *= fScale;

            // Encode colors
            uint dw = 0;
            for (var i = 0; i < 16; i++)
            {
                if ((steps == 3) && (src[i].A <= threshold))
                {
                    dw = (3u << 30) | (dw >> 2);
                }
                else
                {
                    var Clr = new HDRColour();
                    Clr.R = src[i].R * BC1_Luminance.R;
                    Clr.G = src[i].G * BC1_Luminance.G;
                    Clr.B = src[i].B * BC1_Luminance.B;
                    Clr.A = 1.0f;

                    var fDot = (Clr.R - step0.R) * Dir.R + (Clr.G - step0.G) * Dir.G + (Clr.B - step0.B) * Dir.B;

                    uint iStep;
                    if (fDot <= 0.0f) iStep = 0;
                    else if (fDot >= fSteps) iStep = 1;
                    else iStep = pSteps[(uint)(fDot + 0.5f)];

                    dw = (iStep << 30) | (dw >> 2);
                }
            }
            pBC.Bitmap = dw;

            return pBC;
        }

        private struct BC1_TempData
        {
            public HDRColour b00;
            public HDRColour b01;
            public HDRColour b02;
            public HDRColour b03;
            public HDRColour b04;
            public HDRColour b05;
            public HDRColour b06;
            public HDRColour b07;
            public HDRColour b08;
            public HDRColour b09;
            public HDRColour b10;
            public HDRColour b11;
            public HDRColour b12;
            public HDRColour b13;
            public HDRColour b14;
            public HDRColour b15;
            public HDRColour Get(int i)
            {
                switch (i)
                {
                    default: return new HDRColour();
                    case 0: return b00;
                    case 1: return b01;
                    case 2: return b02;
                    case 3: return b03;
                    case 4: return b04;
                    case 5: return b05;
                    case 6: return b06;
                    case 7: return b07;
                    case 8: return b08;
                    case 9: return b09;
                    case 10: return b10;
                    case 11: return b11;
                    case 12: return b12;
                    case 13: return b13;
                    case 14: return b14;
                    case 15: return b15;
                }
            }
            public void Set(int i, ref HDRColour v)
            {
                switch (i)
                {
                    case 0: b00 = v; break;
                    case 1: b01 = v; break;
                    case 2: b02 = v; break;
                    case 3: b03 = v; break;
                    case 4: b04 = v; break;
                    case 5: b05 = v; break;
                    case 6: b06 = v; break;
                    case 7: b07 = v; break;
                    case 8: b08 = v; break;
                    case 9: b09 = v; break;
                    case 10: b10 = v; break;
                    case 11: b11 = v; break;
                    case 12: b12 = v; break;
                    case 13: b13 = v; break;
                    case 14: b14 = v; break;
                    case 15: b15 = v; break;
                    default: break;
                }
            }
        }
        private struct BC3_TempData
        {
            public float b00;
            public float b01;
            public float b02;
            public float b03;
            public float b04;
            public float b05;
            public float b06;
            public float b07;
            public float b08;
            public float b09;
            public float b10;
            public float b11;
            public float b12;
            public float b13;
            public float b14;
            public float b15;
            public float Get(int i)
            {
                switch (i)
                {
                    default: return 0;
                    case 0: return b00;
                    case 1: return b01;
                    case 2: return b02;
                    case 3: return b03;
                    case 4: return b04;
                    case 5: return b05;
                    case 6: return b06;
                    case 7: return b07;
                    case 8: return b08;
                    case 9: return b09;
                    case 10: return b10;
                    case 11: return b11;
                    case 12: return b12;
                    case 13: return b13;
                    case 14: return b14;
                    case 15: return b15;
                }
            }
            public void Set(int i, float v)
            {
                switch (i)
                {
                    case 0: b00 = v; break;
                    case 1: b01 = v; break;
                    case 2: b02 = v; break;
                    case 3: b03 = v; break;
                    case 4: b04 = v; break;
                    case 5: b05 = v; break;
                    case 6: b06 = v; break;
                    case 7: b07 = v; break;
                    case 8: b08 = v; break;
                    case 9: b09 = v; break;
                    case 10: b10 = v; break;
                    case 11: b11 = v; break;
                    case 12: b12 = v; break;
                    case 13: b13 = v; break;
                    case 14: b14 = v; break;
                    case 15: b15 = v; break;
                }
            }
        }
        private static HDRColour BC1_Luminance = new HDRColour(0.2125f / 0.7154f, 1.0f, 0.0721f / 0.7154f, 1.0f);// Perceptual weightings for the importance of each channel.
        private static HDRColour BC1_LuminanceInv = new HDRColour(0.7154f / 0.2125f, 1.0f, 0.7154f / 0.0721f, 1.0f);
        private static float BC1_fEpsilon = (0.25f / 64.0f) * (0.25f / 64.0f);
        private static float[] BC1_pC3 = { 2.0f / 2.0f, 1.0f / 2.0f, 0.0f / 2.0f };
        private static float[] BC1_pD3 = { 0.0f / 2.0f, 1.0f / 2.0f, 2.0f / 2.0f };
        private static float[] BC1_pC4 = { 3.0f / 3.0f, 2.0f / 3.0f, 1.0f / 3.0f, 0.0f / 3.0f };
        private static float[] BC1_pD4 = { 0.0f / 3.0f, 1.0f / 3.0f, 2.0f / 3.0f, 3.0f / 3.0f };
        private static float[] BC3_pC6 = { 5.0f / 5.0f, 4.0f / 5.0f, 3.0f / 5.0f, 2.0f / 5.0f, 1.0f / 5.0f, 0.0f / 5.0f };
        private static float[] BC3_pD6 = { 0.0f / 5.0f, 1.0f / 5.0f, 2.0f / 5.0f, 3.0f / 5.0f, 4.0f / 5.0f, 5.0f / 5.0f };
        private static float[] BC3_pC8 = { 7.0f / 7.0f, 6.0f / 7.0f, 5.0f / 7.0f, 4.0f / 7.0f, 3.0f / 7.0f, 2.0f / 7.0f, 1.0f / 7.0f, 0.0f / 7.0f };
        private static float[] BC3_pD8 = { 0.0f / 7.0f, 1.0f / 7.0f, 2.0f / 7.0f, 3.0f / 7.0f, 4.0f / 7.0f, 5.0f / 7.0f, 6.0f / 7.0f, 7.0f / 7.0f };
        private static uint[] BC1_pSteps3 = { 0, 2, 1 };
        private static uint[] BC1_pSteps4 = { 0, 2, 3, 1 };
        private static uint[] BC3_pSteps6 = { 0, 2, 3, 4, 5, 1 };
        private static uint[] BC3_pSteps8 = { 0, 2, 3, 4, 5, 6, 7, 1 };
        private static void BC1_OptimiseRGB(out HDRColour pX, out HDRColour pY, ref BC1_TempData points, uint steps)
        {
            var pC = (steps == 3) ? BC1_pC3 : BC1_pC4;
            var pD = (steps == 3) ? BC1_pD3 : BC1_pD4;
            
            // Find Min and Max points, as starting point
            var X = BC1_Luminance;
            var Y = new HDRColour(0.0f, 0.0f, 0.0f, 1.0f);
            for (var iPoint = 0; iPoint < 16; iPoint++)
            {
                var point = points.Get(iPoint);
                if (point.R < X.R) X.R = point.R;
                if (point.G < X.G) X.G = point.G;
                if (point.B < X.B) X.B = point.B;
                if (point.R > Y.R) Y.R = point.R;
                if (point.G > Y.G) Y.G = point.G;
                if (point.B > Y.B) Y.B = point.B;
            }

            // Diagonal axis
            var AB = new HDRColour(Y.R - X.R, Y.G - X.G, Y.B - X.B, 0.0f);
            var fAB = AB.R * AB.R + AB.G * AB.G + AB.B * AB.B;

            // Single color block.. no need to root-find
            if (fAB < 1.175494351e-38f)
            {
                pX = new HDRColour(X.R, X.G, X.B, 1.0f);
                pY = new HDRColour(Y.R, Y.G, Y.B, 1.0f);
                return;
            }

            // Try all four axis directions, to determine which diagonal best fits data
            var fABInv = 1.0f / fAB;
            var Dir = new HDRColour(AB.R * fABInv, AB.G * fABInv, AB.B * fABInv, 0.0f);
            var Mid = new HDRColour((X.R + Y.R) * 0.5f, (X.G + Y.G) * 0.5f, (X.B + Y.B) * 0.5f, 0.0f);
            var fDir = new HDRColour();
            for (var iPoint = 0; iPoint < 16; iPoint++)
            {
                var point = points.Get(iPoint);
                var p = new HDRColour();
                p.R = (point.R - Mid.R) * Dir.R;
                p.G = (point.G - Mid.G) * Dir.G;
                p.B = (point.B - Mid.B) * Dir.B;
                p.A = 0.0f;
                var f = p.R + p.G + p.B;
                fDir.R += f * f;
                f = p.R + p.G - p.B;
                fDir.G += f * f;
                f = p.R - p.G + p.B;
                fDir.B += f * f;
                f = p.R - p.G - p.B;
                fDir.A += f * f;
            }
            var fDirMax = fDir.R;
            var iDirMax = 0;
            for (var iDir = 1; iDir < 4; iDir++)
            {
                var v = fDir.Get(iDir);
                if (v > fDirMax)
                {
                    fDirMax = v;
                    iDirMax = iDir;
                }
            }
            if ((iDirMax & 2) != 0)
            {
                var f = X.G; X.G = Y.G; Y.G = f;
            }
            if ((iDirMax & 1) != 0)
            {
                var f = X.B; X.B = Y.B; Y.B = f;
            }

            // Two color block.. no need to root-find
            if (fAB < (1.0f / 4096.0f))
            {
                pX = new HDRColour(X.R, X.G, X.B, 1.0f);
                pY = new HDRColour(Y.R, Y.G, Y.B, 1.0f);
                return;
            }


            // Use Newton's Method to find local minima of sum-of-squares error.
            var fSteps = (float)(steps - 1);
            for (var iIteration = 0; iIteration < 8; iIteration++)
            {
                // Calculate new steps
                var pSteps = new BC1_TempData();
                for (var iStep = 0; iStep < steps; iStep++)
                {
                    var pCi = pC[iStep];
                    var pDi = pD[iStep];
                    var c = new HDRColour(X.R * pCi + Y.R * pDi, X.G * pCi + Y.G * pDi, X.B * pCi + Y.B * pDi, 1.0f);
                    pSteps.Set(iStep, ref c);
                }

                // Calculate color direction
                Dir.R = Y.R - X.R;
                Dir.G = Y.G - X.G;
                Dir.B = Y.B - X.B;
                var fLen = (Dir.R * Dir.R + Dir.G * Dir.G + Dir.B * Dir.B);
                if (fLen < (1.0f / 4096.0f)) break;
                var fScale = fSteps / fLen;
                Dir.R *= fScale;
                Dir.G *= fScale;
                Dir.B *= fScale;

                // Evaluate function, and derivatives
                var d2X = 0.0f;
                var d2Y = 0.0f;
                var dX = new HDRColour();
                var dY = new HDRColour();

                for (var iPoint = 0; iPoint < 16; iPoint++)
                {
                    var point = points.Get(iPoint);
                    var fDot = (point.R - X.R) * Dir.R + (point.G - X.G) * Dir.G + (point.B - X.B) * Dir.B;

                    uint iStep;
                    if (fDot <= 0.0f) iStep = 0;
                    else if (fDot >= fSteps) iStep = steps - 1;
                    else iStep = (uint)(fDot + 0.5f);

                    var Step = pSteps.Get((int)iStep); 
                    var Diff = new HDRColour();
                    Diff.R = Step.R - point.R;
                    Diff.G = Step.G - point.G;
                    Diff.B = Step.B - point.B;
                    Diff.A = 0.0f;
                    var fC = pC[iStep] * (1.0f / 8.0f);
                    var fD = pD[iStep] * (1.0f / 8.0f);

                    d2X += fC * pC[iStep];
                    dX.R += fC * Diff.R;
                    dX.G += fC * Diff.G;
                    dX.B += fC * Diff.B;

                    d2Y += fD * pD[iStep];
                    dY.R += fD * Diff.R;
                    dY.G += fD * Diff.G;
                    dY.B += fD * Diff.B;
                }

                // Move endpoints
                if (d2X > 0.0f)
                {
                    var f = -1.0f / d2X;
                    X.R += dX.R * f;
                    X.G += dX.G * f;
                    X.B += dX.B * f;
                }
                if (d2Y > 0.0f)
                {
                    var f = -1.0f / d2Y;
                    Y.R += dY.R * f;
                    Y.G += dY.G * f;
                    Y.B += dY.B * f;
                }

                if ((dX.R * dX.R < BC1_fEpsilon) && 
                    (dX.G * dX.G < BC1_fEpsilon) && 
                    (dX.B * dX.B < BC1_fEpsilon) &&
                    (dY.R * dY.R < BC1_fEpsilon) && 
                    (dY.G * dY.G < BC1_fEpsilon) && 
                    (dY.B * dY.B < BC1_fEpsilon))
                {
                    break;
                }
            }

            pX = new HDRColour(X.R, X.G, X.B, 1.0f);
            pY = new HDRColour(Y.R, Y.G, Y.B, 1.0f);
        }
        private static void BC3_OptimiseAlpha(out float pX, out float pY, ref BC3_TempData points, uint steps)
        {
            var bRange = false;

            var pC = (steps == 6) ? BC3_pC6 : BC3_pC8;
            var pD = (steps == 6) ? BC3_pD6 : BC3_pD8;

            var MAX_VALUE = 1.0f;
            var MIN_VALUE = (bRange) ? -1.0f : 0.0f;

            // Find Min and Max points, as starting point
            var fX = MAX_VALUE;
            var fY = MIN_VALUE;
            if (steps == 8)
            {
                for (var iPoint = 0; iPoint < 16; iPoint++)
                {
                    var point = points.Get(iPoint);
                    if (point < fX) fX = point;
                    if (point > fY) fY = point;
                }
            }
            else
            {
                for (var iPoint = 0; iPoint < 16; iPoint++)
                {
                    var point = points.Get(iPoint);
                    if ((point < fX) && (point > MIN_VALUE)) fX = point;
                    if ((point > fY) && (point < MAX_VALUE)) fY = point;
                }
                if (fX == fY)
                {
                    fY = MAX_VALUE;
                }
            }


            // Use Newton's Method to find local minima of sum-of-squares error.
            var fSteps = (float)(steps - 1);
            for (var iIteration = 0; iIteration < 8; iIteration++)
            {
                if ((fY - fX) < (1.0f / 256.0f)) break;
                var fScale = fSteps / (fY - fX);

                // Calculate new steps
                var pSteps = new BC3_TempData();
                for (var iStep = 0; iStep < steps; iStep++)
                {
                    pSteps.Set(iStep, pC[iStep] * fX + pD[iStep] * fY);
                }
                if (6 == steps)
                {
                    pSteps.Set(6, MIN_VALUE);
                    pSteps.Set(7, MAX_VALUE);
                }

                // Evaluate function, and derivatives
                var dX = 0.0f;
                var dY = 0.0f;
                var d2X = 0.0f;
                var d2Y = 0.0f;
                for (var iPoint = 0; iPoint < 16; iPoint++)
                {
                    var point = points.Get(iPoint);
                    var fDot = (point - fX) * fScale;
                    uint iStep;
                    if (fDot <= 0.0f)
                    {
                        // D3DX10 / D3DX11 didn't take into account the proper minimum value for the bRange (BC4S/BC5S) case
                        iStep = ((steps == 6) && (point <= (fX + MIN_VALUE) * 0.5f)) ? 6u : 0u;
                    }
                    else if (fDot >= fSteps)
                    {
                        iStep = ((steps == 6) && (point >= (fY + MAX_VALUE) * 0.5f)) ? 7u : (steps - 1);
                    }
                    else
                    {
                        iStep = (uint)(fDot + 0.5f);
                    }
                    if (iStep < steps)
                    {
                        // D3DX had this computation backwards (point - pSteps[iStep])
                        // this fix improves RMS of the alpha component
                        var fDiff = pSteps.Get((int)iStep) - point;
                        dX += pC[iStep] * fDiff;
                        d2X += pC[iStep] * pC[iStep];
                        dY += pD[iStep] * fDiff;
                        d2Y += pD[iStep] * pD[iStep];
                    }
                }

                // Move endpoints
                if (d2X > 0.0f) fX -= dX / d2X;
                if (d2Y > 0.0f) fY -= dY / d2Y;
                if (fX > fY)
                {
                    var f = fX; fX = fY; fY = f;
                }

                if ((dX * dX < (1.0f / 64.0f)) && (dY * dY < (1.0f / 64.0f))) break;
            }

            pX = (fX < MIN_VALUE) ? MIN_VALUE : (fX > MAX_VALUE) ? MAX_VALUE : fX;
            pY = (fY < MIN_VALUE) ? MIN_VALUE : (fY > MAX_VALUE) ? MAX_VALUE : fY;
        }
        private static ushort BC1_Encode565(ref HDRColour c)
        {
            var Color = new HDRColour();
            Color.R = (c.R < 0.0f) ? 0.0f : (c.R > 1.0f) ? 1.0f : c.R;
            Color.G = (c.G < 0.0f) ? 0.0f : (c.G > 1.0f) ? 1.0f : c.G;
            Color.B = (c.B < 0.0f) ? 0.0f : (c.B > 1.0f) ? 1.0f : c.B;
            Color.A = c.A;
            var w = (ushort)(
                  ((int)(Color.R * 31.0f + 0.5f) << 11)
                | ((int)(Color.G * 63.0f + 0.5f) << 5)
                | ((int)(Color.B * 31.0f + 0.5f) << 0));

            return w;
        }
        private static void BC1_Decode565(ref HDRColour r, ushort c)
        {
            r.R = (float)((c >> 11) & 31) * (1.0f / 31.0f);
            r.G = (float)((c >> 5) & 63) * (1.0f / 63.0f);
            r.B = (float)((c >> 0) & 31) * (1.0f / 31.0f);
            r.A = 1.0f;
        }
        private static void BC1_HDRLerp(ref BC1_TempData step, int iOut, int ipC1, int ipC2, float s)
        {
            var pC1 = step.Get(ipC1);
            var pC2 = step.Get(ipC2);
            var pOut = new HDRColour();
            pOut.R = pC1.R + s * (pC2.R - pC1.R);
            pOut.G = pC1.G + s * (pC2.G - pC1.G);
            pOut.B = pC1.B + s * (pC2.B - pC1.B);
            pOut.A = pC1.A + s * (pC2.A - pC1.A);
            step.Set(iOut, ref pOut);
        }


        private static BC3Block CompressBC3Block(HDRColour[] src)
        {
            var bc3 = new BC3Block();

            // RGB part
            bc3.BC1 = CompressBC1Block(src, false, 0.0f);

            // Alpha part

            // Quantize block to A8, using Floyd Stienberg error diffusion.  This
            // increases the chance that colors will map directly to the quantized
            // axis endpoints.
            var fAlpha = new BC3_TempData();
            float fMinAlpha = src[0].A;
            float fMaxAlpha = src[0].A;
            for (var i = 0; i < 16; i++)
            {
                float fAlph = src[i].A;
                var fAlphai = (float)((int)(fAlph * 255.0f + 0.5f)) * (1.0f / 255.0f);
                fAlpha.Set(i, fAlphai);
                if (fAlphai < fMinAlpha) fMinAlpha = fAlphai;
                else if (fAlphai > fMaxAlpha) fMaxAlpha = fAlphai;
            }
            if (fMinAlpha == 1.0f)
            {
                bc3.Alpha0 = 0xFF;
                bc3.Alpha1 = 0xFF;
                return bc3;
            }

            // Optimize and Quantize Min and Max values
            var uSteps = ((0.0f == fMinAlpha) || (1.0f == fMaxAlpha)) ? 6u : 8u;
            BC3_OptimiseAlpha(out var fAlphaA, out var fAlphaB, ref fAlpha, uSteps);
            var bAlphaA = (byte)((int)(fAlphaA * 255.0f + 0.5f));
            var bAlphaB = (byte)((int)(fAlphaB * 255.0f + 0.5f));
            fAlphaA = (float)(bAlphaA) * (1.0f / 255.0f);
            fAlphaB = (float)(bAlphaB) * (1.0f / 255.0f);


            // Setup block
            if ((uSteps == 8) && (bAlphaA == bAlphaB))
            {
                bc3.Alpha0 = bAlphaA;
                bc3.Alpha1 = bAlphaB;
                return bc3;
            }

            uint[] pSteps;
            var fStep = new BC3_TempData();

            if (6 == uSteps)
            {
                bc3.Alpha0 = bAlphaA;
                bc3.Alpha1 = bAlphaB;
                fStep.Set(0, fAlphaA);
                fStep.Set(1, fAlphaB);
                for (var i = 1; i < 5; i++)
                {
                    fStep.Set(i + 1, ((fAlphaA * (5u - i)) + (fAlphaB * (i))) * (1.0f / 5.0f));
                }
                fStep.Set(6, 0.0f);
                fStep.Set(7, 1.0f);
                pSteps = BC3_pSteps6;
            }
            else
            {
                bc3.Alpha0 = bAlphaB;
                bc3.Alpha1 = bAlphaA;
                fStep.Set(0, fAlphaB);
                fStep.Set(1, fAlphaA);
                for (var i = 1; i < 7; i++)
                {
                    fStep.Set(i + 1, ((fAlphaB * (7u - i)) + (fAlphaA * (i))) * (1.0f / 7.0f));
                }
                pSteps = BC3_pSteps8;
            }

            // Encode alpha bitmap
            var fSteps = (float)(uSteps - 1);
            var fStep0 = fStep.Get(0);
            var fStep1 = fStep.Get(1);
            var fScale = (fStep0 != fStep1) ? (fSteps / (fStep1 - fStep0)) : 0.0f;

            for (var iSet = 0; iSet < 2; iSet++)
            {
                var dw = 0u;
                var iMin = iSet * 8;
                var iLim = iMin + 8;
                for (var i = iMin; i < iLim; i++)
                {
                    var fAlph = src[i].A;
                    var fDot = (fAlph - fStep0) * fScale;
                    uint iStep;
                    if (fDot <= 0.0f)
                    {
                        iStep = ((uSteps == 6) && (fAlph <= fStep0 * 0.5f)) ? 6u : 0u;
                    }
                    else if (fDot >= fSteps)
                    {
                        iStep = ((uSteps == 6) && (fAlph >= (fStep1 + 1.0f) * 0.5f)) ? 7u : 1u;
                    }
                    else
                    {
                        iStep = pSteps[(uint)(fDot + 0.5f)];
                    }
                    dw = (iStep << 21) | (dw >> 3);
                }

                var is3 = iSet * 3;
                bc3.SetBitmap(0 + is3, (byte)((dw) & 0xFF));
                bc3.SetBitmap(1 + is3, (byte)((dw >> 8) & 0xFF));
                bc3.SetBitmap(2 + is3, (byte)((dw >> 16) & 0xFF));
            }

            return bc3;
        }


        public static void ConvertRGBA8ToBC1(Texture tex)
        {
            if (tex == null) return;
            if (tex.Format != TextureFormat.A8B8G8R8) throw new Exception("Only RGBA8 format supported for BC1 conversion!");

            var alphaenable = true;
            var alphathresh = 0.0f;
            var data = tex.Data;
            int mips = tex.MipLevels;
            int width = tex.Width;
            int height = tex.Height;
            int stride = 0;
            int srcoff = 0;
            int dstoff = 0;
            var dstmips = new List<byte[]>();
            var block = new HDRColour[16];
            for (int m = 0; m < mips; m++)
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;
                int blockCount = blockCountX * blockCountY;
                int dstSize = blockCount * 8;
                var dst = new byte[dstSize];

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        GetHDRBlockFromRGBA8(block, data, srcoff, x, y, width, height);
                        var bc1 = CompressBC1Block(block, alphaenable, alphathresh);
                        var dsto = (x + (y * blockCountX)) * 8;
                        BufferUtil.WriteStruct(dst, dsto, ref bc1);
                    }
                }

                if (m == 0)
                {
                    stride = dstSize / height;
                }

                srcoff += width * height * 4;
                dstoff += dstSize;
                dstmips.Add(dst);
                width /= 2;
                height /= 2;
                if (width < 4) break;
                if (height < 4) break;
            }

            data = ConcatenateMips(dstmips);

            tex.Format = TextureFormat.BC1;
            tex.MipLevels = (byte)dstmips.Count;
            tex.Stride = (ushort)stride;
            tex.Data = data;
        }
        public static void ConvertRGBA8ToBC3(Texture tex)
        {
            if (tex == null) return;
            if (tex.Format != TextureFormat.A8B8G8R8) throw new Exception("Only RGBA8 format supported for BC3 conversion!");

            var data = tex.Data;
            int mips = tex.MipLevels;
            int width = tex.Width;
            int height = tex.Height;
            int stride = 0;
            int srcoff = 0;
            int dstoff = 0;
            var dstmips = new List<byte[]>();
            var block = new HDRColour[16];
            for (int m = 0; m < mips; m++)
            {
                int blockCountX = (width + 3) / 4;
                int blockCountY = (height + 3) / 4;
                int blockCount = blockCountX * blockCountY;
                int dstSize = blockCount * 16;
                var dst = new byte[dstSize];

                for (int y = 0; y < blockCountY; y++)
                {
                    for (int x = 0; x < blockCountX; x++)
                    {
                        GetHDRBlockFromRGBA8(block, data, srcoff, x, y, width, height);
                        var bc3 = CompressBC3Block(block);
                        var dsto = (x + (y * blockCountX)) * 16;
                        BufferUtil.WriteStruct(dst, dsto, ref bc3);
                    }
                }

                if (m == 0)
                {
                    stride = dstSize / height;
                }

                srcoff += width * height * 4;
                dstoff += dstSize;
                dstmips.Add(dst);
                width /= 2;
                height /= 2;
                if (width < 4) break;
                if (height < 4) break;
            }

            data = ConcatenateMips(dstmips);

            tex.Format = TextureFormat.BC3;
            tex.MipLevels = (byte)dstmips.Count;
            tex.Stride = (ushort)stride;
            tex.Data = data;
        }


        private static void GetHDRBlockFromRGBA8(HDRColour[] block, byte[] data, int offset, int x, int y, int width, int height)
        {
            for (int p = 0; p < 16; p++)
            {
                var px = (x * 4) + (p % 4);
                var py = (y * 4) + (p / 4);
                if (px >= width) px = width - 1;
                if (py >= height) py = height - 1;
                var o = (px + (py * width)) * 4;
                var c = BufferUtil.ReadStruct<LDRColour>(data, offset + o);
                block[p] = new HDRColour(ref c);
            }
        }

        private static byte[] ConcatenateMips(List<byte[]> mips)
        {
            var length = 0;
            foreach (var mip in mips)
            {
                length += mip.Length;
            }
            var data = new byte[length];
            var doff = 0;
            foreach (var mip in mips)
            {
                Buffer.BlockCopy(mip, 0, data, doff, mip.Length);
                doff += mip.Length;
            }
            return data;
        }


        private struct LDRColour
        {
            public byte R;
            public byte G;
            public byte B;
            public byte A;
            public LDRColour(byte r, byte g, byte b, byte a)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }
            public byte Get(int ch)
            {
                switch (ch)
                {
                    case 0: return R;
                    case 1: return G;
                    case 2: return B;
                    case 3: return A;
                    default: return 0;
                }
            }
            public void Set(int ch, byte v)
            {
                switch (ch)
                {
                    case 0: R = v; break;
                    case 1: G = v; break;
                    case 2: B = v; break;
                    case 3: A = v; break;
                }
            }
        }
        private struct HDRColour
        {
            public float R;
            public float G;
            public float B;
            public float A;

            public HDRColour(float r, float g, float b, float a)
            {
                R = r;
                G = g;
                B = b;
                A = a;
            }
            public HDRColour(ref LDRColour c)
            {
                R = c.R / 255.0f;
                G = c.G / 255.0f;
                B = c.B / 255.0f;
                A = c.A / 255.0f;
            }
            public float Get(int ch)
            {
                switch (ch)
                {
                    case 0: return R;
                    case 1: return G;
                    case 2: return B;
                    case 3: return A;
                    default: return 0;
                }
            }
            public void Set(int ch, float v)
            {
                switch (ch)
                {
                    case 0: R = v; break;
                    case 1: G = v; break;
                    case 2: B = v; break;
                    case 3: A = v; break;
                    default: break;
                }
            }
        }
        private struct BC1Block
        {
            public ushort RGB0;
            public ushort RGB1;
            public uint Bitmap;

            public BC1Block(ushort rgb0, ushort rgb1, uint bitmap)
            {
                RGB0 = rgb0;
                RGB1 = rgb1;
                Bitmap = bitmap;
            }
        }
        private struct BC3Block
        {
            public byte Alpha0; // alpha values
            public byte Alpha1;
            public byte Bitmap0; // 3bpp alpha bitmap
            public byte Bitmap1;
            public byte Bitmap2;
            public byte Bitmap3;
            public byte Bitmap4;
            public byte Bitmap5;
            public BC1Block BC1; // BC1 rgb data

            public void SetBitmap(int i, byte b)
            {
                switch (i)
                {
                    case 0: Bitmap0 = b; break;
                    case 1: Bitmap1 = b; break;
                    case 2: Bitmap2 = b; break;
                    case 3: Bitmap3 = b; break;
                    case 4: Bitmap4 = b; break;
                    case 5: Bitmap5 = b; break;
                    default: break;
                }
            }
        }

    }
}
