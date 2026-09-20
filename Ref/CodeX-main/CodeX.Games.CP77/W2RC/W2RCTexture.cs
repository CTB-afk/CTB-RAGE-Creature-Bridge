using System;
using System.Collections.Generic;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;

namespace CodeX.Games.CP77.W2RC
{
    public class W2RCTexture : Texture
    {
        public W2RCFile File { get; set; }
        public DataBag2 CTexture { get; set; }

        public W2RCTexture(DataBag2 ctex, W2RCFile file)
        {
            File = file;
            CTexture = ctex;
            if (ctex == null) return;

            var texclass = ctex.Class?.Name;
            switch (texclass)
            {
                case 0x8974C44B://"CBitmapTexture"
                case 0xDDEDA530://"CTextureArray"
                case 0x78EFF36B://"CCubeTexture"
                case 0x7B5D1E25://"CReflectionProbeDataResource"
                    InitDefault();
                    break;
                case 0x9A284F92: //"Multilayer_Mask"
                    InitMultilayerMask();
                    break;
                default:
                    break;
            }
        }

        private void InitDefault()
        {
            var ctex = CTexture;

            var width = ctex.GetUInt32(0x96BEECA0); //"width"
            var height = ctex.GetUInt32(0x52FDF336); //"height"

            var setup = ctex.GetBag(0xE04A5EB9); //"setup"
            //if (setup == null) return;

            var group = setup?.GetString(0xCA2065A9); //"group"
            var rawFormat = setup?.GetString(0xFCAB987E); //"rawFormat"
            var compression = setup?.GetString(0x397A5A8); //"compression"
            var isStreamable = setup?.GetBoolean(0x7E64A74A) ?? false; //"isStreamable"
            var hasMipchain = setup?.GetBoolean(0x8F874983) ?? false; //"hasMipchain"
            var isGamma = setup?.GetBoolean(0x58DF2647) ?? false; //"isGamma"
            var platformMipBiasPC = setup?.GetUInt8(0x6713E55F) ?? 0; // "platformMipBiasPC"
            var platformMipBiasConsole = setup?.GetUInt8(0xF6D6FE32) ?? 0; // "platformMipBiasConsole"
            var allowTextureDowngrade = setup?.GetBoolean(0xDDBFF381) ?? false; //"allowTextureDowngrade"

            var renderTextureResource = ctex.GetBag(0x6EC30190); //"renderTextureResource"
            if (renderTextureResource == null)
            {
                renderTextureResource = ctex.GetBag(0xBDB1AF4E); //"textureData" - used by CReflectionProbeDataResource
                rawFormat = "TRF_TrueColor"; //setup is null for CReflectionProbeDataResource, but it seems to just be R8G8B8A8 (but maybe SRGB?)
            }
            if (renderTextureResource == null) return;

            var renderResourceBlobPC = renderTextureResource.GetBag(0xC1DC7BD5); //"renderResourceBlobPC"
            if (renderResourceBlobPC == null) return;

            var textureData = renderResourceBlobPC.GetBag(0xBDB1AF4E); //"textureData"
            if (textureData == null) return;

            var header = renderResourceBlobPC.GetBag(0xC52E37FF); //"header"
            if (header == null) return;//there really should always be a header..

            var version = header.GetUInt32(0x68C27E33); //"version"
            var flags = header.GetUInt32(0x67D26872); //"flags"

            var sizeInfo = header.GetBag(0x5DE62DA2); //"sizeInfo"
            if (sizeInfo == null) return;

            var width2 = sizeInfo.GetUInt16(0x96BEECA0); //"width"
            var height2 = sizeInfo.GetUInt16(0x52FDF336); //"height"
            var depth2 = sizeInfo.GetUInt16(0xBCA972D6); //"depth"

            var textureInfo = header.GetBag(0x3D869CD9); //"textureInfo"
            if (textureInfo == null) return;

            var type = textureInfo.GetString(0x3165B05D); //"type"
            var textureDataSize = textureInfo.GetUInt32(0xDF5B77EA); //"textureDataSize"
            var sliceSize = textureInfo.GetUInt32(0x35A43DA4); //"sliceSize"
            var dataAlignment = textureInfo.GetUInt32(0xA9E63E7C); //"dataAlignment"
            var sliceCount = textureInfo.GetUInt16(0xAB017B97); //"sliceCount"
            var mipCount = textureInfo.GetUInt8(0xE640D368); //"mipCount"

            var mipMapInfo = header.GetArray<DataBag2>(0xD037D63F);//"mipMapInfo"
            if (mipMapInfo == null) return;


            foreach (var mipInfo in mipMapInfo)
            {
                var layout = mipInfo.GetBag(0x2F19C989); //"layout"
                var placement = mipInfo.GetBag(0xF8F05402); //"placement"

                var rowPitch = layout?.GetUInt32(0x71F3E362) ?? 0; //"rowPitch"
                var slicePitch = layout?.GetUInt32(0x5D14E426) ?? 0; //"slicePitch"
                var offset = placement?.GetUInt32(0xA13C79EF) ?? 0; //"offset"
                var size = placement?.GetUInt32(0xC052DEA7) ?? 0; //"size"

            }


            Sampler = TextureSampler.AnisotropicWrap;
            Format = GetEngineFormat(compression, rawFormat, group, isGamma);
            Width = width2;
            Height = height2;
            Depth = sliceCount; //(depth2 == 0) ? (ushort)1 : depth2;
            Stride = (ushort)(sliceSize / height2);
            MipLevels = mipCount;

            var data = new byte[textureDataSize];
            var srcOff = textureData.Offset;
            Buffer.BlockCopy(textureData.Data, srcOff, data, 0, (int)textureDataSize);
            Data = data;

        }

        private void InitMultilayerMask()
        {
            var ctex = CTexture;

            var renderResourceBlob = ctex.GetBag(0xEB821FEF); //"renderResourceBlob"
            if (renderResourceBlob == null) return;

            var renderResourceBlobPC = renderResourceBlob.GetBag(0xC1DC7BD5); //"renderResourceBlobPC"
            if (renderResourceBlobPC == null) return;

            var header = renderResourceBlobPC.GetBag(0xC52E37FF); //"header"
            if (header == null) return;//there really should always be a header..

            var atlasData = renderResourceBlobPC.GetBag(0x100C51C0); //"atlasData"
            if (atlasData == null) return;

            var tilesData = renderResourceBlobPC.GetBag(0xBC9157AF); //"tilesData"
            if (tilesData == null) return;

            var atlasWidth = header.GetUInt32(0xC4E1D2D7); //"atlasWidth"
            var atlasHeight = header.GetUInt32(0x9B0FFAE2); //"atlasHeight"
            var numLayers = header.GetUInt32(0xFA1473E3); //"numLayers"
            var maskWidth = header.GetUInt32(0x99A9BDED); //"maskWidth"
            var maskHeight = header.GetUInt32(0xC1F36570); //"maskHeight"
            var maskWidthLow = header.GetUInt32(0xCEF9C466); //"maskWidthLow"
            var maskHeightLow = header.GetUInt32(0x20DBF667); //"maskHeightLow"
            var maskTileSize = header.GetUInt32(0xB0D09739); //"maskTileSize"


            Sampler = TextureSampler.LinearWrap;
            Format = TextureFormat.BC4;
            Width = (ushort)atlasWidth;
            Height = (ushort)atlasHeight;
            Depth = 1;
            //Stride = (ushort)(sliceSize / height);
            MipLevels = 1;

            Data = atlasData.GetEmbeddedArray<byte>(0x5EB5E655);//"data"

        }



        private TextureFormat GetEngineFormat(string compression, string rawFormat, string group, bool isGamma)
        {
            switch (compression)
            {
                case "TCM_DXTNoAlpha": return isGamma ? TextureFormat.BC1SRGB : TextureFormat.BC1;
                case "TCM_DXTAlpha": return isGamma ? TextureFormat.BC3SRGB : TextureFormat.BC3;
                case "TCM_DXTAlphaLinear": return isGamma ? TextureFormat.BC3SRGB : TextureFormat.BC3;//is this correct? shouldn't it be linear only?
                case "TCM_RGBE": return TextureFormat.R32G32B32A32F;
                case "TCM_Normalmap": return TextureFormat.BC5;
                case "TCM_Normals_DEPRECATED": return TextureFormat.BC1;
                case "TCM_NormalsHigh_DEPRECATED": return TextureFormat.BC3;
                case "TCM_NormalsGloss_DEPRECATED": return TextureFormat.BC3;
                case "TCM_QualityR": return TextureFormat.BC4;
                case "TCM_QualityRG": return TextureFormat.BC5;
                case "TCM_QualityColor": return isGamma ? TextureFormat.BC7SRGB : TextureFormat.BC7;
                case "TCM_HalfHDR_Unsigned": return TextureFormat.BC6H;
                case "TCM_HalfHDR_Signed": return TextureFormat.BC6H;
            }
            switch (rawFormat)
            {
                case "TRF_TrueColor": return isGamma ? TextureFormat.A8B8G8R8SRGB : TextureFormat.A8B8G8R8;
                case "TRF_Grayscale": return TextureFormat.L8;
                case "TRF_Grayscale_Font": return TextureFormat.A8;
                case "TRF_HDRFloat": return TextureFormat.R32G32B32A32F;
                case "TRF_HDRHalf": return TextureFormat.R16G16B16A16F;
                case "TRF_DeepColor": return TextureFormat.R16G16B16A16U;
                case "TRF_HDRFloatGrayscale": return TextureFormat.R32F;
                case "TRF_R8G8": return TextureFormat.R8G8U;
                case "TRF_R32UI": return TextureFormat.R32UI;
            }
            switch (group)
            {
                case "TEXG_Generic_UI": return TextureFormat.A8R8G8B8;
                case "TEXG_Generic_LUT": return TextureFormat.A8B8G8R8;
                case "TEXG_Generic_Font": return TextureFormat.A8;
                case "TEXG_Generic_Data": return TextureFormat.A8B8G8R8;
                case "TEXG_Generic_Normal": return TextureFormat.A8B8G8R8;
                case "TEXG_Generic_Grayscale": return TextureFormat.A8B8G8R8;
                case "TEXG_Multilayer_Color": return TextureFormat.A8B8G8R8;
                case "TEXG_Multilayer_Normal": return TextureFormat.A8B8G8R8;
                case "TEXG_Multilayer_Grayscale": return TextureFormat.L8;
                case "TEXG_Multilayer_Microblend": return TextureFormat.A8R8G8B8;
                case null: return TextureFormat.A8R8G8B8;//what now?
                default:
                    break;
            }

            return TextureFormat.A8R8G8B8;
        }

    }

    public class W2RCTexturePack : TexturePack
    {

        public static W2RCTexturePack Get(W2RCFile file)
        {
            if (file == null) return null;
            if (file.Exports == null) return null;
            var hastex = false;
            for (int i = 0; i < file.Exports.Length; i++)
            {
                var export = file.Exports[i];
                if (IsTexture(export) == false) continue;
                hastex = true;
                break;
            }
            if (hastex == false) return null;

            var pack = new W2RCTexturePack();
            for (int i = 0; i < file.Exports.Length; i++)
            {
                var export = file.Exports[i];
                if (IsTexture(export) == false) continue;

                var tex = new W2RCTexture(export, file);
                var name = file.FileInfo?.Name;
                tex.Name = name;
                if (file.Embeds != null)
                {
                    if (file.Embeds.Count > 20)
                    { }
                    foreach (var kvp in file.Embeds)//this really isn't good for the performance. should build a dictionary instead!
                    {
                        if (kvp.Value == export)
                        {
                            tex.Name = System.IO.Path.GetFileName(kvp.Key);
                            name = kvp.Key;
                            break;
                        }
                    }
                }
                if (pack.Textures == null)
                {
                    pack.Textures = new Dictionary<string, Texture>();
                }
                if (pack.Textures.ContainsKey(name))
                {
                    name = name + i.ToString();
                }
                pack.Textures[name] = tex;
                tex.Pack = pack;
            }

            pack.FileInfo = file.FileInfo;

            return pack;
        }

        private static bool IsTexture(DataBag2 bag)
        {
            if (bag == null) return false;
            if (bag.Class == null) return false;
            switch (bag.Class.Name)
            {
                case 0x8974C44B: //"CBitmapTexture"
                case 0xDDEDA530: //"CTextureArray"
                case 0x78EFF36B: //"CCubeTexture"
                case 0x7B5D1E25: //"CReflectionProbeDataResource"
                case 0x9A284F92: //"Multilayer_Mask"
                    return true;
            }
            return false;
        }


    }

}
