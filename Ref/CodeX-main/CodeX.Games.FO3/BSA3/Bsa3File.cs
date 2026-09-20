﻿using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.FO3.BSA3
{
    [TC(typeof(EXP))] public class Bsa3File : GameArchive
    {
        public long StartPos { get; set; }
        public uint Magic { get; set; }//0x00415342 - BSA0
        public uint Version { get; set; }//103
        public uint DirsOffset { get; set; }
        public Bsa3ArchiveFlags Flags { get; set; }
        public uint DirCount { get; set; }
        public uint FileCount { get; set; }
        public uint DirNamesLength { get; set; }
        public uint FileNamesLength { get; set; }
        public Bsa3ContentTypes ContentTypes { get; set; }
        public ushort ExtraFlags { get; set; }//?shivering isles
        public bool FilesCompressed;

        public Bsa3File(string fpath, string relpath)
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }

        public override void ReadStructure(BinaryReader br)
        {
            Magic = br.ReadUInt32();
            Version = br.ReadUInt32();
            DirsOffset = br.ReadUInt32();
            Flags = (Bsa3ArchiveFlags)br.ReadUInt32();
            DirCount = br.ReadUInt32();
            FileCount = br.ReadUInt32();
            DirNamesLength = br.ReadUInt32();
            FileNamesLength = br.ReadUInt32();
            ContentTypes = (Bsa3ContentTypes)br.ReadUInt16();
            ExtraFlags = br.ReadUInt16();

            if (br.BaseStream.Position != DirsOffset)
            { }//no hits
            if (Magic != 0x00415342)
            { throw new Exception("Invalid BSA archive!"); }
            if (ExtraFlags != 0)
            { }//what's this then?

            FilesCompressed = (Flags & Bsa3ArchiveFlags.FilesCompressed) != 0;

            AllEntries = new List<GameArchiveEntry>();
            br.BaseStream.Position = DirsOffset;
            var dirs = new List<Bsa3DirectoryEntry>();
            for (int i = 0; i < DirCount; i++)
            {
                var dir = new Bsa3DirectoryEntry();
                dir.ReadHeader(br);
                dirs.Add(dir);
            }
            if ((Flags & Bsa3ArchiveFlags.HasFolderNames) != 0)
            {
                for (int i = 0; i < DirCount; i++) dirs[i].ReadNameAndFiles(br);
            }
            else
            {
                for (int i = 0; i < DirCount; i++) dirs[i].ReadFiles(br);
            }
            if ((Flags & Bsa3ArchiveFlags.HasFileNames) != 0)
            {
                for (int i = 0; i < DirCount; i++) dirs[i].ReadFileNames(br);
            }

            foreach (var dir in dirs)
            {
                AllEntries.Add(dir);
                foreach (var file in dir.Files)
                {
                    AllEntries.Add(file);
                    file.Archive = this;
                    file.Parent = dir;
                }
            }

            Root = new Bsa3DirectoryEntry();
            Root.Archive = this;
            Root.Name = Name;
            Root.Path = Path;

            foreach (var dir in dirs)
            {
                var parts = dir.NamePath.Split('\\');
                if ((parts == null) || (parts.Length == 0)) continue;//really shouldn't go here - nothing in the root
                
                var p = Root;
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    var part = parts[i];
                    var partl = part.ToLowerInvariant();
                    var partdir = p.Directories.Find(d => (d.NameLower == partl));
                    if (partdir == null)
                    {
                        partdir = new Bsa3DirectoryEntry();
                        partdir.Archive = this;
                        partdir.Name = part;
                        partdir.Path = p.Path + "\\" + part;
                        p.Directories.Add(partdir);
                    }
                    p = partdir;
                }
                dir.Name = parts[parts.Length - 1];
                dir.Path = p.Path + "\\" + dir.Name;
                foreach (var file in dir.Files)
                {
                    file.Path = dir.Path + "\\" + file.Name;
                }

                var exdir = p.Directories.Find(d => (d.NameLower == dir.NameLower)) as Bsa3DirectoryEntry;
                if (exdir != null)
                {
                    if (exdir.Files.Count != 0)
                    { }//shouldn't get here?
                    exdir.Files.AddRange(dir.Files);
                    exdir.Hash = dir.Hash;
                    exdir.FileCount = dir.FileCount;
                    exdir.Offset = dir.Offset;
                    exdir.NamePath = dir.NamePath;
                }
                else
                {
                    p.Directories.Add(dir);
                }


            }

        }


        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(GetPhysicalFilePath())))
                {
                    if (f is Bsa3FileEntry bf)
                    {
                        br.BaseStream.Position = StartPos + bf.Offset;
                        if (bf.Size == 0) return new byte[0];
                        var data = br.ReadBytes((int)bf.Size);
                        var comp = FilesCompressed ^ bf.InvertCompression;
                        if (comp)
                        {
                            int offset = 0;

                            if ((Flags & Bsa3ArchiveFlags.PrefixFullFileNames) != 0)
                            {
                                // file name string length
                                offset += data[0] + 1;
                            }

                            var len = BufferUtil.ReadUint(data, offset);
                            if (len == 0) return new byte[0];
                            var typ = BufferUtil.ReadUshort(data, offset + 4);
                            switch (typ)
                            {
                                case 0x9c78://default
                                    break;
                                default:
                                    break;
                            }
                            data = BufferUtil.Decompress(data, offset + 6);
                            if (data.Length != len)
                            { }
                        }
                        return data;
                    }
                    else
                    {
                        return null;
                    }
                }
            }
            catch //(Exception ex)
            {
                return null;
            }
        }

        public override bool EnsureEditable(Func<string, string, bool> confirm)
        {
            throw new NotImplementedException();
        }
    }

    [Flags] public enum Bsa3ArchiveFlags : uint
    {
        HasFolderNames = 0x1,
        HasFileNames = 0x2,
        FilesCompressed = 0x4,
        Unknown4 = 0x8,
        Unknown5 = 0x10,
        Unknown6 = 0x20,
        BigEndian = 0x40,
        Unknown8 = 0x80,
        PrefixFullFileNames = 0x100,
        Unknown10 = 0x200,
        Unknown11 = 0x400,
    }
    [Flags] public enum Bsa3ContentTypes : ushort
    {
        Meshes = 0x1,
        Textures = 0x2,
        Menus = 0x4,
        Sounds = 0x8,
        Voices = 0x10,
        Shaders = 0x20,
        Trees = 0x40,
        Fonts = 0x80,
        Miscellaneous = 0x100,
    }

    [TC(typeof(EXP))] public class Bsa3DirectoryEntry : GameArchiveDirectory
    {
        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();
        public GameArchive Archive { get; set; }
        public GameArchiveDirectory Parent { get; set; }
        public long Size { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public string NameLower
        {
            get
            {
                if (_NameLower == null)
                {
                    _NameLower = Name?.ToLowerInvariant();
                }
                return _NameLower;
            }
        }
        public string PathLower
        {
            get
            {
                if (_PathLower == null)
                {
                    _PathLower = Path?.ToLowerInvariant();
                }
                return _PathLower;
            }
        }
        public string Attributes
        {
            get
            {
                return "";
            }
        }
        private string _NameLower;
        private string _PathLower;

        public BsaHash Hash { get; set; }
        public uint FileCount { get; set; }
        public uint Offset { get; set; }
        public string NamePath { get; set; }


        public void ReadHeader(BinaryReader br)
        {
            Hash = br.ReadUInt64();
            FileCount = br.ReadUInt32();
            Offset = br.ReadUInt32();
        }
        public void ReadNameAndFiles(BinaryReader br)
        {
            NamePath = br.ReadString().TrimEnd('\0');
            ReadFiles(br);
        }
        public void ReadFiles(BinaryReader br)
        {
            Files.Clear();
            for (int i = 0; i < FileCount; i++)
            {
                var f = new Bsa3FileEntry();
                f.ReadHeader(br);
                Files.Add(f);
            }
        }
        public void ReadFileNames(BinaryReader br)
        {
            for (int i = 0; i < FileCount; i++)
            {
                Files[i].Name = br.ReadStringNullTerminated();
            }
        }

        public override string ToString()
        {
            return Name ?? Hash.ToString();
        }
    }
    [TC(typeof(EXP))] public class Bsa3FileEntry : GameArchiveFileInfo
    {
        public bool IsArchive => false;
        public GameArchive Archive { get; set; }
        public GameArchiveDirectory Parent { get; set; }
        public long Size { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public string NameLower
        {
            get
            {
                if (_NameLower == null)
                {
                    _NameLower = Name?.ToLowerInvariant();
                }
                return _NameLower;
            }
        }
        public string PathLower
        {
            get
            {
                if (_PathLower == null)
                {
                    _PathLower = Path?.ToLowerInvariant();
                }
                return _PathLower;
            }
        }
        public string Attributes
        {
            get
            {
                return IsCompressed ? "Compressed" : "";
            }
        }
        private string _NameLower;
        private string _PathLower;

        public BsaHash Hash { get; set; }
        public uint SizeFlags { get; set; }
        public uint Offset { get; set; }

        public bool InvertCompression => (SizeFlags & 0x40000000) != 0;
        public bool IsCompressed => ((Archive as Bsa3File)?.FilesCompressed ?? false) ^ InvertCompression;

        public void ReadHeader(BinaryReader br)
        {
            Hash = br.ReadUInt64();
            SizeFlags = br.ReadUInt32();
            Offset = br.ReadUInt32();

            Size = SizeFlags & 0x3FFFFFFF;//TODO: put this in the Size property itself?
        }

        public override string ToString()
        {
            return Name ?? Hash.ToString();
        }
    }

}
