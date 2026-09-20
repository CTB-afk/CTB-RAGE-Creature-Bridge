using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using TC = System.ComponentModel.TypeConverterAttribute;
using static CodeX.Core.Utilities.DDSIO;

// Thanks to https://github.com/AlexxEG/BSA_Browser

namespace CodeX.Games.FO4.BA2
{
    public class Ba2File : GameArchive
    {
        public long StartPos { get; set; }
        public uint Magic { get; set; }//0x58445442 - BSA0
        public uint Version { get; set; }
        public Ba2ContentType ContentType { get; set; }
        public uint FileCount { get; set; }
        public ulong FileNamesOffset { get; set; }

        public Ba2File(string fpath, string relpath)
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
            ContentType = (Ba2ContentType)br.ReadUInt32();
            FileCount = br.ReadUInt32();
            FileNamesOffset = br.ReadUInt64();

            if (Magic != 0x58445442)
            { throw new Exception("Invalid BA2 archive!"); }

            AllEntries = new List<GameArchiveEntry>();

            for (int i = 0; i < FileCount; i++)
            {
                switch (ContentType)
                {
                    case Ba2ContentType.General:
                    {
                        var entry = new Ba2FileEntry(this);
                        entry.ReadHeader(br);

                        AllEntries.Add(entry);
                        break;
                    }
                    case Ba2ContentType.Texture:
                    {
                        var entry = new Ba2TextureEntry(this);
                        entry.ReadHeader(br);

                        AllEntries.Add(entry);
                        break;
                    }
                    default: throw new Exception("Invalid archive");
                }
            }
  
            if (FileNamesOffset > 0)
            {
                br.BaseStream.Position = (long)FileNamesOffset;

                for (int i = 0; i < FileCount; i++)
                {
                    var length = br.ReadUInt16();
                    var bytes = br.ReadBytes(length);

                    // #TODOFO4: we're lowercasing paths because Bethesda is very
                    // inconsistent in casing, need to properly sort this out...
                    var fullPath = Encoding.ASCII.GetString(bytes).ToLower();

                    AllEntries[i].Name = System.IO.Path.GetFileName(fullPath);
                    AllEntries[i].Path = System.IO.Path.Combine(Path, fullPath);
                }
            }

            CreateDirectories();
        }

        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(GetPhysicalFilePath())))
                {
                    if (f is Ba2FileEntry bf)
                    {
                        if (bf.Size == 0) return new byte[0];
                        br.BaseStream.Position = StartPos + (long)bf.Offset;

                        var data = br.ReadBytes((int)bf.Size);

                        if (bf.IsCompressed)
                        {
                            data = BufferUtil.Decompress(data, 2);
                        }

                        return data;
                    }
                    else if (f is Ba2TextureEntry tf)
                    {
                        var ms = new MemoryStream();
                        BinaryWriter bw = new BinaryWriter(ms);

                        TexMetadata meta = tf.GetTexMetadata();
                        if (!DXTex._EncodeDDSHeader(meta, 0, bw, out int required))
                        {
                            throw new Exception("Couldn't make DDS header");
                        }

                        foreach (var chunk in tf.Chunks)
                        {
                            br.BaseStream.Position = StartPos + (long)chunk.Offset;

                            var length = chunk.IsCompressed ? chunk.PackSize : chunk.FullSize;
                            var chunkData = br.ReadBytes((int)length);

                            if (chunk.IsCompressed)
                            {
                                chunkData = BufferUtil.Decompress(chunkData, 2);
                            }

                            bw.Write(chunkData);
                        }

                        var data = ms.ToArray();

                        bw.Close();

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

        private void CreateDirectories()
        {
            // #TODOFO4: nasty copy-paste from CodeX.Games.RDR2
            Root = new Ba2DirectoryEntry
            {
                Archive = this,
                Name = Name,
                Path = Path
            };

            var dirs = new Dictionary<string, Ba2DirectoryEntry>();
            dirs[Root.Path] = Root as Ba2DirectoryEntry;

            foreach (var e in AllEntries)
            {
                var epath = e.Path;
                var sidx = epath.LastIndexOf('\\');
                var dirpath = (sidx >= 0) ? epath.Substring(0, sidx) : epath;

                if (dirs.TryGetValue(dirpath, out var foundDir))
                {
                    if (e is Ba2FileEntry fe)
                    {
                        foundDir.Files.Add(fe);
                    }
                    else if (e is Ba2TextureEntry te)
                    {
                        foundDir.Files.Add(te);
                    }
                    else
                    {
                        throw new Exception("Invalid entry or failed to cast!");
                    }

                    continue;
                }

                var targetPath = epath.Substring(Path.Length + 1);
                var pathParts = targetPath.Split('\\');
                var dirEntry = Root;
                var fullPath = Path;

                for (int i = 0; i < pathParts.Length - 1; i++)
                {
                    var pathPart = pathParts[i];
                    fullPath = $"{fullPath}\\{pathPart}";
                    if (dirs.TryGetValue(fullPath, out var curEntry) == false)
                    {
                        curEntry = new Ba2DirectoryEntry
                        {
                            Name = pathPart,
                            Path = $"{dirEntry.Path}\\{pathPart}",
                            Archive = e.Archive,
                            Parent = dirEntry
                        };

                        dirEntry.Directories.Add(curEntry);
                        dirs[curEntry.Path] = curEntry;
                    }

                    dirEntry = curEntry;
                }

                {
                    if (e is Ba2FileEntry fe)
                    {
                        dirEntry.Files.Add(fe);
                    }
                    else if (e is Ba2TextureEntry te)
                    {
                        dirEntry.Files.Add(te);
                    }
                    else
                    {
                        throw new Exception("Invalid entry or failed to cast!");
                    }
                }
            }
        }
    }

    [Flags] public enum Ba2ContentType : uint
    {
        General = 0x4C524E47, //'GNRL'
        Texture = 0x30315844, //'DX10'
    }

    [TC(typeof(EXP))] public class Ba2DirectoryEntry : GameArchiveDirectory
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

        public override string ToString()
        {
            return Name;
        }
    }

    [TC(typeof(EXP))] public class Ba2FileEntry : GameArchiveFileInfo
    {
        public bool IsArchive => false;
        public GameArchive Archive { get; set; }
        public long Size { get; set; }
        public GameArchiveDirectory Parent { get; set; }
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

        public uint Hash { get; set; }
        public string Extension { get; set; }
        public uint DirHash { get; set; }
        public uint Flags { get; set; }
        public ulong Offset { get; set; }
        public uint UncompressedSize { get; set; }
        public uint Padding { get; set; } //'BAADF00D'
        public bool IsCompressed { get; set; }

        public Ba2FileEntry(Ba2File arch)
        {
            Archive = arch;
        }

        public void ReadHeader(BinaryReader br)
        {
            Hash = br.ReadUInt32();
            Extension = Encoding.ASCII.GetString(br.ReadBytes(4));
            DirHash = br.ReadUInt32();
            Flags = br.ReadUInt32();
            Offset = br.ReadUInt64();
            Size = br.ReadUInt32();
            UncompressedSize = br.ReadUInt32();
            Padding = br.ReadUInt32();

            if (Size != 0)
            {
                IsCompressed = true;
            }
            else
            {
                IsCompressed = false;
                Size = UncompressedSize;
            }

            if (Padding != 0xBAADF00D) throw new Exception("Padding is should be 'BAADF00D'");
        }

        public override string ToString()
        {
            return $"{Name ?? Hash.ToString()}";
        }
    }

    [TC(typeof(EXP))] public class Ba2TextureEntry : GameArchiveFileInfo
    {
        public bool IsArchive => false;
        public bool IsCompressed { get; set; } = false;
        public GameArchive Archive { get; set; }
        public long Size { get; set; }
        public GameArchiveDirectory Parent { get; set; }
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

        public uint Hash { get; set; }
        public string Extension { get; set; }
        public uint DirHash { get; set; }
        public byte Unk1 { get; set; }
        public byte ChunksCount { get; set; }
        public ushort ChunkHdrLen { get; set; }
        public ushort Height { get; set; }
        public ushort Width { get; set; }
        public byte NumMips { get; set; }
        public DXGI_FORMAT Format { get; set; }
        public byte IsCubemap { get; set; }
        public byte TileMode { get; set; }

        public List<Ba2TextureChunk> Chunks { get; set; }

        public Ba2TextureEntry(Ba2File arch)
        {
            Archive = arch;
        }

        public void ReadHeader(BinaryReader br)
        {
            Hash = br.ReadUInt32();
            Extension = Encoding.ASCII.GetString(br.ReadBytes(4));
            DirHash = br.ReadUInt32();
            Unk1 = br.ReadByte();
            ChunksCount = br.ReadByte();
            ChunkHdrLen = br.ReadUInt16();
            Height = br.ReadUInt16();
            Width = br.ReadUInt16();
            NumMips = br.ReadByte();
            Format = (DXGI_FORMAT)br.ReadByte();
            IsCubemap = br.ReadByte();
            TileMode = br.ReadByte();

            Chunks = new List<Ba2TextureChunk>(ChunksCount);

            for (int i = 0; i < ChunksCount; i++)
            {
                var chunk = new Ba2TextureChunk(this);
                chunk.Read(br);

                Chunks.Add(chunk);
            }

            CalculateSize();
        }

        public TexMetadata GetTexMetadata()
        {
            TexMetadata meta = new TexMetadata
            {
                width = Width,
                height = Height,
                depth = 1,
                arraySize = 1,
                mipLevels = (byte)Chunks[ChunksCount - 1].EndMip,
                miscFlags = 0,
                miscFlags2 = 0,
                format = Format,
                dimension = TEX_DIMENSION.TEX_DIMENSION_TEXTURE2D
            };

            return meta;
        }

        public override string ToString()
        {
            return $"{Name ?? Hash.ToString()}";
        }

        private void CalculateSize()
        {
            long size = 4 + (9 * 4) + (8 * 4) + (14 * 4);

            switch (Format)
            {
                case DXGI_FORMAT.DXGI_FORMAT_BC1_UNORM_SRGB:
                case DXGI_FORMAT.DXGI_FORMAT_BC3_UNORM_SRGB:
                case DXGI_FORMAT.DXGI_FORMAT_BC4_UNORM:
                case DXGI_FORMAT.DXGI_FORMAT_BC5_SNORM:
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM:
                case DXGI_FORMAT.DXGI_FORMAT_BC7_UNORM_SRGB:
                    size += 5 * 4; // DDS_HEADER_DXT10
                    break;
            }

            foreach (var chunk in Chunks)
            {
                size += chunk.IsCompressed ? chunk.PackSize : chunk.FullSize;
            }

            // Size still looks weird...
            Size = size;
        }
    }

    [TC(typeof(EXP))] public class Ba2TextureChunk
    {
        public Ba2TextureEntry Entry { get; set; }
        public bool IsCompressed { get; set; }

        public ulong Offset { get; set; }
        public uint PackSize { get; set; }
        public uint FullSize { get; set; }
        public ushort StartMip { get; set; }
        public ushort EndMip { get; set; }
        public uint Padding { get; set; } //'BAADF00D'

        public Ba2TextureChunk(Ba2TextureEntry entry)
        {
            Entry = entry;
        }

        public void Read(BinaryReader br)
        {
            Offset = br.ReadUInt64();
            PackSize = br.ReadUInt32();
            FullSize = br.ReadUInt32();
            StartMip = br.ReadUInt16();
            EndMip = br.ReadUInt16();
            Padding = br.ReadUInt32();

            if (Padding != 0xBAADF00D) throw new Exception("Padding is should be 'BAADF00D'");

            IsCompressed = PackSize != 0;
        }

        public void Write(BinaryWriter bw)
        {
            bw.Write(Offset);
            bw.Write(PackSize);
            bw.Write(FullSize);
            bw.Write(StartMip);
            bw.Write(EndMip);
            bw.Write(Padding);
        }
    }
}
