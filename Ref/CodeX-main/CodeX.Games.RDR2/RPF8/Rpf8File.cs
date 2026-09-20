using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RPF8
{
    [TC(typeof(EXP))] public class Rpf8File : GameArchive
    {
        public long StartPos { get; set; }
        public uint Version { get; set; }
        public uint EntryCount { get; set; }
        public uint NamesLength { get; set; }
        public ushort DecryptionTag { get; set; }
        public ushort PlatformId { get; set; }
        public byte[] RsaSignature { get; set; }


        public Rpf8File(string fpath, string relpath) //for a ROOT filesystem RPF
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }
        public Rpf8File(string name, string path, long filesize) //for a child RPF
        {
            Name = name;
            Path = path.ToLowerInvariant();
            FilePath = path;
            Size = filesize;
        }





        private void ReadHeader(BinaryReader br)
        {
            StartPos = br.BaseStream.Position;

            Version = br.ReadUInt32(); //RPF Version - RDR3 should be 0x52504638 (1380992568)
            EntryCount = br.ReadUInt32(); //Number of Entries
            NamesLength = br.ReadUInt32();
            DecryptionTag = br.ReadUInt16();
            PlatformId = br.ReadUInt16();
            RsaSignature = br.ReadBytes(0x100);

            if (Version != 0x52504638)
            {
                var verbytes = BitConverter.GetBytes(Version); Array.Reverse(verbytes);
                var versionstr = BitConverter.ToString(verbytes);
                throw new Exception("Invalid RPF8 archive - found \"" + versionstr + "\" instead.");
            }

            byte[] entriesdata = br.ReadBytes((int)EntryCount * 24);
            entriesdata = Rpf8Crypto.DecryptCompressed(PlatformId, DecryptionTag, entriesdata);

            var entriesrdr = new BinaryReader(new MemoryStream(entriesdata));

            AllEntries = new List<GameArchiveEntry>();

            for (uint i = 0; i < EntryCount; i++)
            {
                var e = Rpf8Entry.ReadEntry(this, entriesrdr);

                AllEntries.Add(e);
            }

            CreateDirectories();
        }


        public void ReadStartupCache(BinaryReader br)
        {
            StartPos = br.ReadInt64();
            Version = br.ReadUInt32(); //RPF Version - RDR3 should be 0x52504638 (1380992568)
            EntryCount = br.ReadUInt32(); //Number of Entries
            NamesLength = br.ReadUInt32();
            DecryptionTag = br.ReadUInt16();
            PlatformId = br.ReadUInt16();
            RsaSignature = br.ReadBytes(0x100);
            AllEntries = new List<GameArchiveEntry>();
            var entrydict = new Dictionary<string, GameArchiveFileInfo>();
            for (int i = 0; i < EntryCount; i++)
            {
                var entry = Rpf8Entry.ReadEntry(this, br);
                AllEntries.Add(entry);
                if ((entry is GameArchiveFileInfo finfo) && (finfo.IsArchive))
                {
                    entrydict[finfo.Path.ToLowerInvariant()] = finfo;
                }
            }
            CreateDirectories();
            var childcount = br.ReadInt32();
            Children = new List<GameArchive>();
            for (int i = 0; i < childcount; i++)
            {
                var name = br.ReadStringNullTerminated();
                var path = Path + "\\" + br.ReadStringNullTerminated();
                var size = br.ReadInt64();
                var child = new Rpf8File(name, path, size);
                child.Parent = this;
                if (entrydict.TryGetValue(path.ToLowerInvariant(), out var pentry))
                {
                    child.ParentFileInfo = pentry;
                }
                else
                {
                    throw new Exception("Couldn't find entry for child RPF in startup cache. Possibly strings have changed?"); 
                }
                child.ReadStartupCache(br);
                Children.Add(child);
            }
        }
        public void WriteStartupCache(BinaryWriter bw)
        {
            bw.Write(StartPos);
            bw.Write(Version);
            bw.Write(EntryCount);
            bw.Write(NamesLength);
            bw.Write(DecryptionTag);
            bw.Write(PlatformId);
            bw.Write(RsaSignature);
            for (int i = 0; i < EntryCount; i++)
            {
                (AllEntries[i] as Rpf8Entry)?.Write(bw);
            }
            bw.Write(Children?.Count ?? 0);
            if (Children != null)
            {
                foreach (Rpf8File child in Children)
                {
                    bw.WriteStringNullTerminated(child.Name);
                    bw.WriteStringNullTerminated(child.Path.Replace(Path + "\\", ""));
                    bw.Write(child.Size);
                    child.WriteStartupCache(bw);
                }
            }
        }

        private void CreateDirectories()
        {
            // #TODORDR3: since RDR3 don't support folders, let's "create" them manually, using known names.
            // Also I don't really like how this code looks, performance probably very meh as well. (improved slightly by dexy)
            // Not to mention that dlcpacks folders hierarchy somehow broken :(
            Root = new Rpf8DirectoryEntry();
            Root.Archive = this;
            Root.Name = Name;
            Root.Path = Path;

            var dirs = new Dictionary<string, Rpf8DirectoryEntry>();
            dirs[Root.Path] = Root as Rpf8DirectoryEntry;

            foreach (var e in AllEntries)
            {
                var epath = e.Path;
                var sidx = epath.LastIndexOf('\\');
                var dirpath = (sidx >= 0) ? epath.Substring(0, sidx) : epath;
                if (dirs.TryGetValue(dirpath, out var foundDir))
                {
                    foundDir.Files.Add(e as Rpf8FileEntry);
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
                        curEntry = new Rpf8DirectoryEntry();
                        curEntry.Name = pathPart;
                        curEntry.Path = $"{dirEntry.Path}\\{pathPart}";
                        curEntry.Archive = e.Archive;
                        curEntry.Parent = dirEntry;
                        dirEntry.Directories.Add(curEntry);
                        dirs[curEntry.Path] = curEntry;
                    }

                    dirEntry = curEntry;
                }

                //if (e is Rpf8FileEntry fe)
                //{
                //    e.Path = dirEntry.Path + "\\" + e.Name;
                //}
                dirEntry.Files.Add(e as Rpf8FileEntry);
            }


        }


        public override void ReadStructure(BinaryReader br)
        {
            ReadHeader(br);


            Children = new List<GameArchive>();


            foreach (Rpf8Entry entry in AllEntries)
            {
                try
                {
                    if (entry is Rpf8BinaryFileEntry binentry)
                    {
                        string lname = binentry.NameLower;

                        if (lname.EndsWith(".rpf"))
                        {
                            //// #TODORDR3: can't read those RPFs for now, different key it seems?
                            //if (binentry.Path.Contains("x64\\levels\\rdr3\\script"))
                            //{
                            //    continue;
                            //}

                            //// #TODORDR3: very rough way to ignore outskirt entry that is not loaded by the game itself
                            //if (lname.StartsWith("out_") && lname.EndsWith("_05.rpf"))
                            //{
                            //    continue;
                            //}

                            br.BaseStream.Position = StartPos + ((long)binentry.Offset);

                            long l = binentry.GetFileSize();

                            var subfile = new Rpf8File(binentry.Name, binentry.Path, l);
                            subfile.Parent = this;
                            subfile.ParentFileInfo = binentry;

                            //Debug.WriteLine("Recursive scan " + lname);
                            subfile.ReadStructure(br);

                            Children.Add(subfile);
                        }
                    }
                }
                catch (Exception ex)
                {
                    var msg = entry.Path + ":\n" + ex.ToString();
                    //errorLog?.Invoke(msg);
                }
            }

        }
        public override bool EnsureEditable(Func<string, string, bool> confirm)
        {
            return true;
        }
        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(GetPhysicalFilePath())))
                {
                    if (f is Rpf8BinaryFileEntry bf)
                    {
                        return ExtractFileBinary(bf, br, compressed);
                    }
                    else if (f is Rpf8ResourceFileEntry rf)
                    {
                        return ExtractFileResource(rf, br, compressed);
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
        public byte[] ExtractFileBinary(Rpf8BinaryFileEntry entry, BinaryReader br, bool compressed = false)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset);

            long l = entry.GetFileSize();

            if (l > 0)
            {
                uint offset = 0;// 0x10;
                uint totlen = (uint)l - offset;

                byte[] tbytes = new byte[totlen];

                br.BaseStream.Position += offset;
                br.Read(tbytes, 0, (int)totlen);

                byte[] decr = Rpf8Crypto.DecryptDecompressed(PlatformId, entry, tbytes, entry.DecompressedSize, compressed);
                return decr;
            }

            return null;
        }
        public byte[] ExtractFileResource(Rpf8ResourceFileEntry entry, BinaryReader br, bool compressed = false)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset);

            if (entry.Size > 0)
            {
                int offset = 0x10;
                int totlen = (int)(entry.Size - offset);

                br.BaseStream.Position += offset;
                //byte[] hbytes = br.ReadBytes(offset);
                byte[] tbytes = br.ReadBytes(totlen);

                byte[] decr = Rpf8Crypto.DecryptDecompressed(PlatformId, entry, tbytes, entry.DecompressedSize, compressed);

                if (compressed)
                {
                    ////these 16 bytes are just "garbage" in the RPFs, but at runtime the game replaces it with
                    ////an RSC header including the virtual and physical flags and the resource ID/version.
                    ////For the game to load the file from outside an RPF, this header needs to be present,
                    ////since the game needs to know the ID and flags to be able to read the file.
                    //br.BaseStream.Position = StartPos + ((long)entry.Offset);
                    //byte[] hbytes = br.ReadBytes(16);
                    //var obytes = new byte[decr.Length + 16];
                    //Buffer.BlockCopy(hbytes, 0, obytes, 0, 16);
                    //Buffer.BlockCopy(decr, 0, obytes, 16, decr.Length);
                    //return obytes;
                    return entry.AddResourceHeader(decr);
                }

                return decr;
            }

            return null;
        }

    }
    [TC(typeof(EXP))] public abstract class Rpf8Entry : GameArchiveEntryBase, GameArchiveEntry
    {
        private string _Attributes;
        public override string Attributes
        {
            get
            {
                if (_Attributes == null)
                {
                    _Attributes = "";
                    if (this is Rpf8ResourceFileEntry)
                    {
                        var resf = this as Rpf8ResourceFileEntry;
                        _Attributes += "Resource [V." + resf.Version.ToString() + "]";
                    }
                    if (IsEncrypted)
                    {
                        if (_Attributes.Length > 0) _Attributes += ", ";
                        _Attributes += "Encrypted";
                    }
                }
                return _Attributes;
            }
        }

        public bool IsEncrypted { get; set; }
        public uint NameOffset { get; set; }


        public abstract void Read(BinaryReader r);
        public abstract void Write(BinaryWriter w);

        public static Rpf8Entry ReadEntry(GameArchive a, BinaryReader r)
        {
            var spos = r.BaseStream.Position;
            r.BaseStream.Position += 7;
            var flags = r.ReadByte(); // +7
            var isResource = ((flags >> 0) & 1) == 1;
            r.BaseStream.Position = spos;

            Rpf8FileEntry e;
            if (isResource)
            {
                e = new Rpf8ResourceFileEntry();
            }
            else
            {
                e = new Rpf8BinaryFileEntry();
            }
            e.Archive = a;
            e.Read(r);

            return e;
        }


        public override string ToString()
        {
            return Path;
        }
    }
    [TC(typeof(EXP))] public class Rpf8DirectoryEntry : Rpf8Entry, GameArchiveDirectory
    {
        //directory entries aren't actually stored in RPF8 file, so this is just a dummy placeholder

        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();

        public override void Read(BinaryReader r)
        {
        }
        public override void Write(BinaryWriter w)
        {
        }

        public override string ToString()
        {
            return "Directory: " + Path;
        }
    }
    [TC(typeof(EXP))] public abstract class Rpf8FileEntry : Rpf8Entry, GameArchiveFileInfo
    {
        public ulong Offset { get; set; }
        public bool IsArchive { get => NameLower?.EndsWith(".rpf") ?? false; }

        public JenkHash FileHash { get; set; }
        public byte EncryptionConfig { get; set; }
        public byte EncryptionKeyId { get; set; }
        public Rpf8FileExt FileExtId { get; set; }
        public byte Flags { get; set; }
        public ulong Data1 { get; set; }
        public uint VirtualFlags { get; set; }
        public uint PhysicalFlags { get; set; }

        public bool IsResource 
        {
            get => ((Flags >> 0) & 1) == 1;
            set => Flags = (byte)BitUtil.UpdateBit(Flags, 0, value); 
        }
        public bool IsSignatureProtected 
        { 
            get => ((Flags >> 1) & 1) == 1;
            set => Flags = (byte)BitUtil.UpdateBit(Flags, 1, value); 
        }
        public byte CompressorId
        {
            get => (byte)((Data1 >> 59) & 0x1F);
            set => Data1 = (Data1 & 0x7FFFFFFFFFFFFFF) | (((ulong)value & 0x1F) << 59);
        }

        public uint VirtualSize { get => VirtualFlags & 0xFFFFFFF0; }
        public uint PhysicalSize { get => PhysicalFlags & 0xFFFFFFF0; }
        public uint Version
        {
            get
            {
                var sv = VirtualFlags & 0xF;
                var gv = PhysicalFlags & 0xF;
                return (sv << 4) + gv;
            }
        }

        public uint DecompressedSize
        {
            get
            {
                if (IsResource) return VirtualSize + PhysicalSize;
                return VirtualFlags + PhysicalFlags;
            }
        }



        public override void Read(BinaryReader r)
        {
            FileHash = r.ReadUInt32(); // +0
            EncryptionConfig = r.ReadByte(); // +4
            EncryptionKeyId = r.ReadByte(); // +5
            FileExtId = (Rpf8FileExt)r.ReadByte(); // +6
            Flags = r.ReadByte(); // +7
            Data1 = r.ReadUInt64(); // +8
            VirtualFlags = r.ReadUInt32();
            PhysicalFlags = r.ReadUInt32();

            Size = (uint)((Data1 & 0xFFFFFFF) << 4);
            Offset = (((Data1 >> 28) & 0x7FFFFFFF) << 4);
            IsEncrypted = EncryptionKeyId != 0xFF;


            // TODO: GetFile* methods (path/name/ext) are bad...
            Path = GetFilePath();
            Name = System.IO.Path.GetFileName(Path);

            if (Archive != null)
            {
                Path = Archive.Path + "\\" + Path.Replace('/', '\\');
            }

        }
        public override void Write(BinaryWriter w)
        {
            w.Write(FileHash);
            w.Write(EncryptionConfig);
            w.Write(EncryptionKeyId);
            w.Write((byte)FileExtId);
            w.Write(Flags);
            w.Write(Data1);
            w.Write(VirtualFlags);
            w.Write(PhysicalFlags);
        }


        private string GetFilePath()
        {
            var name = JenkIndex.TryGetStringNoCollision(FileHash);
            if (name != string.Empty)
            {
                var idx = name.LastIndexOf('.');
                if (idx < 0)
                {
                    return name + "." + GetFileExtension();
                }
                return name;
            }
            return $"0x{FileHash.Hash:X}." + GetFileExtension();
        }
        private string GetFileExtension()
        {
            if (EncryptionConfig == 0 && FileExtId == 0 && EncryptionKeyId == 0xFF && CompressorId == 0 && !IsResource)
            {
                return "rpf";
            }
            else
            {
                var id = (byte)FileExtId;
                if (((id >= 1) && (id < 14)) || ((id >= 64) && (id < 88)))
                {
                    return FileExtId.ToString();
                }
                return "bin";
            }
        }

        public long GetFileSize()
        {
            return (Size == 0) ? (VirtualSize + PhysicalSize) : Size;
        }

    }
    [TC(typeof(EXP))] public class Rpf8BinaryFileEntry : Rpf8FileEntry
    {

        public override string ToString()
        {
            return "Binary file: " + Path;
        }
    }
    [TC(typeof(EXP))] public class Rpf8ResourceFileEntry : Rpf8FileEntry
    {

        public override string ToString()
        {
            return "Resource file: " + Path;
        }


        public static Rpf8ResourceFileEntry Create(ref byte[] data, uint ver)
        {
            var e = new Rpf8ResourceFileEntry();

            //hopefully this data has an RSC8 header...
            uint rsc8 = BitConverter.ToUInt32(data, 0);
            if (rsc8 == 0x38435352) //RSC8 header present!
            {
                int version = BitConverter.ToInt32(data, 4);//use this instead of what was given...?
                e.VirtualFlags = BitConverter.ToUInt32(data, 8);
                e.PhysicalFlags = BitConverter.ToUInt32(data, 12);
                e.CompressorId = (byte)(((version >> 8) & 0x1F) + 1);
                e.EncryptionKeyId = (byte)(((version >> 16) & 0xFF) - 1);
                if (data.Length > 16)
                {
                    int newlen = data.Length - 16; //trim the header from the data passed to the next step.
                    byte[] newdata = new byte[newlen];
                    Buffer.BlockCopy(data, 16, newdata, 0, newlen);
                    data = newdata;
                }
                //else
                //{
                //    data = null; //shouldn't happen... empty..
                //}
            }
            else
            {
                //direct load from file without the rpf header..
                //assume it's in resource meta format
                e.VirtualFlags = ((uint)data.Length & 0xFFFFFFF0) + ((ver>>4)&0xF);  //GetFlagsFromSize(data.Length, 0);
                e.PhysicalFlags = ver & 0xF;// GetFlagsFromSize(0, ver);
            }

            e.Name = "";
            e.IsResource = true;

            return e;
        }
        public byte[] AddResourceHeader(byte[] data)
        {
            return AddResourceHeader(data, Version, VirtualFlags, PhysicalFlags, CompressorId);
        }
        public static byte[] AddResourceHeader(byte[] data, uint version, uint virtualFlags, uint physicalFlags, byte compressorId)
        {
            if (data == null) return null;

            //u32 bits0 = GetResourceId();
            //u32 bits8 = ((GetCompressorId() - 1) & 0x1F) << 8;
            //u32 bits15 = IsSignatureProtected() << 15;
            //u32 bits16 = (GetEncryptionKeyId() + 1) << 16;

            byte[] newdata = new byte[data.Length + 16];
            byte[] h1 = BitConverter.GetBytes((uint)0x38435352);
            byte[] h2 = new byte[4]; //BitConverter.GetBytes(Version);
            byte[] h3 = BitConverter.GetBytes(virtualFlags);
            byte[] h4 = BitConverter.GetBytes(physicalFlags);
            h2[0] = (byte)version;//
            h2[1] = (byte)((compressorId - 1) & 0x1F);
            //h2[2] = (byte)(EncryptionKeyId + 1);//0 for not encrypted
            Buffer.BlockCopy(h1, 0, newdata, 0, 4);
            Buffer.BlockCopy(h2, 0, newdata, 4, 4);
            Buffer.BlockCopy(h3, 0, newdata, 8, 4);
            Buffer.BlockCopy(h4, 0, newdata, 12, 4);
            Buffer.BlockCopy(data, 0, newdata, 16, data.Length);
            return newdata;
        }

    }


    public enum Rpf8FileExt : byte
    {
        rpf = 0, 
        ymf = 1, 
        ydr = 2, 
        yft = 3, 
        ydd = 4, 
        ytd = 5, 
        ybn = 6, 
        ybd = 7, 
        ypd = 8, 
        ybs = 9, 
        ysd = 10, 
        ymt = 11, 
        ysc = 12, 
        ycs = 13,

        mrf = 64, 
        cut = 65, 
        gfx = 66, 
        ycd = 67, 
        yld = 68, 
        ypmd = 69, 
        ypm = 70, 
        yed = 71, 
        ypt = 72,
        ymap = 73, 
        ytyp = 74, 
        ych = 75, 
        yldb = 76, 
        yjd = 77, 
        yad = 78, 
        ynv = 79, 
        yhn = 80, 
        ypl = 81, 
        ynd = 82, 
        yvr = 83, 
        ywr = 84, 
        ynh = 85, 
        yfd = 86, 
        yas = 87,

    }


}
