using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.TES5.BSA5
{
    public class Bsa5File : GameArchive
    {
        public long StartPos { get; set; }
        public uint Magic { get; set; }//0x00415342 - BSA0
        public uint Version { get; set; }//105 (or 104)
        public uint DirsOffset { get; set; }
        public Bsa5ArchiveFlags Flags { get; set; }
        public uint DirCount { get; set; }
        public uint FileCount { get; set; }
        public uint DirNamesLength { get; set; }
        public uint FileNamesLength { get; set; }
        public Bsa5ContentTypes ContentTypes { get; set; }
        public ushort ExtraFlags { get; set; }//?
        public bool FilesCompressed;

        public Bsa5File(string fpath, string relpath)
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
            Flags = (Bsa5ArchiveFlags)br.ReadUInt32();
            DirCount = br.ReadUInt32();
            FileCount = br.ReadUInt32();
            DirNamesLength = br.ReadUInt32();
            FileNamesLength = br.ReadUInt32();
            ContentTypes = (Bsa5ContentTypes)br.ReadUInt16();
            ExtraFlags = br.ReadUInt16();

            if (br.BaseStream.Position != DirsOffset)
            { }//no hits
            if (Magic != 0x00415342)
            { throw new Exception("Invalid BSA archive!"); }
            if (ExtraFlags != 0)
            { }//what's this then?

            FilesCompressed = (Flags & Bsa5ArchiveFlags.FilesCompressed) != 0;

            AllEntries = new List<GameArchiveEntry>();
            br.BaseStream.Position = DirsOffset;
            var dirs = new List<Bsa5DirectoryEntry>();
            for (int i = 0; i < DirCount; i++)
            {
                var dir = new Bsa5DirectoryEntry();
                dir.Archive = this;
                dir.Version = Version;
                dir.ReadHeader(br);
                dirs.Add(dir);
            }
            if ((Flags & Bsa5ArchiveFlags.HasFolderNames) != 0)
            {
                for (int i = 0; i < DirCount; i++) dirs[i].ReadNameAndFiles(br);
            }
            else
            {
                for (int i = 0; i < DirCount; i++) dirs[i].ReadFiles(br);
            }
            if ((Flags & Bsa5ArchiveFlags.HasFileNames) != 0)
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

            Root = new Bsa5DirectoryEntry();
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
                        partdir = new Bsa5DirectoryEntry();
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

                var exdir = p.Directories.Find(d => (d.NameLower == dir.NameLower)) as Bsa5DirectoryEntry;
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
                    if (f is Bsa5FileEntry bf)
                    {
                        br.BaseStream.Position = StartPos + bf.Offset;
                        if (bf.Size == 0) return new byte[0];
                        var data = br.ReadBytes((int)bf.Size);
                        var comp = FilesCompressed ^ bf.InvertCompression;
                        if (comp)
                        {
                            var offset = 0;
                            if ((Flags & Bsa5ArchiveFlags.EmbedFileNames) != 0)
                            {
                                var pathlen = data[0];
                                var path = Encoding.ASCII.GetString(data, 1, pathlen);
                                offset = pathlen + 1;
                            }
                            var len = BufferUtil.ReadUint(data, offset + 0);
                            if (len == 0) return new byte[0];
                            if (Version == 105)
                            {
                                var newdata = Lz4Block.Decompress(data, offset + 4, len);
                                if (newdata.Length < len)
                                { }
                                data = newdata;
                            }
                            else
                            {
                                data = BufferUtil.Decompress(data, 4);
                            }
                            //if (data.Length != len)
                            //{ }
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

    
    [Flags] public enum Bsa5ArchiveFlags : uint
    {
        HasFolderNames = 0x1,
        HasFileNames = 0x2,
        FilesCompressed = 0x4,
        RetainFolderNames = 0x8,
        RetainFileNames = 0x10,
        RetainFileNameOffsets = 0x20,
        BigEndian = 0x40,
        RetainStrings = 0x80,
        EmbedFileNames = 0x100,
        XMemCompression = 0x200,
    }
    [Flags] public enum Bsa5ContentTypes : ushort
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



    [TC(typeof(EXP))] public class Bsa5DirectoryEntry : GameArchiveDirectory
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

        public uint Version { get; set; }
        public BsaHash Hash { get; set; }
        public uint FileCount { get; set; }
        public uint Padding1 { get; set; }
        public uint Offset { get; set; }
        public uint Padding2 { get; set; }
        public string NamePath { get; set; }


        public void ReadHeader(BinaryReader br)
        {
            Hash = br.ReadUInt64();
            FileCount = br.ReadUInt32();
            if (Version == 105)
            {
                Padding1 = br.ReadUInt32();
                Offset = br.ReadUInt32();
                Padding2 = br.ReadUInt32();
            }
            else
            {
                Offset = br.ReadUInt32();
            }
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
                var f = new Bsa5FileEntry();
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
    [TC(typeof(EXP))] public class Bsa5FileEntry : GameArchiveFileInfo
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
        public bool IsCompressed => ((Archive as Bsa5File)?.FilesCompressed ?? false) ^ InvertCompression;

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
