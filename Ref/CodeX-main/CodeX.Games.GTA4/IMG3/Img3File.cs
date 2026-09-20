using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA4.IMG3
{
    [TC(typeof(EXP))] public class Img3File : GameArchive
    {
        public const uint MagicId = 0xA94E2A52; //"R*N©"
        public const int SupportedVersion = 3; //GTAIV IS 3

        public Img3Encryption Encryption { get; set; }

        public uint Identifier { get; set; }
        public int Version { get; set; }
        public int EntryCount { get; set; }
        public int EntryBlockSize { get; set; }
        public short EntrySize { get; set; }
        private short Unknown2 { get; set; }
        public List<string> NameTable { get; set; }


        public Img3File(string fpath, string relpath)
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }



        private void ReadHeader(BinaryReader br)
        {
            byte[] headerData = br.ReadBytes(0x14);

            Encryption = Img3Encryption.NONE;
            if (BitConverter.ToUInt32(headerData, 0) != MagicId) { Encryption = Img3Encryption.AES; }

            if (Encryption == Img3Encryption.AES)
            {
                headerData = Img3Crypto.DecryptAESData(headerData);
            }

            var hbr = new BinaryReader(new MemoryStream(headerData));

            Identifier = hbr.ReadUInt32();
            Version = hbr.ReadInt32();
            EntryCount = hbr.ReadInt32();
            EntryBlockSize = hbr.ReadInt32();
            EntrySize = hbr.ReadInt16();
            Unknown2 = hbr.ReadInt16();

            if (Version != SupportedVersion)
            {
                throw new FileLoadException("Not a supported img file.");
            }

            byte[] tocData = br.ReadBytes(EntryBlockSize);
            if (Encryption == Img3Encryption.AES)
            {
                tocData = Img3Crypto.DecryptAESData(tocData);
            }


            var tbr = new BinaryReader(new MemoryStream(tocData));
            AllEntries = new List<GameArchiveEntry>();
            for (int i = 0; i < EntryCount; i++)
            {
                var entry = new Img3FileEntry(this);
                entry.Read(tbr);
                AllEntries.Add(entry);
            }

            int stringDataSize = EntryBlockSize - EntryCount * 16;
            byte[] stringData = tbr.ReadBytes(stringDataSize);
            string nameStringTable = Encoding.ASCII.GetString(stringData);
            NameTable = new List<string>(nameStringTable.Split((char)0));
        }



        public override void ReadStructure(BinaryReader br)
        {
            ReadHeader(br);


            Root = new Img3DirectoryEntry();
            Root.Name = Name;
            Root.Path = Path;
            Root.Archive = this;

            for (int i = 0; i < AllEntries.Count; i++)
            {
                var entry = AllEntries[i];
                entry.Name = NameTable[i];
                entry.Path = Path + "\\" + entry.Name;
                entry.Parent = Root;
                Root.Files.Add((Img3FileEntry)entry);
            }
        }
        public override bool EnsureEditable(Func<string, string, bool> confirm)
        {
            throw new NotImplementedException();
        }
        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(FilePath)))
                {
                    if (f is Img3FileEntry ie)
                    {
                        var buffer = new byte[f.Size];
                        br.BaseStream.Seek(ie.OffsetBlock * 0x800, SeekOrigin.Begin);
                        br.Read(buffer, 0, (int)f.Size);

                        if (ie.IsResourceFile && (compressed == false))
                        {
                            //var magic = BufferUtil.ReadUint(buffer, 0);
                            //var type = (Img3ResourceType)BufferUtil.ReadUint(buffer, 4);
                            //var flags = BufferUtil.ReadUint(buffer, 8);
                            var compressionType = BufferUtil.ReadUshort(buffer, 12);
                            if (compressionType == 0xDA78)
                            {
                                var decomp = BufferUtil.Decompress(buffer, 14);
                                if (decomp != null)
                                {
                                    return decomp;
                                }
                                return null;
                            }
                        }

                        return buffer;
                    }
                    else
                    {
                        return null;
                    }
                }
            }
            catch //(Exception ex)
            {
                //LastError = ex.ToString();
                //LastException = ex;
                return null;
            }
        }
    }
    [TC(typeof(EXP))] public class Img3DirectoryEntry : GameArchiveEntryBase, GameArchiveDirectory
    {
        //directory entries aren't actually stored in IMG3 file, so this is just a dummy placeholder

        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();
        
        public override string ToString()
        {
            return "Directory: " + Path;
        }
    }

    [TC(typeof(EXP))] public class Img3FileEntry : GameArchiveEntryBase, GameArchiveFileInfo
    {
        public bool IsResourceFile { get; set; }

        public uint RscFlags { get; set; } // For RSC entries
        public Img3ResourceType ResourceType { get; set; }
        public int OffsetBlock { get; set; }
        public short UsedBlocks { get; set; }
        public short Flags { get; set; }

        public bool IsArchive => false;

        public uint RscVersion
        {
            get
            {
                return (RscFlags >> 30);
            }
        }
        public int RscVirtualSize
        {
            get
            {
                return (int)(RscFlags & 0x7FF) << (int)(((RscFlags >> 11) & 0xF) + 8);
            }
        }
        public int RscPhysicalSize
        {
            get => (int)((RscFlags >> 15) & 0x7FF) << (int)(((RscFlags >> 26) & 0xF) + 8);
        }



        private string _Attributes;
        public override string Attributes
        {
            get
            {
                if (_Attributes == null)
                {
                    _Attributes = "";
                    if (IsResourceFile)
                    {
                        _Attributes += "Resource [V." + RscVersion.ToString() + "]";
                    }
                    //if (IsEncrypted)
                    //{
                    //    if (_Attributes.Length > 0) _Attributes += ", ";
                    //    _Attributes += "Encrypted";
                    //}
                }
                return _Attributes;
            }
        }


        public int PaddingCount
        {
            get
            {
                return Flags & 0x7FF;
            }
            set
            {
                Flags = (short)((Flags & ~0x7FF) | value);
            }
        }


        public Img3FileEntry() { }
        public Img3FileEntry(Img3File img)
        {
            Archive = img;
            Path = img.Path + "\\" + Name;
        }
        public Img3FileEntry(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileNameWithoutExtension(path);
        }

        public void Read(BinaryReader br)
        {
            uint temp = br.ReadUInt32();
            IsResourceFile = (temp & 0xc0000000) != 0;

            if (!IsResourceFile)
            {
                Size = temp;
            }
            else
            {
                RscFlags = temp;
            }

            ResourceType = (Img3ResourceType)br.ReadInt32();
            OffsetBlock = br.ReadInt32();
            UsedBlocks = br.ReadInt16();
            Flags = br.ReadInt16();

            if (IsResourceFile)
            {
                Size = UsedBlocks * 0x800 - PaddingCount;
            }

        }


        public override string ToString()
        {
            return Path;
        }
    }

    public enum Img3Encryption : uint
    {
        NONE = 0, //0xA94E2A52
        AES = 1,
    }

    public enum Img3ResourceType
    {
        None = 0,
        TextureXBOX = 0x7, // xtd
        ModelXBOX = 0x6D, // xdr
        Generic = 0x01, // xhm / xad (Generic files as rsc?)
        Bounds = 0x20, // xbd, wbd
        Particles = 0x24, // xpfl
        Particles2 = 0x1B, // xpfl
        Texture = 0x8, // wtd
        Model = 0x6E, // wdr
        ModelFrag = 0x70, //wft
    }



}
