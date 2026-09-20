using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using CodeX.Core.Numerics;

namespace CodeX.Core.Utilities
{

    public static class DataExtensions
    {


        public static string ReadStringNullTerminated(this BinaryReader r)
        {
            var bytes = new List<byte>();
            var b = r.ReadByte();
            while (b != 0)
            {
                bytes.Add(b);
                b = r.ReadByte();
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
        public static void WriteStringNullTerminated(this BinaryWriter w, string s)
        {
            var bytes = Encoding.UTF8.GetBytes(s);
            w.Write(bytes);
            w.Write((byte)0);
        }

    }

    public enum DataEndianess
    {
        LittleEndian,
        BigEndian
    }

    public class DataReader : BinaryReader
    {
        public DataEndianess Endianess;
        public virtual long Length => BaseStream.Length;
        public virtual long Position { get => BaseStream.Position; set => BaseStream.Position = value; }

        public DataReader(Stream input, DataEndianess endianess = DataEndianess.LittleEndian) : base(input)
        {
            Endianess = endianess;
        }
        public DataReader(Stream input, Encoding encoding, DataEndianess endianess = DataEndianess.LittleEndian) : base(input, encoding)
        {
            Endianess = endianess;
        }
        public DataReader(Stream input, Encoding encoding, bool leaveOpen, DataEndianess endianess = DataEndianess.LittleEndian) : base(input, encoding, leaveOpen)
        {
            Endianess = endianess;
        }

        public byte[] ReadBytesReversed(int count)
        {
            var b = ReadBytes(count);
            Array.Reverse(b);
            return b;
        }

        public override short ReadInt16()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToInt16(ReadBytesReversed(2), 0);
            }
            return base.ReadInt16();
        }
        public override ushort ReadUInt16()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToUInt16(ReadBytesReversed(2), 0);
            }
            return base.ReadUInt16();
        }
        public override int ReadInt32()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToInt32(ReadBytesReversed(4), 0);
            }
            return base.ReadInt32();
        }
        public override uint ReadUInt32()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToUInt32(ReadBytesReversed(4), 0);
            }
            return base.ReadUInt32();
        }
        public override long ReadInt64()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToInt64(ReadBytesReversed(8), 0);
            }
            return base.ReadInt64();
        }
        public override ulong ReadUInt64()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToUInt64(ReadBytesReversed(8), 0);
            }
            return base.ReadUInt64();
        }
        public override float ReadSingle()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToSingle(ReadBytesReversed(4), 0);
            }
            return base.ReadSingle();
        }
        public override double ReadDouble()
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                return BitConverter.ToDouble(ReadBytesReversed(8), 0);
            }
            return base.ReadDouble();
        }

        public string ReadString(bool nullTerminated)
        {
            if (nullTerminated)
            {
                var bytes = new List<byte>();
                var temp = ReadByte();
                while (temp != 0)
                {
                    bytes.Add(temp);
                    temp = ReadByte();
                }
                return Encoding.UTF8.GetString(bytes.ToArray());
            }
            return base.ReadString();
        }
        public string ReadString(bool nullTerminated, Encoding encoding)
        {
            if (nullTerminated)
            {
                var bytes = new List<byte>();
                var temp = ReadByte();
                while (temp != 0)
                {
                    bytes.Add(temp);
                    temp = ReadByte();
                }
                return encoding.GetString(bytes.ToArray());
            }
            return base.ReadString();
        }
        public string ReadStringSizeOf(int count)
        {
            var oldp = BaseStream.Position;
            var bytes = new List<byte>();
            var temp = ReadByte();
            while ((temp != 0) && (bytes.Count < count))
            {
                bytes.Add(temp);
                temp = ReadByte();
            }
            BaseStream.Position = oldp + count;
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
        public string ReadString1bLen()
        {
            var len = ReadByte();
            var bytes = ReadBytes(len);
            return Encoding.UTF8.GetString(bytes).TrimEnd('\0');
        }
        public string ReadString2bLen()
        {
            var len = ReadUInt16();
            var bytes = ReadBytes(len);
            return Encoding.UTF8.GetString(bytes).TrimEnd('\0');
        }
        public string ReadString4bLen()
        {
            var len = ReadInt32();
            if (len > 0x1000)
            { }//just a sanity check
            var bytes = ReadBytes(len);
            return Encoding.UTF8.GetString(bytes).TrimEnd('\0');
        }
        public string[] ReadString4bArr(uint count)
        {
            if (count == 0) return null;
            var arr = new string[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = ReadString4bLen();
            }
            return arr;
        }
        public string ReadLine()
        {
            var bytes = new List<byte>();
            var temp = ReadByte();
            while (temp != 0x0A)
            {
                bytes.Add(temp);
                temp = ReadByte();
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }

        public ushort[] ReadUshorts(uint count)
        {
            if (count == 0) return null;
            var arr = new ushort[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadUInt16();
            }
            return arr;
        }
        public short[] ReadShorts(uint count)
        {
            if (count == 0) return null;
            var arr = new short[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadInt16();
            }
            return arr;
        }
        public uint[] ReadUints(uint count)
        {
            if (count == 0) return null;
            var arr = new uint[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadUInt32();
            }
            return arr;
        }
        public int[] ReadInts(uint count)
        {
            if (count == 0) return null;
            var arr = new int[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadInt32();
            }
            return arr;
        }
        public float[] ReadFloats(uint count)
        {
            if (count == 0) return null;
            var arr = new float[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadSingle();
            }
            return arr;
        }
        public Vector2[] ReadVector2s(uint count)
        {
            if (count == 0) return null;
            var arr = new Vector2[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadVector2();
            }
            return arr;
        }
        public Vector3[] ReadVector3s(uint count)
        {
            if (count == 0) return null;
            var arr = new Vector3[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadVector3();
            }
            return arr;
        }
        public Vector4[] ReadVector4s(uint count)
        {
            if (count == 0) return null;
            var arr = new Vector4[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = ReadVector4();
            }
            return arr;
        }
        public Colour[] ReadColours(uint count)
        {
            if (count == 0) return null;
            var arr = new Colour[count];
            for (uint i = 0; i < count; i++)
            {
                arr[i] = Colour.FromAbgr(ReadUInt32());
            }
            return arr;
        }


        public Vector2 ReadVector2()
        {
            var v = new Vector2();
            v.X = ReadSingle();
            v.Y = ReadSingle();
            return v;
        }
        public Vector3 ReadVector3()
        {
            var v = new Vector3();
            v.X = ReadSingle();
            v.Y = ReadSingle();
            v.Z = ReadSingle();
            return v;
        }
        public Vector4 ReadVector4()
        {
            var v = new Vector4();
            v.X = ReadSingle();
            v.Y = ReadSingle();
            v.Z = ReadSingle();
            v.W = ReadSingle();
            return v;
        }
        public Matrix4x4 ReadMatrix4x4()
        {
            var m = new Matrix4x4();
            m.M11 = ReadSingle();
            m.M21 = ReadSingle();
            m.M31 = ReadSingle();
            m.M41 = ReadSingle();
            m.M12 = ReadSingle();
            m.M22 = ReadSingle();
            m.M32 = ReadSingle();
            m.M42 = ReadSingle();
            m.M13 = ReadSingle();
            m.M23 = ReadSingle();
            m.M33 = ReadSingle();
            m.M43 = ReadSingle();
            m.M14 = ReadSingle();
            m.M24 = ReadSingle();
            m.M34 = ReadSingle();
            m.M44 = ReadSingle();
            return m;
        }
        public Matrix3x3 ReadMatrix3x3()
        {
            var m = new Matrix3x3();
            m.M11 = ReadSingle();
            m.M21 = ReadSingle();
            m.M31 = ReadSingle();
            m.M12 = ReadSingle();
            m.M22 = ReadSingle();
            m.M32 = ReadSingle();
            m.M13 = ReadSingle();
            m.M23 = ReadSingle();
            m.M33 = ReadSingle();
            return m;
        }
        public Matrix3x4 ReadMatrix3x4()
        {
            var m = new Matrix3x4();
            m.Row1 = ReadVector4();
            m.Row2 = ReadVector4();
            m.Row3 = ReadVector4();
            return m;
        }

        public T ReadStruct<T>() where T : unmanaged
        {
            //WARNING: this ignores endianess
            unsafe
            {
                var data = ReadBytes(sizeof(T));
                return BufferUtil.ReadStruct<T>(data, 0);
            }
        }
        public T[] ReadStructs<T>(int count) where T : unmanaged
        {
            //WARNING: this ignores endianess
            unsafe
            {
                var data = ReadBytes(sizeof(T) * count);
                return BufferUtil.ReadArray<T>(data, 0, count);
            }
        }
        public T[] ReadStructArray<T>() where T : unmanaged
        {
            //to match DataWriter.WriteStructArray<T>, reads an int length, then the array.
            //WARNING: this ignores endianess
            var count = ReadInt32();
            if (count <= 0) return null;
            return ReadStructs<T>(count);
        }

        public T ReadObject<T>() where T : IDataReadWrite, new()
        {
            var o = new T();
            o.Read(this);
            return o;
        }

        public T[] ReadArray<T>(int count, Func<DataReader, T> readFunc)
        {
            var arr = new T[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = readFunc(this);
            }
            return arr;
        }

    }

    public class DataWriter : BinaryWriter
    {
        public DataEndianess Endianess;
        public virtual long Length => BaseStream.Length;
        public virtual long Position { get => BaseStream.Position; set => BaseStream.Position = value; }

        public DataWriter(Stream output, DataEndianess endianess = DataEndianess.LittleEndian) : base(output)
        {
            Endianess = endianess;
        }
        public DataWriter(Stream output, Encoding encoding, DataEndianess endianess = DataEndianess.LittleEndian) : base(output, encoding)
        {
            Endianess = endianess;
        }
        public DataWriter(Stream output, Encoding encoding, bool leaveOpen, DataEndianess endianess = DataEndianess.LittleEndian) : base(output, encoding, leaveOpen)
        {
            Endianess = endianess;
        }

        public void WriteBytesReversed(byte[] bytes)
        {
            Array.Reverse(bytes);
            Write(bytes);
        }

        public override void Write(short value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(ushort value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(int value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(uint value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(long value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(ulong value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(float value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }
        public override void Write(double value)
        {
            if (Endianess == DataEndianess.BigEndian)
            {
                WriteBytesReversed(BitConverter.GetBytes(value));
            }
            else
            {
                base.Write(value);
            }
        }

        public void Write(string value, bool nullTerminated)
        {
            if (nullTerminated)
            {
                foreach (var c in value)
                {
                    Write((byte)c);
                }
                Write((byte)0);
            }
            else
            {
                Write(value);
            }
        }

        public void Write(Vector2 value)
        {
            Write(value.X);
            Write(value.Y);
        }
        public void Write(Vector3 value)
        {
            Write(value.X);
            Write(value.Y);
            Write(value.Z);
        }
        public void Write(Vector4 value)
        {
            Write(value.X);
            Write(value.Y);
            Write(value.Z);
            Write(value.W);
        }
        public void Write(Matrix4x4 value)
        {
            Write(value.M11);
            Write(value.M21);
            Write(value.M31);
            Write(value.M41);
            Write(value.M12);
            Write(value.M22);
            Write(value.M32);
            Write(value.M42);
            Write(value.M13);
            Write(value.M23);
            Write(value.M33);
            Write(value.M43);
            Write(value.M14);
            Write(value.M24);
            Write(value.M34);
            Write(value.M44);
        }
        public void WriteStruct<T>(T value) where T : unmanaged
        {
            //WARNING: this ignores endianess
            unsafe
            {
                var data = new byte[sizeof(T)];
                BufferUtil.WriteStruct(data, 0, ref value);
                Write(data);
            }
        }
        public void WriteStructs<T>(T[] arr) where T : unmanaged
        {
            //WARNING: this ignores endianess
            if (arr == null)
            {
                return;
            }
            unsafe
            {
                var data = new byte[sizeof(T) * arr.Length];
                BufferUtil.WriteArray(data, 0, arr);
                Write(data);
            }
        }
        public void WriteStructArray<T>(T[] arr) where T : unmanaged
        {
            //writes an int array length, then the array
            //WARNING: this ignores endianess
            if (arr == null)
            {
                Write(0);
                return;
            }
            Write(arr.Length);
            unsafe
            {
                var data = new byte[sizeof(T) * arr.Length];
                BufferUtil.WriteArray(data, 0, arr);
                Write(data);
            }
        }

        public void WriteObject<T>(T value) where T : IDataReadWrite
        {
            value.Write(this);//is this really necessary?
        }

        public void WriteArray<T>(T[] arr, Action<DataWriter, T> writeFunc)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                writeFunc(this, arr[i]);
            }
        }

    }


    public interface IDataReadWrite
    {
        void Read(DataReader r);
        void Write(DataWriter w);
    }

}
