using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CodeX.Games.MP3.RSC5
{

    public class Rsc5DataReader : BlockReader
    {
        private const ulong VIRTUAL_BASE = 0x50000000;
        private const ulong PHYSICAL_BASE = 0x60000000;

        public Rpf4FileEntry FileEntry;
        public DataEndianess Endianess;//TODO: implement big endian reads
        public int VirtualSize;
        public int PhysicalSize;

        public Rsc5DataReader(Rpf4FileEntry entry, byte[] data, DataEndianess endianess = DataEndianess.LittleEndian)
        {
            FileEntry = entry;
            Endianess = endianess;
            Data = data;
            VirtualSize = (entry as Rpf4ResourceFileEntry).RscVirtualSize;
            PhysicalSize = (entry as Rpf4ResourceFileEntry).RscPhysicalSize;
            Position = 0x50000000;
        }

        public override int GetDataOffset()
        {
            var offset = (int)(Position & 0x0FFFFFFF);
            if ((Position & VIRTUAL_BASE) == VIRTUAL_BASE)
            {
                return offset;
            }
            if ((Position & PHYSICAL_BASE) == PHYSICAL_BASE)
            {
                return offset + VirtualSize;
            }
            throw new Exception("Invalid Position. Possibly the file is corrupted.");
        }

        public T ReadBlock<T>(Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            if (Position == 0) return default(T);
            if (BlockPool.TryGetValue(Position, out var exitem))
            {
                if (exitem is T exblock)
                {
                    return exblock;
                }
            }
            var block = (createFunc != null) ? createFunc(this) : new T();
            block.FilePosition = Position;
            block.Read(this);
            BlockPool[block.FilePosition] = block;
            return block;
        }
        public T ReadBlock<T>(ulong position, Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            if (position == 0 || position == 0xFFFFFFFF) return default(T);
            var p = Position;
            Position = position;
            var b = ReadBlock<T>(createFunc);
            Position = p;
            return b;
        }

        public Rsc5Str ReadStr()
        {
            var str = new Rsc5Str();
            str.Read(this);
            return str;
        }
        public Rsc5Arr<T> ReadArr<T>() where T : unmanaged
        {
            var arr = new Rsc5Arr<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc5Arr32<T> ReadArr32<T>() where T : unmanaged
        {
            var arr = new Rsc5Arr32<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc5Lst<T> ReadLst<T>() where T : Rsc5Block, new()
        {
            var arr = new Rsc5Lst<T>();
            arr.Read(this);
            return arr;
        }
        public Rsc5Ptr<T> ReadPtr<T>(Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            var arr = new Rsc5Ptr<T>();
            arr.Read(this, createFunc);
            return arr;
        }
        public Rsc5Ptr<T> ReadPtrItem<T>(Rsc5Ptr<T> ptr, Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            ptr.ReadItem(this, createFunc);
            return ptr;
        }
        public Rsc5Ptr<T> ReadPtrPtr<T>() where T : Rsc5Block, new()
        {
            var ptr = new Rsc5Ptr<T>();
            ptr.ReadPtr(this);
            return ptr;
        }
        public Rsc5PtrArr<T> ReadPtrArr<T>(Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            var arr = new Rsc5PtrArr<T>();
            arr.Read(this, createFunc);
            return arr;
        }
        public Rsc5ArrArr<T> ReadArrArrPtrs<T>() where T : unmanaged
        {
            var arr = new Rsc5ArrArr<T>();
            arr.ReadPtrs(this);
            return arr;
        }
        public Rsc5RawArr<T> ReadRawArrPtr<T>() where T : unmanaged
        {
            var arr = new Rsc5RawArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc5RawArr<T> ReadRawArrItems<T>(Rsc5RawArr<T> arr, uint count) where T : unmanaged
        {
            arr.ReadItems(this, count);
            return arr;
        }
        public Rsc5RawLst<T> ReadRawLstPtr<T>() where T : Rsc5Block, new()
        {
            var arr = new Rsc5RawLst<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc5RawLst<T> ReadRawLstItems<T>(Rsc5RawLst<T> arr, uint count, Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            arr.ReadItems(this, count, createFunc);
            return arr;
        }
        public Rsc5RawPtrArr<T> ReadRawPtrArrPtr<T>() where T : Rsc5Block, new()
        {
            var arr = new Rsc5RawPtrArr<T>();
            arr.ReadPtr(this);
            return arr;
        }
        public Rsc5RawPtrArr<T> ReadRawPtrArrItems<T>(Rsc5RawPtrArr<T> arr, uint count, Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            arr.ReadItems(this, count, createFunc);
            return arr;
        }
    }
    public class Rsc5DataWriter
    {
    }

    public interface Rsc5Block : BlockBase
    {
        bool IsPhysical { get; }
        void Read(Rsc5DataReader reader);
        void Write(Rsc5DataWriter writer);
    }
    public abstract class Rsc5BlockBase : Rsc5Block
    {
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public abstract ulong BlockLength { get; }
        public abstract void Read(Rsc5DataReader reader);
        public abstract void Write(Rsc5DataWriter writer);
    }
    public abstract class Rsc5FileBase : Rsc5BlockBase
    {
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
            //writer.Write(VFT);
            //writer.Write(BlockMap);
        }
    }
    public struct Rsc5Str
    {
        public uint Position;
        public string Value;

        public void Read(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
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
        public void Write(Rsc5DataWriter writer)
        {
        }

        public override string ToString()
        {
            return Value;
        }
    }
    public struct Rsc5Arr<T> where T : unmanaged
    {
        public uint Position;
        public ushort Count;
        public ushort Capacity;
        public T[] Items;

        public void Read(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            if (Capacity != Count)
            { }
            if (Count < 0)
            { }
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(Count);
            reader.Position = p;
        }
        public void Read(Rsc5DataReader reader, ushort count)
        {
            Position = reader.ReadUInt32();
            Count = count;
            Capacity = count;
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc5DataWriter writer)
        {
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
    public struct Rsc5Arr32<T> where T : unmanaged
    {
        public uint Position;
        public uint Count;
        public uint Capacity;
        public T[] Items;

        public void Read(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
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
        public void Read(Rsc5DataReader reader, uint count)
        {
            Position = reader.ReadUInt32();
            Count = count;
            Capacity = count;
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc5DataWriter writer)
        {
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
    public struct Rsc5Lst<T> where T : Rsc5Block, new()
    {
        public uint Position;
        public ushort Count;
        public ushort Capacity;
        public T[] Items;

        public void Read(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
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
        public void Write(Rsc5DataWriter writer)
        {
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
    public struct Rsc5Ptr<T> where T : Rsc5Block, new()
    {
        public uint Position;
        public T Item;

        public void Read(Rsc5DataReader reader, Func<Rsc5DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt32();
            Item = reader.ReadBlock<T>(Position, createFunc);
        }

        public void ReadPtr(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
        }

        public void ReadItem(Rsc5DataReader reader, Func<Rsc5DataReader, T> createFunc = null)
        {
            Item = reader.ReadBlock<T>(Position, createFunc);
        }

        public void Write(Rsc5DataWriter writer)
        {
        }

        public override string ToString()
        {
            return Item?.ToString() ?? Position.ToString();
        }
    }
    public struct Rsc5PtrArr<T> where T : Rsc5Block, new()
    {
        public uint Position;
        public ushort Count;
        public ushort Capacity;
        public uint[] Pointers;
        public T[] Items;

        public void Read(Rsc5DataReader reader, Func<Rsc5DataReader, T> createFunc = null)
        {
            Position = reader.ReadUInt32();
            Count = reader.ReadUInt16();
            Capacity = reader.ReadUInt16();
            if (Capacity != Count)
            { }
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<uint>(Count);
            Items = new T[Count];
            for (int i = 0; i < Count; i++)
            {
                Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
            }
            reader.Position = p;
        }
        public void Write(Rsc5DataWriter writer)
        {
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


    public class Rsc5BlockMap : Rsc5BlockBase
    {
        public override ulong BlockLength => 16 + (128 * 4);

        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }


        public override void Read(Rsc5DataReader reader)
        {
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();
            Unknown3 = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();

            //TODO: remove this as it's not necessary. it's just here for testing/verification purposes
            for (int i = 0; i < 128; i++)
            {
                var value = reader.ReadUInt32();
                if (value != 0xCDCDCDCD)
                { break; }
            }

            if (Unknown1 != 0)
            { }
            if (Unknown2 != 0xCDCDCDCD)
            { }
            if (Unknown3 != 0xCDCDCDCD)
            { }
            if (Unknown4 != 0xCDCDCDCD)
            { }

        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }
    public struct Rsc5ArrArr<T> where T : unmanaged
    {
        public uint Count;
        public ulong CountsPtr;
        public ulong PointersPtr;
        public uint[] Counts;
        public uint[] Pointers;
        public T[][] Items;

        public void ReadPtrs(Rsc5DataReader reader)
        {
            CountsPtr = reader.ReadUInt32();
            PointersPtr = reader.ReadUInt32();
        }
        public void ReadItems(Rsc5DataReader reader, uint count)
        {
            Count = count;
            var p = reader.Position;
            reader.Position = CountsPtr;
            Counts = reader.ReadArray<uint>(count);
            reader.Position = PointersPtr;
            Pointers = reader.ReadArray<uint>(count);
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
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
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
    public struct Rsc5RawArr<T> where T : unmanaged
    {
        public ulong Position;
        public T[] Items;

        public void ReadPtr(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
        }
        public void ReadItems(Rsc5DataReader reader, uint count)
        {
            var p = reader.Position;
            reader.Position = Position;
            Items = reader.ReadArray<T>(count);
            reader.Position = p;
        }
        public void Write(Rsc5DataWriter writer)
        {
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
    public struct Rsc5RawLst<T> where T : Rsc5Block, new()
    {
        public ulong Position;
        public T[] Items;

        public void ReadPtr(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
        }
        public void ReadItems(Rsc5DataReader reader, uint count, Func<Rsc5DataReader, T> createFunc = null)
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
        public void Write(Rsc5DataWriter writer)
        {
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
    public struct Rsc5RawPtrArr<T> where T : Rsc5Block, new()
    {
        public ulong Position;
        public uint[] Pointers;
        public T[] Items;

        public void ReadPtr(Rsc5DataReader reader)
        {
            Position = reader.ReadUInt32();
        }
        public void ReadItems(Rsc5DataReader reader, uint count, Func<Rsc5DataReader, T> createFunc = null)
        {
            var p = reader.Position;
            reader.Position = Position;
            Pointers = reader.ReadArray<uint>(count);
            Items = new T[count];
            for (int i = 0; i < count; i++)
            {
                Items[i] = reader.ReadBlock<T>(Pointers[i], createFunc);
            }
            reader.Position = p;
        }
        public void Write(Rsc5DataWriter writer)
        {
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

}
