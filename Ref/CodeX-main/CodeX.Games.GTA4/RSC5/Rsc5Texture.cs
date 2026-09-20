using CodeX.Core.Engine;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Games.GTA4.RSC5
{
    public class Rsc5TextureDictionary : Rsc5BlockBase
    {
        public override ulong BlockLength => 32;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public uint ParentDictionary { get; set; } // always 0 in file
        public uint UsageCount { get; set; } // always 1 in file
        public Rsc5Arr<uint> HashTable { get; set; }
        public Rsc5PtrArr<Rsc5Texture> Textures { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            ParentDictionary = reader.ReadUInt32();
            UsageCount = reader.ReadUInt32();
            HashTable = reader.ReadArr<uint>();
            Textures = reader.ReadPtrArr<Rsc5Texture>();
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5TextureBase : Texture, Rsc5Block
    {
        public virtual ulong BlockLength => 28;
        public ulong FilePosition { get; set; }
        public virtual bool IsPhysical => false;
        public uint VFT { get; set; }
        public uint Unknown1 { get; set; }
        public ushort Unknown2 { get; set; }
        public ushort Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public Rsc5Str FileName { get; set; }
        public uint Unknown6 { get; set; }


        public virtual void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt16();
            Unknown3 = reader.ReadUInt16();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();
            FileName = reader.ReadStr();
            Unknown6 = reader.ReadUInt32();

            Name = FileName.Value.Replace(".dds", "").Replace("pack:/", "");

            if (Unknown1 != 0)
            { }
        }
        public virtual void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5Texture : Rsc5TextureBase
    {
        public override ulong BlockLength => 80;
        public override bool IsPhysical => false;
        //public ushort Width; //inherited from Texture
        //public ushort Height; //inherited from Texture
        //public Rsc5TextureFormat Format; //inherited from Texture
        //public ushort Stride; //inherited from Texture
        public byte TextureType { get; set; }   // 0 = normal, 1 = cube, 3 = volume
        //public byte MipLevels; //inherited from Texture
        public float Unknown7 { get; set; }
        public float Unknown8 { get; set; }
        public float Unknown9 { get; set; }
        public float Unknown10 { get; set; }
        public float Unknown11 { get; set; }
        public float Unknown12 { get; set; }
        public uint PrevTextureInfoOffset { get; set; }
        public uint NextTextureInfoOffset { get; set; }
        public uint DataPointer { get; set; }
        public uint Unknown13 { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);
            Width = reader.ReadUInt16();
            Height = reader.ReadUInt16();
            Format = ConvertToEngineFormat((Rsc5TextureFormat)reader.ReadInt32());
            Stride = reader.ReadUInt16();
            TextureType = reader.ReadByte();
            MipLevels = reader.ReadByte();
            Unknown7 = reader.ReadSingle();
            Unknown8 = reader.ReadSingle();
            Unknown9 = reader.ReadSingle();
            Unknown10 = reader.ReadSingle();
            Unknown11 = reader.ReadSingle();
            Unknown12 = reader.ReadSingle();
            PrevTextureInfoOffset = reader.ReadUInt32();
            NextTextureInfoOffset = reader.ReadUInt32();
            DataPointer = reader.ReadUInt32();
            Unknown13 = reader.ReadUInt32();

            Data = reader.ReadBytes(DataPointer, CalcDataSize());

            Sampler = TextureSampler.AnisotropicWrap;
        }
        public override void Write(Rsc5DataWriter writer)
        {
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
        public static TextureFormat ConvertToEngineFormat(Rsc5TextureFormat f)
        {
            switch (f)
            {
                default:
                case Rsc5TextureFormat.DXT1: return TextureFormat.BC1;
                case Rsc5TextureFormat.DXT3: return TextureFormat.BC2;
                case Rsc5TextureFormat.DXT5: return TextureFormat.BC3;
                case Rsc5TextureFormat.A8R8G8B8: return TextureFormat.A8R8G8B8;
                case Rsc5TextureFormat.L8: return TextureFormat.L8;
            }
        }
        public static Rsc5TextureFormat ConvertToRsc5Format(TextureFormat f)
        {
            switch (f)
            {
                default:
                case TextureFormat.BC1: return Rsc5TextureFormat.DXT1;
                case TextureFormat.BC3: return Rsc5TextureFormat.DXT3;
                case TextureFormat.BC5: return Rsc5TextureFormat.DXT5;
                case TextureFormat.A8R8G8B8: return Rsc5TextureFormat.A8R8G8B8;
                case TextureFormat.L8: return Rsc5TextureFormat.L8;
            }
        }

    }

    public enum Rsc5TextureFormat : uint
    {
        DXT1 = 0x31545844,
        DXT3 = 0x33545844,
        DXT5 = 0x35545844,
        A8R8G8B8 = 21,
        L8 = 50,
    }

}
