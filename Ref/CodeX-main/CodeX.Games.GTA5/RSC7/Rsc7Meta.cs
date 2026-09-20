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

namespace CodeX.Games.GTA5.RSC7
{
    [TC(typeof(EXP))] public class Rsc7Meta : DataBagPack, Rsc7Block
    {
        public ulong FilePosition { get; set; }
        public ulong BlockLength => 112;
        public bool IsPhysical => false;
        public ulong VFT { get; set; }
        public Rsc7Ptr<Rsc7BlockMap> BlockMap { get; set; }
        public uint Unknown_10h { get; set; } = 0x50524430;
        public ushort Unknown_14h { get; set; } = 0x0079;
        public byte HasEncryptedStrings { get; set; }
        public byte Unknown_17h { get; set; } = 0x00;
        public uint Unknown_18h { get; set; } = 0x00000000;
        public uint RootBlockId { get; set; }
        public Rsc7RawLst<Rsc7MetaClass> ClassRefs { get; set; }
        public Rsc7RawLst<Rsc7MetaEnum> EnumRefs { get; set; }
        public Rsc7RawLst<Rsc7MetaData> DataBlocks { get; set; }
        public Rsc7Str NameRef { get; set; }
        public Rsc7Ptr<Rsc7MetaEncryptedStrings> EncryptedStrings { get; set; }
        public ushort ClassCount { get; set; }
        public ushort EnumCount { get; set; }
        public ushort DataBlockCount { get; set; }
        public ushort Unknown_4Eh { get; set; } = 0x0000;
        public uint Unknown_50h { get; set; } = 0x00000000;
        public uint Unknown_54h { get; set; } = 0x00000000;
        public uint Unknown_58h { get; set; } = 0x00000000;
        public uint Unknown_5Ch { get; set; } = 0x00000000;
        public uint Unknown_60h { get; set; } = 0x00000000;
        public uint Unknown_64h { get; set; } = 0x00000000;
        public uint Unknown_68h { get; set; } = 0x00000000;
        public uint Unknown_6Ch { get; set; } = 0x00000000;

        public DataSchema Schema { get; set; }


        public Rsc7Meta()
        { }
        public Rsc7Meta(string xml)
        {
            Bag = DataBag2.FromXml(xml, Rpf7Schemas.RscSchema);
            BlockMap = new Rsc7Ptr<Rsc7BlockMap>(new Rsc7BlockMap());
            //EncryptedStrings = new Rsc7Ptr<Rsc7MetaEncryptedStrings>(new Rsc7MetaEncryptedStrings());
        }

        public void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc7BlockMap>();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt16();
            HasEncryptedStrings = reader.ReadByte();
            Unknown_17h = reader.ReadByte();
            Unknown_18h = reader.ReadUInt32();
            RootBlockId = reader.ReadUInt32();
            ClassRefs = reader.ReadRawLstPtr<Rsc7MetaClass>();
            EnumRefs = reader.ReadRawLstPtr<Rsc7MetaEnum>();
            DataBlocks = reader.ReadRawLstPtr<Rsc7MetaData>();
            NameRef = reader.ReadStr();
            EncryptedStrings = reader.ReadPtr<Rsc7MetaEncryptedStrings>();
            ClassCount = reader.ReadUInt16();
            EnumCount = reader.ReadUInt16();
            DataBlockCount = reader.ReadUInt16();
            Unknown_4Eh = reader.ReadUInt16();
            Unknown_50h = reader.ReadUInt32();
            Unknown_54h = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();
            Unknown_60h = reader.ReadUInt32();
            Unknown_64h = reader.ReadUInt32();
            Unknown_68h = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadUInt32();

            ClassRefs = reader.ReadRawLstItems(ClassRefs, ClassCount);
            EnumRefs = reader.ReadRawLstItems(EnumRefs, EnumCount);
            DataBlocks = reader.ReadRawLstItems(DataBlocks, DataBlockCount);

            Schema = new DataSchema();
            Schema.BuildLookups(ClassRefs.Items, EnumRefs.Items);


            Bag = ReadRootObject();
            if (Bag != null)
            {
                Bag.Owner = this;
            }


        }
        public void Write(Rsc7DataWriter writer)
        {
            if (Bag != null)
            {
                WriteRootObject(Bag);
            }

            ClassCount = (ushort)(ClassRefs.Items?.Length ?? 0);
            EnumCount = (ushort)(EnumRefs.Items?.Length ?? 0);
            DataBlockCount = (ushort)(DataBlocks.Items?.Length ?? 0);

            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt16(Unknown_14h);
            writer.WriteByte(HasEncryptedStrings);
            writer.WriteByte(Unknown_17h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(RootBlockId);
            writer.WriteRawLstPtr(ClassRefs);
            writer.WriteRawLstPtr(EnumRefs);
            writer.WriteRawLstPtr(DataBlocks);
            writer.WriteStr(NameRef);
            writer.WritePtr(EncryptedStrings);
            writer.WriteUInt16(ClassCount);
            writer.WriteUInt16(EnumCount);
            writer.WriteUInt16(DataBlockCount);
            writer.WriteUInt16(Unknown_4Eh);
            writer.WriteUInt32(Unknown_50h);
            writer.WriteUInt32(Unknown_54h);
            writer.WriteUInt32(Unknown_58h);
            writer.WriteUInt32(Unknown_5Ch);
            writer.WriteUInt32(Unknown_60h);
            writer.WriteUInt32(Unknown_64h);
            writer.WriteUInt32(Unknown_68h);
            writer.WriteUInt32(Unknown_6Ch);
        }

        public static Rsc7Meta Load(byte[] data, Rpf7ResourceFileEntry re)
        {
            var r = new Rsc7DataReader(re, data);
            var meta = r.ReadBlock<Rsc7Meta>();
            meta.FileInfo = re;
            return meta;
        }
        public override void Load(byte[] data)
        {
            //TODO: handle this case
            throw new NotImplementedException();
        }
        public override byte[] Save()
        {
            var w = new Rsc7DataWriter();
            w.WriteBlock(this);
            var data = w.Build(2);
            return data;
        }


        public DataBag2 ReadRootObject()
        {
            var p = new Rsc7MetaPointer() { BlockId = (int)RootBlockId };
            return ReadObject(p);
        }
        public DataBag2 ReadObject(Rsc7MetaPointer p)
        {
            var block = GetBlock(p.BlockId);
            if (block?.Data == null) return null;
            var data = block.Data;
            var offset = p.DataOffset;
            var type = block.DataType;
            var cls = Schema.GetClass(type);
            return ReadObject(cls, data, offset);
        }
        public DataBag2 ReadObject(DataSchemaClass cls, byte[] data, int offset)
        {
            if (cls?.Fields != null)
            {
                var bag = new DataBag2(cls, data, offset);

                for (int i = 0; i < cls.Fields.Length; i++)
                {
                    var field = cls.Fields[i];
                    switch (field.DataType)
                    {
                        case DataBagValueType.String:
                            var strinf = bag.GetStruct<Rsc7MetaArray>(field.Name);
                            if (strinf.Pointer.Pointer != 0)
                            {
                                var strblock = GetBlock(strinf.Pointer.BlockId);
                                if (strblock?.Data != null)
                                {
                                    var str = Encoding.ASCII.GetString(strblock.Data, strinf.Pointer.DataOffset, strinf.Count);
                                    bag.SetString(field.Name, str);
                                }
                                else
                                { }
                            }
                            break;
                        case DataBagValueType.Struct://embedded struct
                            var ccls = Schema.GetClass(field.TypeName);
                            if (ccls != null)
                            {
                                var cbag = ReadObject(ccls, data, offset + field.Offset);
                                bag.SetObject(field.Name, cbag);
                            }
                            else
                            { }
                            break;
                        case DataBagValueType.Object://pointer to whole data block
                            var optr = bag.GetStruct<Rsc7MetaPointer>(field.Name);
                            var oblk = GetBlock(optr.BlockId);
                            var blktyp = (Rsc7MetaDataType)(uint)oblk.DataType;
                            switch (blktyp)
                            {
                                case Rsc7MetaDataType.UnsignedByte:
                                    bag.SetObject(field.Name, oblk.Data);
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case DataBagValueType.Array:
                            if (field.ArraySize == 0)//value is a pointer
                            {
                                var arrinf = bag.GetStruct<Rsc7MetaArray>(field.Name);
                                if (field.ArrayType == DataBagValueType.Object)//array is a pointer array
                                {
                                    var ptrs = ReadArray<Rsc7MetaPointer>(arrinf);
                                    if (ptrs != null)
                                    {
                                        var arr = new DataBag2[ptrs.Length];
                                        for (int j = 0; j < ptrs.Length; j++)
                                        {
                                            arr[j] = ReadObject(ptrs[j]);
                                        }
                                        bag.SetArray(field.Name, arr);
                                    }
                                }
                                else //array is a simple list of structs
                                {
                                    var ptr = arrinf.Pointer;
                                    if (ptr.Pointer != 0)
                                    {
                                        object obj = null;
                                        switch (field.ArrayType)
                                        {
                                            case DataBagValueType.Struct:
                                                var arr = new DataBag2[arrinf.Count];
                                                for (int j = 0; j < arr.Length; j++)
                                                {
                                                    var o = ReadObject(ptr);
                                                    arr[j] = o;
                                                    if (o?.Class != null)
                                                    {
                                                        ptr.DataOffset += (int)o.Class.DataSize;
                                                    }
                                                    else
                                                    { }
                                                }
                                                obj = arr;
                                                break;
                                            case DataBagValueType.Float:
                                                obj = ReadArray<float>(arrinf);
                                                break;
                                            case DataBagValueType.Float3:
                                                obj = ReadArray<Vector4>(arrinf);//these are packed as float4...
                                                break;
                                            case DataBagValueType.UInt8:
                                                obj = ReadArray<byte>(arrinf);
                                                break;
                                            case DataBagValueType.UInt16:
                                                obj = ReadArray<ushort>(arrinf);
                                                break;
                                            case DataBagValueType.UInt32:
                                                obj = ReadArray<uint>(arrinf);
                                                break;
                                            case DataBagValueType.Hash:
                                                obj = ReadArray<JenkHash>(arrinf);
                                                break;
                                            default:
                                                break;
                                        }
                                        if (obj != null)
                                        {
                                            bag.SetObject(field.Name, obj);
                                        }

                                    }
                                }
                            }
                            break;
                    }
                }


                return bag;
            }
            return null;
        }

        public T[] ReadArray<T>(Rsc7MetaArray arr) where T: unmanaged
        {
            var ptr = arr.Pointer;
            var block = GetBlock(ptr.BlockId);
            if (block?.Data == null) return null;
            return BufferUtil.ReadArray<T>(block.Data, ptr.DataOffset, arr.Count);
        }



        public Rsc7MetaData FindBlock(JenkHash name)
        {
            if (DataBlocks.Items == null) return null;
            foreach (var block in DataBlocks.Items)
            {
                if (block.DataType == name)
                {
                    return block;
                }
            }
            return null;
        }
        public Rsc7MetaData GetRootBlock()
        {
            var blocks = DataBlocks.Items;
            if (blocks == null) return null;
            var rootind = (int)RootBlockId - 1;
            Rsc7MetaData block = null;
            if ((rootind >= 0) && (rootind < blocks.Length))
            {
                block = DataBlocks[rootind];
            }
            return block;
        }
        public Rsc7MetaData GetBlock(int id)
        {
            var blocks = DataBlocks.Items;
            if (blocks == null) return null;
            Rsc7MetaData block = null;
            var ind = id - 1;
            if ((ind >= 0) && (ind < blocks.Length))
            {
                block = DataBlocks[ind];
            }
            return block;
        }



        public void WriteRootObject(DataBag2 bag)
        {
            var w = new Rsc7MetaWriter();
            w.WriteObject(bag);

            var classes = w.GetClasses();
            var enums = w.GetEnums();
            var blocks = w.GetBlocks();

            if ((ClassRefs.Items != null) && ((classes?.Length ?? 0) != ClassRefs.Items.Length))
            { }
            if ((EnumRefs.Items != null) && ((enums?.Length ?? 0) != EnumRefs.Items.Length))
            { }
            if ((DataBlocks.Items != null) && ((blocks?.Length ?? 0) != DataBlocks.Items.Length))
            { }

            ClassRefs = new Rsc7RawLst<Rsc7MetaClass>(classes);
            EnumRefs = new Rsc7RawLst<Rsc7MetaEnum>(enums);
            DataBlocks = new Rsc7RawLst<Rsc7MetaData>(blocks);
            RootBlockId = 1;//w.RootBlockId;

        }



        public static DataBagValueType GetEngineType(Rsc7MetaDataType t)
        {
            switch (t)
            {
                case Rsc7MetaDataType.Boolean: return DataBagValueType.Boolean;
                case Rsc7MetaDataType.SignedByte: return DataBagValueType.Int8;
                case Rsc7MetaDataType.UnsignedByte: return DataBagValueType.UInt8;
                case Rsc7MetaDataType.SignedShort: return DataBagValueType.Int16;
                case Rsc7MetaDataType.UnsignedShort: return DataBagValueType.UInt16;
                case Rsc7MetaDataType.SignedInt: return DataBagValueType.Int32;
                case Rsc7MetaDataType.UnsignedInt: return DataBagValueType.UInt32;
                case Rsc7MetaDataType.Float: return DataBagValueType.Float;
                case Rsc7MetaDataType.Float_XYZ: return DataBagValueType.Float3;
                case Rsc7MetaDataType.Float_XYZW: return DataBagValueType.Float4;
                case Rsc7MetaDataType.ByteEnum: return DataBagValueType.Enum8;
                case Rsc7MetaDataType.IntEnum: return DataBagValueType.Enum32;
                case Rsc7MetaDataType.ShortFlags: return DataBagValueType.Enum16;
                case Rsc7MetaDataType.IntFlags1: return DataBagValueType.Flags32;
                case Rsc7MetaDataType.IntFlags2: return DataBagValueType.Flags32;
                case Rsc7MetaDataType.Hash: return DataBagValueType.Hash;
                case Rsc7MetaDataType.Array: return DataBagValueType.Array;
                case Rsc7MetaDataType.ArrayOfChars: return DataBagValueType.Array;
                case Rsc7MetaDataType.ArrayOfBytes: return DataBagValueType.Array;
                case Rsc7MetaDataType.DataBlockPointer: return DataBagValueType.Object;
                case Rsc7MetaDataType.CharPointer: return DataBagValueType.String;
                case Rsc7MetaDataType.StructurePointer: return DataBagValueType.Object;
                case Rsc7MetaDataType.Structure: return DataBagValueType.Struct;
                default: return DataBagValueType.None;
            }
        }

    }

    public class Rsc7MetaWriter
    {
        public class Block
        {
            public JenkHash Type;
            public int Index;
            public int Length;
            public int Alignment;
            public int Position;
            public DataWriter Writer = new DataWriter(new MemoryStream());
            public List<object> Objects = new List<object>();
            public Rsc7MetaPointer AddObject(object o, int length)
            {
                Align();
                var p = new Rsc7MetaPointer();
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
                var bs = Writer.BaseStream;
                var data = new byte[bs.Length];
                if (Length != bs.Length)
                { }
                bs.Position = 0;
                bs.Read(data, 0, data.Length);
                return data;
            }
            public override string ToString()
            {
                return $"{Type} : {Length}";
            }
        }
        public List<Block> Blocks = new List<Block>();
        public int MaxBlockLength = 0x4000;//0xFFFFF;
        public Block GetBlock(JenkHash type, int dataLength, bool forceCreate = false)
        {
            if (forceCreate == false)
            {
                foreach (var block in Blocks)
                {
                    if ((block.Type == type) && ((block.Length + dataLength) < MaxBlockLength)) return block;
                }
            }
            var b = new Block();
            b.Type = type;
            b.Index = Blocks.Count;
            b.Alignment = (type < 0x20u) ? 0 : 8;
            Blocks.Add(b);
            return b;
        }
        public HashSet<Rsc7MetaClass> Structs = new HashSet<Rsc7MetaClass>();
        public HashSet<Rsc7MetaEnum> Enums = new HashSet<Rsc7MetaEnum>();
        private void AddStruct(Rsc7MetaClass s)
        {
            if (s == null) return;
            if (Structs.Contains(s)) return;
            foreach (var es in Structs)
            {
                if (es.Name == s.Name)
                { }
            }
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
                        var enu = s.Schema.GetEnum(f.TypeName) as Rsc7MetaEnum;
                        Enums.Add(enu);
                        break;
                    case DataBagValueType.Struct:
                        var sub = s.Schema.GetClass(f.TypeName) as Rsc7MetaClass;
                        AddStruct(sub);
                        break;
                    case DataBagValueType.Array:
                        if (f.ArraySize > 0)
                        {
                            var sub2 = s.Schema.GetClass(f.TypeName) as Rsc7MetaClass;
                            AddStruct(sub2);
                        }
                        break;
                    case DataBagValueType.Object:
                        break;
                }
            }
        }

        public Rsc7MetaPointer WriteObject(DataBag2 bag)
        {
            var p = new Rsc7MetaPointer();
            if (bag == null) return p;
            var cls = bag.Class;
            if (cls == null) return p;
            var csiz = (int)cls.DataSize;

            var block = GetBlock(cls.Name, csiz);
            p = block.AddObject(bag, csiz);

            var w = block.Writer;
            w.Position = p.DataOffset;

            WriteFields(bag, w);

            if ((w.Position - p.DataOffset) != cls.DataSize)
            { }//something went wrong?

            return p;
        }
        private void WriteFields(DataBag2 bag, DataWriter w)
        {
            if (bag == null) return;
            var cls = bag.Class;
            if (cls == null) return;
            var fields = cls.Fields;
            if (fields == null) return;
            var rsccls = cls as Rsc7MetaClass;
            var rscentries = rsccls?.EntriesRef.Items;

            if (rsccls != null) AddStruct(rsccls);

            var clen = (int)cls.DataSize;
            if (clen == 0) return;

            var offset = w.Position;

            foreach (var field in fields)
            {
                var foff = offset + field.Offset;
                w.Position = foff;

                var fn = field.Name;

                switch (field.DataType)
                {
                    case DataBagValueType.String:
                        var str = bag.GetString(fn);
                        var stra = new Rsc7MetaArray();
                        if (!string.IsNullOrEmpty(str))
                        {
                            var strbytes = Encoding.ASCII.GetBytes(str);
                            var strblock = GetBlock((uint)Rsc7MetaDataType.SignedByte, strbytes.Length);
                            var strptr = strblock.AddObject(str, strbytes.Length);
                            var strw = strblock.Writer;
                            strw.Position = strptr.DataOffset;
                            strw.Write(strbytes);
                            stra.Pointer = strptr;
                            stra.Count = (ushort)strbytes.Length;
                            stra.Capacity = stra.Count;
                        }
                        bag.SetStruct(fn, ref stra);
                        break;
                    case DataBagValueType.Struct://embedded struct
                        var sobj = bag.GetBag(fn);
                        if (sobj != null)
                        {
                            WriteFields(sobj, w);
                            if (sobj.Data != bag.Data)//the data should be embedded here
                            {
                                //copy the child struct data to the bag's data, since it's not currently embedded
                                var ds = (int)sobj.Class.DataSize;
                                Buffer.BlockCopy(sobj.Data, sobj.Offset, bag.Data, bag.Offset + field.Offset, ds);
                            }
                        }
                        else
                        { }
                        break;
                    case DataBagValueType.Object://pointer to whole data block
                        var bobj = bag.GetObject(fn);
                        var bptr = new Rsc7MetaPointer();
                        if (bobj != null)
                        {
                            if (bobj is byte[] barr)
                            {
                                var bblock = GetBlock((uint)Rsc7MetaDataType.UnsignedByte, barr.Length, true);
                                bptr = bblock.AddObject(barr, barr.Length);
                                var bw = bblock.Writer;
                                bw.Position = bptr.DataOffset;
                                bw.Write(barr);
                            }
                            else if (bobj is DataBag2 obj)
                            {
                                bptr = WriteObject(obj);
                            }
                            else
                            { }
                        }
                        bag.SetStruct(fn, ref bptr);
                        break;
                    case DataBagValueType.Array:
                        if (field.ArraySize == 0)//value is a pointer
                        {
                            var aobj = bag.GetObject(fn);
                            var arrinf = new Rsc7MetaArray();
                            if (aobj != null)
                            {
                                switch (field.ArrayType)
                                {
                                    case DataBagValueType.Object://array is a pointer array
                                        var oarr = aobj as DataBag2[];
                                        if (oarr != null)
                                        {
                                            var ptrs = new Rsc7MetaPointer[oarr.Length];
                                            for (int i = 0; i < oarr.Length; i++)
                                            {
                                                ptrs[i] = WriteObject(oarr[i]);
                                            }
                                            arrinf = WriteArray(ptrs, Rsc7MetaDataType.StructurePointer);
                                        }
                                        else
                                        { }
                                        break;
                                    case DataBagValueType.Struct://array is a simple list of structs
                                        var sarr = aobj as DataBag2[];
                                        if ((sarr != null) && (sarr.Length > 0))
                                        {
                                            var s0 = sarr[0];
                                            var scls = s0?.Class;
                                            var ssiz = (int)(scls?.DataSize ?? 0);
                                            if (ssiz > 0)
                                            {
                                                var tsiz = sarr.Length * ssiz;
                                                var sblk = GetBlock(scls.Name, tsiz);
                                                var sptr = sblk.AddObject(sarr, tsiz);
                                                var so = sptr.DataOffset;
                                                var sw = sblk.Writer;
                                                for (int i = 0; i < sarr.Length; i++)
                                                {
                                                    sw.Position = so + (i * ssiz);
                                                    WriteFields(sarr[i], sw);
                                                }
                                                arrinf.Pointer = sptr;
                                                arrinf.Count = (ushort)sarr.Length;
                                                arrinf.Capacity = arrinf.Count;
                                            }
                                            else
                                            { }
                                        }
                                        else
                                        { }
                                        break;
                                    case DataBagValueType.Float:
                                        arrinf = WriteArray(aobj as float[], Rsc7MetaDataType.Float);
                                        break;
                                    case DataBagValueType.Float3:
                                        arrinf = WriteArray(aobj as Vector4[], Rsc7MetaDataType.Float_XYZ);//these are packed as float4...
                                        break;
                                    case DataBagValueType.UInt8:
                                        arrinf = WriteArray(aobj as byte[], Rsc7MetaDataType.UnsignedByte);
                                        break;
                                    case DataBagValueType.UInt16:
                                        arrinf = WriteArray(aobj as ushort[], Rsc7MetaDataType.UnsignedShort);
                                        break;
                                    case DataBagValueType.UInt32:
                                        arrinf = WriteArray(aobj as uint[], Rsc7MetaDataType.UnsignedInt);
                                        break;
                                    case DataBagValueType.Hash:
                                        arrinf = WriteArray(aobj as JenkHash[], Rsc7MetaDataType.Hash);
                                        break;
                                    default:
                                        break;
                                }
                            }
                            bag.SetStruct(fn, ref arrinf);
                        }
                        break;
                }

            }

            w.Position = offset;
            w.Write(bag.Data, bag.Offset, clen);
        }

        public Rsc7MetaArray WriteArray<T>(T[] items, Rsc7MetaDataType dataType) where T : unmanaged
        {
            if (items == null) return new Rsc7MetaArray();
            if (items.Length == 0) return new Rsc7MetaArray();
            var typeid = (uint)dataType;
            var data = BufferUtil.GetByteArray(items);
            var bsiz = data.Length;
            var arr = new Rsc7MetaArray();
            var blk = GetBlock(typeid, bsiz);
            arr.Pointer = blk.AddObject(items, bsiz);
            arr.Count = (ushort)items.Length;
            arr.Capacity = arr.Count;
            var w = blk.Writer;
            w.Position = arr.Pointer.DataOffset;
            w.Write(data);
            return arr;
        }


        public Rsc7MetaClass[] GetClasses()
        {
            var list = new List<Rsc7MetaClass>();
            foreach (var s in Structs)
            {
                list.Add(s);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
        public Rsc7MetaEnum[] GetEnums()
        {
            var list = new List<Rsc7MetaEnum>();
            foreach (var e in Enums)
            {
                list.Add(e);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
        public Rsc7MetaData[] GetBlocks()
        {
            var list = new List<Rsc7MetaData>();
            foreach (var b in Blocks)
            {
                var d = new Rsc7MetaData();
                d.DataType = b.Type;
                d.Data = b.GetData();
                list.Add(d);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
    }

    [TC(typeof(EXP))] public class Rsc7MetaClass : DataSchemaClass, Rsc7Block
    {
        public ulong BlockLength => 32;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public JenkHash Name { get; set; } //inherited from DataSchemaClass
        public uint StructureKey { get; set; }
        public uint Unknown_8h { get; set; }
        public uint Unknown_Ch { get; set; } = 0x00000000;
        public Rsc7RawArr<Rsc7MetaClassEntry> EntriesRef { get; private set; }
        //public uint DataSize { get; set; } //inherited from DataSchemaClass
        public ushort Unknown_1Ch { get; set; } = 0x0000;
        public ushort EntriesCount { get; private set; }

        public Rsc7MetaClass()
        { }
        public Rsc7MetaClass(JenkHash name, uint key, uint unknown, uint length, params Rsc7MetaClassEntry[] entries)
        {
            Name = name;
            StructureKey = key;
            Unknown_8h = unknown;
            DataSize = length;
            EntriesRef = new(entries);

            BuildFieldsFromEntries();
        }

        public void Read(Rsc7DataReader reader)
        {
            Name = reader.ReadUInt32();
            StructureKey = reader.ReadUInt32();
            Unknown_8h = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            EntriesRef = reader.ReadRawArrPtr<Rsc7MetaClassEntry>();
            DataSize = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt16();
            EntriesCount = reader.ReadUInt16();
            EntriesRef = reader.ReadRawArrItems(EntriesRef, EntriesCount);
            BuildFieldsFromEntries();
        }
        public void Write(Rsc7DataWriter writer)
        {
            EntriesCount = (ushort)(EntriesRef.Items?.Length ?? 0);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(StructureKey);
            writer.WriteUInt32(Unknown_8h);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteRawArrPtr(EntriesRef);
            writer.WriteUInt32(DataSize);
            writer.WriteUInt16(Unknown_1Ch);
            writer.WriteUInt16(EntriesCount);
        }

        public void BuildFieldsFromEntries()
        {
            var entries = EntriesRef.Items;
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
                    f.TypeName = e.TypeName;
                    f.DataType = Rsc7Meta.GetEngineType(e.DataType);
                    if (e.DataType == Rsc7MetaDataType.Array)
                    {
                        var arrentry = entries[e.ReferenceTypeIndex];
                        f.ArrayType = Rsc7Meta.GetEngineType(arrentry.DataType);
                        switch (arrentry.DataType)
                        {
                            case Rsc7MetaDataType.Structure:
                                f.TypeName = arrentry.TypeName;
                                break;
                            case Rsc7MetaDataType.StructurePointer:
                                f.TypeName = arrentry.TypeName;
                                break;
                            case Rsc7MetaDataType.UnsignedByte:
                            case Rsc7MetaDataType.UnsignedShort:
                            case Rsc7MetaDataType.UnsignedInt:
                            case Rsc7MetaDataType.Float:
                            case Rsc7MetaDataType.Float_XYZ:
                            case Rsc7MetaDataType.Hash:
                                break;
                            default:
                                break;
                        }
                    }
                    else if (e.DataType == Rsc7MetaDataType.ArrayOfBytes)
                    {
                        f.ArraySize = (uint)e.TypeName;//embedded array with this length
                        f.ArrayType = DataBagValueType.UInt8;
                    }
                    else if (e.DataType == Rsc7MetaDataType.ArrayOfChars)
                    {
                        f.ArraySize = (uint)e.TypeName;//embedded array with this length
                        f.ArrayType = DataBagValueType.Char;
                    }
                    fields[fi] = f;
                    fi++;
                }
            }
            Fields = fields;



        }
    }

    [TC(typeof(EXP))] public struct Rsc7MetaClassEntry
    {
        public JenkHash Name { get; set; }
        public int Offset { get; set; }
        public Rsc7MetaDataType DataType { get; set; }
        public byte Unknown_9h { get; set; }
        public ushort ReferenceTypeIndex { get; set; }
        public JenkHash TypeName { get; set; }

        public Rsc7MetaClassEntry(JenkHash name, int offset, Rsc7MetaDataType dataType, byte unk9h, ushort referenceTypeIndex, JenkHash typeName)
        {
            Name = name;
            Offset = offset;
            DataType = dataType;
            Unknown_9h = unk9h;
            ReferenceTypeIndex = referenceTypeIndex;
            TypeName = typeName;
        }

        public override string ToString()
        {
            return $"{Offset}: {DataType}: {TypeName}: {Name}";
        }

    }

    public enum Rsc7MetaDataType : byte
    {
        Boolean = 0x01,
        SignedByte = 0x10,
        UnsignedByte = 0x11, // OCCURS IN ARRAY
        SignedShort = 0x12,
        UnsignedShort = 0x13, // OCCURS IN ARRAY
        SignedInt = 0x14,
        UnsignedInt = 0x15, // OCCURS IN ARRAY
        Float = 0x21, // OCCURS IN ARRAY
        Float_XYZ = 0x33, // OCCURS IN ARRAY
        Float_XYZW = 0x34,
        ByteEnum = 0x60, // has enum name hash in info
        IntEnum = 0x62, // has enum name hash in info
        ShortFlags = 0x64, // has enum name hash in info     
        IntFlags1 = 0x63, // has enum name hash in info
        IntFlags2 = 0x65, // has enum name hash in info (optional?)
        Hash = 0x4A, // OCCURS IN ARRAY
        Array = 0x52,
        ArrayOfChars = 0x40, // has length in info
        ArrayOfBytes = 0x50, // has length in info
        DataBlockPointer = 0x59,
        CharPointer = 0x44,
        StructurePointer = 0x07, // OCCURS IN ARRAY
        Structure = 0x05 // has structure name hash in info, OCCURS IN ARRAY
    }

    [TC(typeof(EXP))] public class Rsc7MetaEnum : DataSchemaEnum, Rsc7Block
    {
        public ulong BlockLength => 24;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public JenkHash Name { get; set; }//inherited from DataSchemaEnum
        public uint EnumKey { get; set; }
        public Rsc7RawLst<Rsc7MetaEnumValue> EntriesRef { get; private set; }
        public uint EntriesCount { get; private set; }
        public uint Unknown_14h { get; set; } = 0x00000000;

        public Rsc7MetaEnum()
        { }
        public Rsc7MetaEnum(JenkHash name, uint key, params Rsc7MetaEnumValue[] entries)
        {
            Name = name;
            EnumKey = key;
            EntriesRef = new(entries);
            Values = entries;
        }

        public void Read(Rsc7DataReader reader)
        {
            Name = reader.ReadUInt32();
            EnumKey = reader.ReadUInt32();
            EntriesRef = reader.ReadRawLstPtr<Rsc7MetaEnumValue>();
            EntriesCount = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            EntriesRef = reader.ReadRawLstItems(EntriesRef, EntriesCount);
            Values = EntriesRef.Items;
        }
        public void Write(Rsc7DataWriter writer)
        {
            EntriesCount = (uint)(EntriesRef.Items?.Length ?? 0);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(EnumKey);
            writer.WriteRawLstPtr(EntriesRef);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_14h);
        }

    }

    [TC(typeof(EXP))] public class Rsc7MetaEnumValue : Rsc7BlockBase, DataSchemaEnumValue
    {
        public override ulong BlockLength => 8;
        public JenkHash Name { get; set; }
        public int Value32;
        public long Value { get => Value32; set => Value32 = (int)value; }


        public override void Read(Rsc7DataReader reader)
        {
            Name = reader.ReadUInt32();
            Value32 = reader.ReadInt32();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(Name);
            writer.WriteInt32(Value32);
        }

        public override string ToString()
        {
            return $"{Name}: {Value32}";
        }
    }


    [TC(typeof(EXP))] public class Rsc7MetaData : Rsc7BlockBase
    {
        public override ulong BlockLength => 16;
        public JenkHash DataType { get; set; }
        public uint DataLength { get; set; }
        public Rsc7RawArr<byte> DataRef { get; private set; }
        public byte[] Data { get; set; }//just for convenience

        public override void Read(Rsc7DataReader reader)
        {
            DataType = reader.ReadUInt32();
            DataLength = reader.ReadUInt32();
            DataRef = reader.ReadRawArrPtr<byte>();
            DataRef = reader.ReadRawArrItems(DataRef, DataLength);
            Data = DataRef.Items;
        }
        public override void Write(Rsc7DataWriter writer)
        {
            DataLength = (uint)(Data?.Length ?? 0);
            DataRef = new(Data);
            writer.WriteUInt32(DataType);
            writer.WriteUInt32(DataLength);
            writer.WriteRawArrPtr(DataRef);
        }

        public override string ToString()
        {
            return $"{DataType}: {DataRef.Position} ({DataLength})";
        }
    }

    [TC(typeof(EXP))] public class Rsc7MetaEncryptedStrings : Rsc7BlockBase
    {
        public override ulong BlockLength => 4 + Count;// + PadCount;

        public uint Count { get; set; }
        public byte[] EncryptedData { get; set; }
        //public uint PadCount { get; set; }
        //public byte[] PadData { get; set; }
        //public string[] TestStrings { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            Count = BufferUtil.SwapBytes(reader.ReadUInt32()); //okay. so this is big endian
            EncryptedData = reader.ReadBytes((int)Count);
            //PadCount = (uint)((8 - (reader.Position % 8)) % 8);//maybe next block just needs to be aligned instead?
            //PadData = reader.ReadBytes((int)PadCount);

            ////none of these work :(
            //var strs = new List<string>();
            //foreach (var key in RPF7.Rpf7Crypto.PC_NG_KEYS)
            //{
            //    var decr = RPF7.Rpf7Crypto.DecryptNG(EncryptedData, key);
            //    strs.Add(Encoding.ASCII.GetString(decr));
            //}
            //TestStrings = strs.ToArray();
            //var test = RPF7.Rpf7Crypto.DecryptAES(EncryptedData);
            ////var test = BufferUtil.Decompress(test1);
            //var str = Encoding.ASCII.GetString(test);

            if (EncryptedData.Length % 16 != 0)
            { }

        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(BufferUtil.SwapBytes(Count));
            writer.WriteBytes(EncryptedData);
        }
    }



    [TC(typeof(EXP))] public struct Rsc7MetaPointer
    {
        public ulong Pointer { get; set; }
        public uint Unk0 { get { return (uint)(Pointer >> 32); } }
        public int BlockId { get { return (int)(Pointer & 0xFFF); } set { Pointer = (Pointer & 0xFFFFFFFFFFFFF000) + ((uint)value & 0xFFF); } }
        public int BlockIndex { get { return (int)(Pointer & 0xFFF) - 1; } set { BlockId = value + 1; } }
        public int DataOffset { get { return (int)((Pointer >> 12) & 0xFFFFF); } set { Pointer = (Pointer & 0xFFFFFFFF00000FFF) + (((uint)value << 12) & 0xFFFFF000); } }

        public override string ToString()
        {
            return $"Index: {BlockIndex}, Offset: {DataOffset}";
        }
    }

    [TC(typeof(EXP))] public struct Rsc7MetaArray
    {
        public Rsc7MetaPointer Pointer { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unk { get; set; }

        public override string ToString()
        {
            return $"{Pointer}, Count: {Count}, Capacity: {Capacity}";
        }
    }


}
