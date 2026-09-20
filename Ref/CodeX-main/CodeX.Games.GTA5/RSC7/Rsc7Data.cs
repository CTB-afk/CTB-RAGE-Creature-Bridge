using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{
    public class Rsc7DataReader : BlockReader
    {
        private const ulong VIRTUAL_BASE = 0x50000000;
        private const ulong PHYSICAL_BASE = 0x60000000;

        public Rpf7ResourceFileEntry FileEntry;
        public DataEndianess Endianess;//TODO: implement big endian reads
        public int VirtualSize;
        public int PhysicalSize;

        public Rsc7DataReader(Rpf7ResourceFileEntry entry, byte[] data, DataEndianess endianess = DataEndianess.LittleEndian)
        {
            FileEntry = entry;
            Endianess = endianess;
            Data = data;
            VirtualSize = entry.VirtualSize;
            PhysicalSize = entry.PhysicalSize;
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

        public T ReadBlock<T>(Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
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
        public T ReadBlock<T>(ulong position, Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            if (position == 0) return default(T);
            var p = Position;
            Position = position;
            var b = ReadBlock<T>(createFunc);
            Position = p;
            return b;
        }

        public Rsc7Str ReadStr()
        {
            var str = new Rsc7Str();
            str.Read(this);
            return str;
        }
        public Rsc7StrA ReadStrA()
        {
            var str = new Rsc7StrA();
            str.Read(this);
            return str;
        }
        public Rsc7Arr<T> ReadArr<T>() where T : unmanaged
        {
            var arr = new Rsc7Arr<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc7Arr32<T> ReadArr32<T>() where T : unmanaged
        {
            var arr = new Rsc7Arr32<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc7Lst<T> ReadLst<T>() where T : Rsc7Block, new()
        {
            var arr = new Rsc7Lst<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc7Ptr<T> ReadPtr<T>(Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            var ptr = new Rsc7Ptr<T>();
            ptr.Read(this, createFunc);
            return ptr;
        }
        public Rsc7Ptr<T> ReadPtrPtr<T>() where T : Rsc7Block, new()
        {
            var ptr = new Rsc7Ptr<T>();
            ptr.ReadPtr(this);
            return ptr;
        }
        public Rsc7Ptr<T> ReadPtrItem<T>(Rsc7Ptr<T> ptr, Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            ptr.ReadItem(this, createFunc);
            return ptr;
        }
        public Rsc7PtrArr<T> ReadPtrArr<T>(Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            var arr = new Rsc7PtrArr<T>();
            arr.Read(this, createFunc);
            return arr;
        }
        public Rsc7ArrArr<T> ReadArrArrPtrs<T>() where T : unmanaged
        {
            var arr = new Rsc7ArrArr<T>();
            arr.ReadPtrs(this);
            return arr;
        }
        public Rsc7ArrArr<T> ReadArrArrItems<T>(Rsc7ArrArr<T> arr, uint count) where T : unmanaged
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc7RawArr<T> ReadRawArrPtr<T>() where T : unmanaged
        {
            var arr = new Rsc7RawArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc7RawArr<T> ReadRawArrItems<T>(Rsc7RawArr<T> arr, uint count) where T : unmanaged
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc7RawLst<T> ReadRawLstPtr<T>() where T : Rsc7Block, new()
        {
            var arr = new Rsc7RawLst<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc7RawLst<T> ReadRawLstItems<T>(Rsc7RawLst<T> arr, uint count, Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            arr.ReadItems(this, count, createFunc);
            return arr;
        }
        public Rsc7RawPtrArr<T> ReadRawPtrArrPtr<T>() where T : Rsc7Block, new()
        {
            var arr = new Rsc7RawPtrArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc7RawPtrArr<T> ReadRawPtrArrItems<T>(Rsc7RawPtrArr<T> arr, uint count, Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            arr.ReadItems(this, count, createFunc);
            return arr;
        }

        public static BlockAnalyzer Analyze<T>(Rpf7ResourceFileEntry rfe, byte[] data, Func<Rsc7DataReader, T> createFunc = null) where T : Rsc7Block, new()
        {
            var r = new Rsc7DataReader(rfe, data);
            var block = r.ReadBlock<T>(createFunc);
            var analyzer = new BlockAnalyzer(r, rfe);
            return analyzer;
        }
    }
    public class Rsc7DataWriter : BlockWriter
    {
        public HashSet<object> PhysicalBlocks = new HashSet<object>();


        protected override bool ValidatePaging(uint[] pageCounts, uint baseShift, uint pageCount, ulong currentPosition, ulong currentTotalSize)
        {
            var pageFlags = new Rpf7ResourcePageFlags(pageCounts, baseShift);
            if ((pageCount == pageFlags.Count) && (pageFlags.Size >= currentPosition)) //make sure page counts fit in the flags value
            {
                if (pageFlags.Size != currentTotalSize)
                { }
                return true;
            }
            return false;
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
            var blockmap = (Rsc7BlockMap)null;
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
                if ((block is Rsc7Block) || (block is Array))
                {
                    bblock.Align = 16;
                }
                if (block is Rsc7BlockMap)
                {
                    blockmap = block as Rsc7BlockMap;
                    blockmapdata = bdata;
                }
            }
            if (vblocks.Count > 0)
            {
                vblocks[0].IsRoot = true;
            }

            var vpages = BuildPages(vblocks, 9, 5, 512);
            var ppages = BuildPages(pblocks, 9, 2, 512);
            var vlen = vpages.TotalSize;
            var plen = ppages.TotalSize;
            var tlen = vlen + plen;
            var data = new byte[tlen];

            if (blockmap != null)
            {
                ////TODO: find correct values for these...
                //blockmap.VirtualPagesCount = (byte)vpages.PageCount;
                //blockmap.PhysicalPagesCount = (byte)ppages.PageCount;
            }

            BuildPointers(blocks);

            BuildData(vblocks, data, 0);
            BuildData(pblocks, data, vlen);


            var vflags = new Rpf7ResourcePageFlags(vpages.PageCounts, vpages.EndShift);
            var pflags = new Rpf7ResourcePageFlags(ppages.PageCounts, ppages.EndShift);
            uint vv = (version >> 4) & 0xF;
            uint pv = (version >> 0) & 0xF;
            uint vf = vflags.Value + (vv << 28);
            uint pf = pflags.Value + (pv << 28);

            //var compressed = data;
            var compressed = BufferUtil.Compress(data); //deflate

            var output = Rpf7ResourceFileEntry.AddResourceHeader(compressed, version, vf, pf);

            return output;
        }



        public void WriteBlock<T>(T block) where T : Rsc7Block, new()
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
        public void WriteBlocks<T>(T[] blocks) where T : Rsc7Block, new()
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

        public void WriteStr(Rsc7Str str)
        {
            str.Write(this);
        }
        public void WriteStrA(Rsc7StrA str)
        {
            str.Write(this);
        }
        public void WriteArr<T>(Rsc7Arr<T> arr) where T : unmanaged
        {
            arr.Write(this);
        }
        public void WriteArr32<T>(Rsc7Arr32<T> arr) where T : unmanaged
        {
            arr.Write(this);
        }
        public void WriteLst<T>(Rsc7Lst<T> lst) where T : Rsc7Block, new()
        {
            lst.Write(this);
        }
        public void WritePtr<T>(Rsc7Ptr<T> ptr) where T : Rsc7Block, new()
        {
            ptr.Write(this);
        }
        public void WritePtrArr<T>(Rsc7PtrArr<T> ptr) where T : Rsc7Block, new()
        {
            ptr.Write(this);
        }
        public void WriteArrArr<T>(Rsc7ArrArr<T> ptr) where T : unmanaged
        {
            ptr.Write(this);
        }
        public void WriteRawArrPtr<T>(Rsc7RawArr<T> ptr) where T : unmanaged
        {
            ptr.Write(this);
        }
        public void WriteRawLstPtr<T>(Rsc7RawLst<T> ptr) where T : Rsc7Block, new()
        {
            ptr.Write(this);
        }
        public void WriteRawPtrArr<T>(Rsc7RawPtrArr<T> ptr) where T : Rsc7Block, new()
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

    [TC(typeof(EXP))] public interface Rsc7Block : BlockBase
    {
        bool IsPhysical { get; }
        void Read(Rsc7DataReader reader);
        void Write(Rsc7DataWriter writer);
    }
    [TC(typeof(EXP))] public abstract class Rsc7BlockBase : Rsc7Block
    {
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public abstract ulong BlockLength { get; }
        public abstract void Read(Rsc7DataReader reader);
        public abstract void Write(Rsc7DataWriter writer);
    }
    [TC(typeof(EXP))] public abstract class Rsc7FileBase : Rsc7BlockBase
    {
        public ulong VFT { get; set; }
        public Rsc7Ptr<Rsc7BlockMap> BlockMap { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc7BlockMap>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
        }
    }

    [TC(typeof(EXP))] public struct Rsc7Str
    {
        public ulong Position { get; set; }
        public string Value { get; set; }

        public Rsc7Str(string str)
        {
            Position = 0;
            Value = str;
        }

        public void Read(Rsc7DataReader reader)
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
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7StrA
    {
        public ulong Position { get; set; }
        public ushort Length { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public string Value { get; set; }

        public Rsc7StrA(string str)
        {
            Position = 0;
            Value = str;
            Length = (ushort)(str?.Length ?? 0);
            Capacity = (ushort)((Length > 0) ? (Length + 1) : 0);
        }

        public void Read(Rsc7DataReader reader)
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
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7Arr<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public T[] Items { get; set; }

        public Rsc7Arr(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Items = items;
        }

        public void Read(Rsc7DataReader reader)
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
        public void Read(Rsc7DataReader reader, ushort count)
        {
            Position = reader.ReadUInt64();
            Count = count;
            Capacity = count;
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7Arr32<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public uint Count { get; set; }
        public uint Capacity { get; set; }
        public T[] Items { get; set; }

        public Rsc7Arr32(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Items = items;
        }

        public void Read(Rsc7DataReader reader)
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
        public void Read(Rsc7DataReader reader, uint count)
        {
            Position = reader.ReadUInt64();
            Count = count;
            Capacity = count;
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7Lst<T> where T : Rsc7Block, new()
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public T[] Items { get; set; }

        public Rsc7Lst(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Items = items;
        }

        public void Read(Rsc7DataReader reader)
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
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7Ptr<T> where T : Rsc7Block, new()
    {
        public ulong Position { get; set; }
        public T Item { get; set; }

        public Rsc7Ptr(T item)
        {
            Position = 0;
            Item = item;
        }

        public void ReadPtr(Rsc7DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void Read(Rsc7DataReader reader, Func<Rsc7DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt64();
            Item = reader.ReadBlock<T>(Position, createFunc);
        }
        public void ReadItem(Rsc7DataReader reader, Func<Rsc7DataReader, T> createFunc = null)
        {
            Item = reader.ReadBlock<T>(Position, createFunc);
        }
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7PtrArr<T> where T : Rsc7Block, new()
    {
        public ulong Position { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unknown { get; set; }
        public ulong[] Pointers { get; set; }
        public T[] Items { get; set; }

        public Rsc7PtrArr(T[] items)
        {
            Position = 0;
            Count = (ushort)(items?.Length ?? 0);
            Capacity = Count;
            Unknown = 0;
            Pointers = new ulong[Count];
            Items = items;
        }

        public void Read(Rsc7DataReader reader, Func<Rsc7DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt64();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            Unknown = reader.ReadUInt32();
            if (Unknown != 0)
            { }
            if (Capacity != Count)
            { }
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<ulong>(Count);
            Items = new T[Count];
            for (int i = 0; i < Count; i++)
            {
                Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
            }
            reader.Position = p;
        }
        public void Write(Rsc7DataWriter writer)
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
                if (Items != null)
                {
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
    [TC(typeof(EXP))] public struct Rsc7ArrArr<T> where T : unmanaged
    {
        public uint Count { get; set; }
        public ulong CountsPtr { get; set; }
        public ulong PointersPtr { get; set; }
        public uint[] Counts { get; set; }
        public ulong[] Pointers { get; set; }
        public T[][] Items { get; set; }

        public void ReadPtrs(Rsc7DataReader reader)
        {
            CountsPtr = reader.ReadUInt64();
            PointersPtr = reader.ReadUInt64();
        }
        public void ReadItems(Rsc7DataReader reader, uint count)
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
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7RawArr<T> where T : unmanaged
    {
        public ulong Position { get; set; }
        public T[] Items { get; set; }

        public Rsc7RawArr(T[] items) { Items = items; }

        public void ReadPtr(Rsc7DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc7DataReader reader, uint count)
        {
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7RawLst<T> where T : Rsc7Block, new()
    {
        public ulong Position { get; set; }
        public T[] Items { get; set; }

        public Rsc7RawLst(T[] items) { Items = items; }

        public void ReadPtr(Rsc7DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc7DataReader reader, uint count, Func<Rsc7DataReader, T> createFunc = null)
        {
            if (Position != 0)
            {
                var p = reader.Position;
                reader.Position = Position;
                Items = new T[count];
                for (int i = 0; i < count; i++)
                {
                    Items[i] = reader.ReadBlock<T>(createFunc);
                }
                reader.Position = p;
            }
        }
        public void Write(Rsc7DataWriter writer)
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
    [TC(typeof(EXP))] public struct Rsc7RawPtrArr<T> where T : Rsc7Block, new()
    {
        public ulong Position { get; set; }
        public ulong[] Pointers { get; set; }
        public T[] Items { get; set; }

        public Rsc7RawPtrArr(T[] items) { Items = items; }

        public void ReadPtr(Rsc7DataReader reader)
        {
            Position = reader.ReadUInt64();
        }
        public void ReadItems(Rsc7DataReader reader, uint count, Func<Rsc7DataReader, T> createFunc = null)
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
        public void Write(Rsc7DataWriter writer)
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

    [TC(typeof(EXP))] public class Rsc7String : Rsc7BlockBase
    {
        public override ulong BlockLength => 8;
        public ulong Position { get; set; }
        public string Value { get; set; }
        public uint FixedLength;

        public Rsc7String() { }
        public Rsc7String(uint fixedLength) { FixedLength = fixedLength; }
        public override void Read(Rsc7DataReader reader)
        {
            Position = reader.ReadUInt64();
            if (Position != 0)
            {
                var p = reader.Position;
                reader.Position = Position;
                if (FixedLength != 0)
                {
                    Value = Encoding.ASCII.GetString(reader.ReadArray<byte>(40, false)).Trim('\0');
                }
                else
                {
                    Value = reader.ReadStringNullTerminated();
                }
                reader.Position = p;
            }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public override string ToString()
        {
            return Value;
        }
    }
    [TC(typeof(EXP))] public class Rsc7BlockMap : Rsc7BlockBase
    {
        public override ulong BlockLength => _BlockLength;//16+(TotalPageCount*8)
        private ulong _BlockLength = 16 + (256 * 8);//default this to the max length so enough space always gets allocated by writer

        public uint Unknown_0h { get; set; }
        public uint Unknown_4h { get; set; }
        public byte VirtualPagesCount { get; set; }
        public byte PhysicalPagesCount { get; set; }
        public ushort Unknown_Ah { get; set; }
        public uint Unknown_Ch { get; set; }


        public override void Read(Rsc7DataReader reader)
        {
            Unknown_0h = reader.ReadUInt32();
            Unknown_4h = reader.ReadUInt32();
            VirtualPagesCount = reader.ReadByte();
            PhysicalPagesCount = reader.ReadByte();
            Unknown_Ah = reader.ReadUInt16();
            Unknown_Ch = reader.ReadUInt32();

            //calculate the actual block length here to keep the BlockAnalyzer happy
            _BlockLength = 16 + (ulong)(VirtualPagesCount + PhysicalPagesCount) * 8;

            ////TODO: remove this as it's not necessary. it's just here for testing/verification purposes
            //for (int i = 0; i < 256; i++)
            //{
            //    var value = reader.ReadUInt32();
            //    if (value != 0xCDCDCDCD)
            //    { break; }
            //}

        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(Unknown_0h);
            writer.WriteUInt32(Unknown_4h);
            writer.WriteByte(VirtualPagesCount);
            writer.WriteByte(PhysicalPagesCount);
            writer.WriteUInt16(Unknown_Ah);
            writer.WriteUInt32(Unknown_Ch);
            //not necessary to write padding
            writer.Position += (256 * 8);
        }
    }


    public static class Rsc7DataMap
    {
        public static List<T> Build<T>(List<T> entries, bool reversebuckets = false, T[] extest = null) where T : Rsc7DataMapEntry<T>
        {
            if (entries.Count < 1)
            {
                if ((extest != null) && (extest.Length != 0))
                { }
                return null;
            }

            var numbuckets = 0;
            var numkeys = entries.Count;
            if (numkeys < 11) numbuckets = 11;
            else if (numkeys < 29) numbuckets = 29;
            else if (numkeys < 59) numbuckets = 59;
            else if (numkeys < 107) numbuckets = 107;
            else if (numkeys < 191) numbuckets = 191;
            else if (numkeys < 331) numbuckets = 331;
            else if (numkeys < 563) numbuckets = 563;
            else if (numkeys < 953) numbuckets = 953;
            else if (numkeys < 1609) numbuckets = 1609;
            else if (numkeys < 2729) numbuckets = 2729;
            else if (numkeys < 4621) numbuckets = 4621;
            else if (numkeys < 7841) numbuckets = 7841;
            else if (numkeys < 13297) numbuckets = 13297;
            else if (numkeys < 22571) numbuckets = 22571;
            else if (numkeys < 38351) numbuckets = 38351;
            else if (numkeys < 65167) numbuckets = 65167;
            else /*if (numkeys < 65521)*/ numbuckets = 65521;
            //numbuckets = ((uint)numkeys / 4) * 4 + 3;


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
                    if (reversebuckets && (b.Count > 1)) b.Reverse();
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
                var numtags = extest.Length;
                if (numbuckets != numtags)
                { }//no hit
                else
                {
                    for (int i = 0; i < numtags; i++)
                    {
                        var ot = extest[i];
                        var nt = result[i];
                        if ((ot == null) != (nt == null))
                        { }//no hit
                        else if (ot != null)
                        {
                            if (ot.MapKey != nt.MapKey)
                            { }//no hit
                        }
                    }
                }
            }

            return result;
        }
        public static List<U> Flatten<T, U>(T[] entries, Func<T, U> yieldFunc, Comparison<U> sortFunc = null) where T : Rsc7DataMapEntry<T>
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
        public static Dictionary<uint, U> GetDictionary<T, U>(T[] entries, Func<T, U> yieldFunc) where T : Rsc7DataMapEntry<T>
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
    public interface Rsc7DataMapEntry<T>
    {
        uint MapKey { get; }
        T MapNext { get; set; }
    }
}
