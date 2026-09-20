using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Utilities
{
    public interface MetaNode
    {
        void Read(MetaNodeReader reader);
        void Write(MetaNodeWriter writer);
    }

    public static class MetaNodeUtil
    {
        [MI(MO.AggressiveInlining)] public static bool IsAttribute(string id)
        {
            return id.StartsWith("@");
        }
        [MI(MO.AggressiveInlining)] public static string GetAttributeName(string id)
        {
            return id.Replace("@", "");
        }
        [MI(MO.AggressiveInlining)] public static void EnsureExternalsFolder(string path)
        {
            if (Directory.Exists(path) == false)
            {
                Directory.CreateDirectory(path);
            }
        }
    }

    public abstract class MetaNodeAuto : MetaNode
    {
        //classes inheriting from this will have their fields/properties automatically serialized/deserialized
        public void Read(MetaNodeReader reader)
        {
            var rt = reader.GetType();
            var t = GetType();
            var membs = t.GetMembers();
            foreach (var memb in membs)
            {
                if (memb.IsDefined(typeof(MetaIgnoreAttribute))) continue;
                var mn = memb.Name;
                var prop = memb as PropertyInfo;
                var field = memb as FieldInfo;
                var mv = (object)null;
                var mt = field?.FieldType ?? prop?.PropertyType;
                if (mt == null) continue;
                if (mt.IsAssignableTo(typeof(MetaNode)))
                {
                    var method = rt.GetMethod(nameof(MetaNodeReader.ReadNode)).MakeGenericMethod(mt);
                    mv = method?.Invoke(reader, new object[] { mn, null });
                }
                else if (mt.IsAssignableTo(typeof(MetaNode[])))
                {
                    var et = mt.GetElementType();
                    var method = rt.GetMethod(nameof(MetaNodeReader.ReadNodeArray)).MakeGenericMethod(et);
                    mv = method?.Invoke(reader, new object[] { mn, null });
                }
                else if (mt.IsAssignableTo(typeof(MetaNode[][])))
                {
                    var at = mt.GetElementType();
                    var et = at.GetElementType();
                    var method = rt.GetMethod(nameof(MetaNodeReader.ReadNodeArrays)).MakeGenericMethod(et);
                    mv = method?.Invoke(reader, new object[] { mn, null });
                }
                else if (mt.IsEnum)
                {
                    var method = rt.GetMethod(nameof(MetaNodeReader.ReadEnum)).MakeGenericMethod(mt);
                    mv = method?.Invoke(reader, new object[] { mn, null });
                }
                else if (mt.IsArray)
                {
                    var et = mt.GetElementType();
                    if (et.IsEnum)
                    {
                        var method = rt.GetMethod(nameof(MetaNodeReader.ReadEnumArray)).MakeGenericMethod(et);
                        mv = method?.Invoke(reader, new object[] { mn });
                    }
                    else
                    {
                        mv = reader.ReadBasicType(mn, mt.Name);
                    }
                }
                else
                {
                    mv = reader.ReadBasicType(mn, mt.Name);
                }
                if (field != null)
                {
                    field.SetValue(this, mv);
                }
                else if (prop != null)
                {
                    prop.SetValue(this, mv);
                }
            }
        }
        public void Write(MetaNodeWriter writer)
        {
            //TODO!
        }

        public static T Create<T>(DataBag2 bag) where T : MetaNode, new()
        {
            return DataBagMetaNodeReader.GetMetaNode<T>(bag);
        }

        protected class MetaIgnoreAttribute : Attribute { }
        //[MetaIgnore] public int Test1;
    }

    public abstract class MetaNodeReader
    {
        public MetaNode CurrentNode;
        public string ExternalsFolder;
        public object CustomContext;

        public virtual T ReadNode<T>(string id, Func<string, T> createFunc = null) where T : MetaNode, new()
        {
            if (BeginNode(id) == false) return default;
            T n;
            if (createFunc != null)
            {
                var type = ReadString("@type");
                n = createFunc(type);
            }
            else
            {
                n = new T();
            }
            var pn = CurrentNode;
            CurrentNode = n;
            n.Read(this);
            EndNode(id);
            CurrentNode = pn;
            return n;
        }
        public virtual T ReadStruct<T>(string id, T def = default) where T : unmanaged
        {
            if (BeginNode(id) == false) return def;
            var v = ReadStructProc<T>();
            EndNode(id);
            return v;
        }
        public virtual T ReadStructProc<T>() where T : unmanaged
        {
            var v = (object)default(T);//need to box this!
            var t = v.GetType();
            var fields = t.GetFields();
            foreach (var field in fields)
            {
                var fn = field.Name;
                var ft = field.FieldType;
                var fv = ReadBasicType(fn, ft.Name);
                field.SetValue(v, fv);
            }
            return (T)v;
        }
        public virtual T ReadEnum<T>(string id, T def = default) where T : struct
        {
            var str = ReadString(id);
            if (Enum.TryParse<T>(str, out var val)) return val;
            return def;
        }
        public virtual T[] ReadEnumArray<T>(string id) where T : struct
        {
            var strs = ReadStringArray(id);
            if (strs == null) return null;
            var arr = new T[strs.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                Enum.TryParse<T>(strs[i], out arr[i]);
            }
            return arr;
        }
        public virtual object ReadBasicType(string id, string typename)
        {
            switch (typename)
            {
                case "Boolean": return ReadBool(id);
                case "Byte": return ReadByte(id);
                case "SByte": return ReadSByte(id);
                case "Int16": return ReadInt16(id);
                case "Int32": return ReadInt32(id);
                case "Int64": return ReadInt64(id);
                case "UInt16": return ReadUInt16(id);
                case "UInt32": return ReadUInt32(id);
                case "UInt64": return ReadUInt64(id);
                case "Single": return ReadSingle(id);
                case "Double": return ReadDouble(id);
                case "String": return ReadString(id);
                case "Colour": return ReadColour(id);
                case "ColourF": return ReadColourF(id);
                case "Vector2": return ReadVector2(id);
                case "Vector3": return ReadVector3(id);
                case "Vector4": return ReadVector4(id);
                case "Matrix3x4": return ReadMatrix3x4(id);
                case "Matrix4x4": return ReadMatrix4x4(id);
                case "JenkHash": return ReadJenkHash(id);
                case "Boolean[]": return ReadBoolArray(id);
                case "Byte[]": return ReadByteArray(id);
                case "SByte[]": return ReadSByteArray(id);
                case "Int16[]": return ReadInt16Array(id);
                case "Int32[]": return ReadInt32Array(id);
                case "Int64[]": return ReadInt64Array(id);
                case "UInt16[]": return ReadUInt16Array(id);
                case "UInt32[]": return ReadUInt32Array(id);
                case "UInt64[]": return ReadUInt64Array(id);
                case "Single[]": return ReadSingleArray(id);
                case "Double[]": return ReadDoubleArray(id);
                case "String[]": return ReadStringArray(id);
                case "Colour[]": return ReadColourArray(id);
                case "ColourF[]": return ReadColourFArray(id);
                case "Vector2[]": return ReadVector2Array(id);
                case "Vector3[]": return ReadVector3Array(id);
                case "Vector4[]": return ReadVector4Array(id);
                case "Matrix3x4[]": return ReadMatrix3x4Array(id);
                case "Matrix4x4[]": return ReadMatrix4x4Array(id);
                case "JenkHash[]": return ReadJenkHashArray(id);
                default: return null;
            }
        }
        public abstract bool ReadBool(string id, bool def = false);
        public abstract byte ReadByte(string id, byte def = 0);
        public abstract sbyte ReadSByte(string id, sbyte def = 0);
        public abstract short ReadInt16(string id, short def = 0);
        public abstract int ReadInt32(string id, int def = 0);
        public abstract long ReadInt64(string id, long def = 0);
        public abstract ushort ReadUInt16(string id, ushort def = 0);
        public abstract uint ReadUInt32(string id, uint def = 0);
        public abstract ulong ReadUInt64(string id, ulong def = 0);
        public abstract float ReadSingle(string id, float def = 0);
        public abstract double ReadDouble(string id, double def = 0);
        public abstract string ReadString(string id, string def = null);
        public abstract Colour ReadColour(string id, in Colour def = default);
        public abstract ColourF ReadColourF(string id, in ColourF def = default);
        public abstract Vector2 ReadVector2(string id, in Vector2 def = default);
        public abstract Vector3 ReadVector3(string id, in Vector3 def = default);
        public abstract Vector4 ReadVector4(string id, in Vector4 def = default);
        public abstract Matrix3x4 ReadMatrix3x4(string id, in Matrix3x4 def = default);
        public abstract Matrix4x4 ReadMatrix4x4(string id, in Matrix4x4 def = default);
        public abstract JenkHash ReadJenkHash(string id, in JenkHash def = default);
        public abstract bool[] ReadBoolArray(string id);
        public abstract byte[] ReadByteArray(string id);
        public abstract sbyte[] ReadSByteArray(string id);
        public abstract short[] ReadInt16Array(string id);
        public abstract int[] ReadInt32Array(string id);
        public abstract long[] ReadInt64Array(string id);
        public abstract ushort[] ReadUInt16Array(string id);
        public abstract uint[] ReadUInt32Array(string id);
        public abstract ulong[] ReadUInt64Array(string id);
        public abstract float[] ReadSingleArray(string id);
        public abstract double[] ReadDoubleArray(string id);
        public abstract string[] ReadStringArray(string id);
        public abstract Colour[] ReadColourArray(string id);
        public abstract ColourF[] ReadColourFArray(string id);
        public abstract Vector2[] ReadVector2Array(string id);
        public abstract Vector3[] ReadVector3Array(string id);
        public abstract Vector4[] ReadVector4Array(string id);
        public abstract Matrix3x4[] ReadMatrix3x4Array(string id);
        public abstract Matrix4x4[] ReadMatrix4x4Array(string id);
        public abstract JenkHash[] ReadJenkHashArray(string id);
        public abstract T[] ReadStructArray<T>(string id) where T : unmanaged;
        public abstract T[] ReadNodeArray<T>(string id, Func<string, T> createFunc = null) where T : MetaNode, new();
        public abstract T[][] ReadNodeArrays<T>(string id, Func<string, T> createFunc = null) where T : MetaNode, new();
        protected abstract bool BeginNode(string id);
        protected abstract void EndNode(string id);

        public byte[] ReadExternal(string filename)
        {
            if (string.IsNullOrEmpty(filename)) return null;
            if (string.IsNullOrEmpty(ExternalsFolder)) return null;
            var filepath = Path.Combine(ExternalsFolder, filename);
            if (File.Exists(filepath) == false) return null;
            return File.ReadAllBytes(filepath);
        }
    }

    public abstract class MetaNodeWriter
    {
        public MetaNode CurrentNode;
        public string ExternalsFolder;
        public object CustomContext;

        public virtual void WriteNode<T>(string id, T n, Func<T, string> typeFunc = null) where T : MetaNode, new()
        {
            if (n == null) return;
            var pn = CurrentNode;
            CurrentNode = n;
            BeginNode(id);
            if (typeFunc != null)
            {
                var type = typeFunc(n);
                WriteString("@type", type);
            }
            n.Write(this);
            EndNode(id);
            CurrentNode = pn;
        }
        public virtual void WriteStruct<T>(string id, in T v) where T : unmanaged
        {
            BeginNode(id);
            var t = v.GetType();
            var fields = t.GetFields();
            foreach (var field in fields)
            {
                var fn = field.Name;
                var ft = field.FieldType;
                var fv = field.GetValue(v);
                WriteBasicType(fn, ft.Name, fv);
            }
            EndNode(id);
        }
        public virtual void WriteStructFields<T>(in T v) where T : unmanaged
        {
            //utility version for custom struct writings
            var t = v.GetType();
            var fields = t.GetFields();
            foreach (var field in fields)
            {
                var fn = field.Name;
                var ft = field.FieldType;
                var fv = field.GetValue(v);
                WriteBasicType(fn, ft.Name, fv);
            }
        }
        public virtual void WriteEnum<T>(string id, in T v) where T : struct
        {
            WriteString(id, v.ToString());
        }
        public virtual void WriteEnumArray<T>(string id, in T[] v) where T : struct
        {
            if (v == null) return;
            var arr = new string[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                arr[i] = v[i].ToString();
            }
            WriteStringArray(id, arr);
        }
        public virtual void WriteBasicType(string id, string typename, object v)
        {
            switch (typename)
            {
                case "Boolean": if ((bool)v) WriteBool(id, (bool)v); break;
                case "Byte": if ((byte)v != 0) WriteByte(id, (byte)v); break;
                case "SByte": if ((sbyte)v != 0) WriteSByte(id, (sbyte)v); break;
                case "Int16": if ((short)v != 0) WriteInt16(id, (short)v); break;
                case "Int32": if ((int)v != 0) WriteInt32(id, (int)v); break;
                case "Int64": if ((long)v != 0) WriteInt64(id, (long)v); break;
                case "UInt16": if ((ushort)v != 0) WriteUInt16(id, (ushort)v); break;
                case "UInt32": if ((uint)v != 0) WriteUInt32(id, (uint)v); break;
                case "UInt64": if ((ulong)v != 0) WriteUInt64(id, (ulong)v); break;
                case "Single": if ((float)v != 0) WriteSingle(id, (float)v); break;
                case "Double": if ((double)v != 0) WriteDouble(id, (double)v); break;
                case "String": if ((string)v != default) WriteString(id, (string)v); break;
                case "Colour": if ((Colour)v != default) WriteColour(id, (Colour)v); break;
                case "ColourF": if ((ColourF)v != default) WriteColourF(id, (ColourF)v); break;
                case "Vector2": if ((Vector2)v != default) WriteVector2(id, (Vector2)v); break;
                case "Vector3": if ((Vector3)v != default) WriteVector3(id, (Vector3)v); break;
                case "Vector4": if ((Vector4)v != default) WriteVector4(id, (Vector4)v); break;
                case "Matrix3x4": if ((Matrix3x4)v != default) WriteMatrix3x4(id, (Matrix3x4)v); break;
                case "Matrix4x4": if ((Matrix4x4)v != default) WriteMatrix4x4(id, (Matrix4x4)v); break;
                case "JenkHash": if ((JenkHash)v != default) WriteJenkHash(id, (JenkHash)v); break;
                case "Boolean[]": WriteBoolArray(id, v as bool[]); break;
                case "Byte[]": WriteByteArray(id, v as byte[]); break;
                case "SByte[]": WriteSByteArray(id, v as sbyte[]); break;
                case "Int16[]": WriteInt16Array(id, v as short[]); break;
                case "Int32[]": WriteInt32Array(id, v as int[]); break;
                case "Int64[]": WriteInt64Array(id, v as long[]); break;
                case "UInt16[]": WriteUInt16Array(id, v as ushort[]); break;
                case "UInt32[]": WriteUInt32Array(id, v as uint[]); break;
                case "UInt64[]": WriteUInt64Array(id, v as ulong[]); break;
                case "Single[]": WriteSingleArray(id, v as float[]); break;
                case "Double[]": WriteDoubleArray(id, v as double[]); break;
                case "String[]": WriteStringArray(id, v as string[]); break;
                case "Colour[]": WriteColourArray(id, v as Colour[]); break;
                case "ColourF[]": WriteColourFArray(id, v as ColourF[]); break;
                case "Vector2[]": WriteVector2Array(id, v as Vector2[]); break;
                case "Vector3[]": WriteVector3Array(id, v as Vector3[]); break;
                case "Vector4[]": WriteVector4Array(id, v as Vector4[]); break;
                case "Matrix3x4[]": WriteMatrix3x4Array(id, v as Matrix3x4[]); break;
                case "Matrix4x4[]": WriteMatrix4x4Array(id, v as Matrix4x4[]); break;
                case "JenkHash[]": WriteJenkHashArray(id, v as JenkHash[]); break;
                default: break;
            }
        }
        public abstract void WriteBool(string id, bool v);
        public abstract void WriteByte(string id, byte v);
        public abstract void WriteSByte(string id, sbyte v);
        public abstract void WriteInt16(string id, short v);
        public abstract void WriteInt32(string id, int v);
        public abstract void WriteInt64(string id, long v);
        public abstract void WriteUInt16(string id, ushort v);
        public abstract void WriteUInt32(string id, uint v);
        public abstract void WriteUInt64(string id, ulong v);
        public abstract void WriteSingle(string id, float v);
        public abstract void WriteDouble(string id, double v);
        public abstract void WriteString(string id, string v);
        public abstract void WriteColour(string id, in Colour v);
        public abstract void WriteColourF(string id, in ColourF v);
        public abstract void WriteVector2(string id, in Vector2 v);
        public abstract void WriteVector3(string id, in Vector3 v);
        public abstract void WriteVector4(string id, in Vector4 v);
        public abstract void WriteMatrix3x4(string id, in Matrix3x4 v);
        public abstract void WriteMatrix4x4(string id, in Matrix4x4 v);
        public abstract void WriteJenkHash(string id, in JenkHash v);
        public abstract void WriteBoolArray(string id, bool[] v);
        public abstract void WriteByteArray(string id, byte[] v);
        public abstract void WriteSByteArray(string id, sbyte[] v);
        public abstract void WriteInt16Array(string id, short[] v);
        public abstract void WriteInt32Array(string id, int[] v);
        public abstract void WriteInt64Array(string id, long[] v);
        public abstract void WriteUInt16Array(string id, ushort[] v);
        public abstract void WriteUInt32Array(string id, uint[] v);
        public abstract void WriteUInt64Array(string id, ulong[] v);
        public abstract void WriteSingleArray(string id, float[] v);
        public abstract void WriteDoubleArray(string id, double[] v);
        public abstract void WriteStringArray(string id, string[] v);
        public abstract void WriteColourArray(string id, Colour[] v);
        public abstract void WriteColourFArray(string id, ColourF[] v);
        public abstract void WriteVector2Array(string id, Vector2[] v);
        public abstract void WriteVector3Array(string id, Vector3[] v);
        public abstract void WriteVector4Array(string id, Vector4[] v);
        public abstract void WriteMatrix3x4Array(string id, Matrix3x4[] v);
        public abstract void WriteMatrix4x4Array(string id, Matrix4x4[] v);
        public abstract void WriteJenkHashArray(string id, JenkHash[] v);
        public abstract void WriteStructArray<T>(string id, T[] v) where T : unmanaged;
        public abstract void WriteNodeArray<T>(string id, T[] v, Func<T, string> typeFunc = null) where T : MetaNode, new();
        public abstract void WriteNodeArrays<T>(string id, T[][] v, Func<T, string> typeFunc = null) where T : MetaNode, new();
        protected abstract void BeginNode(string id);
        protected abstract void EndNode(string id);

        public void WriteExternal(string filename, byte[] data)
        {
            if (data == null) return;
            if (string.IsNullOrEmpty(filename)) return;
            if (string.IsNullOrEmpty(ExternalsFolder)) return;
            MetaNodeUtil.EnsureExternalsFolder(ExternalsFolder);
            var filepath = Path.Combine(ExternalsFolder, filename);
            File.WriteAllBytes(filepath, data);
        }
    }



    public class DataBagMetaNodeReader : MetaNodeReader
    {
        public DataBag2 Bag;
        public Stack<DataBag2> BagStack = new();

        public static T GetMetaNode<T>(DataBag2 bag, string folder = "") where T : MetaNode, new()
        {
            if (bag == null) return default;
            var r = new DataBagMetaNodeReader();
            r.Bag = bag;
            r.ExternalsFolder = folder;
            var n = new T();
            n.Read(r);
            return n;
        }

        public override T ReadEnum<T>(string id, T def = default)
        {
            var fh = new JenkHash(id);
            var f = Bag?.Class?.GetField(fh);
            if (f == null) return def;

            switch (f.DataType)
            {
                case DataBagValueType.Enum8: return (T)Enum.ToObject(typeof(T), ReadByte(id));
                case DataBagValueType.Enum16: return (T)Enum.ToObject(typeof(T), ReadUInt16(id));
                case DataBagValueType.Enum32: return (T)Enum.ToObject(typeof(T), ReadUInt32(id));
                case DataBagValueType.Flags32: return (T)Enum.ToObject(typeof(T), ReadUInt32(id));
            }

            return def;
        }
        public override T[] ReadEnumArray<T>(string id)
        {
            var fh = new JenkHash(id);
            var f = Bag?.Class?.GetField(fh);
            if (f == null) return null;

            switch (f.ArrayType)
            {
                case DataBagValueType.Enum32:
                    var arr32 = ReadUInt32Array(id);
                    if (arr32 == null) return null;
                    var arrT = new T[arr32.Length];
                    for (int i = 0; i < arr32.Length; i++)
                    {
                        arrT[i] = (T)Enum.ToObject(typeof(T), arr32[i]);
                    }
                    return arrT;
            }

            return null;
        }
        public override bool ReadBool(string id, bool def = false)
        {
            return Bag.GetBoolean(new(id));
        }
        public override byte ReadByte(string id, byte def = 0)
        {
            return Bag.GetUInt8(new(id));
        }
        public override sbyte ReadSByte(string id, sbyte def = 0)
        {
            return Bag.GetInt8(new(id));
        }
        public override short ReadInt16(string id, short def = 0)
        {
            return Bag.GetInt16(new(id));
        }
        public override int ReadInt32(string id, int def = 0)
        {
            return Bag.GetInt32(new(id));
        }
        public override long ReadInt64(string id, long def = 0)
        {
            return Bag.GetInt64(new(id));
        }
        public override ushort ReadUInt16(string id, ushort def = 0)
        {
            return Bag.GetUInt16(new(id));
        }
        public override uint ReadUInt32(string id, uint def = 0)
        {
            return Bag.GetUInt32(new(id));
        }
        public override ulong ReadUInt64(string id, ulong def = 0)
        {
            return Bag.GetUInt64(new(id));
        }
        public override float ReadSingle(string id, float def = 0)
        {
            return Bag.GetFloat(new(id));
        }
        public override double ReadDouble(string id, double def = 0)
        {
            return Bag.GetDouble(new(id));
        }
        public override string ReadString(string id, string def = null)
        {
            var fh = new JenkHash(id);
            var f = Bag?.Class?.GetField(fh);
            if (f == null) return def;
            switch (f.DataType)
            {
                case DataBagValueType.String: return Bag.GetString(fh) ?? def;
                case DataBagValueType.Hash: return Bag.GetHash(fh).ToString() ?? def;
            }
            return def;
        }
        public override Colour ReadColour(string id, in Colour def = default)
        {
            return Bag.GetStruct<Colour>(new JenkHash(id));
        }
        public override ColourF ReadColourF(string id, in ColourF def = default)
        {
            return Bag.GetStruct<ColourF>(new JenkHash(id));
        }
        public override Vector2 ReadVector2(string id, in Vector2 def = default)
        {
            return Bag.GetFloat2(new(id));
        }
        public override Vector3 ReadVector3(string id, in Vector3 def = default)
        {
            return Bag.GetFloat3(new(id));
        }
        public override Vector4 ReadVector4(string id, in Vector4 def = default)
        {
            return Bag.GetFloat4(new(id));
        }
        public override Matrix3x4 ReadMatrix3x4(string id, in Matrix3x4 def = default)
        {
            return Bag.GetStruct<Matrix3x4>(new JenkHash(id));
        }
        public override Matrix4x4 ReadMatrix4x4(string id, in Matrix4x4 def = default)
        {
            return Bag.GetStruct<Matrix4x4>(new JenkHash(id));
        }
        public override JenkHash ReadJenkHash(string id, in JenkHash def = default)
        {
            return Bag.GetUInt32(new JenkHash(id));
        }
        public override bool[] ReadBoolArray(string id)
        {
            return ReadStructArray<bool>(id);
        }
        public override byte[] ReadByteArray(string id)
        {
            return ReadStructArray<byte>(id);
        }
        public override sbyte[] ReadSByteArray(string id)
        {
            return ReadStructArray<sbyte>(id);
        }
        public override short[] ReadInt16Array(string id)
        {
            return ReadStructArray<short>(id);
        }
        public override int[] ReadInt32Array(string id)
        {
            return ReadStructArray<int>(id);
        }
        public override long[] ReadInt64Array(string id)
        {
            return ReadStructArray<long>(id);
        }
        public override ushort[] ReadUInt16Array(string id)
        {
            return ReadStructArray<ushort>(id);
        }
        public override uint[] ReadUInt32Array(string id)
        {
            return ReadStructArray<uint>(id);
        }
        public override ulong[] ReadUInt64Array(string id)
        {
            return ReadStructArray<ulong>(id);
        }
        public override float[] ReadSingleArray(string id)
        {
            return ReadStructArray<float>(id);
        }
        public override double[] ReadDoubleArray(string id)
        {
            return ReadStructArray<double>(id);
        }
        public override string[] ReadStringArray(string id)
        {
            return Bag.GetArray<string>(new(id));
        }
        public override Colour[] ReadColourArray(string id)
        {
            return ReadStructArray<Colour>(id);
        }
        public override ColourF[] ReadColourFArray(string id)
        {
            return ReadStructArray<ColourF>(id);
        }
        public override Vector2[] ReadVector2Array(string id)
        {
            return ReadStructArray<Vector2>(id);
        }
        public override Vector3[] ReadVector3Array(string id)
        {
            return ReadStructArray<Vector3>(id);
        }
        public override Vector4[] ReadVector4Array(string id)
        {
            return ReadStructArray<Vector4>(id);
        }
        public override Matrix3x4[] ReadMatrix3x4Array(string id)
        {
            return ReadStructArray<Matrix3x4>(id);
        }
        public override Matrix4x4[] ReadMatrix4x4Array(string id)
        {
            return ReadStructArray<Matrix4x4>(id);
        }
        public override JenkHash[] ReadJenkHashArray(string id)
        {
            return ReadStructArray<JenkHash>(id);
        }
        public override T[] ReadStructArray<T>(string id)
        {
            var fh = new JenkHash(id);
            var f = Bag?.Class?.GetField(fh);
            if (f == null) return null;
            if (f.ArraySize != 0)
            {
                return Bag.GetEmbeddedArray<T>(fh);
            }
            else
            {
                return Bag.GetArray<T>(fh);
            }
        }
        public override T[] ReadNodeArray<T>(string id, Func<string, T> createFunc = null)
        {
            var arr = Bag?.GetBags(new(id));
            if (arr == null) return null;
            var r = new T[arr.Length];
            var obag = Bag;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) continue;
                Bag = arr[i];
                var n = new T();
                n.Read(this);
                r[i] = n;
            }
            Bag = obag;
            return r;
        }
        public override T[][] ReadNodeArrays<T>(string id, Func<string, T> createFunc = null)
        {
            var arr2 = Bag?.GetArray<DataBag2[]>(new(id));
            if (arr2 == null) return null;
            var r2 = new T[arr2.Length][];
            var obag = Bag;
            for (int a = 0; a < arr2.Length; a++)
            {
                var arr = arr2[a];
                if (arr == null) continue;
                var r = new T[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    Bag = arr[i];
                    var n = new T();
                    n.Read(this);
                    r[i] = n;
                }
                r2[a] = r;
            }
            Bag = obag;
            return r2;
        }
        protected override bool BeginNode(string id)
        {

            if (Bag != null)
            {
                var bag = Bag.GetBag(new(id));
                if (bag != null)
                {
                    BagStack.Push(Bag);
                    Bag = bag;
                    return true;
                }
            }

            return false;
        }
        protected override void EndNode(string id)
        {
            if (BagStack.Count > 0)
            {
                Bag = BagStack.Pop();
            }
            else
            {
                Bag = null;
            }
        }
    }

    public class XmlMetaNodeReader : MetaNodeReader
    {
        public XmlDocument Document;
        public XmlElement RootElement;
        public XmlElement CurrentElement;


        [MI(MO.AggressiveInlining)] private static XmlNode GetChild(XmlNode node, string id)
        {
            return node?.SelectSingleNode(id);
        }
        [MI(MO.AggressiveInlining)] private static XmlAttribute GetAttribute(XmlNode node, string attribute)
        {
            return node?.Attributes[attribute];
        }
        [MI(MO.AggressiveInlining)] private static string GetStringAttribute(XmlNode node, string def = null, string attribute = "value")
        {
            var att = GetAttribute(node, attribute);
            if (att == null) return def;
            return att.InnerText;
        }
        [MI(MO.AggressiveInlining)] private static bool GetBoolAttribute(XmlNode node, bool def = false, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (bool.TryParse(val, out var b)) return b;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static int GetIntAttribute(XmlNode node, int def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if(int.TryParse(val, out var i)) return i;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static long GetLongAttribute(XmlNode node, long def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (val?.StartsWith("0x") ?? false) return Convert.ToInt64(val.Substring(2), 16);
            else if (long.TryParse(val, out var i)) return i;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static uint GetUIntAttribute(XmlNode node, uint def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (val?.StartsWith("0x") ?? false) return Convert.ToUInt32(val.Substring(2), 16);
            else if(uint.TryParse(val, out var i)) return i;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static ulong GetULongAttribute(XmlNode node, ulong def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (val?.StartsWith("0x") ?? false) return Convert.ToUInt64(val.Substring(2), 16);
            else if (ulong.TryParse(val, out var i)) return i;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static double GetDoubleAttribute(XmlNode node, double def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)) return d;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static float GetFloatAttribute(XmlNode node, float def = 0, string attribute = "value")
        {
            var val = GetStringAttribute(node, null, attribute);
            if (FloatUtil.TryParse(val, out var f)) return f;
            return def;
        }
        [MI(MO.AggressiveInlining)] private static Vector2 GetVector2Attributes(XmlNode node, Vector2 def = default, string x = "x", string y = "y")
        {
            float fx = GetFloatAttribute(node, def.X, x);
            float fy = GetFloatAttribute(node, def.Y, y);
            return new Vector2(fx, fy);
        }
        [MI(MO.AggressiveInlining)] private static Vector3 GetVector3Attributes(XmlNode node, Vector3 def = default, string x = "x", string y = "y", string z = "z")
        {
            float fx = GetFloatAttribute(node, def.X, x);
            float fy = GetFloatAttribute(node, def.Y, y);
            float fz = GetFloatAttribute(node, def.Z, z);
            return new Vector3(fx, fy, fz);
        }
        [MI(MO.AggressiveInlining)] private static Vector4 GetVector4Attributes(XmlNode node, Vector4 def = default, string x = "x", string y = "y", string z = "z", string w = "w")
        {
            float fx = GetFloatAttribute(node, def.X, x);
            float fy = GetFloatAttribute(node, def.Y, y);
            float fz = GetFloatAttribute(node, def.Z, z);
            float fw = GetFloatAttribute(node, def.W, w);
            return new Vector4(fx, fy, fz, fw);
        }


        public static T GetMetaNode<T>(string xml, Func<string, T> createFunc = null, string folder = "") where T : MetaNode, new()
        {
            var d = Xml.TryLoadXmlDocument(xml);
            var e = d?.DocumentElement;
            if (e == null) return default;
            var r = new XmlMetaNodeReader();
            r.Document = d;
            r.RootElement = e;
            r.ExternalsFolder = folder;
            var n = r.ReadNode(e.Name, createFunc);
            return n;
        }

        public override bool ReadBool(string id, bool def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetBoolAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetBoolAttribute(GetChild(CurrentElement, id), def);
        }
        public override byte ReadByte(string id, byte def)
        {
            return (byte)ReadUInt32(id, def);
        }
        public override sbyte ReadSByte(string id, sbyte def)
        {
            return (sbyte)ReadInt32(id, def);
        }
        public override short ReadInt16(string id, short def)
        {
            return (short)ReadInt32(id, def);
        }
        public override int ReadInt32(string id, int def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetIntAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetIntAttribute(GetChild(CurrentElement, id), def);
        }
        public override long ReadInt64(string id, long def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetLongAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetLongAttribute(GetChild(CurrentElement, id), def);
        }
        public override ushort ReadUInt16(string id, ushort def)
        {
            return (ushort)ReadUInt32(id, def);
        }
        public override uint ReadUInt32(string id, uint def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetUIntAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetUIntAttribute(GetChild(CurrentElement, id), def);
        }
        public override ulong ReadUInt64(string id, ulong def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetULongAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetULongAttribute(GetChild(CurrentElement, id), def);
        }
        public override float ReadSingle(string id, float def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetFloatAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetFloatAttribute(GetChild(CurrentElement, id), def);
        }
        public override double ReadDouble(string id, double def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetDoubleAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetDoubleAttribute(GetChild(CurrentElement, id), def);
        }
        public override string ReadString(string id, string def)
        {
            if (MetaNodeUtil.IsAttribute(id)) return GetStringAttribute(CurrentElement, def, MetaNodeUtil.GetAttributeName(id));
            return GetChild(CurrentElement, id)?.InnerText ?? def;
        }
        public override Colour ReadColour(string id, in Colour def)
        {
            var c = GetChild(CurrentElement, id);
            var r = GetUIntAttribute(c, def.R, "r");
            var g = GetUIntAttribute(c, def.G, "g");
            var b = GetUIntAttribute(c, def.B, "b");
            var a = GetUIntAttribute(c, def.A, "a");
            return new Colour((byte)r, (byte)g, (byte)b, (byte)a);
        }
        public override ColourF ReadColourF(string id, in ColourF def)
        {
            var c = GetChild(CurrentElement, id);
            var r = GetFloatAttribute(c, def.Red, "r");
            var g = GetFloatAttribute(c, def.Green, "g");
            var b = GetFloatAttribute(c, def.Blue, "b");
            var a = GetFloatAttribute(c, def.Alpha, "a");
            return new ColourF(r, g, b, a);
        }
        public override Vector2 ReadVector2(string id, in Vector2 def)
        {
            return GetVector2Attributes(GetChild(CurrentElement, id), def);
        }
        public override Vector3 ReadVector3(string id, in Vector3 def)
        {
            return GetVector3Attributes(GetChild(CurrentElement, id), def);
        }
        public override Vector4 ReadVector4(string id, in Vector4 def)
        {
            return GetVector4Attributes(GetChild(CurrentElement, id), def);
        }
        public override Matrix3x4 ReadMatrix3x4(string id, in Matrix3x4 def)
        {
            var arr = Xml.GetChildRawFloatArray(CurrentElement, id);
            if ((arr != null) && (arr.Length == 12)) return new Matrix3x4(arr);
            return def;
        }
        public override Matrix4x4 ReadMatrix4x4(string id, in Matrix4x4 def)
        {
            var arr = Xml.GetChildRawFloatArray(CurrentElement, id);
            if ((arr != null) && (arr.Length == 16)) return Matrix4x4Ext.FromArray(arr);
            return def;
        }
        public override JenkHash ReadJenkHash(string id, in JenkHash def)
        {
            var str = ReadString(id, null);
            if (str == null) return def;
            JenkIndex.Ensure(str, "XML");
            return new JenkHash(str);
        }
        public override bool[] ReadBoolArray(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            if (items.Count > 0)
            {
                var arr = new bool[items.Count];
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item == null) continue;
                    arr[i] = Xml.GetBoolAttribute(item, "value");
                }
                return arr;
            }
            else
            {
                return Xml.GetChildRawBoolArrayNullable(CurrentElement, id);
            }
        }
        public override byte[] ReadByteArray(string id)
        {
            var baseatt = Xml.GetChildIntAttribute(CurrentElement, id, "base");
            if (baseatt != 0)
            {
                return Xml.GetChildRawByteArrayNullable(CurrentElement, id, baseatt);
            }
            return Xml.GetChildRawByteArrayNullable(CurrentElement, id, 10);
        }
        public override sbyte[] ReadSByteArray(string id)
        {
            return Xml.GetChildRawSByteArrayNullable(CurrentElement, id, 10);
        }
        public override short[] ReadInt16Array(string id)
        {
            return Xml.GetChildRawShortArrayNullable(CurrentElement, id);
        }
        public override int[] ReadInt32Array(string id)
        {
            return Xml.GetChildRawIntArrayNullable(CurrentElement, id);
        }
        public override long[] ReadInt64Array(string id)
        {
            return Xml.GetChildRawLongArrayNullable(CurrentElement, id);
        }
        public override ushort[] ReadUInt16Array(string id)
        {
            return Xml.GetChildRawUshortArrayNullable(CurrentElement, id);
        }
        public override uint[] ReadUInt32Array(string id)
        {
            return Xml.GetChildRawUintArrayNullable(CurrentElement, id);
        }
        public override ulong[] ReadUInt64Array(string id)
        {
            return Xml.GetChildRawUlongArrayNullable(CurrentElement, id);
        }
        public override float[] ReadSingleArray(string id)
        {
            return Xml.GetChildRawFloatArrayNullable(CurrentElement, id);
        }
        public override double[] ReadDoubleArray(string id)
        {
            return Xml.GetChildRawDoubleArrayNullable(CurrentElement, id);
        }
        public override string[] ReadStringArray(string id)
        {
            return Xml.GetChildStringItemArrayNullable(CurrentElement, id);
        }
        public override Colour[] ReadColourArray(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Colour>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    var r = Xml.GetUIntAttribute(elem, "r");
                    var g = Xml.GetUIntAttribute(elem, "g");
                    var b = Xml.GetUIntAttribute(elem, "b");
                    var a = Xml.GetUIntAttribute(elem, "a");
                    list.Add(new Colour((byte)r, (byte)g, (byte)b, (byte)a));
                }
            }
            return list.ToArray();
        }
        public override ColourF[] ReadColourFArray(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<ColourF>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    var r = Xml.GetFloatAttribute(elem, "r");
                    var g = Xml.GetFloatAttribute(elem, "g");
                    var b = Xml.GetFloatAttribute(elem, "b");
                    var a = Xml.GetFloatAttribute(elem, "a");
                    list.Add(new ColourF(r, g, b, a));
                }
            }
            return list.ToArray();
        }
        public override Vector2[] ReadVector2Array(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Vector2>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    list.Add(GetVector2Attributes(elem));
                }
            }
            return list.ToArray();
        }
        public override Vector3[] ReadVector3Array(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Vector3>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    list.Add(GetVector3Attributes(elem));
                }
            }
            return list.ToArray();
        }
        public override Vector4[] ReadVector4Array(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Vector4>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    list.Add(GetVector4Attributes(elem));
                }
            }
            return list.ToArray();
        }
        public override Matrix3x4[] ReadMatrix3x4Array(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Matrix3x4>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    list.Add(new Matrix3x4(Xml.GetRawFloatArray(elem)));
                }
            }
            return list.ToArray();
        }
        public override Matrix4x4[] ReadMatrix4x4Array(string id)
        {
            var cnode = CurrentElement.SelectSingleNode(id);
            if (cnode == null) return null;
            var items = cnode.SelectNodes("Item");
            var list = new List<Matrix4x4>();
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    list.Add(Matrix4x4Ext.FromArray(Xml.GetRawFloatArray(elem)));
                }
            }
            return list.ToArray();
        }
        public override JenkHash[] ReadJenkHashArray(string id)
        {
            var strs = ReadStringArray(id);
            if (strs == null) return null;
            var arr = new JenkHash[strs.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                JenkIndex.Ensure(strs[i], "XML");
                arr[i] = new JenkHash(strs[i]);
            }
            return arr;
        }
        public override T[] ReadStructArray<T>(string id)
        {
            if (BeginNode(id) == false) return null;
            var items = CurrentElement.SelectNodes("Item");
            var list = new List<T>();
            var p = CurrentElement;
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    CurrentElement = elem;
                    list.Add(ReadStructProc<T>());
                }
            }
            CurrentElement = p;
            EndNode(id);
            return list.ToArray();
        }
        public override T[] ReadNodeArray<T>(string id, Func<string, T> createFunc)
        {
            if (BeginNode(id) == false) return null;
            var items = CurrentElement.SelectNodes("Item");
            var list = new List<T>();
            var p = CurrentElement;
            foreach (var item in items)
            {
                if (item is XmlElement elem)
                {
                    CurrentElement = elem;

                    var type = (string)null;
                    if (elem.HasAttributes)
                    {
                        type = ReadString("@type", "");
                        if (type == "null")//special case to handle null items in array
                        {
                            list.Add(default);
                            continue;
                        }
                    }

                    T t;
                    if (createFunc != null)
                    {
                        t = createFunc(type);
                    }
                    else
                    {
                        t = new T();
                    }
                    t.Read(this);
                    list.Add(t);
                }
            }
            CurrentElement = p;
            EndNode(id);
            return list.ToArray();
        }
        public override T[][] ReadNodeArrays<T>(string id, Func<string, T> createFunc = null)
        {
            if (BeginNode(id) == false) return null;
            var arr = CurrentElement.SelectNodes("Item");
            var list = new List<T>();
            var list2 = new List<T[]>();
            var p = CurrentElement;

            foreach (var arri in arr)
            {
                if (arri is XmlElement aelem)
                {
                    list.Clear();
                    var items = aelem.SelectNodes("Item");
                    foreach (var item in items)
                    {
                        if (item is XmlElement elem)
                        {
                            CurrentElement = elem;

                            var type = (string)null;
                            if (elem.HasAttributes)
                            {
                                type = ReadString("@type", "");
                                if (type == "null")//special case to handle null items in array
                                {
                                    list.Add(default);
                                    continue;
                                }
                            }

                            T t;
                            if (createFunc != null)
                            {
                                t = createFunc(type);
                            }
                            else
                            {
                                t = new T();
                            }
                            t.Read(this);
                            list.Add(t);
                        }
                    }
                    list2.Add((list.Count > 0) ? list.ToArray() : null);
                }
            }

            CurrentElement = p;
            EndNode(id);
            return list2.ToArray();
        }
        protected override bool BeginNode(string id)
        {
            if (CurrentElement == null)
            {
                CurrentElement = RootElement;
                return true;
            }
            var e = CurrentElement.SelectSingleNode(id) as XmlElement;
            if (e != null)
            {
                CurrentElement = e;
                return true;
            }
            return false;
        }
        protected override void EndNode(string id)
        {
            if (CurrentElement == RootElement)
            {
                CurrentElement = null;
                return;
            }
            CurrentElement = CurrentElement?.ParentNode as XmlElement;
            if (CurrentElement == null)
            {
                throw new Exception("XmlMetaNodeReader.EndNode broke!");
            }
        }
    }

    public class XmlMetaNodeWriter : MetaNodeWriter
    {
        private string CurrentXml;
        private struct WriteContext
        {
            public int Indent;
            public int Indent2;
            public string IndentStr2;
            public string ID;
            public StringBuilder Attributes;
            public StringBuilder Elements;
        }
        private WriteContext Context;
        private Stack<WriteContext> ContextStack = new();
        private Stack<StringBuilder> BuilderPool = new();
        [MI(MO.AggressiveInlining)] private StringBuilder GetBuilder()
        {
            if (BuilderPool.TryPop(out var sb)) return sb;
            return new StringBuilder();
        }
        [MI(MO.AggressiveInlining)] private void ReturnBuilder(StringBuilder sb)
        {
            if (sb == null) return;
            sb.Clear();
            BuilderPool.Push(sb);
        }
        [MI(MO.AggressiveInlining)] private void WriteAttribute(string id, string v)
        {
            Context.Attributes?.Append($" {MetaNodeUtil.GetAttributeName(id)}=\"{v}\"");
        }
        [MI(MO.AggressiveInlining)] private void WriteElement(string e, bool indent = true, bool newline = true)
        {
            if (Context.Elements == null) return;
            if (indent)
            {
                Context.Elements.Append(Context.IndentStr2);
            }
            Context.Elements.Append(e);
            if (newline)
            {
                Context.Elements.AppendLine();
            }
        }
        [MI(MO.AggressiveInlining)] private void WriteText(string id, string text)
        {
            if (MetaNodeUtil.IsAttribute(id))
            {
                WriteAttribute(id, text);
            }
            else
            {
                if (Context.Elements == null) return;
                Xml.StringTag(Context.Elements, Context.Indent2, id, text);
            }
        }
        [MI(MO.AggressiveInlining)] private void WriteValue(string id, string v)
        {
            if (MetaNodeUtil.IsAttribute(id))
            {
                WriteAttribute(id, v);
            }
            else
            {
                if (Context.Elements == null) return;
                Xml.ValueTag(Context.Elements, Context.Indent2, id, v);
            }
        }
        [MI(MO.AggressiveInlining)] private void WriteArray<T>(string id, T[] arr, Func<T, string> formatter = null, int arrRowSize = 10, string attributes = "", bool forcemultiline = false) where T : struct
        {
            if (arr == null) return;
            if (Context.Elements == null) return;
            Xml.WriteRawArray(Context.Elements, Context.Indent2, id, arr, formatter, arrRowSize, attributes, forcemultiline);
        }
        [MI(MO.AggressiveInlining)] private void WriteStrings(string id, string[] arr)
        {
            if (arr == null) return;
            if (Context.Elements == null) return;
            Xml.WriteStringItemArray(Context.Elements, Context.Indent2, id, arr);
        }


        public static string GetXml<T>(string id, T n, string folder = "") where T : MetaNode, new()
        {
            var w = new XmlMetaNodeWriter();
            w.ExternalsFolder = folder;
            w.WriteNode(id, n);
            var xml = w.CurrentXml;
            return $"{Xml.Header}{Environment.NewLine}{xml ?? $"<{id} />"}";
        }
        public static string GetXml<T>(string id, T[] arr, string folder = "") where T : MetaNode, new()
        {
            var w = new XmlMetaNodeWriter();
            w.ExternalsFolder = folder;
            w.WriteNodeArray(id, arr, null);
            var xml = w.CurrentXml;
            return $"{Xml.Header}{Environment.NewLine}{xml ?? $"<{id} />"}";
        }

        public override void WriteBool(string id, bool v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteByte(string id, byte v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteSByte(string id, sbyte v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteInt16(string id, short v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteInt32(string id, int v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteInt64(string id, long v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteUInt16(string id, ushort v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteUInt32(string id, uint v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteUInt64(string id, ulong v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteSingle(string id, float v)
        {
            WriteValue(id, FloatUtil.ToString(v));
        }
        public override void WriteDouble(string id, double v)
        {
            WriteValue(id, v.ToString(CultureInfo.InvariantCulture));
        }
        public override void WriteString(string id, string v)
        {
            WriteText(id, v);
        }
        public override void WriteColour(string id, in Colour v)
        {
            WriteElement($"<{id} r=\"{v.R}\" g=\"{v.G}\" b=\"{v.B}\" a=\"{v.A}\" />");
        }
        public override void WriteColourF(string id, in ColourF v)
        {
            WriteElement($"<{id} r=\"{FloatUtil.ToString(v.Red)}\" g=\"{FloatUtil.ToString(v.Green)}\" b=\"{FloatUtil.ToString(v.Blue)}\" a=\"{FloatUtil.ToString(v.Alpha)}\" />");
        }
        public override void WriteVector2(string id, in Vector2 v)
        {
            WriteElement($"<{id} x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" />");
        }
        public override void WriteVector3(string id, in Vector3 v)
        {
            WriteElement($"<{id} x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" z=\"{FloatUtil.ToString(v.Z)}\" />");
        }
        public override void WriteVector4(string id, in Vector4 v)
        {
            WriteElement($"<{id} x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" z=\"{FloatUtil.ToString(v.Z)}\" w=\"{FloatUtil.ToString(v.W)}\" />");
        }
        public override void WriteMatrix3x4(string id, in Matrix3x4 v)
        {
            WriteArray(id, v.ToArray(), FloatUtil.ToString, 4);
        }
        public override void WriteMatrix4x4(string id, in Matrix4x4 v)
        {
            WriteArray(id, v.ToArray(), FloatUtil.ToString, 4);
        }
        public override void WriteJenkHash(string id, in JenkHash v)
        {
            WriteText(id, v.ToString());
        }
        public override void WriteBoolArray(string id, bool[] v)
        {
            WriteArray(id, v, null, 16);
        }
        public override void WriteByteArray(string id, byte[] v)
        {
            if (v?.Length <= 10)
            {
                WriteArray(id, v);
            }
            else
            {
                WriteArray(id, v, Xml.FormatHexByte, 16, " base=\"16\"");
            }
        }
        public override void WriteSByteArray(string id, sbyte[] v)
        {
            WriteArray(id, v, null, 16);
        }
        public override void WriteInt16Array(string id, short[] v)
        {
            WriteArray(id, v);
        }
        public override void WriteInt32Array(string id, int[] v)
        {
            WriteArray(id, v);
        }
        public override void WriteInt64Array(string id, long[] v)
        {
            WriteArray(id, v, null, 1);
        }
        public override void WriteUInt16Array(string id, ushort[] v)
        {
            WriteArray(id, v);
        }
        public override void WriteUInt32Array(string id, uint[] v)
        {
            WriteArray(id, v);
        }
        public override void WriteUInt64Array(string id, ulong[] v)
        {
            WriteArray(id, v, Xml.FormatHexULong, 1);
        }
        public override void WriteSingleArray(string id, float[] v)
        {
            WriteArray(id, v, FloatUtil.ToString);
        }
        public override void WriteDoubleArray(string id, double[] v)
        {
            WriteArray(id, v);
        }
        public override void WriteStringArray(string id, string[] v)
        {
            WriteStrings(id, v);
        }
        public override void WriteColourArray(string id, Colour[] arr)
        {
            WriteArray(id, arr, v => $"<Item r=\"{v.R}\" g=\"{v.G}\" b=\"{v.B}\" a=\"{v.A}\" />", 1, "", true);
        }
        public override void WriteColourFArray(string id, ColourF[] arr)
        {
            WriteArray(id, arr, v => $"<Item r=\"{FloatUtil.ToString(v.Red)}\" g=\"{FloatUtil.ToString(v.Green)}\" b=\"{FloatUtil.ToString(v.Blue)}\" a=\"{FloatUtil.ToString(v.Alpha)}\" />", 1, "", true);
        }
        public override void WriteVector2Array(string id, Vector2[] arr)
        {
            WriteArray(id, arr, v => $"<Item x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" />", 1, "", true);
        }
        public override void WriteVector3Array(string id, Vector3[] arr)
        {
            WriteArray(id, arr, v => $"<Item x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" z=\"{FloatUtil.ToString(v.Z)}\" />", 1, "", true);
        }
        public override void WriteVector4Array(string id, Vector4[] arr)
        {
            WriteArray(id, arr, v => $"<Item x=\"{FloatUtil.ToString(v.X)}\" y=\"{FloatUtil.ToString(v.Y)}\" z=\"{FloatUtil.ToString(v.Z)}\" w=\"{FloatUtil.ToString(v.W)}\" />", 1, "", true);
        }
        public override void WriteMatrix3x4Array(string id, Matrix3x4[] arr)
        {
            WriteArray(id, arr, v => $"<Item>{string.Join(' ', FloatUtil.ToStrings(v.ToArray()))}</Item>", 1, "", true);
        }
        public override void WriteMatrix4x4Array(string id, Matrix4x4[] arr)
        {
            WriteArray(id, arr, v => $"<Item>{string.Join(' ', FloatUtil.ToStrings(v.ToArray()))}</Item>", 1, "", true);
        }
        public override void WriteJenkHashArray(string id, JenkHash[] arr)
        {
            var strs = (arr == null) ? null : new string[arr.Length];
            var cnt = arr?.Length ?? 0;
            for (int i = 0; i < cnt; i++)
            {
                strs[i] = arr[i].ToString();
            }
            WriteStrings(id, strs);
        }
        public override void WriteStructArray<T>(string id, T[] v)
        {
            if (v == null)
            {
                return;
            }
            if (v.Length == 0)
            {
                WriteElement($"<{id} />");
                return;
            }
            BeginNode(id);
            foreach (var i in v)
            {
                WriteStruct("Item", i);
            }
            EndNode(id);
        }
        public override void WriteNodeArray<T>(string id, T[] v, Func<T, string> typeFunc)
        {
            if (v == null)
            {
                return;
            }
            if (v.Length == 0)
            {
                WriteElement($"<{id} />");
                return;
            }
            BeginNode(id);
            var pn = CurrentNode;
            foreach (var i in v)
            {
                if (i == null)
                {
                    WriteElement("<Item type=\"null\" />");
                    continue;
                }

                //WriteNode("Item", i);
                CurrentNode = i;
                BeginNode("Item");
                if (typeFunc != null)
                {
                    var type = typeFunc(i);
                    WriteString("@type", type);
                }
                i.Write(this);
                EndNode("Item");
            }
            CurrentNode = pn;
            EndNode(id);
        }
        public override void WriteNodeArrays<T>(string id, T[][] v, Func<T, string> typeFunc = null)
        {
            if (v == null)
            {
                return;
            }
            if (v.Length == 0)
            {
                WriteElement($"<{id} />");
                return;
            }
            BeginNode(id);
            var pn = CurrentNode;
            foreach (var a in v)
            {
                if ((a == null) || (a.Length == 0))
                {
                    WriteElement($"<Item />");
                    continue;
                }
                BeginNode("Item");
                foreach (var i in a)
                {
                    if (i == null)
                    {
                        WriteElement("<Item type=\"null\" />");
                        continue;
                    }

                    //WriteNode("Item", i);
                    CurrentNode = i;
                    BeginNode("Item");
                    if (typeFunc != null)
                    {
                        var type = typeFunc(i);
                        WriteString("@type", type);
                    }
                    i.Write(this);
                    EndNode("Item");
                }
                EndNode("Item");
            }
            CurrentNode = pn;
            EndNode(id);
        }
        protected override void BeginNode(string id)
        {
            var i = ContextStack.Count;// string.IsNullOrEmpty(Context.ID) ? 0 : Context.Indent + 1;
            ContextStack.Push(Context);
            Context = new WriteContext()
            {
                Indent = i,
                Indent2 = i + 1,
                IndentStr2 = new string(' ', i + 1),
                ID = id,
                Attributes = GetBuilder(),
                Elements = GetBuilder(),
            };
        }
        protected override void EndNode(string id)
        {
            var atts = Context.Attributes?.ToString() ?? "";
            var eles = Context.Elements?.ToString() ?? "";
            ReturnBuilder(Context.Attributes);
            ReturnBuilder(Context.Elements);
            if (ContextStack.TryPop(out Context) == false)
            {
                throw new Exception("XmlMetaNodeWriter.EndNode broke!");
            }
            var ind = Context.IndentStr2;
            var ele = string.IsNullOrEmpty(eles) ?
                $"{ind}<{id}{atts} />{Environment.NewLine}" :
                $"{ind}<{id}{atts}>{Environment.NewLine}{eles}{ind}</{id}>{Environment.NewLine}";
            CurrentXml = ele;
            WriteElement(ele, false, false);
        }
    }


}
