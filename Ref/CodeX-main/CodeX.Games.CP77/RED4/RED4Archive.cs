using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.CP77.RED4
{
    //mostly derived from https://github.com/WolvenKit/WolvenKit


    public class RED4Archive : GameArchive
    {
        public static Encoding StringEncoding = Encoding.GetEncoding("ISO-8859-1");
        public const uint HeaderSize = 40;
        public const uint HeaderExtendedSize = 0xAC;
        public const uint MagicId = 0x52414452;//"RDAR"
        public const uint ExtendedMagicId = 0x4C585253;//"SRXL" - string file infos
        public uint Magic;
        public uint Version;
        public ulong IndexPosition;
        public uint IndexSize;
        public ulong DebugPosition;
        public uint DebugSize;
        public ulong FileSize;
        public uint FileInfosLength;
        public uint FileInfosMagic;
        public uint FileInfosVersion;
        public uint FileInfosSize;
        public uint FileInfosSizeZ;
        public uint FileInfosCount;
        public string[] FileInfos;
        public uint FileTableOffset;
        public uint FileTableSize;
        public ulong Crc;
        public uint FileEntryCount;
        public uint FileSegmentCount;
        public uint ResourceDependencyCount;
        public RED4FileSegment[] FileSegments;
        public FnvHash[] ResourceDependencies;


        public RED4Archive(string fpath, string relpath)
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }


        private void ReadHeader(BinaryReader br)
        {
            Magic = br.ReadUInt32();
            Version = br.ReadUInt32();
            IndexPosition = br.ReadUInt64();
            IndexSize = br.ReadUInt32();
            DebugPosition = br.ReadUInt64();
            DebugSize = br.ReadUInt32();
            FileSize = br.ReadUInt64();
            FileInfosLength = br.ReadUInt32();

            if (Magic != MagicId)
            { throw new Exception("Not a supported RED4 Archive. (Invalid Magic)"); }
        }
        private void ReadFileInfos(BinaryReader br, bool useHeaderExtendedSize = true)
        {
            if (FileInfosLength != 0)
            {
                //read string table
                if (useHeaderExtendedSize)
                {
                    br.BaseStream.Position = HeaderExtendedSize;
                }
                FileInfosMagic = br.ReadUInt32();
                if (FileInfosMagic != ExtendedMagicId)
                { throw new Exception("Not a supported RED4 Archive. (Invalid Extended Magic)"); }
                FileInfosVersion = br.ReadUInt32();
                FileInfosSize = br.ReadUInt32();
                FileInfosSizeZ = br.ReadUInt32();
                FileInfosCount = br.ReadUInt32();
                var data = br.ReadBytes((int)FileInfosSizeZ);
                if (FileInfosSize > FileInfosSizeZ) // buffer is compressed
                {
                    data = RED4Compression.DecompressOodle(data, (int)FileInfosSize);
                }
                else if (FileInfosSize < FileInfosSizeZ) // error // extract as .bin file?
                { throw new Exception("Not a supported RED4 Archive. (Decompression Error)"); }
                else
                { } // no compression
                using (var ms = new MemoryStream(data))
                {
                    var dr = new DataReader(ms);
                    FileInfos = new string[FileInfosCount];
                    for (var i = 0; i < FileInfosCount; i++)
                    {
                        var str = dr.ReadString(true, StringEncoding);
                        FileInfos[i] = str;
                        FnvIndex.Ensure(str, "CP77");
                    }
                }
            }
        }
        private void ReadEntries(BinaryReader br, bool useIndexPosition = true)
        {
            if (useIndexPosition)
            {
                br.BaseStream.Position = (long)IndexPosition;
            }

            FileTableOffset = br.ReadUInt32();
            FileTableSize = br.ReadUInt32();
            Crc = br.ReadUInt64();
            FileEntryCount = br.ReadUInt32();
            FileSegmentCount = br.ReadUInt32();
            ResourceDependencyCount = br.ReadUInt32();

            var entriesarr = new RED4FileEntry[FileEntryCount];
            for (int i = 0; i < FileEntryCount; i++)
            {
                var entry = new RED4FileEntry(this);
                entry.Read(br);
                entriesarr[i] = entry;
            }

            FileSegments = new RED4FileSegment[FileSegmentCount];
            for (int i = 0; i < FileSegmentCount; i++)
            {
                FileSegments[i].Read(br);
            }

            ResourceDependencies = new FnvHash[ResourceDependencyCount];
            for (int i = 0; i < ResourceDependencyCount; i++)
            {
                ResourceDependencies[i] = br.ReadUInt64();
            }



            //allocate the entries' sizes from their segments
            for (int i = 0; i < FileEntryCount; i++)
            {
                var entry = entriesarr[i];
                var ss = entry.SegmentsStart;
                var se = entry.SegmentsEnd;
                var size = 0u;
                var sizez = 0u;
                for (var s = ss; s < se; s++)
                {
                    if (s >= FileSegmentCount) break;
                    var seg = FileSegments[s];
                    size += seg.Size;
                    sizez += seg.ZSize;
                }
                entry.Size = size;
                entry.CompressedSize = sizez;
            }


            AllEntries = new List<GameArchiveEntry>();
            AllEntries.AddRange(entriesarr);



        }

        private void CreateDirectories()
        {
            Root = new RED4DirectoryEntry();
            Root.Archive = this;
            Root.Name = Name;
            Root.Path = Path;

            var dirs = new Dictionary<string, RED4DirectoryEntry>();
            dirs[Root.Path] = Root as RED4DirectoryEntry;

            foreach (var e in AllEntries)
            {
                var epath = e.Path;
                var sidx = epath.LastIndexOf('\\');
                var dirpath = (sidx >= 0) ? epath.Substring(0, sidx) : epath;
                if (dirs.TryGetValue(dirpath, out var foundDir))
                {
                    foundDir.Files.Add(e as RED4FileEntry);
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
                        curEntry = new RED4DirectoryEntry();
                        curEntry.Name = pathPart;
                        curEntry.Path = $"{dirEntry.Path}\\{pathPart}";
                        curEntry.Archive = e.Archive;
                        curEntry.Parent = dirEntry;
                        dirEntry.Directories.Add(curEntry);
                        dirs[curEntry.Path] = curEntry;
                    }
                    dirEntry = curEntry;
                }

                dirEntry.Files.Add(e as RED4FileEntry);
            }

        }


        private void WriteHeader(BinaryWriter bw)
        {
            bw.Write(Magic);
            bw.Write(Version);
            bw.Write(IndexPosition);
            bw.Write(IndexSize);
            bw.Write(DebugPosition);
            bw.Write(DebugSize);
            bw.Write(FileSize);
            bw.Write(FileInfosLength);
        }
        private void WriteFileInfos(BinaryWriter bw, bool compress = true)
        {
            if (FileInfosLength != 0)
            {
                byte[] data;
                using (var ms = new MemoryStream())
                {
                    var dw = new DataWriter(ms);
                    for (var i = 0; i < FileInfosCount; i++)
                    {
                        dw.Write(FileInfos[i], true);
                    }
                    data = new byte[ms.Length];
                    ms.Position = 0;
                    ms.Read(data, 0, data.Length);
                    FileInfosSize = (uint)data.Length;
                }

                if (compress)
                {
                    //data = RED4Compression.CompressOodle(data);
                    //FileInfosSizeZ = data.Length;
                    throw new Exception("TODO: compress file infos!");
                }

                //write string table
                bw.Write(ExtendedMagicId);
                bw.Write(FileInfosVersion);
                bw.Write(FileInfosSize);
                bw.Write(compress ? FileInfosSize : FileInfosSizeZ);
                bw.Write(FileInfosCount);
                bw.Write(data);
            }
        }
        private void WriteEntries(BinaryWriter bw)
        {
            bw.Write(FileTableOffset);
            bw.Write(FileTableSize);
            bw.Write(Crc);
            bw.Write(FileEntryCount);
            bw.Write(FileSegmentCount);
            bw.Write(ResourceDependencyCount);

            for (int i = 0; i < FileEntryCount; i++)
            {
                var entry = AllEntries[i] as RED4FileEntry;
                entry.Write(bw);
            }

            for (int i = 0; i < FileSegmentCount; i++)
            {
                FileSegments[i].Write(bw); //TODO: update segments from entries
            }

            for (int i = 0; i < ResourceDependencyCount; i++)
            {
                bw.Write(ResourceDependencies[i]); //TODO: update dependencies
            }

        }




        public void ReadStartupCache(BinaryReader br)
        {
            ReadHeader(br);
            ReadFileInfos(br, false);
            ReadEntries(br, false);
            CreateDirectories();
        }
        public void WriteStartupCache(BinaryWriter bw)
        {
            WriteHeader(bw);
            WriteFileInfos(bw, false);
            WriteEntries(bw);
        }



        public override void ReadStructure(BinaryReader br)
        {
            ReadHeader(br);
            ReadFileInfos(br);
            ReadEntries(br);

            CreateDirectories();

        }
        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(FilePath)))
                {
                    if (f is RED4FileEntry fe)
                    {
                        var totsize = fe.Size;
                        var ss = fe.SegmentsStart;
                        var se = fe.SegmentsEnd;
                        byte[] buffer = null;
                        if (se > ss + 1)
                        {
                            buffer = new byte[totsize];
                        }
                        var so = 0;
                        for (var s = ss; s < se; s++)
                        {
                            if (s >= FileSegmentCount) break;
                            var seg = FileSegments[s];
                            br.BaseStream.Seek((long)seg.Offset, SeekOrigin.Begin);
                            var iscomp = false;
                            var zsize = (int)seg.ZSize;
                            var size = (int)seg.Size;
                            if (size != zsize)
                            {
                                var kark = br.ReadUInt32();
                                var leng = br.ReadUInt32();
                                if (kark == 0x4b52414b)
                                {
                                    iscomp = true;
                                    size = (int)leng;
                                }
                                else
                                { }//this really shouldn't happen
                                zsize = zsize - 8;
                            }
                            if (iscomp)
                            {
                                var comp = br.ReadBytes(zsize);
                                var deco = RED4Compression.DecompressOodle(comp, size);
                                if (buffer == null) return deco;
                                Buffer.BlockCopy(deco, 0, buffer, so, size);
                            }
                            else
                            {
                                if (buffer == null) buffer = new byte[totsize];
                                br.Read(buffer, so, zsize);
                            }
                            so += size;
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
        public override bool EnsureEditable(Func<string, string, bool> confirm)
        {
            throw new NotImplementedException();
        }

    }


    [TC(typeof(EXP))] public class RED4DirectoryEntry : GameArchiveEntryBase, GameArchiveDirectory
    {
        //directory entries aren't actually stored in RED4 file, so this is just a dummy placeholder

        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();
        
        public override string ToString()
        {
            return "Directory: " + Path;
        }
    }

    [TC(typeof(EXP))] public class RED4FileEntry : GameArchiveEntryBase, GameArchiveFileInfo
    {
        public bool IsArchive => false;

        public FnvHash NameHash64;
        public DateTime Timestamp;
        public uint NumInlineBufferSegments;
        public uint SegmentsStart;
        public uint SegmentsEnd;
        public uint ResourceDependenciesStart;
        public uint ResourceDependenciesEnd;
        public RED4SHA1Hash SHA1Hash;

        public long CompressedSize;

        private string _Attributes;
        public override string Attributes
        {
            get
            {
                if (_Attributes == null)
                {
                    _Attributes = "";
                    if (Size != CompressedSize)
                    {
                        _Attributes += "Compressed";
                    }
                }
                return _Attributes;
            }
        }


        public RED4FileEntry() { }
        public RED4FileEntry(RED4Archive arch)
        {
            Archive = arch;
            //Path = arch.Path + "\\" + Name;
        }

        public void Read(BinaryReader br)
        {
            NameHash64 = br.ReadUInt64();
            Timestamp = DateTime.FromFileTime(br.ReadInt64());
            NumInlineBufferSegments = br.ReadUInt32();
            SegmentsStart = br.ReadUInt32();
            SegmentsEnd = br.ReadUInt32();
            ResourceDependenciesStart = br.ReadUInt32();
            ResourceDependenciesEnd = br.ReadUInt32();
            SHA1Hash.Read(br);

            Path = (Archive?.Path ?? "") + "\\" + NameHash64.ToString();
            Name = System.IO.Path.GetFileName(Path);
        }
        public void Write(BinaryWriter bw)
        {
            bw.Write(NameHash64);
            bw.Write(Timestamp.ToFileTime());
            bw.Write(NumInlineBufferSegments);
            bw.Write(SegmentsStart);
            bw.Write(SegmentsEnd);
            bw.Write(ResourceDependenciesStart);
            bw.Write(ResourceDependenciesEnd);
            SHA1Hash.Write(bw);
        }

    }


    public struct RED4FileSegment
    {
        public ulong Offset;
        public uint ZSize;
        public uint Size;

        public void Read(BinaryReader br)
        {
            Offset = br.ReadUInt64();
            ZSize = br.ReadUInt32();
            Size = br.ReadUInt32();
        }
        public void Write(BinaryWriter bw)
        {
            bw.Write(Offset);
            bw.Write(ZSize);
            bw.Write(Size);
        }

        public override string ToString()
        {
            return $"{Offset}: {ZSize}, {Size}";
        }
    }

    public struct RED4SHA1Hash
    {
        public uint V0;
        public uint V1;
        public uint V2;
        public uint V3;
        public uint V4;

        public void Read(BinaryReader br)
        {
            V0 = br.ReadUInt32();
            V1 = br.ReadUInt32();
            V2 = br.ReadUInt32();
            V3 = br.ReadUInt32();
            V4 = br.ReadUInt32();
        }
        public void Write(BinaryWriter bw)
        {
            bw.Write(V0);
            bw.Write(V1);
            bw.Write(V2);
            bw.Write(V3);
            bw.Write(V4);
        }
    }

}
