using CodeX.Core.Engine;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public interface BlockBase
    {
        ulong FilePosition { get; set; }
        ulong BlockLength { get; }
    }


    public class BlockReader : BufferReader
    {
        public Dictionary<ulong, object> BlockPool = new Dictionary<ulong, object>();


        public T[] ReadArray<T>(uint count, bool usepool = true) where T : unmanaged
        {
            if (Position == 0) return null;
            if (usepool && BlockPool.TryGetValue(Position, out var exitem))
            {
                if (exitem is T[] exarr)
                {
                    Position += count * (ulong)Marshal.SizeOf<T>();
                    return exarr;
                }
                usepool = false;
            }
            var newarr = BufferUtil.ReadArray<T>(Data, GetDataOffset(), (int)count);
            if (usepool)
            {
                BlockPool[Position] = newarr;
            }
            Position += count * (ulong)Marshal.SizeOf<T>();
            return newarr;
        }
        public T[] ReadArray<T>(uint count, ulong position) where T : unmanaged
        {
            if (position == 0) return null;
            var p = Position;
            Position = position;
            var b = ReadArray<T>(count);
            Position = p;
            return b;
        }

        //public T ReadBlock<T>(Func<BlockReader, T> createFunc = null) where T : IBlock, new()
        //{
        //    if (Position == 0) return default(T);
        //    if (BlockPool.TryGetValue(Position, out var exitem))
        //    {
        //        if (exitem is T exblock)
        //        {
        //            return exblock;
        //        }
        //    }
        //    var block = (createFunc != null) ? createFunc(this) : new T();
        //    block.FilePosition = Position;
        //    block.Read(this);
        //    BlockPool[block.FilePosition] = block;
        //    return block;
        //}
        //public T ReadBlock<T>(ulong position, Func<BlockReader, T> createFunc = null) where T : IBlock, new()
        //{
        //    if (position == 0) return default(T);
        //    var p = Position;
        //    Position = position;
        //    var b = ReadBlock<T>(createFunc);
        //    Position = p;
        //    return b;
        //}



        public ulong GuessBlockLength(ulong ptr)
        {
            var len = 0xFFFFFFFFFFFFFFFF;
            foreach (var kvp in BlockPool)
            {
                var p = kvp.Key;
                if (p <= ptr) continue;
                var d = p - ptr;
                if (d < len) len = d;
            }
            return len;
        }

    }



    public class BlockWriter : BufferWriter
    {
        public List<object> BlockList = new List<object>();
        public Dictionary<object, byte[]> BlockDataDict = new Dictionary<object, byte[]>();
        public Dictionary<object, PtrRef> BlockRefs = new Dictionary<object, PtrRef>();
        public List<PtrRef> PointerRefs = new List<PtrRef>();
        public class PtrRef
        {
            public object Object;
            public byte[] Data;
            public ulong Pos;
            public ulong EmbedOffset;//for adding pointers to embedded data
        }
        public void AddPointerRef(object o, byte[] data, ulong pos, ulong emboff = 0)
        {
            if (o == null) return;
            var pref = new PtrRef() { Object = o, Data = data, Pos = pos, EmbedOffset = emboff };
            PointerRefs.Add(pref);
        }
        public void AddPointerRef(object o, ulong emboff = 0)
        {
            AddPointerRef(o, Data, Position, emboff);
        }
        public bool AddBlock(object block, byte[] data)
        {
            if (BlockDataDict.ContainsKey(block))
            {
                return false;
            }
            BlockDataDict[block] = data;
            BlockList.Add(block);
            return true;
        }
        public void AddBlockRef(object o, object block, ulong emboff)
        {
            //for the case when a PointerRef was used, but the object also needs to be referenced by other embeds...
            if (BlockRefs.ContainsKey(o)) return;
            var p = new PtrRef();
            p.Object = block;
            p.EmbedOffset = emboff;
            BlockRefs[o] = p;
        }


        public byte[] WriteArray<T>(T[] arr) where T : unmanaged
        {
            if (arr == null) return null;
            var size = (arr.Length * Marshal.SizeOf<T>());
            var data = new byte[size];
            BufferUtil.WriteArray(data, 0, arr);
            AddBlock(arr, data);
            return data;
        }



        protected class BuilderBlock
        {
            public object Block;
            public ulong Length;
            public ulong Position;
            public bool IsRoot;
            public uint Align;
            public BuilderBlock(object block, ulong length)
            {
                Block = block;
                Length = length;
            }
            public override string ToString()
            {
                return $"{Position} - {Length} - {Block?.ToString()}";
            }
        }
        protected class BuilderBlockSet
        {
            public BuilderBlock RootBlock = null;
            public LinkedList<BuilderBlock> BlockList = new LinkedList<BuilderBlock>();
            public Dictionary<BuilderBlock, LinkedListNode<BuilderBlock>> BlockDict = new Dictionary<BuilderBlock, LinkedListNode<BuilderBlock>>();
            public int Count => BlockList.Count;
            public BuilderBlockSet(List<BuilderBlock> blocks)
            {
                var list = new List<BuilderBlock>();
                for (int i = 0; i < blocks.Count; i++)
                {
                    var bb = blocks[i];
                    if (bb.IsRoot) RootBlock = bb;
                    else list.Add(bb);
                }
                list.Sort((a, b) => b.Length.CompareTo(a.Length));
                foreach (var bb in list)
                {
                    var ln = BlockList.AddLast(bb);
                    BlockDict[bb] = ln;
                }
            }
            public BuilderBlock FindBestBlock(ulong position, ulong maxSize)
            {
                var n = BlockList.First;
                while (n != null)
                {
                    var nv = n.Value;
                    var nl = nv.Length;
                    var na = nv.Align;
                    if (na != 0)
                    {
                        var pad = (na - (position % na)) % na;
                        nl += pad;
                    }
                    if (nl <= maxSize) break;
                    n = n.Next;
                }
                return n?.Value;
            }
            public BuilderBlock TakeBestBlock(ulong position, ulong maxSize)
            {
                var r = FindBestBlock(position, maxSize);
                if (r != null)
                {
                    if (BlockDict.TryGetValue(r, out LinkedListNode<BuilderBlock> ln))
                    {
                        BlockList.Remove(ln);
                        BlockDict.Remove(r);
                    }
                }
                return r;
            }
        }
        protected class BuilderPageSet
        {
            public uint[] PageCounts;
            public uint[] PageSizes;
            public uint PageCount
            {
                get
                {
                    if (PageCounts == null) return 0;
                    var c = 0u;
                    for (int i = 0; i < PageCounts.Length; i++)
                    {
                        c += PageCounts[i];
                    }
                    return c;
                }
            }
            public uint TotalSize
            {
                get
                {
                    if (PageSizes == null) return 0;
                    if (PageCounts == null) return 0;
                    if (PageCounts.Length != PageCounts.Length) return 0;
                    var s = 0u;
                    for (int i = 0; i < PageCounts.Length; i++)
                    {
                        s += PageCounts[i] * PageSizes[i];
                    }
                    return s;
                }
            }
            public ulong EndPosition;
            public ulong EndSize;
            public uint EndShift;
            public uint BaseSize;
            public BuilderPageSet(uint[] pageCounts, uint baseSize, ulong endPosition, ulong endSize, uint endShift)
            {
                PageCounts = pageCounts;
                if (pageCounts != null)
                {
                    PageSizes = new uint[pageCounts.Length];
                    for (int i = 0; i < pageCounts.Length; i++)
                    {
                        var idx = pageCounts.Length - 1 - i;
                        PageSizes[i] = baseSize << idx;
                    }
                }
                EndPosition = endPosition;
                EndSize = endSize;
                EndShift = endShift;
                BaseSize = baseSize;

                if (TotalSize < endPosition)
                { }
            }
        }


        protected virtual BuilderPageSet BuildPages(List<BuilderBlock> blocks, int numPageSizes, int pageSizeRange, uint baseSizeStart)
        {
            if (blocks.Count == 0) return new BuilderPageSet(null, 0, 0, 0, 0);

            //var numPageSizes = 9;
            //var pageSizeRange = 5;//should be 2 for large blocks
            //var baseSizeStart = 512u;

            var basePageSize = baseSizeStart * 16u;// 8192u;
            var baseSizeMaxMult = 1u << (numPageSizes - 1);// 256u;
            var baseTargetPageSize = basePageSize * 8u;// 65536u;
            var maxBaseShift = 15;
            var maxIterations = 32;

            ulong largestBlockSize = 0; // find largest structure
            ulong startPageSize = basePageSize; // find starting page size
            ulong totalBlockSize = 0;
            foreach (var block in blocks)
            {
                var blockLength = block.Length;
                totalBlockSize += blockLength;
                if (largestBlockSize < blockLength)
                {
                    largestBlockSize = blockLength;
                }
            }
            while (startPageSize < largestBlockSize)
            {
                startPageSize *= 2;
            }
            var maxTargetPageSize = startPageSize >> pageSizeRange;
            var pageSizeMult = 1u;
            var iteration = 0;
            while (true)
            {
                if (blocks.Count == 0) break;

                var blockset = new BuilderBlockSet(blocks);
                var rootblock = blockset.RootBlock;
                var currentPosition = 0ul;
                var currentPageSize = startPageSize;
                var currentPageStart = 0uL;
                var currentPageSpace = startPageSize;
                var currentRemainder = totalBlockSize;
                var pageCount = 1u;
                var pageCounts = new uint[numPageSizes];
                var pageCountIndex = 0;
                var targetPageSize = Math.Max(baseTargetPageSize * pageSizeMult, maxTargetPageSize);
                var minPageSize = Math.Max(baseSizeStart * pageSizeMult, Math.Min(targetPageSize, startPageSize) >> 3);
                var baseShift = 0u;
                var baseSize = baseSizeStart;
                while (baseSize < minPageSize)
                {
                    baseShift++;
                    baseSize *= 2;
                    if (baseShift >= maxBaseShift) break;
                }
                var baseSizeMax = baseSize * baseSizeMaxMult;
                var baseSizeMaxTest = startPageSize;
                while (baseSizeMaxTest < baseSizeMax)
                {
                    pageCountIndex++;
                    baseSizeMaxTest *= 2;
                }
                pageCounts[pageCountIndex] = 1;

                while (true)
                {
                    var isroot = (rootblock != null) && (currentPosition == 0);
                    var block = isroot ? rootblock : blockset.TakeBestBlock(currentPosition, currentPageSpace);
                    var blockLength = block?.Length ?? 0;
                    if (block != null)
                    {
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
                        currentRemainder -= blockLength;
                    }
                    else if (blockset.Count > 0)
                    {
                        //allocate a new page
                        currentPageStart += currentPageSize;
                        currentPosition = currentPageStart;
                        block = blockset.FindBestBlock(currentPosition, long.MaxValue); //just find the biggest block
                        blockLength = block?.Length ?? 0;
                        while (blockLength <= (currentPageSize >> 1))//determine best new page size
                        {
                            if (currentPageSize <= minPageSize) break;
                            if (pageCountIndex >= (numPageSizes - 1)) break;
                            if ((currentPageSize <= targetPageSize) && (currentRemainder >= (currentPageSize - minPageSize))) break;

                            currentPageSize = currentPageSize >> 1;
                            pageCountIndex++;
                        }
                        currentPageSpace = currentPageSize;
                        pageCounts[pageCountIndex]++;
                        pageCount++;
                    }
                    else
                    {
                        break;
                    }
                }

                var currentTotalSize = currentPageStart + currentPageSize;

                if (ValidatePaging(pageCounts, baseShift, pageCount, currentPosition, currentTotalSize))
                {
                    return new BuilderPageSet(pageCounts, baseSizeStart << (int)baseShift, currentPosition, currentTotalSize, baseShift);
                }


                startPageSize *= 2;
                pageSizeMult *= 2;
                iteration++;
                if (iteration >= maxIterations)
                {
                    throw new Exception("Error building pages, too many iterations!");
                }
            }

            return null;
        }

        protected virtual bool ValidatePaging(uint[] pageCounts, uint baseShift, uint pageCount, ulong currentPosition, ulong currentTotalSize)
        {
            //override this to verify the given packing was adequate
            return true;
        }



        protected void BuildPointers(Dictionary<object, BuilderBlock> blocks)
        {
            foreach (var pref in PointerRefs)
            {
                if (pref.Data == null) continue;
                if (pref.Object == null) continue;

                var blockobj = pref.Object;
                var blockoff = pref.EmbedOffset;
                if (BlockRefs.TryGetValue(pref.Object, out var bref))
                {
                    blockobj = bref.Object;
                    blockoff = bref.EmbedOffset + blockoff;
                }

                if (blocks.TryGetValue(blockobj, out var bblock) == false) continue;

                var ptr = GetPointer(bblock);
                BufferUtil.WriteUlong(pref.Data, (int)pref.Pos, ptr + blockoff);
            }
        }

        protected virtual ulong GetPointer(BuilderBlock block)
        {
            //override this to change written pointers into a specific form
            if (block == null) return 0;
            if (block.Block == null) return 0;
            return block.Position;
        }



        protected void BuildData(List<BuilderBlock> blocks, byte[] data, uint offset)
        {
            foreach (var block in blocks)
            {
                if (BlockDataDict.TryGetValue(block.Block, out var bdata) == false) continue;
                if (bdata == null) continue;
                Buffer.BlockCopy(bdata, 0, data, (int)(block.Position + offset), bdata.Length);
            }
        }



    }




    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class BlockAnalyzer
    {
        public GameArchiveEntry FileEntry { get; set; }
        public BlockAnalyzerItem[] Blocks { get; set; }
        public BlockAnalyzerGroup[] BlocksByType { get; set; }
        public int UnknownBlocksCount { get; set; }

        public BlockAnalyzer(BlockReader reader, GameArchiveEntry file)
        {
            FileEntry = file;

            var opos = reader.Position;
            var dlist = new List<BlockAnalyzerItem>();
            foreach (var kvp in reader.BlockPool)
            {
                var item = new BlockAnalyzerItem();
                item.Position = kvp.Key;
                item.Block = kvp.Value as BlockBase;
                item.Array = kvp.Value as Array;
                item.String = kvp.Value as string;
                try
                {
                    if (item.Block != null)
                    {
                        item.Length = item.Block.BlockLength;
                    }
                    else if (item.Array != null)
                    {
                        var typ = item.Array.GetType().GetElementType();
                        var siz = Marshal.SizeOf(typ);
                        item.Length = (ulong)(item.Array.Length * siz);
                    }
                    else if (item.String != null)
                    {
                        item.Length = (ulong)(item.String.Length + 1);
                    }
                }
                catch { }
                reader.Position = item.Position;
                item.Offset = (ulong)reader.GetDataOffset();
                dlist.Add(item);
            }
            dlist.Sort((a, b) => a.Position.CompareTo(b.Position));

            //Blocks = dlist.ToArray();


            var dlist2 = new List<BlockAnalyzerItem>();
            ulong pos = 0;
            UnknownBlocksCount = 0;
            void addUnknownBlock(ulong len)
            {
                var data = (byte[])null;
                if ((int)(pos + len) <= reader.Data.Length)
                {
                    data = new byte[len];
                    Buffer.BlockCopy(reader.Data, (int)pos, data, 0, (int)len);
                }
                var gap = new BlockAnalyzerItem();
                gap.Position = pos;
                gap.Offset = pos;
                gap.Length = len;
                gap.Data = data;
                dlist2.Add(gap);
                UnknownBlocksCount++;
            }
            foreach (var item in dlist)
            {
                if (item.Offset > pos)
                {
                    if ((pos % 16) != 0) pos += (16 - (pos % 16));//ignore alignment paddings
                }
                if (item.Offset > pos)
                {
                    var len = item.Offset - pos;
                    addUnknownBlock(len);
                    pos = item.Offset;
                }
                dlist2.Add(item);
                if (item.Offset == pos)
                {
                    pos = item.Offset + item.Length;
                }
                else
                {
                    item.Overlapping = true;
                    pos = Math.Max(pos, item.Offset + item.Length);
                }
            }
            if ((pos % 16) != 0) pos += (16 - (pos % 16));//ignore alignment paddings
            var rem = reader.Data.Length - (long)pos;
            if (rem > 0)
            {
                addUnknownBlock((ulong)rem);
            }

            Blocks = dlist2.ToArray();



            var groups = new Dictionary<object, List<BlockAnalyzerItem>>();
            var nultype = new object();
            foreach (var block in Blocks)
            {
                var t = nultype;
                if (block.Block != null)
                {
                    t = block.Block.GetType();
                }
                else if (block.Array != null)
                {
                    t = block.Array.GetType();
                }
                else if (block.String != null)
                {
                    t = typeof(string);
                }
                if (groups.TryGetValue(t, out var g) == false)
                {
                    g = new();
                    groups[t] = g;
                }
                g.Add(block);
            }
            var glist = new List<BlockAnalyzerGroup>();
            foreach (var kvp in groups)
            {
                glist.Add(new BlockAnalyzerGroup(kvp.Key, kvp.Value.ToArray()));
            }
            BlocksByType = glist.ToArray();

        }
    }

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class BlockAnalyzerItem
    {
        public ulong Position { get; set; }
        public ulong Length { get; set; }
        public ulong Offset { get; set; }
        public bool Overlapping { get; set; }
        public BlockBase Block { get; set; }
        public Array Array { get; set; }
        public string String { get; set; }
        public byte[] Data { get; set; }

        public override string ToString()
        {
            var type = "########## ??? ##########";
            var val = "";
            if (Block != null)
            {
                type = Block.GetType().Name;
            }
            else if (Array != null)
            {
                type = Array.GetType().Name + " (" + Array.Length.ToString() + ")";
            }
            else if (String != null)
            {
                type = "";
                val = "\"" + String + "\"";
            }
            var usehex = true;
            var offs = usehex ? Offset.ToString("X").PadLeft(4, '0') : Offset.ToString();
            var leng = usehex ? Length.ToString("X") : Length.ToString();
            var overl = Overlapping ? "   (overlapping)" : "";
            return $"{offs} - {leng} - {type}{val}{overl}";
        }
    }

    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class BlockAnalyzerGroup
    {
        public object Type { get; set; }
        public BlockAnalyzerItem[] Items { get; set; }

        public BlockAnalyzerGroup(object type, BlockAnalyzerItem[] items)
        {
            Type = type;
            Items = items;
        }

        public override string ToString()
        {
            return $"{Type} : {(Items?.Length ?? 0)} items";
        }
    }

}
