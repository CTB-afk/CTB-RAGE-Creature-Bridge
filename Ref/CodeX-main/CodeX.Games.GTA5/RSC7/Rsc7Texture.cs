using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA5.RSC7
{
    public class Rsc7TextureDictionary : Rsc7FileBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public uint Unknown_18h { get; set; } = 1; // 0x00000001
        public uint Unknown_1Ch { get; set; } // 0x00000000
        public Rsc7Arr<JenkHash> Hashes { get; set; }
        public Rsc7PtrArr<Rsc7Texture> Textures { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Textures = reader.ReadPtrArr<Rsc7Texture>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Textures);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc7Texture>("Textures"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 1);
            writer.WriteNodeArray("Textures", Textures.Items);
        }

        public void Build(IEnumerable<Rsc7Texture> textures)
        {
            var list = new List<Tuple<JenkHash, Rsc7Texture>>();
            foreach (var tex in textures)
            {
                list.Add(new Tuple<JenkHash, Rsc7Texture>(JenkHash.GenHash(tex.Name), tex));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var texarr = new Rsc7Texture[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                texarr[i] = item.Item2;
            }

            Hashes = new Rsc7Arr<JenkHash>(hasharr);
            Textures = new Rsc7PtrArr<Rsc7Texture>(texarr);
        }
    }
    public class Rsc7Texture : Rsc7TextureBase
    {
        public override ulong BlockLength => 144;
        //public ushort Width { get; set; } //inherited from Texture
        //public ushort Height { get; set; } //inherited from Texture
        //public ushort Depth { get; set; } = 1;  //is depth > 1 supported?   //inherited from Texture
        //public ushort Stride { get; set; } //inherited from Texture
        //public Rsc7TextureFormat Format { get; set; } //inherited from Texture
        public byte Unknown_5Ch { get; set; } // 0x00
        //public byte MipLevels { get; set; } //inherited from Texture
        public ushort Unknown_5Eh { get; set; } // 0x0000
        public uint Unknown_60h { get; set; } // 0x00000000
        public uint Unknown_64h { get; set; } // 0x00000000
        public uint Unknown_68h { get; set; } // 0x00000000
        public uint Unknown_6Ch { get; set; } // 0x00000000
        public Rsc7Ptr<Rsc7TextureData> DataRef { get; set; }
        public uint Unknown_78h { get; set; } // 0x00000000
        public uint Unknown_7Ch { get; set; } // 0x00000000
        public uint Unknown_80h { get; set; } // 0x00000000
        public uint Unknown_84h { get; set; } // 0x00000000
        public uint Unknown_88h { get; set; } // 0x00000000
        public uint Unknown_8Ch { get; set; } // 0x00000000


        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Width = reader.ReadUInt16();
            Height = reader.ReadUInt16();
            Depth = reader.ReadUInt16();
            Stride = reader.ReadUInt16();
            Format = ConvertToEngineFormat((Rsc7TextureFormat)reader.ReadUInt32());
            Unknown_5Ch = reader.ReadByte();
            MipLevels = reader.ReadByte();
            Unknown_5Eh = reader.ReadUInt16();
            Unknown_60h = reader.ReadUInt32();
            Unknown_64h = reader.ReadUInt32();
            Unknown_68h = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadUInt32();
            DataRef = reader.ReadPtrPtr<Rsc7TextureData>();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
            Unknown_80h = reader.ReadUInt32();
            Unknown_84h = reader.ReadUInt32();
            Unknown_88h = reader.ReadUInt32();
            Unknown_8Ch = reader.ReadUInt32();

            DataRef = reader.ReadPtrItem(DataRef, (_) => new Rsc7TextureData((ulong)CalcDataSize()));

            Data = DataRef.Item?.Data;

            //TODO: make correct sampler
            Sampler = TextureSampler.AnisotropicWrap;

        }
        public override void Write(Rsc7DataWriter writer)
        {
            DataRef = new Rsc7Ptr<Rsc7TextureData>(new Rsc7TextureData(Data));
            base.Write(writer);
            writer.WriteUInt16(Width);
            writer.WriteUInt16(Height);
            writer.WriteUInt16(Depth);
            writer.WriteUInt16(Stride);
            writer.WriteUInt32((uint)ConvertToRsc7Format(Format));
            writer.WriteByte(Unknown_5Ch);
            writer.WriteByte(MipLevels);
            writer.WriteUInt16(Unknown_5Eh);
            writer.WriteUInt32(Unknown_60h);
            writer.WriteUInt32(Unknown_64h);
            writer.WriteUInt32(Unknown_68h);
            writer.WriteUInt32(Unknown_6Ch);
            writer.WritePtr(DataRef);
            writer.WriteUInt32(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
            writer.WriteUInt32(Unknown_80h);
            writer.WriteUInt32(Unknown_84h);
            writer.WriteUInt32(Unknown_88h);
            writer.WriteUInt32(Unknown_8Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            //nothing else to do here
        }

        private int CalcDataSize()
        {
            int fullLength = 0;
            int length = Stride * Height;
            for (int i = 0; i < MipLevels; i++)
            {
                fullLength += length;
                length /= 4;
            }
            return fullLength;
        }
        public static TextureFormat ConvertToEngineFormat(Rsc7TextureFormat f)
        {
            switch (f)
            {
                default:
                case Rsc7TextureFormat.D3DFMT_DXT1: return TextureFormat.BC1;
                case Rsc7TextureFormat.D3DFMT_DXT3: return TextureFormat.BC2;
                case Rsc7TextureFormat.D3DFMT_DXT5: return TextureFormat.BC3;
                case Rsc7TextureFormat.D3DFMT_ATI1: return TextureFormat.BC4;
                case Rsc7TextureFormat.D3DFMT_ATI2: return TextureFormat.BC5;
                case Rsc7TextureFormat.D3DFMT_BC7: return TextureFormat.BC7;
                case Rsc7TextureFormat.D3DFMT_A8B8G8R8: return TextureFormat.A8B8G8R8;
                case Rsc7TextureFormat.D3DFMT_A8R8G8B8: return TextureFormat.A8R8G8B8;
                case Rsc7TextureFormat.D3DFMT_A1R5G5B5: return TextureFormat.A1R5G5B5;
                case Rsc7TextureFormat.D3DFMT_L8: return TextureFormat.L8;
                case Rsc7TextureFormat.D3DFMT_A8: return TextureFormat.A8;
            }
        }
        public static Rsc7TextureFormat ConvertToRsc7Format(TextureFormat f)
        {
            switch (f)
            {
                default:
                case TextureFormat.BC1: return Rsc7TextureFormat.D3DFMT_DXT1;
                case TextureFormat.BC2: return Rsc7TextureFormat.D3DFMT_DXT3;
                case TextureFormat.BC3: return Rsc7TextureFormat.D3DFMT_DXT5;
                case TextureFormat.BC4: return Rsc7TextureFormat.D3DFMT_ATI1;
                case TextureFormat.BC5: return Rsc7TextureFormat.D3DFMT_ATI2;
                case TextureFormat.BC7: return Rsc7TextureFormat.D3DFMT_BC7;
                case TextureFormat.A8B8G8R8: return Rsc7TextureFormat.D3DFMT_A8B8G8R8;
                case TextureFormat.A8R8G8B8: return Rsc7TextureFormat.D3DFMT_A8R8G8B8;
                case TextureFormat.A1R5G5B5: return Rsc7TextureFormat.D3DFMT_A1R5G5B5;
                case TextureFormat.L8: return Rsc7TextureFormat.D3DFMT_L8;
                case TextureFormat.A8: return Rsc7TextureFormat.D3DFMT_A8;
            }
        }

        public static Rsc7Texture Create(Texture t)
        {
            var r = new Rsc7Texture();
            r.Name = t.Name;
            r.Sampler = t.Sampler;
            r.Format = t.Format;
            r.Width = t.Width;
            r.Height = t.Height;
            r.Depth = t.Depth;
            r.Stride = t.Stride;
            r.MipLevels = t.MipLevels;
            r.Data = t.Data;
            r.Usage = Rsc7TextureUsage.DEFAULT;
            r.Unknown_32h = 128;
            return r;
        }

        public override string ToString()
        {
            return "Texture: " + Width.ToString() + "x" + Height.ToString() + ": " + Name;
        }
    }
    public class Rsc7TextureBase : Texture, Rsc7Block
    {
        public virtual ulong BlockLength => 80;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public uint Unknown_4h { get; set; } = 1; // 0x00000001
        public uint Unknown_8h { get; set; } // 0x00000000
        public uint Unknown_Ch { get; set; } // 0x00000000
        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public uint Unknown_18h { get; set; } // 0x00000000
        public uint Unknown_1Ch { get; set; } // 0x00000000
        public uint Unknown_20h { get; set; } // 0x00000000
        public uint Unknown_24h { get; set; } // 0x00000000
        public Rsc7Str NameRef { get; set; }
        public ushort Unknown_30h { get; set; } = 1;
        public ushort Unknown_32h { get; set; }
        public uint Unknown_34h { get; set; } // 0x00000000
        public uint Unknown_38h { get; set; } // 0x00000000
        public uint Unknown_3Ch { get; set; } // 0x00000000
        public uint UsageData { get; set; }
        public uint Unknown_44h { get; set; } // 0x00000000
        public uint ExtraFlags { get; set; } // 0, 1
        public uint Unknown_4Ch { get; set; } // 0x00000000

        public Rsc7TextureUsage Usage
        {
            get
            {
                return (Rsc7TextureUsage)(UsageData & 0x1F);
            }
            set
            {
                UsageData = (UsageData & 0xFFFFFFE0) + (((uint)value) & 0x1F);
            }
        }
        public Rsc7TextureUsageFlags UsageFlags
        {
            get
            {
                return (Rsc7TextureUsageFlags)(UsageData >> 5);
            }
            set
            {
                UsageData = (UsageData & 0x1F) + (((uint)value) << 5);
            }
        }


        public virtual void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Unknown_4h = reader.ReadUInt32();
            Unknown_8h = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Unknown_20h = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            NameRef = reader.ReadStr();
            Unknown_30h = reader.ReadUInt16();
            Unknown_32h = reader.ReadUInt16();
            Unknown_34h = reader.ReadUInt32();
            Unknown_38h = reader.ReadUInt32();
            Unknown_3Ch = reader.ReadUInt32();
            UsageData = reader.ReadUInt32();
            Unknown_44h = reader.ReadUInt32();
            ExtraFlags = reader.ReadUInt32();
            Unknown_4Ch = reader.ReadUInt32();

            Name = NameRef.Value;
        }
        public virtual void Write(Rsc7DataWriter writer)
        {
            NameRef = new Rsc7Str(Name);
            writer.WriteUInt32(VFT);
            writer.WriteUInt32(Unknown_4h);
            writer.WriteUInt32(Unknown_8h);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteUInt32(Unknown_20h);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteStr(NameRef);
            writer.WriteUInt16(Unknown_30h);
            writer.WriteUInt16(Unknown_32h);
            writer.WriteUInt32(Unknown_34h);
            writer.WriteUInt32(Unknown_38h);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteUInt32(UsageData);
            writer.WriteUInt32(Unknown_44h);
            writer.WriteUInt32(ExtraFlags);
            writer.WriteUInt32(Unknown_4Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_32h = reader.ReadUInt16("Unk32");
            Usage = reader.ReadEnum<Rsc7TextureUsage>("Usage");
            UsageFlags = reader.ReadEnum<Rsc7TextureUsageFlags>("UsageFlags");
            ExtraFlags = reader.ReadUInt32("ExtraFlags");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("Unk32", Unknown_32h);
            writer.WriteEnum("Usage", Usage);
            writer.WriteEnum("UsageFlags", UsageFlags);
            writer.WriteUInt32("ExtraFlags", ExtraFlags);
        }

        public override string ToString()
        {
            return "TextureBase: " + Name;
        }
    }
    public class Rsc7TextureData : Rsc7Block
    {
        public ulong BlockLength { get; set; }
        public ulong FilePosition { get; set; }
        public bool IsPhysical => true;
        public byte[] Data { get; set; }

        public Rsc7TextureData() { }
        public Rsc7TextureData(ulong length)
        {
            BlockLength = length;
        }
        public Rsc7TextureData(byte[] data)
        {
            BlockLength = (uint)(data?.Length ?? 0);
            Data = data;
        }

        public void Read(Rsc7DataReader reader)
        {
            Data = reader.ReadBytes((int)BlockLength);
        }
        public void Write(Rsc7DataWriter writer)
        {
            writer.WriteBytes(Data);
        }
    }

    public enum Rsc7TextureFormat : uint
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
    public enum Rsc7TextureUsage : byte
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
    [Flags] public enum Rsc7TextureUsageFlags : uint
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
