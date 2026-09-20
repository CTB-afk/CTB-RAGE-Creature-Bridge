using CodeX.Core.Utilities;
using CodeX.Games.GTA4.IMG3;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CodeX.Games.GTA4.RSC5
{

    public class Rsc5DataReader : BlockReader
    {
        private const ulong VIRTUAL_BASE = 0x50000000;
        private const ulong PHYSICAL_BASE = 0x60000000;

        public Img3FileEntry FileEntry;
        public DataEndianess Endianess;//TODO: implement big endian reads
        public int VirtualSize;
        public int PhysicalSize;

        public Rsc5DataReader(Img3FileEntry entry, byte[] data, DataEndianess endianess = DataEndianess.LittleEndian)
        {
            FileEntry = entry;
            Endianess = endianess;
            Data = data;
            VirtualSize = entry.RscVirtualSize;
            PhysicalSize = entry.RscPhysicalSize;
            Position = 0x50000000;
        }

        public override int GetDataOffset()
        {
            var offset = (int)(Position & 0x0fffffff);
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
                    Position += exblock.BlockLength;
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
            if (position == 0) return default(T);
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
        public Rsc5PtrArr<T> ReadPtrArr<T>(Func<Rsc5DataReader, T> createFunc = null) where T : Rsc5Block, new()
        {
            var arr = new Rsc5PtrArr<T>();
            arr.Read(this, createFunc);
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

}
