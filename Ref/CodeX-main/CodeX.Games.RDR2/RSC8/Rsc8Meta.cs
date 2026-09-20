using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8Meta : DataBagPack, Rsc8Block
    {
        public ulong FilePosition { get; set; }
        public ulong BlockLength => 0x60;
        public bool IsPhysical => false;
        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8BlockMap> BlockMap { get; set; }
        public uint Unknown_10h { get; set; } = 0x50524430;//"PRD0"
        public ushort Unknown_14h { get; set; } = 0x0079;//platform ID?
        public byte Unknown_16h { get; set; } = 0x00;
        public byte Unknown_17h { get; set; } = 0x00;
        public ulong Unknown_18h { get; set; } = 0;
        public uint RootBlockId { get; set; }
        public uint Unknown_24h { get; set; } = 0;
        public Rsc8RawLst<Rsc8MetaClass> ClassRefs { get; set; }
        public Rsc8RawLst<Rsc8MetaEnum> EnumRefs { get; set; }
        public Rsc8RawLst<Rsc8MetaData> DataBlocks { get; set; }
        public Rsc8Ptr<Rsc8MetaUnkData1> UnkData1 { get; set; }
        public ushort ClassCount { get; set; }
        public ushort EnumCount { get; set; }
        public ushort DataBlockCount { get; set; }
        public ushort Unknown_4Eh { get; set; } = 0x0000;
        public Rsc8Ptr<Rsc8MetaUnkData2> UnkData2 { get; set; }
        public ulong Unknown_58h { get; set; } = 0;

        public DataSchema Schema { get; set; }


        public Rsc8Meta()
        { }
        public Rsc8Meta(string xml)
        {
            Bag = DataBag2.FromXml(xml, Rpf8Schemas.RscSchema);
            BlockMap = new Rsc8Ptr<Rsc8BlockMap>(new Rsc8BlockMap() { VirtualPagesCount = 1 });
            UnkData1 = new Rsc8Ptr<Rsc8MetaUnkData1>(new Rsc8MetaUnkData1());
        }


        public void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc8BlockMap>();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt16();
            Unknown_16h = reader.ReadByte();
            Unknown_17h = reader.ReadByte();
            Unknown_18h = reader.ReadUInt64();
            RootBlockId = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt32();
            ClassRefs = reader.ReadRawLstPtr<Rsc8MetaClass>();
            EnumRefs = reader.ReadRawLstPtr<Rsc8MetaEnum>();
            DataBlocks = reader.ReadRawLstPtr<Rsc8MetaData>();
            UnkData1 = reader.ReadPtr<Rsc8MetaUnkData1>();
            ClassCount = reader.ReadUInt16();
            EnumCount = reader.ReadUInt16();
            DataBlockCount = reader.ReadUInt16();
            Unknown_4Eh = reader.ReadUInt16();
            UnkData2 = reader.ReadPtr<Rsc8MetaUnkData2>();
            Unknown_58h = reader.ReadUInt64();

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


            if (Unknown_10h != 0x50524430)
            { }
            if (Unknown_14h != 0x79)
            { }
            if (Unknown_16h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_24h != 0)
            { }
            if (Unknown_4Eh != 0)
            { }
            if (Unknown_58h != 0)
            { }
            if (UnkData1.Position == 0)
            { }

        }
        public void Write(Rsc8DataWriter writer)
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
            writer.WriteByte(Unknown_16h);
            writer.WriteByte(Unknown_17h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt32(RootBlockId);
            writer.WriteUInt32(Unknown_24h);
            writer.WriteRawLstPtr(ClassRefs);
            writer.WriteRawLstPtr(EnumRefs);
            writer.WriteRawLstPtr(DataBlocks);
            writer.WritePtr(UnkData1);
            writer.WriteUInt16(ClassCount);
            writer.WriteUInt16(EnumCount);
            writer.WriteUInt16(DataBlockCount);
            writer.WriteUInt16(Unknown_4Eh);
            writer.WritePtr(UnkData2);
            writer.WriteUInt64(Unknown_58h);
        }


        public static Rsc8Meta Load(byte[] data, Rpf8ResourceFileEntry re)
        {
            var r = new Rsc8DataReader(re, data);
            var meta = r.ReadBlock<Rsc8Meta>();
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
            var w = new Rsc8DataWriter();

            w.WriteBlock(this);

            var data = w.Build(3);

            return data;
        }


        public DataBag2 ReadRootObject()
        {
            var p = new Rsc8MetaPointer() { BlockId = (int)RootBlockId };
            var r = new Rsc8MetaReader(this);
            var bag = r.ReadObject(p);
            return bag;
        }
        public void WriteRootObject(DataBag2 bag)
        {
            var w = new Rsc8MetaWriter();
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

            ClassRefs = new Rsc8RawLst<Rsc8MetaClass>(classes);
            EnumRefs = new Rsc8RawLst<Rsc8MetaEnum>(enums);
            DataBlocks = new Rsc8RawLst<Rsc8MetaData>(blocks);
            RootBlockId = 1;//w.RootBlockId;

        }


        public Rsc8MetaData FindBlock(JenkHash name)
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
        public Rsc8MetaData GetRootBlock()
        {
            var blocks = DataBlocks.Items;
            if (blocks == null) return null;
            var rootind = (int)RootBlockId - 1;
            Rsc8MetaData block = null;
            if ((rootind >= 0) && (rootind < blocks.Length))
            {
                block = DataBlocks[rootind];
            }
            return block;
        }
        public Rsc8MetaData GetBlock(int id)
        {
            var blocks = DataBlocks.Items;
            if (blocks == null) return null;
            Rsc8MetaData block = null;
            var ind = id - 1;
            if ((ind >= 0) && (ind < blocks.Length))
            {
                block = DataBlocks[ind];
            }
            return block;
        }




        public static DataBagValueType GetEngineType(Rsc8MetaDataType t)
        {
            switch (t)
            {
                case Rsc8MetaDataType.Boolean: return DataBagValueType.Boolean;
                case Rsc8MetaDataType.SignedByte: return DataBagValueType.Int8;
                case Rsc8MetaDataType.UnsignedByte: return DataBagValueType.UInt8;
                case Rsc8MetaDataType.SignedShort: return DataBagValueType.Int16;
                case Rsc8MetaDataType.UnsignedShort: return DataBagValueType.UInt16;
                case Rsc8MetaDataType.SignedInt: return DataBagValueType.Int32;
                case Rsc8MetaDataType.UnsignedInt: return DataBagValueType.UInt32;
                case Rsc8MetaDataType.Float: return DataBagValueType.Float;
                case Rsc8MetaDataType.Float_XYZ: return DataBagValueType.Float3;
                case Rsc8MetaDataType.Float_XYZW: return DataBagValueType.Float4;
                case Rsc8MetaDataType.ByteEnum: return DataBagValueType.Enum8;
                case Rsc8MetaDataType.IntEnum: return DataBagValueType.Enum32;
                case Rsc8MetaDataType.ShortFlags: return DataBagValueType.Enum16;
                case Rsc8MetaDataType.IntFlags1: return DataBagValueType.Flags32;
                case Rsc8MetaDataType.IntFlags2: return DataBagValueType.Flags32;
                case Rsc8MetaDataType.Hash: return DataBagValueType.Hash;
                case Rsc8MetaDataType.Array: return DataBagValueType.Array;
                case Rsc8MetaDataType.ArrayOfChars: return DataBagValueType.Array;
                case Rsc8MetaDataType.ArrayOfBytes: return DataBagValueType.Array;
                case Rsc8MetaDataType.DataBlockPointer: return DataBagValueType.Object;
                case Rsc8MetaDataType.CharPointer: return DataBagValueType.String;
                case Rsc8MetaDataType.StructurePointer: return DataBagValueType.Object;
                case Rsc8MetaDataType.Structure: return DataBagValueType.Struct;
                case Rsc8MetaDataType.BinaryMap: return DataBagValueType.Lookup;
                case Rsc8MetaDataType.UnsignedLong: return DataBagValueType.UInt64;
                case Rsc8MetaDataType.GUID: return DataBagValueType.UInt64;
                case Rsc8MetaDataType.Float16: return DataBagValueType.UInt16;//TODO: support Half float in DataBag? 
                case Rsc8MetaDataType.FixedArray: return DataBagValueType.Array;
                case Rsc8MetaDataType.Vec3V: return DataBagValueType.Float4;//TODO: investigate this? is it 16 bytes?
                case Rsc8MetaDataType.Mat34V: return DataBagValueType.Float4x4;//is it 4x4? or only 3x4?
                default: return DataBagValueType.None;
            }
        }

    }

    [TC(typeof(EXP))] public class Rsc8MetaUnkData1 : Rsc8BlockBase
    {
        public override ulong BlockLength => DataLength + 12;
        public uint Unknown_0h { get; set; }
        public uint Unknown_4h { get; set; }
        public uint DataLength { get; set; }
        public byte[] Data { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_0h = reader.ReadUInt32();
            Unknown_4h = reader.ReadUInt32();
            DataLength = reader.ReadUInt32();
            Data = (DataLength > 0) ? reader.ReadBytes((int)DataLength) : null;

            switch (Unknown_0h)
            {
                case 1:
                case 2:
                case 0:
                    break;
                default:
                    break;
            }
            switch (Unknown_4h)
            {
                case 0x101:
                case 0x102:
                case 0:
                    break;
                default:
                    break;
            }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Unknown_0h);
            writer.WriteUInt32(Unknown_4h);
            writer.WriteUInt32(DataLength);
            writer.WriteBytes(Data);
        }
    }
    [TC(typeof(EXP))] public class Rsc8MetaUnkData2 : Rsc8BlockBase
    {
        public override ulong BlockLength => BlockCount * 16 + 4;
        public uint BlockCount { get; set; }
        public byte[] Data { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            BlockCount = reader.ReadUInt32();
            Data = reader.ReadBytes((int)BlockCount * 16);
        }
        public override void Write(Rsc8DataWriter writer)
        {
            BlockCount = (uint)Data.Length / 16;

            writer.WriteUInt32(BlockCount);
            writer.WriteBytes(Data);
        }
    }


    public class Rsc8MetaReader
    {
        public Rsc8Meta Meta;

        public Rsc8MetaReader(Rsc8Meta meta)
        {
            Meta = meta;
        }

        public DataBag2 ReadObject(Rsc8MetaPointer p, DataSchemaClass cls = null)
        {
            var block = Meta.GetBlock(p.BlockId);
            if (block?.Data == null) return null;
            var data = block.Data;
            var offset = p.DataOffset;
            var type = block.DataType;
            if (cls == null)
            {
                cls = Meta.Schema.GetClass(type);
                if (cls == null)
                {
                    return null;
                }
            }
            if (offset + cls.DataSize > data.Length)
            { return null; }//SOMETHING WENT WRONG
            return ReadObject(cls, data, offset);
        }
        public DataBag2 ReadObject(DataSchemaClass cls, byte[] data, int offset)
        {
            if (cls?.Fields == null) return null;

            var bag = new DataBag2(cls, data, offset);

            for (int i = 0; i < cls.Fields.Length; i++)
            {
                var field = cls.Fields[i];
                switch (field.DataType)
                {
                    case DataBagValueType.String:
                        var strinf = bag.GetStruct<Rsc8MetaArray>(field.Name);
                        if (strinf.Pointer.Pointer != 0)
                        {
                            var strblock = Meta.GetBlock(strinf.Pointer.BlockId);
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
                        var ccls = Meta.Schema.GetClass(field.TypeName);
                        if (ccls != null)
                        {
                            var cbag = ReadObject(ccls, data, offset + field.Offset);
                            bag.SetObject(field.Name, cbag);
                        }
                        else
                        { }
                        break;
                    case DataBagValueType.Object://pointer to whole data block
                        var optr = bag.GetStruct<Rsc8MetaPointer>(field.Name);
                        if (optr.Pointer != 0)
                        {
                            var oblk = Meta.GetBlock(optr.BlockId);
                            var ocls = Meta.Schema.GetClass(oblk.DataType);
                            if (ocls != null)//CAICondition blocks hit here (in perschars.rpf ymt's..)
                            {
                                var obj = ReadObject(optr);
                                bag.SetObject(field.Name, obj);
                            }
                            else
                            {
                                var blktyp = (Rsc8MetaDataType)(uint)oblk.DataType;
                                switch (blktyp)
                                {
                                    case Rsc8MetaDataType.UnsignedByte:
                                        bag.SetObject(field.Name, oblk.Data);
                                        break;
                                    default:
                                        break;
                                }
                            }
                        }
                        break;
                    case DataBagValueType.Array:
                        if (field.ArraySize == 0)//value is a pointer
                        {
                            var arrinf = bag.GetStruct<Rsc8MetaArray>(field.Name);
                            var ptr = arrinf.Pointer;
                            if (arrinf.Capacity != arrinf.Count)
                            { }
                            if (ptr.Pointer != 0)
                            {
                                object obj = null;
                                switch (field.ArrayType)
                                {
                                    case DataBagValueType.Object://array is a pointer array
                                        var ptrs = ReadArray<Rsc8MetaPointer>(arrinf);
                                        if (ptrs != null)
                                        {
                                            var oarr = new DataBag2[ptrs.Length];
                                            for (int j = 0; j < ptrs.Length; j++)
                                            {
                                                oarr[j] = ReadObject(ptrs[j]);
                                            }
                                            obj = oarr;
                                        }
                                        break;
                                    case DataBagValueType.Struct://array is a simple list of structs
                                        var scls = Meta.Schema.GetClass(field.TypeName);
                                        var arr = new DataBag2[arrinf.Count];
                                        for (int j = 0; j < arr.Length; j++)
                                        {
                                            var o = ReadObject(ptr, scls);
                                            arr[j] = o;
                                            var ocls = o?.Class ?? scls;
                                            if (ocls != null)
                                            {
                                                ptr.DataOffset += (int)ocls.DataSize;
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
                                    case DataBagValueType.UInt64:
                                        obj = ReadArray<ulong>(arrinf);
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
                        else
                        {
                            switch (field.ArrayType)
                            {
                                case DataBagValueType.Struct:
                                case DataBagValueType.Object:
                                    break;
                            }
                        }
                        break;

                    case DataBagValueType.Lookup:
                        var luinf = bag.GetStruct<Rsc8MetaLookup>(field.Name);//length is 24
                        if (luinf.Unk0 != 1)
                        { }//no hit?
                        if (luinf.Unk1 != 0)
                        { }//no hit?
                        if (luinf.Count > 0)
                        {
                            var lublk = Meta.GetBlock(luinf.Pointer.BlockId);
                            if (lublk != null)
                            {
                                var lucls = Meta.Schema.GetClass(lublk.DataType);
                                if (lucls != null)
                                {
                                    var ptr = luinf.Pointer;
                                    var itmfld = lucls.GetField(0x063FA3F2);//"Item"
                                    if (itmfld != null)
                                    {
                                        itmfld.TypeName = field.TypeName;//need to update this here as the lookup class doesn't have these set!
                                        if (field.TypeName == 0x17)//scenarios hit here, ConditionalAnimMappings
                                        {
                                            itmfld.ArrayType = Rsc8Meta.GetEngineType((Rsc8MetaDataType)(uint)field.TypeName);
                                            itmfld.TypeName = 0;
                                        }
                                    }
                                    else
                                    { }

                                    var arr = new DataBag2[luinf.Count];
                                    for (int j = 0; j < arr.Length; j++)
                                    {
                                        var o = ReadObject(ptr, lucls);
                                        arr[j] = o;
                                        ptr.DataOffset += (int)lucls.DataSize;
                                    }
                                    bag.SetObject(field.Name, arr);
                                }
                                else
                                { }
                            }
                            else
                            { }
                        }
                        else if (luinf.Pointer.Pointer != 0)
                        { }//no hit?
                        break;

                }
            }

            return bag;
        }

        public T[] ReadArray<T>(Rsc8MetaArray arr) where T: unmanaged
        {
            var ptr = arr.Pointer;
            var block = Meta.GetBlock(ptr.BlockId);
            if (block?.Data == null) return null;
            return BufferUtil.ReadArray<T>(block.Data, ptr.DataOffset, arr.Count);
        }
    }

    public class Rsc8MetaWriter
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
            public Rsc8MetaPointer AddObject(object o, int length)
            {
                Align();
                var p = new Rsc8MetaPointer();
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
        public int MaxBlockLength = 0xFFFFF;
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
        public HashSet<Rsc8MetaClass> Structs = new HashSet<Rsc8MetaClass>();
        public HashSet<Rsc8MetaEnum> Enums = new HashSet<Rsc8MetaEnum>();
        private void AddStruct(Rsc8MetaClass s)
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
                        var enu = s.Schema.GetEnum(f.TypeName) as Rsc8MetaEnum;
                        Enums.Add(enu);
                        break;
                    case DataBagValueType.Struct:
                        var sub = s.Schema.GetClass(f.TypeName) as Rsc8MetaClass;
                        AddStruct(sub);
                        break;
                    case DataBagValueType.Array:
                        if (f.ArraySize > 0)
                        {
                            var sub2 = s.Schema.GetClass(f.TypeName) as Rsc8MetaClass;
                            AddStruct(sub2);
                        }
                        break;
                    case DataBagValueType.Lookup:
                        //var sub3 = s.Schema.GetClass(f.TypeName) as Rsc8MetaClass;
                        //AddStruct(sub3);
                        break;
                    case DataBagValueType.Object:
                        break;
                }
            }
        }

        public Rsc8MetaPointer WriteObject(DataBag2 bag)
        {
            var p = new Rsc8MetaPointer();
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
            var rsccls = cls as Rsc8MetaClass;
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
                        var stra = new Rsc8MetaArray();
                        if (!string.IsNullOrEmpty(str))
                        {
                            var strbytes = Encoding.ASCII.GetBytes(str);
                            var strblock = GetBlock((uint)Rsc8MetaDataType.SignedByte, strbytes.Length);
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
                        var bptr = new Rsc8MetaPointer();
                        if (bobj != null)
                        {
                            if (bobj is byte[] barr)
                            {
                                var bblock = GetBlock((uint)Rsc8MetaDataType.UnsignedByte, barr.Length, true);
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
                            var arrinf = new Rsc8MetaArray();
                            if (aobj != null)
                            {
                                switch (field.ArrayType)
                                {
                                    case DataBagValueType.Object://array is a pointer array
                                        var oarr = aobj as DataBag2[];
                                        if (oarr != null)
                                        {
                                            var ptrs = new Rsc8MetaPointer[oarr.Length];
                                            for (int i = 0; i < oarr.Length; i++)
                                            {
                                                ptrs[i] = WriteObject(oarr[i]);
                                            }
                                            arrinf = WriteArray(ptrs, Rsc8MetaDataType.StructurePointer);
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
                                        arrinf = WriteArray(aobj as float[], Rsc8MetaDataType.Float);
                                        break;
                                    case DataBagValueType.Float3:
                                        arrinf = WriteArray(aobj as Vector4[], Rsc8MetaDataType.Float_XYZ);//these are packed as float4...
                                        break;
                                    case DataBagValueType.UInt8:
                                        arrinf = WriteArray(aobj as byte[], Rsc8MetaDataType.UnsignedByte);
                                        break;
                                    case DataBagValueType.UInt16:
                                        arrinf = WriteArray(aobj as ushort[], Rsc8MetaDataType.UnsignedShort);
                                        break;
                                    case DataBagValueType.UInt32:
                                        arrinf = WriteArray(aobj as uint[], Rsc8MetaDataType.UnsignedInt);
                                        break;
                                    case DataBagValueType.UInt64:
                                        arrinf = WriteArray(aobj as ulong[], Rsc8MetaDataType.UnsignedLong);
                                        break;
                                    case DataBagValueType.Hash:
                                        arrinf = WriteArray(aobj as JenkHash[], Rsc8MetaDataType.Hash);
                                        break;
                                    default:
                                        break;
                                }
                            }
                            bag.SetStruct(fn, ref arrinf);
                        }
                        break;
                    case DataBagValueType.Lookup:
                        var larr = bag.GetArray<DataBag2>(fn);
                        var linf = new Rsc8MetaLookup();
                        if ((larr != null) && (larr.Length > 0))
                        {
                            var kvp0 = larr[0];
                            var kvpcls = kvp0?.Class;
                            var lcls = GetLookupClass(rsccls, field, kvpcls);
                            var lsiz = (int)lcls.DataSize;
                            var tsiz = lsiz * larr.Length;
                            var lblk = GetBlock(lcls.Name, tsiz);
                            var lptr = lblk.AddObject(larr, tsiz);
                            var lw = lblk.Writer;
                            for (int i = 0; i < larr.Length; i++)
                            {
                                var icls = GetLookupClass(rsccls, field, larr[i].Class);
                                if (icls != lcls)
                                { }
                                lw.Position = lptr.DataOffset + (lsiz * i);
                                var lv = GetLookupValue(larr[i], lcls);
                                WriteFields(lv, lw);
                            }
                            linf.Pointer = lptr;
                            linf.Count = (ushort)larr.Length;
                            linf.Capacity = linf.Count;
                            AddStruct(lcls);
                        }
                        linf.Unk0 = 1;
                        bag.SetStruct(fn, ref linf);
                        break;
                }

            }

            w.Position = offset;
            w.Write(bag.Data, bag.Offset, clen);
        }



        public Rsc8MetaArray WriteArray<T>(T[] items, Rsc8MetaDataType dataType) where T : unmanaged
        {
            if (items == null) return new Rsc8MetaArray();
            if (items.Length == 0) return new Rsc8MetaArray();
            var typeid = (uint)dataType;
            var data = BufferUtil.GetByteArray(items);
            var bsiz = data.Length;
            var arr = new Rsc8MetaArray();
            var blk = GetBlock(typeid, bsiz);
            arr.Pointer = blk.AddObject(items, bsiz);
            arr.Count = (ushort)items.Length;
            arr.Capacity = arr.Count;
            var w = blk.Writer;
            w.Position = arr.Pointer.DataOffset;
            w.Write(data);
            return arr;
        }


        private Dictionary<DataSchemaField, Rsc8MetaClass> LookupClasses = new Dictionary<DataSchemaField, Rsc8MetaClass>();
        private Rsc8MetaClass GetLookupClass(Rsc8MetaClass rsccls, DataSchemaField field, DataSchemaClass kvpcls)
        {
            if (kvpcls == null) return null;
            var kfld = kvpcls.GetField(0x6098A50E);//"Key"
            var ifld = kvpcls.GetField(0x063FA3F2);//"Item"
            if (kfld == null) return null;
            if (ifld == null) return null;
            var schema = rsccls.Schema;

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

            var kent = new Rsc8MetaClassEntry(0x6098A50E, 0, Rsc8MetaDataType.Hash, 0, 0, 0);//"Key"
            var ient = new Rsc8MetaClassEntry(0x063FA3F2, 8, Rsc8MetaDataType.Structure, 0, 0, 0);//"Item"
            var slen = 16u;

            var i32 = false;

            switch (kfld.DataType)
            {
                case DataBagValueType.Hash: kent.DataType = Rsc8MetaDataType.Hash; break;
                case DataBagValueType.UInt32: kent.DataType = Rsc8MetaDataType.UnsignedInt; break;
                default:
                    break;
            }
            switch (ifld.DataType)
            {
                case DataBagValueType.Struct: ient.DataType = Rsc8MetaDataType.Structure; ient.TypeName = ifld.TypeName; break;
                case DataBagValueType.Array: ient.DataType = Rsc8MetaDataType.Array; break;
                default:
                    break;
            }


            foreach (var kvp in LookupClasses)
            {
                var lcls = kvp.Value;
                var lk = lcls.EntriesRef.Items[0];
                var li = lcls.EntriesRef.Items[1];
                if ((lk.DataType == kent.DataType) &&
                    (lk.TypeName == kent.TypeName) &&
                    (li.DataType == ient.DataType) &&
                    (li.TypeName == ient.TypeName) &&
                    (li.ReferenceTypeIndex == ient.ReferenceTypeIndex))
                {
                    LookupClasses[field] = lcls;
                    return lcls;
                }
            }


            var sunk = 0x300u;
            var skey = 0u; //TODO: figure out how to calculate this??
            var iref = (ushort)0;
            switch (field.Name) //really not ideal to be having this switch here.
            {
                case 0x2e908cb7: slen = 0x28; skey = 0x37523b0d;             break;//0x28, Hash, Struct 0x4712787b
                case 0xd41793f6: slen = 0x18; skey = 0xe914f3fe; iref = 1;   break;//0x18, uint, Array refind:1
                case 0xa4499c0a: slen = 0x28; skey = 0x37523b0d;             break;//0x28, Hash, Struct 0x4712787b  //"CoverPointSets"
                case 0xb4a558a9: slen = 0x08; skey = 0xe12e8810; i32 = true; break;//0x08, Hash, Struct 0x5a20fad3
                case 0xdcfac098: slen = 0x18; skey = 0xc9b3254f; iref = 5;   break;//0x18, Hash, Array refind:5
                case 0x54c2d719: slen = 0x18; skey = 0x3fa7ab67; iref = 16;  break;//0x18, Hash, Array refind:16 (ulong array)  //"ConditionalAnimMappings"
                default:
                    break;
            }
            ient.ReferenceTypeIndex = iref;

            if (iref != 0)
            {
                ient.DataType = Rsc8MetaDataType.Array;
                ient.TypeName = 0;
            }

            if (i32)
            {
                ient.Offset = 4;
                slen = 8;
            }


            var cls = new Rsc8MetaClass(nameHash, skey, sunk, slen, kent, ient);
            cls.BuildFieldsLookup(rsccls.Schema);

            var itmfld = cls.Fields[1];
            if (field.Name == 0x54c2d719)//need to convert this field to ulong array..
            {
                itmfld.DataType = DataBagValueType.Array;
                itmfld.ArrayType = DataBagValueType.UInt64;
                itmfld.TypeName = 0;
            }
            if ((field.Name == 0xd41793f6) || (field.Name == 0xdcfac098))
            {
                itmfld.DataType = DataBagValueType.Array;
                itmfld.ArrayType = DataBagValueType.Struct;
                itmfld.TypeName = ifld.TypeName;
            }


            LookupClasses[field] = cls;
            return cls;

        }
        private DataBag2 GetLookupValue(DataBag2 orig, Rsc8MetaClass newcls)
        {
            if (newcls == null) return null;
            var kfld = newcls.GetField(0x6098A50E);//"Key"
            var ifld = newcls.GetField(0x063FA3F2);//"Item"

            var bag = new DataBag2(newcls);

            switch (kfld.DataType)
            {
                case DataBagValueType.Hash: bag.SetHash(0x6098A50E, orig.GetHash(0x6098A50E)); break;
                case DataBagValueType.UInt32: bag.SetUInt32(0x6098A50E, orig.GetUInt32(0x6098A50E)); break;
                default:
                    break;
            }
            switch (ifld.DataType)
            {
                case DataBagValueType.Struct:
                    bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2));
                    break;
                case DataBagValueType.Array:
                    bag.SetObject(0x063FA3F2, orig.GetObject(0x063FA3F2));
                    break;
                default:
                    break;
            }

            return bag;
        }

        public Rsc8MetaClass[] GetClasses()
        {
            var list = new List<Rsc8MetaClass>();
            foreach (var s in Structs)
            {
                list.Add(s);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
        public Rsc8MetaEnum[] GetEnums()
        {
            var list = new List<Rsc8MetaEnum>();
            foreach (var e in Enums)
            {
                list.Add(e);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
        public Rsc8MetaData[] GetBlocks()
        {
            var list = new List<Rsc8MetaData>();
            foreach (var b in Blocks)
            {
                var d = new Rsc8MetaData();
                d.DataType = b.Type;
                d.Data = b.GetData();
                list.Add(d);
            }
            return (list.Count > 0) ? list.ToArray() : null;
        }
    }


    [TC(typeof(EXP))] public class Rsc8MetaClass : DataSchemaClass, Rsc8Block
    {
        public ulong BlockLength => 32;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public JenkHash Name { get; set; } //inherited from DataSchemaClass
        public uint StructureKey { get; set; }
        public uint Unknown_8h { get; set; }
        public uint Unknown_Ch { get; set; } = 0x00000000;
        public Rsc8RawArr<Rsc8MetaClassEntry> EntriesRef { get; private set; }
        //public uint DataSize { get; set; } //inherited from DataSchemaClass
        public ushort Unknown_1Ch { get; set; } = 0x0000;
        public ushort EntriesCount { get; private set; }

        public Rsc8MetaClass()
        { }
        public Rsc8MetaClass(JenkHash name, uint key, uint unknown, uint length, params Rsc8MetaClassEntry[] entries)
        {
            Name = name;
            StructureKey = key;
            Unknown_8h = unknown;
            DataSize = length;
            EntriesRef = new Rsc8RawArr<Rsc8MetaClassEntry>() { Items = entries };

            BuildFieldsFromEntries();
        }

        public void Read(Rsc8DataReader reader)
        {
            Name = reader.ReadUInt32();
            StructureKey = reader.ReadUInt32();
            Unknown_8h = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            EntriesRef = reader.ReadRawArrPtr<Rsc8MetaClassEntry>();
            DataSize = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt16();
            EntriesCount = reader.ReadUInt16();
            EntriesRef = reader.ReadRawArrItems(EntriesRef, EntriesCount);
            BuildFieldsFromEntries();

            switch (Unknown_8h)
            {
                case 0:
                case 256:
                case 512:
                case 768:
                case 1024:
                    break;
                default:
                    break;
            }
        }
        public void Write(Rsc8DataWriter writer)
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

            var ismapinfo = ((Name == 0x100) || (Name == 0x101));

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
                    f.DataType = Rsc8Meta.GetEngineType(e.DataType);
                    switch (e.DataType)
                    {
                        case Rsc8MetaDataType.Array:
                            if (ismapinfo)//in mapinfo classes, array reference indexes refer to the parent class....
                            {
                                f.ArrayType = DataBagValueType.Struct;
                            }
                            else
                            {
                                var arrentry = entries[e.ReferenceTypeIndex];
                                f.ArrayType = Rsc8Meta.GetEngineType(arrentry.DataType);
                                switch (arrentry.DataType)
                                {
                                    case Rsc8MetaDataType.Structure:
                                        f.TypeName = arrentry.TypeName;
                                        break;
                                    case Rsc8MetaDataType.StructurePointer:
                                        f.TypeName = arrentry.TypeName;
                                        break;
                                    case Rsc8MetaDataType.Float_XYZ:
                                    case Rsc8MetaDataType.Float:
                                    case Rsc8MetaDataType.UnsignedInt:
                                    case Rsc8MetaDataType.UnsignedShort:
                                    case Rsc8MetaDataType.UnsignedByte:
                                    case Rsc8MetaDataType.Hash:
                                        break;
                                    default:
                                        break;
                                }
                            }
                            break;
                        case Rsc8MetaDataType.ArrayOfBytes: //this is maybe meaning to treat it as a byte array? ie don't bother to decode - GPU data?
                            f.ArraySize = (uint)e.TypeName;//embedded array with this length
                            f.ArrayType = DataBagValueType.UInt8;
                            f.TypeName = 0;
                            if (ismapinfo)
                            { }
                            else
                            {
                                var arrentry = entries[e.ReferenceTypeIndex];
                                f.ArrayType = Rsc8Meta.GetEngineType(arrentry.DataType);
                            }
                            break;
                        case Rsc8MetaDataType.ArrayOfChars:
                            f.ArraySize = (uint)e.TypeName;//embedded array with this length
                            f.ArrayType = DataBagValueType.Char;
                            f.TypeName = 0;
                            break;
                        case Rsc8MetaDataType.FixedArray:
                            if (ismapinfo)
                            { }
                            f.ArraySize = (uint)e.TypeName;
                            var farrentry = entries[e.ReferenceTypeIndex];
                            f.ArrayType = Rsc8Meta.GetEngineType(farrentry.DataType);
                            switch (farrentry.DataType)
                            {
                                case Rsc8MetaDataType.Structure:
                                    f.TypeName = farrentry.TypeName;
                                    break;
                                case Rsc8MetaDataType.StructurePointer:
                                    f.TypeName = farrentry.TypeName;
                                    break;
                                case Rsc8MetaDataType.Hash:
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case Rsc8MetaDataType.BinaryMap:
                            if (ismapinfo)
                            { }
                            var kentry = entries[e.TypeName & 0xFFFF];
                            var ientry = entries[(e.TypeName >> 16) & 0xFFFF];
                            f.ArrayType = Rsc8Meta.GetEngineType(kentry.DataType);
                            f.TypeName = ientry.TypeName;//it's eg 0x100 or 0x101.. but that's still used as a block type name!
                            if (ientry.DataType == Rsc8MetaDataType.Array)
                            {
                                var iaentry = entries[ientry.ReferenceTypeIndex];
                                switch (iaentry.DataType)
                                {
                                    case Rsc8MetaDataType.Structure:
                                        f.TypeName = iaentry.TypeName;
                                        break;
                                    case Rsc8MetaDataType.UnsignedLong:
                                        f.TypeName = (uint)iaentry.DataType;
                                        break;
                                    default:
                                        break;
                                }
                                if (f.TypeName == 0)
                                { }
                            }
                            break;
                    }
                    fields[fi] = f;
                    fi++;
                }
            }
            Fields = fields;



        }
    }

    [TC(typeof(EXP))] public struct Rsc8MetaClassEntry
    {
        public JenkHash Name { get; set; }
        public int Offset { get; set; }
        public Rsc8MetaDataType DataType { get; set; }
        public byte Unknown_9h { get; set; }
        public ushort ReferenceTypeIndex { get; set; }
        public JenkHash TypeName { get; set; }

        public Rsc8MetaClassEntry(JenkHash name, int offset, Rsc8MetaDataType dataType, byte unk9h, ushort referenceTypeIndex, JenkHash typeName)
        {
            Name = name;
            Offset = offset;
            DataType = dataType;
            Unknown_9h = unk9h;
            ReferenceTypeIndex = referenceTypeIndex;
            TypeName = typeName;

            switch (Unknown_9h)
            {
                case 0:
                case 4:
                    break;
                default:
                    break;
            }
        }

        public override string ToString()
        {
            return $"{Offset}: {DataType}: {TypeName}: {Name}";
        }

    }

    public enum Rsc8MetaDataType : byte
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
        Structure = 0x05, // has structure name hash in info, OCCURS IN ARRAY
        GUID = 0x8,
        UnsignedLong = 0x17,
        Vec3V = 0x31,
        FixedArray = 0x53,
        Float16 = 0x20,
        Mat34V = 0x36,
        BinaryMap = 0x71,
    }

    [TC(typeof(EXP))] public class Rsc8MetaEnum : DataSchemaEnum, Rsc8Block
    {
        public ulong BlockLength => 24;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public JenkHash Name { get; set; }//inherited from DataSchemaEnum
        public uint EnumKey { get; set; }
        public Rsc8RawLst<Rsc8MetaEnumValue> EntriesRef { get; private set; }
        public uint EntriesCount { get; private set; }
        public uint Unknown_14h { get; set; } = 0x00000000;

        public Rsc8MetaEnum()
        { }
        public Rsc8MetaEnum(JenkHash name, uint key, params Rsc8MetaEnumValue[] entries)
        {
            Name = name;
            EnumKey = key;
            EntriesRef = new Rsc8RawLst<Rsc8MetaEnumValue>() { Items = entries };
            Values = entries;
        }

        public void Read(Rsc8DataReader reader)
        {
            Name = reader.ReadUInt32();
            EnumKey = reader.ReadUInt32();
            EntriesRef = reader.ReadRawLstPtr<Rsc8MetaEnumValue>();
            EntriesCount = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            EntriesRef = reader.ReadRawLstItems(EntriesRef, EntriesCount);
            Values = EntriesRef.Items;
        }

        public void Write(Rsc8DataWriter writer)
        {
            EntriesCount = (uint)(EntriesRef.Items?.Length ?? 0);

            writer.WriteUInt32(Name);
            writer.WriteUInt32(EnumKey);
            writer.WriteRawLstPtr(EntriesRef);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_14h);
        }

    }

    [TC(typeof(EXP))] public class Rsc8MetaEnumValue : Rsc8BlockBase, DataSchemaEnumValue
    {
        public override ulong BlockLength => 16;
        public long Value { get; set; }
        public JenkHash Name { get; set; }
        public uint Unknown_0Ch { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Value = reader.ReadInt64();
            Name = reader.ReadUInt32();
            Unknown_0Ch = reader.ReadUInt32();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteInt64(Value);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_0Ch);
        }

        public override string ToString()
        {
            return $"{Name}: {Value}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8MetaData : Rsc8BlockBase
    {
        public override ulong BlockLength => 16;
        public JenkHash DataType { get; set; }
        public uint DataLength { get; set; }
        public Rsc8RawArr<byte> DataRef { get; private set; }
        public byte[] Data { get; set; }//just for convenience

        public override void Read(Rsc8DataReader reader)
        {
            DataType = reader.ReadUInt32();
            DataLength = reader.ReadUInt32();
            DataRef = reader.ReadRawArrPtr<byte>();
            DataRef = reader.ReadRawArrItems(DataRef, DataLength);
            Data = DataRef.Items;
        }

        public override void Write(Rsc8DataWriter writer)
        {
            DataLength = (uint)(Data?.Length ?? 0);
            DataRef = new Rsc8RawArr<byte>(Data);

            writer.WriteUInt32(DataType);
            writer.WriteUInt32(DataLength);
            writer.WriteRawArrPtr(DataRef);
        }
        public override string ToString()
        {
            return $"{DataType}: {DataRef.Position} ({DataLength})";
        }
    }



    [TC(typeof(EXP))] public struct Rsc8MetaPointer
    {
        public ulong Pointer { get; set; }
        public uint Unk0 { get { return (uint)(Pointer >> 40); } }
        public uint Unk1 { get { return (uint)((Pointer >> 16) & 0xF); } }//is this really part of BlockId?
        public int BlockId { get { return (int)(Pointer & 0xFFFF); } set { Pointer = (Pointer & 0xFFFFFFFFFFFF0000) + ((uint)value & 0xFFFF); } }
        public int BlockIndex { get { return (int)(Pointer & 0xFFFF) - 1; } set { BlockId = value + 1; } }
        public int DataOffset { get { return (int)((Pointer >> 20) & 0xFFFFF); } set { Pointer = (Pointer & 0xFFFFFF00000FFFFF) + (((ulong)value & 0xFFFFF) << 20); } }

        public override string ToString()
        {
            return $"Index: {BlockIndex}, Offset: {DataOffset}";
        }
    }

    [TC(typeof(EXP))] public struct Rsc8MetaArray
    {
        public Rsc8MetaPointer Pointer { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unk { get; set; }

        public override string ToString()
        {
            return $"{Pointer}, Count: {Count}, Capacity: {Capacity}";
        }
    }

    [TC(typeof(EXP))] public struct Rsc8MetaLookup
    {
        public ulong Unk0 { get; set; }
        public Rsc8MetaPointer Pointer { get; set; }
        public ushort Count { get; set; }
        public ushort Capacity { get; set; }
        public uint Unk1 { get; set; }

        public override string ToString()
        {
            return $"{Pointer}, Count: {Count}, Capacity: {Capacity}";
        }
    }


}
