//#define use_unsafe

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using CodeX.Core.Numerics;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Utilities
{
    public static class BufferUtil
    {

        [MI(MO.AggressiveInlining)] public static int ReadInt(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(int*)ptr;
                }
            }
            //return BitConverter.ToInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static uint ReadUint(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(uint*)ptr;
                }
            }
            //return BitConverter.ToUInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static long ReadLong(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(long*)ptr;
                }
            }
            //return BitConverter.ToUInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static ulong ReadUlong(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(ulong*)ptr;
                }
            }
            //return BitConverter.ToUInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static short ReadShort(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(short*)ptr;
                }
            }
            //return BitConverter.ToUInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static ushort ReadUshort(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(ushort*)ptr;
                }
            }
            //return BitConverter.ToUInt32(b, i);
        }
        [MI(MO.AggressiveInlining)] public static Half ReadHalf(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Half*)ptr;
                }
            }
            //return BitConverter.ToHalf(b, i);
        }
        [MI(MO.AggressiveInlining)] public static float ReadSingle(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(float*)ptr;
                }
            }
            //return BitConverter.ToSingle(b, i);
        }
        [MI(MO.AggressiveInlining)] public static double ReadDouble(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(double*)ptr;
                }
            }
            //return BitConverter.ToSingle(b, i);
        }
        [MI(MO.AggressiveInlining)] public static Vector2 ReadVector2(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Vector2*)ptr;
                }
            }
            //return new Vector2(BitConverter.ToSingle(b, i), BitConverter.ToSingle(b, i + 4));
        }
        [MI(MO.AggressiveInlining)] public static Vector3 ReadVector3(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Vector3*)ptr;
                }
            }
            //return new Vector3(BitConverter.ToSingle(b, i), BitConverter.ToSingle(b, i + 4), BitConverter.ToSingle(b, i + 8));
        }
        [MI(MO.AggressiveInlining)] public static Vector4 ReadVector4(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Vector4*)ptr;
                }
            }
            //return new Vector4(BitConverter.ToSingle(b, i), BitConverter.ToSingle(b, i + 4), BitConverter.ToSingle(b, i + 8), BitConverter.ToSingle(b, i + 12));
        }
        [MI(MO.AggressiveInlining)] public static ColourF ReadColourF(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(ColourF*)ptr;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static Colour ReadColour(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Colour*)ptr;
                }
            }
            //return new Color(b[i], b[i + 1], b[i + 2], b[i + 3]);
        }
        [MI(MO.AggressiveInlining)] public static Matrix3x4 ReadMatrix3x4(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Matrix3x4*)ptr;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static Matrix4x4 ReadMatrix4x4(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Matrix4x4*)ptr;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static Quaternion ReadQuaternion(byte[] b, int i)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(Quaternion*)ptr;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static T ReadStruct<T>(byte[] b, int i) where T : unmanaged
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    return *(T*)ptr;
                }
            }
            //GCHandle handle = GCHandle.Alloc(b, GCHandleType.Pinned);
            //var h = handle.AddrOfPinnedObject();
            //var r = Marshal.PtrToStructure<T>(h + i);
            //handle.Free();
            //return r;
        }
        [MI(MO.AggressiveInlining)] public static T[] ReadArray<T>(byte[] b, int i, int c) where T : unmanaged
        {
            if (c == 0) return null;

            var r = new T[c];
            unsafe
            {
                fixed (T* ptr = &r[0])
                {
                    var size = sizeof(T) * c;
                    var maxs = b.Length - i;
                    Marshal.Copy(b, i, (IntPtr)ptr, (size <= maxs) ? size : maxs);
                }
            }


            //var s = Marshal.SizeOf(typeof(T));
            //var r = new T[c];
            //GCHandle handle = GCHandle.Alloc(r, GCHandleType.Pinned);
            //var h = handle.AddrOfPinnedObject();
            //Marshal.Copy(b, i, h, s * c);
            //handle.Free();

            //Buffer.BlockCopy(b, i, r, 0, c * s);//this doesn't work :(

            //for (int n = 0; n < c; n++)
            //{
            //    int off = i + n * s;
            //    r[n] = ReadStruct<T>(b, off);
            //}

            return r;
        }


        [MI(MO.AggressiveInlining)] public static void WriteInt(byte[] b, int i, int v)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(int*)ptr = v;
                }
            }
            //var a = BitConverter.GetBytes(v);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteUint(byte[] b, int i, uint u)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(uint*)ptr = u;
                }
            }
            //var a = BitConverter.GetBytes(u);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteLong(byte[] b, int i, long u)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(long*)ptr = u;
                }
            }
            //var a = BitConverter.GetBytes(u);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteUlong(byte[] b, int i, ulong u)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(ulong*)ptr = u;
                }
            }
            //var a = BitConverter.GetBytes(u);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteShort(byte[] b, int i, short u)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(short*)ptr = u;
                }
            }
            //var a = BitConverter.GetBytes(u);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteUshort(byte[] b, int i, ushort u)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(ushort*)ptr = u;
                }
            }
            //var a = BitConverter.GetBytes(u);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteHalf(byte[] b, int i, Half f)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Half*)ptr = f;
                }
            }
            //var a = BitConverter.GetBytes(f);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteSingle(byte[] b, int i, float f)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(float*)ptr = f;
                }
            }
            //var a = BitConverter.GetBytes(f);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteDouble(byte[] b, int i, double f)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(double*)ptr = f;
                }
            }
            //var a = BitConverter.GetBytes(f);
            //Buffer.BlockCopy(a, 0, b, i, a.Length);
        }
        [MI(MO.AggressiveInlining)] public static void WriteVector2(byte[] b, int i, ref Vector2 v)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Vector2*)ptr = v;
                }
            }
            //WriteStruct(b, i, ref v);
            ////WriteSingle(b, i + 0, v.X);
            ////WriteSingle(b, i + 4, v.Y);
        }
        [MI(MO.AggressiveInlining)] public static void WriteVector3(byte[] b, int i, ref Vector3 v)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Vector3*)ptr = v;
                }
            }
            //WriteStruct(b, i, ref v);
            ////WriteSingle(b, i + 0, v.X);
            ////WriteSingle(b, i + 4, v.Y);
            ////WriteSingle(b, i + 8, v.Z);
        }
        [MI(MO.AggressiveInlining)] public static void WriteVector4(byte[] b, int i, ref Vector4 v)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Vector4*)ptr = v;
                }
            }
            //WriteStruct(b, i, ref v);
            ////WriteSingle(b, i + 00, v.X);
            ////WriteSingle(b, i + 04, v.Y);
            ////WriteSingle(b, i + 08, v.Z);
            ////WriteSingle(b, i + 12, v.W);
        }
        [MI(MO.AggressiveInlining)] public static void WriteColourF(byte[] b, int i, ref ColourF c)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(ColourF*)ptr = c;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static void WriteColour(byte[] b, int i, ref Colour c)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Colour*)ptr = c;
                }
            }
            //b[i] = c.R;
            //b[i + 1] = c.G;
            //b[i + 2] = c.B;
            //b[i + 3] = c.A;
        }
        [MI(MO.AggressiveInlining)] public static void WriteMatrix3x4(byte[] b, int i, ref Matrix3x4 m)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Matrix3x4*)ptr = m;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static void WriteMatrix4x4(byte[] b, int i, ref Matrix4x4 m)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Matrix4x4*)ptr = m;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static void WriteQuaternion(byte[] b, int i, ref Quaternion q)
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(Quaternion*)ptr = q;
                }
            }
        }
        [MI(MO.AggressiveInlining)] public static void WriteStruct<T>(byte[] b, int i, ref T s) where T : unmanaged
        {
            unsafe
            {
                fixed (byte* ptr = &b[i])
                {
                    *(T*)ptr = s;
                }
            }

            //int size = Marshal.SizeOf(typeof(T));
            //GCHandle handle = GCHandle.Alloc(s, GCHandleType.Pinned);
            //var h = handle.AddrOfPinnedObject();
            //Marshal.Copy(h, b, i, size);
            //handle.Free();


            //int size = Marshal.SizeOf(typeof(T));
            //IntPtr ptr = Marshal.AllocHGlobal(size);
            //Marshal.StructureToPtr(s, ptr, true);
            //Marshal.Copy(ptr, b, i, size);
            //Marshal.FreeHGlobal(ptr);
        }
        [MI(MO.AggressiveInlining)] public static void WriteArray<T>(byte[] b, int i, T[] a) where T : unmanaged
        {
            if ((a == null) || (a.Length == 0)) return;

            unsafe
            {
                fixed (T* ptr = &a[0])
                {
                    var size = sizeof(T) * a.Length;
                    Marshal.Copy((IntPtr)ptr, b, i, size);
                }
            }


            //var size = Marshal.SizeOf(typeof(T)) * a.Length;
            //GCHandle handle = GCHandle.Alloc(a, GCHandleType.Pinned);
            //var h = handle.AddrOfPinnedObject();
            //Marshal.Copy(h, b, i, size);
            //handle.Free();


            //var size = Marshal.SizeOf(typeof(T)) * a.Length;
            //Buffer.BlockCopy(a, 0, b, i, size);


            //int size = Marshal.SizeOf(typeof(T));
            //int offset = i;
            //for (int n = 0; n < a.Length; n++)
            //{
            //    byte[] arr = new byte[size];
            //    IntPtr ptr = Marshal.AllocHGlobal(size);
            //    Marshal.StructureToPtr(a[n], ptr, true);
            //    Marshal.Copy(ptr, arr, 0, size);
            //    Marshal.FreeHGlobal(ptr);
            //    Buffer.BlockCopy(arr, 0, b, offset, size);
            //    offset += size;
            //}

        }


        public static byte[] GetByteArray<T>(T[] a) where T : unmanaged
        {
            if (a == null) return null;
            unsafe
            {
                var size = sizeof(T) * a.Length;
                var b = new byte[size];
                WriteArray(b, 0, a);
                return b;
            }
        }




        public static byte[] Compress(byte[] data, int offset = 0) //compress using deflate algorithm
        {
            using (var ms = new MemoryStream())
            {
                using (var ds = new DeflateStream(ms, CompressionMode.Compress, true))
                {
                    ds.Write(data, offset, data.Length);
                    ds.Close();
                    byte[] deflated = ms.GetBuffer();
                    byte[] outbuf = new byte[ms.Length]; //need to copy to the right size buffer...
                    Array.Copy(deflated, outbuf, outbuf.Length);
                    return outbuf;
                }
            }
        }
        public static byte[] Decompress(byte[] data, int offset = 0) //decompress using deflate algorithm
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                ms.Position = offset;
                using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
                {
                    MemoryStream outstr = new MemoryStream();
                    ds.CopyTo(outstr);
                    byte[] deflated = outstr.GetBuffer();
                    byte[] outbuf = new byte[outstr.Length]; //need to copy to the right size buffer...
                    Array.Copy(deflated, outbuf, outbuf.Length);
                    return outbuf;
                }
            }
        }
        public static byte[] DecompressGZip(byte[] data, int offset = 0) //decompress using GZip algorithm
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                ms.Position = offset;
                using (var ds = new GZipStream(ms, CompressionMode.Decompress))
                {
                    MemoryStream outstr = new MemoryStream();
                    ds.CopyTo(outstr);
                    byte[] deflated = outstr.GetBuffer();
                    byte[] outbuf = new byte[outstr.Length]; //need to copy to the right size buffer...
                    Array.Copy(deflated, outbuf, outbuf.Length);
                    return outbuf;
                }
            }
        }







        public static ushort SwapBytes(ushort x)
        {
            return (ushort)(((x & 0xFF00) >> 8) | ((x & 0x00FF) << 8));
        }
        public static short SwapBytes(short x)
        {
            return (short)SwapBytes((ushort)x);
        }
        public static uint SwapBytes(uint x)
        {
            // swap adjacent 16-bit blocks
            x = (x >> 16) | (x << 16);
            // swap adjacent 8-bit blocks
            return ((x & 0xFF00FF00) >> 8) | ((x & 0x00FF00FF) << 8);
        }
        public static int SwapBytes(int x)
        {
            return (int)SwapBytes((uint)x);
        }
        public static ulong SwapBytes(ulong x)
        {
            //////// [not swapping 32bit blocks! careful!]
            ////// swap adjacent 32-bit blocks
            ////x = (x >> 32) | (x << 32);
            // swap adjacent 16-bit blocks
            x = ((x & 0xFFFF0000FFFF0000) >> 16) | ((x & 0x0000FFFF0000FFFF) << 16);
            // swap adjacent 8-bit blocks
            return ((x & 0xFF00FF00FF00FF00) >> 8) | ((x & 0x00FF00FF00FF00FF) << 8);
        }
        public static float SwapBytes(float f) //TODO: find a better way to do this?? use unmanaged code
        {
            var a = BitConverter.GetBytes(f);
            Array.Reverse(a);
            return BitConverter.ToSingle(a, 0);
        }
        public static Vector2 SwapBytes(Vector2 v)
        {
            var x = SwapBytes(v.X);
            var y = SwapBytes(v.Y);
            return new Vector2(x, y);
        }
        public static Vector3 SwapBytes(Vector3 v)
        {
            var x = SwapBytes(v.X);
            var y = SwapBytes(v.Y);
            var z = SwapBytes(v.Z);
            return new Vector3(x, y, z);
        }
        public static Vector4 SwapBytes(Vector4 v)
        {
            var x = SwapBytes(v.X);
            var y = SwapBytes(v.Y);
            var z = SwapBytes(v.Z);
            var w = SwapBytes(v.W);
            return new Vector4(x, y, z, w);
        }
        public static Vector2I SwapBytes(Vector2I v)
        {
            var x = SwapBytes(v.X);
            var y = SwapBytes(v.Y);
            return new Vector2I(x, y);
        }



        public static float GetUintFloat(uint v)
        {
            unsafe
            {
                return *(float*)&v;
            }
        }
        public static uint GetFloatUint(float v)
        {
            unsafe
            {
                return *(uint*)&v;
            }
        }
        public static string GetUintString(uint v)
        {
            unsafe
            {
                return new string((sbyte*)&v, 0, 4);
            }
        }
        public static uint GetStringUint(string s)
        {
            if (s == null) return 0;
            if (s.Length < 4) return 0;
            var b0 = (byte)s[0];
            var b1 = (byte)s[1];
            var b2 = (byte)s[2];
            var b3 = (byte)s[3];
            return b0 + ((uint)b1 << 8) + ((uint)b2 << 16) + ((uint)b3 << 24);
        }

        public static Half GetUshortHalf(ushort u)
        {
            unsafe
            {
                return *(Half*)&u;
            }
        }

        public static int GetStructSize<T>() where T : unmanaged
        {
            unsafe
            {
                return sizeof(T);
            }
        }


        public static string ReadStringNullTerminated(byte[] b, int i, Encoding encoding = null)
        {
            var chars = new List<byte>();
            var c = b[i];
            while (c != 0)
            {
                i++;
                chars.Add(c);
                c = b[i];
            }
            if (encoding == null) encoding = Encoding.UTF8;
            return encoding.GetString(chars.ToArray());
        }
        public static void WriteStringNullTerminated(byte[] b, int i, string s)//TODO: encoding
        {
            foreach (var c in s)
            {
                b[i] = ((byte)c);
                i++;
            }
            b[i] = 0;
        }

        public static void Swap<T>(ref T a, ref T b)
        {
            var t = a;
            a = b;
            b = t;
        }



        public static void ArrayAppend<T>(ref T[] array, params T[] items)
        {
            if (items == null) return;
            if (items.Length == 0) return;
            if ((items.Length == 1) && (items[0] == null)) return;
            var start = 0;
            if (array == null)
            {
                array = new T[items.Length];
            }
            else
            {
                start = array.Length;
                var nc = array.Length + items.Length;
                Array.Resize(ref array, nc);
            }
            Array.Copy(items, 0, array, start, items.Length);
        }
        public static void ExpandArray<T>(ref T[] array, int newLength)
        {
            if (newLength <= 0) return;
            if (array == null)
            {
                array = new T[newLength];
            }
            else if (array.Length < newLength)
            {
                Array.Resize(ref array, newLength);
            }
        }

    }



    public class BufferReader
    {
        public byte[] Data;
        public ulong Position;

        public virtual int GetDataOffset()
        {
            return (int)Position;
        }

        public byte[] ReadBytes(int count)
        {
            var offset = GetDataOffset();
            var bytes = new byte[count];
            Buffer.BlockCopy(Data, offset, bytes, 0, count);
            Position += (ulong)count;
            return bytes;
        }
        public byte[] ReadBytesReversed(int count)
        {
            var b = ReadBytes(count);
            Array.Reverse(b);
            return b;
        }
        public byte[] ReadBytes(ulong ptr, int count)
        {
            var p = Position;
            Position = ptr;
            var bytes = ReadBytes(count);
            Position = p;
            return bytes;
        }
        public byte ReadByte()
        {
            var v = Data[GetDataOffset()];
            Position++;
            return v;
        }
        public short ReadInt16()
        {
            var v = BufferUtil.ReadShort(Data, GetDataOffset());
            Position += 2;
            return v;
        }
        public ushort ReadUInt16()
        {
            var v = BufferUtil.ReadUshort(Data, GetDataOffset());
            Position += 2;
            return v;
        }
        public int ReadInt32()
        {
            var v = BufferUtil.ReadInt(Data, GetDataOffset());
            Position += 4;
            return v;
        }
        public uint ReadUInt32()
        {
            var v = BufferUtil.ReadUint(Data, GetDataOffset());
            Position += 4;
            return v;
        }
        public long ReadInt64()
        {
            var v = BufferUtil.ReadLong(Data, GetDataOffset());
            Position += 8;
            return v;
        }
        public ulong ReadUInt64()
        {
            var v = BufferUtil.ReadUlong(Data, GetDataOffset());
            Position += 8;
            return v;
        }
        public Half ReadHalf()
        {
            var v = BufferUtil.ReadHalf(Data, GetDataOffset());
            Position += 2;
            return v;
        }
        public float ReadSingle()
        {
            var v = BufferUtil.ReadSingle(Data, GetDataOffset());
            Position += 4;
            return v;
        }
        public double ReadDouble()
        {
            var v = BufferUtil.ReadDouble(Data, GetDataOffset());
            Position += 4;
            return v;
        }
        public string ReadStringNullTerminated(Encoding encoding = null)
        {
            var bytes = new List<byte>();
            var o = GetDataOffset();
            var temp = Data[o];
            uint i = 1;
            while (temp != 0)
            {
                bytes.Add(temp);
                temp = Data[o + i];
                i++;
            }
            Position += i;
            if (encoding == null) encoding = Encoding.UTF8;
            return encoding.GetString(bytes.ToArray());
        }
        public string ReadStringWithLength(int length, Encoding encoding = null)
        {
            var o = GetDataOffset();
            length = Math.Min(length, Data.Length - o);
            if (encoding == null) encoding = Encoding.UTF8;
            Position += (ulong)length;
            if (length == 0) return null;
            return encoding.GetString(Data, o, length);
        }
        public Vector2 ReadVector2()
        {
            var v = BufferUtil.ReadVector2(Data, GetDataOffset());
            Position += 8;
            return v;
        }
        public Vector2 ReadVector2(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadVector2();
            Position = p;
            return v;
        }
        public Vector3 ReadVector3()
        {
            var v = BufferUtil.ReadVector3(Data, GetDataOffset());
            Position += 12;
            return v;
        }
        public Vector3 ReadVector3(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadVector3();
            Position = p;
            return v;
        }
        public Vector4 ReadVector4()
        {
            var v = BufferUtil.ReadVector4(Data, GetDataOffset());
            Position += 16;
            return v;
        }
        public Vector4 ReadVector4(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadVector4();
            Position = p;
            return v;
        }
        public Colour ReadColour()
        {
            var v = BufferUtil.ReadColour(Data, GetDataOffset());
            Position += 4;
            return v;
        }
        public Colour ReadColour(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadColour();
            Position = p;
            return v;
        }
        public Matrix4x4 ReadMatrix4x4()
        {
            var v = BufferUtil.ReadMatrix4x4(Data, GetDataOffset());
            Position += 64;
            return v;
        }
        public Matrix4x4 ReadMatrix4x4(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadMatrix4x4();
            Position = p;
            return v;
        }
        public Matrix3x4 ReadMatrix3x4()
        {
            var v = BufferUtil.ReadMatrix3x4(Data, GetDataOffset());
            Position += 48;
            return v;
        }
        public Matrix3x4 ReadMatrix3x4(ulong position)
        {
            var p = Position;
            Position = position;
            var v = ReadMatrix3x4();
            Position = p;
            return v;
        }
        public T ReadStruct<T>() where T : unmanaged
        {
            var t = BufferUtil.ReadStruct<T>(Data, GetDataOffset());
            Position += (ulong)Marshal.SizeOf<T>();
            return t;
        }
        public T ReadStruct<T>(ulong position) where T : unmanaged
        {
            var p = Position;
            Position = position;
            var v = ReadStruct<T>();
            Position = p;
            return v;
        }
        public T[] ReadStructArray<T>(uint count) where T : unmanaged
        {
            if (Position == 0) return null;
            var newarr = BufferUtil.ReadArray<T>(Data, GetDataOffset(), (int)count);
            Position += count * (ulong)Marshal.SizeOf<T>();
            return newarr;
        }
        public T[] ReadStructArray<T>(uint count, ulong position) where T : unmanaged
        {
            if (position == 0) return null;
            var p = Position;
            Position = position;
            var b = ReadStructArray<T>(count);
            Position = p;
            return b;
        }

    }

    public class BufferWriter
    {
        public byte[] Data;
        public ulong Position;

        public void CreateBuffer(int length)
        {
            Data = new byte[length];
        }

        public virtual int GetDataOffset()
        {
            return (int)Position;
        }

        public void WriteBytes(byte[] data)
        {
            if (data == null) return;
            if (data.Length == 0) return;
            var offset = GetDataOffset();
            Buffer.BlockCopy(data, 0, Data, offset, data.Length);
            Position += (ulong)data.Length;
        }
        public void WriteBytesReversed(byte[] data)
        {
            if (data == null) return;
            if (data.Length == 0) return;
            var revdata = new byte[data.Length];
            Buffer.BlockCopy(data, 0, revdata, 0, data.Length);
            Array.Reverse(revdata);
            WriteBytes(revdata);
        }
        public void WriteByte(byte b)
        {
            Data[GetDataOffset()] = b;
            Position++;
        }
        public void WriteInt16(short s)
        {
            BufferUtil.WriteShort(Data, GetDataOffset(), s);
            Position += 2;
        }
        public void WriteUInt16(ushort u)
        {
            BufferUtil.WriteUshort(Data, GetDataOffset(), u);
            Position += 2;
        }
        public void WriteInt32(int i)
        {
            BufferUtil.WriteInt(Data, GetDataOffset(), i);
            Position += 4;
        }
        public void WriteUInt32(uint u)
        {
            BufferUtil.WriteUint(Data, GetDataOffset(), u);
            Position += 4;
        }
        public void WriteInt64(long l)
        {
            BufferUtil.WriteLong(Data, GetDataOffset(), l);
            Position += 8;
        }
        public void WriteUInt64(ulong u)
        {
            BufferUtil.WriteUlong(Data, GetDataOffset(), u);
            Position += 8;
        }
        public void WriteHalf(Half f)
        {
            BufferUtil.WriteHalf(Data, GetDataOffset(), f);
            Position += 2;
        }
        public void WriteSingle(float f)
        {
            BufferUtil.WriteSingle(Data, GetDataOffset(), f);
            Position += 4;
        }
        public void WriteDouble(double d)
        {
            BufferUtil.WriteDouble(Data, GetDataOffset(), d);
            Position += 8;
        }
        public void WriteStringNullTerminated(string s, Encoding encoding = null)
        {
            if (string.IsNullOrEmpty(s))
            {
                WriteByte(0);
                return;
            }
            if (encoding == null) encoding = Encoding.UTF8;
            var b = encoding.GetBytes(s);
            WriteBytes(b);
            WriteByte(0);
        }
        public void WriteVector2(Vector2 v)
        {
            BufferUtil.WriteVector2(Data, GetDataOffset(), ref v);
            Position += 8;
        }
        public void WriteVector3(Vector3 v)
        {
            BufferUtil.WriteVector3(Data, GetDataOffset(), ref v);
            Position += 12;
        }
        public void WriteVector4(Vector4 v)
        {
            BufferUtil.WriteVector4(Data, GetDataOffset(), ref v);
            Position += 16;
        }
        public void WriteColour(Colour c)
        {
            BufferUtil.WriteColour(Data, GetDataOffset(), ref c);
            Position += 4;
        }
        public void WriteMatrix4x4(Matrix4x4 m)
        {
            BufferUtil.WriteMatrix4x4(Data, GetDataOffset(), ref m);
            Position += 64;
        }
        public void WriteMatrix3x4(Matrix3x4 m)
        {
            BufferUtil.WriteMatrix3x4(Data, GetDataOffset(), ref m);
            Position += 48;
        }
        public void WriteStruct<T>(T s) where T : unmanaged
        {
            BufferUtil.WriteStruct(Data, GetDataOffset(), ref s);
            Position += (ulong)Marshal.SizeOf<T>();
        }
        public void WriteStructArray<T>(T[] arr) where T : unmanaged
        {
            if (arr == null) return;
            BufferUtil.WriteArray(Data, GetDataOffset(), arr);
            Position += (ulong)(arr.Length * Marshal.SizeOf<T>());
        }

        public void WritePadding(int alignment)
        {
            // Write enough bytes to the stream to get to the specified alignment.
            var pad = ((alignment - (int)(Position % (ulong)alignment)) % alignment);
            if (pad > 0) WriteBytes(new byte[pad]);
        }

    }



}
