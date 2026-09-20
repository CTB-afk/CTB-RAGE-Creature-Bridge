using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.RDR2.RSC8
{
    public class Rsc8TextureDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong Unknown_10h { get; set; } //0
        public ulong Unknown_18h { get; set; } = 1;
        public Rsc8Arr<JenkHash> Hashes { get; set; }
        public Rsc8PtrArr<Rsc8Texture> Textures { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Textures = reader.ReadPtrArr<Rsc8Texture>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Textures);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc8Texture>("Textures"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 1);
            writer.WriteNodeArray("Textures", Textures.Items);
        }

        public void Build(IEnumerable<Rsc8Texture> textures)
        {
            var list = new List<Tuple<JenkHash, Rsc8Texture>>();
            foreach (var tex in textures)
            {
                list.Add(new Tuple<JenkHash, Rsc8Texture>(JenkHash.GenHash(tex.Name), tex));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var texarr = new Rsc8Texture[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                texarr[i] = item.Item2;
            }

            Hashes = new Rsc8Arr<JenkHash>(hasharr);
            Textures = new Rsc8PtrArr<Rsc8Texture>(texarr);
        }

    }

    public class Rsc8TextureBase : Texture, Rsc8Block
    {
        public virtual ulong BlockLength => 80;
        public ulong FilePosition { get; set; }
        public virtual bool IsPhysical => false;
        public ulong VFT { get; set; } = 0x00000001409100b0;
        public uint BlockCount { get; set; }
        public uint BlockStride { get; set; }
        public uint Flags { get; set; }
        public uint Unknown_14h { get; set; }
        //public ushort Width { get; set; } //inherited from Texture
        //public ushort Height { get; set; } //inherited from Texture
        //public ushort Depth { get; set; } //inherited from Texture
        public Rsc8TextureDimension Dimension { get; set; }
        public Rsc8TextureFormat FileFormat { get; set; }
        public Rsc8TextureTileMode TileMode { get; set; }
        public byte AntiAliasType { get; set; } //up to 16
        //public byte MipLevels { get; set; } //inherited from Texture
        public byte Unknown_23h { get; set; }
        public byte Unknown_24h { get; set; }
        public byte Unknown_25h { get; set; }
        public ushort UsageCount { get; set; } = 1;
        public Rsc8Str NameRef { get; set; }
        public Rsc8Ptr<Rsc8ShaderResourceView> SRVRef { get; set; }
        public Rsc8RawArr<byte> DataRef { get; set; }
        public uint Unknown_40h { get; set; }
        public uint Unknown_44h { get; set; }
        public ulong Unknown_48h { get; set; }

        private void TestBaseUnknowns()
        {

            //var bc = GetBlockCount(FileFormat, Width, Height, Depth, MipLevels, Flags, BlockCount);
            //var bs = GetBlockStride(FileFormat);
            //if (bs != BlockStride)
            //{ }

            switch (Flags)
            {
                case 0x18008002:
                case 0x18408002:
                case 0x18228002://this seems to add 0x2000 to BlockCount
                case 0x10000000://in shader parameter
                    break;
                default:
                    break;
            }
            if (Unknown_14h != 0)
            { }
            switch (Dimension)
            {
                case Rsc8TextureDimension.Texture2D:
                case Rsc8TextureDimension.TextureCube:
                case Rsc8TextureDimension.Texture3D:
                    break;
                default:
                    break;
            }
            switch (TileMode)
            {
                case Rsc8TextureTileMode.Standard:
                case Rsc8TextureTileMode.Auto:
                    break;
                default:
                    break;
            }
            if (AntiAliasType != 0)
            { }
            if (Unknown_23h != 0)
            { }
            if (Unknown_24h != 0)
            { }
            if (Unknown_25h != 0)
            { }
            if (UsageCount != 1)
            { }
            if (Unknown_40h != 0)
            { }
            switch (Unknown_44h)
            {
                case 0:
                case 0x01000000://eg. fountain_pool_no_flow
                    break;
                default:
                    break;
            }
            if (Unknown_48h != 0)
            { }
        }

        public virtual void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockCount = reader.ReadUInt32();
            BlockStride = reader.ReadUInt32();
            Flags = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Width = reader.ReadUInt16();                    // rage::sga::ImageParams 24
            Height = reader.ReadUInt16();
            Depth = reader.ReadUInt16();
            Dimension = (Rsc8TextureDimension)reader.ReadByte();
            FileFormat = (Rsc8TextureFormat)reader.ReadByte();
            TileMode = (Rsc8TextureTileMode)reader.ReadByte();
            AntiAliasType = reader.ReadByte();
            MipLevels = reader.ReadByte();
            Unknown_23h = reader.ReadByte();
            Unknown_24h = reader.ReadByte();
            Unknown_25h = reader.ReadByte();
            UsageCount = reader.ReadUInt16();
            NameRef = reader.ReadStr();
            SRVRef = reader.ReadPtr<Rsc8ShaderResourceView>();
            DataRef = reader.ReadRawArrPtr<byte>();
            Unknown_40h = reader.ReadUInt32();
            Unknown_44h = reader.ReadUInt32();
            Unknown_48h = reader.ReadUInt64();

            Format = ConvertToEngineFormat(FileFormat);
            Stride = CalculateStride();
            Name = NameRef.Value;
            DataRef = reader.ReadRawArrItems(DataRef, (uint)CalcDataSize());
            Data = DataRef.Items;

            JenkIndex.Ensure(Name, "RDR2");

            //TODO: make correct sampler
            Sampler = TextureSampler.AnisotropicWrap;

#if DEBUG
            TestBaseUnknowns();
#endif
        }
        public virtual void Write(Rsc8DataWriter writer)
        {
            var data = Data;
            var targetSize = BlockCount * (BlockStride & 0xFFF);
            if ((data != null) && (data.Length < targetSize))
            {
                data = new byte[targetSize];//pad the written data out to this size.. game needs it!
                Buffer.BlockCopy(Data, 0, data, 0, Data.Length);
            }
            NameRef = new Rsc8Str(Name);
            DataRef = new Rsc8RawArr<byte>(data);
            writer.WriteUInt64(VFT);
            writer.WriteUInt32(BlockCount);
            writer.WriteUInt32(BlockStride);
            writer.WriteUInt32(Flags);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt16(Width);                    // rage::sga::ImageParams 24
            writer.WriteUInt16(Height);
            writer.WriteUInt16(Depth);
            writer.WriteByte((byte)Dimension);
            writer.WriteByte((byte)FileFormat);
            writer.WriteByte((byte)TileMode);
            writer.WriteByte(AntiAliasType);
            writer.WriteByte(MipLevels);
            writer.WriteByte(Unknown_23h);
            writer.WriteByte(Unknown_24h);
            writer.WriteByte(Unknown_25h);
            writer.WriteUInt16(UsageCount);
            writer.WriteStr(NameRef);
            writer.WritePtrEmbed(SRVRef.Item, this, 0x68);
            writer.WriteRawArrPtr(DataRef);
            writer.WriteUInt32(Unknown_40h);
            writer.WriteUInt32(Unknown_44h);
            writer.WriteUInt64(Unknown_48h);
            if (DataRef.Items != null)
            {
                writer.PhysicalBlocks.Add(DataRef.Items);
            }
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Dimension = reader.ReadEnum("Dimension", Rsc8TextureDimension.Texture2D);
            TileMode = reader.ReadEnum("TileMode", Rsc8TextureTileMode.Standard);
            Flags = reader.ReadUInt32("Flags", 0x10000000u);
            Unknown_44h = reader.ReadUInt32("Unknown44");

            FileFormat = ConvertToRsc8Format(Format);
            BlockCount = GetBlockCount(FileFormat, Width, Height, Depth, MipLevels, Flags, BlockCount);
            BlockStride = GetBlockStride(FileFormat);
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (Dimension != Rsc8TextureDimension.Texture2D) writer.WriteEnum("Dimension", Dimension);
            if (TileMode != Rsc8TextureTileMode.Standard) writer.WriteEnum("TileMode", TileMode);
            if (Flags != 0x10000000u) writer.WriteUInt32("Flags", Flags);
            if (Unknown_44h != 0) writer.WriteUInt32("Unknown44", Unknown_44h);
        }

        public int CalcDataSize()
        {
            //this should probably be moved to the base class!
            var dxgifmt = DDSIO.GetDXGIFormat(Format);
            int div = 1;
            int len = 0;
            for (int i = 0; i < MipLevels; i++)
            {
                var width = Width / div;
                var height = Height / div;
                DDSIO.DXTex.ComputePitch(dxgifmt, width, height, out var rowPitch, out var slicePitch, 0);
                len += slicePitch;
                div *= 2;
            }
            return len * Depth;
        }
        public ushort CalculateStride()
        {
            //this should probably be moved to the base class!
            var dxgifmt = DDSIO.GetDXGIFormat(Format);
            DDSIO.DXTex.ComputePitch(dxgifmt, Width, Height, out var rowPitch, out var slicePitch, 0);
            return (ushort)rowPitch;
        }
        public static TextureFormat ConvertToEngineFormat(Rsc8TextureFormat f)
        {
            switch (f)
            {
                default: return TextureFormat.BC1;
                case Rsc8TextureFormat.UNKNOWN: return TextureFormat.BC1;
                case Rsc8TextureFormat.BC1_UNORM: return TextureFormat.BC1;
                case Rsc8TextureFormat.BC2_UNORM: return TextureFormat.BC2;
                case Rsc8TextureFormat.BC3_UNORM: return TextureFormat.BC3;
                case Rsc8TextureFormat.BC4_UNORM: return TextureFormat.BC4;
                case Rsc8TextureFormat.BC5_UNORM: return TextureFormat.BC5;
                case Rsc8TextureFormat.BC6H_UF16: return TextureFormat.BC6H;
                case Rsc8TextureFormat.BC7_UNORM: return TextureFormat.BC7;
                case Rsc8TextureFormat.BC1_UNORM_SRGB: return TextureFormat.BC1SRGB;
                case Rsc8TextureFormat.BC2_UNORM_SRGB: return TextureFormat.BC2SRGB;
                case Rsc8TextureFormat.BC3_UNORM_SRGB: return TextureFormat.BC3SRGB;
                case Rsc8TextureFormat.BC7_UNORM_SRGB: return TextureFormat.BC7SRGB;
                case Rsc8TextureFormat.R8G8B8A8_UNORM: return TextureFormat.A8B8G8R8;
                case Rsc8TextureFormat.B8G8R8A8_UNORM: return TextureFormat.A8R8G8B8;
                case Rsc8TextureFormat.R8G8B8A8_UNORM_SRGB: return TextureFormat.A8B8G8R8SRGB;
                case Rsc8TextureFormat.B8G8R8A8_UNORM_SRGB: return TextureFormat.A8R8G8B8SRGB;
                case Rsc8TextureFormat.B5G5R5A1_UNORM: return TextureFormat.A1R5G5B5;
                case Rsc8TextureFormat.R10G10B10A2_UNORM: return TextureFormat.R10G10B10A2;
                case Rsc8TextureFormat.R16G16B16A16_UNORM: return TextureFormat.R16G16B16A16U;
                case Rsc8TextureFormat.R16G16B16A16_FLOAT: return TextureFormat.R16G16B16A16F;
                case Rsc8TextureFormat.R16_UNORM: return TextureFormat.R16U;
                case Rsc8TextureFormat.R16_FLOAT: return TextureFormat.R16F;
                case Rsc8TextureFormat.R8_UNORM: return TextureFormat.L8;
                case Rsc8TextureFormat.A8_UNORM: return TextureFormat.A8;
                case Rsc8TextureFormat.R32_FLOAT: return TextureFormat.R32F;
                case Rsc8TextureFormat.R32G32B32A32_FLOAT: return TextureFormat.R32G32B32A32F;
                case Rsc8TextureFormat.R11G11B10_FLOAT: return TextureFormat.R11G11B10F;
            }
        }
        public static Rsc8TextureFormat ConvertToRsc8Format(TextureFormat f)
        {
            switch (f)
            {
                default:
                case TextureFormat.BC1: return Rsc8TextureFormat.BC1_UNORM;
                case TextureFormat.BC2: return Rsc8TextureFormat.BC2_UNORM;
                case TextureFormat.BC3: return Rsc8TextureFormat.BC3_UNORM;
                case TextureFormat.BC4: return Rsc8TextureFormat.BC4_UNORM;
                case TextureFormat.BC5: return Rsc8TextureFormat.BC5_UNORM;
                case TextureFormat.BC6H: return Rsc8TextureFormat.BC6H_UF16;
                case TextureFormat.BC7: return Rsc8TextureFormat.BC7_UNORM;
                case TextureFormat.BC1SRGB: return Rsc8TextureFormat.BC1_UNORM_SRGB;
                case TextureFormat.BC2SRGB: return Rsc8TextureFormat.BC2_UNORM_SRGB;
                case TextureFormat.BC3SRGB: return Rsc8TextureFormat.BC3_UNORM_SRGB;
                case TextureFormat.BC7SRGB: return Rsc8TextureFormat.BC7_UNORM_SRGB;
                case TextureFormat.A8B8G8R8: return Rsc8TextureFormat.R8G8B8A8_UNORM;
                case TextureFormat.A8R8G8B8: return Rsc8TextureFormat.B8G8R8A8_UNORM;
                case TextureFormat.A8B8G8R8SRGB: return Rsc8TextureFormat.R8G8B8A8_UNORM_SRGB;
                case TextureFormat.A8R8G8B8SRGB: return Rsc8TextureFormat.B8G8R8A8_UNORM_SRGB;
                case TextureFormat.A1R5G5B5: return Rsc8TextureFormat.B5G5R5A1_UNORM;
                case TextureFormat.R10G10B10A2: return Rsc8TextureFormat.R10G10B10A2_UNORM;
                case TextureFormat.R16G16B16A16U: return Rsc8TextureFormat.R16G16B16A16_UNORM;
                case TextureFormat.R16G16B16A16F: return Rsc8TextureFormat.R16G16B16A16_FLOAT;
                case TextureFormat.R16U: return Rsc8TextureFormat.R16_UNORM;
                case TextureFormat.R16F: return Rsc8TextureFormat.R16_FLOAT;
                case TextureFormat.L8: return Rsc8TextureFormat.R8_UNORM;
                case TextureFormat.A8: return Rsc8TextureFormat.A8_UNORM;
                case TextureFormat.R32F: return Rsc8TextureFormat.R32_FLOAT;
                case TextureFormat.R32G32B32A32F: return Rsc8TextureFormat.R32G32B32A32_FLOAT;
                case TextureFormat.R11G11B10F: return Rsc8TextureFormat.R11G11B10_FLOAT;
            }
        }

        public static uint GetBlockStride(Rsc8TextureFormat f)
        {
            //pixel size for uncompressed formats, block size for compressed
            switch (f)
            {
                default: return 8;
                case Rsc8TextureFormat.UNKNOWN: return 1;
                case Rsc8TextureFormat.BC1_UNORM: return 8;
                case Rsc8TextureFormat.BC2_UNORM: return 16;
                case Rsc8TextureFormat.BC3_UNORM: return 16;
                case Rsc8TextureFormat.BC4_UNORM: return 8;
                case Rsc8TextureFormat.BC5_UNORM: return 16;
                case Rsc8TextureFormat.BC6H_UF16: return 16;
                case Rsc8TextureFormat.BC7_UNORM: return 16;
                case Rsc8TextureFormat.BC1_UNORM_SRGB: return 8;
                case Rsc8TextureFormat.BC2_UNORM_SRGB: return 16;
                case Rsc8TextureFormat.BC3_UNORM_SRGB: return 16;
                case Rsc8TextureFormat.BC7_UNORM_SRGB: return 16;
                case Rsc8TextureFormat.R8G8B8A8_UNORM: return 4;
                case Rsc8TextureFormat.B8G8R8A8_UNORM: return 4;
                case Rsc8TextureFormat.R8G8B8A8_UNORM_SRGB: return 4;
                case Rsc8TextureFormat.B8G8R8A8_UNORM_SRGB: return 4;
                case Rsc8TextureFormat.B5G5R5A1_UNORM: return 2;
                case Rsc8TextureFormat.R10G10B10A2_UNORM: return 4;
                case Rsc8TextureFormat.R16G16B16A16_UNORM: return 8;
                case Rsc8TextureFormat.R16G16B16A16_FLOAT: return 8;
                case Rsc8TextureFormat.R16_UNORM: return 2;
                case Rsc8TextureFormat.R16_FLOAT: return 2;
                case Rsc8TextureFormat.R8_UNORM: return 1;
                case Rsc8TextureFormat.A8_UNORM: return 1;
                case Rsc8TextureFormat.R32_FLOAT: return 4;
                case Rsc8TextureFormat.R32G32B32A32_FLOAT: return 16;
                case Rsc8TextureFormat.R11G11B10_FLOAT: return 4;
            }
        }
        public static uint GetBlockPixelCount(Rsc8TextureFormat f)
        {
            switch (f)
            {
                default: 
                    return 1;
                case Rsc8TextureFormat.BC1_UNORM:
                case Rsc8TextureFormat.BC2_UNORM:
                case Rsc8TextureFormat.BC3_UNORM:
                case Rsc8TextureFormat.BC4_UNORM:
                case Rsc8TextureFormat.BC5_UNORM:
                case Rsc8TextureFormat.BC6H_UF16:
                case Rsc8TextureFormat.BC7_UNORM:
                case Rsc8TextureFormat.BC1_UNORM_SRGB:
                case Rsc8TextureFormat.BC2_UNORM_SRGB:
                case Rsc8TextureFormat.BC3_UNORM_SRGB:
                case Rsc8TextureFormat.BC7_UNORM_SRGB: 
                    return 4;
            }
        }
        public static uint GetBlockCount(Rsc8TextureFormat f, uint width, uint height, uint depth, uint mips, uint flags, uint oldval = 0)
        {
            var bs = GetBlockStride(f);
            var bp = GetBlockPixelCount(f);
            var bw = (uint)width;
            var bh = (uint)height;
            var bd = (uint)depth;
            var bm = (uint)mips;

            var align = (bs == 1) ? 16u : 8u;
            if (mips > 1)
            {
                bw = 1; while (bw < width) bw *= 2;
                bh = 1; while (bh < height) bh *= 2;
                bd = 1; while (bd < depth) bd *= 2;
            }

            var bc = 0u;
            for (int i = 0; i < mips; i++)
            {
                var bx = Math.Max(1, (bw + bp - 1) / bp);
                var by = Math.Max(1, (bh + bp - 1) / bp);
                bx += (align - (bx % align)) % align;
                by += (align - (by % align)) % align;
                bc += bx * by * bd;
                bw /= 2;
                bh /= 2;
            }


            if (flags == 0x18228002)
            {
                bc += 0x2000;
            }
            else if (bc != oldval)
            {
                if (f != Rsc8TextureFormat.A8_UNORM)
                {
                    if (bp == 1)
                    { }
                    if (bd == 1)
                    { }
                }
                else
                { }
            }

            return bc;
        }

    }
    
    public class Rsc8Texture : Rsc8TextureBase
    {
        public override ulong BlockLength => 176;//0xB0
        public ulong Unknown_50h { get; set; }
        public ulong Unknown_58h { get; set; }
        public ulong Unknown_60h { get; set; }
        public Rsc8ShaderResourceView SRV { get; set; }
        public ulong Unknown_A8h { get; set; }


        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadUInt64();
            SRV = reader.ReadBlock<Rsc8ShaderResourceView>();
            Unknown_A8h = reader.ReadUInt64();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            if (SRV == null) SRV = new();
            SRVRef = new Rsc8Ptr<Rsc8ShaderResourceView>() { Item = SRV };
            base.Write(writer);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteUInt64(Unknown_60h);
            SRV.Write(writer);
            writer.WriteUInt64(Unknown_A8h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            SRV = new Rsc8ShaderResourceView();
            switch (Dimension)
            {
                case Rsc8TextureDimension.Texture2D: SRV.Dimension = (Depth == 1) ? Rsc8ShaderResourceViewDimension.Texture2D : Rsc8ShaderResourceViewDimension.Texture2DArray; break;
                case Rsc8TextureDimension.TextureCube: SRV.Dimension = Rsc8ShaderResourceViewDimension.TextureCube; break;
                case Rsc8TextureDimension.Texture3D: SRV.Dimension = Rsc8ShaderResourceViewDimension.Texture3D; break;
            }
            SRV.Unknown_08h = reader.ReadUInt64("SRVUnknown08");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (SRV != null)
            {
                if (SRV.Unknown_08h != 0) writer.WriteUInt64("SRVUnknown08", SRV.Unknown_08h);
            }
        }

        public static Rsc8Texture Create(Texture t)
        {
            var r = new Rsc8Texture();
            r.Name = t.Name;
            r.Sampler = t.Sampler;
            r.Format = t.Format;
            r.Width = t.Width;
            r.Height = t.Height;
            r.Depth = t.Depth;
            r.Stride = t.Stride;
            r.MipLevels = t.MipLevels;
            r.Data = t.Data;
            r.Dimension = Rsc8TextureDimension.Texture2D;
            r.FileFormat = ConvertToRsc8Format(t.Format);
            r.TileMode = Rsc8TextureTileMode.Standard;
            r.UsageCount = 1;
            r.SRV = new() { Dimension = Rsc8ShaderResourceViewDimension.Texture2D };
            r.SRVRef = new Rsc8Ptr<Rsc8ShaderResourceView>(r.SRV);
            r.Flags = 0x18008002;
            r.BlockStride = GetBlockStride(r.FileFormat);
            r.BlockCount = GetBlockCount(r.FileFormat, r.Width, r.Height, r.Depth, r.MipLevels, r.Flags);
            return r;
        }

    }


    public enum Rsc8TextureTileMode : byte
    {
        Depth = 4,
        Linear = 8,
        Display = 10,
        Standard = 13,
        RenderTarget = 14,
        VolumeStandard = 19,
        VolumeRenderTarget = 20,
        Auto = 255,
    }

    public enum Rsc8TextureFormat : uint //actually rage::sga::BufferFormat, something like DXGI_FORMAT, also used in drawables
    {
        UNKNOWN = 0x0,
        R32G32B32A32_TYPELESS = 0x1,
        R32G32B32A32_FLOAT = 0x2,
        R32G32B32A32_UINT = 0x3,
        R32G32B32A32_SINT = 0x4,
        R32G32B32_TYPELESS = 0x5,
        R32G32B32_FLOAT = 0x6,
        R32G32B32_UINT = 0x7,
        R32G32B32_SINT = 0x8,
        R16G16B16A16_TYPELESS = 0x9,
        R16G16B16A16_FLOAT = 0xA,
        R16G16B16A16_UNORM = 0xB,
        R16G16B16A16_UINT = 0xC,
        R16G16B16A16_SNORM = 0xD,
        R16G16B16A16_SINT = 0xE,
        R32G32_TYPELESS = 0xF,
        R32G32_FLOAT = 0x10,
        R32G32_UINT = 0x11,
        R32G32_SINT = 0x12,
        D32_FLOAT_S8X24_UINT = 0x14,
        B10G10R10A2_UNORM = 0x15,
        R10G10B10A2_SNORM = 0x16,
        R10G10B10A2_TYPELESS = 0x17,
        R10G10B10A2_UNORM = 0x18,
        R10G10B10A2_UINT = 0x19,
        R11G11B10_FLOAT = 0x1A,
        R8G8B8A8_TYPELESS = 0x1B,
        R8G8B8A8_UNORM = 0x1C,
        R8G8B8A8_UNORM_SRGB = 0x1D,
        R8G8B8A8_UINT = 0x1E,
        R8G8B8A8_SNORM = 0x1F,
        R8G8B8A8_SINT = 0x20,
        R16G16_TYPELESS = 0x21,
        R16G16_FLOAT = 0x22,
        R16G16_UNORM = 0x23,
        R16G16_UINT = 0x24,
        R16G16_SNORM = 0x25,
        R16G16_SINT = 0x26,
        R32_TYPELESS = 0x27,
        D32_FLOAT = 0x28,
        R32_FLOAT = 0x29,
        R32_UINT = 0x2A,
        R32_SINT = 0x2B,
        R8G8_TYPELESS = 0x30,
        R8G8_UNORM = 0x31,
        R8G8_UINT = 0x32,
        R8G8_SNORM = 0x33,
        R8G8_SINT = 0x34,
        R16_TYPELESS = 0x35,
        R16_FLOAT = 0x36,
        D16_UNORM = 0x37,
        R16_UNORM = 0x38,
        R16_UINT = 0x39,
        R16_SNORM = 0x3A,
        R16_SINT = 0x3B,
        R8_TYPELESS = 0x3C,
        R8_UNORM = 0x3D,
        R8_UINT = 0x3E,
        R8_SNORM = 0x3F,
        R8_SINT = 0x40,
        A8_UNORM = 0x41,
        R9G9B9E5_SHAREDEXP = 0x43,
        BC1_TYPELESS = 0x46,
        BC1_UNORM = 0x47,
        BC1_UNORM_SRGB = 0x48,
        BC2_TYPELESS = 0x49,
        BC2_UNORM = 0x4A,
        BC2_UNORM_SRGB = 0x4B,
        BC3_TYPELESS = 0x4C,
        BC3_UNORM = 0x4D,
        BC3_UNORM_SRGB = 0x4E,
        BC4_TYPELESS = 0x4F,
        BC4_UNORM = 0x50,
        BC4_SNORM = 0x51,
        BC5_TYPELESS = 0x52,
        BC5_UNORM = 0x53,
        BC5_SNORM = 0x54,
        B5G6R5_UNORM = 0x55,
        B5G5R5A1_UNORM = 0x56,
        B8G8R8A8_UNORM = 0x57,
        B8G8R8A8_TYPELESS = 0x5A,
        B8G8R8A8_UNORM_SRGB = 0x5B,
        BC6H_TYPELESS = 0x5E,
        BC6H_UF16 = 0x5F,
        BC6H_SF16 = 0x60,
        BC7_TYPELESS = 0x61,
        BC7_UNORM = 0x62,
        BC7_UNORM_SRGB = 0x63,
        NV12 = 0x67,
        B4G4R4A4_UNORM = 0x73,
        D16_UNORM_S8_UINT = 0x76,
        R16_UNORM_X8_TYPELESS = 0x77,
        X16_TYPELESS_G8_UINT = 0x78,
        ETC1 = 0x79,
        ETC1_SRGB = 0x7A,
        ETC1A = 0x7B,
        ETC1A_SRGB = 0x7C,
        R4G4_UNORM = 0x7F,
    }

    public enum Rsc8TextureDimension : byte
    {
        Texture2D = 1,
        TextureCube = 2,
        Texture3D = 3,
    }

    public enum Rsc8ShaderResourceViewDimension : ulong //probably actually a uint
    {
        Texture2D = 0x401,
        Texture2DArray = 0x601,
        TextureCube = 0x802,
        Texture3D = 0xa03,
        Buffer = 0x104,
    }

    public class Rsc8ShaderResourceView : Rsc8BlockBase
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; } = 0x0000000140910080;
        public ulong Unknown_08h { get; set; }
        public Rsc8ShaderResourceViewDimension Dimension { get; set; }
        public ulong Unknown_18h { get; set; } = 5;
        public ulong Unknown_20h { get; set; }
        public ulong Unknown_28h { get; set; }
        public ulong Unknown_30h { get; set; }
        public ulong Unknown_38h { get; set; }

        private void TestUnknowns()
        {
            switch (VFT)
            {
                case 0x0000000140910080:
                case 0x000000014090ec40://in graphics+hi.ytd
                    break;
                default:
                    break;
            }
            switch (Unknown_08h)//seems like 2x ushorts?
            {
                case 0:
                case 0x0000000004740070://in graphics+hi.ytd
                case 0x00000000047b0150://in mp006_palettes.ytd
                case 0x00000000047b0080://in mp006_palettes.ytd
                case 0x0000000003430070://in mp_mask_hr1_000_c1_999_ab+hi.ytd
                case 0x0000000003410070://in mp_t4_out02_nl_skirt_fr1_001_c1_999_nm.ytd
                case 0x00000000033b0150://in mp_clip_fr1_001_c1_999_m.ytd
                case 0x00000000033b0080://in mp_clip_fr1_001_c1_999_m.ytd
                case 0x0000000004800160://in mp_gloves_mr1_007_full_c1_000_m+hi.ytd
                case 0x0000000004800080://in mp_gloves_mr1_007_full_c1_000_m+hi.ytd
                case 0x00000000033e0070://in mp_t4_out02_nl_pant_mr1_001_c1_999_ab+hi.ytd
                case 0x0000000003470070://in mp_boot_mr1_054_c1_999_ab+hi.ytd
                case 0x0000000004830070://in mp_horse_01_hand_000_c0_837_ab+hi.ytd
                case 0x00000000034e0070:
                case 0x0000000004793090://in metapeds_c.rpf\0x4593F9F.ydd
                case 0x0000000004790ce0://in metapeds_c.rpf\0x4593F9F.ydd
                    break;//+more...
                default:
                    break;
            }
            switch (Dimension)
            {
                case Rsc8ShaderResourceViewDimension.Texture2D:
                case Rsc8ShaderResourceViewDimension.Texture2DArray:
                case Rsc8ShaderResourceViewDimension.TextureCube:
                case Rsc8ShaderResourceViewDimension.Texture3D:
                case Rsc8ShaderResourceViewDimension.Buffer://eg drawable vertices & indices
                    break;
                default:
                    break;
            }
            switch (Unknown_18h)
            {
                case 5:
                    break;
                default:
                    break;
            }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_38h != 0)
            { }
        }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();//runtime ptr?
            Unknown_08h = reader.ReadUInt64();
            Dimension = (Rsc8ShaderResourceViewDimension)reader.ReadUInt64();//0x401
            Unknown_18h = reader.ReadUInt64();//5
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();

#if DEBUG
            TestUnknowns();
#endif
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64((ulong)Dimension);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
        }
    }


}
