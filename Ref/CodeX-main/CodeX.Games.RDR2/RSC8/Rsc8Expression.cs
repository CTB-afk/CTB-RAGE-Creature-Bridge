using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8ExpressionDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x70;
        public ulong Unknown_10h;//0
        public ulong Unknown_18h;//0
        public ulong Unknown_20h;//0
        public ulong Unknown_28h;//0
        public ulong Unknown_30h;//0
        public Rsc8StrA NameRef;
        public Rsc8PtrArr<Rsc8ExpressionDictionaryEntry> Entries { get; set; }
        public uint EntriesCount;//total number of entries in the dictionary
        public uint Unknown_5Ch = 0x01000000;//flags?
        public ulong Unknown_60h;//0
        public JenkHash NameHash;
        public uint Unknown_6Ch;//0
        public string Name { get; set; }
        public Rsc8Expression[] Expressions
        {
            get
            {
                var list = Rsc8DataMap.Flatten(Entries.Items, e => e.Item.Item);
                //list.Sort((a, b) => a.Name.CompareTo(b.Name));//TODO: check if sorting of final Entries items is ok in game!
                return list.ToArray();
            }
        }
        public Dictionary<uint, Rsc8Expression> Dict;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            NameRef = reader.ReadStrA();
            Entries = reader.ReadPtrArr<Rsc8ExpressionDictionaryEntry>();
            EntriesCount = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt32();
            Unknown_60h = reader.ReadUInt64();
            NameHash = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadUInt32();

            Name = NameRef.Value ?? "";
            JenkIndex.Ensure(Path.GetFileNameWithoutExtension(Name), "RDR2");
            CreateDict();

            if (NameHash != new JenkHash(Name))
            { }
            if (Unknown_10h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_5Ch != 0x01000000)
            { }
            if (Unknown_60h != 0)
            { }
            if (Unknown_6Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteStrA(NameRef);
            writer.WritePtrArr(Entries);
            writer.WriteUInt32(EntriesCount);
            writer.WriteUInt32(Unknown_5Ch);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Unknown_6Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc8Expression>("Expressions"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteNodeArray("Expressions", Expressions);
        }

        public void Build(IEnumerable<Rsc8Expression> expressions)
        {
            var entries = new List<Rsc8ExpressionDictionaryEntry>();
            foreach (var exp in expressions)
            {
                var entry = new Rsc8ExpressionDictionaryEntry();
                entry.Hash = new JenkHash(Path.GetFileNameWithoutExtension(exp.Name ?? ""));
                entry.Item = new Rsc8Ptr<Rsc8Expression>(exp);
                entries.Add(entry);
            }
            if (entries.Count > 0)
            {
                var newlst = Rsc8DataMap.Build(entries, false, false, Entries.Items);
                Entries = new Rsc8PtrArr<Rsc8ExpressionDictionaryEntry>(newlst.ToArray()) { Capacity = 0 };
            }
            else
            {
                Entries = new(new Rsc8ExpressionDictionaryEntry[11]) { Capacity = 0 };
            }
            EntriesCount = (uint)entries.Count;
        }
        public void CreateDict()
        {
            Dict = Rsc8DataMap.GetDictionary(Entries.Items, e => e.Item.Item);
            foreach (var entry in Dict)
            {
                if (entry.Value == null) continue;
                entry.Value.Owner.Item = this;
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionDictionaryEntry : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8ExpressionDictionaryEntry>
    {
        public override ulong BlockLength => 0x20;
        public uint MapKey { get => Hash; }
        public Rsc8ExpressionDictionaryEntry MapNext { get => Next.Item; set => Next = new(value); }
        public JenkHash Hash;
        public uint Unknown_04h;//0
        public Rsc8Ptr<Rsc8Expression> Item;
        public Rsc8Ptr<Rsc8ExpressionDictionaryEntry> Next;
        public ulong Unknown_18h;//0

        public override void Read(Rsc8DataReader reader)
        {
            Hash = (JenkHash)reader.ReadUInt32();
            Unknown_04h = reader.ReadUInt32();
            Item = reader.ReadPtr<Rsc8Expression>();
            Next = reader.ReadPtr<Rsc8ExpressionDictionaryEntry>();
            Unknown_18h = reader.ReadUInt64();

            if (Unknown_04h != 0)
            { }
            if (Unknown_18h != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(Hash);
            writer.WriteUInt32(Unknown_04h);
            writer.WritePtr(Item);
            writer.WritePtr(Next);
            writer.WriteUInt64(Unknown_18h);
        }

        public override string ToString()
        {
            return $"{Hash} : {Item.Item}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8Expression : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0xA0;
        public ulong VFT { get; set; }
        public ulong Unknown_08h { get; set; } //0
        public ulong UsageCount { get; set; } = 1; //1
        public Rsc8Ptr<Rsc8ExpressionDictionary> Owner;//0x50000000, ptr
        public ulong Unknown_20h { get; set; } //0
        public ulong Unknown_28h { get; set; } //0
        public Rsc8PtrArr<Rsc8ExpressionStream> Streams { get; set; }
        public Rsc8Arr<Rsc8ExpressionTrack> Tracks { get; set; }
        public Rsc8Arr<Rsc8ExpressionSpring> Springs { get; set; }
        public Rsc8Arr<JenkHash> Variables { get; set; }
        public Rsc8StrA NameRef { get; set; }
        public uint Unknown_80h { get; set; }//?
        public uint Signature { get; set; }
        public uint MaxStreamSize { get; set; } // max length of any item in Streams
        public ushort Unknown_8Ch { get; set; } // 3 or 2
        public ushort Unknown_8Eh { get; set; } //?
        public Rsc8Ptr<Rsc8ClipPropertyMap> PropertyMap { get; set; }
        public ulong Unknown_98h { get; set; } //0


        public string Name { get; set; }
        public string ShortName { get; set; }



        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            UsageCount = reader.ReadUInt64();//usage count?
            Owner = reader.ReadPtrPtr<Rsc8ExpressionDictionary>();//don't need to read the actual reference here
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Streams = reader.ReadPtrArr<Rsc8ExpressionStream>();
            Tracks = reader.ReadArr<Rsc8ExpressionTrack>();
            Springs = reader.ReadArr<Rsc8ExpressionSpring>();
            Variables = reader.ReadArr<JenkHash>();
            NameRef = reader.ReadStrA();
            Unknown_80h = reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            MaxStreamSize = reader.ReadUInt32();
            Unknown_8Ch = reader.ReadUInt16();
            Unknown_8Eh = reader.ReadUInt16();
            PropertyMap = reader.ReadPtr<Rsc8ClipPropertyMap>();
            Unknown_98h = reader.ReadUInt64();
            
            Name = NameRef.Value;
            ShortName = Path.GetFileNameWithoutExtension(Name ?? "").ToLowerInvariant();
            JenkIndex.Ensure(ShortName, "RDR2");


            if (VFT != 0)
            { }
            if (Unknown_08h != 0)
            { }
            if (UsageCount != 1)
            { }
            if (Owner.Position != 0x50000000)
            { }
            if (Unknown_20h != 0)
            { }
            if (Unknown_28h != 0)
            { }
            switch (Unknown_8Ch)//TODO: CALCULATE THIS?
            {
                case 3:
                case 7:
                case 6:
                    break;
                default:
                    break;
            }
            switch (Unknown_8Eh)//TODO: CALCULATE THIS?
            {
                case 0xf1:
                case 0x191:
                case 0:
                case 0x1a7:
                case 0x119:
                case 0xc7:
                case 0xf3:
                case 0x224:
                case 0x12e:
                case 0x1a3:
                case 5:
                case 0x11f:
                case 0x227:
                case 0x135:
                case 0x199:
                    break;//etc
                default:
                    break;
            }
            if (PropertyMap.Position == 0)
            { }
            if (Unknown_98h != 0)
            { }

        }
        public override void Write(Rsc8DataWriter writer)
        {
            NameRef = new(Name);
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(UsageCount);
            writer.WriteUInt64(0x50000000);//Ptr(Owner);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WritePtrArr(Streams);
            writer.WriteArr(Tracks);
            writer.WriteArr(Springs);
            writer.WriteArr(Variables);
            writer.WriteStrA(NameRef);
            writer.WriteUInt32(Unknown_80h);
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(MaxStreamSize);
            writer.WriteUInt16(Unknown_8Ch);
            writer.WriteUInt16(Unknown_8Eh);
            writer.WritePtr(PropertyMap);
            writer.WriteUInt64(Unknown_98h);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Signature = reader.ReadUInt32("Signature");
            Unknown_8Ch = reader.ReadUInt16("Unknown_8C");
            Unknown_8Eh = reader.ReadUInt16("Unknown_8E");
            Streams = new(reader.ReadNodeArray<Rsc8ExpressionStream>("Streams"));
            Tracks = new(reader.ReadStructArray<Rsc8ExpressionTrack>("Tracks"));
            Springs = new(reader.ReadStructArray<Rsc8ExpressionSpring>("Springs"));
            PropertyMap = new(new(this, reader.ReadNodeArray<Rsc8ClipProperty>("Properties")));
            ShortName = Path.GetFileNameWithoutExtension(Name ?? "").ToLowerInvariant();
            JenkIndex.Ensure(ShortName, "RDR2");

            //UpdateSprings();
            UpdateVariables();
            UpdateMaxStreamSize();
            UpdateJumpInstructions();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt32("Signature", Signature);
            writer.WriteUInt16("Unknown_8C", Unknown_8Ch);
            writer.WriteUInt16("Unknown_8E", Unknown_8Eh);
            writer.WriteNodeArray("Streams", Streams.Items);
            writer.WriteStructArray("Tracks", Tracks.Items);
            writer.WriteStructArray("Springs", Springs.Items);
            writer.WriteNodeArray("Properties", PropertyMap.Item?.Properties);
        }

        public void UpdateSprings()
        {
            //not used - currently just included in XML
            var springs = new List<Rsc8ExpressionSpring>();
            if (Streams.Items != null)
            {
                foreach (var stream in Streams.Items)
                {
                    foreach (var node in stream.Instructions)
                    {
                        if (node is Rsc8ExpressionOpSpring instr)
                        {
                            springs.Add(instr.SpringDescription);
                        }
                    }
                }
            }
            Springs = new(springs.ToArray());
        }
        public void UpdateVariables()
        {
            var dict = new Dictionary<JenkHash, uint>();
            if (Streams.Items != null)
            {
                foreach (var stream in Streams.Items)
                {
                    foreach (var instr in stream.Instructions)
                    {
                        if (instr is Rsc8ExpressionOpVariable instrVar)
                        {
                            dict[instrVar.Variable] = 0;
                        }
                    }
                }
            }
            var list = dict.Keys.ToList();
            list.Sort((a, b) => a.Hash.CompareTo(b.Hash));
            for (int i = 0; i < list.Count; i++)
            {
                dict[list[i]] = (uint)i;
            }
            if (Streams.Items != null)
            {
                foreach (var stream in Streams.Items)
                {
                    foreach (var item in stream.Instructions)
                    {
                        if (item is Rsc8ExpressionOpVariable s3)
                        {
                            var index = dict[s3.Variable];
                            s3.VariableIndex = (ushort)index;
                        }
                    }
                }
            }
            Variables = new(list.ToArray());
        }
        public void UpdateMaxStreamSize()
        {
            MaxStreamSize = 0;
            if (Streams.Items != null)
            {
                foreach (var item in Streams.Items)
                {
                    item.WriteInstructions(); //makes sure the data buffers are updated to the correct length!
                    MaxStreamSize = Math.Max(MaxStreamSize, (uint)item.BlockLength);
                }
            }
        }
        public void UpdateJumpInstructions()
        {
            if (Streams.Items != null)
            {
                foreach (var stream in Streams.Items)
                {
                    if (stream?.Instructions == null) continue;
                    foreach (var node in stream.Instructions)
                    {
                        if (node is Rsc8ExpressionOpJump jump)
                        {
                            //indexes and offsets need to be updated already - done by UpdateMaxStreamSize()
                            var target = stream.Instructions[jump.Index + jump.InstructionOffset];
                            jump.Data1Offset = (uint)(target.Offset1 - jump.Offset1);
                            jump.Data2Offset = (uint)(target.Offset2 - jump.Offset2);
                            jump.Data3Offset = (uint)jump.InstructionOffset;
                        }
                    }
                }
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }


    [TC(typeof(EXP))] public class Rsc8ExpressionStream : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x10 + Data1Length + Data2Length + Data3Length;
        public JenkHash NameHash { get; set; }
        public uint Data1Length { get; set; }
        public uint Data2Length { get; set; }
        public ushort Data3Length { get; set; }
        public ushort Depth { get; set; }//or stack size?
        public byte[] Data1 { get; set; }
        public byte[] Data2 { get; set; }
        public byte[] Data3 { get; set; }
        public Rsc8ExpressionOp[] Instructions { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            NameHash = reader.ReadUInt32();
            Data1Length = reader.ReadUInt32();
            Data2Length = reader.ReadUInt32();
            Data3Length = reader.ReadUInt16();
            Depth = reader.ReadUInt16();
            Data1 = reader.ReadBytes((int)Data1Length);
            Data2 = reader.ReadBytes((int)Data2Length);
            Data3 = reader.ReadBytes((int)Data3Length);
            ReadInstructions();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            WriteInstructions();
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Data1Length);
            writer.WriteUInt32(Data2Length);
            writer.WriteUInt16(Data3Length);
            writer.WriteUInt16(Depth);
            writer.WriteBytes(Data1);
            writer.WriteBytes(Data2);
            writer.WriteBytes(Data3);
        }

        public void Read(MetaNodeReader reader)
        {
            NameHash = reader.ReadJenkHash("Name");
            Depth = reader.ReadUInt16("Depth");
            Instructions = reader.ReadNodeArray("Instructions", Rsc8ExpressionOp.Create);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteJenkHash("Name", NameHash);
            writer.WriteUInt16("Depth", Depth);
            writer.WriteNodeArray("Instructions", Instructions);
        }

        public void ReadInstructions()
        {
            if (Data3 == null) return;
            var insts = new Rsc8ExpressionOp[Data3.Length];
            var s1 = new MemoryStream(Data1);
            var s2 = new MemoryStream(Data2);
            var r1 = new DataReader(s1);
            var r2 = new DataReader(s2);

            for (int i = 0; i < insts.Length; i++)
            {
                var type = (Rsc8ExpressionOpType)Data3[i];
                var inst = Rsc8ExpressionOp.Create(type);
                inst.Index = i;
                inst.Offset1 = (int)r1.Position;
                inst.Offset2 = (int)r2.Position;
                inst.Read(r1, r2);
                insts[i] = inst;
            }
            if ((r1.Length - r1.Position) != 0)
            { }//no hit
            if ((r2.Length - r2.Position) != 0)
            { }//no hit

            Instructions = insts;

        }
        public void WriteInstructions()
        {
            var s1 = new MemoryStream();
            var s2 = new MemoryStream();
            var s3 = new MemoryStream();
            var w1 = new DataWriter(s1);
            var w2 = new DataWriter(s2);
            var w3 = new DataWriter(s3);

            foreach (var instr in Instructions)//must include the final end instruction!
            {
                instr.Offset1 = (int)w1.Position;
                instr.Offset2 = (int)w2.Position;
                instr.Index = (int)w3.Position;
                w3.Write((byte)instr.Type);
                instr.Write(w1, w2);
            }

            Data1 = s1.ToArray();
            Data2 = s2.ToArray();
            Data3 = s3.ToArray();
            Data1Length = (uint)Data1.Length;
            Data2Length = (uint)Data2.Length;
            Data3Length = (ushort)Data3.Length;
        }

        public override string ToString()
        {
            //return $"{NameHash} ({Instructions?.Length ?? 0} instructions)";
            return $"{NameHash}";
        }
    }


    public enum Rsc8ExpressionOpType : byte
    {
        End = 0,
        Pop = 0x01,
        Dup = 0x02,
        Push0 = 0x03,
        Push1 = 0x04,
        PushFloat = 0x05,
        TrackGet = 0x06,
        TrackGetComp = 0x07,
        TrackGetOffset = 0x08,
        TrackGetOffsetComp = 0x09,
        TrackGetObject = 0x0A,
        PushVector = 0x0B,
        Unknown0C = 0x0C,
        Unknown0D = 0x0D,
        DefineSpring = 0x0E,//changed
        VectorAbs = 0x0F,
        VectorNeg = 0x10,
        VectorRcp = 0x11,
        VectorSqrt = 0x12,
        Unknown14 = 0x14,
        Unknown16 = 0x16,
        Unknown18 = 0x18,
        VectorNeg3 = 0x1B,
        VectorSquare = 0x1C,
        VectorDeg2Rad = 0x1D,
        VectorRad2Deg = 0x1E,
        VectorSaturate = 0x1F,
        TrackValid = 0x20,
        FromEuler = 0x21,
        ToEuler = 0x22,
        ObjectConvertFrom = 0x23,
        Unknown24 = 0x24,
        TrackSet = 0x26,
        TrackSetComp = 0x27,
        TrackSetOffset = 0x28,
        TrackSetOffsetComp = 0x29,
        TrackSetObject = 0x2A,
        Jump = 0x2B,
        JumpIfTrue = 0x2C,
        JumpIfFalse = 0x2D,
        VectorAdd = 0x2E,
        VectorSub = 0x2F,
        VectorMul = 0x30,
        VectorMin = 0x31,
        VectorMax = 0x32,
        QuatMul = 0x33,
        VectorGreaterThan = 0x35,
        VectorLessThan = 0x36,
        VectorGreaterEqual = 0x37,
        VectorLessEqual = 0x38,
        VectorClamp = 0x39,
        VectorLerp = 0x3A,
        VectorMad = 0x3B,
        QuatSlerp = 0x3C,
        ToVector = 0x3D,
        LookAt = 0x3E,//changed
        PushTime = 0x3F,
        VectorTransform = 0x40,
        GetVariable = 0x42,
        SetVariable = 0x43,
        BlendVector = 0x44,//probably changed (not used?)
        BlendQuaternion = 0x45,//changed
        PushDeltaTime = 0x46,
        VectorEqual = 0x48,
        VectorNotEqual = 0x49,
        Unknown4A = 0x4A,
        Unknown4B = 0x4B,
        Unknown4E = 0x4E,
        Unknown4F = 0x4F,
        Unknown50 = 0x50,
        Unknown51 = 0x51,
        Unknown52 = 0x52,
        Unknown54 = 0x54,
        Unknown56 = 0x56,
        Unknown57 = 0x57,
        Unknown59 = 0x59,
        Unknown5A = 0x5A,
        Unknown5B = 0x5B,
        Unknown5C = 0x5C,
        Unknown5D = 0x5D,
        Unknown5E = 0x5E,
        Unknown5F = 0x5F,
        Unknown60 = 0x60,
        Unknown61 = 0x61,
        Unknown62 = 0x62,
        Unknown63 = 0x63,
        Unknown65 = 0x65,
        Unknown67 = 0x67,
        Unknown69 = 0x69,
        Unknown6A = 0x6A,
        Unknown6C = 0x6C,
        Unknown6D = 0x6D,
        Unknown6E = 0x6E,
        Unknown70 = 0x70,
        Unknown71 = 0x71,
        Unknown72 = 0x72,
        Unknown74 = 0x74,
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOp : MetaNode
    {
        public Rsc8ExpressionOpType Type { get; set; }
        public int Offset1 { get; set; }
        public int Offset2 { get; set; }
        public int Index { get; set; }

        public Rsc8ExpressionOp() { }
        public Rsc8ExpressionOp(Rsc8ExpressionOpType type)
        {
            Type = type;
        }

        public virtual void Read(DataReader r1, DataReader r2)
        { }
        public virtual void Write(DataWriter w1, DataWriter w2)
        { }
        public virtual void Read(MetaNodeReader reader)
        {
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            //writer.WriteInt32("@index", Index);
            writer.WriteString("@type", Type.ToString());
        }

        public static Rsc8ExpressionOp Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc8ExpressionOpType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8ExpressionOp Create(Rsc8ExpressionOpType type)
        {
            switch (type)
            {
                case Rsc8ExpressionOpType.End:
                case Rsc8ExpressionOpType.Pop:
                case Rsc8ExpressionOpType.Dup:
                case Rsc8ExpressionOpType.Push0:
                case Rsc8ExpressionOpType.Push1:
                case Rsc8ExpressionOpType.VectorAbs:
                case Rsc8ExpressionOpType.VectorNeg:
                case Rsc8ExpressionOpType.VectorRcp:
                case Rsc8ExpressionOpType.VectorSqrt:
                case Rsc8ExpressionOpType.VectorNeg3:
                case Rsc8ExpressionOpType.VectorSquare:
                case Rsc8ExpressionOpType.VectorDeg2Rad:
                case Rsc8ExpressionOpType.VectorRad2Deg:
                case Rsc8ExpressionOpType.VectorSaturate:
                case Rsc8ExpressionOpType.FromEuler:
                case Rsc8ExpressionOpType.ToEuler:
                case Rsc8ExpressionOpType.VectorAdd:
                case Rsc8ExpressionOpType.VectorSub:
                case Rsc8ExpressionOpType.VectorMul:
                case Rsc8ExpressionOpType.VectorMin:
                case Rsc8ExpressionOpType.VectorMax:
                case Rsc8ExpressionOpType.QuatMul:
                case Rsc8ExpressionOpType.VectorGreaterThan:
                case Rsc8ExpressionOpType.VectorLessThan:
                case Rsc8ExpressionOpType.VectorGreaterEqual:
                case Rsc8ExpressionOpType.VectorLessEqual:
                case Rsc8ExpressionOpType.VectorClamp:
                case Rsc8ExpressionOpType.VectorLerp:
                case Rsc8ExpressionOpType.VectorMad:
                case Rsc8ExpressionOpType.QuatSlerp:
                case Rsc8ExpressionOpType.ToVector:
                case Rsc8ExpressionOpType.PushTime:
                case Rsc8ExpressionOpType.VectorTransform:
                case Rsc8ExpressionOpType.PushDeltaTime:
                case Rsc8ExpressionOpType.VectorEqual:
                case Rsc8ExpressionOpType.VectorNotEqual:
                case Rsc8ExpressionOpType.Unknown0C:
                case Rsc8ExpressionOpType.Unknown0D:
                case Rsc8ExpressionOpType.Unknown14:
                case Rsc8ExpressionOpType.Unknown16:
                case Rsc8ExpressionOpType.Unknown18:
                case Rsc8ExpressionOpType.Unknown4A:
                case Rsc8ExpressionOpType.Unknown4B:
                case Rsc8ExpressionOpType.Unknown4E:
                case Rsc8ExpressionOpType.Unknown4F:
                case Rsc8ExpressionOpType.Unknown54:
                case Rsc8ExpressionOpType.Unknown56:
                case Rsc8ExpressionOpType.Unknown5D:
                case Rsc8ExpressionOpType.Unknown5F:
                case Rsc8ExpressionOpType.Unknown65:
                case Rsc8ExpressionOpType.Unknown69:
                case Rsc8ExpressionOpType.Unknown6A:
                case Rsc8ExpressionOpType.Unknown6C:
                    return new Rsc8ExpressionOpEmpty(type);

                case Rsc8ExpressionOpType.BlendVector:
                    return new Rsc8ExpressionOpBlend(type);//check (not used?)
                case Rsc8ExpressionOpType.BlendQuaternion:
                    return new Rsc8ExpressionOpBone(type);//changed

                case Rsc8ExpressionOpType.TrackGet:
                case Rsc8ExpressionOpType.TrackGetComp:
                case Rsc8ExpressionOpType.TrackGetOffset:
                case Rsc8ExpressionOpType.TrackGetOffsetComp:
                case Rsc8ExpressionOpType.TrackGetObject:
                case Rsc8ExpressionOpType.TrackValid:
                case Rsc8ExpressionOpType.ObjectConvertFrom:
                case Rsc8ExpressionOpType.TrackSet:
                case Rsc8ExpressionOpType.TrackSetComp:
                case Rsc8ExpressionOpType.TrackSetOffset:
                case Rsc8ExpressionOpType.TrackSetOffsetComp:
                case Rsc8ExpressionOpType.TrackSetObject:
                case Rsc8ExpressionOpType.Unknown24:
                case Rsc8ExpressionOpType.Unknown6D:
                    return new Rsc8ExpressionOpBone(type);

                case Rsc8ExpressionOpType.GetVariable:
                case Rsc8ExpressionOpType.SetVariable:
                case Rsc8ExpressionOpType.Unknown67:
                    return new Rsc8ExpressionOpVariable(type);

                case Rsc8ExpressionOpType.Jump:
                case Rsc8ExpressionOpType.JumpIfTrue:
                case Rsc8ExpressionOpType.JumpIfFalse:
                    return new Rsc8ExpressionOpJump(type);

                case Rsc8ExpressionOpType.PushFloat:
                    return new Rsc8ExpressionOpFloat();
                case Rsc8ExpressionOpType.PushVector:
                    return new Rsc8ExpressionOpVector();
                case Rsc8ExpressionOpType.DefineSpring:
                    return new Rsc8ExpressionOpEmpty(type);//changed //Rsc8ExpressionOpSpring();
                case Rsc8ExpressionOpType.LookAt:
                    return new Rsc8ExpressionOpEmpty(type);//changed //Rsc8ExpressionOpLookAt();



                case Rsc8ExpressionOpType.Unknown50:
                    return new Rsc8ExpressionOpUnk50();
                case Rsc8ExpressionOpType.Unknown51:
                case Rsc8ExpressionOpType.Unknown52:
                    return new Rsc8ExpressionOpUnk5152(type);
                case Rsc8ExpressionOpType.Unknown70:
                    return new Rsc8ExpressionOpUnk70();
                case Rsc8ExpressionOpType.Unknown5B:
                    return new Rsc8ExpressionOpUnk5B();
                case Rsc8ExpressionOpType.Unknown5C:
                    return new Rsc8ExpressionOpUnk5C();
                case Rsc8ExpressionOpType.Unknown57:
                case Rsc8ExpressionOpType.Unknown71:
                case Rsc8ExpressionOpType.Unknown72:
                    return new Rsc8ExpressionOpUnk577172(type);
                case Rsc8ExpressionOpType.Unknown5E:
                case Rsc8ExpressionOpType.Unknown60:
                case Rsc8ExpressionOpType.Unknown61:
                    return new Rsc8ExpressionOpUnk5E6061(type);
                case Rsc8ExpressionOpType.Unknown62:
                case Rsc8ExpressionOpType.Unknown63:
                case Rsc8ExpressionOpType.Unknown6E:
                    return new Rsc8ExpressionOpUnk62636E(type);
                case Rsc8ExpressionOpType.Unknown74:
                    return new Rsc8ExpressionOpUnk74();

                case Rsc8ExpressionOpType.Unknown59://these two could be around the other way...
                    return new Rsc8ExpressionOpEmpty(type);
                case Rsc8ExpressionOpType.Unknown5A://these two could be around the other way...
                    return new Rsc8ExpressionOpBone(type);


                default:
                    return new Rsc8ExpressionOpEmpty(type);// throw new Exception("Unknown instruction type");
            }
        }
        
        public override string ToString()
        {
            return $"{Index} : {Type}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpEmpty : Rsc8ExpressionOp
    {
        public Rsc8ExpressionOpEmpty(Rsc8ExpressionOpType type) : base(type) { }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpBlend : Rsc8ExpressionOp
    {
        public struct SourceInfo
        {
            public ushort TrackIndex;
            public ushort ComponentOffset;
            public override string ToString()
            {
                return $"{TrackIndex} : {ComponentOffset}";
            }
        }

        public uint ByteLength { get; set; }
        public uint SourceCount { get; set; }
        public uint NumSourceWeights { get; set; }
        public uint Unknown1 { get; set; } // 0x00000000
        public SourceInfo[] SourceInfos { get; set; }
        public Vector4[] Values { get; set; }


        public Rsc8ExpressionOpBlend(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            ByteLength = r1.ReadUInt32();
            SourceCount = r1.ReadUInt32();
            NumSourceWeights = r1.ReadUInt32();
            Unknown1 = r1.ReadUInt32();
            SourceInfos = r1.ReadStructs<SourceInfo>((int)SourceCount);
            Values = r1.ReadStructs<Vector4>((int)(SourceCount * (6 + 9 * (NumSourceWeights - 1)) / 4));


            //// TODO!
            //// organize data into more human-readable layout
            //// the file layout is optimized for vectorized operations
            //for (int j = 0; j < SourceCount; j++)
            //{
            //    var i = j / 4;
            //    var k = j % 4;
            //    int v = i * (6 + 9 * (int)(NumSourceWeights - 1));
            //    Sources[j].X.Weights[0] = Values[v + 0][k];
            //    Sources[j].Y.Weights[0] = Values[v + 1][k];
            //    Sources[j].Z.Weights[0] = Values[v + 2][k];
            //    Sources[j].X.Offsets[0] = Values[v + 3][k];
            //    Sources[j].Y.Offsets[0] = Values[v + 4][k];
            //    Sources[j].Z.Offsets[0] = Values[v + 5][k];
            //    for (int n = 1; n < NumSourceWeights; n++)
            //    {
            //        int b = v + 6 + 9 * (n - 1);
            //        Sources[j].X.Thresholds[n - 1] = Values[b + 0][k];
            //        Sources[j].Y.Thresholds[n - 1] = Values[b + 1][k];
            //        Sources[j].Z.Thresholds[n - 1] = Values[b + 2][k];
            //        Sources[j].X.Weights[n] = Values[b + 3][k];
            //        Sources[j].Y.Weights[n] = Values[b + 4][k];
            //        Sources[j].Z.Weights[n] = Values[b + 5][k];
            //        Sources[j].X.Offsets[n] = Values[b + 6][k];
            //        Sources[j].Y.Offsets[n] = Values[b + 7][k];
            //        Sources[j].Z.Offsets[n] = Values[b + 8][k];
            //    }
            //}

            //Values arrangement:
            // X Weights * 4  (Sources 0-3)
            // Y Weights * 4
            // Z Weights * 4
            // X Offsets * 4
            // Y Offsets * 4
            // Z Offsets * 4
            // X Threshs * 4  (if NumSourceWeights > 1)
            // Y Threshs * 4
            // Z Threshs * 4
            // X Weights * 4
            // Y Weights * 4
            // Z Weights * 4
            // X Offsets * 4
            // Y Offsets * 4
            // Z Offsets * 4
            // repeat threshs/weights/offsets for NumSourceWeights (max 4 weights/offsets, 3 threshs)
            //then repeat whole thing for Sources 4-7, and again for 8-11 etc.



            switch (SourceCount)
            {
                case 0:
                case 4:
                case 8:
                case 12:
                case 16:
                case 20:
                case 24:
                case 28:
                case 32:
                case 40:
                case 44:
                case 48:
                case 52:
                case 56:
                case 60:
                case 68:
                case 72:
                case 76:
                    break;
                default:
                    break; //no hit
            }
            switch (NumSourceWeights)
            {
                case 1:
                case 2:
                case 3:
                case 4:
                    break;
                default:
                    break; //no hit
            }
            if (Unknown1 != 0)
            { } //no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            SourceCount = (uint)(SourceInfos?.Length ?? 0);
            var valcnt = 6 + 9 * (NumSourceWeights - 1);
            var hlen = SourceCount * 4 + 16;
            var tlen = SourceCount * valcnt * 4;
            ByteLength = hlen + tlen;

            w1.Write(ByteLength);
            w1.Write(SourceCount);
            w1.Write(NumSourceWeights);
            w1.Write(Unknown1);
            w1.WriteStructs(SourceInfos);
            w1.WriteStructs(Values);

        }
        public override void Read(MetaNodeReader reader)
        {
            NumSourceWeights = reader.ReadUInt32("NumSourceWeights");
            SourceInfos = reader.ReadStructArray<SourceInfo>("Sources");
            Values = reader.ReadVector4Array("Values");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("NumSourceWeights", NumSourceWeights);
            writer.WriteStructArray("Sources", SourceInfos);
            writer.WriteVector4Array("Values", Values);
            //TODO: convert data into a more sensible format for XML
        }

        /* TODO: reinstate evaluation
        public Vector4 Evaluate(Rsc8ExpressionTrack[] tracks, Prefabs.RDR2Animator animator)
        {
            //(animValues using Rsc7AnimBoneId.Packed key)

            if (tracks == null) return Vector4.Zero;
            var sum = Vector3.Zero;
            var v = Values;
            var nsrc = (SourceInfos != null) ? SourceInfos.Length : 0;
            for (int n = 0; n < nsrc; n++)
            {
                ref var src = ref SourceInfos[n];
                if (src.TrackIndex >= tracks.Length) break;
                ref var track = ref tracks[src.TrackIndex];
                var key = animator.GetTrackKey(track.BoneId, track.Type, track.Track);
                var animVal = animator.GetTrackValue(key, false, false);
                var input = 0.0f;
                switch (src.ComponentOffset)
                {
                    case 0: input = animVal.X; break;
                    case 4: input = animVal.Y; break;
                    case 8: input = animVal.Z; break;
                    case 12: input = animVal.W; break;
                    default:
                        break;
                }

                var i = (n / 4) * (6 + 9 * (NumSourceWeights - 1));//vector index for this source
                var j = n % 4;//component index for this source
                var weight = new Vector3(v[i + 0][j], v[i + 1][j], v[i + 2][j]);
                var offset = new Vector3(v[i + 3][j], v[i + 4][j], v[i + 5][j]);
                var thresh = new Vector3();
                var output = (input * weight) + offset;
                for (int k = 1; k < NumSourceWeights; k++)
                {
                    var m = i + 6 + ((k - 1) * 9);
                    thresh = new Vector3(v[m + 0][j], v[m + 1][j], v[m + 2][j]);
                    weight = new Vector3(v[m + 3][j], v[m + 4][j], v[m + 5][j]);
                    offset = new Vector3(v[m + 6][j], v[m + 7][j], v[m + 8][j]);
                    if (input > thresh.X) output.X = (input * weight.X) + offset.X;
                    if (input > thresh.Y) output.Y = (input * weight.Y) + offset.Y;
                    if (input > thresh.Z) output.Z = (input * weight.Z) + offset.Z;
                }
                sum += output;
            }

            var r = new Vector4(sum, 0);
            if (Type == Rsc8ExpressionOpType.BlendQuaternion)
            {
                r = Prefabs.RDR2Animator.QuaternionFromEuler(sum).ToVector4();
            }
            return r;
        }
        */

        public override string ToString()
        {
            return $"{base.ToString()}  -  {SourceCount}, {NumSourceWeights}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpBone : Rsc8ExpressionOp
    {
        public ushort TrackIndex { get; set; } //index of the BoneTag in the Expression.BoneTracks array
        public ushort BoneId { get; set; }
        public byte Track { get; set; }
        public byte Format { get; set; }
        public byte ComponentIndex { get; set; }
        public byte UseDefaults { get; set; }

        public Rsc8ExpressionOpBone(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            TrackIndex = r2.ReadUInt16();
            BoneId = r2.ReadUInt16();
            Track = r2.ReadByte();
            Format = r2.ReadByte();
            ComponentIndex = r2.ReadByte();
            UseDefaults = r2.ReadByte();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(TrackIndex);
            w2.Write(BoneId);
            w2.Write(Track);
            w2.Write(Format);
            w2.Write(ComponentIndex);
            w2.Write(UseDefaults);
        }
        public override void Read(MetaNodeReader reader)
        {
            TrackIndex = reader.ReadUInt16("TrackIndex");
            BoneId = reader.ReadUInt16("BoneId");
            Track = reader.ReadByte("Track");
            Format = reader.ReadByte("Format");
            ComponentIndex = reader.ReadByte("ComponentIndex");
            UseDefaults = reader.ReadByte("UseDefaults");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("TrackIndex", TrackIndex);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteByte("Track", Track);
            writer.WriteByte("Format", Format);
            writer.WriteByte("ComponentIndex", ComponentIndex);
            writer.WriteByte("UseDefaults", UseDefaults);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  TrackIndex:{TrackIndex}, BoneId: {BoneId}, Track: {Track}, Format: {Format}, ComponentIndex: {ComponentIndex}, UseDefaults: {UseDefaults}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpVariable : Rsc8ExpressionOp
    {
        public JenkHash Variable { get; set; }
        public ushort VariableIndex { get; set; } //index of the hash in the Expression.Variables array (autoupdated - don't need in XML)
        public ushort Unknown1 { get; set; }//? TODO: calculate this?

        public Rsc8ExpressionOpVariable(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Variable = r2.ReadUInt32();
            VariableIndex = r2.ReadUInt16();
            Unknown1 = r2.ReadUInt16();

            switch (Unknown1)
            {
                case 0:
                case 1:
                case 0xd5:
                case 0x71:
                case 0xfe:
                case 0xb5:
                case 0xc4:
                case 0x2e:
                case 0xdd:
                case 0x43:
                case 0x11:
                case 0x93://etc.
                    break;
                default:
                    break;
            }
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Variable);
            w2.Write(VariableIndex);
            w2.Write(Unknown1);
        }
        public override void Read(MetaNodeReader reader)
        {
            Variable = reader.ReadJenkHash("Variable");
            Unknown1 = reader.ReadUInt16("Unknown1");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteJenkHash("Variable", Variable);
            writer.WriteUInt16("Unknown1", Unknown1);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  Variable:{Variable}  [{VariableIndex}]";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpJump : Rsc8ExpressionOp
    {
        public uint Data1Offset { get; set; }
        public uint Data2Offset { get; set; }
        public uint Data3Offset { get; set; }
        public uint InstructionOffset { get; set; }//for XML

        public Rsc8ExpressionOpJump(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Data1Offset = r2.ReadUInt32();
            Data2Offset = r2.ReadUInt32();
            Data3Offset = r2.ReadUInt32();
            InstructionOffset = Data3Offset;
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Data1Offset);
            w2.Write(Data2Offset);
            w2.Write(Data3Offset);
        }
        public override void Read(MetaNodeReader reader)
        {
            InstructionOffset = reader.ReadUInt32("InstructionOffset");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("InstructionOffset", InstructionOffset);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  {Data1Offset}, {Data2Offset}, {Data3Offset}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpFloat : Rsc8ExpressionOp
    {
        public float Value { get; set; }

        public Rsc8ExpressionOpFloat() : base(Rsc8ExpressionOpType.PushFloat) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Value = r2.ReadSingle();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Value);
        }
        public override void Read(MetaNodeReader reader)
        {
            Value = reader.ReadSingle("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle("Value", Value);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  {Value}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpVector : Rsc8ExpressionOp
    {
        public Vector4 Value { get; set; }

        public Rsc8ExpressionOpVector() : base(Rsc8ExpressionOpType.PushVector) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Value = r1.ReadVector4();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w1.Write(Value);
        }
        public override void Read(MetaNodeReader reader)
        {
            Value = reader.ReadVector4("Value");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Value", Value);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  {Value}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpSpring : Rsc8ExpressionOp
    {
        public Rsc8ExpressionSpring SpringDescription { get; set; }
        public uint BoneTrackRot { get; set; }
        public uint BoneTrackPos { get; set; }
        public uint Unknown1 { get; set; }//0
        public uint Unknown2 { get; set; }//0

        public Rsc8ExpressionOpSpring() : base(Rsc8ExpressionOpType.DefineSpring) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            SpringDescription = r1.ReadStruct<Rsc8ExpressionSpring>();
            BoneTrackRot = r1.ReadUInt32();
            BoneTrackPos = r1.ReadUInt32();
            Unknown1 = r1.ReadUInt32();
            Unknown2 = r1.ReadUInt32();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w1.WriteStruct(SpringDescription);
            w1.Write(BoneTrackRot);
            w1.Write(BoneTrackPos);
            w1.Write(Unknown1);
            w1.Write(Unknown2);
        }
        public override void Read(MetaNodeReader reader)
        {
            BoneTrackRot = reader.ReadUInt32("BoneTrackRot");
            BoneTrackPos = reader.ReadUInt32("BoneTrackPos");
            SpringDescription = reader.ReadStruct<Rsc8ExpressionSpring>("SpringDescription");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("BoneTrackRot", BoneTrackRot);
            writer.WriteUInt32("BoneTrackPos", BoneTrackPos);
            writer.WriteStruct("SpringDescription", SpringDescription);
        }

        public override string ToString()
        {
            return $"{base.ToString()}   -   {BoneTrackRot}, {BoneTrackPos}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpLookAt : Rsc8ExpressionOp
    {
        public enum Axis : uint
        {
            PositiveX = 0, // ( 1.0,  0.0,  0.0)
            PositiveY = 1, // ( 0.0,  1.0,  0.0)
            PositiveZ = 2, // ( 0.0,  0.0,  1.0)
            NegativeX = 3, // (-1.0,  0.0,  0.0)
            NegativeY = 4, // ( 0.0, -1.0,  0.0)
            NegativeZ = 5, // ( 0.0,  0.0, -1.0)
        }

        public Vector4 Offset { get; set; }
        public Axis LookAtAxis { get; set; } // 0, 1, 2
        public Axis UpAxis { get; set; } // 0, 2
        public Axis Origin { get; set; } // 0, 2
        public uint Unknown1 { get; set; } // 0

        public Vector3 LookAtVector => GetVector(LookAtAxis);
        public Vector3 UpVector => GetVector(UpAxis);
        public Vector3 OriginVector => GetVector(Origin);

        public Rsc8ExpressionOpLookAt() : base(Rsc8ExpressionOpType.LookAt) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Offset = r1.ReadVector4();
            LookAtAxis = (Axis)r1.ReadUInt32();
            UpAxis = (Axis)r1.ReadUInt32();
            Origin = (Axis)r1.ReadUInt32();
            Unknown1 = r1.ReadUInt32();

            switch ((uint)LookAtAxis)
            {
                case 0:
                case 2:
                case 1:
                    break;
                default:
                    break;//no hit
            }
            switch ((uint)UpAxis)
            {
                case 2:
                case 0:
                    break;
                default:
                    break;//no hit
            }
            switch ((uint)Origin)
            {
                case 2:
                case 0:
                    break;
                default:
                    break;//no hit
            }
            switch (Unknown1)
            {
                case 0:
                    break;
                default:
                    break;//no hit
            }
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w1.Write(Offset);
            w1.Write((uint)LookAtAxis);
            w1.Write((uint)UpAxis);
            w1.Write((uint)Origin);
            w1.Write(Unknown1);
        }
        public override void Read(MetaNodeReader reader)
        {
            Offset = reader.ReadVector4("Offset");
            LookAtAxis = reader.ReadEnum<Axis>("LookAtAxis");
            UpAxis = reader.ReadEnum<Axis>("UpAxis");
            Origin = reader.ReadEnum<Axis>("Origin");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Offset", Offset);
            writer.WriteEnum("LookAtAxis", LookAtAxis);
            writer.WriteEnum("UpAxis", UpAxis);
            writer.WriteEnum("Origin", Origin);
        }

        public Vector3 GetVector(Axis a)
        {
            switch (a)
            {
                case Axis.PositiveX: return Vector3.UnitX;
                case Axis.PositiveY: return Vector3.UnitY;
                case Axis.PositiveZ: return Vector3.UnitZ;
                case Axis.NegativeX: return -Vector3.UnitX;
                case Axis.NegativeY: return -Vector3.UnitY;
                case Axis.NegativeZ: return -Vector3.UnitZ;
            }
            return Vector3.Zero;
        }


        public Vector4 Process(in Vector4 v0, in Vector4 v1, in Vector4 v2)
        {
            var lookAtPos = v0.XYZ();
            var lookAtRot = v1.ToQuaternion();
            var pos = v2.XYZ();
            var dir = lookAtPos - pos;
            if (dir.LengthSquared() <= 1e-6f) dir = new Vector3(0, 1, 0);
            else dir = Vector3.Normalize(dir);
            var rot0 = QuatVFromVectors(LookAtVector, dir);
            var originUpDir = rot0.Multiply(OriginVector);
            var lookAtUpDir = lookAtRot.Multiply(UpVector);
            var rotTwist = QuatVFromVectors(originUpDir, lookAtUpDir, dir);
            rot0 = rotTwist * rot0;//maybe other way?
            rot0 = rot0 * Offset.ToQuaternion();//maybe other way?
            //rot0 = rot0 * rotTwist;
            //rot0 = Offset.ToQuaternion() * rot0;
            return rot0.ToVector4();
        }

        private Quaternion QuatVFromVectors(in Vector3 from, in Vector3 to)
        {
            var fromN = Vector3.Normalize(from);
            var toN = Vector3.Normalize(to);
            var dot = Vector3.Dot(fromN, toN);
            if (Math.Abs(dot - 1.0f) < 1e-6f)//same direction, no rotation
            {
                return Quaternion.Identity;
            }
            if (Math.Abs(dot + 1.0f) < 1e-6f)//opposite direction, find an axis
            {
                var maxIndex = (from.X >= from.Y) ? ((from.X >= from.Z) ? 0 : 2) : ((from.Y >= from.Z) ? 1 : 2);
                switch (maxIndex)
                {
                    case 0: toN = Vector3.UnitZ; break;
                    case 1: toN = Vector3.UnitZ; break;
                    case 2: toN = Vector3.UnitY; break;
                }
            }
            var cross = Vector3.Cross(fromN, toN);
            var q = Quaternion.Normalize(new Quaternion(cross, dot + 1.0f));
            return q;
        }
        private Quaternion QuatVFromVectors(in Vector3 from, in Vector3 to, in Vector3 axis)
        {
            var scaleFrom = Vector3.Dot(from, axis);
            var scaleTo = Vector3.Dot(to, axis);
            var fromN = Vector3.Normalize(from - (axis * scaleFrom));//V4SubtractScaled
            var toN = Vector3.Normalize(to - (axis * scaleTo));
            var dot = Vector3.Dot(fromN, toN);
            if (Math.Abs(dot - 1.0f) < 1e-6f)//same direction, no rotation
            {
                return Quaternion.Identity;
            }
            if (Math.Abs(dot + 1.0f) < 1e-6f)//opposite direction
            {
                return Quaternion.CreateFromAxisAngle(axis, MathF.PI);
            }
            var cross = Vector3.Cross(fromN, toN);
            var dot1 = Vector3.Dot(cross, axis);
            var axis1 = (dot1 >= 0.0f) ? axis : -axis;
            var angle = MathF.Acos(dot);
            var q = Quaternion.CreateFromAxisAngle(axis1, angle);
            return q;
        }


        public override string ToString()
        {
            return $"{base.ToString()}  -  {Offset}   -   {LookAtAxis}, {UpAxis}, {Origin}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk50 : Rsc8ExpressionOp
    {
        public uint ByteLength { get; set; }
        public uint ItemCount { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public Vector4 Unknown3 { get; set; }
        public Vector4[] Vectors { get; set; }
        public ushort[] UShorts { get; set; }
        public ulong Padding { get; set; }//(optional)

        public Rsc8ExpressionOpUnk50() : base(Rsc8ExpressionOpType.Unknown50) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            ByteLength = r1.ReadUInt32();
            ItemCount = r1.ReadUInt32();
            Unknown1 = r1.ReadUInt32();
            Unknown2 = r1.ReadUInt32();
            Unknown3 = r1.ReadVector4();
            Vectors = r1.ReadStructs<Vector4>((int)ItemCount * 3);
            UShorts = r1.ReadUshorts(ItemCount * 4);
            if ((ItemCount & 1) != 0)
            {
                Padding = r1.ReadUInt64();
            }

            if (Unknown1 != 0)
            { }//no hit
            if (Unknown2 != 0)
            { }//no hit
            if (ByteLength != (0x20 + (ItemCount * 3 * 0x10) + (ItemCount * 4 * 2) + ((ItemCount & 1) * 8)))
            { }//no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            ItemCount = (uint)(Vectors?.Length ?? 0) / 3;
            ByteLength = (0x20 + (ItemCount * 3 * 0x10) + (ItemCount * 4 * 2) + ((ItemCount & 1) * 8));
            w1.Write(ByteLength);
            w1.Write(ItemCount);
            w1.Write(Unknown1);
            w1.Write(Unknown2);
            w1.Write(Unknown3);
            w1.WriteStructs(Vectors);
            w1.WriteStructs(UShorts);
            if ((ItemCount & 1) != 0)
            {
                w1.Write(Padding);
            }
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown3 = reader.ReadVector4("Unknown3");
            Vectors = reader.ReadVector4Array("Vectors");
            UShorts = reader.ReadUInt16Array("UShorts");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Unknown3", Unknown3);
            writer.WriteVector4Array("Vectors", Vectors);
            writer.WriteUInt16Array("UShorts", UShorts);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {ItemCount} items";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk5152 : Rsc8ExpressionOp
    {
        public uint Unknown1 { get; set; }

        public Rsc8ExpressionOpUnk5152(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r2.ReadUInt32();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Unknown1);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown1 = reader.ReadUInt32("Unknown1");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("Unknown1", Unknown1);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk5B : Rsc8ExpressionOp
    {
        public ushort Unknown1 { get; set; } = 3;
        public ushort Unknown2 { get; set; }//type..?
        public ushort FloatCount { get; set; }
        public ushort ByteLength { get; set; }
        public float Unknown5 { get; set; }
        public float[] Floats { get; set; }
        public ushort[] UShorts { get; set; }

        public Rsc8ExpressionOpUnk5B() : base(Rsc8ExpressionOpType.Unknown5B) { }
        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r2.ReadUInt16();
            Unknown2 = r2.ReadUInt16();
            FloatCount = r2.ReadUInt16();
            ByteLength = r2.ReadUInt16();
            Unknown5 = r2.ReadSingle();
            Floats = r2.ReadFloats(FloatCount);

            var bc = 12 + (FloatCount * 4);
            var br = ByteLength - bc;
            if (br != 0)
            {
                UShorts = r2.ReadUshorts((uint)br / 2);
            }

            if (Unknown1 != 3)
            { }//no hit
            switch (Unknown2)
            {
                case 0xc:
                    if (br != 0x48)
                    { }//no hit
                    break;
                case 3:
                    if (br != 0x20)
                    { }//no hit
                    break;
                default:
                    break;//no hit
            }
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            var ushortCount = (ushort)(UShorts?.Length ?? 0);
            FloatCount = (ushort)(Floats?.Length ?? 0);
            ByteLength = (ushort)(12 + (FloatCount * 4) + (ushortCount * 2));
            w2.Write(Unknown1);
            w2.Write(Unknown2);
            w2.Write(FloatCount);
            w2.Write(ByteLength);
            w2.Write(Unknown5);
            w2.WriteStructs(Floats);
            w2.WriteStructs(UShorts);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown2 = reader.ReadUInt16("Unknown2");
            Unknown5 = reader.ReadSingle("Unknown5");
            Floats = reader.ReadSingleArray("Floats");
            UShorts = reader.ReadUInt16Array("UShorts");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("Unknown2", Unknown2);
            writer.WriteSingle("Unknown5", Unknown5);
            writer.WriteSingleArray("Floats", Floats);
            writer.WriteUInt16Array("UShorts", UShorts);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}, {Unknown2} items, {FloatCount} floats, {ByteLength} bytes, {Unknown5}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk5C : Rsc8ExpressionOp
    {
        public Vector4 Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }//0

        public Rsc8ExpressionOpUnk5C() : base(Rsc8ExpressionOpType.Unknown5C) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r1.ReadVector4();//eg. 0,0,0,1
            Unknown2 = r1.ReadUInt32();
            Unknown3 = r1.ReadUInt32();
            Unknown4 = r1.ReadUInt32();
            Unknown5 = r1.ReadUInt32();

            if (Unknown1 != Vector4.UnitW)
            { }//only 2 hits
            switch (Unknown2)
            {
                case 2:
                case 5:
                case 3:
                case 1:
                case 0:
                case 4:
                    break;
                default:
                    break;//no hit
            }
            switch (Unknown3)
            {
                case 1:
                case 6:
                case 0:
                case 2:
                case 4:
                case 5:
                    break;
                default:
                    break;//no hit
            }
            switch (Unknown4)
            {
                case 1:
                case 3:
                case 0:
                case 2:
                case 4:
                case 5:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown5 != 0)
            { }//no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w1.Write(Unknown1);
            w1.Write(Unknown2);
            w1.Write(Unknown3);
            w1.Write(Unknown4);
            w1.Write(Unknown5);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown1 = reader.ReadVector4("Unknown1");
            Unknown2 = reader.ReadUInt32("Unknown2");
            Unknown3 = reader.ReadUInt32("Unknown3");
            Unknown4 = reader.ReadUInt32("Unknown4");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Unknown1", Unknown1);
            writer.WriteUInt32("Unknown2", Unknown2);
            writer.WriteUInt32("Unknown3", Unknown3);
            writer.WriteUInt32("Unknown4", Unknown4);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}, {Unknown2}, {Unknown3}, {Unknown4}, {Unknown5}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk577172 : Rsc8ExpressionOp
    {
        public ushort Unknown1 { get; set; }
        public ushort Unknown2 { get; set; }
        public uint Unknown3 { get; set; }//0

        public Rsc8ExpressionOpUnk577172(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r2.ReadUInt16();
            Unknown2 = r2.ReadUInt16();
            Unknown3 = r2.ReadUInt32();

            if (Unknown3 != 0)
            { }//no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Unknown1);
            w2.Write(Unknown2);
            w2.Write(Unknown3);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown1 = reader.ReadUInt16("Unknown1");
            Unknown2 = reader.ReadUInt16("Unknown2");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("Unknown1", Unknown1);
            writer.WriteUInt16("Unknown2", Unknown2);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}, {Unknown2}, {Unknown3}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk5E6061 : Rsc8ExpressionOp
    {
        public ushort BoneId { get; set; }
        public ushort Unknown2 { get; set; }
        public uint TrackIndex { get; set; }
        public uint Unknown4 { get; set; }

        public Rsc8ExpressionOpUnk5E6061(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            BoneId = r2.ReadUInt16();
            Unknown2 = r2.ReadUInt16();
            TrackIndex = r2.ReadUInt32();
            Unknown4 = r2.ReadUInt32();

            switch (Unknown2)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7://etc.
                    break;
                default:
                    break;
            }
            switch (Unknown4)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 0xc:
                case 0xd:
                case 0xe:
                case 0xf:
                case 0x11:
                case 0x16:
                case 0x18:
                case 0x17://etc.
                    break;
                default:
                    break;
            }
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(BoneId);
            w2.Write(Unknown2);
            w2.Write(TrackIndex);
            w2.Write(Unknown4);
        }
        public override void Read(MetaNodeReader reader)
        {
            BoneId = reader.ReadUInt16("BoneId");
            Unknown2 = reader.ReadUInt16("Unknown2");
            TrackIndex = reader.ReadUInt32("TrackIndex");
            Unknown4 = reader.ReadUInt32("Unknown4");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteUInt16("Unknown2", Unknown2);
            writer.WriteUInt32("TrackIndex", TrackIndex);
            writer.WriteUInt32("Unknown4", Unknown4);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - TrackIndex:{TrackIndex}, BoneId: {BoneId}, {Unknown2}, {Unknown4}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk62636E : Rsc8ExpressionOp
    {
        public Vector4 Unknown1 { get; set; }
        public Vector4 Unknown2 { get; set; }
        public Vector4 Unknown3 { get; set; }
        public ushort Unknown4 { get; set; }
        public ushort Unknown5 { get; set; }
        public ushort Unknown6 { get; set; }
        public ushort Unknown7 { get; set; }
        public ushort Unknown8 { get; set; }
        public ushort Unknown9 { get; set; }
        public ushort Unknown10 { get; set; }
        public ushort Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public uint Unknown14 { get; set; }
        public uint Unknown15 { get; set; }

        public Rsc8ExpressionOpUnk62636E(Rsc8ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r1.ReadVector4();
            Unknown2 = r1.ReadVector4();
            Unknown3 = r1.ReadVector4();
            Unknown4 = r1.ReadUInt16();
            Unknown5 = r1.ReadUInt16();
            Unknown6 = r1.ReadUInt16();
            Unknown7 = r1.ReadUInt16();
            Unknown8 = r1.ReadUInt16();
            Unknown9 = r1.ReadUInt16();
            Unknown10 = r1.ReadUInt16();
            Unknown11 = r1.ReadUInt16();
            Unknown12 = r1.ReadUInt32();
            Unknown13 = r1.ReadUInt32();
            Unknown14 = r1.ReadUInt32();
            Unknown15 = r1.ReadUInt32();

            if (Unknown12 != 0)
            { }//no hit
            if (Unknown13 != 0)
            { }//no hit
            switch (Unknown14)
            {
                case 6:
                case 1:
                case 5:
                case 4:
                case 7:
                case 8:
                case 2:
                case 3:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown15 != 0)
            { }//no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w1.Write(Unknown1);
            w1.Write(Unknown2);
            w1.Write(Unknown3);
            w1.Write(Unknown4);
            w1.Write(Unknown5);
            w1.Write(Unknown6);
            w1.Write(Unknown7);
            w1.Write(Unknown8);
            w1.Write(Unknown9);
            w1.Write(Unknown10);
            w1.Write(Unknown11);
            w1.Write(Unknown12);
            w1.Write(Unknown13);
            w1.Write(Unknown14);
            w1.Write(Unknown15);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown1 = reader.ReadVector4("Unknown1");
            Unknown2 = reader.ReadVector4("Unknown2");
            Unknown3 = reader.ReadVector4("Unknown3");
            Unknown4 = reader.ReadUInt16("Unknown4");
            Unknown5 = reader.ReadUInt16("Unknown5");
            Unknown6 = reader.ReadUInt16("Unknown6");
            Unknown7 = reader.ReadUInt16("Unknown7");
            Unknown8 = reader.ReadUInt16("Unknown8");
            Unknown9 = reader.ReadUInt16("Unknown9");
            Unknown10 = reader.ReadUInt16("Unknown10");
            Unknown11 = reader.ReadUInt16("Unknown11");
            Unknown14 = reader.ReadUInt32("Unknown14");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteVector4("Unknown1", Unknown1);
            writer.WriteVector4("Unknown2", Unknown2);
            writer.WriteVector4("Unknown3", Unknown3);
            writer.WriteUInt16("Unknown4", Unknown4);
            writer.WriteUInt16("Unknown5", Unknown5);
            writer.WriteUInt16("Unknown6", Unknown6);
            writer.WriteUInt16("Unknown7", Unknown7);
            writer.WriteUInt16("Unknown8", Unknown8);
            writer.WriteUInt16("Unknown9", Unknown9);
            writer.WriteUInt16("Unknown10", Unknown10);
            writer.WriteUInt16("Unknown11", Unknown11);
            writer.WriteUInt32("Unknown14", Unknown14);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}, {Unknown2}, {Unknown3}, {Unknown4}, {Unknown5}, {Unknown6}, {Unknown7}, {Unknown8}, {Unknown9}, {Unknown10}, {Unknown11}, {Unknown12}, {Unknown13}, {Unknown14}, {Unknown15}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk70 : Rsc8ExpressionOp
    {
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }

        public Rsc8ExpressionOpUnk70() : base(Rsc8ExpressionOpType.Unknown70) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Unknown1 = r2.ReadUInt32();
            Unknown2 = r2.ReadUInt32();
            Unknown3 = r2.ReadUInt32();

            switch (Unknown1)
            {
                case 0:
                case 0x10:
                case 0x20:
                case 0xc0:
                case 0x40:
                case 0x80:
                case 0x50:
                case 0x2b0:
                    break;//etc
                default:
                    break;
            }
            switch (Unknown2)
            {
                case 0x14:
                case 0xc:
                case 0x18:
                case 0xa4:
                case 0x220:
                case 0x3b8:
                case 0x20:
                case 0x10:
                case 0x24:
                case 0x2c:
                    break;//etc.
                default:
                    break;
            }
            switch (Unknown3)
            {
                case 2:
                case 4:
                case 0x23:
                case 3:
                case 0x44:
                case 0xaa:
                case 9:
                case 5:
                case 6:
                case 0xc:
                    break;//etc
                default:
                    break;
            }
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Unknown1);
            w2.Write(Unknown2);
            w2.Write(Unknown3);
        }
        public override void Read(MetaNodeReader reader)
        {
            Unknown1 = reader.ReadUInt32("Unknown1");
            Unknown2 = reader.ReadUInt32("Unknown2");
            Unknown3 = reader.ReadUInt32("Unknown3");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32("Unknown1", Unknown1);
            writer.WriteUInt32("Unknown2", Unknown2);
            writer.WriteUInt32("Unknown3", Unknown3);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {Unknown1}, {Unknown2}, {Unknown3}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8ExpressionOpUnk74 : Rsc8ExpressionOp
    {
        public ushort ItemCount { get; set; }
        public ushort ByteCount { get; set; }
        public ushort[] UShorts { get; set; }//probably should be a struct with 4x ushorts

        public Rsc8ExpressionOpUnk74() : base(Rsc8ExpressionOpType.Unknown74) { }
        public override void Read(DataReader r1, DataReader r2)
        {
            ItemCount = r2.ReadUInt16();
            ByteCount = r2.ReadUInt16();
            UShorts = r2.ReadUshorts(ItemCount * 4u);

            if (ByteCount != (4 + (ItemCount * 8)))
            { }//no hit
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            ItemCount = (ushort)((UShorts?.Length ?? 0) / 4);
            ByteCount = (ushort)(4 + (ItemCount * 8));
            w2.Write(ItemCount);
            w2.Write(ByteCount);
            w2.WriteStructs(UShorts);
        }
        public override void Read(MetaNodeReader reader)
        {
            UShorts = reader.ReadUInt16Array("UShorts");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16Array("UShorts", UShorts);
        }

        public override string ToString()
        {
            return $"{base.ToString()} - {ItemCount} items, {ByteCount} bytes";
        }
    }



    [TC(typeof(EXP))] public struct Rsc8ExpressionTrack
    {
        public ushort BoneId;
        public byte Track;
        public byte TypeAndFlag;
        public byte Type => (byte)(TypeAndFlag & 0x7F);//0=Vector3, 1=Quaternion, 2=Float
        public bool Flag => (TypeAndFlag & 0x80) != 0;
        public override string ToString()
        {
            return $"{BoneId} : {Track} : {Type} : {Flag}";
        }
    }
    [TC(typeof(EXP))] public struct Rsc8ExpressionSpring
    {
        public Vector3 Vector01;
        public ushort Ushort01a;
        public ushort Ushort01b;
        public Vector3 Vector02;
        public ushort Ushort02a;
        public ushort Ushort02b;
        public Vector3 Vector03;
        public ushort Ushort03a;
        public ushort Ushort03b;
        public Vector3 Vector04;
        public ushort Ushort04a;
        public ushort Ushort04b;
        public Vector3 Vector05;
        public ushort Ushort05a;
        public ushort Ushort05b;
        public Vector3 Vector06;
        public ushort Ushort06a;
        public ushort Ushort06b;
        public Vector3 Vector07;
        public ushort Ushort07a;
        public ushort Ushort07b;
        public Vector3 Vector08;
        public ushort Ushort08a;
        public ushort Ushort08b;
        public Vector3 Vector09;
        public ushort Ushort09a;
        public ushort Ushort09b;
        public Vector3 Gravity;
        public ushort BoneId;
        public ushort Ushort10b;//0
    }

}
