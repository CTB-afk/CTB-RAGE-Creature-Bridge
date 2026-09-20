using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.Files
{
    [TC(typeof(EXP))] public class PsoFile : DataBagPack
    {
        public PsoDataSection DataSection { get; set; }
        public PsoDataMapSection DataMapSection { get; set; }
        public PsoSchemaSection SchemaSection { get; set; }
        public PsoSTRFSection STRFSection { get; set; }
        public PsoSTRSSection STRSSection { get; set; }
        public PsoPSIGSection PSIGSection { get; set; }
        public PsoSTRESection STRESection { get; set; }
        public PsoCHKSSection CHKSSection { get; set; }


        public PsoFile(Rpf7FileEntry file) : base(file)
        {
        }
        public PsoFile(string xml) : base(null)
        {
            Bag = DataBag2.FromXml(xml, Rpf7Schemas.PsoSchema);
        }

        public override void Load(byte[] data)
        {
            var e = FileInfo as Rpf7BinaryFileEntry;
            if (e == null) return;//PSO has to be a binary file entry, not a resource

            using (var ms = new MemoryStream(data))
            {
                var r = new DataReader(ms, DataEndianess.BigEndian);

                while (r.Position < r.Length)
                {
                    var identInt = r.ReadUInt32();
                    var ident = (PsoSection)identInt;
                    var length = r.ReadInt32();

                    r.Position -= 8;

                    var sectionData = r.ReadBytes(length);
                    var sectionStream = new MemoryStream(sectionData);
                    var sectionReader = new DataReader(sectionStream, DataEndianess.BigEndian);

                    switch (ident)
                    {
                        case PsoSection.PSIN:  //0x5053494E  "PSIN"  - ID / data section
                            DataSection = new PsoDataSection();
                            DataSection.Read(sectionReader);
                            break;
                        case PsoSection.PMAP:  //0x504D4150  "PMAP"  //data mapping
                            DataMapSection = new PsoDataMapSection();
                            DataMapSection.Read(sectionReader);
                            break;
                        case PsoSection.PSCH:  //0x50534348  "PSCH"  //schema
                            SchemaSection = new PsoSchemaSection();
                            SchemaSection.Read(sectionReader);
                            break;
                        case PsoSection.STRF:  //0x53545246  "STRF"  //paths/STRINGS  (folder strings?)
                            STRFSection = new PsoSTRFSection();
                            STRFSection.Read(sectionReader);
                            break;
                        case PsoSection.STRS:  //0x53545253  "STRS"  //names/strings  (DES_)
                            STRSSection = new PsoSTRSSection();
                            STRSSection.Read(sectionReader);
                            break;
                        case PsoSection.STRE:  //0x53545245  "STRE"  //probably encrypted strings.....
                            STRESection = new PsoSTRESection();
                            STRESection.Read(sectionReader);
                            break;
                        case PsoSection.PSIG:  //0x50534947  "PSIG"  //signature?
                            PSIGSection = new PsoPSIGSection();
                            PSIGSection.Read(sectionReader);
                            break;
                        case PsoSection.CHKS:  //0x43484B53  "CHKS"  //checksum?
                            CHKSSection = new PsoCHKSSection();
                            CHKSSection.Read(sectionReader);
                            break;
                        default:
                            break;
                    }
                }

            }

            Bag = ReadRootObject();
            if (Bag != null)
            {
                Bag.Owner = this;
            }


        }

        public override byte[] Save()
        {
            if (Bag != null)
            {
                WriteRootObject(Bag);
            }

            using (var ms = new MemoryStream())
            {
                var writer = new DataWriter(ms, DataEndianess.BigEndian);
                if (DataSection != null) DataSection.Write(writer);
                if (DataMapSection != null) DataMapSection.Write(writer);
                if (SchemaSection != null) SchemaSection.Write(writer);
                if (STRFSection != null) STRFSection.Write(writer);
                if (STRSSection != null) STRSSection.Write(writer);
                if (STRESection != null) STRESection.Write(writer);
                if (PSIGSection != null) PSIGSection.Write(writer);
                if (CHKSSection != null) CHKSSection.Write(writer);

                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);

                return buf;
            }
        }




        public DataBag2 ReadRootObject()
        {
            if (DataSection?.Data == null) return null;
            if (DataMapSection == null) return null;
            using (var ms = new MemoryStream(DataSection.Data))
            {
                var reader = new DataReader(ms, DataEndianess.BigEndian);
                var rootid = DataMapSection.RootId;
                var rootptr = new PsoPointer() { BlockId = rootid };
                var data = new byte[DataSection.Data.Length];
                return ReadObject(reader, data, rootptr);
            }
        }
        public DataBag2 ReadObject(DataReader r, byte[] data, PsoPointer p, DataSchemaClass cls = null)
        {
            var block = GetBlock(p.BlockId);
            if (block == null) return null;
            var offset = block.Offset + p.DataOffset;
            var type = block.NameHash;
            if (cls == null) cls = SchemaSection.GetClass(type);
            return ReadObject(r, cls, data, offset);
        }
        public DataBag2 ReadObject(DataReader r, DataSchemaClass cls, byte[] data, int offset)
        {
            if (cls?.Fields == null) return null;

            var bag = new DataBag2(cls, data, offset);


            for (int i = 0; i < cls.Fields.Length; i++)
            {
                var field = cls.Fields[i];
                var fn = field.Name;
                object obj = null;
                
                r.Position = offset + field.Offset;

                switch (field.DataType)
                {
                    case DataBagValueType.Object://pointer to an object
                        var optr = r.ReadObject<PsoPointer>();
                        if (optr.Pointer != 0)
                        {
                            var oobj = ReadObject(r, data, optr);
                            bag.SetObject(field.Name, oobj);
                        }
                        break;

                    case DataBagValueType.Struct://embedded struct
                        var ccls = SchemaSection.GetClass(field.TypeName);
                        if (ccls != null)
                        {
                            var cbag = ReadObject(r, ccls, data, offset + field.Offset);
                            bag.SetObject(field.Name, cbag);
                        }
                        else
                        { }
                        break;
                    
                    case DataBagValueType.Array:
                        if (field.ArraySize == 0)//value is a pointer
                        {
                            var arrinf = new PsoArray();
                            arrinf.Read(r);
                            if (arrinf.Pointer.Pointer != 0)
                            {
                                var ptr = arrinf.Pointer;
                                switch (field.ArrayType)
                                {
                                    case DataBagValueType.Struct://basic array of structs
                                        var scls = SchemaSection.GetClass(field.TypeName);
                                        var arr = new DataBag2[arrinf.Count];
                                        for (int j = 0; j < arr.Length; j++)
                                        {
                                            var o = ReadObject(r, data, ptr, scls);
                                            arr[j] = o;
                                            if (o == null)
                                            { }
                                            ptr.DataOffset += (int)o.Class.DataSize;
                                        }
                                        obj = arr;
                                        break;

                                    case DataBagValueType.Object://pointer array
                                        var ptrarr = ReadArray(r, arrinf, (rdr) => rdr.ReadObject<PsoPointer>());
                                        if (ptrarr != null)
                                        {
                                            var objarr = new DataBag2[ptrarr.Length];
                                            for (int j = 0; j < objarr.Length; j++)
                                            {
                                                var o = ReadObject(r, data, ptrarr[j]);
                                                objarr[j] = o;
                                            }
                                            obj = objarr;
                                        }
                                        else
                                        { }
                                        break;
                                    case DataBagValueType.String:
                                        var ptrarr2 = ReadArray(r, arrinf, (rdr) => rdr.ReadObject<PsoPointer>());
                                        if (ptrarr2 != null)
                                        {
                                            var strarr = new string[ptrarr2.Length];
                                            for (int j = 0; j < strarr.Length; j++)
                                            {
                                                var ptr2 = ptrarr2[j];
                                                var strblock = GetBlock(ptr2.BlockId);
                                                if (strblock != null)
                                                {
                                                    var stroffset = strblock.Offset + ptr2.DataOffset;
                                                    r.Position = stroffset;
                                                    strarr[j] = r.ReadString(true);
                                                }
                                                else
                                                { }

                                            }
                                            obj = strarr;
                                        }
                                        else
                                        { }
                                        break;
                                    case DataBagValueType.Char:
                                        var chararrs = ReadArray(r, arrinf, (rdr) => rdr.ReadObject<PsoArray>());
                                        if (chararrs != null)
                                        {
                                            var strarr = new string[chararrs.Length];
                                            for (int j = 0; j < strarr.Length; j++)
                                            {
                                                var arr2 = chararrs[j];
                                                var strblock = GetBlock(arr2.Pointer.BlockId);
                                                if (strblock != null)
                                                {
                                                    var stroffset = strblock.Offset + arr2.Pointer.DataOffset;
                                                    var strlen = arr2.Count;
                                                    r.Position = stroffset;
                                                    strarr[j] = r.ReadString(true);
                                                }
                                                else
                                                { }
                                            }
                                            obj = strarr;
                                        }
                                        else
                                        { }
                                        break;

                                    case DataBagValueType.Int32: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadInt32()); break;
                                    case DataBagValueType.UInt8: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadByte()); break;
                                    case DataBagValueType.UInt16: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadUInt16()); break;
                                    case DataBagValueType.UInt32: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadUInt32()); break;
                                    case DataBagValueType.Hash: obj = ReadArray<JenkHash>(r, arrinf, (rdr) => rdr.ReadUInt32()); break;
                                    case DataBagValueType.Enum32: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadUInt32()); break;
                                    case DataBagValueType.Float: obj = ReadArray(r, arrinf, (rdr) => rdr.ReadSingle()); break;


                                    default:
                                        break;
                                }
                            }
                        }
                        else //embedded array
                        {
                            switch (field.ArrayType)
                            {
                                case DataBagValueType.Struct:
                                    var scls = SchemaSection.GetClass(field.TypeName);
                                    if (scls != null)
                                    {
                                        var sarr = new DataBag2[field.ArraySize];
                                        var offs = offset + field.Offset;
                                        for (int j = 0; j < field.ArraySize; j++)
                                        {
                                            sarr[j] = ReadObject(r, scls, data, offs);
                                            offs += (int)scls.DataSize;
                                        }
                                        obj = sarr;
                                    }
                                    else
                                    { }
                                    break;
                                case DataBagValueType.Array://embedded array of arrays
                                    var acls = SchemaSection.GetClass(field.TypeName);
                                    if (acls != null)
                                    {
                                        var aarr = new DataBag2[field.ArraySize][];
                                        for (int j = 0; j < field.ArraySize; j++)
                                        {
                                            var arrinf = new PsoArray();
                                            arrinf.Read(r);
                                            var cpos = r.Position;
                                            if ((arrinf.Pointer.Pointer != 0) && (arrinf.Count > 0))
                                            {
                                                var blk2 = GetBlock(arrinf.Pointer.BlockId);
                                                if (blk2 != null)
                                                {
                                                    var arr2 = new DataBag2[arrinf.Count];
                                                    var offs = blk2.Offset + arrinf.Pointer.DataOffset;
                                                    for (int k = 0; k < arrinf.Count; k++)
                                                    {
                                                        arr2[k] = ReadObject(r, acls, data, offs);
                                                        offs += (int)acls.DataSize;
                                                    }
                                                    aarr[j] = arr2;
                                                }
                                            }
                                            r.Position = cpos;
                                        }
                                        obj = aarr;
                                    }
                                    else
                                    { }
                                    break;


                                case DataBagValueType.UInt8: bag.SetEmbeddedArray(fn, r.ReadArray((int)field.ArraySize, (rdr) => rdr.ReadByte())); break;
                                case DataBagValueType.UInt32: bag.SetEmbeddedArray(fn, r.ReadArray((int)field.ArraySize, (rdr) => rdr.ReadUInt32())); break;
                                case DataBagValueType.Boolean: bag.SetEmbeddedArray(fn, r.ReadArray((int)field.ArraySize, (rdr) => rdr.ReadBoolean())); break;
                                case DataBagValueType.Float: bag.SetEmbeddedArray(fn, r.ReadArray((int)field.ArraySize, (rdr) => rdr.ReadSingle())); break;
                                case DataBagValueType.Float4: bag.SetEmbeddedArray(fn, r.ReadArray((int)field.ArraySize, (rdr) => rdr.ReadVector4())); break;


                                default:
                                    break;
                            }
                        }
                        break;

                    case DataBagValueType.Lookup:
                        var x0 = r.ReadUInt16();
                        var x1 = r.ReadUInt16();
                        var x2 = r.ReadUInt32();

                        var xarrinf = new PsoArray();
                        if ((x0 != 0x100) && (x1 != 0))
                        {//nothing should hit here?
                            var c3 = r.ReadUInt16();
                            var c4 = r.ReadUInt16();
                            var u3 = r.ReadUInt32();
                            xarrinf.Pointer = r.ReadObject<PsoPointer>();
                            xarrinf.Count = x1;
                            xarrinf.Capacity = x1;
                        }
                        else
                        {
                            xarrinf.Read(r);
                        }
                        var xblk = GetBlock(xarrinf.Pointer.BlockId);
                        if (xblk != null)
                        {
                            var xcls = SchemaSection.GetClass(xblk.NameHash);
                            if (xcls != null)
                            {
                                var xoffs = xblk.Offset + xarrinf.Pointer.DataOffset;
                                var xarr = new DataBag2[xarrinf.Count];
                                for (int k = 0; k < xarrinf.Count; k++)
                                {
                                    xarr[k] = ReadObject(r, xcls, data, xoffs);
                                    xoffs += (int)xcls.DataSize;
                                }
                                obj = xarr;
                            }
                            else
                            { }
                        }
                        else
                        { }
                        break;

                    case DataBagValueType.String:
                        if (field.ArraySize == 0) //field is a pointer
                        {
                            var ptr = new PsoPointer();
                            ptr.Read(r);
                            if (ptr.Pointer != 0)
                            {
                                var strblock = GetBlock(ptr.BlockId);
                                if (strblock != null)
                                {
                                    var stroffset = strblock.Offset + ptr.DataOffset;
                                    r.Position = stroffset;
                                    var str = r.ReadString(true);
                                    bag.SetString(field.Name, str);
                                }
                                else
                                { }
                            }
                        }
                        else //string is embedded here
                        {
                            bag.SetString(field.Name, r.ReadString(true));
                        }
                        break;


                    case DataBagValueType.Boolean: bag.SetBoolean(fn, r.ReadByte() == 1); break;
                    case DataBagValueType.Int8: bag.SetInt8(fn, r.ReadSByte()); break;
                    case DataBagValueType.Int16: bag.SetInt16(fn, r.ReadInt16()); break;
                    case DataBagValueType.Int32: bag.SetInt32(fn, r.ReadInt32()); break;
                    case DataBagValueType.Int64: bag.SetInt64(fn, r.ReadInt64()); break;
                    case DataBagValueType.UInt8: bag.SetUInt8(fn, r.ReadByte()); break;
                    case DataBagValueType.UInt16: bag.SetUInt16(fn, r.ReadUInt16()); break;
                    case DataBagValueType.UInt32: bag.SetUInt32(fn, r.ReadUInt32()); break;
                    case DataBagValueType.UInt64: bag.SetUInt64(fn, r.ReadUInt64()); break;
                    case DataBagValueType.Float: bag.SetFloat(fn, r.ReadSingle()); break;
                    case DataBagValueType.Float2: bag.SetFloat2(fn, r.ReadVector2()); break;
                    case DataBagValueType.Float3: bag.SetFloat3(fn, r.ReadVector3()); break;
                    case DataBagValueType.Float4: bag.SetFloat4(fn, r.ReadVector4()); break;
                    case DataBagValueType.Hash: bag.SetHash(fn, r.ReadUInt32()); break;
                    case DataBagValueType.Flags32: bag.SetUInt32(fn, r.ReadUInt32()); break;
                    case DataBagValueType.Enum8: bag.SetUInt8(fn, r.ReadByte()); break;
                    case DataBagValueType.Enum16: bag.SetUInt16(fn, r.ReadUInt16()); break;
                    case DataBagValueType.Enum32: bag.SetUInt32(fn, r.ReadUInt32()); break;

                    default:
                        break;
                }
                if (obj != null)
                {
                    bag.SetObject(fn, obj);
                }

            }

            return bag;
        }




        public T[] ReadArray<T>(DataReader r, PsoArray arr, Func<DataReader, T> readFunc)
        {
            var ptr = arr.Pointer;
            if ((ptr.Pointer == 0) || (arr.Count == 0)) return null;
            var block = GetBlock(ptr.BlockId);
            if (block == null) return null;

            r.Position = block.Offset + ptr.DataOffset;
            var items = new T[arr.Count];
            for (int i = 0; i < arr.Count; i++)
            {
                items[i] = readFunc(r);
            }
            return items;
        }



        public PsoDataMappingEntry GetBlock(int id)
        {
            if (DataMapSection == null) return null;
            if (DataMapSection.Entries == null) return null;
            PsoDataMappingEntry block = null;
            var ind = id - 1;
            var blocks = DataMapSection.Entries;
            if ((ind >= 0) && (ind < blocks.Length))
            {
                block = blocks[ind];
            }
            return block;
        }



        public void WriteRootObject(DataBag2 bag)
        {

            using (var ms = new MemoryStream())
            {
                var writer = new PsoWriter(ms);
                writer.WriteObject(bag);

                var ds = writer.CreateDataSection();
                var ls = writer.CreateDataMapSection();
                var ss = writer.CreateSchemaSection();

                DataSection = ds;
                DataMapSection = ls;
                SchemaSection = ss;
                STRFSection = null;
                STRSSection = null;
                STRESection = null;
                PSIGSection = null;
                CHKSSection = null;

            }

        }



        public static DataBagValueType GetEngineType(PsoDataType t)
        {
            switch (t)
            {
                case PsoDataType.Bool: return DataBagValueType.Boolean;
                case PsoDataType.SByte: return DataBagValueType.Int8;
                case PsoDataType.UByte: return DataBagValueType.UInt8;
                case PsoDataType.SShort: return DataBagValueType.Int16;
                case PsoDataType.UShort: return DataBagValueType.UInt16;
                case PsoDataType.SInt: return DataBagValueType.Int32;
                case PsoDataType.UInt: return DataBagValueType.UInt32;
                case PsoDataType.Float: return DataBagValueType.Float;
                case PsoDataType.Float2: return DataBagValueType.Float2;
                case PsoDataType.Float3: return DataBagValueType.Float3;
                case PsoDataType.Float4: return DataBagValueType.Float4;
                case PsoDataType.String: return DataBagValueType.String;
                case PsoDataType.Structure: return DataBagValueType.Struct;
                case PsoDataType.Array: return DataBagValueType.Array;
                case PsoDataType.Enum: return DataBagValueType.Enum32;
                case PsoDataType.Flags: return DataBagValueType.Flags32;
                case PsoDataType.Map: return DataBagValueType.Lookup;
                case PsoDataType.Float3a: return DataBagValueType.Float3;
                case PsoDataType.Float4a: return DataBagValueType.Float4;
                case PsoDataType.HFloat: return DataBagValueType.UInt16;
                case PsoDataType.ULong: return DataBagValueType.UInt64;
                default: return DataBagValueType.None;
            }
        }

    }



    public enum PsoSection : uint
    {
        PSIN = 0x5053494E,
        PMAP = 0x504D4150,
        PSCH = 0x50534348,
        PSIG = 0x50534947,
        STRF = 0x53545246,
        STRS = 0x53545253,
        STRE = 0x53545245,
        CHKS = 0x43484B53,
    }

    public enum PsoDataType : byte
    {
        Bool = 0x00,
        SByte = 0x01,
        UByte = 0x02,
        SShort = 0x03,
        UShort = 0x04,
        SInt = 0x05,
        UInt = 0x06,
        Float = 0x07,
        Float2 = 0x08,
        Float3 = 0x09,
        Float4 = 0x0a,
        String = 0x0b,
        Structure = 0x0c,
        Array = 0x0d,
        Enum = 0x0e,
        Flags = 0x0f,
        Map = 0x10,
        Float3a = 0x14,
        Float4a = 0x15,
        HFloat = 0x1e,
        ULong = 0x20,
    }


    public class PsoWriter : DataWriter
    {
        public class Block
        {
            public JenkHash Type;
            public int Index;
            public int Length;
            public int Alignment;
            public int Position;
            public PsoWriter Writer = new PsoWriter(new MemoryStream());
            public List<object> Objects = new List<object>();
            public PsoPointer AddObject(object o, int length)
            {
                Align();
                var p = new PsoPointer();
                p.BlockIndex = Index;
                p.DataOffset = Length;
                Objects.Add(o);
                Length += length;
                return p;
            }
            private void Align()
            {
                if (Alignment == 0) return;
                Length += ((Alignment - (Length % Alignment)) % Alignment);
            }
            public byte[] GetData()
            {
                var data = new byte[Writer.Length];
                Writer.Position = 0;
                Writer.BaseStream.Read(data, 0, data.Length);
                return data;
            }
            public override string ToString()
            {
                return $"{Type} : {Length}";
            }
        }
        public List<Block> Blocks = new List<Block>();
        public int MaxBlockLength = 0xFFFFF;
        public Block GetBlock(JenkHash type)
        {
            foreach (var block in Blocks)
            {
                if ((block.Type == type) && (block.Length < MaxBlockLength)) return block;
            }
            var b = new Block();
            b.Type = type;
            b.Index = Blocks.Count;
            b.Alignment = (type < 8u) ? 0 : 8;
            Blocks.Add(b);
            return b;
        }
        public HashSet<PsoStructureInfo> Structs = new HashSet<PsoStructureInfo>();
        public HashSet<PsoEnumInfo> Enums = new HashSet<PsoEnumInfo>();
        private void AddStruct(PsoStructureInfo s)
        {
            if (s == null) return;
            if (Structs.Contains(s)) return;
            Structs.Add(s);
            if (s.Fields == null) return;
            if (s.Schema == null) return;
            foreach (var f in s.Fields)
            {
                if (f.TypeName == 0) continue;
                switch (f.DataType)
                {
                    case DataBagValueType.Enum8:
                    case DataBagValueType.Enum16:
                    case DataBagValueType.Enum32:
                    case DataBagValueType.Flags32:
                        var enu = s.Schema.GetEnum(f.TypeName) as PsoEnumInfo;
                        Enums.Add(enu);
                        break;
                    case DataBagValueType.Struct:
                    case DataBagValueType.Lookup:
                        var sub = s.Schema.GetClass(f.TypeName) as PsoStructureInfo;
                        AddStruct(sub);
                        break;
                    case DataBagValueType.Array:
                        if (f.ArraySize > 0)
                        {
                            var sub2 = s.Schema.GetClass(f.TypeName) as PsoStructureInfo;
                            AddStruct(sub2);
                        }
                        break;
                    case DataBagValueType.Object:
                        break;
                }
            }
        }

        public PsoWriter(Stream output) : base(output, DataEndianess.BigEndian)
        {
        }


        public PsoPointer WriteObject(DataBag2 bag)
        {
            var p = new PsoPointer();
            if (bag == null) return p;
            var cls = bag.Class;
            if (cls == null) return p;

            var block = GetBlock(cls.Name);
            p = block.AddObject(bag, (int)cls.DataSize);

            var w = block.Writer;
            w.Position = p.DataOffset;

            WriteFields(bag, w);

            if ((w.Position - p.DataOffset) != cls.DataSize)
            { }//something went wrong?

            return p;
        }
        private void WriteFields(DataBag2 bag, PsoWriter w)
        {
            if (bag == null) return;
            var cls = bag.Class;
            if (cls == null) return;
            var fields = cls.Fields;
            if (fields == null) return;
            var psocls = cls as PsoStructureInfo;
            var psoentries = psocls?.Entries;

            if (psocls != null) AddStruct(psocls);

            var offset = w.Position;

            foreach (var field in fields)
            {
                var foff = offset + field.Offset;
                w.Position = foff;

                var fn = field.Name;

                switch (field.DataType)
                {
                    case DataBagValueType.Object:
                        var oobj = bag.GetBag(fn);
                        var optr = WriteObject(oobj);
                        w.Position = foff;
                        w.WriteObject(optr);
                        break;
                    case DataBagValueType.Struct:
                        var sobj = bag.GetBag(fn);
                        WriteFields(sobj, w);
                        break;
                    case DataBagValueType.Array:
                        if (field.ArraySize == 0)//value is a pointer
                        {
                            var aptr = new PsoArray();
                            var psoentry = psocls?.FindEntry(fn);
                            var psoarrid = (psoentry?.ReferenceKey ?? 0) & 0xFFFF;
                            var psoarrtyp = psocls?.Entries[(psoarrid < psocls.Entries.Length) ? psoarrid : 0];
                            var psoarrtypid = psoarrtyp?.DataType ?? PsoDataType.UInt;
                            switch (field.ArrayType)
                            {
                                case DataBagValueType.Struct://basic array of structs
                                    var sarr = bag.GetArray<DataBag2>(fn);
                                    var sarrlen = (sarr?.Length ?? 0);
                                    var sarr0 = (sarrlen > 0) ? sarr[0] : null;
                                    var sarr0cls = sarr0?.Class;
                                    var sarr0len = (sarr0cls?.DataSize ?? 0);
                                    if (sarr0len > 0)
                                    {
                                        var blk = GetBlock(sarr0cls.Name);
                                        var ptr = blk.AddObject(sarr, sarrlen * (int)sarr0len);
                                        var bw = blk.Writer;
                                        for (int i = 0; i < sarr.Length; i++)
                                        {
                                            bw.Position = ptr.DataOffset + (sarr0len * i);
                                            WriteFields(sarr[i], bw);
                                        }
                                        aptr.Pointer = ptr;
                                        aptr.Count = (ushort)sarrlen;
                                        aptr.Capacity = aptr.Count;
                                    }
                                    break;
                                case DataBagValueType.Object://pointer array
                                    var oarr = bag.GetArray<DataBag2>(fn);
                                    var oarrlen = (oarr?.Length ?? 0);
                                    if (oarrlen > 0)
                                    {
                                        var ptrarr = new PsoPointer[oarrlen];
                                        var pblk = GetBlock(12);//12 is PSO magic number for a pointer
                                        var ptr = pblk.AddObject(ptrarr, oarrlen * 8);
                                        var pw = pblk.Writer;
                                        for (int i = 0; i < oarrlen; i++)
                                        {
                                            var obj = oarr[i];
                                            ptrarr[i] = WriteObject(obj);
                                            pw.Position = ptr.DataOffset + (i * 8);
                                            pw.WriteObject(ptrarr[i]);
                                        }
                                        aptr.Pointer = ptr;
                                        aptr.Count = (ushort)oarrlen;
                                        aptr.Capacity = aptr.Count;
                                    }
                                    break;

                                case DataBagValueType.Int8: aptr = WriteArray(bag.GetArray<sbyte>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.Int32: aptr = WriteArray(bag.GetArray<int>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.UInt8: aptr = WriteArray(bag.GetArray<byte>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.UInt16: aptr = WriteArray(bag.GetArray<ushort>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.UInt32: aptr = WriteArray(bag.GetArray<uint>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.UInt64: aptr = WriteArray(bag.GetArray<ulong>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.Hash: aptr = WriteArray(bag.GetArray<JenkHash>(fn), (wtr, v) => wtr.Write(v), psoentry, PsoDataType.UInt); break;
                                case DataBagValueType.Enum32: aptr = WriteArray(bag.GetArray<uint>(fn), (wtr, v) => wtr.Write(v), psoentry, PsoDataType.UInt); break;
                                case DataBagValueType.Float: aptr = WriteArray(bag.GetArray<float>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.Float2: aptr = WriteArray(bag.GetArray<Vector2>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.Float4: aptr = WriteArray(bag.GetArray<Vector4>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;
                                case DataBagValueType.Boolean: aptr = WriteArray(bag.GetArray<bool>(fn), (wtr, v) => wtr.Write(v), psoentry, psoarrtypid); break;

                                default:
                                    break;
                            }
                            w.Position = foff;
                            w.WriteObject(aptr);
                        }
                        else //embedded array
                        {
                            switch (field.ArrayType)
                            {
                                case DataBagValueType.Struct:
                                    var sarr = bag.GetArray<DataBag2>(fn);
                                    if ((sarr != null) && (sarr.Length > 0))
                                    {
                                        var ssiz = sarr[0]?.Class?.DataSize ?? 0;
                                        if (ssiz > 0)
                                        {
                                            for (int i = 0; i < sarr.Length; i++)
                                            {
                                                w.Position = foff + (i * ssiz);
                                                WriteFields(sarr[i], w);
                                            }
                                        }
                                        else
                                        { }
                                    }
                                    break;
                                case DataBagValueType.Array:
                                    var dtype = DataBagValueType.Struct;
                                    if (field.TypeName < 0x25)
                                    {
                                        dtype = (DataBagValueType)(uint)field.TypeName;
                                    }
                                    if (dtype == DataBagValueType.Struct)
                                    {
                                        var aarr = bag.GetArray<DataBag2[]>(fn);
                                        if (aarr != null)
                                        {
                                            for (int i = 0; i < aarr.Length; i++)
                                            {
                                                var aptr = new PsoArray();
                                                var arr = aarr[i];
                                                if ((arr != null) && (arr.Length > 0))
                                                {
                                                    var sarr0 = arr[0];
                                                    var sarr0cls = sarr0?.Class;
                                                    var sarr0len = (sarr0cls?.DataSize ?? 0);
                                                    if (sarr0len > 0)
                                                    {
                                                        var blk = GetBlock(sarr0cls.Name);
                                                        var ptr = blk.AddObject(arr, arr.Length * (int)sarr0len);
                                                        var bw = blk.Writer;
                                                        for (int j = 0; j < arr.Length; j++)
                                                        {
                                                            bw.Position = ptr.DataOffset + (sarr0len * j);
                                                            WriteFields(arr[j], bw);
                                                        }
                                                        aptr.Pointer = ptr;
                                                        aptr.Count = (ushort)arr.Length;
                                                        aptr.Capacity = aptr.Count;
                                                    }
                                                    else
                                                    { }
                                                }
                                                w.Position = foff + (i * 16);
                                                w.WriteObject(aptr);
                                            }
                                        }
                                    }
                                    else if (dtype == DataBagValueType.Hash)
                                    {
                                        var aarr = bag.GetArray<JenkHash[]>(fn);
                                        if (aarr != null)
                                        {
                                            for (int i = 0; i < aarr.Length; i++)
                                            {
                                                var aptr = new PsoArray();
                                                var arr = aarr[i];
                                                if ((arr != null) && (arr.Length > 0))
                                                {
                                                    var blk = GetBlock(6);//uint/hash data type ID
                                                    var bptr = blk.AddObject(arr, arr.Length * 4);
                                                    var bw = blk.Writer;
                                                    bw.Position = bptr.DataOffset;
                                                    bw.WriteArray(arr, (wtr, v) => wtr.Write(v));
                                                    aptr.Pointer = bptr;
                                                    aptr.Count = (ushort)arr.Length;
                                                    aptr.Capacity = aptr.Count;
                                                }
                                                w.Position = foff + (i * 16);
                                                w.WriteObject(aptr);
                                            }
                                        }
                                    }
                                    else
                                    { }
                                    break;

                                case DataBagValueType.UInt8: w.WriteArray(bag.GetEmbeddedArray<byte>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.UInt16: w.WriteArray(bag.GetEmbeddedArray<ushort>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.UInt32: w.WriteArray(bag.GetEmbeddedArray<uint>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.UInt64: w.WriteArray(bag.GetEmbeddedArray<ulong>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.Hash: w.WriteArray(bag.GetEmbeddedArray<JenkHash>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.Boolean: w.WriteArray(bag.GetEmbeddedArray<bool>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.Float: w.WriteArray(bag.GetEmbeddedArray<float>(fn), (wtr, v) => wtr.Write(v)); break;
                                case DataBagValueType.Float4: w.WriteArray(bag.GetEmbeddedArray<Vector4>(fn), (wtr, v) => wtr.Write(v)); break;

                                default:
                                    break;
                            }

                        }
                        break;

                    case DataBagValueType.Lookup:
                        var luinf = new PsoLookup();
                        var larr = bag.GetArray<DataBag2>(fn);
                        if ((larr != null) && (larr.Length > 0))
                        {
                            var kvp0 = larr[0];
                            var kvpcls = kvp0?.Class;
                            var lcls = GetLookupClass(psocls, field, kvpcls);
                            var lblk = GetBlock(lcls.Name);
                            var lsiz = (int)lcls.DataSize;
                            var lptr = lblk.AddObject(larr, lsiz * larr.Length);
                            var lw = lblk.Writer;
                            for (int i = 0; i < larr.Length; i++)
                            {
                                var icls = GetLookupClass(psocls, field, larr[i].Class);
                                if (icls != lcls)
                                { }
                                lw.Position = lptr.DataOffset + (lsiz * i);
                                var lv = GetLookupValue(larr[i], lcls);
                                WriteFields(lv, lw);
                            }
                            luinf.Pointer = lptr;
                            luinf.Count = (ushort)larr.Length;
                            luinf.Capacity = luinf.Count;
                            AddStruct(lcls);
                        }
                        luinf.Unk1 = 0x01000000;
                        w.Position = foff;
                        w.WriteObject(luinf);
                        break;

                    case DataBagValueType.String:
                        var str = bag.GetString(fn);
                        if (field.ArraySize == 0) //field is a pointer
                        {
                            var ptr = new PsoPointer();
                            var strblk = GetBlock(1);//strings seem to use block ID 1 (sbyte?)
                            var strdat = Encoding.UTF8.GetBytes(str ?? "");
                            var strlen = strdat.Length;
                            if (strlen > 0)
                            {
                                ptr = strblk.AddObject(str, strlen + 1);
                                var bw = strblk.Writer;
                                bw.Position = ptr.DataOffset;
                                bw.WriteStringNullTerminated(str);
                            }
                            w.Position = foff;
                            w.WriteObject(ptr);
                        }
                        else //string is embedded here
                        {
                            w.WriteStringNullTerminated(str ?? "");
                        }
                        break;

                    case DataBagValueType.Boolean: w.Write(bag.GetBoolean(fn)); break;
                    case DataBagValueType.Int8: w.Write(bag.GetInt8(fn)); break;
                    case DataBagValueType.Int16: w.Write(bag.GetInt16(fn)); break;
                    case DataBagValueType.Int32: w.Write(bag.GetInt32(fn)); break;
                    case DataBagValueType.Int64: w.Write(bag.GetInt64(fn)); break;
                    case DataBagValueType.UInt8: w.Write(bag.GetUInt8(fn)); break;
                    case DataBagValueType.UInt16: w.Write(bag.GetUInt16(fn)); break;
                    case DataBagValueType.UInt32: w.Write(bag.GetUInt32(fn)); break;
                    case DataBagValueType.UInt64: w.Write(bag.GetUInt64(fn)); break;
                    case DataBagValueType.Float: w.Write(bag.GetFloat(fn)); break;
                    case DataBagValueType.Float2: w.Write(bag.GetFloat2(fn)); break;
                    case DataBagValueType.Float3: w.Write(bag.GetFloat3(fn)); break;
                    case DataBagValueType.Float4: w.Write(bag.GetFloat4(fn)); break;
                    case DataBagValueType.Hash: w.Write(bag.GetHash(fn)); break;
                    case DataBagValueType.Enum8: w.Write(bag.GetUInt8(fn)); break;
                    case DataBagValueType.Enum16: w.Write(bag.GetUInt16(fn)); break;
                    case DataBagValueType.Enum32: w.Write(bag.GetUInt32(fn)); break;
                    case DataBagValueType.Flags32: w.Write(bag.GetUInt32(fn)); break;
                    case DataBagValueType.Float4x4: w.Write(bag.GetFloat4x4(fn)); break;

                    default:
                        break;

                }
            }

        }

        public PsoArray WriteArray<T>(T[] items, Action<DataWriter, T> writeFunc, PsoStructureEntryInfo entry, PsoDataType dataType) where T : unmanaged
        {
            if (items == null) return new PsoArray();
            if (items.Length == 0) return new PsoArray();

            var typeid = (uint)dataType;
            //if ((typeid == 0) && (entry != null))
            //{
            //    typeid = (uint)entry.DataType;
            //}

            var arr = new PsoArray();
            var blk = GetBlock(typeid);
            var tsiz = System.Runtime.InteropServices.Marshal.SizeOf<T>();
            if (dataType == PsoDataType.Bool)
            {
                tsiz = 1;
            }
            var bsiz = tsiz * items.Length;
            arr.Pointer = blk.AddObject(items, bsiz);
            arr.Count = (ushort)items.Length;
            arr.Capacity = arr.Count;
            var w = blk.Writer;
            w.Position = arr.Pointer.DataOffset;
            w.WriteArray(items, writeFunc);
            if ((w.Position - arr.Pointer.DataOffset) != bsiz)
            { }
            return arr;
        }



        private Dictionary<DataSchemaField, PsoStructureInfo> LookupClasses = new Dictionary<DataSchemaField, PsoStructureInfo>();
        private PsoStructureInfo GetLookupClass(PsoStructureInfo psocls, DataSchemaField field, DataSchemaClass kvpcls)
        {
            //NOTE: copied from RDR2 version - not all types used in GTAV
            if (kvpcls == null) return null;
            var kfld = kvpcls.GetField(0x6098A50E);//"Key"
            var ifld = kvpcls.GetField(0x063FA3F2);//"Item"
            if (kfld == null) return null;
            if (ifld == null) return null;
            var schema = psocls.Schema;

            if ((ifld.DataType == DataBagValueType.Object) && (field.TypeName != 0))//XML imports these as object field, but should be embedded struct
            {
                ifld.DataType = DataBagValueType.Struct;
                if (ifld.TypeName != field.TypeName)
                { }
            }

            if (LookupClasses.TryGetValue(field, out var excls)) return excls;

            var nameHash = (JenkHash)(0x100);
            foreach (var kvp in LookupClasses)
            {
                var cname = kvp.Value.Name;
                if (cname >= nameHash)
                {
                    nameHash = cname + 1;
                }
            }

            var kent = new PsoStructureEntryInfo(0x6098A50E, PsoDataType.String, 0, 0, 0);//"Key"
            var ient = new PsoStructureEntryInfo(0x063FA3F2, PsoDataType.Structure, 8, 0, 0);//"Item"
            var slen = 16u;

            var i32 = false;

            switch (kfld.DataType)
            {
                case DataBagValueType.Hash: kent.DataType = PsoDataType.String; kent.Unk_5h = 7; break;//unk sometimes 8?
                case DataBagValueType.Int16: kent.DataType = PsoDataType.SShort; break;
                case DataBagValueType.Enum32: kent.DataType = PsoDataType.Enum; kent.Unk_5h = 1; kent.ReferenceKey = kfld.TypeName; break;
                case DataBagValueType.UInt32: kent.DataType = PsoDataType.UInt; break;
                default:
                    break;
            }
            switch (ifld.DataType)
            {
                case DataBagValueType.Hash: ient.DataType = PsoDataType.String; ient.Unk_5h = 7; i32 = true; break;
                case DataBagValueType.Float: ient.DataType = PsoDataType.Float; i32 = true; break;
                case DataBagValueType.Enum32: ient.DataType = PsoDataType.Enum; ient.Unk_5h = 1; ient.ReferenceKey = ifld.TypeName; i32 = true; break;
                case DataBagValueType.String: ient.DataType = PsoDataType.String; ient.Unk_5h = 3; break;
                case DataBagValueType.UInt32: ient.DataType = PsoDataType.UInt; i32 = true; break;
                case DataBagValueType.Object: ient.DataType = PsoDataType.Structure; ient.Unk_5h = 3; break;
                case DataBagValueType.Struct:
                    ient.DataType = PsoDataType.Structure; ient.ReferenceKey = ifld.TypeName;
                    var scls = schema?.GetClass(ifld.TypeName);
                    if (scls != null)
                    {
                        slen = 8 + scls.DataSize;
                    }
                    else
                    {
                        slen = 32;
                        switch (ifld.TypeName)
                        {
                            case 0x23ffda05:
                            case 0x0f55412f:
                                break;
                            default:
                                break;
                        }
                    }
                    break;
                case DataBagValueType.Flags32:
                    ient.DataType = PsoDataType.Flags; i32 = true;
                    //low 16bits: index of enum in parent entries, high 16 bits: ???
                    var frhi = 0x18u;//this always seems to be 0x18 - what is it?
                    var frlo = 0u;
                    var ffound = false;
                    for (uint i = 0; i < psocls.Entries.Length; i++)
                    {
                        var fentry = psocls.Entries[i];
                        if (fentry.ReferenceKey == ifld.TypeName)
                        {
                            frlo = i;
                            ffound = true;
                            break;
                        }
                    }
                    if (ffound == false)
                    { }
                    ient.ReferenceKey = (frhi << 16) + (frlo & 0xFFFF);
                    break;
                case DataBagValueType.Float4:
                    ient.DataType = PsoDataType.Float4;//but check for other Float4 types...
                    if (ifld.TypeName != 0) ient.DataType = (PsoDataType)(uint)ifld.TypeName;//hopefully this is ok
                    ient.Offset = 16;//also check alignment...
                    slen = 32;
                    break;
                case DataBagValueType.Array:
                    ient.DataType = PsoDataType.Array;
                    //low 16bits: index of array type in parent entries
                    var arlo = 0u;
                    var afound = false;
                    for (uint i = 0; i < psocls.Entries.Length; i++)
                    {
                        var fentry = psocls.Entries[i];
                        if (fentry.ReferenceKey == ifld.TypeName)
                        {
                            arlo = i;
                            afound = true;
                            break;
                        }
                    }
                    if (afound == false)
                    { }
                    ient.ReferenceKey = (arlo & 0xFFFF);
                    slen = 24;
                    break;
                default:
                    break;
            }

            var ismapmap = (ifld.TypeName == (uint)PsoDataType.Map);
            if (ismapmap)
            {
            }


            if (i32)
            {
                ient.Offset = 4;
                slen = 8;
            }


            foreach (var kvp in LookupClasses)
            {
                var lcls = kvp.Value;
                var lk = lcls.Entries[0];
                var li = lcls.Entries[1];
                if ((lk.DataType == kent.DataType) &&
                    (lk.ReferenceKey == kent.ReferenceKey) &&
                    (li.DataType == ient.DataType) &&
                    (li.ReferenceKey == ient.ReferenceKey))
                {
                    LookupClasses[field] = lcls;
                    return lcls;
                }
            }



            var cls = new PsoStructureInfo(nameHash, 2, slen, kent, ient);
            cls.BuildFieldsLookup(psocls.Schema);

            LookupClasses[field] = cls;
            return cls;
        }
        private DataBag2 GetLookupValue(DataBag2 orig, PsoStructureInfo newcls)
        {
            //NOTE: copied from RDR2 version - not all types used in GTAV
            if (newcls == null) return null;
            var kfld = newcls.GetField(0x6098A50E);//"Key"
            var ifld = newcls.GetField(0x063FA3F2);//"Item"

            var bag = new DataBag2(newcls);

            switch (kfld.DataType)
            {
                case DataBagValueType.Hash: bag.SetHash(0x6098A50E, orig.GetHash(0x6098A50E)); break;
                case DataBagValueType.Int16: bag.SetInt16(0x6098A50E, orig.GetInt16(0x6098A50E)); break;
                case DataBagValueType.Enum32: bag.SetUInt32(0x6098A50E, orig.GetUInt32(0x6098A50E)); break;
                case DataBagValueType.UInt32: bag.SetUInt32(0x6098A50E, orig.GetUInt32(0x6098A50E)); break;
                default:
                    break;
            }
            switch (ifld.DataType)
            {
                case DataBagValueType.Hash: bag.SetHash(0x063FA3F2, orig.GetHash(0x063FA3F2)); break;
                case DataBagValueType.Float: bag.SetFloat(0x063FA3F2, orig.GetFloat(0x063FA3F2)); break;
                case DataBagValueType.Float4: bag.SetFloat4(0x063FA3F2, orig.GetFloat4(0x063FA3F2)); break;
                case DataBagValueType.Enum32: bag.SetUInt32(0x063FA3F2, orig.GetUInt32(0x063FA3F2)); break;
                case DataBagValueType.Flags32: bag.SetUInt32(0x063FA3F2, orig.GetUInt32(0x063FA3F2)); break;
                case DataBagValueType.String: bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2)); break;
                case DataBagValueType.UInt32: bag.SetUInt32(0x063FA3F2, orig.GetUInt32(0x063FA3F2)); break;
                case DataBagValueType.Object: bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2)); break;
                case DataBagValueType.Struct: bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2)); break;
                case DataBagValueType.Array: bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2)); break;
                default:
                    break;
            }

            return bag;
        }




        public PsoDataSection CreateDataSection()
        {
            var ds = new PsoDataSection();
            var align = 16;
            using (var w = new DataWriter(new MemoryStream()))
            {
                w.Position = 16;//data section data also includes space for the identifier and length
                foreach (var block in Blocks)
                {
                    block.Position = (int)w.Position;
                    var blockdata = block.GetData();
                    w.Write(blockdata);
                    w.Position += ((align - (w.Position % align)) % align);
                }
                var data = new byte[w.Position];
                w.BaseStream.Position = 0;
                w.BaseStream.Read(data, 0, data.Length);
                ds.Data = data;
            }
            return ds;
        }
        public PsoDataMapSection CreateDataMapSection()
        {
            var dms = new PsoDataMapSection();
            var entries = new List<PsoDataMappingEntry>();
            foreach (var block in Blocks)
            {
                var entry = new PsoDataMappingEntry();
                entry.NameHash = block.Type;
                entry.Offset = block.Position;
                entry.Length = block.Length;
                entries.Add(entry);
            }
            dms.Entries = entries.ToArray();
            dms.RootId = 1;//we're always putting the root block first - maybe future block reordering
            return dms;
        }
        public PsoSchemaSection CreateSchemaSection()
        {
            var ss = new PsoSchemaSection();
            var entries = new List<PsoElementInfo>();
            foreach (var structInfo in Structs)
            {
                if (structInfo == null) continue;
                entries.Add(structInfo);
            }
            foreach (var enumInfo in Enums)
            {
                if (enumInfo == null) continue;
                entries.Add(enumInfo);
            }
            ss.Entries = entries.ToArray();
            return ss;
        }

    }



    [TC(typeof(EXP))] public class PsoDataSection
    {
        public uint Ident { get; set; } = 0x5053494E;
        public int Length { get; private set; }
        public byte[] Data { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadUInt32();
            Length = reader.ReadInt32();
            reader.Position -= 8;
            Data = reader.ReadBytes(Length);
        }
        public void Write(DataWriter writer)
        {
            Length = Data.Length;

            writer.Write(Data);
            writer.Position -= Length;
            writer.Write(Ident);
            writer.Write((uint)(Length));
            writer.Position += Length - 8;
        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoDataMapSection
    {
        public int Ident { get; set; } = 0x504D4150;
        public int Length { get; private set; }
        public int RootId { get; set; }
        public short EntriesCount { get; private set; }
        public short Unknown_Eh { get; set; } = 0x7070;
        public PsoDataMappingEntry[] Entries { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();
            RootId = reader.ReadInt32();
            EntriesCount = reader.ReadInt16();
            Unknown_Eh = reader.ReadInt16();

            if (EntriesCount <= 0) //any other way to know which version?
            {
                EntriesCount = reader.ReadInt16();
                var unk1 = reader.ReadInt16();
                var unk2 = reader.ReadInt16();
                var unk3 = reader.ReadInt16();
            }

            Entries = new PsoDataMappingEntry[EntriesCount];
            for (int i = 0; i < EntriesCount; i++)
            {
                var entry = new PsoDataMappingEntry();
                entry.Read(reader);
                Entries[i] = entry;
            }
        }
        public void Write(DataWriter writer)
        {
            // update...
            EntriesCount = (short)Entries.Length;
            Length = 16 + EntriesCount * 16;

            writer.Write(Ident);
            writer.Write(Length);
            writer.Write(RootId);
            writer.Write(EntriesCount);
            writer.Write(Unknown_Eh);
            foreach (var entry in Entries)
            {
                entry.Write(writer);
            }
        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + EntriesCount.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoDataMappingEntry
    {
        public JenkHash NameHash { get; set; }
        public int Offset { get; set; }
        public int Unknown_8h { get; set; } = 0x00000000;
        public int Length { get; set; }

        public void Read(DataReader reader)
        {
            NameHash = reader.ReadUInt32();
            Offset = reader.ReadInt32();
            Unknown_8h = reader.ReadInt32();
            Length = reader.ReadInt32();
        }

        public void Write(DataWriter writer)
        {
            writer.Write((uint)NameHash);
            writer.Write(Offset);
            writer.Write(Unknown_8h);
            writer.Write(Length);
        }

        public override string ToString()
        {
            return NameHash.ToString() + ": " + Offset.ToString() + ": " + Length.ToString();
        }
    }


    [TC(typeof(EXP))] public class PsoSchemaSection : DataSchema
    {
        public int Ident { get; private set; } = 0x50534348;
        public int Length { get; set; }
        public uint Count { get; set; }

        public PsoElementIndexInfo[] EntriesIdx { get; set; }
        public PsoElementInfo[] Entries { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();
            Count = reader.ReadUInt32();

            EntriesIdx = new PsoElementIndexInfo[Count];
            for (int i = 0; i < Count; i++)
            {
                var entry = new PsoElementIndexInfo();
                entry.Read(reader);
                EntriesIdx[i] = entry;
            }

            Entries = new PsoElementInfo[Count];
            int scount = 0;
            int ecount = 0;
            for (int i = 0; i < Count; i++)
            {
                reader.Position = EntriesIdx[i].Offset;
                var type = reader.ReadByte();

                reader.Position = EntriesIdx[i].Offset;
                if (type == 0)
                {
                    var entry = new PsoStructureInfo();
                    entry.IndexInfo = EntriesIdx[i];
                    entry.Read(reader);
                    Entries[i] = entry;
                    scount++;
                }
                else if (type == 1)
                {
                    var entry = new PsoEnumInfo();
                    entry.IndexInfo = EntriesIdx[i];
                    entry.Read(reader);
                    Entries[i] = entry;
                    ecount++;
                }
                else
                    throw new Exception("unknown type!");
            }

            BuildLookupsFromEntries(scount, ecount);

        }
        public void Write(DataWriter writer)
        {
            Count = (uint)Entries.Length;
            EntriesIdx = new PsoElementIndexInfo[Entries.Length];

            var entriesStream = new MemoryStream();
            var entriesWriter = new DataWriter(entriesStream, DataEndianess.BigEndian);
            for (int i = 0; i < Entries.Length; i++)
            {
                EntriesIdx[i] = Entries[i].IndexInfo;
                EntriesIdx[i].Offset = 12 + 8 * Entries.Length + (int)entriesWriter.Position;
                Entries[i].Write(entriesWriter);
            }

            var indexStream = new MemoryStream();
            var indexWriter = new DataWriter(indexStream, DataEndianess.BigEndian);
            foreach (var entry in EntriesIdx)
            {
                entry.Write(indexWriter);
            }

            Length = (int)(12 + entriesStream.Length + indexStream.Length);


            writer.Write(Ident);
            writer.Write(Length);
            writer.Write(Count);

            // write entries index data
            var buf1 = new byte[indexStream.Length];
            indexStream.Position = 0;
            indexStream.Read(buf1, 0, buf1.Length);
            writer.Write(buf1);

            // write entries data
            var buf2 = new byte[entriesStream.Length];
            entriesStream.Position = 0;
            entriesStream.Read(buf2, 0, buf2.Length);
            writer.Write(buf2);


        }


        public void BuildLookupsFromEntries(int scount, int ecount)
        {
            if (scount > 0) Classes = new Dictionary<uint, DataSchemaClass>();
            if (ecount > 0) Enums = new Dictionary<uint, DataSchemaEnum>();

            foreach (var entry in Entries)
            {
                if (entry is PsoStructureInfo c)
                {
                    c.BuildFieldsLookup(this);
                    Classes[c.Name] = c;
                }
                else if (entry is PsoEnumInfo e)
                {
                    Enums[e.Name] = e;
                }
            }
            //BuildLookups(classes, enums);
        }


        public override string ToString()
        {
            return Ident.ToString() + ": " + Count.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoElementIndexInfo
    {
        public JenkHash Name { get; set; }
        public int Offset { get; set; }

        public void Read(DataReader reader)
        {
            Name = reader.ReadUInt32();
            Offset = reader.ReadInt32();
        }
        public void Write(DataWriter writer)
        {
            writer.Write((uint)Name);
            writer.Write(Offset);
        }

        public override string ToString()
        {
            return Name.ToString() + ": " + Offset.ToString();
        }
    }

    [TC(typeof(EXP))] public interface PsoElementInfo
    {
        PsoElementIndexInfo IndexInfo { get; set; }
        void Read(DataReader reader);
        void Write(DataWriter writer);
    }

    [TC(typeof(EXP))] public class PsoStructureInfo : DataSchemaClass, PsoElementInfo
    {
        public PsoElementIndexInfo IndexInfo { get; set; }
        public byte Type { get; set; } = 0;
        public short EntriesCount { get; private set; }
        public byte Unk { get; set; }
        //public int DataSize { get; set; } //inherited from DataSchemaClass
        public uint Unk_Ch { get; set; } = 0x00000000;
        public PsoStructureEntryInfo[] Entries { get; set; }

        public PsoStructureInfo()
        { }
        public PsoStructureInfo(JenkHash nameHash, byte unk, uint length, params PsoStructureEntryInfo[] entries)
        {
            IndexInfo = new PsoElementIndexInfo();
            IndexInfo.Name = nameHash;
            IndexInfo.Offset = 0; //this will get updated when saving

            Type = 0;
            EntriesCount = (short)(entries?.Length ?? 0);
            Unk = unk;
            DataSize = length;
            Unk_Ch = 0;
            Entries = entries;

            BuildFieldsFromEntries();
        }

        public void Read(DataReader reader)
        {
            uint x = reader.ReadUInt32();
            Type = (byte)((x & 0xFF000000) >> 24);
            EntriesCount = (short)(x & 0xFFFF);
            Unk = (byte)((x & 0x00FF0000) >> 16);
            DataSize = reader.ReadUInt32();
            Unk_Ch = reader.ReadUInt32();

            if (Unk_Ch != 0)
            { }

            Entries = new PsoStructureEntryInfo[EntriesCount];
            for (int i = 0; i < EntriesCount; i++)
            {
                var entry = new PsoStructureEntryInfo();
                entry.Read(reader);
                Entries[i] = entry;
            }

            BuildFieldsFromEntries();
        }
        public void Write(DataWriter writer)
        {
            Type = 0;
            EntriesCount = (short)Entries.Length;

            uint typeAndEntriesCount = (uint)(Type << 24) | (uint)(Unk << 16) | (ushort)EntriesCount;
            writer.Write(typeAndEntriesCount);
            writer.Write(DataSize);
            writer.Write(Unk_Ch);

            foreach (var entry in Entries)
            {
                entry.Write(writer);
            }
        }

        public PsoStructureEntryInfo FindEntry(JenkHash name)
        {
            if (Entries != null)
            {
                foreach (var entry in Entries)
                {
                    if (entry.Name == name) return entry;
                }
            }
            return null;
        }
        public PsoStructureEntryInfo GetEntry(int id)
        {
            if ((Entries != null) && (id >= 0) && (id < Entries.Length))
            {
                return Entries[id];
            }
            return null;
        }

        public void BuildFieldsFromEntries()
        {
            Name = IndexInfo.Name;

            var entries = Entries;
            if (entries == null) return;

            var fcnt = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].Name != 0x100) fcnt++; //ArrayInfo
            }

            var fields = new DataSchemaField[fcnt];
            var fi = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (e.Name != 0x100)
                {
                    var f = new DataSchemaField();
                    f.Offset = e.Offset;
                    f.Name = e.Name;
                    f.TypeName = e.ReferenceKey;// e.TypeName;
                    f.DataType = PsoFile.GetEngineType(e.DataType);
                    if (e.DataType == PsoDataType.Array)
                    {
                        var aeidx = e.ReferenceKey & 0xFFFF;
                        var aelen = (e.ReferenceKey >> 16) & 0xFFFF;
                        var arrentry = entries[aeidx];
                        f.ArrayType = PsoFile.GetEngineType(arrentry.DataType);
                        f.ArraySize = aelen;
                        f.TypeName = arrentry.ReferenceKey;

                        switch (e.Unk_5h)
                        {
                            case 0: //Array header (pointer, count1, count2, unk)
                                break;
                            case 1: //Raw in-line array
                                break;
                            case 2: //also raw in-line array, but how different from above?
                                break;
                            case 4: //pointer array? default array?
                                if (arrentry.Unk_5h == 3) //pointers...
                                { }
                                else //embedded array...
                                {
                                    f.TypeName = 0;
                                    if (arrentry.DataType == PsoDataType.Array)//array array -> pointer array
                                    {
                                        var subentry = entries[arrentry.ReferenceKey & 0xFFFF];
                                        f.TypeName = subentry.ReferenceKey;
                                    }
                                }
                                break;
                            case 6://in id2_17.ymap (and others there) - verts byte array - data block pointer
                                f.DataType = DataBagValueType.Object;
                                break;
                            case 129: //also raw inline array? in junctions.pso
                                if (f.ArraySize == 0)
                                { }
                                f.Offset += 131072;//the high bit seems to be an indicator for extra offset
                                break;
                            default:
                                throw new Exception(e.Name.ToString() + " - Unknown array type!");
                        }

                        switch (arrentry.DataType)
                        {
                            case PsoDataType.Structure:
                                f.TypeName = arrentry.ReferenceKey;//.TypeName;
                                if (arrentry.Unk_5h == 3)//pointer array
                                {
                                    f.ArrayType = DataBagValueType.Object;
                                }
                                break;
                            case PsoDataType.Float3:
                                f.ArrayType = DataBagValueType.Float4;//actually padded to float4
                                break;
                            case PsoDataType.String:
                                switch (arrentry.Unk_5h)
                                {
                                    case 2://string array
                                        break;
                                    case 3://char array array..
                                        f.ArrayType = DataBagValueType.Char;
                                        break;
                                    case 7://hash array
                                        f.ArrayType = DataBagValueType.Hash;
                                        break;
                                    default:
                                        break;
                                }
                                break;
                            case PsoDataType.Array:
                            case PsoDataType.Enum:
                            case PsoDataType.UByte:
                            case PsoDataType.Bool:
                            case PsoDataType.UInt:
                            case PsoDataType.Float:
                            case PsoDataType.UShort:
                            case PsoDataType.SInt:
                                break;
                            default:
                                break;
                        }
                    }
                    else if (e.DataType == PsoDataType.Map)
                    {
                        var aeidx1 = e.ReferenceKey & 0xFFFF;
                        var aeidx2 = (e.ReferenceKey >> 16) & 0xFFFF;
                        var arrentry1 = entries[aeidx1];//values array
                        var arrentry2 = entries[aeidx2];//keys array

                        if (arrentry1.DataType != PsoDataType.Structure)
                        { }
                        if (arrentry2.DataType != PsoDataType.String)
                        { }

                        f.TypeName = 0;

                    }
                    else if (e.DataType == PsoDataType.String)
                    {
                        switch (e.Unk_5h)
                        {
                            case 0://embedded string
                                f.ArraySize = (e.ReferenceKey >> 16) & 0xFFFF;
                                f.TypeName = 0;
                                break;
                            case 1:
                            case 2://pointer to string
                                break;
                            case 3://charpointer
                                f.ArrayType = DataBagValueType.Char;
                                break;
                            case 7:
                            case 8://embedded hash
                                f.DataType = DataBagValueType.Hash;
                                break;
                            default:
                                throw new Exception(e.Name.ToString() + " - Unknown string type!");
                        }
                    }
                    else if (e.DataType == PsoDataType.Structure)
                    {
                        switch (e.Unk_5h)
                        {
                            case 0://object is embedded
                                break;
                            case 3:
                            case 4://field is a pointer
                                f.DataType = DataBagValueType.Object;
                                break;
                            default:
                                throw new Exception(e.Name.ToString() + " - Unknown struct embed type!");
                        }
                    }
                    else if (e.DataType == PsoDataType.Enum)
                    {
                        switch (e.Unk_5h)
                        {
                            case 0:
                                break;
                            case 2:
                                f.DataType = DataBagValueType.Enum8;
                                break;
                            default:
                                break;
                        }
                    }
                    else if (e.DataType == PsoDataType.Flags)
                    {
                        switch (e.Unk_5h)
                        {
                            case 0:
                                break;
                            case 2://TODO!
                                break;
                            case 1://TODO!
                                break;
                            default:
                                break;
                        }
                    }
                    fields[fi] = f;
                    fi++;
                }
            }
            Fields = fields;



        }
    }

    [TC(typeof(EXP))] public class PsoStructureEntryInfo
    {
        public JenkHash Name { get; set; }
        public PsoDataType DataType { get; set; }
        public byte Unk_5h { get; set; } //0 = default, 3 = pointer array?
        public ushort Offset { get; set; }
        public JenkHash ReferenceKey { get; set; } // when array -> entry index with type


        public PsoStructureEntryInfo()
        { }
        public PsoStructureEntryInfo(JenkHash nameHash, PsoDataType type, ushort offset, byte unk, JenkHash refKey)
        {
            Name = nameHash;
            DataType = type;
            Unk_5h = unk;
            Offset = offset;
            ReferenceKey = refKey;
        }

        public void Read(DataReader reader)
        {
            Name = reader.ReadUInt32();
            DataType = (PsoDataType)reader.ReadByte();
            Unk_5h = reader.ReadByte();
            Offset = reader.ReadUInt16();
            ReferenceKey = reader.ReadUInt32();
        }
        public void Write(DataWriter writer)
        {
            writer.Write((uint)Name);
            writer.Write((byte)DataType);
            writer.Write(Unk_5h);
            writer.Write(Offset);
            writer.Write(ReferenceKey);
        }

        public override string ToString()
        {
            if(ReferenceKey!=0)
            {
                return Name.ToString() + ": " + DataType.ToString() + ": " + Offset.ToString() + ": " + ((JenkHash)ReferenceKey).ToString();
            }
            return Name.ToString() + ": " + DataType.ToString() + ": " + Offset.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoEnumInfo : DataSchemaEnum, PsoElementInfo
    {
        public PsoElementIndexInfo IndexInfo { get; set; }
        public byte Type { get; private set; } = 1;
        public int EntriesCount { get; private set; }
        public PsoEnumEntryInfo[] Entries { get; set; }


        public PsoEnumInfo()
        { }
        public PsoEnumInfo(JenkHash nameHash, params PsoEnumEntryInfo[] entries)
        {
            IndexInfo = new PsoElementIndexInfo();
            IndexInfo.Name = nameHash;
            IndexInfo.Offset = 0; //this will get updated when saving

            EntriesCount = entries?.Length ?? 0;
            Entries = entries;

            Name = nameHash;
            Values = Entries;
        }

        public void Read(DataReader reader)
        {
            Name = IndexInfo.Name;

            uint x = reader.ReadUInt32();
            Type = (byte)((x & 0xFF000000) >> 24);
            EntriesCount = (int)(x & 0x00FFFFFF);

            Entries = new PsoEnumEntryInfo[EntriesCount];
            for (int i = 0; i < EntriesCount; i++)
            {
                var entry = new PsoEnumEntryInfo();
                entry.Read(reader);
                Entries[i] = entry;
            }

            Values = Entries;
        }
        public void Write(DataWriter writer)
        {
            // update...
            Type = 1;
            EntriesCount = Entries.Length;

            uint typeAndEntriesCount = (uint)(Type << 24) | (uint)EntriesCount;
            writer.Write(typeAndEntriesCount);

            foreach (var entry in Entries)
            {
                entry.Write(writer);
            }
        }

        public PsoEnumEntryInfo FindEntry(int val)
        {
            if (Entries == null) return null;
            for (int i = 0; i < Entries.Length; i++)
            {
                var entry = Entries[i];
                if (entry.Value == val)
                {
                    return entry;
                }
            }
            return null;
        }
        public PsoEnumEntryInfo FindEntryByName(JenkHash name)
        {
            if (Entries == null) return null;
            for (int i = 0; i < Entries.Length; i++)
            {
                var entry = Entries[i];
                if (entry.Name == name)
                {
                    return entry;
                }
            }
            return null;
        }


        public override string ToString()
        {
            return IndexInfo.ToString() + " - " + Type.ToString() + ": " + EntriesCount.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoEnumEntryInfo : DataSchemaEnumValue
    {
        public JenkHash Name { get; set; }
        public long Value { get; set; }

        public PsoEnumEntryInfo()
        { }
        public PsoEnumEntryInfo(JenkHash nameHash, long val)
        {
            Name = nameHash;
            Value = val;
        }

        public void Read(DataReader reader)
        {
            Name = reader.ReadUInt32();
            Value = reader.ReadInt32();
        }
        public void Write(DataWriter writer)
        {
            writer.Write((uint)Name);
            writer.Write((int)Value);
        }

        public override string ToString()
        {
            return Name.ToString() + ": " + Value.ToString();
        }
    }



    [TC(typeof(EXP))] public class PsoSTRFSection
    {
        public int Ident { get; private set; } = 0x53545246;
        public int Length { get; set; }
        public string[] Strings { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();
            List<string> strs = new List<string>();
            while (reader.Position < reader.Length)
            {
                strs.Add(reader.ReadString(true));
            }
            foreach (var str in strs)
            {
                JenkIndex.Ensure(str, "GTA5");
                JenkIndex.Ensure(str.ToLowerInvariant(), "GTA5");
            }
            Strings = strs.ToArray();
        }
        public void Write(DataWriter writer)
        {
            var strStream = new MemoryStream();
            var strWriter = new DataWriter(strStream, DataEndianess.BigEndian);
            foreach (var str in Strings)
            {
                strWriter.Write(str, true);
            }

            Length = (int)strStream.Length + 8;

            writer.Write(Ident);
            writer.Write(Length);

            if (strStream.Length > 0)
            {
                var buf1 = new byte[strStream.Length];
                strStream.Position = 0;
                strStream.Read(buf1, 0, buf1.Length);
                writer.Write(buf1);
            }

        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoSTRSSection
    {
        public int Ident { get; private set; } = 0x53545253;
        public int Length { get; set; }
        public string[] Strings { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();

            List<string> strs = new List<string>();
            while (reader.Position < reader.Length)
            {
                strs.Add(reader.ReadString(true));
            }
            foreach (var str in strs)
            {
                JenkIndex.Ensure(str, "GTA5");
                JenkIndex.Ensure(str.ToLowerInvariant(), "GTA5");
            }
            Strings = strs.ToArray();
        }
        public void Write(DataWriter writer)
        {
            var strStream = new MemoryStream();
            var strWriter = new DataWriter(strStream, DataEndianess.BigEndian);
            foreach (var str in Strings)
            {
                strWriter.Write(str, true);
            }

            Length = (int)strStream.Length + 8;

            writer.Write(Ident);
            writer.Write(Length);

            if (strStream.Length > 0)
            {
                var buf1 = new byte[strStream.Length];
                strStream.Position = 0;
                strStream.Read(buf1, 0, buf1.Length);
                writer.Write(buf1);
            }

        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoSTRESection
    {
        public int Ident { get; private set; } = 0x53545245;
        public int Length { get; set; }
        public byte[] Data { get; set; }

        //public byte[] Decr1 { get; set; }
        //public byte[] Decr2 { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();

            if (Length > 8)
            {
                Data = reader.ReadBytes(Length - 8);

                //Decr1 = GTACrypto.DecryptAES(Data);
                //Decr2 = GTACrypto.DecryptNG(Data, )

                //TODO: someone plz figure out that encryption
            }
        }
        public void Write(DataWriter writer)
        {

            Length = (Data?.Length??0) + 8;

            writer.Write(Ident);
            writer.Write(Length);

            if (Length > 8)
            {
                writer.Write(Data);
            }

        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoPSIGSection
    {
        public int Ident { get; private set; } = 0x50534947;
        public int Length { get; set; }
        public byte[] Data { get; set; }

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();

            if (Length > 8)
            {
                Data = reader.ReadBytes(Length - 8);
            }
        }
        public void Write(DataWriter writer)
        {
            Length = (Data?.Length ?? 0) + 8;

            writer.Write(Ident);
            writer.Write(Length);

            if (Length > 8)
            {
                writer.Write(Data);
            }

        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }

    [TC(typeof(EXP))] public class PsoCHKSSection
    {
        public int Ident { get; private set; } = 0x43484B53;
        public int Length { get; set; }
        public uint FileSize { get; set; }
        public uint Checksum { get; set; }
        public uint Unk0 { get; set; } = 0x79707070;  // "yppp"

        public void Read(DataReader reader)
        {
            Ident = reader.ReadInt32();
            Length = reader.ReadInt32();

            if (Length != 20)
            { return; }

            FileSize = reader.ReadUInt32();
            Checksum = reader.ReadUInt32();
            Unk0 = reader.ReadUInt32();
        }
        public void Write(DataWriter writer)
        {
            Length = 20;

            writer.Write(Ident);
            writer.Write(Length);
            writer.Write(FileSize);
            writer.Write(Checksum);
            writer.Write(Unk0);
        }

        public override string ToString()
        {
            return Ident.ToString() + ": " + Length.ToString();
        }
    }








    [TC(typeof(EXP))] public struct PsoPointer : IDataReadWrite
    {
        public ulong Pointer { get; set; }
        public uint Unk0 { get { return (uint)(Pointer >> 32); } }
        public int BlockId { get { return (int)(Pointer & 0xFFF); } set { Pointer = (Pointer & 0xFFFFFFFFFFFFF000) + ((uint)value & 0xFFF); } }
        public int BlockIndex { get { return (int)(Pointer & 0xFFF) - 1; } set { BlockId = value + 1; } }
        public int DataOffset { get { return (int)((Pointer >> 12) & 0xFFFFF); } set { Pointer = (Pointer & 0xFFFFFFFF00000FFF) + (((uint)value << 12) & 0xFFFFF000); } }

        public void Read(DataReader r)
        {
            Pointer = r.ReadUInt32() + ((ulong)r.ReadUInt32() << 32);
        }
        public void Write(DataWriter w)
        {
            w.Write((uint)(Pointer & 0xFFFFFFFF));
            w.Write((uint)((Pointer >> 32) & 0xFFFFFFFF));
        }

        public override string ToString()
        {
            return $"Index: {BlockIndex}, Offset: {DataOffset}";
        }
    }

    [TC(typeof(EXP))] public struct PsoArray : IDataReadWrite
    {
        public PsoPointer Pointer { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unk { get; set; }

        public void Read(DataReader r)
        {
            Pointer = r.ReadObject<PsoPointer>();
            Count = r.ReadUInt16();
            Capacity = r.ReadUInt16();
            Unk = r.ReadUInt32();
        }
        public void Write(DataWriter w)
        {
            w.WriteObject(Pointer);
            w.Write(Count);
            w.Write(Capacity);
            w.Write(Unk);
        }

        public override string ToString()
        {
            return $"{Pointer}, Count: {Count}, Capacity: {Capacity}";
        }
    }

    [TC(typeof(EXP))] public struct PsoLookup : IDataReadWrite
    {
        public uint Unk1 { get; set; }//usually 0x01000000
        public uint Unk2 { get; set; }//usually 0
        public PsoPointer Pointer { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unk3 { get; set; }//usually 0

        public void Read(DataReader r)
        {
            Unk1 = r.ReadUInt32();
            Unk2 = r.ReadUInt32();
            Pointer = r.ReadObject<PsoPointer>();
            Count = r.ReadUInt16();
            Capacity = r.ReadUInt16();
            Unk3 = r.ReadUInt32();

            //if (Capacity != Count)
            //{ }//no hit
        }
        public void Write(DataWriter w)
        {
            w.Write(Unk1);
            w.Write(Unk2);
            w.WriteObject(Pointer);
            w.Write(Count);
            w.Write(Capacity);
            w.Write(Unk3);
        }
    }




}
