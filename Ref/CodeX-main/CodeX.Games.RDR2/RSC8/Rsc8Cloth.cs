using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using System.Numerics;
using CodeX.Core.Numerics;

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8ClothDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 0x40;
        public ulong Unknown_10h; //0
        public ulong Unknown_18h = 1;
        public Rsc8Arr<JenkHash> Hashes { get; set; }
        public Rsc8PtrArr<Rsc8CharacterCloth> Clothes { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Clothes = reader.ReadPtrArr<Rsc8CharacterCloth>();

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
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Clothes);
        }
        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc8CharacterCloth>("Clothes"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            writer.WriteNodeArray("Clothes", Clothes.Items);
        }

        public void Build(IEnumerable<Rsc8CharacterCloth> clothes)
        {
            var list = new List<Tuple<JenkHash, Rsc8CharacterCloth>>();
            foreach (var cloth in clothes)
            {
                list.Add(new Tuple<JenkHash, Rsc8CharacterCloth>(cloth.NameHash, cloth));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var clotharr = new Rsc8CharacterCloth[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                clotharr[i] = item.Item2;
            }

            Hashes = new Rsc8Arr<JenkHash>(hasharr);
            Clothes = new Rsc8PtrArr<Rsc8CharacterCloth>(clotharr);
        }
    }


    [TC(typeof(EXP))] public class Rsc8CharacterCloth : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0xD0;
        public ulong VFT;//0
        public ulong Unknown_8h; //0
        public Rsc8Arr<Vector4> Unknown_10h { get; set; }
        public Rsc8Ptr<Rsc8CharacterClothController> Controller { get; set; }
        public Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8Arr<uint> BoneIds { get; set; } //maps to items in Bound.Children
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public Matrix4x4 Transform { get; set; }
        public Rsc8Arr<uint> Unknown_90h { get; set; }
        public ulong Unknown_A0h; //0
        public ulong Unknown_A8h; //0
        public ulong Unknown_B0h; //0
        public ulong Unknown_B8h; //0
        public ulong Unknown_C0h; //0
        public ulong Unknown_C8h; //0

        public JenkHash NameHash { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadArr<Vector4>();
            Controller = reader.ReadPtr<Rsc8CharacterClothController>();
            Bounds = reader.ReadPtr(Rsc8Bounds.Create);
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

            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_10h.Position != 0)
            { }//no hit
            if (Unknown_40h != 0)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Unknown_90h.Position != 0)
            { }//no hit
            if (Unknown_A0h != 0)
            { }//no hit
            if (Unknown_A8h != 0)
            { }//no hit
            if (Unknown_B0h != 0)
            { }//no hit
            if (Unknown_B8h != 0)
            { }//no hit
            if (Unknown_C0h != 0)
            { }//no hit
            if (Unknown_C8h != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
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
            Unknown_90h = new(reader.ReadUInt32Array("Unknown90"));
            Controller = new(reader.ReadNode<Rsc8CharacterClothController>("Controller"));
            Bounds = new(reader.ReadNode<Rsc8Bounds>("Bounds", Rsc8Bounds.Create));
            BoneIds = new(reader.ReadUInt32Array("BoneIds"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", NameHash.ToString());
            writer.WriteMatrix4x4("Transform", Transform);
            writer.WriteVector4Array("Unknown10", Unknown_10h.Items);
            writer.WriteUInt32Array("Unknown90", Unknown_90h.Items);
            writer.WriteNode("Controller", Controller.Item);
            writer.WriteNode("Bounds", Bounds.Item);
            writer.WriteUInt32Array("BoneIds", BoneIds.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8EnvironmentCloth : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x80;
        public ulong VFT;//0
        public ulong Unknown_8h; // 0x0000000000000000
        public Rsc8Ptr<Rsc8ClothInstanceTuning> InstanceTuning { get; set; }
        public Rsc8Ptr<Rsc8FragDrawable> Drawable { get; set; }
        public ulong Unknown_20h; // 0x0000000000000000
        public Rsc8Ptr<Rsc8ClothController> Controller { get; set; }
        public ulong Unknown_30h; // 0x0000000000000000
        public ulong Unknown_38h; // 0x0000000000000000
        public ulong Unknown_40h; // 0x0000000000000000
        public ulong Unknown_48h; // 0x0000000000000000
        public ulong Unknown_50h; // 0x0000000000000000
        public ulong Unknown_58h; // 0x0000000000000000
        public Rsc8Arr<uint> UnknownData { get; set; }//not used?
        public ulong Unknown_70h; // 0x0000000000000000
        public uint Unknown_78h { get; set; } // 0, 0x10, 0x2000, 0x2010
        public uint Unknown_7Ch;//0

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            InstanceTuning = reader.ReadPtr<Rsc8ClothInstanceTuning>();
            Drawable = reader.ReadPtr<Rsc8FragDrawable>();
            Unknown_20h = reader.ReadUInt64();
            Controller = reader.ReadPtr<Rsc8ClothController>();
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

            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_20h != 0)
            { }//no hit
            if (Unknown_30h != 0)
            { }//no hit
            if (Unknown_38h != 0)
            { }//no hit
            if (Unknown_40h != 0)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Unknown_50h != 0)
            { }//no hit
            if (Unknown_58h != 0)
            { }//no hit
            if (UnknownData.Items != null)
            { }//no hit
            if (Unknown_70h != 0)
            { }//no hit
            switch (Unknown_78h)
            {
                case 0x10:
                case 0x2010:
                case 0:
                case 0x2000:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_7Ch != 0)
            { }//no hit
            if (Drawable.Item?.Bounds.Item != null)
            { }//no hit?
        }
        public override void Write(Rsc8DataWriter writer)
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
            writer.WriteUInt32(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            InstanceTuning = new(reader.ReadNode<Rsc8ClothInstanceTuning>("InstanceTuning"));
            Drawable = new(reader.ReadNode<Rsc8FragDrawable>("Drawable"));
            Controller = new(reader.ReadNode<Rsc8ClothController>("Controller"));
            Unknown_78h = reader.ReadUInt32("Unknown78");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNode("InstanceTuning", InstanceTuning.Item);
            writer.WriteNode("Drawable", Drawable.Item);
            writer.WriteNode("Controller", Controller.Item);
            writer.WriteUInt32("Unknown78", Unknown_78h);
        }
    }



    [TC(typeof(EXP))] public class Rsc8ClothController : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0xA0;
        public ulong VFT;//0
        public ulong Unknown_8h; //0
        public Rsc8Ptr<Rsc8ClothBridgeSimGfx> BridgeSimGfx { get; set; }
        public Rsc8Ptr<Rsc8MorphController> MorphController { get; set; }
        public Rsc8Ptr<Rsc8VerletCloth> VerletCloth1 { get; set; }
        public Rsc8Ptr<Rsc8VerletCloth> VerletCloth2 { get; set; }
        public Rsc8Ptr<Rsc8VerletCloth> VerletCloth3 { get; set; }
        public ulong Unknown_38h; //0
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public uint Type { get; set; }
        public uint Unknown_54h; //0
        public byte[] NameBytes;//56 bytes
        public string Name { get; set; } //56 chars (reinterpreted from NameBytes)
        public string NameWithJunk => Encoding.ASCII.GetString(NameBytes);//all bytes string
        public ulong Unknown_90h;
        public uint Unknown_98h;//0
        public float Unknown_9Ch { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            BridgeSimGfx = reader.ReadPtr<Rsc8ClothBridgeSimGfx>();
            MorphController = reader.ReadPtr<Rsc8MorphController>();
            VerletCloth1 = reader.ReadPtr<Rsc8VerletCloth>();
            VerletCloth2 = reader.ReadPtr<Rsc8VerletCloth>();
            VerletCloth3 = reader.ReadPtr<Rsc8VerletCloth>();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Type = reader.ReadUInt32();
            Unknown_54h = reader.ReadUInt32();
            NameBytes = reader.ReadBytes(56);//sometimes seems other leftover stringy bits in here after null terminator - it's probably just padding/alignment with junk data in it
            Name = BufferUtil.ReadStringNullTerminated(NameBytes, 0, Encoding.ASCII);
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt32();
            Unknown_9Ch = reader.ReadSingle();

            if (Name.Length > 32)
            { }//no hit
            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_38h != 0)
            { }//no hit
            if (Unknown_40h != 0)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Type != 3)
            { }//no hit
            if (Unknown_54h != 0)
            { }//no hit
            if (Unknown_90h != 0)
            { }//no hit
            if (Unknown_98h != 0)
            { }//no hit
            if ((Unknown_9Ch != 0.04f) && (Unknown_9Ch != 0))
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            if (Name.Length > 32) Name = Name.Substring(0, 32);
            NameBytes = Encoding.ASCII.GetBytes(Name.PadRight(56, '\0'));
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
            writer.WriteBytes(NameBytes);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt32(Unknown_98h);
            writer.WriteSingle(Unknown_9Ch);
        }
        public virtual void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            Type = reader.ReadUInt32("Type");
            BridgeSimGfx = new(reader.ReadNode<Rsc8ClothBridgeSimGfx>("BridgeSimGfx"));
            MorphController = new(reader.ReadNode<Rsc8MorphController>("MorphController"));
            VerletCloth1 = new(reader.ReadNode<Rsc8VerletCloth>("VerletCloth1"));
            VerletCloth2 = new(reader.ReadNode<Rsc8VerletCloth>("VerletCloth2"));
            VerletCloth3 = new(reader.ReadNode<Rsc8VerletCloth>("VerletCloth3"));
            Unknown_9Ch = reader.ReadSingle("Unknown9C", 0.04f);
        }
        public virtual void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt32("Type", Type);
            writer.WriteNode("BridgeSimGfx", BridgeSimGfx.Item);
            writer.WriteNode("MorphController", MorphController.Item);
            writer.WriteNode("VerletCloth1", VerletCloth1.Item);
            writer.WriteNode("VerletCloth2", VerletCloth2.Item);
            writer.WriteNode("VerletCloth3", VerletCloth3.Item);
            writer.WriteSingle("Unknown9C", Unknown_9Ch);
        }
    }

    [TC(typeof(EXP))] public class Rsc8CharacterClothController : Rsc8ClothController
    {
        public override ulong BlockLength => 0x110;
        public Rsc8Arr32<ushort> Unknown_A0h { get; set; }
        public Rsc8Arr<Rsc8ClothControllerVertex> Vertices;
        public ulong Unknown_C0h;
        public ulong Unknown_C8h;
        public Rsc8Arr<uint> Unknown_D0h;
        public Rsc8Arr<Rsc8ClothBoneWeightsInds> BoneWeightsInds;
        public ulong Unknown_F0h;
        public uint Unknown_F8h;
        public float Unknown_FCh { get; set; }
        public Rsc8Arr<uint> BoneIds;

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_A0h = reader.ReadArr32<ushort>();
            Vertices = reader.ReadArr<Rsc8ClothControllerVertex>();
            Unknown_C0h = reader.ReadUInt64();
            Unknown_C8h = reader.ReadUInt64();
            Unknown_D0h = reader.ReadArr<uint>();
            BoneWeightsInds = reader.ReadArr<Rsc8ClothBoneWeightsInds>();
            Unknown_F0h = reader.ReadUInt64();
            Unknown_F8h = reader.ReadUInt32();
            Unknown_FCh = reader.ReadSingle();
            BoneIds = reader.ReadArr<uint>();

            if (Vertices.Items == null)
            { }//no hit
            if (Unknown_C0h != 4)//count? type?
            { }//no hit
            if (Unknown_C8h != 0)
            { }//no hit
            if (Unknown_D0h.Items == null)
            { }//no hit
            if (BoneWeightsInds.Items == null)
            { }//no hit
            if (Unknown_F0h != 0)
            { }//no hit
            if (Unknown_F8h != 0)
            { }//no hit
            if (Unknown_FCh != 1)
            { }//no hit

        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteArr32<ushort>(Unknown_A0h);
            writer.WriteArr<Rsc8ClothControllerVertex>(Vertices);
            writer.WriteUInt64(Unknown_C0h);
            writer.WriteUInt64(Unknown_C8h);
            writer.WriteArr<uint>(Unknown_D0h);
            writer.WriteArr<Rsc8ClothBoneWeightsInds>(BoneWeightsInds);
            writer.WriteUInt64(Unknown_F0h);
            writer.WriteUInt32(Unknown_F8h);
            writer.WriteSingle(Unknown_FCh);
            writer.WriteArr<uint>(BoneIds);
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_A0h = new(reader.ReadUInt16Array("UnknownA0"));
            Vertices = new(reader.ReadStructArray<Rsc8ClothControllerVertex>("Vertices"));
            Unknown_C0h = reader.ReadUInt64("UnknownC0", 4);
            Unknown_D0h = new(reader.ReadUInt32Array("UnknownD0"));
            BoneWeightsInds = new(reader.ReadStructArray<Rsc8ClothBoneWeightsInds>("BoneWeightsInds"));
            Unknown_FCh = reader.ReadSingle("UnknownFC", 1f);
            BoneIds = new(reader.ReadUInt32Array("BoneIds"));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt16Array("UnknownA0", Unknown_A0h.Items);
            writer.WriteStructArray("Vertices", Vertices.Items);
            writer.WriteUInt64("UnknownC0", Unknown_C0h);
            writer.WriteUInt32Array("UnknownD0", Unknown_D0h.Items);
            writer.WriteStructArray("BoneWeightsInds", BoneWeightsInds.Items);
            writer.WriteSingle("UnknownFC", Unknown_FCh);
            writer.WriteUInt32Array("BoneIds", BoneIds.Items);
        }
    }

    [TC(typeof(EXP))] public struct Rsc8ClothControllerVertex
    {
        public Vector3 Position;
        public ushort UnknownC;
        public ushort UnknownE;

        public override string ToString()
        {
            return $"{Position}, {UnknownC}, {UnknownE}";
        }
    }

    [TC(typeof(EXP))] public struct Rsc8ClothBoneWeightsInds
    {
        public float Weight0;
        public float Weight1;
        public float Weight2;
        public float Weight3;
        public float Weight4;
        public float Weight5;
        public float Weight6;
        public float Weight7;
        public uint Index0;
        public uint Index1;
        public uint Index2;
        public uint Index3;
        public uint Index4;
        public uint Index5;
        public uint Index6;
        public uint Index7;

        public override string ToString()
        {
            return $"{Weight0}, {Weight1}, {Weight2}, {Weight3}, {Weight4}, {Weight5}, {Weight6}, {Weight7} : {Index0}, {Index1}, {Index2}, {Index3}, {Index4}, {Index5}, {Index6}, {Index7}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8ClothBridgeSimGfx : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x240;
        public ulong VFT;//0
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public ulong Unknown_18h; //0
        public Rsc8Arr<float> Unknown_20h { get; set; }
        public Rsc8Arr<float> Unknown_30h { get; set; }
        public Rsc8Arr<float> Unknown_40h { get; set; }
        public ulong Unknown_50h; //0
        public ulong Unknown_58h; //0
        public Rsc8Arr<float> Unknown_60h { get; set; }
        public Rsc8Arr<float> Unknown_70h { get; set; }
        public Rsc8Arr<float> Unknown_80h { get; set; }
        public ulong Unknown_90h; //0
        public ulong Unknown_98h; //0
        public Rsc8Arr<float> Unknown_A0h { get; set; }
        public Rsc8Arr<float> Unknown_B0h { get; set; }
        public Rsc8Arr<float> Unknown_C0h { get; set; }
        public ulong Unknown_D0h; //0
        public ulong Unknown_D8h; //0
        public Rsc8Arr<float> Unknown_E0h { get; set; }
        public Rsc8Arr<float> Unknown_F0h { get; set; }
        public Rsc8Arr<float> Unknown_100h { get; set; }
        public ulong Unknown_110h; //0
        public ulong Unknown_118h; //0
        public Rsc8Arr<float> Unknown_120h { get; set; }
        public Rsc8Arr<float> Unknown_130h { get; set; }
        public Rsc8Arr<float> Unknown_140h { get; set; }
        public ulong Unknown_150h; //0
        public ulong Unknown_158h; //0
        public Rsc8Arr<ushort> Unknown_160h { get; set; }
        public Rsc8Arr<ushort> Unknown_170h { get; set; }
        public Rsc8Arr<ushort> Unknown_180h { get; set; }
        public ulong Unknown_190h; //0
        public ulong Unknown_198h; //0
        public Rsc8Arr<uint> Unknown_1A0h { get; set; }
        public Rsc8Arr<uint> Unknown_1B0h { get; set; }
        public Rsc8Arr<uint> Unknown_1C0h { get; set; }
        public ulong Unknown_1D0h; //0
        public ulong Unknown_1D8h; //0
        public Rsc8Arr<float> Unknown_1E0h { get; set; }
        public Rsc8Arr<float> Unknown_1F0h { get; set; }
        public Rsc8Arr<float> Unknown_200h { get; set; }
        public ulong Unknown_210h; //0
        public ulong Unknown_218h; //0
        public ulong Unknown_220h; //0
        public ulong Unknown_228h; //0
        public ulong Unknown_230h; //0
        public ulong Unknown_238h; //0

        private void TestUnknowns()
        {
            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_10h != 0)
            { }//no hit
            if (Unknown_18h != 0)
            { }//no hit
            if (Unknown_40h.Items != null)//CHECK TYPE
            { }
            if (Unknown_50h != 0)
            { }//no hit
            if (Unknown_58h != 0)
            { }//no hit
            if (Unknown_80h.Items != null)//CHECK TYPE
            { }
            if (Unknown_90h != 0)
            { }//no hit
            if (Unknown_98h != 0)
            { }//no hit
            if (Unknown_C0h.Items != null)
            { }
            if (Unknown_D0h != 0)
            { }//no hit
            if (Unknown_D8h != 0)
            { }//no hit
            if (Unknown_100h.Items != null)
            { }
            if (Unknown_110h != 0)
            { }//no hit
            if (Unknown_118h != 0)
            { }//no hit
            if (Unknown_140h.Items != null)//CHECK TYPE
            { }
            if (Unknown_150h != 0)
            { }//no hit
            if (Unknown_158h != 0)
            { }//no hit
            if (Unknown_180h.Items != null)
            { }
            if (Unknown_190h != 0)
            { }//no hit
            if (Unknown_198h != 0)
            { }//no hit
            if (Unknown_1B0h.Items != null)//CHECK TYPE
            { }
            if (Unknown_1C0h.Items != null)//CHECK TYPE
            { }
            if (Unknown_1D0h != 0)
            { }//no hit
            if (Unknown_1D8h != 0)
            { }//no hit
            if (Unknown_200h.Items != null)
            { }
            if (Unknown_210h != 0)
            { }//no hit
            if (Unknown_218h != 0)
            { }//no hit
            if (Unknown_220h != 0)
            { }//no hit
            if (Unknown_228h != 0)
            { }//no hit
            if (Unknown_230h != 0)
            { }//no hit
            if (Unknown_238h != 0)
            { }//no hit


        }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadArr<float>();
            Unknown_30h = reader.ReadArr<float>();
            Unknown_40h = reader.ReadArr<float>();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadArr<float>();
            Unknown_70h = reader.ReadArr<float>();
            Unknown_80h = reader.ReadArr<float>();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Unknown_A0h = reader.ReadArr<float>();
            Unknown_B0h = reader.ReadArr<float>();
            Unknown_C0h = reader.ReadArr<float>();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadArr<float>();
            Unknown_F0h = reader.ReadArr<float>();
            Unknown_100h = reader.ReadArr<float>();
            Unknown_110h = reader.ReadUInt64();
            Unknown_118h = reader.ReadUInt64();
            Unknown_120h = reader.ReadArr<float>();
            Unknown_130h = reader.ReadArr<float>();
            Unknown_140h = reader.ReadArr<float>();
            Unknown_150h = reader.ReadUInt64();
            Unknown_158h = reader.ReadUInt64();
            Unknown_160h = reader.ReadArr<ushort>();
            Unknown_170h = reader.ReadArr<ushort>();
            Unknown_180h = reader.ReadArr<ushort>();
            Unknown_190h = reader.ReadUInt64();
            Unknown_198h = reader.ReadUInt64();
            Unknown_1A0h = reader.ReadArr<uint>();
            Unknown_1B0h = reader.ReadArr<uint>();
            Unknown_1C0h = reader.ReadArr<uint>();
            Unknown_1D0h = reader.ReadUInt64();
            Unknown_1D8h = reader.ReadUInt64();
            Unknown_1E0h = reader.ReadArr<float>();
            Unknown_1F0h = reader.ReadArr<float>();
            Unknown_200h = reader.ReadArr<float>();
            Unknown_210h = reader.ReadUInt64();
            Unknown_218h = reader.ReadUInt64();
            Unknown_220h = reader.ReadUInt64();
            Unknown_228h = reader.ReadUInt64();
            Unknown_230h = reader.ReadUInt64();
            Unknown_238h = reader.ReadUInt64();

            TestUnknowns();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr<float>(Unknown_20h);
            writer.WriteArr<float>(Unknown_30h);
            writer.WriteArr<float>(Unknown_40h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteArr<float>(Unknown_60h);
            writer.WriteArr<float>(Unknown_70h);
            writer.WriteArr<float>(Unknown_80h);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt64(Unknown_98h);
            writer.WriteArr<float>(Unknown_A0h);
            writer.WriteArr<float>(Unknown_B0h);
            writer.WriteArr<float>(Unknown_C0h);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteArr<float>(Unknown_E0h);
            writer.WriteArr<float>(Unknown_F0h);
            writer.WriteArr<float>(Unknown_100h);
            writer.WriteUInt64(Unknown_110h);
            writer.WriteUInt64(Unknown_118h);
            writer.WriteArr<float>(Unknown_120h);
            writer.WriteArr<float>(Unknown_130h);
            writer.WriteArr<float>(Unknown_140h);
            writer.WriteUInt64(Unknown_150h);
            writer.WriteUInt64(Unknown_158h);
            writer.WriteArr<ushort>(Unknown_160h);
            writer.WriteArr<ushort>(Unknown_170h);
            writer.WriteArr<ushort>(Unknown_180h);
            writer.WriteUInt64(Unknown_190h);
            writer.WriteUInt64(Unknown_198h);
            writer.WriteArr<uint>(Unknown_1A0h);
            writer.WriteArr<uint>(Unknown_1B0h);
            writer.WriteArr<uint>(Unknown_1C0h);
            writer.WriteUInt64(Unknown_1D0h);
            writer.WriteUInt64(Unknown_1D8h);
            writer.WriteArr<float>(Unknown_1E0h);
            writer.WriteArr<float>(Unknown_1F0h);
            writer.WriteArr<float>(Unknown_200h);
            writer.WriteUInt64(Unknown_210h);
            writer.WriteUInt64(Unknown_218h);
            writer.WriteUInt64(Unknown_220h);
            writer.WriteUInt64(Unknown_228h);
            writer.WriteUInt64(Unknown_230h);
            writer.WriteUInt64(Unknown_238h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_20h = new(reader.ReadSingleArray("Unknown20"));
            Unknown_60h = new(reader.ReadSingleArray("Unknown60"));
            Unknown_A0h = new(reader.ReadSingleArray("UnknownA0"));
            Unknown_E0h = new(reader.ReadSingleArray("UnknownE0"));
            Unknown_120h = new(reader.ReadSingleArray("Unknown120"));
            Unknown_160h = new(reader.ReadUInt16Array("Unknown160"));
            Unknown_1A0h = new(reader.ReadUInt32Array("Unknown1A0"));
            Unknown_1E0h = new(reader.ReadSingleArray("Unknown1E0"));
            Unknown_30h = new(reader.ReadSingleArray("Unknown30"));
            Unknown_70h = new(reader.ReadSingleArray("Unknown70"));
            Unknown_B0h = new(reader.ReadSingleArray("UnknownB0"));
            Unknown_F0h = new(reader.ReadSingleArray("UnknownF0"));
            Unknown_130h = new(reader.ReadSingleArray("Unknown130"));
            Unknown_170h = new(reader.ReadUInt16Array("Unknown170"));
            Unknown_1B0h = new(reader.ReadUInt32Array("Unknown1B0"));
            Unknown_1F0h = new(reader.ReadSingleArray("Unknown1F0"));
            Unknown_40h = new(reader.ReadSingleArray("Unknown40"));
            Unknown_80h = new(reader.ReadSingleArray("Unknown80"));
            Unknown_C0h = new(reader.ReadSingleArray("UnknownC0"));
            Unknown_A0h = new(reader.ReadSingleArray("UnknownA0"));
            Unknown_140h = new(reader.ReadSingleArray("Unknown140"));
            Unknown_180h = new(reader.ReadUInt16Array("Unknown180"));
            Unknown_1C0h = new(reader.ReadUInt32Array("Unknown1C0"));
            Unknown_200h = new(reader.ReadSingleArray("Unknown200"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteSingleArray("Unknown20", Unknown_20h.Items);
            writer.WriteSingleArray("Unknown60", Unknown_60h.Items);
            writer.WriteSingleArray("UnknownA0", Unknown_A0h.Items);
            writer.WriteSingleArray("UnknownE0", Unknown_E0h.Items);
            writer.WriteSingleArray("Unknown120", Unknown_120h.Items);
            writer.WriteUInt16Array("Unknown160", Unknown_160h.Items);
            writer.WriteUInt32Array("Unknown1A0", Unknown_1A0h.Items);
            writer.WriteSingleArray("Unknown1E0", Unknown_1E0h.Items);
            writer.WriteSingleArray("Unknown30", Unknown_30h.Items);
            writer.WriteSingleArray("Unknown70", Unknown_70h.Items);
            writer.WriteSingleArray("UnknownB0", Unknown_B0h.Items);
            writer.WriteSingleArray("UnknownF0", Unknown_F0h.Items);
            writer.WriteSingleArray("Unknown130", Unknown_130h.Items);
            writer.WriteUInt16Array("Unknown170", Unknown_170h.Items);
            writer.WriteUInt32Array("Unknown1B0", Unknown_1B0h.Items);
            writer.WriteSingleArray("Unknown1F0", Unknown_1F0h.Items);
            writer.WriteSingleArray("Unknown40", Unknown_40h.Items);
            writer.WriteSingleArray("Unknown80", Unknown_80h.Items);
            writer.WriteSingleArray("UnknownC0", Unknown_C0h.Items);
            writer.WriteSingleArray("UnknownA0", Unknown_A0h.Items);
            writer.WriteSingleArray("Unknown140", Unknown_140h.Items);
            writer.WriteUInt16Array("Unknown180", Unknown_180h.Items);
            writer.WriteUInt32Array("Unknown1C0", Unknown_1C0h.Items);
            writer.WriteSingleArray("Unknown200", Unknown_200h.Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc8MorphController : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x240;
        public ulong VFT;//0
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public Rsc8Arr<Rsc8MorphControllerUnk1> Unknown_18h { get; set; }
        public Rsc8Arr<Rsc8MorphControllerUnk1> Unknown_28h { get; set; } //arr YFT ####
        public Rsc8Arr<Rsc8MorphControllerUnk1> Unknown_38h { get; set; } //arr YFT ########
        public ulong Unknown_48h; //0
        public ulong Unknown_50h; //0
        public Rsc8Arr<ushort> Unknown_58h { get; set; } //arr YFT
        public Rsc8Arr<ushort> Unknown_68h { get; set; } //arr YFT ####
        public Rsc8Arr<ushort> Unknown_78h { get; set; } //arr YFT ########
        public ulong Unknown_88h; //0
        public ulong Unknown_90h; //0
        public ulong Unknown_98h { get; set; } //count? YFT
        public ulong Unknown_A0h; //0
        public ulong Unknown_A8h; //0
        public ulong Unknown_B0h; //0
        public ulong Unknown_B8h; //0
        public Rsc8Arr<Rsc8MorphControllerUnk1> Unknown_C0h { get; set; } //arr YFT ############
        public ulong Unknown_D0h; //0
        public ulong Unknown_D8h; //0
        public ulong Unknown_E0h; //0
        public ulong Unknown_E8h; //0
        public Rsc8Arr<ushort> Unknown_F0h { get; set; } //arr YFT ####
        public Rsc8Arr<ushort> Unknown_100h { get; set; } //arr YFT ########
        public ulong Unknown_110h; //0
        public ulong Unknown_118h; //0
        public ulong Unknown_120h { get; set; }  //count? YFT
        public ulong Unknown_128h; //0
        public ulong Unknown_130h; //0
        public ulong Unknown_138h; //0
        public ulong Unknown_140h; //0
        public ulong Unknown_148h; //0
        public ulong Unknown_150h; //0
        public ulong Unknown_158h; //0
        public ulong Unknown_160h; //0
        public ulong Unknown_168h; //0
        public ulong Unknown_170h; //0
        public ulong Unknown_178h; //0
        public ulong Unknown_180h; //0
        public Rsc8Arr<ushort> Unknown_188h { get; set; } //arr YFT ############
        public ulong Unknown_198h; //0
        public ulong Unknown_1A0h; //0
        public ulong Unknown_1A8h { get; set; }  //count? YFT ########
        public ulong Unknown_1B0h; //0
        public ulong Unknown_1B8h; //0
        public ulong Unknown_1C0h; //0
        public ulong Unknown_1C8h; //0
        public ulong Unknown_1D0h; //0
        public ulong Unknown_1D8h; //0
        public ulong Unknown_1E0h; //0
        public ulong Unknown_1E8h; //0
        public ulong Unknown_1F0h; //0
        public ulong Unknown_1F8h; //0
        public ulong Unknown_200h; //0
        public ulong Unknown_208h; //0
        public ulong Unknown_210h; //0
        public ulong Unknown_218h; //0
        public ulong Unknown_220h; //0
        public ulong Unknown_228h; //0
        public ulong Unknown_230h; //0
        public ulong Unknown_238h; //0


        private void TestUnknowns()
        {
            if (Unknown_18h.Items != null)
            { }//some YLD hits
            if (Unknown_28h.Items != null)//arr YFT
            { }
            if (Unknown_38h.Items != null)//arr YFT
            { }
            if (Unknown_58h.Items != null)//arr YFT
            { }
            if (Unknown_68h.Items != null)//arr YFT
            { }
            if (Unknown_78h.Items != null)//arr YFT
            { }
            if (Unknown_C0h.Items != null)//arr YFT
            { }
            if (Unknown_F0h.Items != null)//arr YFT
            { }
            if (Unknown_100h.Items != null)//arr YFT
            { }
            if (Unknown_188h.Items != null)//arr YFT
            { }

            switch (Unknown_98h)
            {
                case 0:
                case 0x118:
                case 0x50:
                case 0x5aa:
                case 0x68:
                case 0x742:
                case 0x631:
                case 0x227:
                case 0x17e:
                    break;//etc.
                default:
                    break;
            }
            switch (Unknown_120h)
            {
                case 0:
                case 0x48:
                case 8:
                case 0x3c:
                    break;
                default:
                    break;//no hit
            }
            switch (Unknown_1A8h)
            {
                case 0:
                case 0x20:
                case 2:
                case 0x10:
                    break;
                default:
                    break;//no hit
            }

            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_10h != 0)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Unknown_50h != 0)
            { }//no hit
            if (Unknown_88h != 0)
            { }//no hit
            if (Unknown_90h != 0)
            { }//no hit
            if (Unknown_A0h != 0)
            { }//no hit
            if (Unknown_A8h != 0)
            { }//no hit
            if (Unknown_B0h != 0)
            { }//no hit
            if (Unknown_B8h != 0)
            { }//no hit
            if (Unknown_D0h != 0)
            { }//no hit
            if (Unknown_D8h != 0)
            { }//no hit
            if (Unknown_E0h != 0)
            { }//no hit
            if (Unknown_E8h != 0)
            { }//no hit
            if (Unknown_110h != 0)
            { }//no hit
            if (Unknown_118h != 0)
            { }//no hit
            if (Unknown_128h != 0)
            { }//no hit
            if (Unknown_130h != 0)
            { }//no hit
            if (Unknown_138h != 0)
            { }//no hit
            if (Unknown_140h != 0)
            { }//no hit
            if (Unknown_148h != 0)
            { }//no hit
            if (Unknown_150h != 0)
            { }//no hit
            if (Unknown_158h != 0)
            { }//no hit
            if (Unknown_160h != 0)
            { }//no hit
            if (Unknown_168h != 0)
            { }//no hit
            if (Unknown_170h != 0)
            { }//no hit
            if (Unknown_178h != 0)
            { }//no hit
            if (Unknown_180h != 0)
            { }//no hit
            if (Unknown_198h != 0)
            { }//no hit
            if (Unknown_1A0h != 0)
            { }//no hit
            if (Unknown_1B0h != 0)
            { }//no hit
            if (Unknown_1B8h != 0)
            { }//no hit
            if (Unknown_1C0h != 0)
            { }//no hit
            if (Unknown_1C8h != 0)
            { }//no hit
            if (Unknown_1D0h != 0)
            { }//no hit
            if (Unknown_1D8h != 0)
            { }//no hit
            if (Unknown_1E0h != 0)
            { }//no hit
            if (Unknown_1E8h != 0)
            { }//no hit
            if (Unknown_1F0h != 0)
            { }//no hit
            if (Unknown_1F8h != 0)
            { }//no hit
            if (Unknown_200h != 0)
            { }//no hit
            if (Unknown_208h != 0)
            { }//no hit
            if (Unknown_210h != 0)
            { }//no hit
            if (Unknown_218h != 0)
            { }//no hit
            if (Unknown_220h != 0)
            { }//no hit
            if (Unknown_228h != 0)
            { }//no hit
            if (Unknown_230h != 0)
            { }//no hit
            if (Unknown_238h != 0)
            { }//no hit


        }


        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadArr<Rsc8MorphControllerUnk1>();
            Unknown_28h = reader.ReadArr<Rsc8MorphControllerUnk1>();
            Unknown_38h = reader.ReadArr<Rsc8MorphControllerUnk1>();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadArr<ushort>();
            Unknown_68h = reader.ReadArr<ushort>();
            Unknown_78h = reader.ReadArr<ushort>();
            Unknown_88h = reader.ReadUInt64();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Unknown_A0h = reader.ReadUInt64();
            Unknown_A8h = reader.ReadUInt64();
            Unknown_B0h = reader.ReadUInt64();
            Unknown_B8h = reader.ReadUInt64();
            Unknown_C0h = reader.ReadArr<Rsc8MorphControllerUnk1>();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt64();
            Unknown_F0h = reader.ReadArr<ushort>();
            Unknown_100h = reader.ReadArr<ushort>();
            Unknown_110h = reader.ReadUInt64();
            Unknown_118h = reader.ReadUInt64();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            Unknown_130h = reader.ReadUInt64();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadUInt64();
            Unknown_148h = reader.ReadUInt64();
            Unknown_150h = reader.ReadUInt64();
            Unknown_158h = reader.ReadUInt64();
            Unknown_160h = reader.ReadUInt64();
            Unknown_168h = reader.ReadUInt64();
            Unknown_170h = reader.ReadUInt64();
            Unknown_178h = reader.ReadUInt64();
            Unknown_180h = reader.ReadUInt64();
            Unknown_188h = reader.ReadArr<ushort>();
            Unknown_198h = reader.ReadUInt64();
            Unknown_1A0h = reader.ReadUInt64();
            Unknown_1A8h = reader.ReadUInt64();
            Unknown_1B0h = reader.ReadUInt64();
            Unknown_1B8h = reader.ReadUInt64();
            Unknown_1C0h = reader.ReadUInt64();
            Unknown_1C8h = reader.ReadUInt64();
            Unknown_1D0h = reader.ReadUInt64();
            Unknown_1D8h = reader.ReadUInt64();
            Unknown_1E0h = reader.ReadUInt64();
            Unknown_1E8h = reader.ReadUInt64();
            Unknown_1F0h = reader.ReadUInt64();
            Unknown_1F8h = reader.ReadUInt64();
            Unknown_200h = reader.ReadUInt64();
            Unknown_208h = reader.ReadUInt64();
            Unknown_210h = reader.ReadUInt64();
            Unknown_218h = reader.ReadUInt64();
            Unknown_220h = reader.ReadUInt64();
            Unknown_228h = reader.ReadUInt64();
            Unknown_230h = reader.ReadUInt64();
            Unknown_238h = reader.ReadUInt64();


            TestUnknowns();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteArr<Rsc8MorphControllerUnk1>(Unknown_18h);
            writer.WriteArr<Rsc8MorphControllerUnk1>(Unknown_28h);
            writer.WriteArr<Rsc8MorphControllerUnk1>(Unknown_38h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteArr<ushort>(Unknown_58h);
            writer.WriteArr<ushort>(Unknown_68h);
            writer.WriteArr<ushort>(Unknown_78h);
            writer.WriteUInt64(Unknown_88h);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt64(Unknown_98h);
            writer.WriteUInt64(Unknown_A0h);
            writer.WriteUInt64(Unknown_A8h);
            writer.WriteUInt64(Unknown_B0h);
            writer.WriteUInt64(Unknown_B8h);
            writer.WriteArr<Rsc8MorphControllerUnk1>(Unknown_C0h);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteUInt64(Unknown_E0h);
            writer.WriteUInt64(Unknown_E8h);
            writer.WriteArr<ushort>(Unknown_F0h);
            writer.WriteArr<ushort>(Unknown_100h);
            writer.WriteUInt64(Unknown_110h);
            writer.WriteUInt64(Unknown_118h);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteUInt64(Unknown_128h);
            writer.WriteUInt64(Unknown_130h);
            writer.WriteUInt64(Unknown_138h);
            writer.WriteUInt64(Unknown_140h);
            writer.WriteUInt64(Unknown_148h);
            writer.WriteUInt64(Unknown_150h);
            writer.WriteUInt64(Unknown_158h);
            writer.WriteUInt64(Unknown_160h);
            writer.WriteUInt64(Unknown_168h);
            writer.WriteUInt64(Unknown_170h);
            writer.WriteUInt64(Unknown_178h);
            writer.WriteUInt64(Unknown_180h);
            writer.WriteArr<ushort>(Unknown_188h);
            writer.WriteUInt64(Unknown_198h);
            writer.WriteUInt64(Unknown_1A0h);
            writer.WriteUInt64(Unknown_1A8h);
            writer.WriteUInt64(Unknown_1B0h);
            writer.WriteUInt64(Unknown_1B8h);
            writer.WriteUInt64(Unknown_1C0h);
            writer.WriteUInt64(Unknown_1C8h);
            writer.WriteUInt64(Unknown_1D0h);
            writer.WriteUInt64(Unknown_1D8h);
            writer.WriteUInt64(Unknown_1E0h);
            writer.WriteUInt64(Unknown_1E8h);
            writer.WriteUInt64(Unknown_1F0h);
            writer.WriteUInt64(Unknown_1F8h);
            writer.WriteUInt64(Unknown_200h);
            writer.WriteUInt64(Unknown_208h);
            writer.WriteUInt64(Unknown_210h);
            writer.WriteUInt64(Unknown_218h);
            writer.WriteUInt64(Unknown_220h);
            writer.WriteUInt64(Unknown_228h);
            writer.WriteUInt64(Unknown_230h);
            writer.WriteUInt64(Unknown_238h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_18h = new(reader.ReadStructArray<Rsc8MorphControllerUnk1>("Unknown18"));
            Unknown_28h = new(reader.ReadStructArray<Rsc8MorphControllerUnk1>("Unknown28"));
            Unknown_38h = new(reader.ReadStructArray<Rsc8MorphControllerUnk1>("Unknown38"));
            Unknown_58h = new(reader.ReadUInt16Array("Unknown58"));
            Unknown_68h = new(reader.ReadUInt16Array("Unknown68"));
            Unknown_78h = new(reader.ReadUInt16Array("Unknown78"));
            Unknown_C0h = new(reader.ReadStructArray<Rsc8MorphControllerUnk1>("UnknownC0"));
            Unknown_F0h = new(reader.ReadUInt16Array("UnknownF0"));
            Unknown_100h = new(reader.ReadUInt16Array("Unknown100"));
            Unknown_188h = new(reader.ReadUInt16Array("Unknown188"));
            Unknown_98h = reader.ReadUInt64("Unknown98");
            Unknown_120h = reader.ReadUInt64("Unknown120");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("Unknown18", Unknown_18h.Items);
            writer.WriteStructArray("Unknown28", Unknown_28h.Items);
            writer.WriteStructArray("Unknown38", Unknown_38h.Items);
            writer.WriteUInt16Array("Unknown58", Unknown_58h.Items);
            writer.WriteUInt16Array("Unknown68", Unknown_68h.Items);
            writer.WriteUInt16Array("Unknown78", Unknown_78h.Items);
            writer.WriteStructArray("UnknownC0", Unknown_C0h.Items);
            writer.WriteUInt16Array("UnknownF0", Unknown_F0h.Items);
            writer.WriteUInt16Array("Unknown100", Unknown_100h.Items);
            writer.WriteUInt16Array("Unknown188", Unknown_188h.Items);
            writer.WriteUInt64("Unknown98", Unknown_98h);
            writer.WriteUInt64("Unknown120", Unknown_120h);
        }
    }

    [TC(typeof(EXP))] public struct Rsc8MorphControllerUnk1
    {
        public Vector4 Unknown0;
        public ushort Unknown1;
        public ushort Unknown2;
        public ushort Unknown3;
        public ushort Unknown4;
        public uint Unknown5;
        public uint Unknown6;
        public ushort Unknown7;
        public ushort Unknown8;
        public ushort Unknown9;
        public ushort Unknown10;
        public ushort Unknown11;
        public ushort Unknown12;
        public ushort Unknown13;
        public ushort Unknown14;

        public override string ToString()
        {
            return $"{Unknown0} : {Unknown1}, {Unknown2}, {Unknown3}, {Unknown4}, {Unknown5}, {Unknown6}, {Unknown7}, {Unknown8}, {Unknown9}, {Unknown10}, {Unknown11}, {Unknown12}, {Unknown13}, {Unknown14}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8VerletCloth : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x180;
        public ulong VFT;//0
        public ulong Unknown_8h; //0
        public ulong Unknown_10h; //0
        public ulong Unknown_18h; //Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }//? 0
        public ulong Unknown_20h; //0
        public ulong Unknown_28h; //0
        public ulong Unknown_30h; //0 //bbmin/max was here
        public ulong Unknown_38h; //0
        public ulong Unknown_40h; //0
        public ulong Unknown_48h; //0
        public ulong Unknown_50h; //0
        public ulong Unknown_58h; //0
        public Rsc8Arr<Rsc8ClothControllerVertex> Vertices2 { get; set; } //???
        public ulong Unknown_70h; //0
        public ulong Unknown_78h; //0
        public Rsc8Arr<Rsc8ClothControllerVertex> Vertices { get; set; } //??? maybe vertex positions  (in bind pose?)
        public ulong Unknown_90h; //0
        public ulong Unknown_98h; //0
        public ushort VertexCount;
        public ushort Unknown_A2h;//maybe flags? like GTAV Unknown_E8h
        public uint Unknown_A4h; //0
        public float Unknown_A8h { get; set; } = 9999; //9999, YFT: 60
        public float Unknown_ACh { get; set; } = 9999; //9999, YFT: 0
        public ulong Unknown_B0h; //0
        public ulong Unknown_B8h; //0
        public ulong Unknown_C0h; //0
        public ulong Unknown_C8h; //0
        public ulong Unknown_D0h; //0
        public ulong Unknown_D8h; //0
        public ulong Unknown_E0h; //0
        public ulong Unknown_E8h; //0
        public ulong Unknown_F0h; //0
        public ulong Unknown_F8h; //0
        public Rsc8Arr<Rsc8VerletClothConstraint> Constraints2 { get; set; }
        public Rsc8Arr<Rsc8VerletClothConstraint> Constraints { get; set; }
        public ulong Unknown_120h; //0
        public ulong Unknown_128h; //0
        public ulong Unknown_130h; //0 //public Rsc8Ptr<Rsc8EnvClothVerletBehavior> Behavior { get; set; }
        public ulong Unknown_138h; //0
        public ulong Unknown_140h; //0 //public Rsc8Ptr<Rsc8VerletClothUnk> Unknown_140h { get; set; }
        public ulong Unknown_148h; //0
        public ulong Unknown_150h; //0
        public ulong Unknown_158h; //0
        public Rsc8Arr32<ushort> Unknown_160h { get; set; }//indices..?
        public uint ConstraintCount { get; set; }
        public uint Unknown_174h { get; set; } // 0, 1
        public ulong Unknown_178h; //0

        private void TestUnknowns()
        {
            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_10h != 0)
            { }//no hit
            if (Unknown_18h != 0)
            { }//no hit
            if (Unknown_20h != 0)
            { }//no hit
            if (Unknown_28h != 0)
            { }//no hit
            if (Unknown_30h != 0)
            { }//no hit
            if (Unknown_38h != 0)
            { }//no hit
            if (Unknown_40h != 0)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Unknown_50h != 0)
            { }//no hit
            if (Unknown_58h != 0)
            { }//no hit
            if (Unknown_70h != 0)
            { }//no hit
            if (Unknown_78h != 0)
            { }//no hit
            if (Unknown_90h != 0)
            { }//no hit
            if (Unknown_98h != 0)
            { }//no hit
            if (VertexCount != Vertices.Count)
            { }//no hit
            switch (Unknown_A2h)//maybe flags? like GTAV Unknown_E8h
            {
                case 6:
                case 0x21:
                case 0xc4:
                case 0x3a:
                case 0xb4:
                case 0x1c:
                case 4:
                case 0x10:
                case 0xf:
                case 0x34:
                case 0xd:
                case 0x20:
                case 0x1a:
                case 0x13:
                case 0x11:
                case 0xa:
                case 0x2e:
                case 0x19:
                case 0xe:
                case 0x23:
                case 0x1d:
                case 0x14:
                case 8:
                    break;//+more...
                default:
                    break;
            }
            if (Unknown_A4h != 0)
            { }//no hit
            switch (Unknown_A8h)
            {
                case 9999:
                case 60:
                case 80:
                case 30:
                case 85:
                case 55:
                case 99:
                    break;//etc.
                default:
                    break;
            }
            switch (Unknown_ACh)
            {
                case 9999:
                case 0:
                case 72:
                case 75:
                case 48:
                case 86:
                case 21:
                    break;//etc.
                default:
                    break;
            }
            if (Unknown_B0h != 0)
            { }//no hit
            if (Unknown_B8h != 0)
            { }//no hit
            if (Unknown_C0h != 0)
            { }//no hit
            if (Unknown_C8h != 0)
            { }//no hit
            if (Unknown_D0h != 0)
            { }//no hit
            if (Unknown_D8h != 0)
            { }//no hit
            if (Unknown_E0h != 0)
            { }//no hit
            if (Unknown_E8h != 0)
            { }//no hit
            if (Unknown_F0h != 0)
            { }//no hit
            if (Unknown_F8h != 0)
            { }//no hit
            if (Unknown_120h != 0)
            { }//no hit
            if (Unknown_128h != 0)
            { }//no hit
            if (Unknown_130h != 0)
            { }//no hit
            if (Unknown_138h != 0)
            { }//no hit
            if (Unknown_140h != 0)
            { }//no hit
            if (Unknown_148h != 0)
            { }//no hit
            if (Unknown_150h != 0)
            { }//no hit
            if (Unknown_158h != 0)
            { }//no hit
            if (ConstraintCount != Constraints.Count)
            { }//no hit
            switch (Unknown_174h)
            {
                case 0:
                case 1:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_178h != 0)
            { }//no hit

        }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();//Bounds = reader.ReadPtr(Rsc8Bounds.Create);
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Vertices2 = reader.ReadArr<Rsc8ClothControllerVertex>();
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();
            Vertices = reader.ReadArr<Rsc8ClothControllerVertex>();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            VertexCount = reader.ReadUInt16();
            Unknown_A2h = reader.ReadUInt16();//????
            Unknown_A4h = reader.ReadUInt32();
            Unknown_A8h = reader.ReadSingle();//9999
            Unknown_ACh = reader.ReadSingle();//9999
            Unknown_B0h = reader.ReadUInt64();
            Unknown_B8h = reader.ReadUInt64();
            Unknown_C0h = reader.ReadUInt64();
            Unknown_C8h = reader.ReadUInt64();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt64();
            Unknown_F0h = reader.ReadUInt64();
            Unknown_F8h = reader.ReadUInt64();
            Constraints2 = reader.ReadArr<Rsc8VerletClothConstraint>();
            Constraints = reader.ReadArr<Rsc8VerletClothConstraint>();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            Unknown_130h = reader.ReadUInt64();//reader.ReadPtr<Rsc7EnvClothVerletBehavior>();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadUInt64();//reader.ReadPtr<Rsc7VerletClothUnk>();
            Unknown_148h = reader.ReadUInt64();
            Unknown_150h = reader.ReadUInt64();
            Unknown_158h = reader.ReadUInt64();
            Unknown_160h = reader.ReadArr32<ushort>();
            ConstraintCount = reader.ReadUInt32();
            Unknown_174h = reader.ReadUInt32();
            Unknown_178h = reader.ReadUInt64();

            //if (Bounds.Item != null)
            //{
            //    Bounds.Item.Owner = this;
            //}

            TestUnknowns();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);//writer.WritePtr(Bounds);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteArr<Rsc8ClothControllerVertex>(Vertices2);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
            writer.WriteArr<Rsc8ClothControllerVertex>(Vertices);
            writer.WriteUInt64(Unknown_90h);
            writer.WriteUInt64(Unknown_98h);
            writer.WriteUInt16(VertexCount);
            writer.WriteUInt16(Unknown_A2h);//????
            writer.WriteUInt32(Unknown_A4h);
            writer.WriteSingle(Unknown_A8h);//9999
            writer.WriteSingle(Unknown_ACh);//9999
            writer.WriteUInt64(Unknown_B0h);
            writer.WriteUInt64(Unknown_B8h);
            writer.WriteUInt64(Unknown_C0h);
            writer.WriteUInt64(Unknown_C8h);
            writer.WriteUInt64(Unknown_D0h);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteUInt64(Unknown_E0h);
            writer.WriteUInt64(Unknown_E8h);
            writer.WriteUInt64(Unknown_F0h);
            writer.WriteUInt64(Unknown_F8h);
            writer.WriteArr<Rsc8VerletClothConstraint>(Constraints2);
            writer.WriteArr<Rsc8VerletClothConstraint>(Constraints);
            writer.WriteUInt64(Unknown_120h);
            writer.WriteUInt64(Unknown_128h);
            writer.WriteUInt64(Unknown_130h);
            writer.WriteUInt64(Unknown_138h);
            writer.WriteUInt64(Unknown_140h);
            writer.WriteUInt64(Unknown_148h);
            writer.WriteUInt64(Unknown_150h);
            writer.WriteUInt64(Unknown_158h);
            writer.WriteArr32<ushort>(Unknown_160h);
            writer.WriteUInt32(ConstraintCount);
            writer.WriteUInt32(Unknown_174h);
            writer.WriteUInt64(Unknown_178h);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_A2h = reader.ReadUInt16("UnknownA2");
            Unknown_A8h = reader.ReadSingle("UnknownA8");
            Unknown_ACh = reader.ReadSingle("UnknownAC");
            Unknown_174h = reader.ReadUInt32("Unknown174");
            Unknown_160h = new(reader.ReadUInt16Array("Unknown160"));
            Vertices = new(reader.ReadStructArray<Rsc8ClothControllerVertex>("Vertices"));
            Vertices2 = new(reader.ReadStructArray<Rsc8ClothControllerVertex>("Vertices2"));
            Constraints = new(reader.ReadStructArray<Rsc8VerletClothConstraint>("Constraints"));
            Constraints2 = new(reader.ReadStructArray<Rsc8VerletClothConstraint>("Constraints2"));
            //Bounds = new(reader.ReadNode("Bounds", Rsc8Bounds.Create));

            VertexCount = (ushort)(Vertices.Items?.Length ?? 0);
            ConstraintCount = (ushort)(Constraints.Items?.Length ?? 0);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt16("UnknownA2", Unknown_A2h);
            writer.WriteSingle("UnknownA8", Unknown_A8h);
            writer.WriteSingle("UnknownAC", Unknown_ACh);
            writer.WriteUInt32("Unknown174", Unknown_174h);
            writer.WriteUInt16Array("Unknown160", Unknown_160h.Items);
            writer.WriteStructArray("Vertices", Vertices.Items);
            writer.WriteStructArray("Vertices2", Vertices2.Items);
            writer.WriteStructArray("Constraints", Constraints.Items);
            writer.WriteStructArray("Constraints2", Constraints2.Items);
            //writer.WriteNode("Bounds", Bounds.Item);
        }
    }

    [TC(typeof(EXP))] public struct Rsc8VerletClothConstraint
    {
        public ushort Unknown00;
        public ushort Unknown02;
        public float Unknown04;
        public float Unknown08;
        public float Unknown0C;
        public float Unknown10;
        public float Unknown14;
        public float Unknown18;
        public float Unknown1C;

        public override string ToString()
        {
            return $"{Unknown00}, {Unknown02}, {Unknown04}, {Unknown08}, {Unknown0C}, {Unknown10}, {Unknown14}, {Unknown18}, {Unknown1C}";
        }

    }

    [TC(typeof(EXP))] public class Rsc8ClothInstanceTuning : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x50;
        public ulong VFT;
        public ulong Unknown_8h; //0
        public float Unknown_10h { get; set; }
        public float Unknown_14h { get; set; } 
        public ulong Unknown_18h; //0
        public float Unknown_20h { get; set; }
        public float Unknown_24h { get; set; }
        public float Unknown_28h { get; set; }
        public float Unknown_2Ch { get; set; }
        public uint Unknown_30h { get; set; }
        public float Unknown_34h { get; set; }
        public float Unknown_38h { get; set; }
        public float Unknown_3Ch { get; set; }
        public float Unknown_40h { get; set; }
        public float Unknown_44h { get; set; }
        public float Unknown_48h { get; set; }
        public float Unknown_4Ch { get; set; }

        public override void Read(Rsc8DataReader reader)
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
            Unknown_30h = reader.ReadUInt32();
            Unknown_34h = reader.ReadSingle();
            Unknown_38h = reader.ReadSingle();
            Unknown_3Ch = reader.ReadSingle();
            Unknown_40h = reader.ReadSingle();
            Unknown_44h = reader.ReadSingle();
            Unknown_48h = reader.ReadSingle();
            Unknown_4Ch = reader.ReadSingle();

            if (VFT != 0)
            { }//no hit
            if (Unknown_8h != 0)
            { }//no hit
            if (Unknown_10h != 1)
            { }
            if (Unknown_14h != 1)
            { }
            if (Unknown_18h != 0)
            { }//no hit
            if (Unknown_20h != 0)
            { }//no hit
            if (Unknown_24h != 0)
            { }//no hit
            if (Unknown_28h != 0)
            { }//no hit
            if (Unknown_2Ch != 0)
            { }//no hit
            switch (Unknown_30h)
            {
                case 0:
                case 0x510:
                    break;
                default:
                    break;//no hit
            }
            if (Unknown_34h != -1)
            { }
            if (Unknown_38h != 0)
            { }//no hit
            if (Unknown_3Ch != 0.05f)
            { }//no hit
            if (Unknown_40h != 0)
            { }//no hit
            if (Unknown_44h != -1)
            { }//no hit
            if (Unknown_48h != 0)
            { }//no hit
            if (Unknown_4Ch != 0)
            { }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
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
            writer.WriteUInt32(Unknown_30h);
            writer.WriteSingle(Unknown_34h);
            writer.WriteSingle(Unknown_38h);
            writer.WriteSingle(Unknown_3Ch);
            writer.WriteSingle(Unknown_40h);
            writer.WriteSingle(Unknown_44h);
            writer.WriteSingle(Unknown_48h);
            writer.WriteSingle(Unknown_4Ch);
        }
        public void Read(MetaNodeReader reader)
        {
            Unknown_10h = reader.ReadSingle("Unknown10");
            Unknown_14h = reader.ReadSingle("Unknown14");
            Unknown_20h = reader.ReadSingle("Unknown20");
            Unknown_24h = reader.ReadSingle("Unknown24");
            Unknown_28h = reader.ReadSingle("Unknown28");
            Unknown_2Ch = reader.ReadSingle("Unknown2C");
            Unknown_30h = reader.ReadUInt32("Unknown30");
            Unknown_34h = reader.ReadSingle("Unknown34");
            Unknown_38h = reader.ReadSingle("Unknown38");
            Unknown_3Ch = reader.ReadSingle("Unknown3C");
            Unknown_40h = reader.ReadSingle("Unknown40");
            Unknown_44h = reader.ReadSingle("Unknown44");
            Unknown_48h = reader.ReadSingle("Unknown48");
            Unknown_4Ch = reader.ReadSingle("Unknown4C");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteSingle("Unknown10", Unknown_10h);
            writer.WriteSingle("Unknown14", Unknown_14h);
            writer.WriteSingle("Unknown20", Unknown_20h);
            writer.WriteSingle("Unknown24", Unknown_24h);
            writer.WriteSingle("Unknown28", Unknown_28h);
            writer.WriteSingle("Unknown2C", Unknown_2Ch);
            writer.WriteUInt32("Unknown30", Unknown_30h);
            writer.WriteSingle("Unknown34", Unknown_34h);
            writer.WriteSingle("Unknown38", Unknown_38h);
            writer.WriteSingle("Unknown3C", Unknown_3Ch);
            writer.WriteSingle("Unknown40", Unknown_40h);
            writer.WriteSingle("Unknown44", Unknown_44h);
            writer.WriteSingle("Unknown48", Unknown_48h);
            writer.WriteSingle("Unknown4C", Unknown_4Ch);
        }
    }



    public class Rsc8ClothInstance
    {
        //helper class for updating ClothVertices for rendering

        public Rsc8Skeleton Skeleton { get; set; }
        public Rsc8CharacterCloth CharCloth { get; set; }
        public Rsc8EnvironmentCloth EnvCloth { get; set; }
        public Rsc8ClothController Controller { get; set; }

        public Rsc8SkeletonBone[] Bones { get; set; }
        public Matrix4x4 Transform { get; set; } = Matrix4x4.Identity;
        public Vector4[] Vertices { get; set; }
        double CurrentTime = 0.0;

        public void Init(Rsc8CharacterCloth c, Rsc8Skeleton s)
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
                        Vertices[i] = new Vector4(verts[i].Position, 0);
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
                Bones = new Rsc8SkeletonBone[boneIds.Length];
                for (int i = 0; i < Bones.Length; i++)
                {
                    var boneid = (ushort)boneIds[i];
                    Skeleton.BonesMap.TryGetValue(boneid, out var bone);
                    Bones[i] = bone;
                    if (bone == null)
                    { }
                }
            }



        }
        public void Init(Rsc8EnvironmentCloth c, Rsc8Skeleton s)
        {
            EnvCloth = c;
            Skeleton = s;
            Init(c?.Controller.Item);
        }
        private void Init(Rsc8ClothController cc)
        {
            Controller = cc;

            var cloth = cc?.VerletCloth1.Item;
            var vc = cloth?.VertexCount ?? 0;
            //var bg = cc?.BridgeSimGfx.Item;
            //var vc = bg?.VertexCount ?? 0;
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

        private void Update(Rsc8CharacterClothController charCont, float elapsed)
        {
            if (Bones == null)
            { return; }

            var cv = charCont?.Vertices.Items;
            if (Vertices.Length > cv?.Length)
            { return; }

            var bounds = CharCloth.Bounds.Item as Rsc8BoundComposite;
            var capsules = bounds?.Bounds.Items;
            var capsuleBoneIds = CharCloth.BoneIds.Items;
            if (capsules?.Length != capsuleBoneIds?.Length)
            { }

            var winds = charCont.BoneWeightsInds.Items;//bone weights/indices   - numverts
            //var bsg = charCont.BridgeSimGfx.Item;
            //var vc1 = charCont.VerletCloth1.Item;

            for (int v = 0; v < Vertices.Length; v++)
            {
                //transform the vertices using the bone weights/indices. this should provide positions for anchored verts
                var ov = cv[v].Position;
                var wind = (v < winds?.Length) ? winds[v] : new Rsc8ClothBoneWeightsInds();
                var b0 = (wind.Index0 < Bones.Length) ? Bones[wind.Index0] : null;
                var b1 = (wind.Index1 < Bones.Length) ? Bones[wind.Index1] : null;
                var b2 = (wind.Index2 < Bones.Length) ? Bones[wind.Index2] : null;
                var b3 = (wind.Index3 < Bones.Length) ? Bones[wind.Index3] : null;
                var b4 = (wind.Index4 < Bones.Length) ? Bones[wind.Index4] : null;
                var b5 = (wind.Index5 < Bones.Length) ? Bones[wind.Index5] : null;
                var b6 = (wind.Index6 < Bones.Length) ? Bones[wind.Index6] : null;
                var b7 = (wind.Index7 < Bones.Length) ? Bones[wind.Index7] : null;
                var w0 = wind.Weight0;
                var w1 = wind.Weight1;
                var w2 = wind.Weight2;
                var w3 = wind.Weight3;
                var w4 = wind.Weight4;
                var w5 = wind.Weight5;
                var w6 = wind.Weight6;
                var w7 = wind.Weight7;
                var v0 = ((w0 > 0) ? b0 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v1 = ((w1 > 0) ? b1 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v2 = ((w2 > 0) ? b2 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v3 = ((w3 > 0) ? b3 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v4 = ((w4 > 0) ? b4 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v5 = ((w5 > 0) ? b5 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v6 = ((w6 > 0) ? b6 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var v7 = ((w7 > 0) ? b7 : null)?.SkinTransform.MultiplyW(ov) ?? ov;
                var nv = v0 * w0 + v1 * w1 + v2 * w2 + v3 * w3 + v4 * w4 + v5 * w5 + v6 * w6 + v7 * w7;
                Vertices[v] = new Vector4(nv, 0);
            }


        }
    }

}
