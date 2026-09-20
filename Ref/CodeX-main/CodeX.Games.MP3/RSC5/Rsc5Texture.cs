using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.MP3.RSC5
{
    public class Rsc5TextureDictionary : Rsc5FileBase
    {
        public override ulong BlockLength => 64;
        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public Rsc5Arr<JenkHash> Hashes { get; set; }
        public Rsc5PtrArr<Rsc5Texture> Textures { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Textures = reader.ReadPtrArr<Rsc5Texture>();
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
            //writer.Write(Unknown_10h);
            //writer.Write(Unknown_14h);
            //writer.Write(Unknown_18h);
            //writer.Write(Unknown_1Ch);
            //writer.WriteBlock(TextureNameHashes);
            //writer.WriteBlock(Textures);
        }

        public long MemoryUsage
        {
            get
            {
                long val = 0;
                var textures = Textures.Items;
                if (textures != null)
                {
                    foreach (var tex in textures)
                    {
                        if (tex != null)
                        {
                            val += tex.MemoryUsage;
                        }
                    }
                }
                return val;
            }
        }

    }
    public class Rsc5Texture : Rsc5TextureBase
    {
        public override ulong BlockLength => 96;
        public byte Unknown_2Ch { get; set; } // 0x00
        public ushort Unknown_2Eh { get; set; } // 0x0000
        public float Unknown_30h { get; set; }
        public float Unknown_34h { get; set; }
        public float Unknown_38h { get; set; }
        public uint Unknown_3Ch { get; set; } // 0x00000000
        public uint Unknown_40h { get; set; } // 0x00000000
        public uint Unknown_44h { get; set; } // 0x00000000
        public uint NextTexturePointer { get; set; }
        public uint Unknown_4Ch { get; set; } // 0x00000000
        public Rsc5Ptr<Rsc5TextureData> DataRef { get; set; }
        public uint Unknown_54h { get; set; } // 0x00000000
        public uint Unknown_58h { get; set; } // 0x00000000
        public uint Unknown_5Ch { get; set; } // 0xCDCDCDCD


        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);
            Width = reader.ReadUInt16();
            Height = reader.ReadUInt16();
            Depth = reader.ReadUInt16();
            Stride = reader.ReadUInt16();
            Format = ConvertToEngineFormat((Rsc5TextureFormat)reader.ReadUInt32());
            Unknown_2Ch = reader.ReadByte();
            MipLevels = reader.ReadByte();
            Unknown_2Eh = reader.ReadUInt16();
            Unknown_30h = reader.ReadSingle();
            Unknown_34h = reader.ReadSingle();
            Unknown_38h = reader.ReadSingle();
            Unknown_3Ch = reader.ReadUInt32();
            Unknown_40h = reader.ReadUInt32();
            Unknown_44h = reader.ReadUInt32();
            NextTexturePointer = reader.ReadUInt32();
            Unknown_4Ch = reader.ReadUInt32();
            DataRef = reader.ReadPtrPtr<Rsc5TextureData>();
            Unknown_54h = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();

            DataRef = reader.ReadPtrItem(DataRef, (_) => new Rsc5TextureData(CalcDataSize()));
            
            Data = DataRef.Item?.Data;

            //TODO: make correct sampler
            Sampler = TextureSampler.AnisotropicWrap;

        }
        public override void Write(Rsc5DataWriter writer)
        {
            base.Write(writer);

            throw new NotImplementedException();
        }


        public long MemoryUsage
        {
            get
            {
                long val = 0;
                if (Data != null)
                {
                    val += Data.LongLength;
                }
                return val;
            }
        }


        private uint CalcDataSize()
        {
            uint fullLength = 0;
            uint length = (uint)Stride * Height;
            for (int i = 0; i < MipLevels; i++)
            {
                fullLength += length;
                length /= 4;
            }
            return fullLength;
        }
        public static TextureFormat ConvertToEngineFormat(Rsc5TextureFormat f)
        {
            switch (f)
            {
                default:
                case Rsc5TextureFormat.D3DFMT_DXT1: return TextureFormat.BC1;
                case Rsc5TextureFormat.D3DFMT_DXT3: return TextureFormat.BC2;
                case Rsc5TextureFormat.D3DFMT_DXT5: return TextureFormat.BC3;
                case Rsc5TextureFormat.D3DFMT_ATI1: return TextureFormat.BC4;
                case Rsc5TextureFormat.D3DFMT_ATI2: return TextureFormat.BC5;
                case Rsc5TextureFormat.D3DFMT_BC7: return TextureFormat.BC7;
                case Rsc5TextureFormat.D3DFMT_A8B8G8R8: return TextureFormat.A8B8G8R8;
                case Rsc5TextureFormat.D3DFMT_A8R8G8B8: return TextureFormat.A8R8G8B8;
                case Rsc5TextureFormat.D3DFMT_A1R5G5B5: return TextureFormat.A1R5G5B5;
                case Rsc5TextureFormat.D3DFMT_L8: return TextureFormat.L8;
                case Rsc5TextureFormat.D3DFMT_A8: return TextureFormat.A8;
            }
        }
        public static Rsc5TextureFormat ConvertToRsc5Format(TextureFormat f)
        {
            switch (f)
            {
                default:
                case TextureFormat.BC1: return Rsc5TextureFormat.D3DFMT_DXT1;
                case TextureFormat.BC2: return Rsc5TextureFormat.D3DFMT_DXT3;
                case TextureFormat.BC3: return Rsc5TextureFormat.D3DFMT_DXT5;
                case TextureFormat.BC4: return Rsc5TextureFormat.D3DFMT_ATI1;
                case TextureFormat.BC5: return Rsc5TextureFormat.D3DFMT_ATI2;
                case TextureFormat.BC7: return Rsc5TextureFormat.D3DFMT_BC7;
                case TextureFormat.A8B8G8R8: return Rsc5TextureFormat.D3DFMT_A8B8G8R8;
                case TextureFormat.A8R8G8B8: return Rsc5TextureFormat.D3DFMT_A8R8G8B8;
                case TextureFormat.A1R5G5B5: return Rsc5TextureFormat.D3DFMT_A1R5G5B5;
                case TextureFormat.L8: return Rsc5TextureFormat.D3DFMT_L8;
                case TextureFormat.A8: return Rsc5TextureFormat.D3DFMT_A8;
            }
        }

        public override string ToString()
        {
            return "Texture: " + Width.ToString() + "x" + Height.ToString() + ": " + Name;
        }
    }
    public class Rsc5TextureBase : Texture, Rsc5Block
    {
        public virtual ulong BlockLength => 32;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public uint Unknown_4h { get; set; } // 0x00000000
        public uint Unknown_8h { get; set; } = 1; // 0x00000001
        public uint Unknown_Ch { get; set; } // 0x00000000
        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public Rsc5Str NameRef { get; set; }
        public uint Unknown_1Ch { get; set; } // 0x00000000

        public uint UsageData { get; set; }
        public uint ExtraFlags { get; set; } // 0, 1

        public Rsc5TextureUsage Usage
        {
            get
            {
                return (Rsc5TextureUsage)(UsageData & 0x1F);
            }
            set
            {
                UsageData = (UsageData & 0xFFFFFFE0) + (((uint)value) & 0x1F);
            }
        }
        public Rsc5TextureUsageFlags UsageFlags
        {
            get
            {
                return (Rsc5TextureUsageFlags)(UsageData >> 5);
            }
            set
            {
                UsageData = (UsageData & 0x1F) + (((uint)value) << 5);
            }
        }


        public virtual void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Unknown_4h = reader.ReadUInt32();
            Unknown_8h = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            NameRef = reader.ReadStr();
            Unknown_1Ch = reader.ReadUInt32();

            // Not sure if replacing like that would be viable
            Name = NameRef.Value.Replace("pack:/", "").Replace(".dds", "");
        }
        public virtual void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public override string ToString()
        {
            return "TextureBase: " + Name;
        }
    }
    public class Rsc5TextureData : Rsc5Block
    {
        public ulong BlockLength { get; set; }
        public ulong FilePosition { get; set; }
        public bool IsPhysical => true;
        public byte[] Data { get; set; }

        public Rsc5TextureData() { }
        public Rsc5TextureData(ulong length)
        {
            BlockLength = length;
        }

        public void Read(Rsc5DataReader reader)
        {
            Data = reader.ReadBytes((int)BlockLength);
        }

        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
            //writer.Write(Data);
        }
    }

    public enum Rsc5TextureFormat : uint
    {
        D3DFMT_A8R8G8B8 = 21,
        D3DFMT_A1R5G5B5 = 25,
        D3DFMT_A8 = 28,
        D3DFMT_A8B8G8R8 = 32,
        D3DFMT_L8 = 50,

        // fourCC
        D3DFMT_DXT1 = 0x31545844,
        D3DFMT_DXT3 = 0x33545844,
        D3DFMT_DXT5 = 0x35545844,
        D3DFMT_ATI1 = 0x31495441,
        D3DFMT_ATI2 = 0x32495441,
        D3DFMT_BC7 = 0x20374342,

        //UNKNOWN
    }
    public enum Rsc5TextureUsage : byte
    {
        UNKNOWN = 0,
        DEFAULT = 1,
        TERRAIN = 2,
        CLOUDDENSITY = 3,
        CLOUDNORMAL = 4,
        CABLE = 5,
        FENCE = 6,
        ENVEFF = 7, //unused by V
        SCRIPT = 8,
        WATERFLOW = 9,
        WATERFOAM = 10,
        WATERFOG = 11,
        WATEROCEAN = 12,
        WATER = 13, //unused by V
        FOAMOPACITY = 14,
        FOAM = 15,  //unused by V
        DIFFUSEMIPSHARPEN = 16,
        DIFFUSEDETAIL = 17, //unused by V
        DIFFUSEDARK = 18,
        DIFFUSEALPHAOPAQUE = 19,
        DIFFUSE = 20,
        DETAIL = 21,
        NORMAL = 22,
        SPECULAR = 23,
        EMISSIVE = 24,
        TINTPALETTE = 25,
        SKIPPROCESSING = 26,
        DONOTOPTIMIZE = 27, //unused by V
        TEST = 28,  //unused by V
        COUNT = 29, //unused by V
    }
    [Flags] public enum Rsc5TextureUsageFlags : uint
    {
        NOT_HALF = 1,
        HD_SPLIT = (1 << 1),
        X2 = (1 << 2),
        X4 = (1 << 3),
        Y4 = (1 << 4),
        X8 = (1 << 5),
        X16 = (1 << 6),
        X32 = (1 << 7),
        X64 = (1 << 8),
        Y64 = (1 << 9),
        X128 = (1 << 10),
        X256 = (1 << 11),
        X512 = (1 << 12),
        Y512 = (1 << 13),
        X1024 = (1 << 14),//wtf is all this?
        Y1024 = (1 << 15),
        X2048 = (1 << 16),
        Y2048 = (1 << 17),
        EMBEDDEDSCRIPTRT = (1 << 18),
        UNK19 = (1 << 19),  //unused by V
        UNK20 = (1 << 20),  //unused by V
        UNK21 = (1 << 21),  //unused by V
        FLAG_FULL = (1 << 22),
        MAPS_HALF = (1 << 23),
        UNK24 = (1 << 24),//used by almost everything...
    }

}
