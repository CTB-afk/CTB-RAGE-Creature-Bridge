using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    public class Rsc8DataReader : BlockReader
    {
        private const ulong VIRTUAL_BASE = 0x50000000;
        private const ulong PHYSICAL_BASE = 0x60000000;

        public Rpf8FileEntry FileEntry;
        public DataEndianess Endianess;//TODO: implement big endian reads?
        public int VirtualSize;
        public int PhysicalSize;

        public Rsc8DataReader(Rpf8FileEntry entry, byte[] data, DataEndianess endianess = DataEndianess.LittleEndian)
        {
            FileEntry = entry;
            Endianess = endianess;
            Data = data;
            VirtualSize = (int)entry.VirtualSize;
            PhysicalSize = (int)entry.PhysicalSize;
            Position = 0x50000000;
        }

        public override int GetDataOffset()
        {
            if ((Position & VIRTUAL_BASE) == VIRTUAL_BASE)
            {
                return (int)(Position & 0x0FFFFFFF);
            }
            if ((Position & PHYSICAL_BASE) == PHYSICAL_BASE)
            {
                return (int)(Position & 0x1FFFFFFF) + VirtualSize;
            }
            throw new Exception("Invalid Position. Possibly the file is corrupted.");
        }

        public T ReadBlock<T>(Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            if (Position == 0) return default(T);
            if (BlockPool.TryGetValue(Position, out var exitem))
            {
                if (exitem is T exblock)
                {
                    Position += exblock.BlockLength;
                    return exblock;
                }
            }
            var block = (createFunc != null) ? createFunc(this) : new T();
            BlockPool[Position] = block;
            block.FilePosition = Position;
            block.Read(this);
            return block;
        }
        public T ReadBlock<T>(ulong position, Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            if (position == 0) return default(T);
            var p = Position;
            Position = position;
            var b = ReadBlock<T>(createFunc);
            Position = p;
            return b;
        }

        public Rsc8Str ReadStr()
        {
            var str = new Rsc8Str();
            str.Read(this);
            return str;
        }
        public Rsc8StrA ReadStrA()
        {
            var str = new Rsc8StrA();
            str.Read(this);
            return str;
        }
        public Rsc8Arr<T> ReadArr<T>() where T : unmanaged
        {
            var arr = new Rsc8Arr<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc8Arr32<T> ReadArr32<T>() where T : unmanaged
        {
            var arr = new Rsc8Arr32<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc8Lst<T> ReadLst<T>() where T : Rsc8Block, new()
        {
            var arr = new Rsc8Lst<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc8Ptr<T> ReadPtr<T>(Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            var ptr = new Rsc8Ptr<T>();
            ptr.Read(this, createFunc);
            return ptr;
        }
        public Rsc8Ptr<T> ReadPtrPtr<T>() where T : Rsc8Block, new()
        {
            var ptr = new Rsc8Ptr<T>();
            ptr.ReadPtr(this);
            return ptr;
        }
        public Rsc8Ptr<T> ReadPtrItem<T>(Rsc8Ptr<T> ptr, Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            ptr.ReadItem(this, createFunc);
            return ptr;
        }
        public Rsc8PtrArr<T> ReadPtrArr<T>(Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            var arr = new Rsc8PtrArr<T>();
            arr.Read(this, createFunc);
            return arr;
        }
        public Rsc8PtrArr32<T> ReadPtrArr32<T>(Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            var arr = new Rsc8PtrArr32<T>();
            arr.Read(this, createFunc);
            return arr;
        }
        public Rsc8ArrArr<T> ReadArrArrPtrs<T>() where T : unmanaged
        {
            var arr = new Rsc8ArrArr<T>();
            arr.ReadPtrs(this);
            return arr;
        }
        public Rsc8ArrArr<T> ReadArrArrItems<T>(Rsc8ArrArr<T> arr, uint count) where T : unmanaged
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc8RawArr<T> ReadRawArrPtr<T>() where T : unmanaged
        {
            var arr = new Rsc8RawArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc8RawArr<T> ReadRawArrItems<T>(Rsc8RawArr<T> arr, uint count) where T : unmanaged
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc8RawLst<T> ReadRawLstPtr<T>() where T : Rsc8Block, new()
        {
            var arr = new Rsc8RawLst<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc8RawLst<T> ReadRawLstItems<T>(Rsc8RawLst<T> arr, uint count) where T : Rsc8Block, new()
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc8RawPtrArr<T> ReadRawPtrArrPtr<T>() where T : Rsc8Block, new()
        {
            var arr = new Rsc8RawPtrArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc8RawPtrArr<T> ReadRawPtrArrItems<T>(Rsc8RawPtrArr<T> arr, uint count, Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            arr.ReadItems(this, count, createFunc);
            return arr;
        }

        public static BlockAnalyzer Analyze<T>(Rpf8ResourceFileEntry rfe, byte[] data, Func<Rsc8DataReader, T> createFunc = null) where T : Rsc8Block, new()
        {
            var r = new Rsc8DataReader(rfe, data);
            var block = r.ReadBlock<T>(createFunc);
            var analyzer = new BlockAnalyzer(r, rfe);
            return analyzer;
        }
    }
    public class Rsc8DataWriter : BlockWriter
    {
        public HashSet<object> PhysicalBlocks = new HashSet<object>();


        protected override BuilderPageSet BuildPages(List<BuilderBlock> blocks, int numPageSizes, int pageSizeRange, uint baseSizeStart)
        {
            var result = new BuilderPageSet(null, 0, 0, 0, 0);
            var blockset = new BuilderBlockSet(blocks);
            var rootblock = blockset.RootBlock;
            if (blocks.Count == 0) return result;

            var largestBlockSize = 0ul; // find largest structure
            var smallestBlockSize = 0xFFFFFFFFFFFFFFFFu;//and the smallest
            var totalBlockSize = 0ul;
            foreach (var block in blocks)
            {
                var blockLength = block.Length;
                totalBlockSize += blockLength;
                if (largestBlockSize < blockLength)
                {
                    largestBlockSize = blockLength;
                }
                if (smallestBlockSize > blockLength)
                {
                    smallestBlockSize = blockLength;
                }
            }

            var startPage = 1;
            var p2size = totalBlockSize % 0x10000;
            var p1size = totalBlockSize - p2size;
            if (p1size == 0) startPage = 2;
            else if (p1size < largestBlockSize) p1size += 0x10000;
            if (smallestBlockSize > 0x8000)
            {
                p1size = totalBlockSize + 0x10000;
                p2size = 0;
            }

            while (true)
            {
                var pagingok = true;
                var currentPage = startPage;
                var currentPosition = 0ul;
                var currentPageSpace = (startPage == 1) ? p1size : 0x10000;
                while (true)
                {
                    var isroot = (rootblock != null) && (currentPosition == 0);
                    var block = isroot ? rootblock : blockset.TakeBestBlock(currentPosition, currentPageSpace);
                    if (block != null)
                    {
                        var blockLength = block.Length;
                        var opos = currentPosition;
                        var ba = block.Align;
                        if (ba != 0)
                        {
                            var pad = (ba - (currentPosition % ba)) % ba;
                            currentPosition += pad;
                        }

                        //add this block to the current page.
                        block.Position = currentPosition;
                        currentPosition += blockLength;
                        var usedspace = currentPosition - opos;
                        currentPageSpace -= usedspace;
                    }
                    else if (blockset.Count > 0)
                    {
                        //page 2 - leftovers
                        if (currentPage == 2)
                        {
                            //somehow overflowed the second page. so just make the first page bigger and try again. this should very rarely happen.
                            pagingok = false;
                            p1size += 0x10000;
                            currentPage = 1;
                            startPage = 1;
                            break;
                        }
                        currentPage = 2;
                        currentPosition = p1size;
                        currentPageSpace = 0x10000;
                    }
                    else
                    {
                        break;
                    }
                }
                if (currentPosition >= p1size)
                {
                    p2size = currentPosition - p1size;
                }
                else
                {
                    p2size = 0;//really shouldn't get here
                }
                if (pagingok) break;
            }

            p2size += (16 - (p2size % 16)) % 16;

            result.PageCounts = new uint[] { (p1size > 0) ? 1 : 0u, (p2size > 0) ? 1 : 0u };
            result.PageSizes = new uint[] { (uint)p1size, (uint)p2size };

            return result;
        }

        private void BuildPages2(List<BuilderBlock> blocks, out uint length, out uint pageCount)
        {
            length = 0;
            pageCount = 0;
            if (blocks.Count == 0) return;

            BuilderBlock rootBlock = null;
            var blockList = new LinkedList<BuilderBlock>();
            var templist = new List<BuilderBlock>();
            var totlen = 0ul;
            for (int i = 0; i < blocks.Count; i++)
            {
                var bb = blocks[i];
                totlen += bb.Length;
                if (bb.IsRoot) rootBlock = bb;
                else templist.Add(bb);
            }
            templist.Sort((a, b) => b.Length.CompareTo(a.Length));
            foreach (var bb in templist)
            {
                var ln = blockList.AddLast(bb);
            }


            ulong align(ulong pos, BuilderBlock block)
            {
                //var ba = block.Align;
                //if (ba == 0) return 0;
                //return (ba - (pos % ba)) % ba;
                return (16 - (pos % 16)) % 16;
            }
            var totrem = totlen;
            var p1pos = 0ul;
            var p1rem = 0ul;
            var p1end = 0ul;
            var p2pos = 0ul;
            var p1 = true;
            var error = false;
            if (rootBlock != null)
            {
                rootBlock.Position = 0;
                p1pos += rootBlock.Length;
                totrem -= rootBlock.Length;
            }
            while (blockList.Count > 0)
            {
                var b = blockList.First.Value;
                blockList.RemoveFirst();
                totrem -= b.Length;

                if (p1)
                {
                    p1pos += align(p1pos, b);//align current position as needed for this block
                    b.Position = p1pos;
                    p1pos += b.Length;

                    if (blockList.Count == 0) break;//all done already
                    if (totrem > 0x9000) continue;//no chance to go to tail yet
                    p1rem = (0x10000 - (p1pos % 0x10000)) % 0x10000;//how many bytes left in page 1
                    p1end = p1pos + p1rem;//the target length of page 1
                    if (p1rem == 0)//no remaining space in page 1, go directly to page 2
                    {
                        p1 = false;
                        continue;
                    }
                    var nb = blockList.First.Value;
                    var testpos = p1pos + align(p1pos, nb) + nb.Length;//align test position as needed for next block (using p1pos here is correct)
                    if (testpos <= p1end) continue;//next block still fits within page 1, continue iterating

                    //if got here, the next block won't fit in the first page, and predicted < 0x10000 bytes left
                    //so, find a remaining block to fill the available space of p1 before moving on to p2
                    var n = blockList.First;
                    var nv = n.Value;
                    while (n != null)
                    {
                        var test = p1pos + align(p1pos, nv) + nv.Length;
                        if (test <= p1end) break;//found the biggest block that will fit
                        n = n.Next;
                        nv = n?.Value;
                    }
                    if (n != null)
                    {
                        //found a block that will fit in the remaining space in page 1. so take it
                        p1pos += align(p1pos, nv);
                        nv.Position = p1pos;
                        p1pos += nv.Length;
                        blockList.Remove(n);
                    }
                    else
                    { }//TODO: only use one page if no block will fit in this space? (currently still use 2 pages)
                    p1 = false;
                    if (p1pos > p1end)
                    { error = true; }//overflowed page 1? how could this happen?
                }
                else
                {
                    //tail page. just shove everything in.
                    p2pos += align(p2pos, b);
                    b.Position = p1end + p2pos;
                    p2pos += b.Length;
                    if (p2pos > 0x10000)
                    { error = true; }//somehow overflowed page 2??? shouldn't be possible!
                }
            }

            var packedlen = p1 ? p1pos : p1end + p2pos;
            var endalign = (packedlen > 0x8000) ? 0x10000 : 16u;
            packedlen += (endalign - (packedlen % endalign)) % endalign;//align final result length to 16 to make sure nothing is chopped
            length = (uint)packedlen;
            pageCount = p1 ? 1u : 2u;

            if (error)
            {
                //something went wrong above. fall back to single page.
                p1pos = rootBlock?.Length ?? 0;
                foreach (var bb in templist)
                {
                    p1pos += align(p1pos, bb);
                    bb.Position = p1pos;
                    p1pos += bb.Length;
                }
                endalign = (p1pos > 0x10000) ? 0x10000 : 16u;
                p1pos += (endalign - (p1pos % endalign)) % endalign;
                length = (uint)p1pos;
                pageCount = 1;
            }

        }

        private void BuildPages3(List<BuilderBlock> blocks, out uint length, out uint pageCount)
        {
            length = 0;
            pageCount = 0;
            if (blocks.Count == 0) return;

            BuilderBlock rootBlock = null;
            var templist = new List<BuilderBlock>();
            for (int i = 0; i < blocks.Count; i++)
            {
                var bb = blocks[i];
                if (bb.IsRoot) rootBlock = bb;
                else templist.Add(bb);
            }
            templist.Sort((a, b) => b.Length.CompareTo(a.Length));

            var pos = 0ul;
            if (rootBlock != null)
            {
                rootBlock.Position = 0;
                pos += rootBlock.Length;
            }

            foreach (var bb in templist)
            {
                pos += (16 - (pos % 16)) % 16;
                bb.Position = pos;
                pos += bb.Length;
            }

            var endalign = (pos > 0x8000) ? 0x10000 : 16u;
            pos += (endalign - (pos % endalign)) % endalign;
            length = (uint)pos;
            pageCount = 1;

        }


        protected override bool ValidatePaging(uint[] pageCounts, uint baseShift, uint pageCount, ulong currentPosition, ulong currentTotalSize)
        {
            return true;
        }

        protected override ulong GetPointer(BuilderBlock block)
        {
            if (block == null) return 0;
            if (block.Block == null) return 0;
            if (PhysicalBlocks.Contains(block.Block))
            {
                return 0x60000000 + block.Position;
            }
            return 0x50000000 + block.Position;
        }


        public byte[] Build(uint version)
        {
            var blocks = new Dictionary<object, BuilderBlock>();
            var vblocks = new List<BuilderBlock>();
            var pblocks = new List<BuilderBlock>();
            var blockmap = (Rsc8BlockMap)null;
            var blockmapdata = (byte[])null;
            foreach (var block in BlockList)
            {
                BlockDataDict.TryGetValue(block, out var bdata);
                if (bdata == null) continue;
                var bblock = new BuilderBlock(block, (ulong)bdata.Length);
                blocks[block] = bblock;
                if (PhysicalBlocks.Contains(block))
                {
                    pblocks.Add(bblock);
                }
                else
                {
                    vblocks.Add(bblock);
                }
                if ((block is Rsc8Block) || (block is Array))
                {
                    bblock.Align = 16;
                }
                if (block is Rsc8BlockMap)
                {
                    blockmap = block as Rsc8BlockMap;
                    blockmapdata = bdata;
                }
            }
            if (vblocks.Count > 0)
            {
                vblocks[0].IsRoot = true;
            }

            //var vpages = BuildPages(vblocks, 9, 5, 512);
            //var ppages = BuildPages(pblocks, 9, 2, 512);
            //var vlen = vpages.TotalSize;
            //var plen = ppages.TotalSize;
            //var vpc = vpages.PageCount;
            //var ppc = ppages.PageCount;

            //BuildPages2(vblocks, out var vlen, out var vpc);
            //BuildPages2(pblocks, out var plen, out var ppc);

            BuildPages3(vblocks, out var vlen, out var vpc);
            BuildPages3(pblocks, out var plen, out var ppc);


            var tlen = vlen + plen;
            var data = new byte[tlen];
            var vFlags = vlen & 0xFFFFFFF0;
            var pFlags = plen & 0xFFFFFFF0;
            if (vFlags != vlen) { }
            if (pFlags != plen) { }
            vFlags += ((version >> 4) & 0xF);
            pFlags += (version & 0xF);

            if ((blockmap != null) && (blockmapdata != null))
            {
                blockmap.VirtualPagesCount = (byte)vpc;
                blockmap.PhysicalPagesCount = (byte)ppc;
                blockmapdata[8] = (byte)vpc;
                blockmapdata[9] = (byte)ppc;
            }

            BuildPointers(blocks);

            BuildData(vblocks, data, 0);
            BuildData(pblocks, data, vlen);



            //var compressed = data;
            //var compressed = Rpf8Compression.Compress(data); //oodle
            var compressed = BufferUtil.Compress(data); //deflate

            var output = Rpf8ResourceFileEntry.AddResourceHeader(compressed, version, vFlags, pFlags, 1);

            return output;
        }


        public void WriteBlock<T>(T block) where T : Rsc8Block, new()
        {
            if (block == null) return;
            var exdata = Data;
            var expos = Position;
            var size = block.BlockLength;
            Data = new byte[size];
            Position = 0;
            if (AddBlock(block, Data))
            {
                block.Write(this);
                if (Position != size)
                { }
                if (block.IsPhysical)
                {
                    PhysicalBlocks.Add(block);
                }
            }
            Data = exdata;
            Position = expos;
        }
        public void WriteBlocks<T>(T[] blocks) where T : Rsc8Block, new()
        {
            if (blocks == null) return;
            if (blocks.Length == 0) return;
            var b0 = blocks[0];
            var bs = (int)(b0?.BlockLength ?? 0);
            if (bs == 0) return;
            var exdata = Data;
            var expos = Position;
            var size = blocks.Length * bs;
            Data = new byte[size];
            Position = 0;
            AddBlock(blocks, Data);
            if (b0.IsPhysical)
            {
                PhysicalBlocks.Add(blocks);
            }
            for (int i = 0; i < blocks.Length; i++)
            {
                var block = blocks[i];
                if (block == null) continue;
                Position = (ulong)(i * bs);
                block.Write(this);
                if (Position != (ulong)((i * bs) + bs))
                { }
            }
            Data = exdata;
            Position = expos;
        }

        public void WriteStr(Rsc8Str str)
        {
            str.Write(this);
        }
        public void WriteStrA(Rsc8StrA str)
        {
            str.Write(this);
        }
        public void WriteArr<T>(Rsc8Arr<T> arr) where T : unmanaged
        {
            arr.Write(this);
        }
        public void WriteArr32<T>(Rsc8Arr32<T> arr) where T : unmanaged
        {
            arr.Write(this);
        }
        public void WriteLst<T>(Rsc8Lst<T> lst) where T : Rsc8Block, new()
        {
            lst.Write(this);
        }
        public void WritePtr<T>(Rsc8Ptr<T> ptr) where T : Rsc8Block, new()
        {
            ptr.Write(this);
        }
        public void WritePtrArr<T>(Rsc8PtrArr<T> ptr) where T : Rsc8Block, new()
        {
            ptr.Write(this);
        }
        public void WritePtrArr32<T>(Rsc8PtrArr32<T> ptr) where T : Rsc8Block, new()
        {
            ptr.Write(this);
        }
        public void WriteArrArr<T>(Rsc8ArrArr<T> ptr) where T : unmanaged
        {
            ptr.Write(this);
        }
        public void WriteRawArrPtr<T>(Rsc8RawArr<T> ptr) where T : unmanaged
        {
            ptr.Write(this);
        }
        public void WriteRawLstPtr<T>(Rsc8RawLst<T> ptr) where T : Rsc8Block, new()
        {
            ptr.Write(this);
        }
        public void WriteRawPtrArr<T>(Rsc8RawPtrArr<T> ptr) where T : Rsc8Block, new()
        {
            ptr.Write(this);
        }
        public void WritePtrEmbed(object target, object owner, ulong offset)
        {
            //target is the object this is a pointer to - will be 0 pointer if target is null
            //owner is the object that the final pointer will be offset from
            //offset is added to the owner's pointer to get the final pointer.
            if (target != null)
            {
                AddPointerRef(owner, offset);
            }
            WriteUInt64(0);//this data will get updated later if the object isn't null
        }

    }

    [TC(typeof(EXP))] public interface Rsc8Block : BlockBase
    {
        bool IsPhysical { get; }
        void Read(Rsc8DataReader reader);
        void Write(Rsc8DataWriter writer);
    }
    [TC(typeof(EXP))] public abstract class Rsc8BlockBase : Rsc8Block
    {
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public abstract ulong BlockLength { get; }
        public abstract void Read(Rsc8DataReader reader);
        public abstract void Write(Rsc8DataWriter writer);
    }
    [TC(typeof(EXP))] public abstract class Rsc8FileBase : Rsc8BlockBase
    {
        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8BlockMap> BlockMap { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc8BlockMap>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
        }
    }
    [TC(typeof(EXP))] public class Rsc8StrBlock : Rsc8BlockBase
    {
        public override ulong BlockLength => (Value != null) ? (ulong)(Value.Length + 1) : 0;
        public string Value { get; set; }

        public Rsc8StrBlock() { }
        public Rsc8StrBlock(string val) { Value = val; }

        public override void Read(Rsc8DataReader reader)
        {
            Value = reader.ReadStringNullTerminated();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteStringNullTerminated(Value);
        }

        public override string ToString()
        {
            return Value;
        }
    }


    [TC(typeof(EXP))] public struct Rsc8Str
    {
        public ulong Position { get; set; }
        public string Value { get; set; }

        public Rsc8Str(string str)
        {
            Position = 0;
            Value = str;
        }

        public void Read(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
            if (Position != 0)
            {
                var blockexists = reader.BlockPool.TryGetValue(Position, out var exblock);
                if (blockexists && (exblock is string str))
                {
                    Value = str;
                    return;
                }
                var p = reader.Position;
                reader.Position = Position;
                Value = reader.ReadStringNullTerminated();
                reader.Position = p;
                if (blockexists == false)
                {
                    reader.BlockPool[Position] = Value;
                }
            }
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Value);
            writer.WriteUInt64(Position);

            if (Value != null)
            {
                var encoding = Encoding.UTF8;
                var b = encoding.GetBytes(Value);
                var len = b.Length + 1;
                var data = new byte[len];
                if (b != null)
                {
                    Buffer.BlockCopy(b, 0, data, 0, b.Length);
                }
                writer.AddBlock(Value, data);
            }

        }

        public override string ToString()
        {
            return Value;
        }
    }
    [TC(typeof(EXP))] public struct Rsc8StrA
    {
        public ulong Position { get; set; }
        public ushort Length { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public string Value { get; set; }

        public Rsc8StrA(string str)
        {
            Position = 0;
            Value = str;
            Length = (ushort)(str?.Length ?? 0);
            Capacity = (ushort)((Length > 0) ? (Length + 1) : 0);
        }

        public void Read(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
            Length = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            Unknown = reader.ReadUInt32();
            if (Position != 0)
            {
                var blockexists = reader.BlockPool.TryGetValue(Position, out var exblock);
                if (blockexists && (exblock is string str))
                {
                    Value = str;
                    return;
                }
                var p = reader.Position;
                reader.Position = Position;
                Value = reader.ReadStringWithLength(Length);
                reader.Position = p;
                if (blockexists == false)
                {
                    reader.BlockPool[Position] = Value;
                }
            }
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Value);
            writer.WriteUInt64(Position);
            writer.WriteUInt16(Length);
            writer.WriteUInt16(Capacity);
            writer.WriteUInt32(Unknown);

            if (Value != null)
            {
                var encoding = Encoding.UTF8;
                var b = encoding.GetBytes(Value);
                var len = b.Length + 1;
                var data = new byte[len];
                if (b != null)
                {
                    Buffer.BlockCopy(b, 0, data, 0, b.Length);
                }
                writer.AddBlock(Value, data);
            }

        }

        public override string ToString()
        {
            return Value;
        }
    }
    [TC(typeof(EXP))] public struct Rsc8Arr<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public T[] Items { get; set; }

        public Rsc8Arr(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Items = items;
        }

        public void Read(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            Unknown = reader.ReadUInt32();
            if (Unknown != 0)
            { }
            if (Capacity != Count)
            { }
            if (Count < 0)
            { }
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(Count);
            reader.Position = p;
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Items);
            writer.WriteUInt64(Position);
            writer.WriteUInt16(Count);
            writer.WriteUInt16(Capacity);
            writer.WriteUInt32(Unknown);
            writer.WriteArray(Items);
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8Arr32<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public uint Count { get; set; }
        public uint Capacity { get; set; }
        public T[] Items { get; set; }

        public Rsc8Arr32(T[] items)
        {
            Position = 0;
            Count = (uint)(items?.Length ?? 0);
            Capacity = Count;
            Items = items;
        }

        public void Read(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt32();
            Capacity = reader.ReadUInt32();
            if (Capacity != Count)
            { }
            if (Count < 0)
            { }
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(Count);
            reader.Position = p;
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Items);
            writer.WriteUInt64(Position);
            writer.WriteUInt32(Count);
            writer.WriteUInt32(Capacity);
            writer.WriteArray(Items);
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8Lst<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public T[] Items { get; set; }

        public Rsc8Lst(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Items = items;
        }

        public void Read(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            Unknown = reader.ReadUInt32();
            if (Unknown != 0)
            { }
            if (Position != 0)
            {
                var p = reader.Position;
                reader.Position = Position;
                Items = new T[Count];
                for (int i = 0; i < Count; i++)
                {
                    Items[i] = reader.ReadBlock<T>();
                }
                reader.Position = p;
            }
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Items);
            writer.WriteUInt64(Position);
            writer.WriteUInt16(Count);
            writer.WriteUInt16(Capacity);
            writer.WriteUInt32(Unknown);
            writer.WriteBlocks(Items);
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8Ptr<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public T Item { get; set; }

        public Rsc8Ptr(T item)
        {
            Position = 0;
            Item = item;
        }

        public void Read(Rsc8DataReader reader, Func<Rsc8DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt64();
            Item = reader.ReadBlock<T>(Position, createFunc);
        }
        public void ReadPtr(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItem(Rsc8DataReader reader, Func<Rsc8DataReader, T> createFunc = null)
        {
            Item = reader.ReadBlock<T>(Position, createFunc);
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Item);
            writer.WriteUInt64(Position);
            writer.WriteBlock(Item);
        }

        public override string ToString()
        {
            return Item?.ToString() ?? Position.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8PtrArr<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public ulong[] Pointers { get; set; }
        public T[] Items { get; set; }

        public Rsc8PtrArr(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Pointers = new ulong[Count];
            Items = items;
        }

        public void Read(Rsc8DataReader reader, Func<Rsc8DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            Unknown = reader.ReadUInt32();
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<ulong>(Count);
            if (Pointers != null)
            {
                Items = new T[Count];
                for (int i = 0; i < Count; i++)
                {
                    Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
                }
            }
            reader.Position = p;
            //if (Unknown != 0)
            //{ }
            //if (Capacity < Count)//sometimes capacity is 0...
            //{
            //    if (Capacity != 0)
            //    { }
            //}
            //if (Capacity > Count)
            //{ }
        }
        public void Write(Rsc8DataWriter writer)
        {
            var cnt = (Capacity < Count) ? Count : Capacity;
            var ptrs = new ulong[cnt];
            if (cnt > 0)
            {
                writer.AddPointerRef(ptrs);
            }
            writer.WriteUInt64(Position);
            writer.WriteUInt16(Count);
            writer.WriteUInt16(Capacity);
            writer.WriteUInt32(Unknown);

            if (Items != null)
            {
                var data = writer.WriteArray(ptrs);
                var offset = 0u;
                for (int i = 0; i < cnt; i++)
                {
                    var item = (i < Items.Length) ? Items[i] : default(T);
                    if (item != null)
                    {
                        writer.WriteBlock(item);
                        writer.AddPointerRef(item, data, offset);
                    }
                    offset += 8;
                }
            }

        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8PtrArr32<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public uint Count { get; set; }
        public uint Capacity { get; set; }
        public ulong[] Pointers { get; set; }
        public T[] Items { get; set; }

        public Rsc8PtrArr32(T[] items)
        {
            Position = 0;
            Count = (uint)(items?.Length ?? 0);
            Capacity = Count;
            Pointers = new ulong[Count];
            Items = items;
        }

        public void Read(Rsc8DataReader reader, Func<Rsc8DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt32();
            Capacity = reader.ReadUInt32();
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<ulong>(Count);
            Items = new T[Count];
            for (int i = 0; i < Count; i++)
            {
                Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
            }
            reader.Position = p;

            //if (Capacity < Count)//sometimes capacity is 0...
            //{
            //    if (Capacity != 0)
            //    { }
            //}
            //if (Capacity > Count)
            //{ }
        }
        public void Write(Rsc8DataWriter writer)
        {
            var cnt = (Capacity < Count) ? Count : Capacity;
            var ptrs = new ulong[cnt];
            if (cnt > 0)
            {
                writer.AddPointerRef(ptrs);
            }
            writer.WriteUInt64(Position);
            writer.WriteUInt32(Count);
            writer.WriteUInt32(Capacity);

            if (Items != null)
            {
                var data = writer.WriteArray(ptrs);
                var offset = 0u;
                for (int i = 0; i < cnt; i++)
                {
                    var item = (i < Items.Length) ? Items[i] : default(T);
                    if (item != null)
                    {
                        writer.WriteBlock(item);
                        writer.AddPointerRef(item, data, offset);
                    }
                    offset += 8;
                }
            }

        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8ArrArr<T> where T : unmanaged
    {
        public uint Count;
        public ulong CountsPtr;
        public ulong PointersPtr;
        public uint[] Counts;
        public ulong[] Pointers;
        public T[][] Items;

        public void ReadPtrs(Rsc8DataReader reader)
        {
            CountsPtr = reader.ReadUInt64();
            PointersPtr = reader.ReadUInt64();
        }
        public void ReadItems(Rsc8DataReader reader, uint count)
        {
            Count = count;
            var p = reader.Position;
            reader.Position = CountsPtr;
            Counts = reader.ReadArray<uint>(count);
            reader.Position = PointersPtr;
            Pointers = reader.ReadArray<ulong>(count);
            if ((Pointers != null) && (Counts != null))
            {
                Items = new T[count][];
                for (int i = 0; i < count; i++)
                {
                    reader.Position = Pointers[i];
                    Items[i] = reader.ReadArray<T>(Counts[i]);
                }
            }
            reader.Position = p;
        }
        public void Write(Rsc8DataWriter writer)
        {
            var cnts = new uint[Count];
            var ptrs = new ulong[Count];
            writer.AddPointerRef(cnts);
            writer.WriteUInt64(CountsPtr);
            writer.AddPointerRef(ptrs);
            writer.WriteUInt64(PointersPtr);

            if (Items != null)
            {
                var cntb = writer.WriteArray(cnts);
                var data = writer.WriteArray(ptrs);
                var offset = 0u;
                for (int i = 0; i < Count; i++)
                {
                    var item = (i < Items.Length) ? Items[i] : null;
                    if (item != null)
                    {
                        writer.WriteArray(item);
                        writer.AddPointerRef(item, data, offset);
                        BufferUtil.WriteUint(cntb, i * 4, (uint)item.Length);
                        cnts[i] = (uint)item.Length;
                    }
                    offset += 8;
                }
            }
        }

        public T this[int x, int y]
        {
            get => Items[x][y];
            set => Items[x][y] = value;
        }

        public override string ToString()
        {
            return "Count: " + Count.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8RawArr<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public T[] Items { get; set; }

        public Rsc8RawArr(T[] items)
        {
            Position = 0;
            Items = items;
        }

        public void ReadPtr(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc8DataReader reader, uint count)
        {
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Items);
            writer.WriteUInt64(Position);
            writer.WriteArray(Items);
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + (Items?.Length.ToString() ?? "0");
        }
    }
    [TC(typeof(EXP))] public struct Rsc8RawLst<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public T[] Items { get; set; }

        public Rsc8RawLst(T[] items)
        {
            Position = 0;
            Items = items;
        }

        public void ReadPtr(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc8DataReader reader, uint count)
        {
            if (Position != 0)
            {
                var p = reader.Position;
                reader.Position = Position;
                Items = new T[count];
                for (int i = 0; i < count; i++)
                {
                    Items[i] = reader.ReadBlock<T>();
                }
                reader.Position = p;
            }
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.AddPointerRef(Items);
            writer.WriteUInt64(Position);
            writer.WriteBlocks(Items);
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + (Items?.Length.ToString() ?? "0");
        }
    }
    [TC(typeof(EXP))] public struct Rsc8RawPtrArr<T> where T : Rsc8Block, new()
    {
        public ulong Position { get; set; }
        public ulong[] Pointers { get; set; }
        public T[] Items { get; set; }

        public Rsc8RawPtrArr(T[] items)
        {
            Position = 0;
            Items = items;
        }

        public void ReadPtr(Rsc8DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc8DataReader reader, uint count, Func<Rsc8DataReader, T> createFunc = null)
        {
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<ulong>(count);
            Items = new T[count];
            for (int i = 0; i < count; i++)
            {
                Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
            }
            reader.Position = p;
        }
        public void Write(Rsc8DataWriter writer)
        {
            var ptrs = (Items != null) ? new ulong[Items.Length] : null;
            writer.AddPointerRef(ptrs);
            writer.WriteUInt64(Position);

            if (Items != null)
            {
                var data = writer.WriteArray(ptrs);
                var offset = 0u;
                for (int i = 0; i < Items.Length; i++)
                {
                    var item = Items[i];
                    if (item != null)
                    {
                        writer.WriteBlock(item);
                        writer.AddPointerRef(item, data, offset);
                    }
                    offset += 8;
                }
            }
        }

        public T this[int index]
        {
            get => Items[index];
            set => Items[index] = value;
        }

        public override string ToString()
        {
            return "Count: " + (Items?.Length.ToString() ?? "0");
        }
    }


    [TC(typeof(EXP))] public class Rsc8BlockMap : Rsc8BlockBase
    {
        public override ulong BlockLength => _BlockLength;//16+(TotalPageCount*8)
        private ulong _BlockLength = 48;//default this to the max length so enough space always gets allocated by writer

        public ulong Unknown_0h { get; set; }
        public byte VirtualPagesCount { get; set; }//max 2
        public byte PhysicalPagesCount { get; set; }//max 2
        public ushort Unknown_Ah { get; set; }
        public uint Unknown_Ch { get; set; }


        public override void Read(Rsc8DataReader reader)
        {
            Unknown_0h = reader.ReadUInt64();
            VirtualPagesCount = reader.ReadByte();
            PhysicalPagesCount = reader.ReadByte();
            Unknown_Ah = reader.ReadUInt16();
            Unknown_Ch = reader.ReadUInt32();

            //calculate the actual block length here to keep the BlockAnalyzer happy
            _BlockLength = 16 + (ulong)(VirtualPagesCount + PhysicalPagesCount) * 8;

            //if (VirtualPagesCount > 2)
            //{ }//no hits
            //if (PhysicalPagesCount > 2)
            //{ }//no hits
            //if (Unknown_0h != 0)
            //{ }//no hits
            //if (Unknown_Ah != 0)
            //{ }//no hits
            //if (Unknown_Ch != 0)
            //{ }//no hits
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_0h);
            writer.WriteByte(VirtualPagesCount);
            writer.WriteByte(PhysicalPagesCount);
            writer.WriteUInt16(Unknown_Ah);
            writer.WriteUInt32(Unknown_Ch);
        }
    }


    public static class Rsc8DataMap
    {
        public static List<T> Build<T>(List<T> entries, bool sortbuckets = false, bool reversebuckets = false, T[] extest = null) where T : Rsc8DataMapEntry<T>
        {
            if ((entries.Count < 1) || ((entries.Count == 1) && (entries[0].MapKey == 0)))
            {
                if ((extest != null) && (extest.Length != 0))
                { }
                return null;
            }

            var numbuckets = 0;
            var numkeys = entries.Count;
            if (numkeys < 11) numbuckets = 11;
            else if (numkeys < 29) numbuckets = 29;
            else if (numkeys < 53) numbuckets = 53;
            else if (numkeys < 103) numbuckets = 103;
            else if (numkeys < 211) numbuckets = 211;
            else if (numkeys < 409) numbuckets = 409;
            else if (numkeys < 647) numbuckets = 647;
            else if (numkeys < 821) numbuckets = 821;
            else if (numkeys < 1031) numbuckets = 1031;
            else if (numkeys < 1291) numbuckets = 1291;
            else if (numkeys < 1627) numbuckets = 1627;
            else if (numkeys < 2053) numbuckets = 2053;
            else if (numkeys < 2591) numbuckets = 2591;
            else if (numkeys < 3251) numbuckets = 3251;
            else if (numkeys < 4099) numbuckets = 4099;
            else if (numkeys < 5167) numbuckets = 5167;
            else if (numkeys < 6521) numbuckets = 6521;
            else if (numkeys < 8209) numbuckets = 8209;
            else if (numkeys < 10331) numbuckets = 10331;
            else if (numkeys < 13007) numbuckets = 13007;
            else if (numkeys < 16411) numbuckets = 16411;
            else if (numkeys < 20663) numbuckets = 20663;
            else if (numkeys < 26017) numbuckets = 26017;
            else if (numkeys < 32771) numbuckets = 32771;
            else if (numkeys < 41299) numbuckets = 41299;
            else if (numkeys < 52021) numbuckets = 52021;
            else if (numkeys < 65537) numbuckets = 65537;
            else if (numkeys < 82571) numbuckets = 82571;
            else if (numkeys < 104033) numbuckets = 104033;
            else if (numkeys < 131101) numbuckets = 131101;
            else if (numkeys < 165161) numbuckets = 165161;
            else if (numkeys < 208067) numbuckets = 208067;
            else if (numkeys < 262147) numbuckets = 262147;
            else if (numkeys < 330287) numbuckets = 330287;
            else if (numkeys < 416147) numbuckets = 416147;
            else if (numkeys < 524309) numbuckets = 524309;
            else if (numkeys < 660563) numbuckets = 660563;
            else if (numkeys < 832291) numbuckets = 832291;
            else if (numkeys < 1048583) numbuckets = 1048583;
            else if (numkeys < 1321139) numbuckets = 1321139;
            else if (numkeys < 1664543) numbuckets = 1664543;
            else if (numkeys < 2097169) numbuckets = 2097169;
            else numbuckets = 2097211; //thanks disquse :)


            var buckets = new List<T>[numbuckets];
            foreach (var entry in entries)
            {
                var b = entry.MapKey % numbuckets;
                var bucket = buckets[b];
                if (bucket == null)
                {
                    bucket = new List<T>();
                    buckets[b] = bucket;
                }
                bucket.Add(entry);
            }

            var result = new List<T>();
            foreach (var b in buckets)
            {
                if ((b?.Count ?? 0) == 0) result.Add(default);
                else
                {
                    if (b.Count > 1)
                    {
                        if (sortbuckets)
                        {
                            if (reversebuckets)
                            {
                                b.Sort((a, b) => b.MapKey.CompareTo(a.MapKey));
                            }
                            else
                            {
                                b.Sort((a, b) => a.MapKey.CompareTo(b.MapKey));
                            }
                        }
                        else if (reversebuckets)
                        {
                            b.Reverse();
                        }
                    }
                    result.Add(b[0]);
                    var p = b[0];
                    for (int i = 1; i < b.Count; i++)
                    {
                        var c = b[i];
                        c.MapNext = default;
                        p.MapNext = c;
                        p = c;
                    }
                }
            }

            if (extest != null) //just testing
            {
                var numtest = extest.Length;
                if (numbuckets != numtest)
                { }//no hit
                else
                {
                    for (int i = 0; i < numtest; i++)
                    {
                        var ot = extest[i];
                        var nt = result[i];
                        if ((ot == null) != (nt == null))
                        { }//no hit
                        while (ot != null)
                        {
                            if ((ot == null) != (nt == null))
                            { }//no hit
                            else if (ot != null)
                            {
                                if (ot.MapKey != nt.MapKey)
                                { }//no hit
                            }
                            ot = ot.MapNext;
                            nt = nt.MapNext;
                        }
                    }
                }
            }

            return result;
        }
        public static List<U> Flatten<T,U>(T[] entries, Func<T,U> yieldFunc, Comparison<U> sortFunc=null) where T : Rsc8DataMapEntry<T>
        {
            var result = new List<U>();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    var e = entry;
                    while (e != null)
                    {
                        result.Add(yieldFunc(e));
                        e = e.MapNext;
                    }
                }
            }
            if (sortFunc != null)
            {
                result.Sort(sortFunc);
            }
            return result;
        }
        public static Dictionary<uint, U> GetDictionary<T,U>(T[] entries, Func<T, U> yieldFunc) where T : Rsc8DataMapEntry<T>
        {
            var result = new Dictionary<uint, U>();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    var e = entry;
                    while (e != null)
                    {
                        result[e.MapKey] = yieldFunc(e);
                        e = e.MapNext;
                    }
                }
            }
            return result;
        }
    }
    public interface Rsc8DataMapEntry<T>
    {
        uint MapKey { get; }
        T MapNext { get; set; }
    }

}
