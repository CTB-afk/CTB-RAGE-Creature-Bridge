using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.MP3.RPF4
{

    [TC(typeof(EXP))]
    public class Rpf4File : GameArchive
    {
        public long StartPos { get; set; } //this archive's offset in the physical file (nonzero for child archives)
        public uint Version { get; set; } //header data
        public uint EntriesLength { get; set; } //header data
        public uint EntryCount { get; set; } //header data
        public uint Unknown { get; set; } //header data
        public Rpf4Encryption Encryption { get; set; } //header data

        public Rpf4File(string fpath, string relpath) //for a ROOT filesystem RPF
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }
        public Rpf4File(string name, string path, long filesize) //for a child RPF
        {
            Name = name;
            Path = path.ToLowerInvariant();
            FilePath = path;
            Size = filesize;
        }

        private void ReadHeader(BinaryReader br)
        {
            StartPos = br.BaseStream.Position;
            Version = br.ReadUInt32(); //RPF Version - MP3 should be 0x52504634 (1380992564)
            EntriesLength = br.ReadUInt32(); //Number of Entries
            EntryCount = br.ReadUInt32(); //Number of Entries
            Unknown = br.ReadUInt32();
            Encryption = (Rpf4Encryption)br.ReadUInt32();

            if (Version != 0x34465052)
            {
                var verbytes = BitConverter.GetBytes(Version); Array.Reverse(verbytes);
                var versionstr = BitConverter.ToString(verbytes);
                throw new Exception("Invalid RPF4 archive - found \"" + versionstr + "\" instead.");
            }

            br.BaseStream.Seek(0x800, SeekOrigin.Begin);

            byte[] entriesdata = br.ReadBytes((int)EntryCount * 16); //4x uints each
            byte[] namesdata = br.ReadBytes((int)EntriesLength - (int)EntryCount * 16);

            switch (Encryption)
            {
                case Rpf4Encryption.NONE: //no encryption
                case Rpf4Encryption.OPEN: //OpenIV style RPF with unencrypted TOC
                    break;
                case Rpf4Encryption.AES_DEFAULT:
                case Rpf4Encryption.AES_PLATFORM:
                    entriesdata = Rpf4Crypto.DecryptAES(entriesdata, Encryption);
                    namesdata = Rpf4Crypto.DecryptAES(namesdata, Encryption);
                    break;
                default:
                    throw new Exception("Unknown encryption!");
            }

            var entriesrdr = new BinaryReader(new MemoryStream(entriesdata));
            var namesrdr = new BinaryReader(new MemoryStream(namesdata));
            AllEntries = new List<GameArchiveEntry>();

            for (uint i = 0; i < EntryCount; i++)
            {
                var e = Rpf4Entry.ReadEntry(this, entriesrdr);

                namesrdr.BaseStream.Position = e.NameOffset;
                e.Name = namesrdr.ReadStringNullTerminated();
                AllEntries.Add(e);
            }

            for (int i = 0; i < AllEntries.Count; i++) //moved this to a second loop to try and improve read speed for mechanical drives
            {
                var e = AllEntries[i];
                if (e is Rpf4ResourceFileEntry rfe)
                {
                    rfe.IsEncrypted = false;

                    //There are sometimes resources with length=0xffffff which actually means length >= 0xffffff
                    //So have to look up the real size from the file itself.. this is probably very bad for mechanical drives
                    if (rfe.Size == 0xFFFFFF)
                    {
                        long opos = br.BaseStream.Position;
                        br.BaseStream.Position = StartPos + ((long)rfe.Offset * 8); //need to use the base offset!!
                        var buf = br.ReadBytes(16);
                        rfe.Size = ((uint)buf[7] << 0) | ((uint)buf[14] << 8) | ((uint)buf[5] << 16) | ((uint)buf[2] << 24); //whyy R*
                        br.BaseStream.Position = opos;
                    }
                }
            }
            CreateDirectories();
        }

        private void WriteHeader(BinaryWriter bw)
        {
            var namesdata = GetHeaderNamesData();
            Unknown = (uint)namesdata.Length;

            //ensure there's enough space for the new header, move things if necessary
            var headersize = GetHeaderBlockCount() * 8;
            EnsureSpace(bw, null, headersize);

            //entries may have been updated, so need to do this after ensuring header space
            var entriesdata = GetHeaderEntriesData();

            //FileSize = ... //need to make sure this is updated for NG encryption...
            switch (Encryption)
            {
                case Rpf4Encryption.NONE: //no encryption
                case Rpf4Encryption.OPEN: //OpenIV style RPF with unencrypted TOC
                    break;
                case Rpf4Encryption.AES_DEFAULT:
                case Rpf4Encryption.AES_PLATFORM:
                    entriesdata = Rpf4Crypto.EncryptAES(entriesdata, Encryption);
                    namesdata = Rpf4Crypto.EncryptAES(namesdata, Encryption);
                    break;
                default:
                    throw new Exception("Unknown encryption!");
            }

            //Now there's enough space, it's safe to write the header data...
            bw.BaseStream.Position = StartPos;
            bw.Write(Version);
            bw.Write(EntryCount);
            bw.Write(Unknown);
            bw.Write((uint)Encryption);
            bw.Write(entriesdata);
            bw.Write(namesdata);

            WritePadding(bw.BaseStream, StartPos + headersize); //Makes sure the actual file can grow...
        }

        public void ReadStartupCache(BinaryReader br)
        {
            StartPos = br.ReadInt64();
            Version = br.ReadUInt32(); //RPF Version - RDR3 should be 0x52504638 (1380992568)
            EntryCount = br.ReadUInt32(); //Number of Entries
            Unknown = br.ReadUInt32();
            Encryption = (Rpf4Encryption)br.ReadUInt32();

            AllEntries = new List<GameArchiveEntry>();
            var entrydict = new Dictionary<string, GameArchiveFileInfo>();
            for (int i = 0; i < EntryCount; i++)
            {
                var name = br.ReadStringNullTerminated();
                var size = br.ReadUInt32();
                var entry = Rpf4Entry.ReadEntry(this, br);
                entry.Name = name;
                entry.Size = size;
                AllEntries.Add(entry);
            }
            CreateDirectories();
            foreach (var entry in AllEntries)
            {
                if ((entry is GameArchiveFileInfo finfo) && (finfo.IsArchive))
                {
                    entrydict[finfo.Path.ToLowerInvariant()] = finfo;
                }
            }
            var childcount = br.ReadInt32();
            Children = new List<GameArchive>();

            for (int i = 0; i < childcount; i++)
            {
                var name = br.ReadStringNullTerminated();
                var path = Path + "\\" + br.ReadStringNullTerminated();
                var size = br.ReadInt64();
                var child = new Rpf4File(name, path, size);
                child.Parent = this;

                if (entrydict.TryGetValue(path.ToLowerInvariant(), out var pentry))
                {
                    child.ParentFileInfo = pentry;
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
            bw.Write(Unknown);
            bw.Write((uint)Encryption);

            for (int i = 0; i < EntryCount; i++)
            {
                var entry = AllEntries[i] as Rpf4Entry;
                if (entry != null)
                {
                    bw.WriteStringNullTerminated(entry.Name);
                    bw.Write((uint)entry.Size);
                    entry.Write(bw);
                }
            }

            bw.Write(Children?.Count ?? 0);
            if (Children != null)
            {
                foreach (Rpf4File child in Children)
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
            var r = (Rpf4DirectoryEntry)AllEntries[0];
            Root = r;
            Root.Path = Path.ToLowerInvariant();// + "\\" + Root.Name;
            var stack = new Stack<Rpf4DirectoryEntry>();
            stack.Push(r);
            while (stack.Count > 0)
            {
                var item = stack.Pop();

                int starti = (int)item.EntriesIndex;
                int endi = (int)(item.EntriesIndex + item.EntriesCount);

                for (int i = starti; i < endi; i++)
                {
                    var e = AllEntries[i];
                    e.Parent = item;
                    if (e is Rpf4DirectoryEntry rde)
                    {
                        rde.Path = item.Path + "\\" + rde.NameLower;
                        item.Directories.Add(rde);
                        stack.Push(rde);
                    }
                    else if (e is Rpf4FileEntry rfe)
                    {
                        rfe.Path = item.Path + "\\" + rfe.NameLower;
                        item.Files.Add(rfe);
                    }
                }
            }

        }



        public override void ReadStructure(BinaryReader br)
        {
            ReadHeader(br);

            Children = new List<GameArchive>();

            foreach (Rpf4Entry entry in AllEntries)
            {
                try
                {
                    if (entry is Rpf4BinaryFileEntry binentry)
                    {
                        string lname = binentry.NameLower;
                        if (lname.EndsWith(".rpf"))
                        {
                            br.BaseStream.Position = StartPos + ((long)binentry.Offset * 8);

                            long l = binentry.GetFileSize();

                            var subfile = new Rpf4File(binentry.Name, binentry.Path, l);
                            subfile.Parent = this;
                            subfile.ParentFileInfo = binentry;

                            subfile.ReadStructure(br);

                            Children.Add(subfile);
                        }
                    }
                }
                catch (Exception ex)
                {
                    var msg = entry.Path + ": " + ex.ToString();
                    //errorLog?.Invoke(msg);
                }
            }

        }
        public override bool EnsureEditable(Func<string, string, bool> confirm)
        {
            //currently assumes OPEN is the valid encryption type.
            //TODO: support other encryption types!
            bool needsupd = false;
            var f = this;
            var files = new List<Rpf4File>();
            while (f != null)
            {
                if (f.Encryption != Rpf4Encryption.OPEN)
                {
                    var msg = "Archive " + f.Name + " is currently set to " + f.Encryption.ToString() + " encryption.\nAre you sure you want to change this archive to OPEN encryption?\nLoading by the game will require OpenIV.asi.";
                    if (!confirm(msg, "Change RPF encryption type"))
                    {
                        return false;
                    }
                    needsupd = true;
                }
                if (needsupd)
                {
                    files.Add(f);
                }
                f = f.Parent as Rpf4File;
            }

            //change encryption types, starting from the root rpf.
            files.Reverse();
            foreach (var cfile in files)
            {
                cfile.SetEncryptionType(Rpf4Encryption.OPEN);
            }

            return true;
        }
        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(GetPhysicalFilePath())))
                {
                    if (f is Rpf4BinaryFileEntry bf)
                    {
                        return ExtractFileBinary(bf, br);
                    }
                    else if (f is Rpf4ResourceFileEntry rf)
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
        public byte[] ExtractFileBinary(Rpf4BinaryFileEntry entry, BinaryReader br)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset * 8);

            long l = entry.GetFileSize();

            if (l > 0)
            {
                uint offset = 0;// 0x10;
                uint totlen = (uint)l - offset;

                byte[] tbytes = new byte[totlen];

                br.BaseStream.Position += offset;
                br.Read(tbytes, 0, (int)totlen);

                byte[] decr = tbytes;

                if (entry.IsEncrypted)
                {
                    decr = Rpf4Crypto.DecryptAES(tbytes, Encryption);
                }

                byte[] defl = decr;

                if (entry.Size > 0 && entry.IsCompressed) //apparently this means it's compressed
                {
                    defl = BufferUtil.Decompress(decr);
                }
                else
                {
                }

                return defl;
            }

            return null;
        }
        public byte[] ExtractFileResource(Rpf4ResourceFileEntry entry, BinaryReader br, bool compressed = false)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset * 8) - 2;


            if (entry.Size > 0)
            {
                uint offset = 0x10;
                uint totlen = (uint)entry.Size - offset;

                byte[] tbytes = new byte[totlen];


                br.BaseStream.Position += offset;
                //byte[] hbytes = br.ReadBytes(16); //what are these 16 bytes actually used for?
                //if (entry.FileSize > 0xFFFFFF)
                //{ //(for huge files, the full file size is packed in 4 of these bytes... seriously wtf)
                //    var filesize = (hbytes[7] << 0) | (hbytes[14] << 8) | (hbytes[5] << 16) | (hbytes[2] << 24);
                //}


                br.Read(tbytes, 0, (int)totlen);

                byte[] decr = tbytes;
                if (entry.IsEncrypted)
                {
                    decr = Rpf4Crypto.DecryptAES(tbytes, Encryption);
                }

                if (compressed)
                {
                    return entry.AddResourceHeader(decr);
                }

                byte[] data;
                byte[] deflated = BufferUtil.Decompress(decr);
                if (deflated != null)
                {
                    data = deflated;
                }
                else
                {
                    entry.Size -= offset;
                    data = decr;
                }

                return data;
            }

            return null;
        }



        private void EnsureAllEntries()
        {
            if (AllEntries == null)
            {
                //assume this is a new RPF, create the root directory entry
                AllEntries = new List<GameArchiveEntry>();
                Root = new Rpf4DirectoryEntry();
                Root.Archive = this;
                Root.Name = string.Empty;
                Root.Path = Path.ToLowerInvariant();
            }
            if (Children == null)
            {
                Children = new List<GameArchive>();
            }



            //re-build the AllEntries list from the root node.
            var temp = new List<GameArchiveEntry>(); //for sorting
            AllEntries.Clear();
            AllEntries.Add(Root);
            var stack = new Stack<Rpf4DirectoryEntry>();
            stack.Push((Rpf4DirectoryEntry)Root);
            while (stack.Count > 0)
            {
                var item = stack.Pop();

                item.EntriesCount = (uint)(item.Directories.Count + item.Files.Count);
                item.EntriesIndex = (uint)AllEntries.Count;

                //having items sorted by name is important for the game for some reason. (it crashes otherwise!)
                temp.Clear();
                temp.AddRange(item.Directories);
                temp.AddRange(item.Files);
                temp.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

                foreach (var entry in temp)
                {
                    AllEntries.Add(entry);
                    var dir = entry as Rpf4DirectoryEntry;
                    if (dir != null)
                    {
                        stack.Push(dir);
                    }
                }
            }

            EntryCount = (uint)AllEntries.Count;

        }
        private byte[] GetHeaderNamesData()
        {
            var namesstream = new MemoryStream();
            var nameswriter = new BinaryWriter(namesstream);
            var namedict = new Dictionary<string, uint>();
            foreach (Rpf4Entry entry in AllEntries)
            {
                uint nameoffset;
                string name = entry.Name ?? "";
                if (namedict.TryGetValue(name, out nameoffset))
                {
                    entry.NameOffset = nameoffset;
                }
                else
                {
                    entry.NameOffset = (uint)namesstream.Length;
                    namedict.Add(name, entry.NameOffset);
                    nameswriter.WriteStringNullTerminated(name);
                }
            }
            var buf = new byte[namesstream.Length];
            namesstream.Position = 0;
            namesstream.Read(buf, 0, buf.Length);
            return PadBuffer(buf, 16);
        }
        private byte[] GetHeaderEntriesData()
        {
            var entriesstream = new MemoryStream();
            var entrieswriter = new BinaryWriter(entriesstream);
            foreach (Rpf4Entry entry in AllEntries)
            {
                entry.Write(entrieswriter);
            }
            var buf = new byte[entriesstream.Length];
            entriesstream.Position = 0;
            entriesstream.Read(buf, 0, buf.Length);
            return buf;
        }
        private uint GetHeaderBlockCount()//make sure EntryCount and NamesLength are updated before calling this...
        {
            uint headerusedbytes = 16 + (EntryCount * 16) + Unknown;
            uint headerblockcount = GetBlockCount(headerusedbytes);
            return headerblockcount;
        }
        private static byte[] PadBuffer(byte[] buf, uint n)//add extra bytes as necessary to nearest n
        {
            uint buflen = (uint)buf.Length;
            uint newlen = PadLength(buflen, n);
            if (newlen != buflen)
            {
                byte[] buf2 = new byte[newlen];
                Buffer.BlockCopy(buf, 0, buf2, 0, buf.Length);
                return buf2;
            }
            return buf;
        }
        private static uint PadLength(uint l, uint n)//round up to nearest n bytes
        {
            uint rem = l % n;
            return l + ((rem > 0) ? (n - rem) : 0);
        }
        private static void WritePadding(Stream s, long upto)
        {
            int diff = (int)(upto - s.Position);
            if (diff > 0)
            {
                s.Write(new byte[diff], 0, diff);
            }
        }
        private static uint GetBlockCount(long bytecount)
        {
            uint b0 = (uint)(bytecount & 0x1FF); //511;
            uint b1 = (uint)(bytecount >> 9);
            if (b0 == 0) return b1;
            return b1 + 1;
        }
        private Rpf4FileEntry FindFirstFileAfter(uint block)
        {
            Rpf4FileEntry nextentry = null;
            foreach (var entry in AllEntries)
            {
                var fe = entry as Rpf4FileEntry;
                if ((fe != null) && (fe.Offset > block))
                {
                    if ((nextentry == null) || (fe.Offset < nextentry.Offset))
                    {
                        nextentry = fe;
                    }
                }
            }
            return nextentry;
        }
        private uint FindHole(uint reqblocks, uint ignorestart, uint ignoreend)
        {
            //find the block index of a hole that can fit the required number of blocks.
            //return 0 if no hole found (0 is the header block, it can't be used for files!)
            //make sure any found hole is not within the ignore range
            //(i.e. area where space is currently being made)

            //gather and sort the list of files to allow searching for holes
            var allfiles = new List<Rpf4FileEntry>();
            foreach (var entry in AllEntries)
            {
                var rfe = entry as Rpf4FileEntry;
                if (rfe != null)
                {
                    allfiles.Add(rfe);
                }
            }
            allfiles.Sort((e1, e2) => e1.Offset.CompareTo(e2.Offset));

            //find the smallest available hole from the list.
            uint found = 0;
            uint foundsize = 0xFFFFFFFF;

            for (int i = 1; i < allfiles.Count; i++)
            {
                var e1 = allfiles[i - 1];
                var e2 = allfiles[i];

                uint e1cnt = GetBlockCount(e1.GetFileSize());
                uint e1end = e1.Offset + e1cnt;
                uint e2beg = e2.Offset;
                if ((e2beg > ignorestart) && (e1end < ignoreend))
                {
                    continue; //this space is in the ignore area.
                }
                if (e1end < e2beg)
                {
                    uint space = e2beg - e1end;
                    if ((space >= reqblocks) && (space < foundsize))
                    {
                        found = e1end;
                        foundsize = space;
                    }
                }
            }

            return found;
        }
        private uint FindEndBlock()
        {
            //find the next available block after all other files (or after header if there's no files)
            uint endblock = 0;
            foreach (var entry in AllEntries)
            {
                var e = entry as Rpf4FileEntry;
                if (e != null)
                {
                    uint ecnt = GetBlockCount(e.GetFileSize());
                    uint eend = e.Offset + ecnt;
                    if (eend > endblock)
                    {
                        endblock = eend;
                    }
                }
            }

            if (endblock == 0)
            {
                //must be no files present, end block comes directly after the header.
                endblock = GetHeaderBlockCount();
            }

            return endblock;
        }
        private void GrowArchive(BinaryWriter bw, uint newblockcount)
        {
            uint newsize = newblockcount * 8;
            if (newsize < Size)
            {
                return;//already bigger than it needs to be, can happen if last file got moved into a hole...
            }
            if (Size == newsize)
            {
                return;//nothing to do... correct size already
            }

            Size = newsize;


            //ensure enough space in the parent if there is one...
            if (Parent != null)
            {
                if (ParentFileInfo == null)
                {
                    throw new Exception("Can't grow archive " + Path + ": ParentFileInfo was null!");
                }

                var pfe = (Rpf4BinaryFileEntry)ParentFileInfo;

                //parent's header will be updated with these new values.
                pfe.UncompressedSize = newsize;
                pfe.Size = 0; //archives have FileSize==0 in parent...


                ((Rpf4File)Parent).EnsureSpace(bw, pfe, newsize);
            }
        }
        private void RelocateFile(BinaryWriter bw, Rpf4FileEntry f, uint newblock)
        {
            //directly move this file. does NOT update the header!
            //enough space should already be allocated for this move.

            uint flen = GetBlockCount(f.GetFileSize());
            uint fbeg = f.Offset;
            uint fend = fbeg + flen;
            uint nend = newblock + flen;
            if ((nend > fbeg) && (newblock < fend))//can't move to somewhere within itself!
            {
                throw new Exception("Unable to relocate file " + f.Path + ": new position was inside the original!");
            }

            var stream = bw.BaseStream;
            long origpos = stream.Position;
            long source = StartPos + ((long)fbeg * 8);
            long dest = StartPos + ((long)newblock * 8);
            long newstart = dest;
            long length = (long)flen * 8;
            long destend = dest + length;
            const int BUFFER_SIZE = 16384;//what buffer size is best for HDD copy?
            var buffer = new byte[BUFFER_SIZE];
            while (length > 0)
            {
                stream.Position = source;
                int i = stream.Read(buffer, 0, (int)Math.Min(length, BUFFER_SIZE));
                stream.Position = dest;
                stream.Write(buffer, 0, i);
                source += i;
                dest += i;
                length -= i;
            }

            WritePadding(stream, destend);//makes sure the stream can grow if necessary

            stream.Position = origpos;//reset this just to be nice

            f.Offset = newblock;

            //if this is a child RPF archive, need to update its StartPos...
            var child = FindChildArchive(f) as Rpf4File;
            if (child != null)
            {
                child.UpdateStartPos(newstart);
            }

        }
        private void EnsureSpace(BinaryWriter bw, Rpf4FileEntry e, long bytecount)
        {
            //(called with null entry for ensuring header space)

            uint blockcount = GetBlockCount(bytecount);
            uint startblock = e?.Offset ?? 0; //0 is always header block
            uint endblock = startblock + blockcount;

            var nextentry = FindFirstFileAfter(startblock);

            while (nextentry != null) //just deal with relocating one entry at a time.
            {
                //move this nextentry to somewhere else... preferably into a hole otherwise at the end
                //if the RPF needs to grow, space needs to be ensured in the parent rpf (if there is one)...
                //keep moving further entries until enough space is gained.

                if (nextentry.Offset >= endblock)
                {
                    break; //already enough space for this entry, don't go further.
                }

                uint entryblocks = GetBlockCount(nextentry.GetFileSize());
                uint newblock = FindHole(entryblocks, startblock, endblock);
                if (newblock == 0)
                {
                    //no hole was found, move this entry to the end of the file.
                    newblock = FindEndBlock();
                    GrowArchive(bw, newblock + entryblocks);
                }

                //now move the file contents and update the entry's position.
                RelocateFile(bw, nextentry, newblock);

                //move on to the next file...
                nextentry = FindFirstFileAfter(startblock);
            }

            if (nextentry == null)
            {
                //last entry in the RPF, so just need to grow the RPF enough to fit.
                //this could be the header (for an empty RPF)...
                uint newblock = FindEndBlock();
                GrowArchive(bw, newblock + ((e != null) ? blockcount : 0));
            }

            //changing a file's size (not the header size!) - need to update the header..!
            //also, files could have been moved. so always update the header if we aren't already
            if (e != null)
            {
                WriteHeader(bw);
            }

        }
        private void InsertFileSpace(BinaryWriter bw, Rpf4FileEntry entry)
        {
            //to insert a new entry. find space in the archive for it and assign the FileOffset.

            uint blockcount = GetBlockCount(entry.GetFileSize());
            entry.Offset = FindHole(blockcount, 0, 0);
            if (entry.Offset == 0)
            {
                entry.Offset = FindEndBlock();
                GrowArchive(bw, entry.Offset + blockcount);
            }
            EnsureAllEntries();
            WriteHeader(bw);
        }
        private void WriteNewArchive(BinaryWriter bw, Rpf4Encryption encryption)
        {
            var stream = bw.BaseStream;
            Encryption = encryption;
            Version = 0x52504637; //'Rpf4'
            StartPos = stream.Position;
            EnsureAllEntries();
            WriteHeader(bw);
            Size = stream.Position - StartPos;
        }
        private void UpdatePaths(Rpf4DirectoryEntry dir = null)
        {
            //recursively update paths, including in child RPFs.
            if (dir == null)
            {
                Root.Path = Path.ToLowerInvariant();
                dir = (Rpf4DirectoryEntry)Root;
            }
            foreach (var file in dir.Files)
            {
                file.Path = dir.Path + "\\" + file.NameLower;

                var binf = file as Rpf4BinaryFileEntry;
                if ((binf != null) && file.NameLower.EndsWith(".rpf"))
                {
                    var childrpf = FindChildArchive(binf) as Rpf4File;
                    if (childrpf != null)
                    {
                        childrpf.Path = binf.Path;
                        childrpf.FilePath = binf.Path;
                        childrpf.UpdatePaths();
                    }
                    else
                    { }//couldn't find child RPF! problem..!
                }

            }
            foreach (Rpf4DirectoryEntry subdir in dir.Directories)
            {
                subdir.Path = dir.Path + "\\" + subdir.NameLower;
                UpdatePaths(subdir);
            }
        }
        private void UpdateStartPos(long newpos)
        {
            StartPos = newpos;

            if (Children != null)
            {
                //make sure children also get their StartPos updated!
                foreach (Rpf4File child in Children)
                {
                    var cpfe = child.ParentFileInfo as Rpf4FileEntry;
                    if (cpfe == null) continue;//shouldn't really happen...
                    var cpos = StartPos + (long)cpfe.Offset * 8;
                    child.UpdateStartPos(cpos);
                }
            }
        }
        private void SetEncryptionType(Rpf4Encryption encryption)
        {
            Encryption = encryption;
            string fpath = GetPhysicalFilePath();
            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    WriteHeader(bw);
                }
            }
        }
        public void Defragment(Action<string, float> progress = null)
        {
            var f = this;
            if (f.AllEntries == null) return;

            string fpath = f.GetPhysicalFilePath();
            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    uint destblock = f.GetHeaderBlockCount();

                    const int BUFFER_SIZE = 16384;//what buffer size is best for HDD copy?
                    var buffer = new byte[BUFFER_SIZE];

                    var allfiles = new List<Rpf4FileEntry>();
                    for (int i = 0; i < f.AllEntries.Count; i++)
                    {
                        var entry = f.AllEntries[i] as Rpf4FileEntry;
                        if (entry != null) allfiles.Add(entry);
                    }
                    //make sure we process everything in the current order that they are in the archive
                    allfiles.Sort((a, b) => { return a.Offset.CompareTo(b.Offset); });

                    for (int i = 0; i < allfiles.Count; i++)
                    {
                        var entry = allfiles[i];
                        float prog = (float)i / allfiles.Count;
                        string txt = "Relocating " + entry.Name + "...";
                        progress?.Invoke(txt, prog);

                        var sourceblock = entry.Offset;
                        var blockcount = GetBlockCount(entry.GetFileSize());

                        if (sourceblock > destblock) //should only be moving things toward the start
                        {
                            var source = f.StartPos + (long)sourceblock * 8;
                            var dest = f.StartPos + (long)destblock * 8;
                            var remlength = (long)blockcount * 8;
                            while (remlength > 0)
                            {
                                fstream.Position = source;
                                int n = fstream.Read(buffer, 0, (int)Math.Min(remlength, BUFFER_SIZE));
                                fstream.Position = dest;
                                fstream.Write(buffer, 0, n);
                                source += n;
                                dest += n;
                                remlength -= n;
                            }
                            entry.Offset = destblock;

                            var entryrpf = f.FindChildArchive(entry) as Rpf4File;
                            if (entryrpf != null)
                            {
                                entryrpf.UpdateStartPos(f.StartPos + (long)entry.Offset * 8);
                            }
                        }
                        else if (sourceblock != destblock)
                        { }//shouldn't get here...

                        destblock += blockcount;
                    }

                    f.Size = (long)destblock * 8;

                    f.WriteHeader(bw);

                    var pfe = f.ParentFileInfo as Rpf4BinaryFileEntry;
                    if (pfe != null)
                    {
                        //make sure to also update the parent archive file entry, if there is one
                        pfe.UncompressedSize = (uint)f.Size;
                        pfe.Size = 0;
                        var p = f.Parent as Rpf4File;
                        if (p != null)
                        {
                            p.WriteHeader(bw);
                        }
                    }
                    if (f.Parent == null)
                    {
                        //this is a root archive, so update the file's length to the new size.
                        fstream.SetLength(f.Size);
                    }
                }
            }
        }
        public override long GetDefragmentedSize()
        {
            //this represents the size the file would be when fully defragmented.
            uint blockcount = GetHeaderBlockCount();

            foreach (var entry in AllEntries)
            {
                var fentry = entry as Rpf4FileEntry;
                if (fentry != null)
                {
                    blockcount += GetBlockCount(fentry.GetFileSize());
                }
            }

            return (long)blockcount * 8;
        }

        public static Rpf4File CreateNew(string gtafolder, string relpath, Rpf4Encryption encryption = Rpf4Encryption.OPEN)
        {
            //create a new, empty RPF file in the filesystem
            //this will assume that the folder the file is going into already exists!

            string fpath = gtafolder;
            fpath = fpath.EndsWith("\\") ? fpath : fpath + "\\";
            fpath = fpath + relpath;

            if (File.Exists(fpath))
            {
                throw new Exception("File " + fpath + " already exists!");
            }

            File.Create(fpath).Dispose(); //just write a placeholder, will fill it out later

            var file = new Rpf4File(fpath, relpath);

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    file.WriteNewArchive(bw, encryption);
                }
            }

            return file;
        }
        public static Rpf4File CreateNew(Rpf4DirectoryEntry dir, string name, Rpf4Encryption encryption = Rpf4Encryption.OPEN)
        {
            //create a new empty RPF inside the given parent RPF directory.

            string namel = name.ToLowerInvariant();
            var parent = (Rpf4File)dir.Archive;
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;

            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var file = new Rpf4File(name, rpath, 512);//empty RPF is 512 bytes...
            file.Parent = parent;
            file.ParentFileInfo = new Rpf4BinaryFileEntry();

            var entry = (Rpf4BinaryFileEntry)file.ParentFileInfo;
            entry.Parent = dir;
            entry.Offset = 0;//InsertFileSpace will update this
            entry.Size = 0;
            entry.UncompressedSize = (uint)file.Size;
            entry.IsEncrypted = false;
            entry.Archive = parent;
            entry.Path = rpath;
            entry.Name = name;

            dir.Files.Add(entry);

            parent.Children.Add(file);

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.InsertFileSpace(bw, entry);

                    fstream.Position = parent.StartPos + entry.Offset * 8;

                    file.WriteNewArchive(bw, encryption);
                }
            }

            return file;
        }
        public static Rpf4DirectoryEntry CreateDirectory(Rpf4DirectoryEntry dir, string name)
        {
            //create a new directory inside the given parent dir

            var parent = (Rpf4File)dir.Archive;
            string namel = name.ToLowerInvariant();
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;

            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var entry = new Rpf4DirectoryEntry();
            entry.Parent = dir;
            entry.Archive = parent;
            entry.Path = rpath;
            entry.Name = name;

            foreach (var exdir in dir.Directories)
            {
                if (exdir.NameLower == entry.NameLower)
                {
                    throw new Exception("RPF Directory \"" + entry.Name + "\" already exists!");
                }
            }

            dir.Directories.Add(entry);

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.EnsureAllEntries();
                    parent.WriteHeader(bw);
                }
            }

            return entry;
        }
        public static Rpf4FileEntry CreateFile(Rpf4DirectoryEntry dir, string name, byte[] data, bool overwrite = true)
        {
            string namel = name.ToLowerInvariant();
            if (overwrite)
            {
                foreach (Rpf4Entry exfile in dir.Files)
                {
                    if (exfile.NameLower == namel)
                    {
                        //file already exists. delete the existing one first!
                        //this should probably be optimised to just replace the existing one...
                        //TODO: investigate along with ExploreForm.ReplaceSelected()
                        DeleteEntry(exfile);
                        break;
                    }
                }
            }
            //else fail if already exists..? items with the same name allowed?

            var parent = (Rpf4File)dir.Archive;
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;
            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }


            Rpf4FileEntry entry = null;
            uint len = (uint)data.Length;


            bool isrpf = false;
            bool isawc = false;
            uint hdr = 0;
            if (len >= 16)
            {
                hdr = BitConverter.ToUInt32(data, 0);
            }

            if (hdr == 0x34435352) //'RSC4'
            {
                //RSC header is present... import as resource
                var rentry = new Rpf4ResourceFileEntry();
                var version = BitConverter.ToUInt32(data, 4);
                rentry.RscFlags = BitConverter.ToUInt32(data, 8);
                rentry.Size = len;
                if (len >= 0xFFFFFF)
                {
                    //just....why
                    //FileSize = (buf[7] << 0) | (buf[14] << 8) | (buf[5] << 16) | (buf[2] << 24);
                    data[7] = (byte)((len >> 0) & 0xFF);
                    data[14] = (byte)((len >> 8) & 0xFF);
                    data[5] = (byte)((len >> 16) & 0xFF);
                    data[2] = (byte)((len >> 24) & 0xFF);
                }

                entry = rentry;
            }

            if (namel.EndsWith(".rpf") && (hdr == 0x52504637)) //'Rpf4'
            {
                isrpf = true;
            }
            if (namel.EndsWith(".awc"))
            {
                isawc = true;
            }

            if (entry == null)
            {
                //no RSC4 header present, import as a binary file.
                var compressed = (isrpf || isawc) ? data : BufferUtil.Compress(data);
                var bentry = new Rpf4BinaryFileEntry();
                bentry.IsEncrypted = false;
                bentry.UncompressedSize = (uint)data.Length;
                bentry.Size = (isrpf || isawc) ? 0 : (uint)compressed.Length;
                if (bentry.Size > 0xFFFFFF)
                {
                    bentry.Size = 0;
                    compressed = data;
                    //can't compress?? since apparently FileSize>0 means compressed...
                }
                data = compressed;
                entry = bentry;
            }

            entry.Parent = dir;
            entry.Archive = parent;
            entry.Path = rpath;
            entry.Name = name;


            foreach (var exfile in dir.Files)
            {
                if (exfile.NameLower == entry.NameLower)
                {
                    throw new Exception("File \"" + entry.Name + "\" already exists!");
                }
            }



            dir.Files.Add(entry);


            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.InsertFileSpace(bw, entry);
                    long bbeg = parent.StartPos + (entry.Offset * 8);
                    long bend = bbeg + (GetBlockCount(entry.GetFileSize()) * 8);
                    fstream.Position = bbeg;
                    fstream.Write(data, 0, data.Length);
                    WritePadding(fstream, bend); //write 0's until the end of the block.
                }
            }


            if (isrpf)
            {
                //importing a raw RPF archive. create the new RpfFile object, and read its headers etc.
                var file = new Rpf4File(name, rpath, data.LongLength);
                file.Parent = parent;
                file.ParentFileInfo = entry as Rpf4BinaryFileEntry;
                file.StartPos = parent.StartPos + (entry.Offset * 8);
                parent.Children.Add(file);

                using (var fstream = File.OpenRead(fpath))
                {
                    using (var br = new BinaryReader(fstream))
                    {
                        fstream.Position = file.StartPos;
                        file.ReadStructure(br);
                    }
                }
            }
            return entry;
        }

        public static void RenameArchive(Rpf4File file, string newname)
        {
            //updates all items in the RPF with the new path - no actual file changes made here
            //(since all the paths are generated at runtime and not stored)

            file.Name = newname;
            file.Path = GetParentPath(file.Path) + newname;
            file.FilePath = GetParentPath(file.FilePath) + newname;

            file.UpdatePaths();

        }
        public static void RenameEntry(Rpf4Entry entry, string newname)
        {
            //rename the entry in the RPF header... 
            //also make sure any relevant child paths are updated...

            string dirpath = GetParentPath(entry.Path);

            entry.Name = newname;
            entry.Path = dirpath + newname;

            string sname = entry.ShortNameLower;
            JenkIndex.Ensure(sname, "MP3");//could be anything... but it needs to be there

            var parent = (Rpf4File)entry.Archive;
            string fpath = parent.GetPhysicalFilePath();

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.EnsureAllEntries();
                    parent.WriteHeader(bw);
                }
            }

            if (entry is Rpf4DirectoryEntry dir)
            {
                //a folder was renamed, make sure all its children's paths get updated
                parent.UpdatePaths(dir);
            }

        }
        public static void DeleteEntry(Rpf4Entry entry)
        {
            //delete this entry from the RPF header.
            //also remove any references to this item in its parent directory...
            //if this is a directory entry, this will delete the contents first

            var parent = (Rpf4File)entry.Archive;
            string fpath = parent.GetPhysicalFilePath();
            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var entryasdir = entry as Rpf4DirectoryEntry;
            if (entryasdir != null)
            {
                var deldirs = entryasdir.Directories.ToArray();
                var delfiles = entryasdir.Files.ToArray();
                foreach (Rpf4Entry deldir in deldirs)
                {
                    DeleteEntry(deldir);
                }
                foreach (Rpf4Entry delfile in delfiles)
                {
                    DeleteEntry(delfile);
                }
            }

            if (entry.Parent == null)
            {
                throw new Exception("Parent directory is null! This shouldn't happen - please refresh the folder!");
            }

            if (entryasdir != null)
            {
                entry.Parent.Directories.Remove(entryasdir);
            }
            if (entry is Rpf4FileEntry entryasfile)
            {
                entry.Parent.Files.Remove(entryasfile);

                var child = parent.FindChildArchive(entryasfile);
                if (child != null)
                {
                    parent.Children.Remove(child); //RPF file being deleted...
                }
            }

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.EnsureAllEntries();
                    parent.WriteHeader(bw);
                }
            }
        }

        private static string GetParentPath(string path)
        {
            string dirpath = path.Replace('/', '\\'); //Just to make sure..
            int lidx = dirpath.LastIndexOf('\\');

            if (lidx > 0)
                dirpath = dirpath.Substring(0, lidx + 1);
            if (!dirpath.EndsWith("\\"))
                dirpath += "\\";

            return dirpath;
        }
    }

    [TC(typeof(EXP))]
    public abstract class Rpf4Entry : GameArchiveEntryBase, GameArchiveEntry
    {
        private string _Attributes;
        public override string Attributes
        {
            get
            {
                if (_Attributes == null)
                {
                    _Attributes = "";
                    if (this is Rpf4ResourceFileEntry)
                    {
                        var resf = this as Rpf4ResourceFileEntry;
                        _Attributes += "Resource [V." + resf.RscVersion.ToString() + "]";
                    }
                    if (IsEncrypted)
                    {
                        if (_Attributes.Length > 0) _Attributes += ", ";
                        _Attributes += "Encrypted";
                    }
                    if (IsCompressed)
                    {
                        if (_Attributes.Length > 0) _Attributes += ", ";
                        _Attributes += "Compressed";
                    }
                }
                return _Attributes;
            }
        }

        public bool IsEncrypted { get; set; }
        public bool IsCompressed { get; set; }

        public uint TypeID { get; set; }
        public uint NameOffset { get; set; }

        public abstract void Read(BinaryReader r);
        public abstract void Write(BinaryWriter w);

        public static Rpf4Entry ReadEntry(GameArchive a, BinaryReader r)
        {
            var spos = r.BaseStream.Position;
            r.BaseStream.Position += 8;
            int s = r.ReadInt32();
            int t = r.ReadInt32();

            Rpf4Entry e;
            if ((s & 0x80000000) != 0) //Directory
                e = new Rpf4DirectoryEntry();
            else if ((t & 0x80000000) != 0) //Resource
                e = new Rpf4ResourceFileEntry();
            else
                e = new Rpf4BinaryFileEntry();

            r.BaseStream.Position = spos;
            e.Archive = a;
            e.Read(r);
            return e;
        }

        public override string ToString()
        {
            return Path;
        }
    }

    [TC(typeof(EXP))]
    public class Rpf4DirectoryEntry : Rpf4Entry, GameArchiveDirectory
    {
        public uint EntriesIndex { get; set; }
        public uint EntriesCount { get; set; }

        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();

        public override void Read(BinaryReader r)
        {
            NameOffset = r.ReadUInt32();
            TypeID = r.ReadUInt32();
            EntriesIndex = r.ReadUInt32() & 0x7FFFFFFF;
            EntriesCount = r.ReadUInt32() & 0x0FFFFFFF;
        }

        public override void Write(BinaryWriter w)
        {
            w.Write(NameOffset);
            w.Write(0x7FFFFF00u);
            w.Write((uint)(2147483648L | (EntriesIndex & 0x7FFFFFFF)));
            w.Write(EntriesCount & 0x0FFFFFFF);
        }

        public override string ToString()
        {
            return "Directory: " + Path;
        }
    }

    [TC(typeof(EXP))]
    public abstract class Rpf4FileEntry : Rpf4Entry, GameArchiveFileInfo
    {
        public uint Offset { get; set; }
        public uint RecalculatedOffset { get; set; }
        public uint Flags { get; set; }
        public bool IsArchive { get => NameLower?.EndsWith(".rpf") ?? false; }
        public int Bit { get; set; } = -1;

        public override void Read(BinaryReader r)
        {
            NameOffset = r.ReadUInt32();
            Size = r.ReadUInt32();
            Offset = r.ReadUInt32();
            RecalculatedOffset = Offset;
        }

        public override void Write(BinaryWriter w)
        {
            w.Write(NameOffset);
            w.Write((uint)Size);
            w.Write(RecalculatedOffset);
        }

        public abstract long GetFileSize();
    }

    [TC(typeof(EXP))]
    public class Rpf4BinaryFileEntry : Rpf4FileEntry
    {
        public long UncompressedSize { get; set; }

        public override void Read(BinaryReader r)
        {
            base.Read(r);
            Flags = r.ReadUInt32();

            Offset &= 0x7FFFFFFF;
            UncompressedSize = Flags & 0x7FFFFFFF;
            IsCompressed = (Flags & 0x40000000) != 0;
        }

        public override void Write(BinaryWriter w)
        {
            base.Write(w);
            w.Write(Flags);
        }

        public override long GetFileSize()
        {
            return (Size == 0) ? UncompressedSize : Size;
        }

        public override string ToString()
        {
            return "Binary file: " + Path;
        }
    }

    [TC(typeof(EXP))]
    public class Rpf4ResourceFileEntry : Rpf4FileEntry
    {
        public uint RscFlags { get; set; }

        public uint RscVersion { get; set; }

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

        public override void Read(BinaryReader r)
        {
            base.Read(r);
            Flags = r.ReadUInt32();

            RscVersion = (byte)((long)Offset & byte.MaxValue);
            Offset &= 0x7FFFFF00;
            RscFlags = Flags & 0x3FFFFFFF;
            IsCompressed = (Flags & 0x40000000) != 0;
        }

        public override void Write(BinaryWriter w)
        {
            base.Write(w);
            w.Write(Flags);
        }

        public override long GetFileSize()
        {
            return Size;
        }

        public override string ToString()
        {
            return "Resource file: " + Path;
        }

        public static Rpf4ResourceFileEntry Create(ref byte[] data, uint ver)
        {
            throw new NotImplementedException();
        }

        public byte[] AddResourceHeader(byte[] data)
        {
            if (data == null) return null;
            byte[] newdata = new byte[data.Length + 16];
            byte[] h1 = BitConverter.GetBytes((uint)0x37435352);
            byte[] h2 = BitConverter.GetBytes(RscVersion);
            byte[] h3 = BitConverter.GetBytes(RscFlags);
            Buffer.BlockCopy(h1, 0, newdata, 0, 4);
            Buffer.BlockCopy(h2, 0, newdata, 4, 4);
            Buffer.BlockCopy(h3, 0, newdata, 8, 4);
            Buffer.BlockCopy(data, 0, newdata, 16, data.Length);
            return newdata;
        }

    }

    [TC(typeof(EXP))]
    public struct Rpf4ResourcePageFlags
    {
        public uint Value { get; set; }

        public Rpf4ResourcePage[] Pages
        {
            get
            {
                var count = Count;
                if (count == 0) return null;
                var pages = new Rpf4ResourcePage[count];
                var counts = PageCounts;
                var sizes = BaseSizes;
                int n = 0;
                uint o = 0;
                for (int i = 0; i < counts.Length; i++)
                {
                    var c = counts[i];
                    var s = sizes[i];
                    for (int p = 0; p < c; p++)
                    {
                        pages[n] = new Rpf4ResourcePage() { Size = s, Offset = o };
                        o += s;
                        n++;
                    }
                }
                return pages;
            }
        }

        public uint TypeVal { get { return (Value >> 28) & 0xF; } }
        public uint BaseShift { get { return (Value & 0xF); } }
        public uint BaseSize { get { return (0x200u << (int)BaseShift); } }
        public uint[] BaseSizes
        {
            get
            {
                var baseSize = BaseSize;
                return new uint[]
                {
                    baseSize << 8,
                    baseSize << 7,
                    baseSize << 6,
                    baseSize << 5,
                    baseSize << 4,
                    baseSize << 3,
                    baseSize << 2,
                    baseSize << 1,
                    baseSize << 0,
                };
            }
        }
        public uint[] PageCounts
        {
            get
            {
                return new uint[]
                {
                    ((Value >> 4)  & 0x1),
                    ((Value >> 5)  & 0x3),
                    ((Value >> 7)  & 0xF),
                    ((Value >> 11) & 0x3F),
                    ((Value >> 17) & 0x7F),
                    ((Value >> 24) & 0x1),
                    ((Value >> 25) & 0x1),
                    ((Value >> 26) & 0x1),
                    ((Value >> 27) & 0x1),
                };
            }
        }
        public uint[] PageSizes
        {
            get
            {
                var counts = PageCounts;
                var baseSizes = BaseSizes;
                return new uint[]
                {
                    baseSizes[0] * counts[0],
                    baseSizes[1] * counts[1],
                    baseSizes[2] * counts[2],
                    baseSizes[3] * counts[3],
                    baseSizes[4] * counts[4],
                    baseSizes[5] * counts[5],
                    baseSizes[6] * counts[6],
                    baseSizes[7] * counts[7],
                    baseSizes[8] * counts[8],
                };
            }
        }
        public uint Count
        {
            get
            {
                var c = PageCounts;
                return c[0] + c[1] + c[2] + c[3] + c[4] + c[5] + c[6] + c[7] + c[8];
            }
        }
        public uint Size
        {
            get
            {
                var flags = Value;
                var s0 = ((flags >> 27) & 0x1) << 0;
                var s1 = ((flags >> 26) & 0x1) << 1;
                var s2 = ((flags >> 25) & 0x1) << 2;
                var s3 = ((flags >> 24) & 0x1) << 3;
                var s4 = ((flags >> 17) & 0x7F) << 4;
                var s5 = ((flags >> 11) & 0x3F) << 5;
                var s6 = ((flags >> 7) & 0xF) << 6;
                var s7 = ((flags >> 5) & 0x3) << 7;
                var s8 = ((flags >> 4) & 0x1) << 8;
                var ss = ((flags >> 0) & 0xF);
                var baseSize = 0x200u << (int)ss;
                return baseSize * (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8);
            }
        }



        public Rpf4ResourcePageFlags(uint v)
        {
            Value = v;
        }

        public Rpf4ResourcePageFlags(uint[] pageCounts, uint baseShift)
        {
            var v = baseShift & 0xF;
            v += (pageCounts[0] & 0x1) << 4;
            v += (pageCounts[1] & 0x3) << 5;
            v += (pageCounts[2] & 0xF) << 7;
            v += (pageCounts[3] & 0x3F) << 11;
            v += (pageCounts[4] & 0x7F) << 17;
            v += (pageCounts[5] & 0x1) << 24;
            v += (pageCounts[6] & 0x1) << 25;
            v += (pageCounts[7] & 0x1) << 26;
            v += (pageCounts[8] & 0x1) << 27;
            Value = v;
        }


        public static implicit operator uint(Rpf4ResourcePageFlags f)
        {
            return f.Value;  //implicit conversion
        }
        public static implicit operator Rpf4ResourcePageFlags(uint v)
        {
            return new Rpf4ResourcePageFlags(v);
        }

        public override string ToString()
        {
            return "Size: " + Size.ToString() + ", Pages: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))]
    public struct Rpf4ResourcePage
    {
        public uint Size { get; set; }
        public uint Offset { get; set; }

        public override string ToString()
        {
            return Size.ToString() + ": " + Offset.ToString();
        }
    }

    public enum Rpf4Encryption : uint
    {
        NONE = 0,
        OPEN = 0x4E45504F, //1313165391 "OPEN", ie. "no encryption"
        AES_PLATFORM = 0xFFFFFFFC, //4294967292
        AES_DEFAULT = 0xFFFFFFFF, //4294967292
    }

    public enum Rpf4ResourceType
    {
        None = 0,
        VehicleRecords = 1, //wvr
        NavMesh = 2, //wnv
        BlendshapeDictionary = 5, //wsd
        ClothDictionary = 7, //wld
        ActionTrees = 8, //wat
        Texture = 11, // wtd
        ExpressionDictionary = 19, // wed
        Clips = 35, //wcd
        Bounds = 39, //wbn
        Bounds1 = 40, //wbn
        BoundsDictionary = 40, //wbd
        Particles = 48, //wpfl
        Model = 144, //wdr
        DrawableDictionary = 144, //wdd
        ModelFrag = 148, //wft
        ModelFrag1 = 149, //wft
    }
}
