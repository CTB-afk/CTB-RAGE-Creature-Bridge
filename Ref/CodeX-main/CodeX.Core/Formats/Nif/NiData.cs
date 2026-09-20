using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodeX.Core.Formats.Nif
{
    public class NifReader : DataReader
    {
        public NiFile File;
        public NiHeader Header;
        public NiFileVersion Version;
        public uint UserVersion;
        public uint UserVersion2;

        public List<NiPtrBase> Ptrs = new List<NiPtrBase>();


        public NifReader(Stream input, NiFile file, DataEndianess endianess = DataEndianess.LittleEndian) : base(input, endianess)
        {
            File = file;
        }

        public void ResolvePtrs(Dictionary<uint, NiObject> objmap)
        {
            foreach (var ptr in Ptrs)
            {
                if (objmap.TryGetValue(ptr.Ptr, out var item))
                {
                    ptr.Set(item);
                }
                else
                { }
            }
        }

        public NiPtr<T> ReadPtr<T>() where T : NiObject
        {
            var p = new NiPtr<T>();
            p.Read(this);
            if (p.Ptr != 0xFFFFFFFF)
            {
                Ptrs.Add(p);
                return p;
            }
            return null;
        }
        public NiPtr<T>[] ReadPtrArr<T>(uint count) where T : NiObject
        {
            if (count == 0) return null;
            var arr = new NiPtr<T>[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadPtr<T>();
            }
            return arr;
        }

        public bool ReadBoolNi()
        {
            if (Version <= NiFileVersion.V4_1_0_1)
            {
                return ReadUInt32() != 0;
            }
            else
            {
                return ReadByte() != 0;
            }
        }

        public string ReadIndexString()
        {
            if (Version >= NiFileVersion.V20_1_0_3)
            {
                var index = ReadUInt32();
                return Header.GetString(index);
            }
            else
            {
                return ReadString4bLen();
            }
        }
        public string[] ReadIndexStrings(uint count)
        {
            if (count == 0) return null;
            var arr = new string[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadIndexString();
            }
            return arr;
        }

        public T ReadNif<T>() where T : INifReadable, new()
        {
            var t = new T();
            t.Read(this);
            return t;
        }
        public T[] ReadNifArray<T>(uint count) where T : INifReadable, new()
        {
            if (count == 0) return null;
            var arr = new T[count];
            for (int i = 0; i < count; i++)
            {
                var t = new T();
                t.Read(this);
                arr[i] = t;
            }
            return arr;
        }

    }
    
    public interface INifReadable
    {
        void Read(NifReader r);
    }



    public abstract class NiPtrBase
    {
        public uint Ptr;

        public void Read(NifReader r)
        {
            Ptr = r.ReadUInt32();
        }
        public abstract void Set(object obj);
    }
    public class NiPtr<T> : NiPtrBase where T : NiObject
    {
        public T Item;

        public override void Set(object obj)
        {
            Item = obj as T;
            if (Item == null)
            {
                var tname = typeof(T).Name;
            }
        }

        public override string ToString()
        {
            return Item?.ToString() ?? ("(null) Ptr=" + Ptr.ToString());
        }
    }



}
