using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{

    [TC(typeof(EXP))] public class Rsc7ExpressionDictionary : Rsc7FileBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_10h { get; set; } //0
        public ulong Unknown_18h { get; set; } = 1;
        public Rsc7Arr<JenkHash> Hashes { get; set; }
        public Rsc7PtrArr<Rsc7Expression> Expressions { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Expressions = reader.ReadPtrArr<Rsc7Expression>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Expressions);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc7Expression>("Expressions"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteNodeArray("Expressions", Expressions.Items);
        }

        public void Build(IEnumerable<Rsc7Expression> expressions)
        {
            var list = new List<Tuple<JenkHash, Rsc7Expression>>();
            foreach (var exp in expressions)
            {
                list.Add(new Tuple<JenkHash, Rsc7Expression>(new JenkHash(exp.ShortName?.ToLowerInvariant()), exp));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var exparr = new Rsc7Expression[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                exparr[i] = item.Item2;
            }

            Hashes = new Rsc7Arr<JenkHash>(hasharr);
            Expressions = new Rsc7PtrArr<Rsc7Expression>(exparr);
        }
    }

    [TC(typeof(EXP))] public class Rsc7Expression : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x90;
        public ulong VFT { get; set; }
        public ulong Unknown_08h { get; set; } //0
        public ulong Unknown_10h { get; set; } //0
        public ulong Unknown_18h { get; set; } //0
        public Rsc7PtrArr<Rsc7ExpressionStream> Streams { get; set; }
        public Rsc7Arr<Rsc7ExpressionTrack> Tracks { get; set; }
        public Rsc7Arr<Rsc7ExpressionSpring> Springs { get; set; }
        public Rsc7Arr<JenkHash> Variables { get; set; }
        public Rsc7StrA NameRef { get; set; }
        public uint Unknown_70h { get; set; } = 1;
        public uint Signature { get; set; }
        public uint MaxStreamSize { get; set; } // max length of any item in Streams
        public uint Unknown_7Ch { get; set; } // 3 or 2
        public ulong Unknown_80h { get; set; } //0
        public ulong Unknown_88h { get; set; } //0

        public string Name { get; set; }
        public string ShortName { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Streams = reader.ReadPtrArr<Rsc7ExpressionStream>();
            Tracks = reader.ReadArr<Rsc7ExpressionTrack>();
            Springs = reader.ReadArr<Rsc7ExpressionSpring>();
            Variables = reader.ReadArr<JenkHash>();
            NameRef = reader.ReadStrA();
            Unknown_70h = reader.ReadUInt32();
            Signature = reader.ReadUInt32();
            MaxStreamSize = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();
            Name = NameRef.Value;
            ShortName = Path.GetFileNameWithoutExtension(Name ?? "").ToLowerInvariant();
            JenkIndex.Ensure(ShortName, "GTA5");
        }
        public override void Write(Rsc7DataWriter writer)
        {
            NameRef = new(Name);
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_08h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WritePtrArr(Streams);
            writer.WriteArr(Tracks);
            writer.WriteArr(Springs);
            writer.WriteArr(Variables);
            writer.WriteStrA(NameRef);
            writer.WriteUInt32(Unknown_70h);
            writer.WriteUInt32(Signature);
            writer.WriteUInt32(MaxStreamSize);
            writer.WriteUInt32(Unknown_7Ch);
            writer.WriteUInt64(Unknown_80h);
            writer.WriteUInt64(Unknown_88h);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Signature = reader.ReadUInt32("Signature");
            Unknown_7Ch = reader.ReadUInt32("Unknown_7C");
            Streams = new(reader.ReadNodeArray<Rsc7ExpressionStream>("Streams"));
            Tracks = new(reader.ReadStructArray<Rsc7ExpressionTrack>("Tracks"));
            ShortName = Path.GetFileNameWithoutExtension(Name ?? "").ToLowerInvariant();
            JenkIndex.Ensure(ShortName, "GTA5");

            UpdateSprings();
            UpdateVariables();
            UpdateMaxStreamSize();
            UpdateJumpInstructions();
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt32("Signature", Signature);
            writer.WriteUInt32("Unknown_7C", Unknown_7Ch);
            writer.WriteNodeArray("Streams", Streams.Items);
            writer.WriteStructArray("Tracks", Tracks.Items);
        }

        public void UpdateSprings()
        {
            var springs = new List<Rsc7ExpressionSpring>();
            if (Streams.Items != null)
            {
                foreach (var stream in Streams.Items)
                {
                    foreach (var node in stream.Instructions)
                    {
                        if (node is Rsc7ExpressionOpSpring instr)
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
                        if (instr is Rsc7ExpressionOpVariable instrVar)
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
                        if (item is Rsc7ExpressionOpVariable s3)
                        {
                            var index = dict[s3.Variable];
                            s3.VariableIndex = index;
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
                        if (node is Rsc7ExpressionOpJump jump)
                        {
                            //indexes and offsets need to be updated already - done by UpdateMaxStreamSize()
                            var target = stream.Instructions[jump.Index + jump.InstructionOffset];
                            jump.Data1Offset = (uint)(target.Offset1 - jump.Offset1);
                            jump.Data2Offset = (uint)(target.Offset2 - jump.Offset2);
                            jump.Data3Offset = jump.InstructionOffset;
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

    [TC(typeof(EXP))] public class Rsc7ExpressionStream : Rsc7BlockBase, MetaNode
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
        public Rsc7ExpressionOp[] Instructions { get; set; }

        public override void Read(Rsc7DataReader reader)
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
        public override void Write(Rsc7DataWriter writer)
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
            Instructions = reader.ReadNodeArray("Instructions", Rsc7ExpressionOp.Create);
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
            var insts = new Rsc7ExpressionOp[Data3.Length];
            var s1 = new MemoryStream(Data1);
            var s2 = new MemoryStream(Data2);
            var r1 = new DataReader(s1);
            var r2 = new DataReader(s2);

            for (int i = 0; i < insts.Length; i++)
            {
                var type = (Rsc7ExpressionOpType)Data3[i];
                var inst = Rsc7ExpressionOp.Create(type);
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
            return $"{NameHash} ({Instructions?.Length ?? 0} instructions)";
        }
    }

    public enum Rsc7ExpressionOpType : byte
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
        DefineSpring = 0x0E,
        VectorAbs = 0x0F,
        VectorNeg = 0x10,
        VectorRcp = 0x11,
        VectorSqrt = 0x12,
        VectorNeg3 = 0x1B,
        VectorSquare = 0x1C,
        VectorDeg2Rad = 0x1D,
        VectorRad2Deg = 0x1E,
        VectorSaturate = 0x1F,
        TrackValid = 0x20,
        FromEuler = 0x21,
        ToEuler = 0x22,
        ObjectConvertFrom = 0x23,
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
        LookAt = 0x3E,
        PushTime = 0x3F,
        VectorTransform = 0x40,
        GetVariable = 0x42,
        SetVariable = 0x43,
        BlendVector = 0x44,
        BlendQuaternion = 0x45,
        PushDeltaTime = 0x46,
        VectorEqual = 0x48,
        VectorNotEqual = 0x49,
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOp : MetaNode
    {
        public Rsc7ExpressionOpType Type { get; set; }
        public int Offset1 { get; set; }
        public int Offset2 { get; set; }
        public int Index { get; set; }

        public Rsc7ExpressionOp() { }
        public Rsc7ExpressionOp(Rsc7ExpressionOpType type)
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

        public static Rsc7ExpressionOp Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc7ExpressionOpType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc7ExpressionOp Create(Rsc7ExpressionOpType type)
        {
            switch (type)
            {
                case Rsc7ExpressionOpType.End:
                case Rsc7ExpressionOpType.Pop:
                case Rsc7ExpressionOpType.Dup:
                case Rsc7ExpressionOpType.Push0:
                case Rsc7ExpressionOpType.Push1:
                case Rsc7ExpressionOpType.VectorAbs:
                case Rsc7ExpressionOpType.VectorNeg:
                case Rsc7ExpressionOpType.VectorRcp:
                case Rsc7ExpressionOpType.VectorSqrt:
                case Rsc7ExpressionOpType.VectorNeg3:
                case Rsc7ExpressionOpType.VectorSquare:
                case Rsc7ExpressionOpType.VectorDeg2Rad:
                case Rsc7ExpressionOpType.VectorRad2Deg:
                case Rsc7ExpressionOpType.VectorSaturate:
                case Rsc7ExpressionOpType.FromEuler:
                case Rsc7ExpressionOpType.ToEuler:
                case Rsc7ExpressionOpType.VectorAdd:
                case Rsc7ExpressionOpType.VectorSub:
                case Rsc7ExpressionOpType.VectorMul:
                case Rsc7ExpressionOpType.VectorMin:
                case Rsc7ExpressionOpType.VectorMax:
                case Rsc7ExpressionOpType.QuatMul:
                case Rsc7ExpressionOpType.VectorGreaterThan:
                case Rsc7ExpressionOpType.VectorLessThan:
                case Rsc7ExpressionOpType.VectorGreaterEqual:
                case Rsc7ExpressionOpType.VectorLessEqual:
                case Rsc7ExpressionOpType.VectorClamp:
                case Rsc7ExpressionOpType.VectorLerp:
                case Rsc7ExpressionOpType.VectorMad:
                case Rsc7ExpressionOpType.QuatSlerp:
                case Rsc7ExpressionOpType.ToVector:
                case Rsc7ExpressionOpType.PushTime:
                case Rsc7ExpressionOpType.VectorTransform:
                case Rsc7ExpressionOpType.PushDeltaTime:
                case Rsc7ExpressionOpType.VectorEqual:
                case Rsc7ExpressionOpType.VectorNotEqual:
                    return new Rsc7ExpressionOpEmpty(type);

                case Rsc7ExpressionOpType.BlendVector:
                case Rsc7ExpressionOpType.BlendQuaternion:
                    return new Rsc7ExpressionOpBlend(type);

                case Rsc7ExpressionOpType.TrackGet:
                case Rsc7ExpressionOpType.TrackGetComp:
                case Rsc7ExpressionOpType.TrackGetOffset:
                case Rsc7ExpressionOpType.TrackGetOffsetComp:
                case Rsc7ExpressionOpType.TrackGetObject:
                case Rsc7ExpressionOpType.TrackValid:
                case Rsc7ExpressionOpType.ObjectConvertFrom:
                case Rsc7ExpressionOpType.TrackSet:
                case Rsc7ExpressionOpType.TrackSetComp:
                case Rsc7ExpressionOpType.TrackSetOffset:
                case Rsc7ExpressionOpType.TrackSetOffsetComp:
                case Rsc7ExpressionOpType.TrackSetObject:
                    return new Rsc7ExpressionOpBone(type);

                case Rsc7ExpressionOpType.GetVariable:
                case Rsc7ExpressionOpType.SetVariable:
                    return new Rsc7ExpressionOpVariable(type);

                case Rsc7ExpressionOpType.Jump:
                case Rsc7ExpressionOpType.JumpIfTrue:
                case Rsc7ExpressionOpType.JumpIfFalse:
                    return new Rsc7ExpressionOpJump(type);

                case Rsc7ExpressionOpType.PushFloat:
                    return new Rsc7ExpressionOpFloat();
                case Rsc7ExpressionOpType.PushVector:
                    return new Rsc7ExpressionOpVector();
                case Rsc7ExpressionOpType.DefineSpring:
                    return new Rsc7ExpressionOpSpring();
                case Rsc7ExpressionOpType.LookAt:
                    return new Rsc7ExpressionOpLookAt();

                default: 
                    throw new Exception("Unknown instruction type");
            }
        }
        
        public override string ToString()
        {
            return $"{Index} : {Type}";
        }
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOpEmpty : Rsc7ExpressionOp
    {
        public Rsc7ExpressionOpEmpty(Rsc7ExpressionOpType type) : base(type) { }
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOpBlend : Rsc7ExpressionOp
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


        public Rsc7ExpressionOpBlend(Rsc7ExpressionOpType type) : base(type) { }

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

        public Vector4 Evaluate(Rsc7ExpressionTrack[] tracks, Prefabs.GTA5Animator animator)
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
            if (Type == Rsc7ExpressionOpType.BlendQuaternion)
            {
                r = Prefabs.GTA5Animator.QuaternionFromEuler(sum).ToVector4();
            }
            return r;
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  {SourceCount}, {NumSourceWeights}";
        }
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOpBone : Rsc7ExpressionOp
    {
        public ushort TrackIndex { get; set; } //index of the BoneTag in the Expression.BoneTracks array
        public ushort BoneId { get; set; }
        public byte Track { get; set; }
        public byte Format { get; set; }
        public byte ComponentIndex { get; set; }
        public bool UseDefaults { get; set; }

        public Rsc7ExpressionOpBone(Rsc7ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            TrackIndex = r2.ReadUInt16();
            BoneId = r2.ReadUInt16();
            Track = r2.ReadByte();
            Format = r2.ReadByte();
            ComponentIndex = r2.ReadByte();
            UseDefaults = r2.ReadByte() != 0;
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(TrackIndex);
            w2.Write(BoneId);
            w2.Write(Track);
            w2.Write(Format);
            w2.Write(ComponentIndex);
            w2.Write(UseDefaults ? (byte)1 : (byte)0);
        }
        public override void Read(MetaNodeReader reader)
        {
            TrackIndex = reader.ReadUInt16("TrackIndex");
            BoneId = reader.ReadUInt16("BoneId");
            Track = reader.ReadByte("Track");
            Format = reader.ReadByte("Format");
            ComponentIndex = reader.ReadByte("ComponentIndex");
            UseDefaults = reader.ReadBool("UseDefaults");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16("TrackIndex", TrackIndex);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteByte("Track", Track);
            writer.WriteByte("Format", Format);
            writer.WriteByte("ComponentIndex", ComponentIndex);
            writer.WriteBool("UseDefaults", UseDefaults);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  TrackIndex:{TrackIndex}, BoneId: {BoneId}, Track: {Track}, Format: {Format}, ComponentIndex: {ComponentIndex}, UseDefaults: {UseDefaults}";
        }
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOpVariable : Rsc7ExpressionOp
    {
        public JenkHash Variable { get; set; }
        public uint VariableIndex { get; set; } //index of the hash in the Expression.Variables array (autoupdated - don't need in XML)

        public Rsc7ExpressionOpVariable(Rsc7ExpressionOpType type) : base(type) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            Variable = r2.ReadUInt32();
            VariableIndex = r2.ReadUInt32();
        }
        public override void Write(DataWriter w1, DataWriter w2)
        {
            w2.Write(Variable);
            w2.Write(VariableIndex);
        }
        public override void Read(MetaNodeReader reader)
        {
            Variable = reader.ReadJenkHash("Variable");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteJenkHash("Variable", Variable);
        }

        public override string ToString()
        {
            return $"{base.ToString()}  -  Variable:{Variable}  [{VariableIndex}]";
        }
    }
    [TC(typeof(EXP))] public class Rsc7ExpressionOpJump : Rsc7ExpressionOp
    {
        public uint Data1Offset { get; set; }
        public uint Data2Offset { get; set; }
        public uint Data3Offset { get; set; }
        public uint InstructionOffset { get; set; }//for XML

        public Rsc7ExpressionOpJump(Rsc7ExpressionOpType type) : base(type) { }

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
            // TODO: calculate data offsets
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
    [TC(typeof(EXP))] public class Rsc7ExpressionOpFloat : Rsc7ExpressionOp
    {
        public float Value { get; set; }

        public Rsc7ExpressionOpFloat() : base(Rsc7ExpressionOpType.PushFloat) { }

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
    [TC(typeof(EXP))] public class Rsc7ExpressionOpVector : Rsc7ExpressionOp
    {
        public Vector4 Value { get; set; }

        public Rsc7ExpressionOpVector() : base(Rsc7ExpressionOpType.PushVector) { }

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
    [TC(typeof(EXP))] public class Rsc7ExpressionOpSpring : Rsc7ExpressionOp
    {
        public Rsc7ExpressionSpring SpringDescription { get; set; }
        public uint BoneTrackRot { get; set; }
        public uint BoneTrackPos { get; set; }
        public uint Unknown1 { get; set; }//0
        public uint Unknown2 { get; set; }//0

        public Rsc7ExpressionOpSpring() : base(Rsc7ExpressionOpType.DefineSpring) { }

        public override void Read(DataReader r1, DataReader r2)
        {
            SpringDescription = r1.ReadStruct<Rsc7ExpressionSpring>();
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
            SpringDescription = reader.ReadStruct<Rsc7ExpressionSpring>("SpringDescription");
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
    [TC(typeof(EXP))] public class Rsc7ExpressionOpLookAt : Rsc7ExpressionOp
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

        public Rsc7ExpressionOpLookAt() : base(Rsc7ExpressionOpType.LookAt) { }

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

    [TC(typeof(EXP))] public struct Rsc7ExpressionTrack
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
    [TC(typeof(EXP))] public struct Rsc7ExpressionSpring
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
