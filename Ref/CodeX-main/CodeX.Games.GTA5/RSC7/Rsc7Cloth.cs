using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{

    [TC(typeof(EXP))] public class Rsc7ClothDictionary : Rsc7FileBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_10h; //0
        public ulong Unknown_18h = 1;
        public Rsc7Arr<JenkHash> Hashes { get; set; }
        public Rsc7PtrArr<Rsc7CharacterCloth> Clothes { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Clothes = reader.ReadPtrArr<Rsc7CharacterCloth>();

            if ((Clothes.Items != null) && (Hashes.Items != null))
            {
                for (int i = 0; i < Clothes.Items.Length; i++)
                {
                    var h = (i < Hashes.Items.Length) ? Hashes.Items[i] : 0;
                    if (Clothes.Items[i] != null)
                    {
                        Clothes.Items[i].NameHash = h;
                    }
                }
            }

            //if (Unknown_10h != 0)
            //{ }//no hit
            //if (Unknown_18h != 1)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Clothes);
        }
        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc7CharacterCloth>("Clothes"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Clothes", Clothes.Items);
        }

        public void Build(IEnumerable<Rsc7CharacterCloth> clothes)
        {
            var list = new List<Tuple<JenkHash, Rsc7CharacterCloth>>();
            foreach (var cloth in clothes)
            {
                list.Add(new Tuple<JenkHash, Rsc7CharacterCloth>(cloth.NameHash, cloth));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var clotharr = new Rsc7CharacterCloth[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                clotharr[i] = item.Item2;
            }

            Hashes = new Rsc7Arr<JenkHash>(hasharr);
            Clothes = new Rsc7PtrArr<Rsc7CharacterCloth>(clotharr);
        }
    }

    [TC(typeof(EXP))] public class Rsc7ClothController : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x80;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public Rsc7Ptr<Rsc7ClothBridgeSimGfx> BridgeSimGfx { get; set; }
        public Rsc7Ptr<Rsc7MorphController> MorphController { get; set; }
        public Rsc7Ptr<Rsc7VerletCloth> VerletCloth1 { get; set; }
        public Rsc7Ptr<Rsc7VerletCloth> VerletCloth2 { get; set; }
        public Rsc7Ptr<Rsc7VerletCloth> VerletCloth3 { get; set; }
        public ulong Unknown_38h; //0
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public uint Type { get; set; }
        public uint Unknown_54h; //0
        public string Name { get; set; } //32 chars
        public float Unknown_78h { get; set; } // 0.0f, 1.0f
        public uint Unknown_7Ch; //0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            BridgeSimGfx = reader.ReadPtr<Rsc7ClothBridgeSimGfx>();
            MorphController = reader.ReadPtr<Rsc7MorphController>();
            VerletCloth1 = reader.ReadPtr<Rsc7VerletCloth>();
            VerletCloth2 = reader.ReadPtr<Rsc7VerletCloth>();
            VerletCloth3 = reader.ReadPtr<Rsc7VerletCloth>();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Type = reader.ReadUInt32();
            Unknown_54h = reader.ReadUInt32();
            Name = Encoding.ASCII.GetString(reader.ReadBytes(32)).TrimEnd('\0');
            Unknown_78h = reader.ReadSingle();
            Unknown_7Ch = reader.ReadUInt32();

            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
            //if (Unknown_40h != 0)
            //{ }//no hit
            //if (Unknown_48h != 0)
            //{ }//no hit
            //if (Unknown_54h != 0)
            //{ }//no hit
            //if ((Unknown_78h != 0) && (Unknown_78h != 1.0f))
            //{ }//no hit
            //if (Unknown_7Ch != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            if (Name.Length > 32) Name = Name.Substring(0, 32);
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WritePtr(BridgeSimGfx);
            writer.WritePtr(MorphController);
            writer.WritePtr(VerletCloth1);
            writer.WritePtr(VerletCloth2);
            writer.WritePtr(VerletCloth3);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt32(Type);
            writer.WriteUInt32(Unknown_54h);
            writer.WriteBytes(Encoding.ASCII.GetBytes(Name.PadRight(32, '\0')));
            writer.WriteSingle(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
        }
        public virtual void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Type = reader.ReadUInt32("Type");
            Unknown_78h = reader.ReadSingle("Unknown78");
            BridgeSimGfx = new(reader.ReadNode<Rsc7ClothBridgeSimGfx>("BridgeSimGfx"));
            MorphController = new(reader.ReadNode<Rsc7MorphController>("MorphController"));
            VerletCloth1 = new(reader.ReadNode<Rsc7VerletCloth>("VerletCloth1"));
            VerletCloth2 = new(reader.ReadNode<Rsc7VerletCloth>("VerletCloth2"));
            VerletCloth3 = new(reader.ReadNode<Rsc7VerletCloth>("VerletCloth3"));
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt32("Type", Type);
            writer.WriteSingle("Unknown78", Unknown_78h);
            writer.WriteNode("BridgeSimGfx", BridgeSimGfx.Item);
            writer.WriteNode("MorphController", MorphController.Item);
            writer.WriteNode("VerletCloth1", VerletCloth1.Item);
            writer.WriteNode("VerletCloth2", VerletCloth2.Item);
            writer.WriteNode("VerletCloth3", VerletCloth3.Item);
        }
    }

    [TC(typeof(EXP))] public class Rsc7ClothBridgeSimGfx : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x140;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public uint VertexCount { get; set; }
        public uint Unknown_14h { get; set; }
        public uint Unknown_18h { get; set; }
        public uint Unknown_1Ch; //0
        public Rsc7Arr<float> Unknown_20h { get; set; }
        public Rsc7Arr<float> Unknown_30h { get; set; }
        public Rsc7Arr<float> Unknown_40h { get; set; }
        public ulong Unknown_50h; //0
        public ulong Unknown_58h; //0
        public Rsc7Arr<float> Unknown_60h { get; set; }
        public Rsc7Arr<uint> Unknown_70h { get; set; }
        public Rsc7Arr<uint> Unknown_80h { get; set; }
        public ulong Unknown_90h; //0
        public ulong Unknown_98h; //0
        public Rsc7Arr<float> Unknown_A0h { get; set; }
        public Rsc7Arr<uint> Unknown_B0h { get; set; }
        public Rsc7Arr<uint> Unknown_C0h { get; set; }
        public ulong Unknown_D0h; //0
        public ulong Unknown_D8h; //0
        public Rsc7Arr<ushort> Unknown_E0h { get; set; }
        public Rsc7Arr<ushort> Unknown_F0h { get; set; }
        public Rsc7Arr<ushort> Unknown_100h { get; set; }
        public ulong Unknown_110h; //0
        public ulong Unknown_118h; //0
        public ulong Unknown_120h; //0
        public Rsc7Arr<uint> Unknown_128h { get; set; }
        public ulong Unknown_138h; //0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            VertexCount = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Unknown_20h = reader.ReadArr<float>();
            Unknown_30h = reader.ReadArr<float>();
            Unknown_40h = reader.ReadArr<float>();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadArr<float>();
            Unknown_70h = reader.ReadArr<uint>();
            Unknown_80h = reader.ReadArr<uint>();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Unknown_A0h = reader.ReadArr<float>();
            Unknown_B0h = reader.ReadArr<uint>();
            Unknown_C0h = reader.ReadArr<uint>();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadArr<ushort>();
            Unknown_F0h = reader.ReadArr<ushort>();
            Unknown_100h = reader.ReadArr<ushort>();
            Unknown_110h = reader.ReadUInt64();
            Unknown_118h = reader.ReadUInt64();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadArr<uint>();
            Unknown_138h = reader.ReadUInt64();


            //if ((Unknown_20h.Items!=null)&&(Unknown_20h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_30h.Items!=null)&&(Unknown_30h.Items.Length != VertexCount))
            //{ }//no hit
            //if ((Unknown_40h.Items!=null)&&(Unknown_40h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_60h.Items!=null)&&(Unknown_60h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_70h.Items!=null)&&(Unknown_70h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_80h.Items!=null)&&(Unknown_80h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_A0h.Items!=null)&&(Unknown_A0h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_B0h.Items!=null)&&(Unknown_B0h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_C0h.Items!=null)&&(Unknown_C0h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_E0h.Items!=null)&&(Unknown_E0h.Items.Length != VertexCount))
            //{ }//no hit
            //if ((Unknown_F0h.Items!=null)&&(Unknown_F0h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_100h.Items!=null)&&(Unknown_100h.Items.Length != VertexCount))
            //{ }
            //if ((Unknown_128h.Items!=null)&&(Unknown_128h.Items.Length != VertexCount))
            //{ }

            //switch (Unknown_14h)
            //{
            //    case 0:
            //    case 12://yft
            //    case 20://yft
            //    case 25://yft
            //    case 26://yft
            //    case 36://yft
            //    case 37://yft
            //    case 50://yft
            //    case 66://yft
            //    case 123://yft
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_18h)
            //{
            //    case 0:
            //    case 9://yft
            //    case 13://yft
            //    case 15://yft
            //    case 17://yft
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unknown_1Ch != 0)
            //{ }//no hit
            //if (Unknown_50h != 0)
            //{ }//no hit
            //if (Unknown_58h != 0)
            //{ }//no hit
            //if (Unknown_90h != 0)
            //{ }//no hit
            //if (Unknown_98h != 0)
            //{ }//no hit
            //if (Unknown_D0h != 0)
            //{ }//no hit
            //if (Unknown_D8h != 0)
            //{ }//no hit
            //if (Unknown_110h != 0)
            //{ }//no hit
            //if (Unknown_118h != 0)
            //{ }//no hit
            //if (Unknown_120h != 0)
            //{ }//no hit
            //if (Unknown_138h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt32(VertexCount);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteArr(Unknown_20h);
            writer.WriteArr(Unknown_30h);
            writer.WriteArr(Unknown_40h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteArr(Unknown_60h);
            writer.WriteArr(Unknown_70h);
            writer.WriteArr(Unknown_80h);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt64(Unknown_98h);
            writer.WriteArr(Unknown_A0h);
            writer.WriteArr(Unknown_B0h);
            writer.WriteArr(Unknown_C0h);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteArr(Unknown_E0h);
            writer.WriteArr(Unknown_F0h);
            writer.WriteArr(Unknown_100h);
            writer.WriteUInt64(Unknown_110h);
            writer.WriteUInt64(Unknown_118h);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteArr(Unknown_128h);
            writer.WriteUInt64(Unknown_138h);
        }
        public void Read(MetaNodeReader reader)
        {
            VertexCount = reader.ReadUInt32("VertexCount");
            Unknown_14h = reader.ReadUInt32("Unknown14");
            Unknown_18h = reader.ReadUInt32("Unknown18");
            Unknown_20h = new(reader.ReadSingleArray("Unknown20"));
            Unknown_30h = new(reader.ReadSingleArray("Unknown30"));
            Unknown_40h = new(reader.ReadSingleArray("Unknown40"));
            Unknown_60h = new(reader.ReadSingleArray("Unknown60"));
            Unknown_70h = new(reader.ReadUInt32Array("Unknown70"));
            Unknown_80h = new(reader.ReadUInt32Array("Unknown80"));
            Unknown_A0h = new(reader.ReadSingleArray("UnknownA0"));
            Unknown_B0h = new(reader.ReadUInt32Array("UnknownB0"));
            Unknown_C0h = new(reader.ReadUInt32Array("UnknownC0"));
            Unknown_E0h = new(reader.ReadUInt16Array("UnknownE0"));
            Unknown_F0h = new(reader.ReadUInt16Array("UnknownF0"));
            Unknown_100h = new(reader.ReadUInt16Array("Unknown100"));
            Unknown_128h = new(reader.ReadUInt32Array("Unknown128"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("VertexCount", VertexCount);
            writer.WriteUInt32("Unknown14", Unknown_14h);
            writer.WriteUInt32("Unknown18", Unknown_18h);
            writer.WriteSingleArray("Unknown20", Unknown_20h.Items);
            writer.WriteSingleArray("Unknown30", Unknown_30h.Items);
            writer.WriteSingleArray("Unknown40", Unknown_40h.Items);
            writer.WriteSingleArray("Unknown60", Unknown_60h.Items);
            writer.WriteUInt32Array("Unknown70", Unknown_70h.Items);
            writer.WriteUInt32Array("Unknown80", Unknown_80h.Items);
            writer.WriteSingleArray("UnknownA0", Unknown_A0h.Items);
            writer.WriteUInt32Array("UnknownB0", Unknown_B0h.Items);
            writer.WriteUInt32Array("UnknownC0", Unknown_C0h.Items);
            writer.WriteUInt16Array("UnknownE0", Unknown_E0h.Items);
            writer.WriteUInt16Array("UnknownF0", Unknown_F0h.Items);
            writer.WriteUInt16Array("Unknown100", Unknown_100h.Items);
            writer.WriteUInt32Array("Unknown128", Unknown_128h.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc7ClothInstanceTuning : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public float Unknown_10h { get; set; } // 3.14159274f, 4.7f
        public float Unknown_14h { get; set; } // 0.5235988f, 0.52f
        public ulong Unknown_18h; //0
        public float Unknown_20h { get; set; } // 0.0f, 4.0f
        public float Unknown_24h { get; set; } // 0.0f, 2.0f
        public float Unknown_28h { get; set; } // 0.0f, 2.0f, 8.0f
        public float Unknown_2Ch { get; set; } // 0.0f, 4.0f
        public uint Flags { get; set; }
        public float Unknown_34h { get; set; } // -1.0f, 2.0f, 0.35f, 1.5f, 0.5f, 0.85f
        public float Unknown_38h { get; set; } // 0.0f, 0.1f, 0.0025f, 0.002f, 0.0015f, 0.0005f, 0.0001f
        public uint Unknown_3Ch { get; set; } // 0, 0x00204802   -wtf?

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadSingle();
            Unknown_14h = reader.ReadSingle();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadSingle();
            Unknown_24h = reader.ReadSingle();
            Unknown_28h = reader.ReadSingle();
            Unknown_2Ch = reader.ReadSingle();
            Flags = reader.ReadUInt32();
            Unknown_34h = reader.ReadSingle();
            Unknown_38h = reader.ReadSingle();
            Unknown_3Ch = reader.ReadUInt32();

            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_18h != 0)
            //{ }//no hit
            //switch (Unknown_10h)
            //{
            //    case 3.14159274f:
            //    case 4.7f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_14h)
            //{
            //    case 0.5235988f:
            //    case 0.52f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_20h)
            //{
            //    case 0:
            //    case 4.0f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_24h)
            //{
            //    case 0:
            //    case 2.0f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_28h)
            //{
            //    case 0:
            //    case 2.0f:
            //    case 8.0f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_2Ch)
            //{
            //    case 0:
            //    case 4.0f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_30h)//looks like flags
            //{
            //    case 0://rareish
            //    case 1:
            //    case 4:
            //    case 8:
            //    case 16:
            //    case 24:
            //    case 40:
            //    case 128:
            //    case 130:
            //    case 256:
            //    case 512:
            //    case 528:
            //    case 1280:
            //    case 1792:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_34h)
            //{
            //    case -1.0f:
            //    case 2.0f:
            //    case 0.35f:
            //    case 1.5f:
            //    case 0.5f:
            //    case 0.85f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_38h)
            //{
            //    case 0:
            //    case 0.1f:
            //    case 0.0025f:
            //    case 0.002f:
            //    case 0.0015f:
            //    case 0.0005f:
            //    case 0.0001f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_3Ch)
            //{
            //    case 0:
            //    case 0x00204802: //??? 
            //        break;
            //    default:
            //        break;
            //}
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteSingle(Unknown_10h);
            writer.WriteSingle(Unknown_14h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteSingle(Unknown_20h);
            writer.WriteSingle(Unknown_24h);
            writer.WriteSingle(Unknown_28h);
            writer.WriteSingle(Unknown_2Ch);
            writer.WriteUInt32(Flags);
            writer.WriteSingle(Unknown_34h);
            writer.WriteSingle(Unknown_38h);
            writer.WriteUInt32(Unknown_3Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_10h = reader.ReadSingle("Unknown10");
            Unknown_14h = reader.ReadSingle("Unknown14");
            Unknown_20h = reader.ReadSingle("Unknown20");
            Unknown_24h = reader.ReadSingle("Unknown24");
            Unknown_28h = reader.ReadSingle("Unknown28");
            Unknown_2Ch = reader.ReadSingle("Unknown2C");
            Flags = reader.ReadUInt32("Flags");
            Unknown_34h = reader.ReadSingle("Unknown34");
            Unknown_38h = reader.ReadSingle("Unknown38");
            Unknown_3Ch = reader.ReadUInt32("Unknown3C");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteSingle("Unknown10", Unknown_10h);
            writer.WriteSingle("Unknown14", Unknown_14h);
            writer.WriteSingle("Unknown20", Unknown_20h);
            writer.WriteSingle("Unknown24", Unknown_24h);
            writer.WriteSingle("Unknown28", Unknown_28h);
            writer.WriteSingle("Unknown2C", Unknown_2Ch);
            writer.WriteUInt32("Flags", Flags);
            writer.WriteSingle("Unknown34", Unknown_34h);
            writer.WriteSingle("Unknown38", Unknown_38h);
            writer.WriteUInt32("Unknown3C", Unknown_3Ch);
        }
    }

    [TC(typeof(EXP))] public class Rsc7VerletCloth : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x180;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }
        public ulong Unknown_20h; //0
        public ulong Unknown_28h; //0
        public Vector3 BBMin { get; set; }
        public uint Unknown_3Ch { get; set; }    // 0, 0x7f7fffff (yft only)
        public Vector3 BBMax { get; set; }
        public uint Unknown_4Ch { get; set; }    // 0, 0xff7fffff (yft only)
        public float Unknown_50h { get; set; } // 3.5424633f, 3.54442024f, 3.54442787f, 3.54441643f
        public uint Unknown_54h = 1;
        public ulong Unknown_58h; //0
        public ulong Unknown_60h; //0
        public ulong Unknown_68h; //0
        public Rsc7Arr<Vector4> Vertices2 { get; set; } //vertex infos? original positions..?
        public Rsc7Arr<Vector4> Vertices { get; set; } //vertex positions  (in bind pose?)
        public ulong Unknown_90h; //0
        public ulong Unknown_98h; //0
        public ulong Unknown_A0h; //0
        public float Unknown_A8h { get; set; } //9999, 100
        public float Unknown_ACh { get; set; } //9999, 0
        public ulong Unknown_B0h; //0
        public ulong Unknown_B8h; //0
        public ulong Unknown_C0h; //0
        public ulong Unknown_C8h; //0
        public ulong Unknown_D0h; //0
        public ulong Unknown_D8h; //0
        public ulong Unknown_E0h; //0
        public uint Unknown_E8h { get; set; } // ?
        public uint ConstraintCount { get; set; } //constraints count 
        public uint VertexCount { get; set; } //vertices count
        public uint Unknown_F4h; //0
        public ushort Unknown_F8h = 3;
        public ushort Unknown_FAh { get; set; } // 0, 2 (yft only)
        public uint Unknown_FCh; //0
        public Rsc7Arr<Rsc7VerletClothConstraint> Constraints2 { get; set; }
        public Rsc7Arr<Rsc7VerletClothConstraint> Constraints { get; set; }
        public ulong Unknown_120h; //0
        public ulong Unknown_128h; //0
        public Rsc7Ptr<Rsc7EnvClothVerletBehavior> Behavior { get; set; }
        public ulong Unknown_138h = 0x100000;
        public Rsc7Ptr<Rsc7VerletClothUnk> Unknown_140h { get; set; }
        public ushort Unknown_148h { get; set; } // ?  min:1, max:31
        public ushort VertexCount2 { get; set; } //also vertices count
        public uint Unknown_14Ch; //0
        public ulong Unknown_150h; //0
        public float Unknown_158h { get; set; }
        public uint Unknown_15Ch; //0
        public ulong Unknown_160h; //0
        public ulong Unknown_168h; //0
        public ulong Unknown_170h; //0
        public ulong Unknown_178h; //0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Bounds = reader.ReadPtr(Rsc7Bounds.Create);
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            BBMin = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            BBMax = reader.ReadVector3();
            Unknown_4Ch = reader.ReadUInt32();
            Unknown_50h = reader.ReadSingle();
            Unknown_54h = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadUInt64();
            Unknown_68h = reader.ReadUInt64();
            Vertices2 = reader.ReadArr<Vector4>();
            Vertices = reader.ReadArr<Vector4>();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Unknown_A0h = reader.ReadUInt64();
            Unknown_A8h = reader.ReadSingle();
            Unknown_ACh = reader.ReadSingle();
            Unknown_B0h = reader.ReadUInt64();
            Unknown_B8h = reader.ReadUInt64();
            Unknown_C0h = reader.ReadUInt64();
            Unknown_C8h = reader.ReadUInt64();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt32();
            ConstraintCount = reader.ReadUInt32();
            VertexCount = reader.ReadUInt32();
            Unknown_F4h = reader.ReadUInt32();
            Unknown_F8h = reader.ReadUInt16();
            Unknown_FAh = reader.ReadUInt16();
            Unknown_FCh = reader.ReadUInt32();
            Constraints2 = reader.ReadArr<Rsc7VerletClothConstraint>();
            Constraints = reader.ReadArr<Rsc7VerletClothConstraint>();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            Behavior = reader.ReadPtr<Rsc7EnvClothVerletBehavior>();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadPtr<Rsc7VerletClothUnk>();
            Unknown_148h = reader.ReadUInt16();
            VertexCount2 = reader.ReadUInt16();
            Unknown_14Ch = reader.ReadUInt32();
            Unknown_150h = reader.ReadUInt64();
            Unknown_158h = reader.ReadSingle();
            Unknown_15Ch = reader.ReadUInt32();
            Unknown_160h = reader.ReadUInt64();
            Unknown_168h = reader.ReadUInt64();
            Unknown_170h = reader.ReadUInt64();
            Unknown_178h = reader.ReadUInt64();

            if (Bounds.Item != null)
            {
                Bounds.Item.Owner = this;
            }

            //if (BBMin.X > BBMax.X)
            //{ }//no hit
            //if (BBMin.Y > BBMax.Y)
            //{ }//no hit
            //if (BBMin.Z > BBMax.Z)
            //{ }//no hit
            //if ((Vertices2.Items?.Length ?? (int)VertexCount) != VertexCount)
            //{ }//no hit
            //if ((Vertices.Items?.Length ?? 0) != VertexCount)
            //{ }//no hit
            //if ((Constraints2.Items?.Length ?? 0) != 0)//seems to be no field matching this
            //{ }
            //if ((Constraints.Items?.Length ?? 0) != ConstraintCount)
            //{ }//no hit
            //if (VertexCount2 != VertexCount)
            //{ }//no hit
            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_10h != 0)
            //{ }//no hit
            //if (Unknown_20h != 0)
            //{ }//no hit
            //if (Unknown_28h != 0)
            //{ }//no hit
            //switch (Unknown_3Ch)
            //{
            //    case 0:
            //    case 0x7f7fffff: //yft only
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_4Ch)
            //{
            //    case 0:
            //    case 0xff7fffff: //yft only
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_50h)
            //{
            //    case 3.5424633f:
            //    case 3.54442024f:
            //    case 3.54442787f:
            //    case 3.54441643f:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unknown_54h != 1)
            //{ }//no hit
            //if (Unknown_58h != 0)
            //{ }//no hit
            //if (Unknown_60h != 0)
            //{ }//no hit
            //if (Unknown_68h != 0)
            //{ }//no hit
            //if (Unknown_90h != 0)
            //{ }//no hit
            //if (Unknown_98h != 0)
            //{ }//no hit
            //if (Unknown_A0h != 0)
            //{ }//no hit
            //if (Unknown_B0h != 0)
            //{ }//no hit
            //if (Unknown_B8h != 0)
            //{ }//no hit
            //if (Unknown_C0h != 0)
            //{ }//no hit
            //if (Unknown_C8h != 0)
            //{ }//no hit
            //if (Unknown_D0h != 0)
            //{ }//no hit
            //if (Unknown_D8h != 0)
            //{ }//no hit
            //if (Unknown_E0h != 0)
            //{ }//no hit
            //switch (Unknown_E8h)
            //{
            //    case 2:
            //    case 4:
            //    case 8:
            //    case 10:
            //    case 16:
            //    case 18:
            //    case 19:
            //    case 20:
            //    case 21:
            //    case 23:
            //    case 24:
            //    case 25:
            //    case 26:
            //    case 27:
            //    case 28:
            //    case 29:
            //    case 30:
            //    case 31:
            //    case 33:
            //    case 34:
            //    case 35:
            //    case 37:
            //    case 38:
            //    case 39:
            //    case 41:
            //    case 45://yft
            //    case 50:
            //    case 54://yft
            //    case 56:
            //    case 62:
            //    case 64://yft
            //    case 73:
            //    case 75:
            //    case 78://yft
            //    case 94://yft
            //    case 103:
            //    case 116://yft
            //    case 128://yft
            //    case 132://yft
            //    case 142://yft
            //    case 159://yft
            //    case 173://yft
            //    case 175://yft
            //    case 176://yft
            //    case 177://yft
            //    case 202://yft
            //    case 230://yft
            //    case 233://yft
            //    case 287://yft
            //    case 389://yft
            //    case 456://yft
            //    case 566://yft
            //        break;
            //    default:
            //        break;//+more in yfts
            //}
            //if (Unknown_F4h != 0)
            //{ }//no hit
            //if (Unknown_F8h != 3)
            //{ }//no hit
            //switch (Unknown_FAh)
            //{
            //    case 0:
            //    case 2: //yft
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unknown_FCh != 0)
            //{ }//no hit
            //if (Unknown_120h != 0)
            //{ }//no hit
            //if (Unknown_128h != 0)
            //{ }//no hit
            //if (Unknown_138h != 0x100000)
            //{ }//no hit
            //switch (Unknown_148h)
            //{
            //    case 1:
            //    case 2:
            //    case 3:
            //    case 4:
            //    case 5:
            //    case 6:
            //    case 7:
            //    case 8://ped cloth only up to 8
            //    case 9:
            //    case 10:
            //    case 11:
            //    case 12:
            //    case 13:
            //    case 14:
            //    case 15:
            //    case 16:
            //    case 17:
            //    case 18:
            //    case 19:
            //    case 20:
            //    case 21:
            //    case 22:
            //    case 23:
            //    case 24:
            //    case 25:
            //    case 26:
            //    case 27:
            //    case 28:
            //    case 30:
            //    case 31:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unknown_14Ch != 0)
            //{ }//no hit
            //if (Unknown_150h != 0)
            //{ }//no hit
            //if (Unknown_15Ch != 0)
            //{ }//no hit
            //if (Unknown_160h != 0)
            //{ }//no hit
            //if (Unknown_168h != 0)
            //{ }//no hit
            //if (Unknown_170h != 0)
            //{ }//no hit
            //if (Unknown_178h != 0)
            //{ }//no hit

        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WritePtr(Bounds);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteVector3(BBMin);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector3(BBMax);
            writer.WriteUInt32(Unknown_4Ch);
            writer.WriteSingle(Unknown_50h);
            writer.WriteUInt32(Unknown_54h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt64(Unknown_68h);
            writer.WriteArr(Vertices2);
            writer.WriteArr(Vertices);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt64(Unknown_98h);
            writer.WriteUInt64(Unknown_A0h);
            writer.WriteSingle(Unknown_A8h);
            writer.WriteSingle(Unknown_ACh);
            writer.WriteUInt64(Unknown_B0h);
            writer.WriteUInt64(Unknown_B8h);
            writer.WriteUInt64(Unknown_C0h);
            writer.WriteUInt64(Unknown_C8h);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteUInt64(Unknown_E0h);
            writer.WriteUInt32(Unknown_E8h);
            writer.WriteUInt32(ConstraintCount);
            writer.WriteUInt32(VertexCount);
            writer.WriteUInt32(Unknown_F4h);
            writer.WriteUInt16(Unknown_F8h);
            writer.WriteUInt16(Unknown_FAh);
            writer.WriteUInt32(Unknown_FCh);
            writer.WriteArr(Constraints2);
            writer.WriteArr(Constraints);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteUInt64(Unknown_128h);
            writer.WritePtr(Behavior);
            writer.WriteUInt64(Unknown_138h);
            writer.WritePtr(Unknown_140h);
            writer.WriteUInt16(Unknown_148h);
            writer.WriteUInt16(VertexCount2);
            writer.WriteUInt32(Unknown_14Ch);
            writer.WriteUInt64(Unknown_150h);
            writer.WriteSingle(Unknown_158h);
            writer.WriteUInt32(Unknown_15Ch);
            writer.WriteUInt64(Unknown_160h);
            writer.WriteUInt64(Unknown_168h);
            writer.WriteUInt64(Unknown_170h);
            writer.WriteUInt64(Unknown_178h);
        }
        public void Read(MetaNodeReader reader)
        {
            BBMin = reader.ReadVector3("BBMin");
            BBMax = reader.ReadVector3("BBMax");
            Unknown_3Ch = reader.ReadUInt32("Unknown3C");
            Unknown_4Ch = reader.ReadUInt32("Unknown4C");
            Unknown_50h = reader.ReadSingle("Unknown50");
            Unknown_A8h = reader.ReadSingle("UnknownA8");
            Unknown_ACh = reader.ReadSingle("UnknownAC");
            Unknown_E8h = reader.ReadUInt32("UnknownE8");
            Unknown_FAh = reader.ReadUInt16("UnknownFA");
            Unknown_148h = reader.ReadUInt16("Unknown148");
            Unknown_158h = reader.ReadSingle("Unknown158");
            Vertices = new(reader.ReadVector4Array("Vertices"));
            Vertices2 = new(reader.ReadVector4Array("Vertices2"));
            Constraints = new(reader.ReadStructArray<Rsc7VerletClothConstraint>("Constraints"));
            Constraints2 = new(reader.ReadStructArray<Rsc7VerletClothConstraint>("Constraints2"));
            Unknown_140h = new(reader.ReadNode<Rsc7VerletClothUnk>("Unknown140"));
            Behavior = new(reader.ReadNode<Rsc7EnvClothVerletBehavior>("Behavior"));
            Bounds = new(reader.ReadNode("Bounds", Rsc7Bounds.Create));

            VertexCount = VertexCount2 = (ushort)(Vertices.Items?.Length ?? 0);
            ConstraintCount = (ushort)(Constraints.Items?.Length ?? 0);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteVector3("BBMin", BBMin);
            writer.WriteVector3("BBMax", BBMax);
            writer.WriteUInt32("Unknown3C", Unknown_3Ch);
            writer.WriteUInt32("Unknown4C", Unknown_4Ch);
            writer.WriteSingle("Unknown50", Unknown_50h);
            writer.WriteSingle("UnknownA8", Unknown_A8h);
            writer.WriteSingle("UnknownAC", Unknown_ACh);
            writer.WriteUInt32("UnknownE8", Unknown_E8h);
            writer.WriteUInt16("UnknownFA", Unknown_FAh);
            writer.WriteUInt16("Unknown148", Unknown_148h);
            writer.WriteSingle("Unknown158", Unknown_158h);
            writer.WriteNode("Unknown140", Unknown_140h.Item);
            writer.WriteNode("Behavior", Behavior.Item);
            writer.WriteVector4Array("Vertices", Vertices.Items);
            writer.WriteVector4Array("Vertices2", Vertices2.Items);
            writer.WriteStructArray("Constraints", Constraints.Items);
            writer.WriteStructArray("Constraints2", Constraints2.Items);
            writer.WriteNode("Bounds", Bounds.Item);
        }
    }

    [TC(typeof(EXP))] public class Rsc7EnvClothVerletBehavior : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;//phEnvClothVerletBehavior:phClothVerletBehavior:phInstBehavior
        public ulong Unknown_0h; //0
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public ulong Unknown_18h; //0
        public ulong Unknown_20h; //0
        public ulong Unknown_28h; //0
        public ulong Unknown_30h; //0
        public ulong Unknown_38h; //0

        public override void Read(Rsc7DataReader reader)
        {
            Unknown_0h = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();

            //if (Unknown_0h != 0)
            //{ }//no hit
            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_10h != 0)
            //{ }//no hit
            //if (Unknown_18h != 0)
            //{ }//no hit
            //if (Unknown_20h != 0)
            //{ }//no hit
            //if (Unknown_28h != 0)
            //{ }//no hit
            //if (Unknown_30h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(Unknown_0h);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
        }
        public void Read(MetaNodeReader reader)
        { }
        public void Write(MetaNodeWriter writer)
        { }
    }

    [TC(typeof(EXP))] public class Rsc7EnvironmentCloth : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x80;
        public ulong VFT { get; set; } = 0x1406065D8;
        public ulong Unknown_8h; //0
        public Rsc7Ptr<Rsc7ClothInstanceTuning> InstanceTuning { get; set; }
        public Rsc7Ptr<Rsc7FragDrawable> Drawable { get; set; }
        public ulong Unknown_20h; //0
        public Rsc7Ptr<Rsc7ClothController> Controller { get; set; }
        public ulong Unknown_30h; //0
        public ulong Unknown_38h; //0
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public ulong Unknown_50h; //0
        public ulong Unknown_58h; //0
        public Rsc7Arr<uint> UnknownData { get; set; }
        public ulong Unknown_70h; //0
        public uint Unknown_78h { get; set; } // 0, 16, 48
        public uint Unknown_7Ch; //0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            InstanceTuning = reader.ReadPtr<Rsc7ClothInstanceTuning>();
            Drawable = reader.ReadPtr<Rsc7FragDrawable>();
            Unknown_20h = reader.ReadUInt64();
            Controller = reader.ReadPtr<Rsc7ClothController>();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            UnknownData = reader.ReadArr<uint>();
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();

            if (Drawable.Item != null)
            {
                Drawable.Item.Owner = this;
            }

            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_20h != 0)
            //{ }//no hit
            //if (Unknown_30h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
            //if (Unknown_40h != 0)
            //{ }//no hit
            //if (Unknown_48h != 0)
            //{ }//no hit
            //if (Unknown_50h != 0)
            //{ }//no hit
            //if (Unknown_58h != 0)
            //{ }//no hit
            //if (Unknown_70h != 0)
            //{ }//no hit
            //if (Unknown_7Ch != 0)
            //{ }//no hit
            //switch (Unknown_78h)
            //{
            //    case 0:
            //    case 16:
            //    case 48:
            //        break;
            //    default:
            //        break;//no hit
            //}
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WritePtr(InstanceTuning);
            writer.WritePtr(Drawable);
            writer.WriteUInt64(Unknown_20h);
            writer.WritePtr(Controller);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteArr(UnknownData);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
            writer.WriteUInt64(Unknown_7Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_78h = reader.ReadUInt32("Unknown78");
            UnknownData = new(reader.ReadUInt32Array("UnknownData"));
            Controller = new(reader.ReadNode<Rsc7ClothController>("Controller"));
            InstanceTuning = new(reader.ReadNode<Rsc7ClothInstanceTuning>("InstanceTuning"));
            Drawable = new(reader.ReadNode<Rsc7FragDrawable>("Drawable"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("Unknown78", Unknown_78h);
            writer.WriteUInt32Array("UnknownData", UnknownData.Items);
            writer.WriteNode("Controller", Controller.Item);
            writer.WriteNode("InstanceTuning", InstanceTuning.Item);
            writer.WriteNode("Drawable", Drawable.Item);
        }
    }

    [TC(typeof(EXP))] public class Rsc7CharacterCloth : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0xD0;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public Rsc7Arr<Vector4> Unknown_10h { get; set; }
        public Rsc7Ptr<Rsc7CharacterClothController> Controller { get; set; }
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }
        public Rsc7Arr<uint> BoneIds { get; set; } //maps to items in Bound.Children
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public Matrix4x4 Transform { get; set; }
        public Rsc7Arr<uint> Unknown_90h { get; set; }
        public ulong Unknown_A0h; //0
        public ulong Unknown_A8h; //0
        public ulong Unknown_B0h; //0
        public ulong Unknown_B8h; //0
        public ulong Unknown_C0h = 1;
        public ulong Unknown_C8h; //0

        public JenkHash NameHash { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadArr<Vector4>();
            Controller = reader.ReadPtr<Rsc7CharacterClothController>();
            Bounds = reader.ReadPtr<Rsc7Bounds>(Rsc7Bounds.Create);
            BoneIds = reader.ReadArr<uint>();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Transform = reader.ReadMatrix4x4();
            Unknown_90h = reader.ReadArr<uint>();
            Unknown_A0h = reader.ReadUInt64();
            Unknown_A8h = reader.ReadUInt64();
            Unknown_B0h = reader.ReadUInt64();
            Unknown_B8h = reader.ReadUInt64();
            Unknown_C0h = reader.ReadUInt64();
            Unknown_C8h = reader.ReadUInt64();

            if (Bounds.Item != null)
            {
                Bounds.Item.Owner = this;
            }

            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_40h != 0)
            //{ }//no hit
            //if (Unknown_48h != 0)
            //{ }//no hit
            //if (Unknown_A0h != 0)
            //{ }//no hit
            //if (Unknown_A8h != 0)
            //{ }//no hit
            //if (Unknown_B0h != 0)
            //{ }//no hit
            //if (Unknown_B8h != 0)
            //{ }//no hit
            //if (Unknown_C0h != 1)
            //{ }//no hit
            //if (Unknown_C8h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteArr(Unknown_10h);
            writer.WritePtr(Controller);
            writer.WritePtr(Bounds);
            writer.WriteArr(BoneIds);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteMatrix4x4(Transform);
            writer.WriteArr(Unknown_90h);
            writer.WriteUInt64(Unknown_A0h);
            writer.WriteUInt64(Unknown_A8h);
            writer.WriteUInt64(Unknown_B0h);
            writer.WriteUInt64(Unknown_B8h);
            writer.WriteUInt64(Unknown_C0h);
            writer.WriteUInt64(Unknown_C8h);
        }
        public void Read(MetaNodeReader reader)
        {
            NameHash = new(reader.ReadString("Name"));
            Transform = reader.ReadMatrix4x4("Transform");
            Unknown_10h = new(reader.ReadVector4Array("Unknown10"));
            BoneIds = new(reader.ReadUInt32Array("BoneIds"));
            Unknown_90h = new(reader.ReadUInt32Array("Unknown90"));
            Controller = new(reader.ReadNode<Rsc7CharacterClothController>("Controller"));
            Bounds = new(reader.ReadNode<Rsc7Bounds>("Bounds", Rsc7Bounds.Create));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", NameHash.ToString());
            writer.WriteMatrix4x4("Transform", Transform);
            writer.WriteVector4Array("Unknown10", Unknown_10h.Items);
            writer.WriteUInt32Array("BoneIds", BoneIds.Items);
            writer.WriteUInt32Array("Unknown90", Unknown_90h.Items);
            writer.WriteNode("Controller", Controller.Item);
            writer.WriteNode("Bounds", Bounds.Item);
        }
    }

    [TC(typeof(EXP))] public class Rsc7CharacterClothController : Rsc7ClothController
    {
        public override ulong BlockLength => 0xF0;
        public Rsc7Arr<ushort> Indices { get; set; }
        public Rsc7Arr<Vector4> Vertices { get; set; }
        public float Unknown_A0h { get; set; } = 0.04f;
        public uint Unknown_A4h; //0
        public ulong Unknown_A8h; //0
        public Rsc7Arr<uint> Unknown_B0h { get; set; }// related to BridgeSimGfx.Unknown_E0h? same count as boneids...  anchor verts..?
        public Rsc7Arr<Rsc7CharClothBoneWeightsInds> BoneWeightsInds { get; set; }//bone weights / indices
        public ulong Unknown_D0h; //0
        public uint Unknown_D8h; //0
        public float Unknown_DCh { get; set; } = 1.0f;
        public Rsc7Arr<uint> BoneIds { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Indices = reader.ReadArr<ushort>();
            Vertices = reader.ReadArr<Vector4>();
            Unknown_A0h = reader.ReadSingle();
            Unknown_A4h = reader.ReadUInt32();
            Unknown_A8h = reader.ReadUInt64();
            Unknown_B0h = reader.ReadArr<uint>();
            BoneWeightsInds = reader.ReadArr<Rsc7CharClothBoneWeightsInds>();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt32();
            Unknown_DCh = reader.ReadSingle();
            BoneIds = reader.ReadArr<uint>();

            //if (Unknown_B0h.Items?.Length != BoneIds.Items?.Length)
            //{ }//no hit
            //if (BoneWeightsInds.Items?.Length != Vertices.Items?.Length)
            //{ }//2 hits here, where BoneWeightsInds only 1 less than vertex count
            //if (Unknown_A0h != 0.04f)
            //{ }//no hit
            //if (Unknown_A4h != 0)
            //{ }//no hit
            //if (Unknown_A8h != 0)
            //{ }//no hit
            //if (Unknown_D0h != 0)
            //{ }//no hit
            //if (Unknown_D8h != 0)
            //{ }//no hit
            //if (Unknown_DCh != 1.0f)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteArr(Indices);
            writer.WriteArr(Vertices);
            writer.WriteSingle(Unknown_A0h);
            writer.WriteUInt32(Unknown_A4h);
            writer.WriteUInt64(Unknown_A8h);
            writer.WriteArr(Unknown_B0h);
            writer.WriteArr(BoneWeightsInds);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt32(Unknown_D8h);
            writer.WriteSingle(Unknown_DCh);
            writer.WriteArr(BoneIds);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_A0h = reader.ReadSingle("UnknownA0");
            Unknown_DCh = reader.ReadSingle("UnknownDC");
            Vertices = new(reader.ReadVector4Array("Vertices"));
            Indices = new(reader.ReadUInt16Array("Indices"));
            Unknown_B0h = new(reader.ReadUInt32Array("UnknownB0"));
            BoneIds = new(reader.ReadUInt32Array("BoneIDs"));
            BoneWeightsInds = new(reader.ReadStructArray<Rsc7CharClothBoneWeightsInds>("BoneWeightsIndices"));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle("UnknownA0", Unknown_A0h);
            writer.WriteSingle("UnknownDC", Unknown_DCh);
            writer.WriteVector4Array("Vertices", Vertices.Items);
            writer.WriteUInt16Array("Indices", Indices.Items);
            writer.WriteUInt32Array("UnknownB0", Unknown_B0h.Items);
            writer.WriteUInt32Array("BoneIDs", BoneIds.Items);
            writer.WriteStructArray("BoneWeightsIndices", BoneWeightsInds.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc7MorphController : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong VFT { get; set; }
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public Rsc7Ptr<Rsc7MorphControllerUnk> Unknown_18h { get; set; }
        public Rsc7Ptr<Rsc7MorphControllerUnk> Unknown_20h { get; set; }
        public Rsc7Ptr<Rsc7MorphControllerUnk> Unknown_28h { get; set; }
        public ulong Unknown_30h; //0
        public ulong Unknown_38h; //0

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadPtr<Rsc7MorphControllerUnk>();
            Unknown_20h = reader.ReadPtr<Rsc7MorphControllerUnk>();
            Unknown_28h = reader.ReadPtr<Rsc7MorphControllerUnk>();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();

            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_10h != 0)
            //{ }//no hit
            //if (Unknown_30h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WritePtr(Unknown_18h);
            writer.WritePtr(Unknown_20h);
            writer.WritePtr(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_18h = new(reader.ReadNode<Rsc7MorphControllerUnk>("Unknown18"));
            Unknown_20h = new(reader.ReadNode<Rsc7MorphControllerUnk>("Unknown20"));
            Unknown_28h = new(reader.ReadNode<Rsc7MorphControllerUnk>("Unknown28"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNode("Unknown18", Unknown_18h.Item);
            writer.WriteNode("Unknown20", Unknown_20h.Item);
            writer.WriteNode("Unknown28", Unknown_28h.Item);
        }
    }

    [TC(typeof(EXP))] public struct Rsc7CharClothBoneWeightsInds
    {
        public Vector4 Weights;
        public uint Index0;
        public uint Index1;
        public uint Index2;
        public uint Index3;

        public override string ToString()
        {
            return Weights.ToString() + "   :   " + Index0.ToString() + ", " + Index1.ToString() + ", " + Index2.ToString() + ", " + Index3.ToString();
        }
    }

    [TC(typeof(EXP))] public struct Rsc7VerletClothConstraint
    {
        public ushort Unknown0;
        public ushort Unknown2;
        public float Unknown4;
        public float Unknown8;
        public float UnknownC;

        public override string ToString()
        {
            return Unknown0.ToString() + ", " + Unknown2.ToString() + ", " + Unknown4.ToString() + ", " + Unknown8.ToString() + ", " + UnknownC.ToString();
        }

    }

    [TC(typeof(EXP))] public class Rsc7VerletClothUnk : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x10;
        public ulong Unknown_0h; //0
        public ulong Unknown_8h; //0

        public override void Read(Rsc7DataReader reader)
        {
            Unknown_0h = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();

            //if (Unknown_0h != 0)
            //{ }//no hit
            //if (Unknown_8h != 0)
            //{ }//no hit
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(Unknown_0h);
            writer.WriteUInt64(Unknown_8h);
        }
        public void Read(MetaNodeReader reader)
        { }
        public void Write(MetaNodeWriter writer)
        { }

        public override string ToString()
        {
            return Unknown_0h.ToString() + ", " + Unknown_8h.ToString();
        }
    }

    [TC(typeof(EXP))] public class Rsc7MorphControllerUnk : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x190;
        public ulong Unknown_0h; //0
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public ulong Unknown_18h; //0
        public ulong Unknown_20h; //0
        public ulong Unknown_28h; //0
        public ulong Unknown_30h; //0
        public ulong Unknown_38h; //0
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public Rsc7Arr<Vector4> Unknown_50h { get; set; }
        public Rsc7Arr<ushort> Unknown_60h { get; set; }
        public Rsc7Arr<ushort> Unknown_70h { get; set; }
        public Rsc7Arr<ushort> Unknown_80h { get; set; }
        public Rsc7Arr<ushort> Unknown_90h { get; set; }
        public Rsc7Arr<Vector4> Unknown_A0h { get; set; }
        public Rsc7Arr<ushort> Unknown_B0h { get; set; }
        public Rsc7Arr<ushort> Unknown_C0h { get; set; }
        public Rsc7Arr<ushort> Unknown_D0h { get; set; }
        public Rsc7Arr<ushort> Unknown_E0h { get; set; }
        public ulong Unknown_F0h; //0
        public ulong Unknown_F8h; //0
        public ulong Unknown_100h; //0
        public ulong Unknown_108h; //0
        public ulong Unknown_110h; //0
        public ulong Unknown_118h; //0
        public ulong Unknown_120h; //0
        public ulong Unknown_128h; //0
        public ulong Unknown_130h; //0
        public ulong Unknown_138h; //0
        public ulong Unknown_140h; //0
        public ulong Unknown_148h; //0
        public Rsc7Arr<ushort> Unknown_150h { get; set; }
        public Rsc7Arr<ushort> Unknown_160h { get; set; }
        public ulong Unknown_170h; //0
        public ulong Unknown_178h; //0
        public uint Unknown_180h { get; set; }
        public uint Unknown_184h; //0
        public ulong Unknown_188h; //0

        public override void Read(Rsc7DataReader reader)
        {
            Unknown_0h = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadArr<Vector4>();
            Unknown_60h = reader.ReadArr<ushort>();
            Unknown_70h = reader.ReadArr<ushort>();
            Unknown_80h = reader.ReadArr<ushort>();
            Unknown_90h = reader.ReadArr<ushort>();
            Unknown_A0h = reader.ReadArr<Vector4>();
            Unknown_B0h = reader.ReadArr<ushort>();
            Unknown_C0h = reader.ReadArr<ushort>();
            Unknown_D0h = reader.ReadArr<ushort>();
            Unknown_E0h = reader.ReadArr<ushort>();
            Unknown_F0h = reader.ReadUInt64();
            Unknown_F8h = reader.ReadUInt64();
            Unknown_100h = reader.ReadUInt64();
            Unknown_108h = reader.ReadUInt64();
            Unknown_110h = reader.ReadUInt64();
            Unknown_118h = reader.ReadUInt64();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            Unknown_130h = reader.ReadUInt64();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadUInt64();
            Unknown_148h = reader.ReadUInt64();
            Unknown_150h = reader.ReadArr<ushort>();
            Unknown_160h = reader.ReadArr<ushort>();
            Unknown_170h = reader.ReadUInt64();
            Unknown_178h = reader.ReadUInt64();
            Unknown_180h = reader.ReadUInt32();
            Unknown_184h = reader.ReadUInt32();
            Unknown_188h = reader.ReadUInt64();

            //if (Unknown_0h != 0)
            //{ }//no hit
            //if (Unknown_8h != 0)
            //{ }//no hit
            //if (Unknown_10h != 0)
            //{ }//no hit
            //if (Unknown_18h != 0)
            //{ }//no hit
            //if (Unknown_20h != 0)
            //{ }//no hit
            //if (Unknown_28h != 0)
            //{ }//no hit
            //if (Unknown_30h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
            //if (Unknown_40h != 0)
            //{ }//no hit
            //if (Unknown_48h != 0)
            //{ }//no hit
            //if (Unknown_F0h != 0)
            //{ }//no hit
            //if (Unknown_F8h != 0)
            //{ }//no hit
            //if (Unknown_100h != 0)
            //{ }//no hit
            //if (Unknown_108h != 0)
            //{ }//no hit
            //if (Unknown_110h != 0)
            //{ }//no hit
            //if (Unknown_118h != 0)
            //{ }//no hit
            //if (Unknown_120h != 0)
            //{ }//no hit
            //if (Unknown_128h != 0)
            //{ }//no hit
            //if (Unknown_130h != 0)
            //{ }//no hit
            //if (Unknown_138h != 0)
            //{ }//no hit
            //if (Unknown_140h != 0)
            //{ }//no hit
            //if (Unknown_148h != 0)
            //{ }//no hit
            //if (Unknown_170h != 0)
            //{ }//no hit
            //if (Unknown_178h != 0)
            //{ }//no hit
            //if (Unknown_184h != 0)
            //{ }//no hit
            //if (Unknown_188h != 0)
            //{ }//no hit
            //switch (Unknown_180h)
            //{
            //    case 90:
            //    case 108:
            //    case 140:
            //    case 150:
            //    case 218:
            //    case 236:
            //    case 323:
            //    case 368:
            //    case 384:
            //    case 420:
            //    case 434:
            //    case 440:
            //    case 512:
            //    case 640:
            //    case 768:
            //    case 896:
            //    case 960:
            //    case 1152:
            //        break;
            //    default:
            //        break;//+more...
            //}
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(Unknown_0h);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteArr(Unknown_50h);
            writer.WriteArr(Unknown_60h);
            writer.WriteArr(Unknown_70h);
            writer.WriteArr(Unknown_80h);
            writer.WriteArr(Unknown_90h);
            writer.WriteArr(Unknown_A0h);
            writer.WriteArr(Unknown_B0h);
            writer.WriteArr(Unknown_C0h);
            writer.WriteArr(Unknown_D0h);
            writer.WriteArr(Unknown_E0h);
            writer.WriteUInt64(Unknown_F0h);
            writer.WriteUInt64(Unknown_F8h);
            writer.WriteUInt64(Unknown_100h);
            writer.WriteUInt64(Unknown_108h);
            writer.WriteUInt64(Unknown_110h);
            writer.WriteUInt64(Unknown_118h);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteUInt64(Unknown_128h);
            writer.WriteUInt64(Unknown_130h);
            writer.WriteUInt64(Unknown_138h);
            writer.WriteUInt64(Unknown_140h);
            writer.WriteUInt64(Unknown_148h);
            writer.WriteArr(Unknown_150h);
            writer.WriteArr(Unknown_160h);
            writer.WriteUInt64(Unknown_170h);
            writer.WriteUInt64(Unknown_178h);
            writer.WriteUInt32(Unknown_180h);
            writer.WriteUInt32(Unknown_184h);
            writer.WriteUInt64(Unknown_188h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_180h = reader.ReadUInt32("Unknown180");
            Unknown_50h = new(reader.ReadVector4Array("Unknown50"));
            Unknown_60h = new(reader.ReadUInt16Array("Unknown60"));
            Unknown_70h = new(reader.ReadUInt16Array("Unknown70"));
            Unknown_80h = new(reader.ReadUInt16Array("Unknown80"));
            Unknown_90h = new(reader.ReadUInt16Array("Unknown90"));
            Unknown_A0h = new(reader.ReadVector4Array("UnknownA0"));
            Unknown_B0h = new(reader.ReadUInt16Array("UnknownB0"));
            Unknown_C0h = new(reader.ReadUInt16Array("UnknownC0"));
            Unknown_D0h = new(reader.ReadUInt16Array("UnknownD0"));
            Unknown_E0h = new(reader.ReadUInt16Array("UnknownE0"));
            Unknown_150h = new(reader.ReadUInt16Array("Unknown150"));
            Unknown_160h = new(reader.ReadUInt16Array("Unknown160"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("Unknown180", Unknown_180h);
            writer.WriteVector4Array("Unknown50", Unknown_50h.Items);
            writer.WriteUInt16Array("Unknown60", Unknown_60h.Items);
            writer.WriteUInt16Array("Unknown70", Unknown_70h.Items);
            writer.WriteUInt16Array("Unknown80", Unknown_80h.Items);
            writer.WriteUInt16Array("Unknown90", Unknown_90h.Items);
            writer.WriteVector4Array("UnknownA0", Unknown_A0h.Items);
            writer.WriteUInt16Array("UnknownB0", Unknown_B0h.Items);
            writer.WriteUInt16Array("UnknownC0", Unknown_C0h.Items);
            writer.WriteUInt16Array("UnknownD0", Unknown_D0h.Items);
            writer.WriteUInt16Array("UnknownE0", Unknown_E0h.Items);
            writer.WriteUInt16Array("Unknown150", Unknown_150h.Items);
            writer.WriteUInt16Array("Unknown160", Unknown_160h.Items);
        }
    }



    public class Rsc7ClothInstance
    {
        //helper class for updating ClothVertices for rendering

        public Rsc7Skeleton Skeleton { get; set; }
        public Rsc7CharacterCloth CharCloth { get; set; }
        public Rsc7EnvironmentCloth EnvCloth { get; set; }
        public Rsc7ClothController Controller { get; set; }

        public Rsc7Bone[] Bones { get; set; }
        public Matrix4x4 Transform { get; set; } = Matrix4x4.Identity;
        public Vector4[] Vertices { get; set; }
        double CurrentTime = 0.0;

        public void Init(Rsc7CharacterCloth c, Rsc7Skeleton s)
        {
            CharCloth = c;
            Skeleton = s;
            Init(c?.Controller.Item);

            var cc = c.Controller.Item;
            var verts = cc?.Vertices.Items;
            if (verts != null)
            {
                if (verts.Length >= Vertices?.Length)
                {
                    for (int i = 0; i < Vertices.Length; i++)
                    {
                        Vertices[i] = verts[i];
                    }
                }
                else
                { }
            }

            var t = c.Transform;
            t.M44 = 1.0f;
            Transform = t;


            var boneIds = cc.BoneIds.Items;
            if ((boneIds != null) && (Skeleton != null))
            {
                Bones = new Rsc7Bone[boneIds.Length];
                for (int i = 0; i < Bones.Length; i++)
                {
                    var boneid = (ushort)boneIds[i];
                    Skeleton.BonesMap.TryGetValue(boneid, out var bone);
                    Bones[i] = bone;
                }
            }



        }
        public void Init(Rsc7EnvironmentCloth c, Rsc7Skeleton s)
        {
            EnvCloth = c;
            Skeleton = s;
            Init(c?.Controller.Item);
        }
        private void Init(Rsc7ClothController cc)
        {
            Controller = cc;

            var bg = cc?.BridgeSimGfx.Item;
            var vc = bg?.VertexCount ?? 0;
            if (vc > 0)
            {
                Vertices = new Vector4[vc];

            }


        }




        public void Update(double t)
        {
            if (Vertices == null) return;
            if (CurrentTime == t) return;

            var elapsed = (float)(t - CurrentTime);

            var charCont = CharCloth?.Controller.Item;
            if (charCont != null)
            {
                Update(charCont, elapsed);
            }

            CurrentTime = t;
        }

        private void Update(Rsc7CharacterClothController charCont, float elapsed)
        {
            if (Bones == null)
            { return; }

            var cv = charCont?.Vertices.Items;
            if (Vertices.Length > cv?.Length)
            { return; }

            var bounds = CharCloth.Bounds.Item as Rsc7BoundComposite;
            var capsules = bounds?.Bounds.Items;
            var capsuleBoneIds = CharCloth.BoneIds.Items;
            if (capsules?.Length != capsuleBoneIds?.Length)
            { }

            var bsg = charCont.BridgeSimGfx.Item;
            var vc1 = charCont.VerletCloth1.Item;
            var unk00 = charCont.Unknown_B0h.Items;//anchor verts/constraints..? related to bsg.Unknown_E0h? same count as boneids
            var winds = charCont.BoneWeightsInds.Items;//bone weights/indices   - numverts
            var cons1 = vc1?.Constraints2.Items;//constraints? less than numverts
            var cons2 = vc1?.Constraints.Items;//constraints? more than numverts
            var unk0 = bsg?.Unknown_20h.Items;// 0-1 weights values for something?
            var unk1 = bsg?.Unknown_60h.Items;// cloth thickness?
            var unk2 = bsg?.Unknown_A0h.Items;//numverts zeroes?
            var unk3 = bsg?.Unknown_E0h.Items;//mapping? connections?
            var unk4 = bsg?.Unknown_128h.Items;//(boneids+1?) zeroes? has numverts capacity?

            for (int v = 0; v < Vertices.Length; v++)
            {
                //transform the vertices using the bone weights/indices. this should provide positions for anchored verts
                var ov = cv[v].XYZ();
                var wind = (v < winds?.Length) ? winds[v] : new Rsc7CharClothBoneWeightsInds();
                var b0 = (wind.Index0 < Bones.Length) ? Bones[wind.Index0] : null;
                var b1 = (wind.Index1 < Bones.Length) ? Bones[wind.Index1] : null;
                var b2 = (wind.Index2 < Bones.Length) ? Bones[wind.Index2] : null;
                var b3 = (wind.Index3 < Bones.Length) ? Bones[wind.Index3] : null;
                var w0 = wind.Weights.X;
                var w1 = wind.Weights.Y;
                var w2 = wind.Weights.Z;
                var w3 = wind.Weights.W;
                var v0 = ((w0 > 0) ? b0 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v1 = ((w1 > 0) ? b1 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v2 = ((w2 > 0) ? b2 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v3 = ((w3 > 0) ? b3 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var nv = v0 * w0 + v1 * w1 + v2 * w2 + v3 * w3;
                Vertices[v] = new Vector4(nv, 0);
            }


        }
    }

}
