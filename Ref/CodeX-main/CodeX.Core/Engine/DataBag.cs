using CodeX.Core.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using System.Globalization;
using System.Xml;
using System.Numerics;
using CodeX.Core.Numerics;

namespace CodeX.Core.Engine
{

    public enum DataBagValueType : byte
    {
        None = 0,
        Float = 1,
        Float2 = 2,
        Float3 = 3,
        Float4 = 4,
        Float3x4 = 5,
        Float4x4 = 6,
        UInt8 = 7,
        UInt16 = 8,
        UInt32 = 9,
        UInt64 = 10,
        Int8 = 11,
        Int16 = 12,
        Int32 = 13,
        Int64 = 14,
        Double = 15,
        String = 16,
        Array = 17,
        Object = 18, //a pointer to another object
        Struct = 19, //same as object, but embedded
        Enum8 = 20,
        Enum16 = 21,
        Enum32 = 22,
        Flags32 = 23,//flags enum
        Boolean = 24,
        Hash = 25,
        Char = 26,
        Lookup = 27,//stored as array of DataBag
        FnvHash = 28,
    }
    public class DataBagValueTypes
    {
        public static uint GetLength(DataBagValueType t)
        {
            switch (t)
            {
                case DataBagValueType.None:
                case DataBagValueType.String:
                case DataBagValueType.Array:
                case DataBagValueType.Lookup:
                case DataBagValueType.Object: return 0;
                case DataBagValueType.Float: return 4;
                case DataBagValueType.Float2: return 8;
                case DataBagValueType.Float3: return 12;
                case DataBagValueType.Float4: return 16;
                case DataBagValueType.Float3x4: return 48;
                case DataBagValueType.Float4x4: return 64;
                case DataBagValueType.UInt8: return 1;
                case DataBagValueType.UInt16: return 2;
                case DataBagValueType.UInt32: return 4;
                case DataBagValueType.UInt64: return 8;
                case DataBagValueType.Int8: return 1;
                case DataBagValueType.Int16: return 2;
                case DataBagValueType.Int32: return 4;
                case DataBagValueType.Int64: return 8;
                case DataBagValueType.Double: return 8;
                case DataBagValueType.Enum8: return 1;
                case DataBagValueType.Enum16: return 2;
                case DataBagValueType.Enum32: return 4;
                case DataBagValueType.Flags32: return 4;
                case DataBagValueType.Boolean: return 1;
                case DataBagValueType.Hash: return 4;
                case DataBagValueType.FnvHash: return 8;
                case DataBagValueType.Char: return 1;
                case DataBagValueType.Struct: return 0;//no way of knowing the size of this here
                default:
                    return 0;
            }

        }
        public static string GetCSharpType(DataBagValueType t, DataBagValueType dataType = DataBagValueType.None)
        {
            switch (t)
            {
                default:
                case DataBagValueType.None: return "NOTYPE";
                case DataBagValueType.String: return "string";
                case DataBagValueType.Array: return $"{GetCSharpType(dataType)}[]";
                case DataBagValueType.Lookup: return "DataBag2[]";//$"Dictionary<JenkHash, {GetCSharpType(dataType)}>";
                case DataBagValueType.Object: return "DataBag2";
                case DataBagValueType.Float: return "float";
                case DataBagValueType.Float2: return "Vector2";
                case DataBagValueType.Float3: return "Vector3";
                case DataBagValueType.Float4: return "Vector4";
                case DataBagValueType.Float3x4: return "Matrix3x4";
                case DataBagValueType.Float4x4: return "Matrix";
                case DataBagValueType.UInt8: return "byte";
                case DataBagValueType.UInt16: return "ushort";
                case DataBagValueType.UInt32: return "uint";
                case DataBagValueType.UInt64: return "ulong";
                case DataBagValueType.Int8: return "sbyte";
                case DataBagValueType.Int16: return "short";
                case DataBagValueType.Int32: return "int";
                case DataBagValueType.Int64: return "long";
                case DataBagValueType.Double: return "double";
                case DataBagValueType.Enum8: return "byte";//TODO: handle enum types here?
                case DataBagValueType.Enum16: return "ushort";
                case DataBagValueType.Enum32: return "uint";
                case DataBagValueType.Flags32: return "uint";
                case DataBagValueType.Boolean: return "bool";
                case DataBagValueType.Hash: return "JenkHash";
                case DataBagValueType.FnvHash: return "FnvHash";
                case DataBagValueType.Char: return "byte";
                case DataBagValueType.Struct: return "DataBag2";
            }
        }
    }



    [TC(typeof(EXP))] public class DataBag2 : ICustomTypeDescriptor
    {
        public object Owner;
        public DataSchemaClass Class;
        public byte[] Data;
        public int Offset;
        public Dictionary<uint, object> Objects;

        public DataBag2(DataSchemaClass cls)
        {
            Class = cls;
            Data = (cls.DataSize > 0) ? new byte[cls.DataSize] : null;
            Offset = 0;
        }
        public DataBag2(DataSchemaClass cls, byte[] data, int offset)
        {
            Class = cls;
            Data = data;
            Offset = offset;
        }

        public int GetOffset(JenkHash f)
        {
            if (Class.FieldsLookup.TryGetValue(f, out var field))
            {
                return Offset + field.Offset;
            }
            return -1;
        }

        public object Get(string f)
        {
            return Get(JenkHash.GenHash(f));
        }
        public object Get(JenkHash f)
        {
            var field = Class.GetField(f);
            if (field == null) return null;
            switch (field.DataType)
            {
                case DataBagValueType.Float: return GetFloat(f);
                case DataBagValueType.Float2: return GetFloat2(f);
                case DataBagValueType.Float3: return GetFloat3(f);
                case DataBagValueType.Float4: return GetFloat4(f);
                case DataBagValueType.Float3x4: return GetFloat3x4(f);
                case DataBagValueType.Float4x4: return GetFloat4x4(f);
                case DataBagValueType.UInt8: return GetUInt8(f);
                case DataBagValueType.UInt16: return GetUInt16(f);
                case DataBagValueType.UInt32: return GetUInt32(f);
                case DataBagValueType.UInt64: return GetUInt64(f);
                case DataBagValueType.Int8: return GetInt8(f);
                case DataBagValueType.Int16: return GetInt16(f);
                case DataBagValueType.Int32: return GetInt32(f);
                case DataBagValueType.Int64: return GetInt64(f);
                case DataBagValueType.Double: return GetDouble(f);
                case DataBagValueType.Enum8: return GetUInt8(f);
                case DataBagValueType.Enum16: return GetUInt16(f);
                case DataBagValueType.Enum32: return GetUInt32(f);
                case DataBagValueType.Flags32: return GetUInt32(f);
                case DataBagValueType.Boolean: return GetBoolean(f);
                case DataBagValueType.Hash: return GetHash(f);
                case DataBagValueType.FnvHash: return GetFnvHash(f);
                case DataBagValueType.Char: return GetChar(f);
                case DataBagValueType.Array:
                    if (field.ArraySize != 0)
                    {
                        switch (field.ArrayType)
                        {
                            case DataBagValueType.Boolean: return GetEmbeddedArray<bool>(field.Name);
                            case DataBagValueType.UInt8: return GetEmbeddedArray<byte>(field.Name);
                            case DataBagValueType.UInt16: return GetEmbeddedArray<ushort>(field.Name);
                            case DataBagValueType.UInt32: return GetEmbeddedArray<uint>(field.Name);
                            case DataBagValueType.UInt64: return GetEmbeddedArray<ulong>(field.Name);
                            case DataBagValueType.Int8: return GetEmbeddedArray<sbyte>(field.Name);
                            case DataBagValueType.Int16: return GetEmbeddedArray<short>(field.Name);
                            case DataBagValueType.Int32: return GetEmbeddedArray<int>(field.Name);
                            case DataBagValueType.Int64: return GetEmbeddedArray<long>(field.Name);
                            case DataBagValueType.Enum8: return GetEmbeddedArray<byte>(field.Name);
                            case DataBagValueType.Enum16: return GetEmbeddedArray<ushort>(field.Name);
                            case DataBagValueType.Enum32: return GetEmbeddedArray<uint>(field.Name);
                            case DataBagValueType.Flags32: return GetEmbeddedArray<uint>(field.Name);
                            case DataBagValueType.Float: return GetEmbeddedArray<float>(field.Name);
                            case DataBagValueType.Float2: return GetEmbeddedArray<Vector2>(field.Name);
                            case DataBagValueType.Float3: return GetEmbeddedArray<Vector3>(field.Name);
                            case DataBagValueType.Float4: return GetEmbeddedArray<Vector4>(field.Name);
                            case DataBagValueType.Hash: return GetEmbeddedArray<JenkHash>(field.Name);
                            case DataBagValueType.FnvHash: return GetEmbeddedArray<FnvHash>(field.Name);
                            case DataBagValueType.Char: return Encoding.ASCII.GetString(GetEmbeddedArray<byte>(field.Name)).Replace("\0", "");
                            default:
                                var arr = GetObject(f);
                                if (arr != null) return arr;
                                break;
                        }
                    }
                    else
                    {
                        var arr = GetObject(f);
                        if (arr != null) return arr;
                    }
                    return null;
                default:
                    return GetObject(f);
            }
        }
        public T Get<T>(string f) where T : class
        {
            return Get<T>(JenkHash.GenHash(f));
        }
        public T Get<T>(JenkHash f) where T : class
        {
            return Get(f) as T;
        }
        public T GetStruct<T>(string f) where T : unmanaged
        {
            return GetStruct<T>(JenkHash.GenHash(f));
        }
        public T GetStruct<T>(JenkHash f) where T : unmanaged
        {
            var o = GetOffset(f); if (o < 0) return default(T);
            return BufferUtil.ReadStruct<T>(Data, o);
        }
        public float GetFloat(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadSingle(Data, o);
        }
        public Vector2 GetFloat2(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return Vector2.Zero;
            return BufferUtil.ReadVector2(Data, o);
        }
        public Vector3 GetFloat3(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return Vector3.Zero;
            return BufferUtil.ReadVector3(Data, o);
        }
        public Vector4 GetFloat4(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return Vector4.Zero;
            return BufferUtil.ReadVector4(Data, o);
        }
        public Matrix3x4 GetFloat3x4(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return new Matrix3x4();
            return BufferUtil.ReadMatrix3x4(Data, o);
        }
        public Matrix4x4 GetFloat4x4(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return new Matrix4x4();
            return BufferUtil.ReadMatrix4x4(Data, o);
        }
        public byte GetUInt8(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return Data[o];
        }
        public ushort GetUInt16(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadUshort(Data, o);
        }
        public uint GetUInt32(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadUint(Data, o);
        }
        public ulong GetUInt64(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadUlong(Data, o);
        }
        public sbyte GetInt8(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return (sbyte)Data[o];
        }
        public short GetInt16(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadShort(Data, o);
        }
        public int GetInt32(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadInt(Data, o);
        }
        public long GetInt64(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadLong(Data, o);
        }
        public double GetDouble(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadDouble(Data, o);
        }
        public bool GetBoolean(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return false;
            return Data[o] == 1;
        }
        public JenkHash GetHash(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadUint(Data, o);
        }
        public JenkHash GetHashKey(JenkHash f)
        {
            var str = GetString(f)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(str)) return GetHash(f);
            JenkIndex.Ensure(str, "DataBag");
            return new(str);
        }
        public FnvHash GetFnvHash(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return 0;
            return BufferUtil.ReadUlong(Data, o);
        }
        public char GetChar(JenkHash f)
        {
            var o = GetOffset(f); if (o < 0) return (char)0;
            return (char)Data[o];
        }
        public string GetString(JenkHash f)
        {
            if (Objects != null)
            {
                if (Objects.TryGetValue(f, out var obj))
                {
                    return obj as string;
                }
            }
            if (Class.FieldsLookup.TryGetValue(f, out var field))
            {
                switch (field.DataType)
                {
                    case DataBagValueType.Enum8: return FormatEnumValue(field, GetInt8(f), Class.Schema);
                    case DataBagValueType.Enum16: return FormatEnumValue(field, GetInt16(f), Class.Schema);
                    case DataBagValueType.Enum32: return FormatEnumValue(field, GetInt32(f), Class.Schema);
                    case DataBagValueType.Flags32: return FormatEnumValue(field, GetInt32(f), Class.Schema);
                }
            }
            return null;
        }
        public T[] GetArray<T>(JenkHash f)
        {
            if (Objects != null)
            {
                if (Objects.TryGetValue(f, out var obj))
                {
                    return obj as T[];
                }
            }
            return null;
        }
        public T[] GetEmbeddedArray<T>(JenkHash f) where T : unmanaged
        {
            if (Class.FieldsLookup.TryGetValue(f, out var field))
            {
                if (field.DataType == DataBagValueType.Array)
                {
                    if (field.ArraySize != 0)
                    {
                        return BufferUtil.ReadArray<T>(Data, Offset + field.Offset, (int)field.ArraySize);
                    }
                }
            }
            return null;
        }
        public object GetObject(JenkHash f)
        {
            if (Objects != null)
            {
                if (Objects.TryGetValue(f, out var obj))
                {
                    return obj;
                }
            }
            return null;
        }
        public DataBag2 GetBag(JenkHash f)
        {
            if (Objects != null)
            {
                if (Objects.TryGetValue(f, out var obj))
                {
                    return obj as DataBag2;
                }
            }
            return null;
        }
        public DataBag2[] GetBags(JenkHash f)
        {
            if (Objects != null)
            {
                if (Objects.TryGetValue(f, out var obj))
                {
                    return obj as DataBag2[];
                }
            }
            return null;
        }
        public T GetEnum<T>(JenkHash f) where T : struct
        {
            T result = default;
            var intval = 0;
            if (Class.FieldsLookup.TryGetValue(f, out var field))
            {
                switch (field.DataType)
                {
                    case DataBagValueType.Enum8: intval = GetInt8(f); break;
                    case DataBagValueType.Enum16: intval = GetInt16(f); break;
                    case DataBagValueType.Enum32: intval = GetInt32(f); break;
                    case DataBagValueType.Flags32: intval = GetInt32(f); break;
                    case DataBagValueType.String:
                        var strval = GetString(f);
                        if (!string.IsNullOrEmpty(strval))
                        {
                            if (!strval.Contains(",")) strval = strval.Replace(" ", ", ");
                            if (Enum.TryParse(strval, out result) == false)
                            { }
                        }
                        return result;
                    default:
                        break;
                }
            }
            try
            {
                result = (T)(object)intval;
            }
            catch //could have been an exception due to invalid values?
            { }
            return result;
        }

        public void Set(string f, object o)
        {
            Set(JenkHash.GenHash(f), o);
        }
        public void Set(JenkHash f, object o)
        {
            var field = Class.GetField(f);
            if (field == null) return;
            switch (field.DataType)
            {
                case DataBagValueType.Float: SetFloat(f, (float)o); break;
                case DataBagValueType.Float2: SetFloat2(f, (Vector2)o); break;
                case DataBagValueType.Float3: SetFloat3(f, (Vector3)o); break;
                case DataBagValueType.Float4: SetFloat4(f, (Vector4)o); break;
                case DataBagValueType.Float3x4: SetFloat3x4(f, (Matrix3x4)o); break;
                case DataBagValueType.Float4x4: SetFloat4x4(f, (Matrix4x4)o); break;
                case DataBagValueType.UInt8: SetUInt8(f, (byte)o); break;
                case DataBagValueType.UInt16: SetUInt16(f, (ushort)o); break;
                case DataBagValueType.UInt32: SetUInt32(f, (uint)o); break;
                case DataBagValueType.UInt64: SetUInt64(f, (ulong)o); break;
                case DataBagValueType.Int8: SetInt8(f, (sbyte)o); break;
                case DataBagValueType.Int16: SetInt16(f, (short)o); break;
                case DataBagValueType.Int32: SetInt32(f, (int)o); break;
                case DataBagValueType.Int64: SetInt64(f, (long)o); break;
                case DataBagValueType.Double: SetDouble(f, (double)o); break;
                case DataBagValueType.Enum8: SetUInt8(f, (byte)o); break;
                case DataBagValueType.Enum16: SetUInt16(f, (ushort)o); break;
                case DataBagValueType.Enum32: SetUInt32(f, (uint)o); break;
                case DataBagValueType.Flags32: SetUInt32(f, (uint)o); break;
                case DataBagValueType.Boolean: SetBoolean(f, (bool)o); break;
                case DataBagValueType.Hash: SetHash(f, (JenkHash)o); break;
                case DataBagValueType.FnvHash: SetFnvHash(f, (FnvHash)o); break;
                case DataBagValueType.Char: SetChar(f, (char)o); break;
                case DataBagValueType.Array:
                    if (field.ArraySize != 0)
                    {
                        switch (field.ArrayType)
                        {
                            case DataBagValueType.Boolean: SetEmbeddedArray(field.Name, o as bool[]); break;
                            case DataBagValueType.UInt8: SetEmbeddedArray(field.Name, o as byte[]); break;
                            case DataBagValueType.UInt16: SetEmbeddedArray(field.Name, o as ushort[]); break;
                            case DataBagValueType.UInt32: SetEmbeddedArray(field.Name, o as uint[]); break;
                            case DataBagValueType.UInt64: SetEmbeddedArray(field.Name, o as ulong[]); break;
                            case DataBagValueType.Int8: SetEmbeddedArray(field.Name, o as sbyte[]); break;
                            case DataBagValueType.Int16: SetEmbeddedArray(field.Name, o as short[]); break;
                            case DataBagValueType.Int32: SetEmbeddedArray(field.Name, o as int[]); break;
                            case DataBagValueType.Int64: SetEmbeddedArray(field.Name, o as long[]); break;
                            case DataBagValueType.Enum8: SetEmbeddedArray(field.Name, o as byte[]); break;
                            case DataBagValueType.Enum16: SetEmbeddedArray(field.Name, o as ushort[]); break;
                            case DataBagValueType.Enum32: SetEmbeddedArray(field.Name, o as uint[]); break;
                            case DataBagValueType.Flags32: SetEmbeddedArray(field.Name, o as uint[]); break;
                            case DataBagValueType.Float: SetEmbeddedArray(field.Name, o as float[]); break;
                            case DataBagValueType.Float2: SetEmbeddedArray(field.Name, o as Vector2[]); break;
                            case DataBagValueType.Float3: SetEmbeddedArray(field.Name, o as Vector3[]); break;
                            case DataBagValueType.Float4: SetEmbeddedArray(field.Name, o as Vector4[]); break;
                            case DataBagValueType.Hash: SetEmbeddedArray(field.Name, o as JenkHash[]); break;
                            case DataBagValueType.FnvHash: SetEmbeddedArray(field.Name, o as FnvHash[]); break;
                            case DataBagValueType.Char: SetEmbeddedArray(field.Name, Encoding.ASCII.GetBytes((o as string)+"\0")); break;
                            default:
                                SetObject(f, o);
                                break;
                        }
                    }
                    else
                    {
                        SetObject(f, o);
                    }
                    break;
                default:
                    SetObject(f, o);
                    break;
            }
        }
        public void SetStruct<T>(string f, T v) where T : unmanaged
        {
            SetStruct<T>(JenkHash.GenHash(f), ref v);
        }
        public void SetStruct<T>(JenkHash f, ref T v) where T : unmanaged
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteStruct<T>(Data, o, ref v);
        }
        public void SetFloat(JenkHash f, float v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteSingle(Data, o, v);
        }
        public void SetFloat2(JenkHash f, Vector2 v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteVector2(Data, o, ref v);
        }
        public void SetFloat3(JenkHash f, Vector3 v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteVector3(Data, o, ref v);
        }
        public void SetFloat4(JenkHash f, Vector4 v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteVector4(Data, o, ref v);
        }
        public void SetFloat3x4(JenkHash f, Matrix3x4 v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteMatrix3x4(Data, o, ref v);
        }
        public void SetFloat4x4(JenkHash f, Matrix4x4 v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteMatrix4x4(Data, o, ref v);
        }
        public void SetUInt8(JenkHash f, byte v)
        {
            var o = GetOffset(f); if (o < 0) return;
            Data[o] = v;
        }
        public void SetUInt16(JenkHash f, ushort v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteUshort(Data, o, v);
        }
        public void SetUInt32(JenkHash f, uint v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteUint(Data, o, v);
        }
        public void SetUInt64(JenkHash f, ulong v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteUlong(Data, o, v);
        }
        public void SetInt8(JenkHash f, sbyte v)
        {
            var o = GetOffset(f); if (o < 0) return;
            Data[o] = (byte)v;
        }
        public void SetInt16(JenkHash f, short v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteShort(Data, o, v);
        }
        public void SetInt32(JenkHash f, int v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteInt(Data, o, v);
        }
        public void SetInt64(JenkHash f, long v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteLong(Data, o, v);
        }
        public void SetDouble(JenkHash f, double v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteDouble(Data, o, v);
        }
        public void SetBoolean(JenkHash f, bool v)
        {
            var o = GetOffset(f); if (o < 0) return;
            Data[o] = v ? (byte)1 : (byte)0;
        }
        public void SetHash(JenkHash f, JenkHash v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteUint(Data, o, v);
        }
        public void SetFnvHash(JenkHash f, FnvHash v)
        {
            var o = GetOffset(f); if (o < 0) return;
            BufferUtil.WriteUlong(Data, o, v);
        }
        public void SetChar(JenkHash f, char v)
        {
            var o = GetOffset(f); if (o < 0) return;
            Data[o] = (byte)v;
        }
        public void SetString(JenkHash f, string v)
        {
            if (Objects == null) Objects = new Dictionary<uint, object>();
            Objects[f] = v;
        }
        public void SetArray<T>(JenkHash f, T[] v)
        {
            if (Objects == null) Objects = new Dictionary<uint, object>();
            Objects[f] = v;
        }
        public void SetEmbeddedArray<T>(JenkHash f, T[] v) where T : unmanaged
        {
            if (v == null) return;
            if (Class.FieldsLookup.TryGetValue(f, out var field))
            {
                if (field.DataType == DataBagValueType.Array)
                {
                    if ((field.ArraySize != 0) && (field.ArraySize >= v.Length))
                    {
                        BufferUtil.WriteArray(Data, Offset + field.Offset, v);
                    }
                    else
                    { }
                }
            }
        }
        public void SetObject(JenkHash f, object v)
        {
            if (Objects == null) Objects = new Dictionary<uint, object>();
            Objects[f] = v;
        }


        public string ToXml()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Xml.Header);
            var name = Class?.Name.ToString() ?? "MetaData";
            Xml.OpenTag(sb, 0, name);
            ToXml(sb, 1);
            Xml.CloseTag(sb, 0, name);
            var str = sb.ToString();
            return str;
        }
        public void ToXml(StringBuilder sb, int indent)
        {
            var fields = Class?.Fields;
            if (fields == null) return;
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                if (field.IsAttribute) continue; //don't write attributes as child nodes!
                var f = field.Name;
                var fs = f.ToString();
                switch (field.DataType)
                {
                    default:
                        Xml.ValueTag(sb, indent, fs, Get(f)?.ToString() ?? "");
                        break;
                    case DataBagValueType.Float: Xml.ValueTag(sb, indent, fs, FloatUtil.ToString(GetFloat(f))); break;
                    case DataBagValueType.Float2: Xml.SelfClosingTag(sb, indent, fs + " " + FloatUtil.GetVector2XmlString(GetFloat2(f))); break;
                    case DataBagValueType.Float3: Xml.SelfClosingTag(sb, indent, fs + " " + FloatUtil.GetVector3XmlString(GetFloat3(f))); break;
                    case DataBagValueType.Float4: Xml.SelfClosingTag(sb, indent, fs + " " + FloatUtil.GetVector4XmlString(GetFloat4(f))); break;
                    case DataBagValueType.Float3x4: Xml.WriteRawArray(sb, indent, fs, GetFloat3x4(f).ToArray(), FloatUtil.ToString, 4); break;
                    case DataBagValueType.Float4x4: Xml.WriteRawArray(sb, indent, fs, GetFloat4x4(f).ToArray(), FloatUtil.ToString, 4); break;
                    case DataBagValueType.UInt8: Xml.ValueTag(sb, indent, fs, GetUInt8(f).ToString()); break;
                    case DataBagValueType.UInt16: Xml.ValueTag(sb, indent, fs, GetUInt16(f).ToString()); break;
                    case DataBagValueType.UInt32: Xml.ValueTag(sb, indent, fs, GetUInt32(f).ToString()); break;
                    case DataBagValueType.UInt64: Xml.ValueTag(sb, indent, fs, Xml.FormatHexULong(GetUInt64(f))); break;
                    case DataBagValueType.Int8: Xml.ValueTag(sb, indent, fs, GetInt8(f).ToString()); break;
                    case DataBagValueType.Int16: Xml.ValueTag(sb, indent, fs, GetInt16(f).ToString()); break;
                    case DataBagValueType.Int32: Xml.ValueTag(sb, indent, fs, GetInt32(f).ToString()); break;
                    case DataBagValueType.Int64: Xml.ValueTag(sb, indent, fs, GetInt64(f).ToString()); break;
                    case DataBagValueType.Enum8: Xml.StringTag(sb, indent, fs, FormatEnumValue(field, GetInt8(f), Class.Schema)); break;
                    case DataBagValueType.Enum16: Xml.StringTag(sb, indent, fs, FormatEnumValue(field, GetInt16(f), Class.Schema)); break;
                    case DataBagValueType.Enum32: Xml.StringTag(sb, indent, fs, FormatEnumValue(field, GetInt32(f), Class.Schema)); break;
                    case DataBagValueType.Flags32: Xml.StringTag(sb, indent, fs, FormatEnumValue(field, GetUInt32(f), Class.Schema)); break;
                    case DataBagValueType.Double: Xml.ValueTag(sb, indent, fs, GetDouble(f).ToString(CultureInfo.InvariantCulture)); break;
                    case DataBagValueType.Boolean: Xml.ValueTag(sb, indent, fs, GetBoolean(f).ToString()); break;
                    case DataBagValueType.Hash: Xml.StringTag(sb, indent, fs, GetHash(f).ToString()); break;
                    case DataBagValueType.FnvHash: Xml.StringTag(sb, indent, fs, GetFnvHash(f).ToString()); break;
                    case DataBagValueType.Char: Xml.ValueTag(sb, indent, fs, GetChar(f).ToString()); break;
                    case DataBagValueType.String: Xml.StringTag(sb, indent, fs, Xml.Escape(GetString(f))); break;
                    
                    case DataBagValueType.Array:
                        if (field.ArraySize != 0)
                        {
                            switch (field.ArrayType)
                            {
                                case DataBagValueType.Float: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<float>(field.Name), FloatUtil.ToString); break;
                                case DataBagValueType.Float2: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<Vector2>(field.Name), Xml.FormatVector2, 1); break;
                                case DataBagValueType.Float3: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<Vector3>(field.Name), Xml.FormatVector3, 1); break;
                                case DataBagValueType.Float4: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<Vector4>(field.Name), Xml.FormatVector4, 1); break;
                                case DataBagValueType.UInt8: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<byte>(field.Name), null, 16); break;
                                case DataBagValueType.UInt16: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<ushort>(field.Name)); break;
                                case DataBagValueType.UInt32: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<uint>(field.Name)); break;
                                case DataBagValueType.UInt64: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<ulong>(field.Name), Xml.FormatHexULong, 1); break;
                                case DataBagValueType.Int8: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<sbyte>(field.Name), null, 16); break;
                                case DataBagValueType.Int16: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<short>(field.Name)); break;
                                case DataBagValueType.Int32: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<int>(field.Name)); break;
                                case DataBagValueType.Int64: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<long>(field.Name), null, 1); break;
                                case DataBagValueType.Enum8: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<byte>(field.Name), null, 16); break;
                                case DataBagValueType.Enum16: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<ushort>(field.Name)); break;
                                case DataBagValueType.Enum32: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<uint>(field.Name)); break;
                                case DataBagValueType.Flags32: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<uint>(field.Name)); break;
                                case DataBagValueType.Boolean: Xml.WriteRawArray(sb, indent, fs, GetEmbeddedArray<byte>(field.Name), null, 16); break;
                                case DataBagValueType.Hash: Xml.WriteHashItemArray(sb, indent, fs, GetEmbeddedArray<JenkHash>(field.Name)); break;
                                case DataBagValueType.Char: Xml.StringTag(sb, indent, fs, Encoding.ASCII.GetString(GetEmbeddedArray<byte>(field.Name)).Replace("\0", "")); break;
                                case DataBagValueType.Struct:
                                case DataBagValueType.Object:
                                    var arr = GetObject(f) as DataBag2[];
                                    if ((arr != null) && (arr.Length > 0))
                                    {
                                        bool usefn = (field.TypeName != 0);
                                        var atyp = usefn ? " itemType=\"" + field.TypeName.ToString() + "\"" : "";
                                        Xml.OpenTag(sb, indent, fs + atyp);
                                        for (int n = 0; n < arr.Length; n++)
                                        {
                                            var item = arr[n];
                                            if (item != null)
                                            {
                                                var styp = usefn ? "" : " type=\"" + (item.Class?.Name.ToString() ?? "") + "\"";
                                                Xml.OpenTag(sb, indent + 1, "Item" + styp);
                                                item.ToXml(sb, indent + 2);
                                                Xml.CloseTag(sb, indent + 1, "Item");
                                            }
                                            else Xml.SelfClosingTag(sb, indent + 1, "Item");
                                        }
                                        Xml.CloseTag(sb, indent, fs);
                                    }
                                    else Xml.SelfClosingTag(sb, indent, fs);
                                    break;
                                case DataBagValueType.Array:
                                    if (field.TypeName == (uint)DataBagValueType.Hash)
                                    {
                                        var arrarr = GetObject(f) as JenkHash[][];
                                        if ((arrarr != null) && (arrarr.Length > 0))
                                        {
                                            var atyp = " itemType=\"Hash\"";
                                            Xml.OpenTag(sb, indent, fs + atyp);
                                            for (int n = 0; n < arrarr.Length; n++)
                                            {
                                                var arr2 = arrarr[n];
                                                if ((arr2 != null) && (arr2.Length > 0))
                                                {
                                                    Xml.OpenTag(sb, indent + 1, "Item");
                                                    for (int m = 0; m < arr2.Length; m++)
                                                    {
                                                        var item = arr2[m];
                                                        Xml.StringTag(sb, indent + 2, "Item", item.ToString());
                                                    }
                                                    Xml.CloseTag(sb, indent + 1, "Item");
                                                }
                                                else Xml.SelfClosingTag(sb, indent + 1, "Item");
                                            }
                                            Xml.CloseTag(sb, indent, fs);
                                        }
                                        else Xml.SelfClosingTag(sb, indent, fs);
                                    }
                                    else //structure
                                    {
                                        var arrarr = GetObject(f) as DataBag2[][];
                                        if ((arrarr != null) && (arrarr.Length > 0))
                                        {
                                            bool usefn = (field.TypeName != 0);
                                            var atyp = usefn ? " itemType=\"" + field.TypeName.ToString() + "\"" : "";
                                            Xml.OpenTag(sb, indent, fs + atyp);
                                            for (int n = 0; n < arrarr.Length; n++)
                                            {
                                                var arr2 = arrarr[n];
                                                if ((arr2 != null) && (arr2.Length > 0))
                                                {
                                                    Xml.OpenTag(sb, indent + 1, "Item");
                                                    for (int m = 0; m < arr2.Length; m++)
                                                    {
                                                        var item = arr2[m];
                                                        if (item != null)
                                                        {
                                                            var styp = usefn ? "" : " type=\"" + (item.Class?.Name.ToString() ?? "") + "\"";
                                                            Xml.OpenTag(sb, indent + 2, "Item" + styp);
                                                            item.ToXml(sb, indent + 3);
                                                            Xml.CloseTag(sb, indent + 2, "Item");
                                                        }
                                                        else Xml.SelfClosingTag(sb, indent + 2, "Item");
                                                    }
                                                    Xml.CloseTag(sb, indent + 1, "Item");
                                                }
                                                else Xml.SelfClosingTag(sb, indent + 1, "Item");
                                            }
                                            Xml.CloseTag(sb, indent, fs);
                                        }
                                        else Xml.SelfClosingTag(sb, indent, fs);
                                    }
                                    break;
                                case DataBagValueType.String:
                                    var strarr = GetArray<string>(field.Name);
                                    if ((strarr?.Length ?? 0) != 0)
                                    {
                                        Xml.OpenTag(sb, indent, fs);
                                        foreach (var str in strarr)
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", str);
                                        }
                                        Xml.CloseTag(sb, indent, fs);
                                    }
                                    else
                                    {
                                        Xml.SelfClosingTag(sb, indent, fs);
                                    }
                                    break;
                                default: 
                                    Xml.SelfClosingTag(sb, indent, fs);
                                    break;
                            }
                        }
                        else
                        {
                            var arr = GetObject(f);
                            if (arr != null)
                            {
                                if ((arr is DataBag2[] tarr) && (tarr.Length > 0))
                                {
                                    bool usefn = (field.TypeName != 0);
                                    var atyp = usefn ? " itemType=\"" + field.TypeName.ToString() + "\"" : "";
                                    Xml.OpenTag(sb, indent, fs + atyp);
                                    for (int n = 0; n < tarr.Length; n++)
                                    {
                                        var item = tarr[n];
                                        if (item != null)
                                        {
                                            var clsname = item.Class?.Name.ToString() ?? "";
                                            var usecn = (usefn == false) && (!string.IsNullOrEmpty(clsname)) && (clsname != "Item");
                                            var styp = usecn ? " type=\"" + clsname + "\"" : "";
                                            var onlyattrs = false;
                                            var attrstr = "";
                                            if ((item.Class?.Fields?.Length ?? 0) > 0)
                                            {
                                                onlyattrs = true;
                                                foreach (var tfld in item.Class.Fields)
                                                {
                                                    if (tfld.Name == 0x3165B05D) continue;//"type"
                                                    if (tfld.IsAttribute == false)
                                                    {
                                                        onlyattrs = false;
                                                    }
                                                    else
                                                    {
                                                        string attrval = "";
                                                        var afn = tfld.Name;
                                                        switch (tfld.DataType)
                                                        {
                                                            case DataBagValueType.Float: attrval = FloatUtil.ToString(item.GetFloat(afn)); break;
                                                            case DataBagValueType.String: attrval = item.GetString(afn); break;
                                                            case DataBagValueType.UInt32: attrval = item.GetUInt32(afn).ToString(); break;
                                                            case DataBagValueType.Boolean: attrval = item.GetBoolean(afn).ToString(); break;
                                                            default: //TODO: other attribute formats
                                                                break;
                                                        }
                                                        attrstr += $" {afn}=\"{attrval}\"";
                                                    }
                                                }
                                            }
                                            if (onlyattrs)
                                            {
                                                Xml.SelfClosingTag(sb, indent + 1, "Item" + styp + attrstr);
                                            }
                                            else
                                            {
                                                Xml.OpenTag(sb, indent + 1, "Item" + styp + attrstr);
                                                item.ToXml(sb, indent + 2);
                                                Xml.CloseTag(sb, indent + 1, "Item");
                                            }
                                        }
                                        else Xml.SelfClosingTag(sb, indent + 1, "Item");
                                    }
                                    Xml.CloseTag(sb, indent, fs);
                                }
                                else if ((arr is JenkHash[] harr) && (harr.Length > 0)) Xml.WriteHashItemArray(sb, indent, fs, harr);
                                else if ((arr is string[] strarr) && (strarr.Length > 0)) Xml.WriteStringItemArray(sb, indent, fs, strarr);
                                else if ((arr is byte[] barr) && (barr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, barr, null, 16);
                                else if ((arr is ushort[] usarr) && (usarr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, usarr);
                                else if ((arr is uint[] uarr) && (uarr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, uarr);
                                else if ((arr is ulong[] ularr) && (ularr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, ularr, Xml.FormatHexULong, 1);
                                else if ((arr is float[] farr) && (farr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, farr, FloatUtil.ToString);
                                else if ((arr is Vector2[] v2arr) && (v2arr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, v2arr, Xml.FormatVector2, 1);
                                else if ((arr is Vector4[] v4arr) && (v4arr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, v4arr, Xml.FormatVector4, 1);
                                else if ((arr is bool[] blarr) && (blarr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, blarr);
                                else if ((arr is KeyValuePair<string, DataBag2>[] kvparr) && (kvparr.Length > 0))
                                {
                                    bool usefn = (field.TypeName != 0);
                                    var atyp = usefn ? " itemType=\"" + field.TypeName.ToString() + "\"" : "";
                                    Xml.OpenTag(sb, indent, fs + atyp);
                                    for (int n = 0; n < kvparr.Length; n++)
                                    {
                                        var kvp = kvparr[n];
                                        if (kvp.Value != null)
                                        {
                                            Xml.OpenTag(sb, indent + 1, "Item key=\"" + kvp.Key + "\"");
                                            kvp.Value.ToXml(sb, indent + 2);
                                            Xml.CloseTag(sb, indent + 1, "Item");
                                        }
                                        else
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", Xml.Escape(kvp.Key));
                                        }
                                    }
                                    Xml.CloseTag(sb, indent, fs);
                                }
                                else
                                {
                                    if ((arr is Array arrr) && (arrr.Length > 0))
                                    { }//TODO: handle object[] (array arrays)
                                    Xml.SelfClosingTag(sb, indent, fs);
                                }
                            }
                            else
                            {
                                Xml.SelfClosingTag(sb, indent, fs);
                                if (arr != null)
                                { }
                            }
                        }
                        break;
                    case DataBagValueType.Object:
                        var oobj = GetObject(f);
                        if (field.IsLink)
                        {
                            Xml.OneLineTag(sb, indent, fs, "[Link]");
                        }
                        else if ((oobj is byte[] obarr) && (obarr.Length > 0)) Xml.WriteRawArray(sb, indent, fs, obarr, Xml.FormatHexByte, 32);//slightly misleading, this is a raw data chunk
                        else if (oobj is DataBag2 obag)
                        {
                            var attrcount = 0;
                            var allattrs = false;
                            if (obag.Class?.Fields != null)
                            {
                                foreach (var ofld in obag.Class.Fields)
                                {
                                    if (ofld.IsAttribute) attrcount++;
                                    else break;
                                }
                                allattrs = (attrcount == obag.Class.Fields.Length);
                            }
                            var attrstr = "";
                            if (attrcount > 0)
                            {
                                var sb2 = new StringBuilder();
                                for (int a = 0; a < attrcount; a++)
                                {
                                    var attrfld = obag.Class.Fields[a];
                                    var attrval = "";
                                    var afn = attrfld.Name;
                                    if (afn == 0x3165B05D) continue;//"type" - don't output type attributes a second time..

                                    switch (attrfld.DataType)
                                    {
                                        case DataBagValueType.Float: attrval = FloatUtil.ToString(obag.GetFloat(afn)); break;
                                        case DataBagValueType.String: attrval = obag.GetString(afn); break;
                                        case DataBagValueType.UInt32: attrval = obag.GetUInt32(afn).ToString(); break;
                                        case DataBagValueType.Boolean: attrval = obag.GetBoolean(afn).ToString(); break;
                                        default: //TODO: other attribute formats
                                            break;
                                    }
                                    sb2.Append($" {afn}=\"{attrval}\"");
                                }
                                attrstr = sb2.ToString();
                            }

                            if (allattrs)
                            {
                                Xml.SelfClosingTag(sb, indent, fs + attrstr);
                            }
                            else
                            {
                                Xml.OpenTag(sb, indent, fs + attrstr + " type=\"" + (obag.Class?.Name.ToString() ?? "") + "\"");
                                obag.ToXml(sb, indent + 1);
                                Xml.CloseTag(sb, indent, fs);
                            }
                        }
                        else if (oobj is string ostr)
                        {
                            Xml.StringTag(sb, indent, fs, ostr);
                        }
                        else if (oobj is KeyValuePair<string, DataBag2> okvp)
                        {
                            if (okvp.Value != null)
                            {
                                Xml.OpenTag(sb, indent, fs + " key=\"" + okvp.Key + "\"");
                                okvp.Value.ToXml(sb, indent + 1);
                                Xml.CloseTag(sb, indent, fs);
                            }
                            else
                            {
                                Xml.StringTag(sb, indent, fs, Xml.Escape(okvp.Key));
                            }
                        }
                        else
                        {
                            if (oobj != null)
                            { }
                            Xml.SelfClosingTag(sb, indent, fs);
                        }
                        break;

                    case DataBagValueType.Struct:
                        var sobj = GetObject(f) as DataBag2;
                        if (sobj != null)
                        {
                            Xml.OpenTag(sb, indent, fs + " type=\"" + (sobj.Class?.Name.ToString() ?? "") + "\"");
                            sobj.ToXml(sb, indent + 1);
                            Xml.CloseTag(sb, indent, fs);
                        }
                        else
                        {
                            Xml.SelfClosingTag(sb, indent, fs);
                        }
                        break;

                    case DataBagValueType.Lookup:
                        var lobj = GetObject(f);
                        var larr = lobj as DataBag2[];
                        if (larr != null)
                        {
                            Xml.OpenTag(sb, indent, fs);
                            for (int n = 0; n < larr.Length; n++)
                            {
                                var kvp = larr[n];
                                if (kvp != null)
                                {
                                    GetKeyValuePair(kvp, Class.Schema, out var kstr, out var item);

                                    var skey = " key=\"" + kstr + "\"";
                                    if (item != null)
                                    {
                                        if (string.IsNullOrEmpty(kstr))
                                        { }
                                        if (item is DataBag2 ibag)
                                        {
                                            var styp = " type=\"" + (ibag.Class?.Name.ToString() ?? "") + "\"";
                                            if ((ibag.Class?.Fields?.Length ?? 0) > 0)
                                            {
                                                Xml.OpenTag(sb, indent + 1, "Item" + styp + skey);
                                                ibag.ToXml(sb, indent + 2);
                                                Xml.CloseTag(sb, indent + 1, "Item");
                                            }
                                            else
                                            {
                                                Xml.SelfClosingTag(sb, indent + 1, "Item" + styp + skey);
                                            }
                                        }
                                        else if (item is DataBag2[] iarr)
                                        {
                                            var styp = " type=\"Array\" itemType=\"" + (field.TypeName.ToString() ?? "") + "\"";
                                            Xml.OpenTag(sb, indent + 1, "Item" + skey + styp);
                                            foreach (var aitem in iarr)
                                            {
                                                if ((aitem?.Class?.Fields?.Length ?? 0) > 0)
                                                {
                                                    Xml.OpenTag(sb, indent + 2, "Item");
                                                    aitem.ToXml(sb, indent + 3);
                                                    Xml.CloseTag(sb, indent + 2, "Item");
                                                }
                                                else
                                                {
                                                    Xml.SelfClosingTag(sb, indent + 2, "Item");
                                                }
                                            }
                                            Xml.CloseTag(sb, indent + 1, "Item");
                                        }
                                        else if (item is ulong[] ularr)
                                        {
                                            Xml.WriteRawArray(sb, indent + 1, "Item", ularr, Xml.FormatHexULong, 1, " type=\"ULongs\"" + skey);
                                        }
                                        else if (item is string sval)
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", sval, " type=\"String\"" + skey);
                                        }
                                        else if (item is int ival)
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", ival.ToString(), " type=\"Int\"" + skey);
                                        }
                                        else if (item is uint uval)
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", uval.ToString(), " type=\"Uint\"" + skey);
                                        }
                                        else if (item is float fval)
                                        {
                                            Xml.StringTag(sb, indent + 1, "Item", FloatUtil.ToString(fval), " type=\"Float\"" + skey);
                                        }
                                        else if (item is Vector4 vval)
                                        {
                                            Xml.SelfClosingTag(sb, indent + 1, "Item type=\"Float4\"" + skey + " " + FloatUtil.GetVector4XmlString(vval));
                                        }
                                        else
                                        { }
                                    }
                                    else
                                    {
                                        //if ((kvp.Class?.Fields?.Length ?? 0) > 1)
                                        //{
                                        //    Xml.OpenTag(sb, indent + 1, "Item" + skey);
                                        //    kvp.ToXml(sb, indent + 2);
                                        //    Xml.CloseTag(sb, indent + 1, "Item");
                                        //}
                                        //else
                                        {
                                            Xml.SelfClosingTag(sb, indent + 1, "Item" + skey);
                                        }
                                    }
                                }
                                else Xml.SelfClosingTag(sb, indent + 1, "Item");
                            }
                            Xml.CloseTag(sb, indent, fs);

                        }
                        else
                        {
                            if (lobj != null)
                            { }
                            Xml.SelfClosingTag(sb, indent, fs);
                        }
                        break;

                }
            }
        }


        private static string FormatEnumValue(DataSchemaField f, long v, DataSchema schema)
        {
            var e = schema?.GetEnum(f.TypeName);
            if (e?.Values != null)
            {
                if (f.DataType == DataBagValueType.Flags32)
                {
                    var sb = new StringBuilder();
                    foreach (var ev in e.Values)
                    {
                        var t = (int)ev.Value;
                        var m = 1 << t;
                        if ((v & m) > 0)
                        {
                            if (sb.Length > 0) sb.Append(", ");
                            sb.Append(ev.Name.ToString());
                        }
                    }
                    return sb.ToString();
                }
                else
                {
                    foreach (var ev in e.Values)
                    {
                        if (ev.Value == v)
                        {
                            return ev.Name.ToString();
                        }
                    }
                    var iv = (uint)v;
                    foreach (var ev in e.Values)
                    {
                        if (ev.Value == iv)
                        {
                            return ev.Name.ToString();
                        }
                    }
                    return v.ToString();
                }
            }
            if (v == 0) return "";
            return "0x" + v.ToString("X").PadLeft(8, '0');
        }
        private static long ParseEnumValue(DataSchemaField f, string s, DataSchema schema)
        {
            long v = 0;
            var e = schema?.GetEnum(f.TypeName);
            if (e?.Values != null)
            {
                if (f.DataType == DataBagValueType.Flags32)
                {
                    var strs = s.Split(',');
                    foreach (var str in strs)
                    {
                        var tstr = str.Trim();
                        if (string.IsNullOrEmpty(tstr)) continue;
                        var hash = new JenkHash(tstr);
                        var found = false;
                        foreach (var ev in e.Values)
                        {
                            if (ev.Name == hash)
                            {
                                v |= (1L << (int)ev.Value);
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        { }
                    }
                }
                else
                {
                    var hash = new JenkHash(s);
                    var found = false;
                    foreach (var ev in e.Values)
                    {
                        if (ev.Name == hash)
                        {
                            v = ev.Value;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    { 
                        long.TryParse(s, out v);
                    }
                }
            }
            else
            {
                long.TryParse(s, out v);
            }
            return v;
        }

        private static void GetKeyValuePair(DataBag2 kvp, DataSchema schema, out string key, out object item)
        {
            var cls = kvp.Class;
            var ihash = (JenkHash)0x63FA3F2;//"Item"
            var khash = (JenkHash)0x6098A50E;//"Key"
            var kfld = cls?.GetField(khash);
            if (kfld == null)
            {
                khash = (JenkHash)0xE9806307;//"key"
                kfld = cls?.GetField(khash);
            }
            var ifld = cls?.GetField(ihash);
            if (ifld == null)
            {
                ihash = (JenkHash)0xD3B360C4;//"item"
                ifld = cls?.GetField(ihash);
            }

            if (kfld != null)
            {
                switch (kfld.DataType)
                {
                    case DataBagValueType.Hash: key = kvp.GetHash(khash).ToString(); break;
                    case DataBagValueType.String: key = kvp.GetString(khash); break;
                    case DataBagValueType.Int16: key = kvp.GetInt16(khash).ToString(); break;
                    case DataBagValueType.UInt32: key = kvp.GetUInt32(khash).ToString(); break;
                    case DataBagValueType.Enum32: key = kvp.GetUInt32(khash).ToString(); break;
                    //case DataBagValueType.Enum32: key = FormatEnumValue(kfld, kvp.GetInt32(khash), schema); break;
                    default:
                        key = "";
                        break;
                }
            }
            else
            {
                key = "";
            }
            if (ifld != null)
            {
                switch (ifld.DataType)
                {
                    case DataBagValueType.Hash: item = kvp.GetHash(ihash).ToString(); break;
                    case DataBagValueType.Object: item = kvp.GetObject(ihash); break;
                    case DataBagValueType.Struct: item = kvp.GetObject(ihash); break;
                    case DataBagValueType.UInt32: item = kvp.GetUInt32(ihash); break;
                    case DataBagValueType.Enum32: item = kvp.GetUInt32(ihash); break;
                    case DataBagValueType.Flags32: item = kvp.GetUInt32(ihash); break;
                    case DataBagValueType.Float: item = kvp.GetFloat(ihash); break;
                    case DataBagValueType.Float4: item = kvp.GetFloat4(ihash); break;
                    case DataBagValueType.String: item = kvp.GetString(ihash); break;
                    case DataBagValueType.Array: item = kvp.GetObject(ihash); break;
                    default:
                        item = kvp.GetObject(ihash);
                        break;
                }
            }
            else
            {
                item = null;
            }

        }
        private static void MakeKeyValuePair(string key, object item, DataSchemaField fld, DataSchema schema, out DataBag2 kvp)
        {
            var cls = new DataSchemaClass();
            var kfld = new DataSchemaField() { Name = 0x6098A50E, DataType = DataBagValueType.Hash }; //"Key"
            var ifld = new DataSchemaField() { Name = 0x063FA3F2, DataType = DataBagValueType.Object }; //"Item"

            switch (fld.ArrayType)
            {
                case DataBagValueType.Hash: kfld.DataType = DataBagValueType.Hash; break;
                case DataBagValueType.String: kfld.DataType = DataBagValueType.String; break;
                case DataBagValueType.Int16: kfld.DataType = DataBagValueType.Int16; break;
                case DataBagValueType.UInt32: kfld.DataType = DataBagValueType.UInt32; break;
                case DataBagValueType.Enum32: kfld.DataType = DataBagValueType.Enum32; break;
                default:
                    break;
            }

            var clssize = 16u;
            if (item is string)
            { ifld.DataType = DataBagValueType.String; }
            else if (item is int)
            { ifld.DataType = DataBagValueType.Int32; }
            else if (item is uint)
            { ifld.DataType = DataBagValueType.UInt32; }
            else if (item is float)
            { ifld.DataType = DataBagValueType.Float; }
            else if (item is Vector4)
            { ifld.DataType = DataBagValueType.Float4; clssize = 32; }
            else if (item is ulong[])
            { ifld.DataType = DataBagValueType.Array; ifld.ArrayType = DataBagValueType.UInt64; }
            else if (item is DataBag2[])
            { ifld.DataType = DataBagValueType.Array; ifld.ArrayType = DataBagValueType.Struct; }
            else if (item is DataBag2 ibag)
            { clssize = 8 + (ibag.Class?.DataSize ?? 8); }
            else if (item != null)
            { }
            else
            { }


            cls.Name = 0x63062CEA;//"KeyValuePair"
            cls.DataSize = clssize;
            cls.Fields = new[] { kfld, ifld };
            cls.BuildFieldsLookup(null);
            kfld.Offset = 0;
            ifld.Offset = 8;
            ifld.TypeName = fld.TypeName;
            if (fld.TypeName != 0)
            {
            }

            var bag = new DataBag2(cls);

            if (item is int intitem)
            { bag.SetInt32(ifld.Name, intitem); }
            else if (item is uint uintitem)
            { bag.SetUInt32(ifld.Name, uintitem); }
            else if (item is float floatitem)
            { bag.SetFloat(ifld.Name, floatitem); }
            else if (item is Vector4 vecitem)
            { bag.SetFloat4(ifld.Name, vecitem); }
            else
            { bag.SetObject(ifld.Name, item); }
            

            switch (fld.ArrayType)
            {
                case DataBagValueType.Hash: bag.SetHash(kfld.Name, new JenkHash(key)); break;
                case DataBagValueType.String: bag.SetString(kfld.Name, key); break;
                case DataBagValueType.Int16: { short.TryParse(key, out var sval); bag.SetInt16(kfld.Name, sval); } break;
                case DataBagValueType.UInt32: { uint.TryParse(key, out var sval); bag.SetUInt32(kfld.Name, sval); } break;
                case DataBagValueType.Enum32: { uint.TryParse(key, out var sval); bag.SetUInt32(kfld.Name, sval); } break;
                //case DataBagValueType.Enum32: bag.SetInt32(kfld.Name, (int)ParseEnumValue(kfld, key, schema)); break;
            }

            kvp = bag;

        }

        public static DataBag2 FromXml(string xml, DataSchema schema = null)
        {
            var doc = Xml.TryLoadXmlDocument(xml);
            if (doc == null) return null;

            var ft = GetFieldType(doc.DocumentElement);
            if (ft == DataBagValueType.Array)
            {
                //build a wrapper object if the root element is an array
                var name = doc.DocumentElement.Name;
                JenkIndex.Ensure(name, "XML");
                var cls = new DataSchemaClass();
                cls.Name = JenkHash.GenHash(name);
                var fld = new DataSchemaField();
                fld.Name = cls.Name;
                fld.DataType = ft;
                fld.ArrayType = DataBagValueType.Object;
                cls.Fields = new[] { fld };
                cls.BuildFieldsLookup(null);
                var bag = new DataBag2(cls);
                var list = new List<DataBag2>();
                foreach (var itemnode in doc.DocumentElement.ChildNodes)
                {
                    if (itemnode is XmlElement itemel)
                    {
                        var ibag = FromXml(itemel, schema);
                        list.Add(ibag);
                    }
                }
                bag.Set(fld.Name, list.ToArray());
                return bag;
            }

            return FromXml(doc.DocumentElement, schema);
        }
        public static DataBag2 FromXml(XmlNode node, DataSchema schema = null, string type = "")
        {
            DataSchemaClass cls = null;
            if (schema != null)
            {
                cls = schema.GetClass(string.IsNullOrEmpty(type) ? node.Name : type);
                if (cls == null)
                {
                    if (node.HasChildNodes == false)
                    {
                        return null;//nothing here anyway
                    }
                    return null;
                    //throw new Exception($"Class \"{node.Name}\" not found in schema!");
                }
            }
            else
            {
                cls = CreateSchemaClass(node, type);
            }

            if (cls == null) return null;

            var bag = new DataBag2(cls);

            if (cls.FieldsLookup == null) return bag;


            //read node's children into bag's fields


            var fielddict = new Dictionary<JenkHash, DataSchemaField>();

            foreach (XmlAttribute attr in node.Attributes)
            {
                var fld = cls.GetField(JenkHash.GenHash(attr.Name));
                if (fld != null)
                {
                    if (fld.DataType != DataBagValueType.String)
                    { continue; }
                    bag.SetString(fld.Name, attr.Value);
                }
                else
                { }
            }
            foreach (XmlNode cnode in node.ChildNodes)
            {
                if (cnode is XmlElement elem)
                {
                    var fn = JenkHash.GenHash(elem.Name);
                    var ncnt = 1;
                    var iname = elem.Name;
                    while (fielddict.ContainsKey(fn)) //XML might have duplicate fields.. let's try get rid of them..
                    {
                        fn = JenkHash.GenHash(iname + ncnt.ToString());
                        ncnt++;
                    }

                    var fld = cls.GetField(fn);
                    if (fld == null)
                    { continue; }//field not found in schema - ignore...

                    fielddict[fn] = fld;


                    switch (fld.DataType)
                    {
                        case DataBagValueType.Float: bag.SetFloat(fn, Xml.GetFloatAttribute(elem)); break;
                        case DataBagValueType.Float2: bag.SetFloat2(fn, Xml.GetVector2Attributes(elem)); break;
                        case DataBagValueType.Float3: bag.SetFloat3(fn, Xml.GetVector3Attributes(elem)); break;
                        case DataBagValueType.Float4: bag.SetFloat4(fn, Xml.GetVector4Attributes(elem)); break;
                        case DataBagValueType.Float3x4: bag.SetFloat3x4(fn, new Matrix3x4(Xml.GetRawFloatArray(elem))); break;
                        case DataBagValueType.Float4x4: bag.SetFloat4x4(fn, Matrix4x4Ext.FromArray(Xml.GetRawFloatArray(elem))); break;
                        case DataBagValueType.Int8: bag.SetInt8(fn, (sbyte)Xml.GetIntAttribute(elem)); break;
                        case DataBagValueType.Int16: bag.SetInt16(fn, (short)Xml.GetIntAttribute(elem)); break;
                        case DataBagValueType.Int32: bag.SetInt32(fn, Xml.GetIntAttribute(elem)); break;
                        case DataBagValueType.Int64: bag.SetInt64(fn, Xml.GetLongAttribute(elem)); break;
                        case DataBagValueType.UInt8: bag.SetUInt8(fn, (byte)Xml.GetUIntAttribute(elem)); break;
                        case DataBagValueType.UInt16: bag.SetUInt16(fn, (ushort)Xml.GetUIntAttribute(elem)); break;
                        case DataBagValueType.UInt32: bag.SetUInt32(fn, Xml.GetUIntAttribute(elem)); break;
                        case DataBagValueType.UInt64: bag.SetUInt64(fn, Xml.GetULongAttribute(elem)); break;
                        case DataBagValueType.Enum8: bag.SetUInt8(fn, (byte)ParseEnumValue(fld, elem.InnerText, schema)); break;
                        case DataBagValueType.Enum16: bag.SetUInt16(fn, (ushort)ParseEnumValue(fld, elem.InnerText, schema)); break;
                        case DataBagValueType.Enum32: bag.SetUInt32(fn, (uint)ParseEnumValue(fld, elem.InnerText, schema)); break;
                        case DataBagValueType.Flags32: bag.SetUInt32(fn, (uint)ParseEnumValue(fld, elem.InnerText, schema)); break;
                        case DataBagValueType.Double: bag.SetDouble(fn, Xml.GetDoubleAttribute(elem)); break;
                        case DataBagValueType.Boolean: bag.SetBoolean(fn, Xml.GetBoolAttribute(elem)); break;
                        case DataBagValueType.Hash: bag.SetHash(fn, JenkHash.GenHash(elem.InnerText)); JenkIndex.Ensure(elem.InnerText, "XML"); break;
                        case DataBagValueType.FnvHash: bag.SetFnvHash(fn, FnvHash.GenHash(elem.InnerText)); break;
                        case DataBagValueType.Char: bag.SetChar(fn, Xml.GetCharAttribute(elem)); break;
                        case DataBagValueType.String: bag.SetString(fn, elem.InnerText); break;
                        case DataBagValueType.Array:
                            if ((fld.ArrayType == DataBagValueType.Object) || (fld.ArrayType == DataBagValueType.Struct))
                            {
                                var itype = Xml.GetStringAttribute(elem, "itemType");
                                if (string.IsNullOrEmpty(itype) && (fld.TypeName != 0)) itype = fld.TypeName.ToString();
                                var inodes = elem.SelectNodes("Item");
                                if (inodes.Count == 0) inodes = elem.SelectNodes("item");
                                var objlist = new List<DataBag2>();
                                foreach (XmlNode inode in inodes)
                                {
                                    if (inode is XmlElement ielem)
                                    {
                                        var itype2 = Xml.GetStringAttribute(ielem, "type");
                                        var ibag = FromXml(ielem, schema, itype2 ?? itype);
                                        if (ibag != null)
                                        {
                                            objlist.Add(ibag);
                                        }
                                        else
                                        { }
                                    }
                                    else
                                    { }
                                }
                                var objarr = (objlist.Count > 0) ? objlist.ToArray() : null;
                                bag.SetObject(fn, objarr);
                            }
                            else if (fld.ArraySize > 0)
                            {
                                switch (fld.ArrayType)
                                {
                                    case DataBagValueType.Float: bag.SetEmbeddedArray(fn, Xml.GetRawFloatArray(elem)); break;
                                    case DataBagValueType.Float2: bag.SetEmbeddedArray(fn, Xml.GetRawVector2Array(elem)); break;
                                    case DataBagValueType.Float3: bag.SetEmbeddedArray(fn, Xml.GetRawVector3Array(elem)); break;
                                    case DataBagValueType.Float4: bag.SetEmbeddedArray(fn, Xml.GetRawVector4Array(elem)); break;
                                    case DataBagValueType.UInt8: bag.SetEmbeddedArray(fn, Xml.GetRawByteArray(elem, 10)); break;
                                    case DataBagValueType.UInt16: bag.SetEmbeddedArray(fn, Xml.GetRawUshortArray(elem)); break;
                                    case DataBagValueType.UInt32: bag.SetEmbeddedArray(fn, Xml.GetRawUintArray(elem)); break;
                                    case DataBagValueType.UInt64: bag.SetEmbeddedArray(fn, Xml.GetRawUlongArray(elem)); break;
                                    case DataBagValueType.Int8: bag.SetEmbeddedArray(fn, Xml.GetRawSByteArray(elem)); break;
                                    case DataBagValueType.Int16: bag.SetEmbeddedArray(fn, Xml.GetRawShortArray(elem)); break;
                                    case DataBagValueType.Int32: bag.SetEmbeddedArray(fn, Xml.GetRawIntArray(elem)); break;
                                    case DataBagValueType.Int64: bag.SetEmbeddedArray(fn, Xml.GetRawLongArray(elem));  break;
                                    case DataBagValueType.Enum8: bag.SetEmbeddedArray(fn, Xml.GetRawByteArray(elem, 10)); break;
                                    case DataBagValueType.Enum16: bag.SetEmbeddedArray(fn, Xml.GetRawUshortArray(elem)); break;
                                    case DataBagValueType.Enum32: bag.SetEmbeddedArray(fn, Xml.GetRawUintArray(elem)); break;
                                    case DataBagValueType.Flags32: bag.SetEmbeddedArray(fn, Xml.GetRawUintArray(elem)); break;
                                    case DataBagValueType.Boolean: bag.SetEmbeddedArray(fn, Xml.GetRawByteArray(elem, 10));  break;
                                    case DataBagValueType.Hash: bag.SetEmbeddedArray(fn, Xml.GetHashItemArray(elem)); break;
                                    case DataBagValueType.Char: bag.SetEmbeddedArray(fn, Encoding.ASCII.GetBytes(elem.InnerText)); break;
                                    case DataBagValueType.Array:
                                        if (fld.TypeName == (uint)DataBagValueType.Hash)
                                        {
                                            var inodes = elem.SelectNodes("Item");
                                            if (inodes.Count == 0) inodes = elem.SelectNodes("item");
                                            var objlist = new List<JenkHash[]>();
                                            foreach (XmlNode inode in inodes)
                                            {
                                                var alist = new List<JenkHash>();
                                                var anodes = inode.SelectNodes("Item");
                                                foreach (XmlNode anode in anodes)
                                                {
                                                    if (anode is XmlElement aelem)
                                                    {
                                                        alist.Add(new JenkHash(aelem.InnerText));
                                                    }
                                                    else
                                                    { }
                                                }
                                                objlist.Add((alist.Count > 0) ? alist.ToArray() : null);
                                            }
                                            var objarr = (objlist.Count > 0) ? objlist.ToArray() : null;
                                            bag.SetObject(fn, objarr);
                                        }
                                        else //structure
                                        {
                                            var itype = Xml.GetStringAttribute(elem, "itemType");
                                            if (string.IsNullOrEmpty(itype) && (fld.TypeName != 0)) itype = fld.TypeName.ToString();
                                            var inodes = elem.SelectNodes("Item");
                                            if (inodes.Count == 0) inodes = elem.SelectNodes("item");
                                            var objlist = new List<DataBag2[]>();
                                            foreach (XmlNode inode in inodes)
                                            {
                                                var alist = new List<DataBag2>();
                                                var anodes = inode.SelectNodes("Item");
                                                foreach (XmlNode anode in anodes)
                                                {
                                                    if (anode is XmlElement aelem)
                                                    {
                                                        var atype2 = Xml.GetStringAttribute(aelem, "type");
                                                        var abag = FromXml(aelem, schema, atype2 ?? itype);
                                                        if (abag != null)
                                                        {
                                                            alist.Add(abag);
                                                        }
                                                        else
                                                        { }
                                                    }
                                                    else
                                                    { }
                                                }
                                                objlist.Add((alist.Count > 0) ? alist.ToArray() : null);
                                            }
                                            var objarr = (objlist.Count > 0) ? objlist.ToArray() : null;
                                            bag.SetObject(fn, objarr);
                                        }
                                        break;
                                    case DataBagValueType.String:
                                        {
                                            var inodes = elem.SelectNodes("Item");
                                            if (inodes.Count == 0) inodes = elem.SelectNodes("item");
                                            var strlist = new List<string>();
                                            foreach (XmlNode inode in inodes)
                                            {
                                                strlist.Add(inode.InnerText);
                                            }
                                            var strarr = (strlist.Count > 0) ? strlist.ToArray() : null;
                                            bag.SetObject(fn, strarr);
                                        }
                                        break;
                                    default:
                                        break;
                                }
                            }
                            else
                            {
                                switch (fld.ArrayType)
                                {
                                    case DataBagValueType.Hash: bag.SetObject(fn, Xml.GetHashItemArray(elem)); break;
                                    case DataBagValueType.String: bag.SetObject(fn, Xml.GetStringItemArray(elem)); break;
                                    case DataBagValueType.UInt8: bag.SetObject(fn, Xml.GetRawByteArray(elem, 10)); break;
                                    case DataBagValueType.UInt16: bag.SetObject(fn, Xml.GetRawUshortArray(elem)); break;
                                    case DataBagValueType.UInt32: bag.SetObject(fn, Xml.GetRawUintArray(elem)); break;
                                    case DataBagValueType.UInt64: bag.SetObject(fn, Xml.GetRawUlongArray(elem)); break;
                                    case DataBagValueType.Int8: bag.SetObject(fn, Xml.GetRawSByteArray(elem, 10)); break;
                                    case DataBagValueType.Int16: bag.SetObject(fn, Xml.GetRawShortArray(elem)); break;
                                    case DataBagValueType.Int32: bag.SetObject(fn, Xml.GetRawIntArray(elem)); break;
                                    case DataBagValueType.Int64: bag.SetObject(fn, Xml.GetRawLongArray(elem)); break;
                                    case DataBagValueType.Float: bag.SetObject(fn, Xml.GetRawFloatArray(elem)); break;
                                    case DataBagValueType.Float2: bag.SetObject(fn, Xml.GetRawVector2Array(elem)); break;
                                    case DataBagValueType.Float3: bag.SetObject(fn, Xml.GetRawVector4Array(elem)); break;//actually a float4 array: TODO: FIX THIS!
                                    case DataBagValueType.Float4: bag.SetObject(fn, Xml.GetRawVector4Array(elem)); break;
                                    case DataBagValueType.Boolean: bag.SetObject(fn, Xml.GetRawBoolArray(elem)); break;
                                    case DataBagValueType.Enum32: bag.SetObject(fn, Xml.GetRawUintArray(elem)); break;
                                    default:
                                        break;
                                }
                            }
                            break;
                        case DataBagValueType.Lookup:
                            {
                                var itype = Xml.GetStringAttribute(elem, "itemType");
                                if (string.IsNullOrEmpty(itype) && (fld.TypeName != 0)) itype = fld.TypeName.ToString();
                                var inodes = elem.SelectNodes("Item");
                                if (inodes.Count == 0) inodes = elem.SelectNodes("item");
                                var objlist = new List<DataBag2>();
                                foreach (XmlNode inode in inodes)
                                {
                                    if (inode is XmlElement ielem)
                                    {
                                        var ikey = Xml.GetStringAttribute(ielem, "key");
                                        var itype2 = Xml.GetStringAttribute(ielem, "type");
                                        object iobj = null;
                                        if (itype2 == "String")
                                        {
                                            iobj = ielem.InnerText;
                                        }
                                        else if (itype2 == "Int")
                                        {
                                            int.TryParse(ielem.InnerText, out var ival);
                                            iobj = ival;
                                        }
                                        else if (itype2 == "Uint")
                                        {
                                            uint.TryParse(ielem.InnerText, out var uval);
                                            iobj = uval;
                                        }
                                        else if (itype2 == "Float")
                                        {
                                            FloatUtil.TryParse(ielem.InnerText, out var fval);
                                            iobj = fval;
                                        }
                                        else if (itype2 == "Float4")
                                        {
                                            iobj = Xml.GetVector4Attributes(ielem);
                                        }
                                        else if (itype2 == "ULongs")
                                        {
                                            iobj = Xml.GetRawUlongArray(ielem);
                                        }
                                        else if (itype2 == "Array")
                                        {
                                            var itype3 = Xml.GetStringAttribute(ielem, "itemType");
                                            var anodes = ielem.SelectNodes("Item");
                                            var arr = new List<DataBag2>();
                                            foreach (XmlNode anode in anodes)
                                            {
                                                var aobj = FromXml(anode, schema, itype3);
                                                arr.Add(aobj);
                                            }
                                            iobj = arr.ToArray();
                                        }
                                        else
                                        {
                                            iobj = FromXml(ielem, schema, itype2 ?? itype);
                                        }

                                        MakeKeyValuePair(ikey, iobj, fld, schema, out var kvp);
                                        objlist.Add(kvp);
                                    }
                                    else
                                    { }
                                }
                                bag.SetObject(fn, (objlist.Count > 0) ? objlist.ToArray() : null);
                            }
                            break;
                        case DataBagValueType.Object:
                            var otype = Xml.GetStringAttribute(elem, "type");
                            if (string.IsNullOrEmpty(otype) && (fld.TypeName != 0)) otype = fld.TypeName.ToString();
                            if (fld.TypeName.Hash == 2)
                            {
                                var oarr = Xml.GetRawByteArray(elem);
                                bag.SetObject(fn, oarr);
                            }
                            else
                            {
                                var obag = FromXml(elem, schema, otype);
                                bag.SetObject(fn, obag);
                            }
                            break;
                        case DataBagValueType.Struct:
                            var stype = Xml.GetStringAttribute(elem, "type");
                            if (string.IsNullOrEmpty(stype) && (fld.TypeName != 0)) stype = fld.TypeName.ToString();
                            var sbag = FromXml(elem, schema, stype);
                            bag.SetObject(fn, sbag);
                            break;
                        default:
                            break;
                    }
                }
                else if (cnode is XmlText text)
                {
                    bag.SetString(0, text.Value);
                }
                else if (cnode is XmlComment comm)
                { }
                else
                { }
            }


            return bag;
        }
        private static DataSchemaClass CreateSchemaClass(XmlNode node, string name = "")
        {
            if (string.IsNullOrEmpty(name)) name = node.Name;
            JenkIndex.Ensure(name, "XML");
            var cls = new DataSchemaClass();
            cls.Name = JenkHash.GenHash(name);

            var allfields = new List<DataSchemaField>();
            var fielddict = new Dictionary<JenkHash, DataSchemaField>();

            uint slen = 0;
            foreach (XmlAttribute attr in node.Attributes)
            {
                JenkIndex.Ensure(attr.Name, "XML");
                var fld = new DataSchemaField();
                fld.Name = JenkHash.GenHash(attr.Name);
                fld.DataType = DataBagValueType.String;
                fld.IsAttribute = true;
                allfields.Add(fld);
            }
            foreach (XmlNode cnode in node.ChildNodes)
            {
                if (cnode is XmlElement elem)
                {
                    var et = GetFieldType(elem);
                    var fl = DataBagValueTypes.GetLength(et);

                    JenkIndex.Ensure(elem.Name, "XML");
                    var fld = new DataSchemaField();
                    fld.Name = JenkHash.GenHash(elem.Name);
                    fld.DataType = et;
                    fld.IsAttribute = false;
                    fld.Offset = ((fl == 0) && (et != DataBagValueType.Struct)) ? -1 : (int)slen;
                    allfields.Add(fld);
                    slen += fl;

                    var ncnt = 1;
                    var iname = elem.Name;
                    var newname = iname;
                    while (fielddict.ContainsKey(fld.Name)) //XML might have duplicate fields.. let's try get rid of them..
                    {
                        newname = iname + ncnt.ToString();
                        JenkIndex.Ensure(newname, "XML");
                        fld.Name = JenkHash.GenHash(newname);
                        ncnt++;
                    }
                    fielddict[fld.Name] = fld;

                    if (et == DataBagValueType.Array)
                    {
                        //try to find out array's type...
                        fld.ArrayType = DataBagValueType.Object;

                        var item0 = cnode.SelectSingleNode("Item") ?? cnode.SelectSingleNode("item");
                        if (item0 != null)
                        {
                            if (item0.Attributes.Count == 0)
                            {
                                if (item0.ChildNodes.Count == 0)
                                { }
                                else if (item0.ChildNodes.Count == 1)
                                {
                                    if (item0.ChildNodes[0] is XmlText)
                                    {
                                        fld.ArrayType = DataBagValueType.String;
                                    }
                                }
                                else
                                { }//probably an object
                            }
                            else
                            { }
                        }
                        else
                        {
                            var content = Xml.GetStringAttribute(elem, "content");
                            switch (content)
                            {
                                case "int_array": fld.ArrayType = DataBagValueType.UInt32;
                                    break;
                                case null:
                                    break;
                                default:
                                    break;
                            }
                        }

                    }
                    else if (et == DataBagValueType.Lookup)
                    {
                        //try to find the lookup's type...?
                        fld.ArrayType = DataBagValueType.String;
                    }

                }
                else if (cnode is XmlText text)
                {
                    var fld = new DataSchemaField();
                    fld.Name = 0;
                    fld.DataType = DataBagValueType.String;
                    allfields.Add(fld);
                }
                else if (cnode is XmlComment comm)
                { }//ignore comments?
                else
                { }
            }

            cls.DataSize = slen;

            cls.Fields = allfields.ToArray();
            cls.BuildFieldsLookup(null);

            return cls;
        }
        private static DataBagValueType GetFieldType(XmlElement elem)
        {
            if (elem.ChildNodes.Count == 0)
            {
                if (elem.Attributes.Count == 0)
                {
                    return DataBagValueType.String;//empty node..
                }
                else if (elem.Attributes.Count == 1)
                {
                    var a0n = elem.Attributes[0].Name.ToLowerInvariant();
                    if (a0n == "value")
                    {
                        var val = elem.Attributes[0].Value;
                        if (val.StartsWith("0x"))
                        {
                            if (val.Length == 18) return DataBagValueType.UInt64;
                            return DataBagValueType.UInt32;
                        }
                        if (int.TryParse(val, out var ival)) return DataBagValueType.Int32;
                        if (FloatUtil.TryParse(val, out var fval)) return DataBagValueType.Float;
                        if (bool.TryParse(val, out var bval)) return DataBagValueType.Boolean;
                        if (val.EndsWith("f"))
                        {
                            var tstr = val.Substring(0, val.Length - 1);
                            if (FloatUtil.TryParse(tstr, out var fval2))
                            {
                                elem.Attributes[0].Value = tstr;
                                return DataBagValueType.Float;
                            }
                        }
                        return DataBagValueType.String;
                    }
                    else if (a0n == "type")
                    {
                        return DataBagValueType.Object;
                    }
                    else
                    { return DataBagValueType.Object; }
                }
                else if (elem.Attributes.Count == 2)
                {
                    if ((elem.Attributes[0].Name.ToLowerInvariant() == "x") &&
                        (elem.Attributes[1].Name.ToLowerInvariant() == "y"))
                    {
                        return DataBagValueType.Float2;
                    }
                }
                else if (elem.Attributes.Count == 3)
                {
                    if ((elem.Attributes[0].Name.ToLowerInvariant() == "x") &&
                        (elem.Attributes[1].Name.ToLowerInvariant() == "y") &&
                        (elem.Attributes[2].Name.ToLowerInvariant() == "z"))
                    {
                        return DataBagValueType.Float3;
                    }
                }
                else if (elem.Attributes.Count == 4)
                {
                    if ((elem.Attributes[0].Name.ToLowerInvariant() == "x") &&
                        (elem.Attributes[1].Name.ToLowerInvariant() == "y") &&
                        (elem.Attributes[2].Name.ToLowerInvariant() == "z") &&
                        (elem.Attributes[3].Name.ToLowerInvariant() == "w"))
                    {
                        return DataBagValueType.Float4;
                    }
                }
                else
                {
                }

                return DataBagValueType.Object;
            }
            else //elem.ChildNodes.Count != 0
            {
                if (elem.ChildNodes.Count == 1)
                {
                    var cnode0 = elem.ChildNodes[0];
                    if (cnode0 is XmlText text)
                    {
                        var content = Xml.GetStringAttribute(elem, "content");
                        switch (content)
                        {
                            case "int_array": return DataBagValueType.Array;

                            case "":
                            case null:
                                break;
                            default:
                                break;
                        }
                        return DataBagValueType.String;
                    }
                    else
                    { }//probably an object?
                }

                var isarr = true;
                var islkup = false;
                foreach (XmlNode cnode in elem.ChildNodes)
                {
                    if (cnode is XmlElement celem)
                    {
                        if ((celem.Name != "Item") && (celem.Name != "item"))//TODO: change this to check if all ChildNodes have the same name instead, might reduce duplicate fields problem
                        {
                            isarr = false;
                            break;
                        }
                        else if (celem.Attributes.Count >= 1)
                        {
                            if (celem.Attributes[0].Name.ToLowerInvariant() == "key")
                            {
                                islkup = true;
                            }
                        }
                    }
                    else if (cnode is XmlText ctext)
                    { isarr = false; break; }
                    else if (cnode is XmlComment ccomm)
                    { }
                    else
                    { isarr = false; break; }
                }
                if (isarr)
                {
                    if (islkup) return DataBagValueType.Lookup;
                    return DataBagValueType.Array;
                }

                return DataBagValueType.Object;

            }
        }



        public DataBag2ValueRef[] AllValues
        {
            get
            {
                if ((Class?.Fields == null) /*|| (Data == null)*/) return null;
                var fields = Class.Fields;
                var vals = new DataBag2ValueRef[fields.Length];
                for (int i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    var val = Get(field.Name);
                    vals[i] = new DataBag2ValueRef(field, val);
                }
                return vals;
            }
        }


        #region ICustomTypeDescriptor
        public AttributeCollection GetAttributes()
        {
            return TypeDescriptor.GetAttributes(this, true);
        }
        public string GetClassName()
        {
            return TypeDescriptor.GetClassName(this, true);
        }
        public string GetComponentName()
        {
            return TypeDescriptor.GetComponentName(this, true);
        }
        public TypeConverter GetConverter()
        {
            return TypeDescriptor.GetConverter(this, true);
        }
        public EventDescriptor GetDefaultEvent()
        {
            return TypeDescriptor.GetDefaultEvent(this, true);
        }
        public PropertyDescriptor GetDefaultProperty()
        {
            return TypeDescriptor.GetDefaultProperty(this, true);
        }
        public object GetEditor(Type editorBaseType)
        {
            return TypeDescriptor.GetEditor(this, editorBaseType, true);
        }
        public EventDescriptorCollection GetEvents()
        {
            return TypeDescriptor.GetEvents(this, true);
        }
        public EventDescriptorCollection GetEvents(Attribute[] attributes)
        {
            return TypeDescriptor.GetEvents(this, attributes, true);
        }
        public PropertyDescriptorCollection GetProperties()
        {
            var pds = new PropertyDescriptorCollection(null);
            if (Class?.Fields != null)
            {
                foreach (var field in Class.Fields)
                {
                    pds.Add(new DataBag2ValuePropertyDescriptor(this, field.Name));
                }
            }
            return pds;
        }
        public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            return GetProperties();
        }
        public object GetPropertyOwner(PropertyDescriptor pd)
        {
            return this;
        }
        #endregion


        public override string ToString()
        {
            return Class?.Name.ToString() ?? base.ToString();
        }
    }
    [TC(typeof(EXP))] public struct DataBag2ValueRef
    {
        public DataSchemaField Field { get; set; }
        public object Value { get; set; }

        public DataBag2ValueRef(DataSchemaField field, object value)
        {
            Field = field;
            Value = value;
        }

        public override string ToString()
        {
            return $"{Field.Name} : {Value??"[null]"}";
        }
    }
    public class DataBag2ValuePropertyDescriptor : PropertyDescriptor
    {
        private DataBag2 Bag;
        private JenkHash Key;


        public DataBag2ValuePropertyDescriptor(DataBag2 bag, JenkHash key) : base(key.ToString(), null)
        {
            Bag = bag;
            Key = key;
        }

        public override Type ComponentType => Bag.GetType();
        public override bool IsReadOnly => false;
        public override Type PropertyType => Bag.Get(Key)?.GetType() ?? typeof(string);

        public override bool CanResetValue(object component)
        {
            return true;
        }

        public override object GetValue(object component)
        {
            return Bag.Get(Key) ?? "";
        }

        public override void ResetValue(object component)
        {
            //todo?
        }

        public override void SetValue(object component, object value)
        {
            Bag.Set(Key, value);
        }

        public override bool ShouldSerializeValue(object component)
        {
            return true;
        }
    }




    [TC(typeof(EXP))] public class DataSchema
    {
        public Dictionary<uint, DataSchemaClass> Classes;
        public Dictionary<uint, DataSchemaEnum> Enums;

        public virtual void BuildLookups(DataSchemaClass[] classes, DataSchemaEnum[] enums)
        {
            if (classes != null)
            {
                Classes = new Dictionary<uint, DataSchemaClass>();
                foreach (var c in classes)
                {
                    c.BuildFieldsLookup(this);
                    Classes[c.Name] = c;
                }
            }
            if (enums != null)
            {
                Enums = new Dictionary<uint, DataSchemaEnum>();
                foreach (var e in enums)
                {
                    Enums[e.Name] = e;
                }
            }
        }

        public virtual DataSchemaClass GetClass(string name)
        {
            return GetClass(JenkHash.GenHash(name));
        }
        public virtual DataSchemaEnum GetEnum(string name)
        {
            return GetEnum(JenkHash.GenHash(name));
        }

        public DataSchemaClass GetClass(JenkHash name)
        {
            if (Classes != null)
            {
                if (Classes.TryGetValue(name, out DataSchemaClass c))
                {
                    return c;
                }
            }
            return null;
        }
        public DataSchemaEnum GetEnum(JenkHash name)
        {
            if (Enums != null)
            {
                if (Enums.TryGetValue(name, out DataSchemaEnum e))
                {
                    return e;
                }
            }
            return null;
        }

        public DataBag2 CreateInstance(JenkHash className)
        {
            var cls = GetClass(className);
            if (cls == null) return null;
            var bag = new DataBag2(cls);
            return bag;
        }
    }
    [TC(typeof(EXP))] public class DataSchemaClass
    {
        public DataSchema Schema;
        public uint DataSize;
        public JenkHash Name;
        public DataSchemaField[] Fields;
        public Dictionary<uint, DataSchemaField> FieldsLookup;


        public void BuildFieldsLookup(DataSchema schema)
        {
            Schema = schema;
            if (Fields == null)
            {
                FieldsLookup = null;
                return;
            }
            var lookup = new Dictionary<uint, DataSchemaField>();
            foreach (var field in Fields)
            {
                lookup[field.Name] = field;
            }
            FieldsLookup = lookup;
        }

        public DataSchemaField GetField(JenkHash name)
        {
            if (FieldsLookup.TryGetValue(name, out DataSchemaField field))
            {
                return field;
            }
            return null;
        }

        public string GenerateCode()
        {
            var sb = new StringBuilder();

            sb.AppendLine($"public class {Name}");
            sb.AppendLine("{");
            sb.AppendLine("    public DataBag2 _Data;");
            foreach (var f in Fields)
            {
                var ft = DataBagValueTypes.GetCSharpType(f.DataType, f.ArrayType);
                sb.AppendLine($"    public {ft} {f.Name};");
            }
            sb.AppendLine();
            sb.AppendLine($"    public {Name}(DataBag2 data)");
            sb.AppendLine("    {");
            foreach (var f in Fields)
            {
                var getmethod = f.DataType.ToString();
                var getcast = "";
                switch (f.DataType)
                {
                    case DataBagValueType.None:
                        getmethod = "";
                        break;
                    case DataBagValueType.Object:
                    case DataBagValueType.Struct:
                        getmethod = "";
                        getcast = " as DataBag2";
                        break;
                    case DataBagValueType.Array:
                        getmethod = "";
                        getcast = $"as {DataBagValueTypes.GetCSharpType(f.DataType, f.ArrayType)}";
                        break;
                    case DataBagValueType.Lookup:
                        getmethod = "";
                        getcast = " as DataBag2[]";
                        break;
                }
                var comment = $" //\"{f.Name}\"";
                sb.AppendLine($"        {f.Name} = data.Get{getmethod}(0x{f.Name.Hex}){getcast};{comment}");
            }
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        public bool CompareTo(DataSchemaClass b)
        {
            if (Name != b.Name) return false;
            if (DataSize != b.DataSize) return false;
            if ((Fields != null) && (b.Fields != null))
            {
                if (Fields.Length != b.Fields.Length) return false;
                for (int i = 0; i < Fields.Length; i++)
                {
                    var fa = Fields[i];
                    var fb = b.Fields[i];
                    if (fa.CompareTo(fb) == false) return false;
                }
            }
            else if ((Fields == null) != (b.Fields == null)) return false;
            return true;
        }

        public override string ToString()
        {
            return $"{Name} ({Fields?.Length ?? 0} fields, size: {DataSize})";
        }
    }
    [TC(typeof(EXP))] public class DataSchemaField
    {
        public int Offset;
        public JenkHash Name;
        public JenkHash TypeName;
        public DataBagValueType DataType;
        public DataBagValueType ArrayType;
        public uint ArraySize;
        public bool IsAttribute;
        public bool IsLink;

        public bool CompareTo(DataSchemaField f)
        {
            if (Offset != f.Offset) return false;
            if (Name != f.Name) return false;
            if (TypeName != f.TypeName) return false;
            if (DataType != f.DataType) return false;
            if (ArrayType != f.ArrayType) return false;
            if (ArraySize != f.ArraySize) return false;
            if (IsAttribute != f.IsAttribute) return false;
            if (IsLink != f.IsLink) return false;
            return true;
        }

        public override string ToString()
        {
            var typt = (TypeName != 0) ? $" {TypeName}" : "";
            var arrt = (ArrayType != DataBagValueType.None) ? $" {ArrayType}" : "";
            return $"{Offset}: {DataType}{arrt}{typt} {Name}";
        }
    }
    [TC(typeof(EXP))] public class DataSchemaEnum
    {
        public JenkHash Name;
        public DataSchemaEnumValue[] Values;

        public bool CompareTo(DataSchemaEnum b)
        {
            if (Name != b.Name) return false;
            if ((Values != null) && (b.Values != null))
            {
                if (Values.Length != b.Values.Length) return false;
                for (int i = 0; i < Values.Length; i++)
                {
                    var va = Values[i];
                    var vb = b.Values[i];
                    if (va.Name != vb.Name) return false;
                    if (va.Value != vb.Value) return false;
                }
            }
            else if ((Values == null) != (b.Values == null)) return false;
            return true;
        }

        public override string ToString()
        {
            return $"{Name} ({Values?.Length ?? 0} values)";
        }
    }
    [TC(typeof(EXP))] public interface DataSchemaEnumValue
    {
        JenkHash Name { get; set; }
        long Value { get; set; }
    }





    [TC(typeof(EXP))] public class DataBagPack : FilePack
    {
        public DataBag2 Bag { get; set; }

        public DataBagPack() : base(null) { }
        public DataBagPack(GameArchiveFileInfo info) : base(info)
        { }

        public static DataBagPack FromXml(GameArchiveFileInfo info, string xml, DataSchema schema = null)
        {
            var b = DataBag2.FromXml(xml, schema);
            if (b == null) return null;
            var p = new DataBagPack(info);
            p.Bag = b;
            return p;
        }

        public override void Load(byte[] data)
        {
            //TODO
        }
        public override byte[] Save()
        {
            //TODO
            return null;
        }

        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
        }
    }




}
