using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RPF7
{

    [TC(typeof(EXP))] public class Rpf7File : GameArchive
    {
        public long StartPos { get; set; } //this archive's offset in the physical file (nonzero for child archives)
        public uint Version { get; set; } //header data
        public uint EntryCount { get; set; } //header data
        public uint NamesLength { get; set; } //header data
        public Rpf7Encryption Encryption { get; set; } //header data
        public bool IsAESEncrypted { get => (Encryption == Rpf7Encryption.AES); }
        public bool IsNGEncrypted { get => (Encryption == Rpf7Encryption.NG); }


        public Rpf7File(string fpath, string relpath) //for a ROOT filesystem RPF
        {
            var fi = new FileInfo(fpath);
            Name = fi.Name;
            Path = relpath.ToLowerInvariant();
            FilePath = fpath;
            Size = fi.Length;
        }
        public Rpf7File(string name, string path, long filesize) //for a child RPF
        {
            Name = name;
            Path = path.ToLowerInvariant();
            FilePath = path;
            Size = filesize;
        }






        private void ReadHeader(BinaryReader br)
        {
            StartPos = br.BaseStream.Position;

            Version = br.ReadUInt32(); //RPF Version - GTAV should be 0x52504637 (1380992567)
            EntryCount = br.ReadUInt32(); //Number of Entries
            NamesLength = br.ReadUInt32();
            Encryption = (Rpf7Encryption)br.ReadUInt32();

            if (Version != 0x52504637)
            {
                var verbytes = BitConverter.GetBytes(Version); Array.Reverse(verbytes);
                var versionstr = BitConverter.ToString(verbytes);
                throw new Exception("Invalid RPF7 archive - found \"" + versionstr + "\" instead.");
            }

            byte[] entriesdata = br.ReadBytes((int)EntryCount * 16); //4x uints each
            byte[] namesdata = br.ReadBytes((int)NamesLength);

            switch (Encryption)
            {
                case Rpf7Encryption.NONE: //no encryption
                case Rpf7Encryption.OPEN: //OpenIV style RPF with unencrypted TOC
                    break;
                case Rpf7Encryption.AES:
                    entriesdata = Rpf7Crypto.DecryptAES(entriesdata);
                    namesdata = Rpf7Crypto.DecryptAES(namesdata);
                    break;
                case Rpf7Encryption.NG:
                    entriesdata = Rpf7Crypto.DecryptNG(entriesdata, Name, (uint)Size);
                    namesdata = Rpf7Crypto.DecryptNG(namesdata, Name, (uint)Size);
                    break;
                default: //unknown encryption type? assume NG.. never seems to get here
                    entriesdata = Rpf7Crypto.DecryptNG(entriesdata, Name, (uint)Size);
                    namesdata = Rpf7Crypto.DecryptNG(namesdata, Name, (uint)Size);
                    break;
            }


            var entriesrdr = new BinaryReader(new MemoryStream(entriesdata));
            var namesrdr = new BinaryReader(new MemoryStream(namesdata));
            AllEntries = new List<GameArchiveEntry>();

            for (uint i = 0; i < EntryCount; i++)
            {
                var e = Rpf7Entry.ReadEntry(this, entriesrdr);

                namesrdr.BaseStream.Position = e.NameOffset;
                e.Name = namesrdr.ReadStringNullTerminated();

                AllEntries.Add(e);
            }


            for (int i = 0; i < AllEntries.Count; i++) //moved this to a second loop to try and improve read speed for mechanical drives
            {
                var e = AllEntries[i];
                if (e is Rpf7ResourceFileEntry rfe)
                {
                    rfe.IsEncrypted = rfe.NameLower.EndsWith(".ysc");//any other way to know..?


                    // there are sometimes resources with length=0xffffff which actually
                    // means length>=0xffffff
                    //so have to look up the real size from the file itself.. this is probably very bad for mechanical drives
                    if (rfe.Size == 0xFFFFFF)
                    {
                        long opos = br.BaseStream.Position;
                        br.BaseStream.Position = StartPos + ((long)rfe.Offset * 512); //need to use the base offset!!
                        var buf = br.ReadBytes(16);
                        rfe.Size = ((uint)buf[7] << 0) | ((uint)buf[14] << 8) | ((uint)buf[5] << 16) | ((uint)buf[2] << 24);//whyy R*
                        br.BaseStream.Position = opos;
                    }
                }
            }

            CreateDirectories();
        }
        private void WriteHeader(BinaryWriter bw)
        {
            var namesdata = GetHeaderNamesData();
            NamesLength = (uint)namesdata.Length;

            //ensure there's enough space for the new header, move things if necessary
            var headersize = GetHeaderBlockCount() * 512;
            EnsureSpace(bw, null, headersize);

            //entries may have been updated, so need to do this after ensuring header space
            var entriesdata = GetHeaderEntriesData();

            //FileSize = ... //need to make sure this is updated for NG encryption...
            switch (Encryption)
            {
                case Rpf7Encryption.NONE: //no encryption
                case Rpf7Encryption.OPEN: //OpenIV style RPF with unencrypted TOC
                    break;
                case Rpf7Encryption.AES:
                    entriesdata = Rpf7Crypto.EncryptAES(entriesdata);
                    namesdata = Rpf7Crypto.EncryptAES(namesdata);
                    break;
                case Rpf7Encryption.NG:
                    entriesdata = Rpf7Crypto.EncryptNG(entriesdata, Name, (uint)Size);
                    namesdata = Rpf7Crypto.EncryptNG(namesdata, Name, (uint)Size);
                    break;
                default: //unknown encryption type? assume NG.. should never get here!
                    entriesdata = Rpf7Crypto.EncryptNG(entriesdata, Name, (uint)Size);
                    namesdata = Rpf7Crypto.EncryptNG(namesdata, Name, (uint)Size);
                    break;
            }

            //now there's enough space, it's safe to write the header data...
            bw.BaseStream.Position = StartPos;

            bw.Write(Version);
            bw.Write(EntryCount);
            bw.Write(NamesLength);
            bw.Write((uint)Encryption);
            bw.Write(entriesdata);
            bw.Write(namesdata);

            WritePadding(bw.BaseStream, StartPos + headersize); //makes sure the actual file can grow...
        }


        public void ReadStartupCache(BinaryReader br)
        {
            StartPos = br.ReadInt64();
            Version = br.ReadUInt32(); //RPF Version - RDR3 should be 0x52504638 (1380992568)
            EntryCount = br.ReadUInt32(); //Number of Entries
            NamesLength = br.ReadUInt32();
            Encryption = (Rpf7Encryption)br.ReadUInt32();

            AllEntries = new List<GameArchiveEntry>();
            var entrydict = new Dictionary<string, GameArchiveFileInfo>();
            for (int i = 0; i < EntryCount; i++)
            {
                var name = br.ReadStringNullTerminated();
                var size = br.ReadInt64();
                var entry = Rpf7Entry.ReadEntry(this, br);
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
                var child = new Rpf7File(name, path, size);
                child.Parent = this;
                if (entrydict.TryGetValue(path.ToLowerInvariant(), out var pentry))
                {
                    child.ParentFileInfo = pentry;
                }
                else
                { }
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
            bw.Write((uint)Encryption);

            for (int i = 0; i < EntryCount; i++)
            {
                var entry = AllEntries[i] as Rpf7Entry;
                if (entry != null)
                {
                    bw.WriteStringNullTerminated(entry.Name);
                    bw.Write(entry.Size);
                    entry.Write(bw);
                }
            }
            bw.Write(Children?.Count ?? 0);
            if (Children != null)
            {
                foreach (Rpf7File child in Children)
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

            var r = (Rpf7DirectoryEntry)AllEntries[0];
            Root = r;
            Root.Path = Path.ToLowerInvariant();// + "\\" + Root.Name;
            var stack = new Stack<Rpf7DirectoryEntry>();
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
                    if (e is Rpf7DirectoryEntry rde)
                    {
                        rde.Path = item.Path + "\\" + rde.NameLower;
                        item.Directories.Add(rde);
                        stack.Push(rde);
                    }
                    else if (e is Rpf7FileEntry rfe)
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

            foreach (Rpf7Entry entry in AllEntries)
            {
                try
                {
                    if (entry is Rpf7BinaryFileEntry binentry)
                    {
                        string lname = binentry.NameLower;
                        if (lname.EndsWith(".rpf"))
                        {
                            br.BaseStream.Position = StartPos + ((long)binentry.Offset * 512);

                            long l = binentry.GetFileSize();

                            var subfile = new Rpf7File(binentry.Name, binentry.Path, l);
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
            var files = new List<Rpf7File>();
            while (f != null)
            {
                if (f.Encryption != Rpf7Encryption.OPEN)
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
                f = f.Parent as Rpf7File;
            }

            //change encryption types, starting from the root rpf.
            files.Reverse();
            foreach (var cfile in files)
            {
                cfile.SetEncryptionType(Rpf7Encryption.OPEN);
            }

            return true;
        }
        public override byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(GetPhysicalFilePath())))
                {
                    if (f is Rpf7BinaryFileEntry bf)
                    {
                        return ExtractFileBinary(bf, br);
                    }
                    else if (f is Rpf7ResourceFileEntry rf)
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
        public byte[] ExtractFileBinary(Rpf7BinaryFileEntry entry, BinaryReader br)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset * 512);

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
                    if (IsAESEncrypted)
                    {
                        decr = Rpf7Crypto.DecryptAES(tbytes);
                    }
                    else //if (IsNGEncrypted) //assume the archive is set to NG encryption if not AES... (comment: fix for openIV modded files)
                    {
                        decr = Rpf7Crypto.DecryptNG(tbytes, entry.Name, (uint)entry.UncompressedSize);
                    }
                    //else
                    //{ }
                }

                byte[] defl = decr;

                if (entry.Size > 0) //apparently this means it's compressed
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
        public byte[] ExtractFileResource(Rpf7ResourceFileEntry entry, BinaryReader br, bool compressed = false)
        {
            br.BaseStream.Position = StartPos + ((long)entry.Offset * 512);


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
                    if (IsAESEncrypted)
                    {
                        decr = Rpf7Crypto.DecryptAES(tbytes);
                    }
                    else //if (IsNGEncrypted) //assume the archive is set to NG encryption if not AES... (comment: fix for openIV modded files)
                    {
                        decr = Rpf7Crypto.DecryptNG(tbytes, entry.Name, (uint)entry.Size);
                    }
                    //else
                    //{ }
                }

                if (compressed)
                {
                    //br.BaseStream.Position = StartPos + ((long)entry.Offset * 512);
                    //byte[] hbytes = br.ReadBytes(16);
                    //var obytes = new byte[decr.Length + 16];
                    //Buffer.BlockCopy(hbytes, 0, obytes, 0, 16);
                    //Buffer.BlockCopy(decr, 0, obytes, 16, decr.Length);
                    //return obytes;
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
                Root = new Rpf7DirectoryEntry();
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
            var stack = new Stack<Rpf7DirectoryEntry>();
            stack.Push((Rpf7DirectoryEntry)Root);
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
                    var dir = entry as Rpf7DirectoryEntry;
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
            foreach (Rpf7Entry entry in AllEntries)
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
            foreach (Rpf7Entry entry in AllEntries)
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
            uint headerusedbytes = 16 + (EntryCount * 16) + NamesLength;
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
        private Rpf7FileEntry FindFirstFileAfter(uint block)
        {
            Rpf7FileEntry nextentry = null;
            foreach (var entry in AllEntries)
            {
                var fe = entry as Rpf7FileEntry;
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
            var allfiles = new List<Rpf7FileEntry>();
            foreach (var entry in AllEntries)
            {
                var rfe = entry as Rpf7FileEntry;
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
                var e = entry as Rpf7FileEntry;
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
            uint newsize = newblockcount * 512;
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

                var pfe = (Rpf7BinaryFileEntry)ParentFileInfo;

                //parent's header will be updated with these new values.
                pfe.UncompressedSize = newsize;
                pfe.Size = 0; //archives have FileSize==0 in parent...

                
                ((Rpf7File)Parent).EnsureSpace(bw, pfe, newsize);
            }
        }
        private void RelocateFile(BinaryWriter bw, Rpf7FileEntry f, uint newblock)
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
            long source = StartPos + ((long)fbeg * 512);
            long dest = StartPos + ((long)newblock * 512);
            long newstart = dest;
            long length = (long)flen * 512;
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
            var child = FindChildArchive(f) as Rpf7File;
            if (child != null)
            {
                child.UpdateStartPos(newstart);
            }

        }
        private void EnsureSpace(BinaryWriter bw, Rpf7FileEntry e, long bytecount)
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
        private void InsertFileSpace(BinaryWriter bw, Rpf7FileEntry entry)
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
        private void WriteNewArchive(BinaryWriter bw, Rpf7Encryption encryption)
        {
            var stream = bw.BaseStream;
            Encryption = encryption;
            Version = 0x52504637; //'RPF7'
            StartPos = stream.Position;
            EnsureAllEntries();
            WriteHeader(bw);
            Size = stream.Position - StartPos;
        }
        private void UpdatePaths(Rpf7DirectoryEntry dir = null)
        {
            //recursively update paths, including in child RPFs.
            if (dir == null)
            {
                Root.Path = Path.ToLowerInvariant();
                dir = (Rpf7DirectoryEntry)Root;
            }
            foreach (var file in dir.Files)
            {
                file.Path = dir.Path + "\\" + file.NameLower;

                var binf = file as Rpf7BinaryFileEntry;
                if ((binf != null) && file.NameLower.EndsWith(".rpf"))
                {
                    var childrpf = FindChildArchive(binf) as Rpf7File;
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
            foreach (Rpf7DirectoryEntry subdir in dir.Directories)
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
                foreach (Rpf7File child in Children)
                {
                    var cpfe = child.ParentFileInfo as Rpf7FileEntry;
                    if (cpfe == null) continue;//shouldn't really happen...
                    var cpos = StartPos + (long)cpfe.Offset * 512;
                    child.UpdateStartPos(cpos);
                }
            }
        }
        private void SetEncryptionType(Rpf7Encryption encryption)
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

                    var allfiles = new List<Rpf7FileEntry>();
                    for (int i = 0; i < f.AllEntries.Count; i++)
                    {
                        var entry = f.AllEntries[i] as Rpf7FileEntry;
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
                            var source = f.StartPos + (long)sourceblock * 512;
                            var dest = f.StartPos + (long)destblock * 512;
                            var remlength = (long)blockcount * 512;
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

                            var entryrpf = f.FindChildArchive(entry) as Rpf7File;
                            if (entryrpf != null)
                            {
                                entryrpf.UpdateStartPos(f.StartPos + (long)entry.Offset * 512);
                            }
                        }
                        else if (sourceblock != destblock)
                        { }//shouldn't get here...

                        destblock += blockcount;
                    }

                    f.Size = (long)destblock * 512;

                    f.WriteHeader(bw);

                    var pfe = f.ParentFileInfo as Rpf7BinaryFileEntry;
                    if (pfe != null)
                    {
                        //make sure to also update the parent archive file entry, if there is one
                        pfe.UncompressedSize = (uint)f.Size;
                        pfe.Size = 0;
                        var p = f.Parent as Rpf7File;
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
                var fentry = entry as Rpf7FileEntry;
                if (fentry != null)
                {
                    blockcount += GetBlockCount(fentry.GetFileSize());
                }
            }

            return (long)blockcount * 512;
        }

        public static Rpf7File CreateNew(string gtafolder, string relpath, Rpf7Encryption encryption = Rpf7Encryption.OPEN)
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

            var file = new Rpf7File(fpath, relpath);

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    file.WriteNewArchive(bw, encryption);
                }
            }

            return file;
        }
        public static Rpf7File CreateNew(Rpf7DirectoryEntry dir, string name, Rpf7Encryption encryption = Rpf7Encryption.OPEN)
        {
            //create a new empty RPF inside the given parent RPF directory.

            string namel = name.ToLowerInvariant();
            var parent = (Rpf7File)dir.Archive;
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;

            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var file = new Rpf7File(name, rpath, 512);//empty RPF is 512 bytes...
            file.Parent = parent;
            file.ParentFileInfo = new Rpf7BinaryFileEntry();

            var entry = (Rpf7BinaryFileEntry)file.ParentFileInfo;
            entry.Parent = dir;
            entry.Offset = 0;//InsertFileSpace will update this
            entry.Size = 0;
            entry.UncompressedSize = (uint)file.Size;
            entry.EncryptionType = 0;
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

                    fstream.Position = parent.StartPos + entry.Offset * 512;

                    file.WriteNewArchive(bw, encryption);
                }
            }

            return file;
        }
        public static Rpf7DirectoryEntry CreateDirectory(Rpf7DirectoryEntry dir, string name)
        {
            //create a new directory inside the given parent dir

            var parent = (Rpf7File)dir.Archive;
            string namel = name.ToLowerInvariant();
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;

            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var entry = new Rpf7DirectoryEntry();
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
        public static Rpf7FileEntry CreateFile(Rpf7DirectoryEntry dir, string name, byte[] data, bool overwrite = true)
        {
            string namel = name.ToLowerInvariant();
            if (overwrite)
            {
                foreach (Rpf7Entry exfile in dir.Files)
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

            var parent = (Rpf7File)dir.Archive;
            string fpath = parent.GetPhysicalFilePath();
            string rpath = dir.Path + "\\" + namel;
            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }


            Rpf7FileEntry entry = null;
            uint len = (uint)data.Length;


            bool isrpf = false;
            bool isawc = false;
            uint hdr = 0;
            if (len >= 16)
            {
                hdr = BitConverter.ToUInt32(data, 0);
            }

            if (hdr == 0x37435352) //'RSC7'
            {
                //RSC header is present... import as resource
                var rentry = new Rpf7ResourceFileEntry();
                var version = BitConverter.ToUInt32(data, 4);
                rentry.VirtualFlags = BitConverter.ToUInt32(data, 8);
                rentry.PhysicalFlags = BitConverter.ToUInt32(data, 12);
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

            if (namel.EndsWith(".rpf") && (hdr == 0x52504637)) //'RPF7'
            {
                isrpf = true;
            }
            if (namel.EndsWith(".awc"))
            {
                isawc = true;
            }

            if (entry == null)
            {
                //no RSC7 header present, import as a binary file.
                var compressed = (isrpf || isawc) ? data : BufferUtil.Compress(data);
                var bentry = new Rpf7BinaryFileEntry();
                bentry.EncryptionType = 0;//TODO: binary encryption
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
                    long bbeg = parent.StartPos + (entry.Offset * 512);
                    long bend = bbeg + (GetBlockCount(entry.GetFileSize()) * 512);
                    fstream.Position = bbeg;
                    fstream.Write(data, 0, data.Length);
                    WritePadding(fstream, bend); //write 0's until the end of the block.
                }
            }


            if (isrpf)
            {
                //importing a raw RPF archive. create the new RpfFile object, and read its headers etc.
                var file = new Rpf7File(name, rpath, data.LongLength);
                file.Parent = parent;
                file.ParentFileInfo = entry as Rpf7BinaryFileEntry;
                file.StartPos = parent.StartPos + (entry.Offset * 512);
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
        public static void RenameArchive(Rpf7File file, string newname)
        {
            //updates all items in the RPF with the new path - no actual file changes made here
            //(since all the paths are generated at runtime and not stored)

            file.Name = newname;
            file.Path = GetParentPath(file.Path) + newname;
            file.FilePath = GetParentPath(file.FilePath) + newname;

            file.UpdatePaths();

        }
        public static void RenameEntry(Rpf7Entry entry, string newname)
        {
            //rename the entry in the RPF header... 
            //also make sure any relevant child paths are updated...

            string dirpath = GetParentPath(entry.Path);

            entry.Name = newname;
            entry.Path = dirpath + newname;

            string sname = entry.ShortNameLower;
            JenkIndex.Ensure(sname, "GTA5");//could be anything... but it needs to be there

            var parent = (Rpf7File)entry.Archive;
            string fpath = parent.GetPhysicalFilePath();

            using (var fstream = File.Open(fpath, FileMode.Open, FileAccess.ReadWrite))
            {
                using (var bw = new BinaryWriter(fstream))
                {
                    parent.EnsureAllEntries();
                    parent.WriteHeader(bw);
                }
            }

            if (entry is Rpf7DirectoryEntry dir)
            {
                //a folder was renamed, make sure all its children's paths get updated
                parent.UpdatePaths(dir);
            }

        }
        public static void DeleteEntry(Rpf7Entry entry)
        {
            //delete this entry from the RPF header.
            //also remove any references to this item in its parent directory...
            //if this is a directory entry, this will delete the contents first

            var parent = (Rpf7File)entry.Archive;
            string fpath = parent.GetPhysicalFilePath();
            if (!File.Exists(fpath))
            {
                throw new Exception("Root RPF file " + fpath + " does not exist!");
            }

            var entryasdir = entry as Rpf7DirectoryEntry;
            var entryasfile = entry as Rpf7FileEntry;//it has to be one or the other...

            if (entryasdir != null)
            {
                var deldirs = entryasdir.Directories.ToArray();
                var delfiles = entryasdir.Files.ToArray();
                foreach (Rpf7Entry deldir in deldirs)
                {
                    DeleteEntry(deldir);
                }
                foreach (Rpf7Entry delfile in delfiles)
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
            if (entryasfile != null)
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
            string dirpath = path.Replace('/', '\\');//just to make sure..
            int lidx = dirpath.LastIndexOf('\\');
            if (lidx > 0)
            {
                dirpath = dirpath.Substring(0, lidx + 1);
            }
            if (!dirpath.EndsWith("\\"))
            {
                dirpath = dirpath + "\\";
            }
            return dirpath;
        }

    }
    [TC(typeof(EXP))] public abstract class Rpf7Entry : GameArchiveEntryBase, GameArchiveEntry
    {
        private string _Attributes;
        public override string Attributes
        {
            get
            {
                if (_Attributes == null)
                {
                    _Attributes = "";
                    if (this is Rpf7ResourceFileEntry)
                    {
                        var resf = this as Rpf7ResourceFileEntry;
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

        public uint TypeID { get; set; }
        public uint NameOffset { get; set; }

        public abstract void Read(BinaryReader r);
        public abstract void Write(BinaryWriter w);

        public static Rpf7Entry ReadEntry(GameArchive a, BinaryReader r)
        {
            var spos = r.BaseStream.Position;
            r.BaseStream.Position += 4;
            uint t = r.ReadUInt32();
            Rpf7Entry e;
            if (t == 0x7fffff00) //directory entry
            {
                e = new Rpf7DirectoryEntry();
            }
            else if ((t & 0x80000000) == 0) //binary file entry
            {
                e = new Rpf7BinaryFileEntry();
            }
            else //assume resource file entry
            {
                e = new Rpf7ResourceFileEntry();
            }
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
    [TC(typeof(EXP))] public class Rpf7DirectoryEntry : Rpf7Entry, GameArchiveDirectory
    {
        public uint EntriesIndex { get; set; }
        public uint EntriesCount { get; set; }

        public List<GameArchiveDirectory> Directories { get; set; } = new List<GameArchiveDirectory>();
        public List<GameArchiveFileInfo> Files { get; set; } = new List<GameArchiveFileInfo>();

        public override void Read(BinaryReader r)
        {
            NameOffset = r.ReadUInt32();
            TypeID = r.ReadUInt32(); //0x7FFFFF00u
            EntriesIndex = r.ReadUInt32();
            EntriesCount = r.ReadUInt32();
        }
        public override void Write(BinaryWriter w)
        {
            w.Write(NameOffset);
            w.Write(0x7FFFFF00u);
            w.Write(EntriesIndex);
            w.Write(EntriesCount);
        }

        public override string ToString()
        {
            return "Directory: " + Path;
        }
    }
    [TC(typeof(EXP))] public abstract class Rpf7FileEntry : Rpf7Entry, GameArchiveFileInfo
    {
        public uint Offset { get; set; }
        public bool IsArchive { get => NameLower?.EndsWith(".rpf") ?? false; }

        public override void Read(BinaryReader r)
        {
            ulong buf = r.ReadUInt64();
            NameOffset = (uint)buf & 0xFFFF;
            Size = (uint)(buf >> 16) & 0xFFFFFF;
            Offset = (uint)(buf >> 40) & 0xFFFFFF;
        }
        public override void Write(BinaryWriter w)
        {
            ulong b = 0;
            b += ((ulong)NameOffset & 0xFFFF);
            b += ((ulong)Size & 0xFFFFFF) << 16;
            b += ((ulong)Offset & 0xFFFFFF) << 40;
            w.Write(b);
        }

        public abstract long GetFileSize();
    }
    [TC(typeof(EXP))] public class Rpf7BinaryFileEntry : Rpf7FileEntry
    {
        public long UncompressedSize { get; set; }
        public uint EncryptionType { get; set; }

        public override void Read(BinaryReader r)
        {
            base.Read(r);
            UncompressedSize = r.ReadUInt32();
            EncryptionType = r.ReadUInt32();
            IsEncrypted = (EncryptionType == 1);

            if (EncryptionType > 1) throw new Exception("Error in RPF7 binary file entry: EncryptionType is " + EncryptionType.ToString() + ", should be 0 or 1.");
        }
        public override void Write(BinaryWriter w)
        {
            base.Write(w);
            w.Write((uint)UncompressedSize);
            w.Write(EncryptionType);// IsEncrypted ? 1u : 0u);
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
    [TC(typeof(EXP))] public class Rpf7ResourceFileEntry : Rpf7FileEntry
    {
        public Rpf7ResourcePageFlags VirtualFlags { get; set; }
        public Rpf7ResourcePageFlags PhysicalFlags { get; set; }


        public static int GetSizeFromFlags(uint flags)
        {
            //dexfx simplified version
            var s0 = ((flags >> 27) & 0x1) << 0;   // 1 bit  - 27        (*1)
            var s1 = ((flags >> 26) & 0x1) << 1;   // 1 bit  - 26        (*2)
            var s2 = ((flags >> 25) & 0x1) << 2;   // 1 bit  - 25        (*4)
            var s3 = ((flags >> 24) & 0x1) << 3;   // 1 bit  - 24        (*8)
            var s4 = ((flags >> 17) & 0x7F) << 4;   // 7 bits - 17 - 23   (*16)   (max 127 * 16)
            var s5 = ((flags >> 11) & 0x3F) << 5;   // 6 bits - 11 - 16   (*32)   (max 63  * 32)
            var s6 = ((flags >> 7) & 0xF) << 6;   // 4 bits - 7  - 10   (*64)   (max 15  * 64)
            var s7 = ((flags >> 5) & 0x3) << 7;   // 2 bits - 5  - 6    (*128)  (max 3   * 128)
            var s8 = ((flags >> 4) & 0x1) << 8;   // 1 bit  - 4         (*256)
            var ss = ((flags >> 0) & 0xF);         // 4 bits - 0  - 3
            var baseSize = 0x200 << (int)ss;
            var size = baseSize * (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8);
            return (int)size;


            #region dexyfex testing
            //var type = flags >> 28;
            //var test = GetFlagsFromSize((int)size, type);
            //s0 = ((test >> 27) & 0x1) << 0;   // 1 bit  - 27        (*1)
            //s1 = ((test >> 26) & 0x1) << 1;   // 1 bit  - 26        (*2)
            //s2 = ((test >> 25) & 0x1) << 2;   // 1 bit  - 25        (*4)
            //s3 = ((test >> 24) & 0x1) << 3;   // 1 bit  - 24        (*8)
            //s4 = ((test >> 17) & 0x7F) << 4;   // 7 bits - 17 - 23   (*16)   (max 127 * 16)
            //s5 = ((test >> 11) & 0x3F) << 5;   // 6 bits - 11 - 16   (*32)   (max 63  * 32)
            //s6 = ((test >> 7) & 0xF) << 6;   // 4 bits - 7  - 10   (*64)   (max 15  * 64)
            //s7 = ((test >> 5) & 0x3) << 7;   // 2 bits - 5  - 6    (*128)  (max 3   * 128)
            //s8 = ((test >> 4) & 0x1) << 8;   // 1 bit  - 4         (*256)
            //ss = ((test >> 0) & 0xF);         // 4 bits - 0  - 3
            //baseSize = 0x200 << (int)ss;
            //var tsize = baseSize * (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8);
            //if (tsize != size)
            //{ }


            //if (s8 == 256)
            //{ }
            //if ((s0 != 0) || (s1 != 0) || (s2 != 0) || (s3 != 0))
            //{ }


            //return (int)size;

            //examples:
            //size:8192,    ss:0,             s4:1                              (ytd)
            //size:16384,   ss:0,                    s5:1                       (ytyp)
            //size:24576,   ss:0,             s4:1,  s5:1                       (ytyp)
            //size:40960,   ss:0,             s4:1,  s5:2                       (ytyp)
            //size:49152,   ss:0,             s4:2,  s5:2                       (ytyp)
            //size:237568,  ss:0,             s4:5,               s7:1, s8:1    (yft)
            //size:262144,  ss:1,                                       s8:1    (yft)
            //size:589824,  ss:1,                           s6:9                (ytd)
            //size:663552,  ss:1,       s3:1, s4:12,        s6:1, s7:3          (ydd) 
            //size:606208,  ss:2,       s3:1, s4:2,                     s8:1    (ydr)
            //size:958464,  ss:2, s2:1,       s4:1,         s6:3,       s8:1    (ydr)
            //size:966656,  ss:2,       s3:1, s4:1,         s6:3,       s8:1    (ydr)
            //size:1695744, ss:2, s2:1, s3:1, s4:5,  s5:3,        s7:3, s8:1    (ydr)
            //size:2768896, ss:3, s2:1,       s4:24, s5:1,  s6:4                (ydd)
            //size:4063232, ss:4,             s4:15,              s7:2          (ytd)
            //size:8650752, ss:5,             s4:13,        s6:5                (ytd)




            #endregion



            #region  original neo version (system)
            //const int RESOURCE_IDENT = 0x37435352;
            //const int BASE_SIZE = 0x2000;
            //var SystemPagesDiv16 = (int)(SystemFlags >> 27) & 0x1;
            //var SystemPagesDiv8 = (int)(SystemFlags >> 26) & 0x1;
            //var SystemPagesDiv4 = (int)(SystemFlags >> 25) & 0x1;
            //var SystemPagesDiv2 = (int)(SystemFlags >> 24) & 0x1;
            //var SystemPagesMul1 = (int)(SystemFlags >> 17) & 0x7F;
            //var SystemPagesMul2 = (int)(SystemFlags >> 11) & 0x3F;
            //var SystemPagesMul4 = (int)(SystemFlags >> 7) & 0xF;
            //var SystemPagesMul8 = (int)(SystemFlags >> 5) & 0x3;
            //var SystemPagesMul16 = (int)(SystemFlags >> 4) & 0x1;
            //var SystemPagesSizeShift = (int)(SystemFlags >> 0) & 0xF;
            //var systemBaseSize = BASE_SIZE << SystemPagesSizeShift;
            //return
            //    (systemBaseSize * SystemPagesDiv16) / 16 +
            //    (systemBaseSize * SystemPagesDiv8) / 8 +
            //    (systemBaseSize * SystemPagesDiv4) / 4 +
            //    (systemBaseSize * SystemPagesDiv2) / 2 +
            //    (systemBaseSize * SystemPagesMul1) * 1 +
            //    (systemBaseSize * SystemPagesMul2) * 2 +
            //    (systemBaseSize * SystemPagesMul4) * 4 +
            //    (systemBaseSize * SystemPagesMul8) * 8 +
            //    (systemBaseSize * SystemPagesMul16) * 16;
            #endregion


            #region  original neo version (graphics)
            //const int RESOURCE_IDENT = 0x37435352;
            //const int BASE_SIZE = 0x2000;
            //var GraphicsPagesDiv16 = (int)(GraphicsFlags >> 27) & 0x1;
            //var GraphicsPagesDiv8 = (int)(GraphicsFlags >> 26) & 0x1;
            //var GraphicsPagesDiv4 = (int)(GraphicsFlags >> 25) & 0x1;
            //var GraphicsPagesDiv2 = (int)(GraphicsFlags >> 24) & 0x1;
            //var GraphicsPagesMul1 = (int)(GraphicsFlags >> 17) & 0x7F;
            //var GraphicsPagesMul2 = (int)(GraphicsFlags >> 11) & 0x3F;
            //var GraphicsPagesMul4 = (int)(GraphicsFlags >> 7) & 0xF;
            //var GraphicsPagesMul8 = (int)(GraphicsFlags >> 5) & 0x3;
            //var GraphicsPagesMul16 = (int)(GraphicsFlags >> 4) & 0x1;
            //var GraphicsPagesSizeShift = (int)(GraphicsFlags >> 0) & 0xF;
            //var graphicsBaseSize = BASE_SIZE << GraphicsPagesSizeShift;
            //return
            //    graphicsBaseSize * GraphicsPagesDiv16 / 16 +
            //    graphicsBaseSize * GraphicsPagesDiv8 / 8 +
            //    graphicsBaseSize * GraphicsPagesDiv4 / 4 +
            //    graphicsBaseSize * GraphicsPagesDiv2 / 2 +
            //    graphicsBaseSize * GraphicsPagesMul1 * 1 +
            //    graphicsBaseSize * GraphicsPagesMul2 * 2 +
            //    graphicsBaseSize * GraphicsPagesMul4 * 4 +
            //    graphicsBaseSize * GraphicsPagesMul8 * 8 +
            //    graphicsBaseSize * GraphicsPagesMul16 * 16;
            #endregion

        }
        public static uint GetFlagsFromSize(int size, uint version)
        {
            //WIP - may make crashes :(
            //type: see SystemSize and GraphicsSize below

            //aim for s4: blocksize (0 remainder for 0x2000 block) 
            int origsize = size;
            int remainder = size & 0x1FF;
            int blocksize = 0x200;
            if (remainder != 0)
            {
                size = (size - remainder) + blocksize; //round up to the minimum blocksize
            }

            uint blockcount = (uint)size >> 9; //how many blocks of the minimum size (0x200)
            uint ss = 0;
            while (blockcount > 1024)
            {
                ss++;
                blockcount = blockcount >> 1;
            }
            if (ss > 0)
            {
                size = origsize;
                blocksize = blocksize << (int)ss; //adjust the block size to reduce the block count.
                remainder = size & blocksize;
                if (remainder != 0)
                {
                    size = (size - remainder) + blocksize; //readjust size with round-up
                }
            }

            var s0 = (blockcount >> 0) & 0x1;  //*1         X
            var s1 = (blockcount >> 1) & 0x1;  //*2          X
            var s2 = (blockcount >> 2) & 0x1;  //*4           X
            var s3 = (blockcount >> 3) & 0x1;  //*8            X
            var s4 = (blockcount >> 4) & 0x7F; //*16  7 bits    XXXXXXX
            var s5 = (blockcount >> 5) & 0x3F; //*32  6 bits           XXXXXX
            var s6 = (blockcount >> 6) & 0xF;  //*64  4 bits                 XXXX
            var s7 = (blockcount >> 7) & 0x3;  //*128 2 bits                     XX
            var s8 = (blockcount >> 8) & 0x1;  //*256                              X

            if (ss > 4)
            { }
            if (s4 > 0x7F)
            { } //too big...
            //needs more work to include higher bits..


            uint f = 0;
            f |= (version & 0xF) << 28;
            f |= (s0 & 0x1) << 27;
            f |= (s1 & 0x1) << 26;
            f |= (s2 & 0x1) << 25;
            f |= (s3 & 0x1) << 24;
            f |= (s4 & 0x7F) << 17;
            f |= (ss & 0xF);



            return f;


            //var s0 = ((flags >> 27) & 0x1) << 0;   // 1 bit  - 27        (*1)
            //var s1 = ((flags >> 26) & 0x1) << 1;   // 1 bit  - 26        (*2)
            //var s2 = ((flags >> 25) & 0x1) << 2;   // 1 bit  - 25        (*4)
            //var s3 = ((flags >> 24) & 0x1) << 3;   // 1 bit  - 24        (*8)
            //var s4 = ((flags >> 17) & 0x7F) << 4;   // 7 bits - 17 - 23   (*16)   (max 127 * 16)
            //var s5 = ((flags >> 11) & 0x3F) << 5;   // 6 bits - 11 - 16   (*32)   (max 63  * 32)
            //var s6 = ((flags >> 7) & 0xF) << 6;   // 4 bits - 7  - 10   (*64)   (max 15  * 64)
            //var s7 = ((flags >> 5) & 0x3) << 7;   // 2 bits - 5  - 6    (*128)  (max 3   * 128)
            //var s8 = ((flags >> 4) & 0x1) << 8;   // 1 bit  - 4         (*256)
            //var ss = ((flags >> 0) & 0xF);         // 4 bits - 0  - 3
            //var baseSize = 0x200 << (int)ss;
            //var size = baseSize * (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8);


        }
        public static uint GetFlagsFromBlocks(uint blockCount, uint blockSize, uint version)
        {

            //dexfx test version - seems to work mostly...

            uint s0 = 0;
            uint s1 = 0;
            uint s2 = 0;
            uint s3 = 0;
            uint s4 = 0;
            uint s5 = 0;
            uint s6 = 0;
            uint s7 = 0;
            uint s8 = 0;
            uint ss = 0;

            uint bst = blockSize;
            if (blockCount > 0)
            {
                while (bst > 0x200) //ss is number of bits to shift 0x200 to get blocksize...
                {
                    ss++;
                    bst = bst >> 1;
                }
            }
            s0 = (blockCount >> 0) & 0x1;  //*1         X
            s1 = (blockCount >> 1) & 0x1;  //*2          X
            s2 = (blockCount >> 2) & 0x1;  //*4           X
            s3 = (blockCount >> 3) & 0x1;  //*8            X
            s4 = (blockCount >> 4) & 0x7F; //*16  7 bits    XXXXXXX
            //s5 = (blockCount >> 5) & 0x3F; //*32  6 bits           XXXXXX
            //s6 = (blockCount >> 6) & 0xF;  //*64  4 bits                 XXXX
            //s7 = (blockCount >> 7) & 0x3;  //*128 2 bits                     XX
            //s8 = (blockCount >> 8) & 0x1;  //*256                              X


            //if (blockCount > 0)
            //{
            //    var curblocksize = 0x2000u;
            //    var totsize = blockCount * blockSize;
            //    var totcount = totsize / curblocksize;
            //    if ((totsize % curblocksize) > 0) totcount++;
            //    ss = 4;
            //    while (totcount > 0x7f)
            //    {
            //        ss++;
            //        curblocksize = curblocksize << 1;
            //        totcount = totsize / curblocksize;
            //        if ((totsize % curblocksize) > 0) totcount++;
            //        if (ss >= 16)
            //        { break; }
            //    }
            //    s4 = totcount >> 4;
            //    s3 = (totcount >> 3) & 1;
            //    s2 = (totcount >> 2) & 1;
            //    s1 = (totcount >> 1) & 1;
            //    s0 = (totcount >> 0) & 1;
            //}



            if (ss > 0xF)
            { } //too big...
            if (s4 > 0x7F)
            { } //too big...
            //needs more work to include higher bits..


            uint f = 0;
            f |= (version & 0xF) << 28;
            f |= (s0 & 0x1) << 27;
            f |= (s1 & 0x1) << 26;
            f |= (s2 & 0x1) << 25;
            f |= (s3 & 0x1) << 24;
            f |= (s4 & 0x7F) << 17;
            f |= (s5 & 0x3F) << 11;
            f |= (s6 & 0xF) << 7;
            f |= (s7 & 0x3) << 5;
            f |= (s8 & 0x1) << 4;
            f |= (ss & 0xF);



            return f;
        }
        public static int GetVersionFromFlags(uint sysFlags, uint gfxFlags)
        {
            var sv = (sysFlags >> 28) & 0xF;
            var gv = (gfxFlags >> 28) & 0xF;
            return (int)((sv << 4) + gv);
        }


        public int Version
        {
            get
            {
                return GetVersionFromFlags(VirtualFlags, PhysicalFlags);
            }
        }


        public int VirtualSize
        {
            get
            {
                return (int)VirtualFlags.Size;
            }
        }
        public int PhysicalSize
        {
            get
            {
                return (int)PhysicalFlags.Size;
            }
        }


        public override void Read(BinaryReader r)
        {
            base.Read(r);
            Offset = Offset & 0x7FFFFF; //the high bit seems to flag that this is a resource

            VirtualFlags = r.ReadUInt32();
            PhysicalFlags = r.ReadUInt32();

        }
        public override void Write(BinaryWriter w)
        {
            var fs = Size;
            if (Size > 0xFFFFFF) Size = 0xFFFFFF;//will also need to make sure the RSC header is updated...
            Offset = Offset | 0x800000;
            base.Write(w);
            Offset = Offset & 0x7FFFFF; //the high bit seems to flag that this is a resource
            Size = fs;

            w.Write(VirtualFlags);
            w.Write(PhysicalFlags);
        }
        
        public override long GetFileSize()
        {
            return (Size == 0) ? (VirtualSize + PhysicalSize) : Size;
        }

        public override string ToString()
        {
            return "Resource file: " + Path;
        }


        public static Rpf7ResourceFileEntry Create(ref byte[] data, uint ver)
        {
            var e = new Rpf7ResourceFileEntry();

            //hopefully this data has an RSC7 header...
            uint rsc7 = BitConverter.ToUInt32(data, 0);
            if (rsc7 == 0x37435352) //RSC7 header present!
            {
                int version = BitConverter.ToInt32(data, 4);//use this instead of what was given...?
                e.VirtualFlags = BitConverter.ToUInt32(data, 8);
                e.PhysicalFlags = BitConverter.ToUInt32(data, 12);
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
                e.VirtualFlags = GetFlagsFromSize(data.Length, 0);
                e.PhysicalFlags = GetFlagsFromSize(0, ver);
            }

            e.Name = "";

            return e;
        }

        public byte[] AddResourceHeader(byte[] data)
        {
            if (data == null) return null;
            byte[] newdata = new byte[data.Length + 16];
            byte[] h1 = BitConverter.GetBytes((uint)0x37435352);
            byte[] h2 = BitConverter.GetBytes(Version);
            byte[] h3 = BitConverter.GetBytes(VirtualFlags);
            byte[] h4 = BitConverter.GetBytes(PhysicalFlags);
            Buffer.BlockCopy(h1, 0, newdata, 0, 4);
            Buffer.BlockCopy(h2, 0, newdata, 4, 4);
            Buffer.BlockCopy(h3, 0, newdata, 8, 4);
            Buffer.BlockCopy(h4, 0, newdata, 12, 4);
            Buffer.BlockCopy(data, 0, newdata, 16, data.Length);
            return newdata;
        }
        public static byte[] AddResourceHeader(byte[] data, uint version, uint virtualFlags, uint physicalFlags)
        {
            if (data == null) return null;
            byte[] newdata = new byte[data.Length + 16];
            byte[] h1 = BitConverter.GetBytes((uint)0x37435352);
            byte[] h2 = BitConverter.GetBytes(version);
            byte[] h3 = BitConverter.GetBytes(virtualFlags);
            byte[] h4 = BitConverter.GetBytes(physicalFlags);
            Buffer.BlockCopy(h1, 0, newdata, 0, 4);
            Buffer.BlockCopy(h2, 0, newdata, 4, 4);
            Buffer.BlockCopy(h3, 0, newdata, 8, 4);
            Buffer.BlockCopy(h4, 0, newdata, 12, 4);
            Buffer.BlockCopy(data, 0, newdata, 16, data.Length);
            return newdata;
        }

    }

    [TC(typeof(EXP))] public struct Rpf7ResourcePageFlags
    {
        public uint Value { get; set; }

        public Rpf7ResourcePage[] Pages
        {
            get
            {
                var count = Count;
                if (count == 0) return null;
                var pages = new Rpf7ResourcePage[count];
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
                        pages[n] = new Rpf7ResourcePage() { Size = s, Offset = o };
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



        public Rpf7ResourcePageFlags(uint v)
        {
            Value = v;
        }

        public Rpf7ResourcePageFlags(uint[] pageCounts, uint baseShift)
        {
            var v = baseShift & 0xF;
            if (pageCounts != null)
            {
                v += (pageCounts[0] & 0x1) << 4;
                v += (pageCounts[1] & 0x3) << 5;
                v += (pageCounts[2] & 0xF) << 7;
                v += (pageCounts[3] & 0x3F) << 11;
                v += (pageCounts[4] & 0x7F) << 17;
                v += (pageCounts[5] & 0x1) << 24;
                v += (pageCounts[6] & 0x1) << 25;
                v += (pageCounts[7] & 0x1) << 26;
                v += (pageCounts[8] & 0x1) << 27;
            }
            Value = v;
        }


        public static implicit operator uint(Rpf7ResourcePageFlags f)
        {
            return f.Value;  //implicit conversion
        }
        public static implicit operator Rpf7ResourcePageFlags(uint v)
        {
            return new Rpf7ResourcePageFlags(v);
        }

        public override string ToString()
        {
            return "Size: " + Size.ToString() + ", Pages: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rpf7ResourcePage
    {
        public uint Size { get; set; }
        public uint Offset { get; set; }

        public override string ToString()
        {
            return Size.ToString() + ": " + Offset.ToString();
        }
    }

    public enum Rpf7Encryption : uint
    {
        NONE = 0, //some modded RPF's may use this
        OPEN = 0x4E45504F, //1313165391 "OPEN", ie. "no encryption"
        AES = 0x0FFFFFF9, //268435449
        NG = 0x0FEFFFFF, //267386879
    }

    public enum Rpf7FileExt : byte
    {
        //this enum is used for FileCache etc purposes, and doesn't represent a real value in rpf files

        rpf = 0,
        ymf = 1,
        ydr = 2,
        yft = 3,
        ydd = 4,
        ytd = 5,
        ybn = 6,
        ymt = 7,
        ysc = 8,
        mrf = 9,
        cut = 10,
        gfx = 11,
        ycd = 12,
        yld = 13,
        yed = 14,
        ypt = 15,
        ymap = 16,
        ytyp = 17,
        ypdb = 18,
        ynv = 19,
        ynd = 20,
        yvr = 21,
        ywr = 22,
        yfd = 23,

        bin = 24,

        count = 25,
    }
}
