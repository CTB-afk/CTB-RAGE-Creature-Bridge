using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.RPF7;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{

    [TC(typeof(EXP))] public class Rsc7BoundsDictionary : Rsc7FileBase
    {
        public override ulong BlockLength => 64;

        public uint Unknown_10h { get; set; } // 0x00000001
        public uint Unknown_14h { get; set; } // 0x00000001
        public uint Unknown_18h { get; set; } // 0x00000001
        public uint Unknown_1Ch { get; set; } // 0x00000001
        public Rsc7Arr<JenkHash> Hashes;
        public Rsc7PtrArr<Rsc7Bounds> Bounds { get; set; }

        //TODO: is this even used by anything?

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Bounds = reader.ReadPtrArr(Rsc7Bounds.Create);
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Bounds);
        }
    }

    public enum Rsc7BoundsType : byte
    {
        None = 255, //not contained in files, but used as a placeholder in XML conversion
        Sphere = 0,
        Capsule = 1,
        Box = 3,
        Geometry = 4,
        GeometryBVH = 8,
        Composite = 10,
        Disc = 12,
        Cylinder = 13,
        Cloth = 15,
    }
    [TC(typeof(EXP))] public class Rsc7Bounds : Collider, Rsc7Block
    {
        public virtual ulong BlockLength => 112;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; }
        public Rsc7Ptr<Rsc7BlockMap> BlockMap { get; set; }
        public Rsc7BoundsType Type { get; set; }
        public byte Unknown_11h { get; set; } // 0x00000000
        public ushort Unknown_12h { get; set; } // 0x00000000
        public float SphereRadius { get; set; }
        public ulong Unknown_18h { get; set; } // 0x0000000000000000
        public Vector3 BoxMax { get; set; }
        public float Margin { get; set; }
        public Vector3 BoxMin { get; set; }
        public uint Unknown_3Ch { get; set; } = 1; //1, 2 (yft only)
        public Vector3 BoxCenter { get; set; }
        public Rsc7BoundsMaterialType Material { get; set; }
        public byte ProceduralId { get; set; }
        public byte RoomId_and_PedDensity { get; set; } //5bits for RoomID and then 3bits for PedDensity
        public byte UnkFlags { get; set; } //    (bit5 related to PolyFlags, should be a flag called "Has PolyFlags")[check this?]
        public Vector3 SphereCenter { get; set; }
        public byte PolyFlags { get; set; }
        public byte MaterialColorIndex { get; set; }
        public ushort Unknown_5Eh { get; set; } // 0x00000000
        public Vector3 Inertia { get; set; }
        public float Volume { get; set; }

        public byte RoomId
        {
            get
            {
                return (byte)(RoomId_and_PedDensity & 0x1F);
            }
            set
            {
                RoomId_and_PedDensity = (byte)((RoomId_and_PedDensity & 0xE0) + (value & 0x1F));
            }
        }
        public byte PedDensity
        {
            get
            {
                return (byte)(RoomId_and_PedDensity >> 5);
            }
            set
            {
                RoomId_and_PedDensity = (byte)((RoomId_and_PedDensity & 0x1F) + ((value & 0x7) << 5));
            }
        }

        public bool HasChanged { get; set; } = false;
        public Rsc7BoundComposite Parent { get; set; }
        public object OwnerYbn { get; set; }
        public object Owner { get; set; }
        public string OwnerName { get; set; }
        public bool OwnerIsFragment
        {
            get
            {
                return ((Owner is Rsc7FragPhysLOD) || (Owner is Rsc7FragPhysArchetype) || (Owner is Rsc7FragDrawable));
            }
        }
        public string GetName()
        {
            string n = OwnerName;
            var p = Parent;
            while (p != null)
            {
                n = p.OwnerName;
                p = p.Parent;
            }
            return n;
        }
        public string GetTitle()
        {
            var n = GetName();
            var t = Type.ToString();
            return t + ": " + n;
        }
        public object GetRootYbn()
        {
            var r = OwnerYbn;
            var p = Parent;
            while ((p != null) && (r == null))
            {
                r = p.OwnerYbn;
                p = p.Parent;
            }
            return r;
        }
        public object GetRootOwner()
        {
            var r = Owner;
            var p = Parent;
            while ((p != null) && (r == null))
            {
                r = p.Owner;
                p = p.Parent;
            }
            return r;
        }

        public Matrix4x4 Transform { get; set; } = Matrix4x4.Identity; //when it's the child of a bound composite
        public Matrix4x4 TransformInv { get; set; } = Matrix4x4.Identity;

        public Rsc7BoundCompositeChildrenFlags CompositeFlags1 { get; set; }
        public Rsc7BoundCompositeChildrenFlags CompositeFlags2 { get; set; }



        public Rsc7Bounds() { }
        public Rsc7Bounds(Rsc7BoundsType type)
        {
            Type = type;
            InitCollider(GetEngineType(type));
        }


        public virtual void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc7BlockMap>();
            Type = (Rsc7BoundsType)reader.ReadByte();
            Unknown_11h = reader.ReadByte();
            Unknown_12h = reader.ReadUInt16();
            SphereRadius = reader.ReadSingle();
            Unknown_18h = reader.ReadUInt64();
            BoxMax = reader.ReadVector3();
            Margin = reader.ReadSingle();
            BoxMin = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            BoxCenter = reader.ReadVector3();
            Material = reader.ReadByte();
            ProceduralId = reader.ReadByte();
            RoomId_and_PedDensity = reader.ReadByte();
            UnkFlags = reader.ReadByte();
            SphereCenter = reader.ReadVector3();
            PolyFlags = reader.ReadByte();
            MaterialColorIndex = reader.ReadByte();
            Unknown_5Eh = reader.ReadUInt16();
            Inertia = reader.ReadVector3();
            Volume = reader.ReadSingle();


            #region RESEARCH
            /* 
            if (Unknown_11h != 0)
            { }
            if (Unknown_12h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_1Ch != 0)
            { }
            if (Unknown_5Eh != 0)
            { }

            switch (Unknown_3Ch)
            {
                case 1:
                case 2: // only found in .yft
                case 0: //only found in .ypt
                    break;
                default:
                    break;
            }
            switch (UnkFlags)//yeah it's probably flags
            {
                case 0://for all .ybn files
                case 26: //v_corp_banktrolley.ydr
                case 18: //v_corp_banktrolley.ydr
                case 16: //v_corp_banktrolley.ydr
                case 2:  //v_corp_bk_bust.ydr
                case 10: //v_corp_bk_bust.ydr
                case 130://v_corp_bk_chair2.ydr
                case 30: //v_corp_bk_flag.ydr
                case 144://v_corp_bombbin.ydr
                case 8:  //v_corp_conftable2.ydr
                case 12: //v_corp_conftable3.ydr
                case 4:  //v_corp_cubiclefd.ydr
                case 22: //v_corp_hicksdoor.ydr
                case 150://v_corp_hicksdoor.ydr
                case 128://v_corp_officedesk003.ydr
                case 24: //v_corp_potplant1.ydr
                case 14: //v_ind_cm_aircomp.ydr
                case 146://v_ind_rc_rubbish.ydr
                case 134://v_ilev_bk_door.ydr
                case 64: //v_ilev_carmod3lamp.ydr
                case 28: //v_ilev_cbankvaulgate02.ydr
                case 132://v_ilev_ch_glassdoor.ydr
                case 6:  //v_ilev_cs_door01.ydr
                case 20: //v_ilev_fib_atrgl1s.ydr
                case 94: //v_ilev_uvcheetah.ydr
                case 148://v_serv_metro_elecpole_singlel.ydr
                case 48: //v_serv_metro_statseat1.ydr
                case 50: //v_serv_securitycam_03.ydr
                case 80: //prop_bmu_02_ld.ydr
                case 92: //prop_bmu_02_ld.ydr
                case 82: //prop_roofvent_08a.ydr
                case 1:  //prop_portasteps_02.ydr
                case 65: //prop_storagetank_01_cr.ydr
                case 90: //prop_storagetank_01_cr.ydr
                case 68: //prop_sub_frame_01a.ydr
                case 66: //prop_ld_cable.ydr
                case 78: //prop_ld_cable.ydr
                case 72: //prop_snow_oldlight_01b.ydr
                case 13: //prop_conslift_steps.ydr
                case 86: //prop_scafold_01a.ydr
                case 84: //prop_scafold_04a.ydr
                case 76: //prop_fruitstand_b_nite.ydr
                case 88: //prop_telegwall_01a.ydr
                case 17: //prop_air_stair_04a_cr.ydr
                case 196://prop_dock_rtg_ld.ydr
                case 70: //prop_fnclink_02gate5.ydr
                case 214://prop_facgate_04_l.ydr
                case 198://prop_fncsec_01a.ydr
                case 210://prop_rub_cardpile_01.yft
                case 212://prop_streetlight_01b.yft
                case 208://prop_streetlight_03e.yft
                    break;
                default:
                    break;
            }
            */
            #endregion
        }
        public virtual void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
            writer.WriteByte((byte)Type);
            writer.WriteByte(Unknown_11h);
            writer.WriteUInt16(Unknown_12h);
            writer.WriteSingle(SphereRadius);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteVector3(BoxMax);
            writer.WriteSingle(Margin);
            writer.WriteVector3(BoxMin);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector3(BoxCenter);
            writer.WriteByte(Material);
            writer.WriteByte(ProceduralId);
            writer.WriteByte(RoomId_and_PedDensity);
            writer.WriteByte(UnkFlags);
            writer.WriteVector3(SphereCenter);
            writer.WriteByte(PolyFlags);
            writer.WriteByte(MaterialColorIndex);
            writer.WriteUInt16(Unknown_5Eh);
            writer.WriteVector3(Inertia);
            writer.WriteSingle(Volume);
        }

        public override void Read(MetaNodeReader reader)
        {
            BoxMin = reader.ReadVector3("BoxMin");
            BoxMax = reader.ReadVector3("BoxMax");
            BoxCenter = reader.ReadVector3("BoxCenter");
            SphereCenter = reader.ReadVector3("SphereCenter");
            SphereRadius = reader.ReadSingle("SphereRadius");
            Margin = reader.ReadSingle("Margin");
            Volume = reader.ReadSingle("Volume");
            Inertia = reader.ReadVector3("Inertia");
            Material = reader.ReadByte("MaterialIndex");
            MaterialColorIndex = reader.ReadByte("MaterialColourIndex");
            ProceduralId = reader.ReadByte("ProceduralID");
            RoomId = reader.ReadByte("RoomID");
            PedDensity = reader.ReadByte("PedDensity");
            UnkFlags = reader.ReadByte("UnkFlags");
            PolyFlags = reader.ReadByte("PolyFlags");
            Unknown_3Ch = reader.ReadUInt32("Unknown_3Ch", 1);
            Transform = reader.ReadMatrix4x4("CompositeTransform", Matrix4x4.Identity);
            TransformInv = Matrix4x4Ext.Invert(Transform);
            CompositeFlags1 = new Rsc7BoundCompositeChildrenFlags()
            {
                TypeFlags = reader.ReadEnum("TypeFlags", Rsc7BoundCompositeFlags.NONE),
                IncludeFlags = reader.ReadEnum("IncludeFlags", Rsc7BoundCompositeFlags.NONE)
            };
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@type", Type.ToString());
            writer.WriteUInt32("@version", 0);
            if (BoxMin != default) writer.WriteVector3("BoxMin", BoxMin);
            if (BoxMax != default) writer.WriteVector3("BoxMax", BoxMax);
            if (BoxCenter != default) writer.WriteVector3("BoxCenter", BoxCenter);
            if (SphereCenter != default) writer.WriteVector3("SphereCenter", SphereCenter);
            if (SphereRadius != 0.0f) writer.WriteSingle("SphereRadius", SphereRadius);
            if (Margin != 0.0f) writer.WriteSingle("Margin", Margin);
            if (Volume != 0.0f) writer.WriteSingle("Volume", Volume);
            if (Inertia != default) writer.WriteVector3("Inertia", Inertia);
            if (Material != 0) writer.WriteByte("MaterialIndex", Material);
            if (MaterialColorIndex != 0) writer.WriteByte("MaterialColourIndex", MaterialColorIndex);
            if (ProceduralId != 0) writer.WriteByte("ProceduralID", ProceduralId);
            if (RoomId != 0) writer.WriteByte("RoomID", RoomId);
            if (PedDensity != 0) writer.WriteByte("PedDensity", PedDensity);
            if (UnkFlags != 0) writer.WriteByte("UnkFlags", UnkFlags);
            if (PolyFlags != 0) writer.WriteByte("PolyFlags", PolyFlags);
            if (Unknown_3Ch != 1) writer.WriteUInt32("Unknown_3Ch", Unknown_3Ch);
            if (Parent != null)
            {
                if (Transform != Matrix4x4.Identity) writer.WriteMatrix4x4("CompositeTransform", Transform);
                if (!Parent.OwnerIsFragment)
                {
                    if (CompositeFlags1.TypeFlags != 0) writer.WriteEnum("CompositeTypeFlags", CompositeFlags1.TypeFlags);
                    if (CompositeFlags1.IncludeFlags != 0) writer.WriteEnum("CompositeIncludeFlags", CompositeFlags1.IncludeFlags);
                }
            }
        }

        public static Rsc7Bounds Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc7BoundsType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc7Bounds Create(Rsc7DataReader reader)
        {
            reader.Position += 16;
            var type = (Rsc7BoundsType)reader.ReadByte();
            reader.Position -= 17;
            return Create(type);
        }
        public static Rsc7Bounds Create(Rsc7BoundsType type)
        {
            switch (type)
            {
                case Rsc7BoundsType.None: return null;
                case Rsc7BoundsType.Sphere: return new Rsc7BoundSphere();
                case Rsc7BoundsType.Capsule: return new Rsc7BoundCapsule();
                case Rsc7BoundsType.Box: return new Rsc7BoundBox();
                case Rsc7BoundsType.Geometry: return new Rsc7BoundGeometry();
                case Rsc7BoundsType.GeometryBVH: return new Rsc7BoundBVH();
                case Rsc7BoundsType.Composite: return new Rsc7BoundComposite();
                case Rsc7BoundsType.Disc: return new Rsc7BoundDisc();
                case Rsc7BoundsType.Cylinder: return new Rsc7BoundCylinder();
                case Rsc7BoundsType.Cloth: return new Rsc7BoundCloth();
                default: return null; // throw new Exception("Unknown bound type");
            }
        }

        public virtual void CopyFrom(Rsc7Bounds other)
        {
            if (other == null) return;
            SphereRadius = other.SphereRadius;
            SphereCenter = other.SphereCenter;
            BoxCenter = other.BoxCenter;
            BoxMin = other.BoxMin;
            BoxMax = other.BoxMax;
            Margin = other.Margin;
            Unknown_3Ch = other.Unknown_3Ch;
            Material = other.Material;
            MaterialColorIndex = other.MaterialColorIndex;
            ProceduralId = other.ProceduralId;
            RoomId_and_PedDensity = other.RoomId_and_PedDensity;
            UnkFlags = other.UnkFlags;
            PolyFlags = other.PolyFlags;
            Inertia = other.Inertia;
            Volume = other.Volume;
        }

        public static ColliderType GetEngineType(Rsc7BoundsType t)
        {
            switch (t)
            {
                case Rsc7BoundsType.Sphere: return ColliderType.Sphere;
                case Rsc7BoundsType.Capsule: return ColliderType.Capsule;
                case Rsc7BoundsType.Box: return ColliderType.Box;
                case Rsc7BoundsType.Disc: return ColliderType.Cylinder;
                case Rsc7BoundsType.Cylinder: return ColliderType.Cylinder;
                case Rsc7BoundsType.Cloth: return ColliderType.Cloth;
                case Rsc7BoundsType.Geometry: return ColliderType.Mesh;
                case Rsc7BoundsType.GeometryBVH: return ColliderType.Mesh;
                case Rsc7BoundsType.Composite: return ColliderType.None;
                default: return ColliderType.None;
            }
        }

        public override string ToString()
        {
            return $"{Type} : {BoxMin} : {BoxMax}";
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundSphere : Rsc7Bounds
    {
        public Rsc7BoundSphere() : base(Rsc7BoundsType.Sphere) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            PartColour = Material.Colour;
            PartSize = new Vector3(SphereRadius, 0.0f, 0.0f);
            ComputeMass(ColliderType.Sphere, PartSize, 1.0f);
            ComputeBodyInertia();
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundCapsule : Rsc7Bounds
    {
        public override ulong BlockLength => 128;

        public ulong Unknown_70h { get; set; } // 0x0000000000000000
        public ulong Unknown_78h { get; set; } // 0x0000000000000000

        public Rsc7BoundCapsule() : base(Rsc7BoundsType.Capsule) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();

            PartColour = Material.Colour;
            PartSize = new Vector3(Margin, (SphereRadius - Margin) * 2.0f, 0.0f);//wtf
            ComputeMass(ColliderType.Capsule, PartSize, 1.0f);
            ComputeBodyInertia();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundBox : Rsc7Bounds
    {
        public Rsc7BoundBox() : base(Rsc7BoundsType.Box) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);
            ComputeBodyInertia();
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundDisc : Rsc7Bounds
    {
        public override ulong BlockLength => 128;

        public ulong Unknown_70h { get; set; } // 0x0000000000000000
        public ulong Unknown_78h { get; set; } // 0x0000000000000000

        public Rsc7BoundDisc() : base(Rsc7BoundsType.Disc) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();

            PartColour = Material.Colour;
            PartSize = new Vector3(SphereRadius, Margin * 2.0f, 0.0f);//wtf
            ComputeMass(ColliderType.Cylinder, PartSize, 1.0f);
            ComputeBodyInertia();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundCylinder : Rsc7Bounds
    {
        public override ulong BlockLength => 128;

        public ulong Unknown_70h { get; set; } // 0x0000000000000000
        public ulong Unknown_78h { get; set; } // 0x0000000000000000

        public Rsc7BoundCylinder() : base(Rsc7BoundsType.Cylinder) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();

            var extent = (BoxMax - BoxMin).Abs();
            var length = extent.Y;
            var radius = extent.X * 0.5f;
            PartColour = Material.Colour;
            PartSize = new Vector3(radius, length, 0.0f);
            ComputeMass(ColliderType.Cylinder, PartSize, 1.0f);
            ComputeBodyInertia();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundCloth : Rsc7Bounds
    {
        //public override long BlockLength => 128;

        //// TODO! length currently unknown!
        //public uint Unknown_70h { get; set; }
        //public uint Unknown_74h { get; set; }
        //public uint Unknown_78h { get; set; }
        //public uint Unknown_7Ch { get; set; }


        public Rsc7BoundCloth() : base(Rsc7BoundsType.Cloth) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            //Unknown_70h = reader.ReadUInt32();
            //Unknown_74h = reader.ReadUInt32();
            //Unknown_78h = reader.ReadUInt32();
            //Unknown_7Ch = reader.ReadUInt32();


            // found in eg:
            //dt1_16_build4_cloth11.yft
            //dt1_16_build4_cloth12.yft
            //dt1_16_build4_cloth8.yft
            //dt1_16_build4_clothb.yft
            //dt1_17_cloth1.yft
            //dt1_17_cloth1b.yft
            //dt1_17_cloth3.yft
            //dt1_21_dtzz_cloth_a.yft
            //dt1_21_dtzz_cloth_b.yft
            //dt1_21_dtzz_cloth_bx.yft
            //dt1_21_dtzz_cloth_c.yft
            //dt1_21_dtzz_cloth_d.yft
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);

            //writer.WriteUInt32(Unknown_70h);
            //writer.WriteUInt32(Unknown_74h);
            //writer.WriteUInt32(Unknown_78h);
            //writer.WriteUInt32(Unknown_7Ch);
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundGeometry : Rsc7Bounds
    {
        public override ulong BlockLength => 304;

        public ulong Unknown_70h { get; set; } // 0x0000000000000000
        public Rsc7RawArr<Vector3S> VerticesShrunkData { get; set; } //damaged vertices? // need to multiply by Quantum   //found in some YFTs, same count as Vertices, and contents are similar
        public ushort Unknown_80h { get; set; } // 0x0000
        public ushort Unknown_82h { get; set; } //des_.ydr's? some extra data to read..?? is this some extra poly count?
        public uint Vertices2Count { get; set; } //always equal to VerticesCount
        public Rsc7RawArr<byte> PolygonsData { get; set; }
        public Vector3 Quantum { get; set; }
        public float Unknown_9Ch { get; set; }
        public Vector3 CenterGeom { get; set; }
        public float Unknown_ACh { get; set; }
        public Rsc7RawArr<Vector3S> VerticesData { get; set; } // need to multiply by Quantum
        public Rsc7RawArr<Colour> VertexColours { get; set; } //not sure, it seems like colours anyway, see eg. prologue03_10.ybn
        public Rsc7ArrArr<uint> Octants { get; set; }
        public uint VerticesCount { get; set; }
        public uint PolygonsCount { get; set; }
        public ulong Unknown_D8h { get; set; } // 0x0000000000000000
        public ulong Unknown_E0h { get; set; } // 0x0000000000000000
        public ulong Unknown_E8h { get; set; } // 0x0000000000000000
        public Rsc7RawArr<Rsc7BoundMaterial> Materials { get; set; }
        public Rsc7RawArr<Colour> MaterialColours { get; set; }
        public ulong Unknown_100h { get; set; } // 0x0000000000000000
        public ulong Unknown_108h { get; set; } // 0x0000000000000000
        public ulong Unknown_110h { get; set; } // 0x0000000000000000
        public Rsc7RawArr<byte> PolygonMaterialIndices { get; set; }
        public byte MaterialsCount { get; set; }
        public byte MaterialColoursCount { get; set; }
        public ushort Unknown_122h { get; set; } // 0x0000
        public uint Unknown_124h { get; set; } // 0x00000000
        public ulong Unknown_128h { get; set; } // 0x0000000000000000

        public Vector3[] Vertices { get; set; }
        public Vector3[] VerticesShrunk { get; set; } // Vertices but shrunk by margin along normal
        public Rsc7BoundPolygon[] Polygons { get; set; }


        public Rsc7BoundGeometry() : base(Rsc7BoundsType.Geometry) { }
        public Rsc7BoundGeometry(Rsc7BoundsType t) : base(t) { }
        protected void InitGeometryPart()
        {
            CreateMesh();

            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);//just an approximation to work with
            ComputeBasicBodyInertia(ColliderType.Box, PartSize);//just an approximation to work with
        }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt64();
            VerticesShrunkData = reader.ReadRawArrPtr<Vector3S>();
            Unknown_80h = reader.ReadUInt16();
            Unknown_82h = reader.ReadUInt16();
            Vertices2Count = reader.ReadUInt32();
            PolygonsData = reader.ReadRawArrPtr<byte>();
            Quantum = reader.ReadVector3();
            Unknown_9Ch = reader.ReadSingle();
            CenterGeom = reader.ReadVector3();
            Unknown_ACh = reader.ReadSingle();
            VerticesData = reader.ReadRawArrPtr<Vector3S>();
            VertexColours = reader.ReadRawArrPtr<Colour>();
            Octants = reader.ReadArrArrPtrs<uint>();
            VerticesCount = reader.ReadUInt32();
            PolygonsCount = reader.ReadUInt32();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt64();
            Materials = reader.ReadRawArrPtr<Rsc7BoundMaterial>();
            MaterialColours = reader.ReadRawArrPtr<Colour>();
            Unknown_100h = reader.ReadUInt64();
            Unknown_108h = reader.ReadUInt64();
            Unknown_110h = reader.ReadUInt64();
            PolygonMaterialIndices = reader.ReadRawArrPtr<byte>();
            MaterialsCount = reader.ReadByte();
            MaterialColoursCount = reader.ReadByte();
            Unknown_122h = reader.ReadUInt16();
            Unknown_124h = reader.ReadUInt32();
            Unknown_128h = reader.ReadUInt64();


            VerticesShrunkData = reader.ReadRawArrItems(VerticesShrunkData, Vertices2Count);
            if (VerticesShrunkData.Items != null) //seems to be in YFT's
            {
                var verts2 = VerticesShrunkData.Items;
                VerticesShrunk = new Vector3[verts2.Length];
                for (int i = 0; i < verts2.Length; i++)
                {
                    var bv = verts2[i];
                    VerticesShrunk[i] = (bv.Vector * Quantum) + CenterGeom;
                }
            }

            PolygonsData = reader.ReadRawArrItems(PolygonsData, PolygonsCount * 16);

            VerticesData = reader.ReadRawArrItems(VerticesData, Vertices2Count);
            if (VerticesData.Items != null)
            {
                var verts = VerticesData.Items;
                Vertices = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var bv = verts[i];
                    Vertices[i] = (bv.Vector * Quantum) + CenterGeom;
                }
            }

            VertexColours = reader.ReadRawArrItems(VertexColours, VerticesCount);

            Octants = reader.ReadArrArrItems(Octants, 8);

            Materials = reader.ReadRawArrItems(Materials, (MaterialsCount < 4) ? 4u : MaterialsCount);
            MaterialColours = reader.ReadRawArrItems(MaterialColours, MaterialColoursCount);
            PolygonMaterialIndices = reader.ReadRawArrItems(PolygonMaterialIndices, PolygonsCount);




            if ((Materials.Position != 0) && (MaterialsCount < 4))
            {
                ////for (var i = MaterialsCount; i < 4; i++)
                ////{
                ////    var m = Materials[i];
                ////    if ((m.Data1 != 0) || (m.Data2 != 0))
                ////    { }//no hit
                ////}


                //the read array was padded, so remove the padding from this array. will re-add padding in BuildMaterials...
                var mats = new Rsc7BoundMaterial[MaterialsCount];
                for (int i = 0; i < MaterialsCount; i++)
                {
                    mats[i] = Materials[i];
                }
                Materials = new(mats);

            }

            CreatePolygons();

            ////switch (Unknown_82h)
            ////{
            ////    case 0:
            ////    case 1://ybns
            ////        break;
            ////    default://des_.ydr's? some extra data to read..?? is this some extra poly count?
            ////        break;
            ////}
            ////if (OctantsPointer != 0)
            ////{
            ////    if (OctantItemsPointer != OctantsPointer + 32)
            ////    { }//no hit
            ////}


            InitGeometryPart();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            UpdateStuffBeforeSaving();


            base.Write(writer);

            writer.WriteUInt64(Unknown_70h);
            writer.WriteRawArrPtr(VerticesShrunkData);
            writer.WriteUInt16(Unknown_80h);
            writer.WriteUInt16(Unknown_82h);
            writer.WriteUInt32(Vertices2Count);
            writer.WriteRawArrPtr(PolygonsData);
            writer.WriteVector3(Quantum);
            writer.WriteSingle(Unknown_9Ch);
            writer.WriteVector3(CenterGeom);
            writer.WriteSingle(Unknown_ACh);
            writer.WriteRawArrPtr(VerticesData);
            writer.WriteRawArrPtr(VertexColours);
            writer.WriteArrArr(Octants);
            writer.WriteUInt32(VerticesCount);
            writer.WriteUInt32(PolygonsCount);
            writer.WriteUInt64(Unknown_D8h);
            writer.WriteUInt64(Unknown_E0h);
            writer.WriteUInt64(Unknown_E8h);
            writer.WriteRawArrPtr(Materials);
            writer.WriteRawArrPtr(MaterialColours);
            writer.WriteUInt64(Unknown_100h);
            writer.WriteUInt64(Unknown_108h);
            writer.WriteUInt64(Unknown_110h);
            writer.WriteRawArrPtr(PolygonMaterialIndices);
            writer.WriteByte(MaterialsCount);
            writer.WriteByte(MaterialColoursCount);
            writer.WriteUInt16(Unknown_122h);
            writer.WriteUInt32(Unknown_124h);
            writer.WriteUInt64(Unknown_128h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            CenterGeom = reader.ReadVector3("GeometryCenter");
            Unknown_9Ch = reader.ReadSingle("UnkFloat1");
            Unknown_ACh = reader.ReadSingle("UnkFloat2");
            Materials = new(reader.ReadNodeArray<Rsc7BoundMaterial>("Materials"));
            MaterialColours = new(reader.ReadColourArray("MaterialColours"));
            Vertices = SetVerticesString(reader.ReadString("Vertices"));
            VertexColours = new(reader.ReadColourArray("VertexColours"));
            SetPolygonsString(reader.ReadString("Polygons"));

            if ((MaterialColours.Items != null) && (MaterialColours.Items.Length == 0)) MaterialColours = new Rsc7RawArr<Colour>();
            if ((VertexColours.Items != null) && (VertexColours.Items.Length == 0)) VertexColours = new Rsc7RawArr<Colour>();
        }
        public override void Write(MetaNodeWriter writer)
        {
            EnsurePolygons();

            base.Write(writer);
            if (CenterGeom != default) writer.WriteVector3("GeometryCenter", CenterGeom);
            if (Unknown_9Ch != 0) writer.WriteSingle("UnkFloat1", Unknown_9Ch);
            if (Unknown_ACh != 0) writer.WriteSingle("UnkFloat2", Unknown_ACh);
            if (Materials.Items != null) writer.WriteNodeArray("Materials", Materials.Items);
            if (MaterialColours.Items != null) writer.WriteColourArray("MaterialColours", MaterialColours.Items);
            if (Vertices != null) writer.WriteString("Vertices", GetVerticesString(Vertices));
            if (VertexColours.Items != null) writer.WriteColourArray("VertexColours", VertexColours.Items);
            if (Polygons != null) writer.WriteString("Polygons", GetPolygonsString());
        }


        public void EnsurePolygons()
        {
            if ((Polygons != null) && (Polygons.Length == PolygonsCount)) return;
            CreatePolygons();
        }
        private void CreatePolygons()
        {
            if(PolygonsCount==0)
            { return; }

            var polyMatInds = PolygonMaterialIndices.Items;
            var polyMatIndMax = polyMatInds?.Length ?? 0;
            var polygonData = PolygonsData.Items;
            using (var ms = new MemoryStream(polygonData))
            {
                var br = new BinaryReader(ms);
                Polygons = new Rsc7BoundPolygon[PolygonsCount];
                for (int i = 0; i < PolygonsCount; i++)
                {
                    var offset = i * 16;
                    ms.Position = offset;
                    byte b0 = polygonData[offset];
                    polygonData[offset] = (byte)(b0 & 0xF8);//mask it off
                    var type = (Rsc7BoundPolygonType)(b0 & 7);
                    var p = Rsc7BoundPolygon.Create(type);
                    if (p != null)
                    {
                        p.Owner = this;
                        p.Index = i;
                        p.MaterialIndex = (i < polyMatIndMax) ? polyMatInds[i] : 0;
                        p.Read(br);
                    }
                    Polygons[i] = p;
                }
            }
        }

        public Vector3 GetVertexPos(int index)
        {
            var p = ((index >= 0) && (index < Vertices.Length)) ? Vertices[index] : Vector3.Zero;
            return Vector3.Transform(p, Transform);
        }
        public void SetVertexPos(int index, Vector3 v)
        {
            if ((index >= 0) && (index < Vertices.Length))
            {
                var t = Vector3.Transform(v, TransformInv);
                Vertices[index] = t;
            }
        }
        public Colour GetVertexColour(int index)
        {
            var vc = VertexColours.Items;
            return ((vc != null) && (index >= 0) && (index < vc.Length)) ? vc[index] : new Colour();
        }
        public void SetVertexColour(int index, Colour c)
        {
            var vc = VertexColours.Items;
            if ((vc != null) && (index >= 0) && (index < vc.Length))
            {
                vc[index] = c;
            }
        }



        public Rsc7BoundMaterial GetMaterialByIndex(int matIndex)
        {
            var mats = Materials.Items;
            if ((mats != null) && (matIndex < mats.Length))
            {
                return mats[matIndex];
            }
            return new Rsc7BoundMaterial();
        }


        public void UpdateStuffBeforeSaving()
        {
            CalculateVertsShrunkByMargin();
            CalculateOctants();
            BuildMaterials();
            CalculateQuantum();
            UpdateEdgeIndices();
            UpdateTriangleAreas();

            if (VerticesShrunk != null)
            {
                var verts = new List<Vector3S>();
                foreach (var v in VerticesShrunk)
                {
                    var vq = (v - CenterGeom) / Quantum;
                    var vs = new Vector3S(vq);
                    verts.Add(vs);
                }
                VerticesShrunkData = new(verts.ToArray());
            }
            if (Polygons != null)
            {
                MemoryStream ms = new MemoryStream();
                BinaryWriter bw = new BinaryWriter(ms);
                foreach (var poly in Polygons)
                {
                    poly.Write(bw);
                }
                var polydata = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(polydata, 0, polydata.Length);
                for (int i = 0; i < Polygons.Length; i++)
                {
                    var o = i * 16;
                    var t = (byte)Polygons[i].Type;
                    var b = polydata[o];
                    polydata[o] = (byte)((b & 0xF8) | (t & 7)); //add the poly types back in!
                }

                if (polydata.Length != (Polygons.Length * 16))
                { }

                PolygonsData = new(polydata.ToArray());
            }
            if (Vertices != null)
            {
                var verts = new List<Vector3S>();
                foreach (var v in Vertices)
                {
                    var vq = (v - CenterGeom) / Quantum;
                    var vs = new Vector3S(vq);
                    verts.Add(vs);
                }
                VerticesData = new(verts.ToArray());
            }

            VerticesCount = (uint)(Vertices != null ? Vertices.Length : 0);
            Vertices2Count = VerticesCount;
            PolygonsCount = (uint)(Polygons != null ? Polygons.Length : 0);
            //MaterialsCount = (byte)(Materials != null ? Materials.ItemCount : 0);//this is updated by BuildMaterials, and the array could include padding!
            MaterialColoursCount = (byte)(MaterialColours.Items != null ? MaterialColours.Items.Length : 0);

        }

        public void CalculateOctants()
        {
            if (BlockLength != 304)//no octants for BVH subclass!
            {
                Octants = new();
                return;
            }

            Vector3[] flipDirection = new Vector3[8]
                {
                    new Vector3(1.0f, 1.0f, 1.0f),
                    new Vector3(-1.0f, 1.0f, 1.0f),
                    new Vector3(1.0f, -1.0f, 1.0f),
                    new Vector3(-1.0f, -1.0f, 1.0f),
                    new Vector3(1.0f, 1.0f, -1.0f),
                    new Vector3(-1.0f, 1.0f, -1.0f),
                    new Vector3(1.0f, -1.0f, -1.0f),
                    new Vector3(-1.0f, -1.0f, -1.0f)
                };

            bool isShadowed(Vector3 v1, Vector3 v2, int octant)
            {
                Vector3 direction = v2 - v1;
                Vector3 flip = flipDirection[octant];
                direction *= flip;

                return direction.X >= 0.0 && direction.Y >= 0.0 && direction.Z >= 0.0;
            }

            uint[] getVerticesInOctant(int octant)
            {
                List<uint> octantIndices = new List<uint>();

                for (uint ind1 = 0; ind1 < VerticesShrunk.Length; ind1++)
                {
                    Vector3 vertex = VerticesShrunk[ind1];

                    bool shouldAdd = true;
                    List<uint> octantIndices2 = new List<uint>();

                    foreach (uint ind2 in octantIndices)
                    {
                        Vector3 vertex2 = VerticesShrunk[ind2];

                        if (isShadowed(vertex, vertex2, octant))
                        {
                            shouldAdd = false;
                            octantIndices2 = octantIndices;
                            break;
                        }

                        if (!isShadowed(vertex2, vertex, octant))
                        {
                            octantIndices2.Add(ind2);
                        }

                    }

                    if (shouldAdd)
                    {
                        octantIndices2.Add(ind1);
                    }

                    octantIndices = octantIndices2;
                }

                return octantIndices.ToArray();
            }

            var octants = new uint[8][];
            for (int i = 0; i < 8; i++)
            {
                octants[i] = getVerticesInOctant(i);
            }
            Octants = new Rsc7ArrArr<uint>() { Items = octants, Count = 8 };
        }

        public void CalculateVertsShrunkByMargin()
        {
            if (BlockLength != 304)//no shrunk verts for BVH subclass!
            {
                VerticesShrunk = null;
                return;
            }

            Vector3[] vertNormals = CalculateVertNormals();
            VerticesShrunk = new Vector3[Vertices.Length];

            for (int i = 0; i < Vertices.Length; i++)
            {
                Vector3 normalShrunk = vertNormals[i] * -Margin;
                VerticesShrunk[i] = Vertices[i] + normalShrunk;
            }
        }

        public Vector3[] CalculateVertNormals()
        {
            Vector3[] vertNormals = new Vector3[Vertices.Length];

            for (int i = 0; i < Polygons.Length; i++)
            {
                var tri = Polygons[i] as Rsc7BoundPolygonTriangle;
                if (tri == null) { continue; }

                var p1 = tri.Vertex1;
                var p2 = tri.Vertex2;
                var p3 = tri.Vertex3;
                var p1Local = p1 - p2;
                var p3Local = p3 - p2;
                var normal = Vector3.Cross(p1Local, p3Local).GetSafeNormal();

                vertNormals[tri.vertIndex1] += normal;
                vertNormals[tri.vertIndex2] += normal;
                vertNormals[tri.vertIndex3] += normal;
            }

            for (int i = 0; i < vertNormals.Length; i++)
            {
                if (vertNormals[i] == Vector3.Zero) { continue; }

                vertNormals[i] = vertNormals[i].GetSafeNormal();
            }

            return vertNormals;
        }

        public void CalculateQuantum()
        {
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            if (Vertices != null)
            {
                foreach (var v in Vertices)
                {
                    min = Vector3.Min(min, v);
                    max = Vector3.Max(max, v);
                }
            }
            if (VerticesShrunk != null)
            {
                foreach (var v in VerticesShrunk)
                {
                    min = Vector3.Min(min, v);
                    max = Vector3.Max(max, v);
                }
            }
            var maxsiz = Vector3.Max(min.Abs(), max.Abs());
            var q = (maxsiz+new Vector3(Margin)) / 32767.0f;
            Quantum = q;
        }

        public void BuildMaterials()
        {
            //update Materials and PolygonMaterialIndices arrays, using custom materials from polys and existing materials

            var matdict = new Dictionary<Rsc7BoundMaterial, byte>();
            var matlist = new List<Rsc7BoundMaterial>();
            var polymats = new List<byte>();

            if (Polygons != null)
            {
                foreach (var poly in Polygons)
                {
                    var mat = poly.Material;
                    if (matdict.TryGetValue(mat, out byte matidx))
                    {
                        polymats.Add(matidx);
                    }
                    else
                    {
                        matidx = (byte)matlist.Count;
                        matdict.Add(mat, matidx);
                        matlist.Add(mat);
                        polymats.Add(matidx);
                    }
                }
            }

            MaterialsCount = (byte)matlist.Count;

            //add padding to the array for writing
            for (int i = matlist.Count; i < 4; i++)
            {
                matlist.Add(new Rsc7BoundMaterial());
            }

            Materials = new(matlist.ToArray());
            PolygonMaterialIndices = new(polymats.ToArray());
        }

        public void UpdateEdgeIndices()
        {
            //update all triangle edge indices, based on shared vertex indices

            if (Polygons == null)
            { return; }

            for (int i = 0; i < Polygons.Length; i++)
            {
                var poly = Polygons[i];
                if (poly != null)
                {
                    poly.Index = i;
                }
            }

            var edgedict = new Dictionary<Rsc7BoundEdgeRef, Rsc7BoundEdge>();
            foreach (var poly in Polygons)
            {
                if (poly is Rsc7BoundPolygonTriangle btri)
                {
                    var e1 = new Rsc7BoundEdgeRef(btri.vertIndex1, btri.vertIndex2);
                    var e2 = new Rsc7BoundEdgeRef(btri.vertIndex2, btri.vertIndex3);
                    var e3 = new Rsc7BoundEdgeRef(btri.vertIndex3, btri.vertIndex1);

                    if (edgedict.TryGetValue(e1, out Rsc7BoundEdge edge1))
                    {
                        if (edge1.Triangle2 != null)
                        {
                            btri.SetEdgeIndex(1, (short)edge1.Triangle1.Index);
                        }
                        else
                        {
                            edge1.Triangle2 = btri;
                            edge1.EdgeID2 = 1;
                        }
                    }
                    else
                    {
                        edgedict[e1] = new Rsc7BoundEdge(btri, 1);
                    }
                    if (edgedict.TryGetValue(e2, out Rsc7BoundEdge edge2))
                    {
                        if (edge2.Triangle2 != null)
                        {
                            btri.SetEdgeIndex(2, (short)edge2.Triangle1.Index);
                        }
                        else
                        {
                            edge2.Triangle2 = btri;
                            edge2.EdgeID2 = 2;
                        }
                    }
                    else
                    {
                        edgedict[e2] = new Rsc7BoundEdge(btri, 2);
                    }
                    if (edgedict.TryGetValue(e3, out Rsc7BoundEdge edge3))
                    {
                        if (edge3.Triangle2 != null)
                        {
                            btri.SetEdgeIndex(3, (short)edge3.Triangle1.Index);
                        }
                        else
                        {
                            edge3.Triangle2 = btri;
                            edge3.EdgeID2 = 3;
                        }
                    }
                    else
                    {
                        edgedict[e3] = new Rsc7BoundEdge(btri, 3);
                    }

                }
            }

            foreach (var kvp in edgedict)
            {
                var eref = kvp.Key;
                var edge = kvp.Value;

                if (edge.Triangle1 == null)
                { continue; }


                if (edge.Triangle2 == null)
                {
                    edge.Triangle1.SetEdgeIndex(edge.EdgeID1, -1);
                }
                else
                {
                    edge.Triangle1.SetEdgeIndex(edge.EdgeID1, (short)edge.Triangle2.Index);
                    edge.Triangle2.SetEdgeIndex(edge.EdgeID2, (short)edge.Triangle1.Index);
                }
            }


            foreach (var poly in Polygons)
            {
                if (poly is Rsc7BoundPolygonTriangle btri)
                {
                    if (btri.edgeIndex1 >= Polygons.Length)
                    { } //just checking....
                    if (btri.edgeIndex2 >= Polygons.Length)
                    { }
                    if (btri.edgeIndex3 >= Polygons.Length)
                    { }
                }
            }

        }

        public void UpdateTriangleAreas()
        {
            //update all triangle areas, based on vertex positions

            if (Polygons == null)
            { return; }

            var edgedict = new Dictionary<Rsc7BoundEdgeRef, Rsc7BoundEdge>();
            foreach (var poly in Polygons)
            {
                if (poly is Rsc7BoundPolygonTriangle btri)
                {
                    var v1 = btri.Vertex1;
                    var v2 = btri.Vertex2;
                    var v3 = btri.Vertex3;
                    var area = TriangleMath.Area(ref v1, ref v2, ref v3);
                    //if (Math.Abs(btri.triArea - area) > Math.Max(area*0.1f,0.1f))
                    //{ }//ehh good enough
                    btri.triArea = area;
                }
            }
        }

        public void UpdateVerticesData()
        {
            if ((Vertices != null) && (Vertices.Length > 0))
            {
                var verts = new Vector3S[Vertices.Length];
                for (int i = 0; i < Vertices.Length; i++)
                {
                    var vq = Vertices[i] / Quantum;
                    verts[i] = new Vector3S(vq);
                }
                VerticesData = new(verts);
            }
            else
            {
                VerticesData = new();
            }
            if ((VerticesShrunk != null) && (VerticesShrunk.Length > 0))
            {
                var verts = new Vector3S[VerticesShrunk.Length];
                for (int i = 0; i < VerticesShrunk.Length; i++)
                {
                    var vq = VerticesShrunk[i] / Quantum;
                    verts[i] = new Vector3S(vq);
                }
                VerticesShrunkData = new(verts);
            }
            else
            {
                VerticesShrunkData = new();
            }
            VerticesCount = (uint)(Vertices != null ? Vertices.Length : 0);
            Vertices2Count = VerticesCount;
        }

        public void UpdatePolygonsData()
        {
            if ((Polygons != null) && (Polygons.Length > 0))
            {
                var polymats = new byte[Polygons.Length];
                var polydata = new byte[Polygons.Length * 16];
                using var bw = new BinaryWriter(new MemoryStream(polydata));
                for (int i = 0; i < Polygons.Length; i++)
                {
                    var p = Polygons[i];
                    var o = i * 16;
                    var n = o + 3;
                    p.Write(bw);
                    var t = (byte)p.Type;
                    var b = polydata[n];
                    polydata[n] = (byte)((b & 0xF8) | (t & 7)); //add the poly types back in!
                    polymats[i] = (byte)p.MaterialIndex;
                }
                PolygonsData = new(polydata);
                PolygonMaterialIndices = new(polymats);
            }
            else
            {
                PolygonsData = new();
                PolygonMaterialIndices = new();
            }
            PolygonsCount = (uint)(Polygons != null ? Polygons.Length : 0);
        }




        public string GetPolygonsString()
        {
            if (Polygons == null) return "";
            var sb = new StringBuilder();
            foreach (var poly in Polygons)
            {
                sb.AppendLine(poly.MetaString);
            }
            return sb.ToString();
        }
        public void SetPolygonsString(string polysstr)
        {
            if (string.IsNullOrEmpty(polysstr)) return;
            var polystrs = polysstr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var polys = new Rsc7BoundPolygon[polystrs.Length];
            for (int i = 0; i < polystrs.Length; i++)
            {
                polys[i] = Rsc7BoundPolygon.Create(polystrs[i], this, i);
            }
            Polygons = polys;
            UpdatePolygonsData();
        }

        public string GetVerticesString(Vector3[] verts)
        {
            var sb = new StringBuilder();
            foreach (var vert in verts)
            {
                sb.AppendLine(FloatUtil.GetVector3String(vert));
            }
            return sb.ToString();
        }
        public Vector3[] SetVerticesString(string vertsstr)
        {
            if (string.IsNullOrEmpty(vertsstr)) return null;
            var list = new List<Vector3>();
            var strarr = vertsstr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var str in strarr)
            {
                list.Add(FloatUtil.ParseVector3String(str));
            }
            if (list.Count == 0) return null;
            return list.ToArray();
        }



        private void CreateMesh()
        {
            var verts = new List<ShapeVertex>();
            var indsl = new List<ushort>();
            bool usevertexcolours = false;
            var spheres = new List<ModelBatchInstance>();
            var capsules = new List<ModelBatchInstance>();
            var boxes = new List<ModelBatchInstance>();
            var cylinders = new List<ModelBatchInstance>();
            var inst = new ModelBatchInstance();
            var children = new List<EditablePart>();

            Colour getMaterialColour(int matind)
            {
                var matcol = Colour.White;
                if ((Materials.Items != null) && (matind < Materials.Items.Length))
                {
                    matcol = Materials.Items[matind].Type.Colour;
                }
                return matcol;
            }
            int addVertex(int index, Vector3 norm, Colour matcol)
            {
                var c = verts.Count;
                verts.Add(new ShapeVertex()
                {
                    Position = new Vector4(Vertices[index], 1),
                    Normal = norm,
                    Colour = (usevertexcolours && (VertexColours.Items != null)) ? VertexColours.Items[index] : matcol,
                    Texcoord = Vector2.Zero,
                    Tangent = Vector3.Zero
                });
                return c;
            }

            for (int i = 0; i < PolygonsCount; i++)
            {
                var p = Polygons[i];
                var matind = p.MaterialIndex;
                var matcol = getMaterialColour(matind);
                var matcolparam = (uint)(matcol.ToRgba() << 8);
                if (p is Rsc7BoundPolygonTriangle ptri)
                {
                    var v1 = ptri.Vertex1;
                    var v2 = ptri.Vertex2;
                    var v3 = ptri.Vertex3;
                    var e1 = Vector3.Normalize(v2 - v1);
                    var e2 = Vector3.Normalize(v3 - v1);
                    var nm = Vector3.Normalize(Vector3.Cross(e1, e2));//ouch
                    var i1 = (ushort)addVertex(ptri.vertIndex1, nm, matcol);
                    var i2 = (ushort)addVertex(ptri.vertIndex2, nm, matcol);
                    var i3 = (ushort)addVertex(ptri.vertIndex3, nm, matcol);
                    indsl.Add(i1);
                    indsl.Add(i2);
                    indsl.Add(i3);
                }
                else if (p is Rsc7BoundPolygonSphere psph)
                {
                    inst.Matrix = Matrix3x4.CreateTranslation(psph.Position);
                    inst.ParamX = psph.sphereRadius;
                    inst.ParamY = psph.sphereRadius;
                    inst.ParamZ = psph.sphereRadius;
                    inst.ParamW = matcolparam + 2;//signal to use sphere transform
                    spheres.Add(inst);
                }
                else if (p is Rsc7BoundPolygonCapsule pcap)
                {
                    var v1 = pcap.Vertex1;
                    var v2 = pcap.Vertex2;
                    var t = v1;
                    var a = (v2 - v1);
                    var h = a.Length();
                    var y = Vector3.Normalize(a);
                    var x = Vector3.Normalize(y.GetPerpVec());
                    var z = Vector3.Normalize(Vector3.Cross(x, y));
                    var r = pcap.capsuleRadius;
                    inst.Matrix = new Matrix3x4(new Vector4(x, t.X), new Vector4(y, t.Y), new Vector4(z, t.Z));
                    inst.ParamX = r;
                    inst.ParamY = h;
                    inst.ParamZ = 0;
                    inst.ParamW = matcolparam + 3;//signal to use capsule transform
                    capsules.Add(inst);
                }
                else if (p is Rsc7BoundPolygonBox pbox)
                {
                    var v1 = pbox.Vertex1;
                    var v2 = pbox.Vertex2;
                    var v3 = pbox.Vertex3;
                    var v4 = pbox.Vertex4;
                    var x = (v1 + v2) - (v3 + v4);
                    var y = (v1 + v3) - (v2 + v4);
                    var z = (v1 + v4) - (v2 + v3);
                    var t = (v1 + v2 + v3 + v4) * 0.25f;
                    var dx = Vector3.Normalize(x);
                    var dy = Vector3.Normalize(y);
                    var dz = Vector3.Normalize(z);
                    var lx = x.Length();
                    var ly = y.Length();
                    var lz = z.Length();
                    inst.Matrix = new Matrix3x4(new Vector4(dx, t.X), new Vector4(dy, t.Y), new Vector4(dz, t.Z));
                    inst.ParamX = lx * 0.5f;
                    inst.ParamY = ly * 0.5f;
                    inst.ParamZ = lz * 0.5f;
                    inst.ParamW = matcolparam + 1;//signal to use box transform
                    boxes.Add(inst);
                }
                else if (p is Rsc7BoundPolygonCylinder pcyl)
                {
                    var v1 = pcyl.Vertex1;
                    var v2 = pcyl.Vertex2;
                    var t = v1;
                    var a = (v2 - v1);
                    var h = a.Length();
                    var y = Vector3.Normalize(a);
                    var x = Vector3.Normalize(y.GetPerpVec());
                    var z = Vector3.Normalize(Vector3.Cross(x, y));
                    var r = pcyl.cylinderRadius;
                    inst.Matrix = new Matrix3x4(new Vector4(x, t.X), new Vector4(y, t.Y), new Vector4(z, t.Z));
                    inst.ParamX = r;
                    inst.ParamY = h;
                    inst.ParamZ = 0;
                    inst.ParamW = matcolparam + 4;//signal to use cylinder transform
                    cylinders.Add(inst);
                }
            }
            if ((verts.Count > 0) && (indsl.Count > 0))
            {
                PartMesh = Shape.Create("BoundGeometry", verts.ToArray(), indsl.ToArray());
            }
            else
            {
                ColliderType = ColliderType.None;
            }


            void addInstChild(ColliderType shape, List<ModelBatchInstance> instances)
            {
                var size = Vector3.One;
                switch (shape)
                {
                    case ColliderType.Capsule:
                    case ColliderType.Cylinder:
                        size = new Vector3(1, 0, 1); 
                        break;
                }
                var part = new Collider(shape) { PartSize = size };
                part.PartInstances = instances.ToArray();
                part.UpdateBounds();
                children.Add(part);
            }

            if (spheres.Count > 0) addInstChild(ColliderType.Sphere, spheres);
            if (capsules.Count > 0) addInstChild(ColliderType.Capsule, capsules);
            if (boxes.Count > 0) addInstChild(ColliderType.Box, boxes);
            if (cylinders.Count > 0) addInstChild(ColliderType.Cylinder, cylinders);

            if (children.Count > 0)
            {
                PartChildren = children.ToArray();
            }

            UpdateBounds();
        }


    }
    [TC(typeof(EXP))] public class Rsc7BoundBVH : Rsc7BoundGeometry
    {
        public override ulong BlockLength => 336;

        public Rsc7Ptr<Rsc7BVH> BVH { get; set; }
        public ulong Unknown_138h { get; set; } // 0x0000000000000000
        public ushort Unknown_140h { get; set; } = 0xFFFF; // 0xFFFF
        public ushort Unknown_142h { get; set; } // 0x0000
        public uint Unknown_144h { get; set; } // 0x00000000
        public ulong Unknown_148h { get; set; } // 0x0000000000000000

        public Rsc7BoundBVH() : base(Rsc7BoundsType.GeometryBVH) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            BVH = reader.ReadPtrPtr<Rsc7BVH>();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadUInt16();
            Unknown_142h = reader.ReadUInt16();
            Unknown_144h = reader.ReadUInt32();
            Unknown_148h = reader.ReadUInt64();

            if (BVH.Position > 65535)
            {
                BVH = reader.ReadPtrItem(BVH);

                //var cap = BVH.Item.Nodes.EntriesCount;//how to calc this?
                //var diff = BVH.Item.Nodes.EntriesCapacity - cap;
                //switch (diff)
                //{
                //    case 0:
                //    case 1:
                //    case 2:
                //        break;
                //    default:
                //        break;//no hit
                //}

            }
            else
            {
                //this can happen in some ydr's for some reason
            }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            BuildBVH(false);
            base.Write(writer);
            writer.WritePtr(BVH);
            writer.WriteUInt64(Unknown_138h);
            writer.WriteUInt16(Unknown_140h);
            writer.WriteUInt16(Unknown_142h);
            writer.WriteUInt32(Unknown_144h);
            writer.WriteUInt64(Unknown_148h);
        }



        public void BuildBVH(bool updateParent = true)
        {
            if ((Polygons?.Length ?? 0) <= 0) //in some des_ drawables?
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc7Ptr<Rsc7BVH>(); //Position = BVH.Position
                return;
            }
            if (BVH.Item != null)
            {
                //var tnodes = BVHBuilder.Unbuild(BVH.Item);
            }

            var items = new List<Rsc7BVHBuilderItem>();
            var margin = new Vector3(Margin);
            for (int i = 0; i < Polygons.Length; i++)
            {
                var poly = Polygons[i];
                if (poly != null)
                {
                    var it = new Rsc7BVHBuilderItem();
                    it.Min = poly.BoxMin - margin;
                    it.Max = poly.BoxMax + margin;
                    it.Index = i;
                    it.Polygon = poly;
                    items.Add(it);
                }
            }

            var bvh = Rsc7BVHBuilder.Build(items, 4); //geometries have BVH item threshold of 4

            var newpolys = new Rsc7BoundPolygon[items.Count];
            var newpolymats = new byte[items.Count];
            var itemlookup = new short[items.Count];
            var oldpolymats = PolygonMaterialIndices.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var poly = items[i]?.Polygon;
                if (poly != null)
                {
                    if (poly.Index < itemlookup.Length)
                    {
                        itemlookup[poly.Index] = (short)i;
                    }
                    else
                    { }//shouldn't happen
                }
                else
                { }//shouldn't happen
            }
            for (int i = 0; i < items.Count; i++)
            {
                var poly = items[i]?.Polygon;
                if (poly != null)
                {
                    newpolys[i] = poly;
                    newpolymats[i] = (poly.Index < oldpolymats.Length) ? oldpolymats[poly.Index] : (byte)0;//is this necessary?
                    poly.Index = i;
                    if (poly is Rsc7BoundPolygonTriangle ptri)
                    {
                        ptri.edgeIndex1 = ((ptri.edgeIndex1 >= 0) && (ptri.edgeIndex1 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex1] : (short)-1;
                        ptri.edgeIndex2 = ((ptri.edgeIndex2 >= 0) && (ptri.edgeIndex2 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex2] : (short)-1;
                        ptri.edgeIndex3 = ((ptri.edgeIndex3 >= 0) && (ptri.edgeIndex3 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex3] : (short)-1;
                    }
                }
            }
            Polygons = newpolys;
            PolygonMaterialIndices = new(newpolymats);

            BoxMin = bvh.BoundingBoxMin.XYZ();
            BoxMax = bvh.BoundingBoxMax.XYZ();
            BoxCenter = bvh.BoundingBoxCenter.XYZ();
            SphereCenter = BoxCenter;
            SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new(bvh);

            if (updateParent && (Parent != null)) //only update parent when live editing in world view!
            {
                Parent.BuildBVH();
            }
        }


    }
    [TC(typeof(EXP))] public class Rsc7BoundComposite : Rsc7Bounds
    {
        public override ulong BlockLength => 176;

        public Rsc7RawPtrArr<Rsc7Bounds> Bounds { get; set; }
        public Rsc7RawArr<Matrix4x4> CurrentMatrices { get; set; }
        public Rsc7RawArr<Matrix4x4> LastMatrices { get; set; }
        public Rsc7RawArr<BoundingBox4> LocalBoxMinMaxs { get; set; }
        public Rsc7RawArr<Rsc7BoundCompositeChildrenFlags> TypeAndIncludeFlags { get; set; }
        public Rsc7RawArr<Rsc7BoundCompositeChildrenFlags> OwnedTypeAndIncludeFlags { get; set; }
        public ushort MaxNumBounds { get; set; }
        public ushort NumBounds { get; set; }
        public uint Unknown_A4h { get; set; } // 0x00000000
        public Rsc7Ptr<Rsc7BVH> BVH { get; set; }

        public Rsc7Bounds[] ChildrenArr { get => Bounds.Items; }//this is just for the property grid..

        public Rsc7BoundComposite() : base(Rsc7BoundsType.Composite) { }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            Bounds = reader.ReadRawPtrArrPtr<Rsc7Bounds>();
            CurrentMatrices = reader.ReadRawArrPtr<Matrix4x4>();
            LastMatrices = reader.ReadRawArrPtr<Matrix4x4>();
            LocalBoxMinMaxs = reader.ReadRawArrPtr<BoundingBox4>();
            TypeAndIncludeFlags = reader.ReadRawArrPtr<Rsc7BoundCompositeChildrenFlags>();
            OwnedTypeAndIncludeFlags = reader.ReadRawArrPtr<Rsc7BoundCompositeChildrenFlags>();
            MaxNumBounds = reader.ReadUInt16();
            NumBounds = reader.ReadUInt16();
            Unknown_A4h = reader.ReadUInt32();
            BVH = reader.ReadPtr<Rsc7BVH>();


            Bounds = reader.ReadRawPtrArrItems(Bounds, MaxNumBounds, Create);
            CurrentMatrices = reader.ReadRawArrItems(CurrentMatrices, MaxNumBounds);
            LastMatrices = reader.ReadRawArrItems(LastMatrices, MaxNumBounds);
            LocalBoxMinMaxs = reader.ReadRawArrItems(LocalBoxMinMaxs, MaxNumBounds);
            TypeAndIncludeFlags = reader.ReadRawArrItems(TypeAndIncludeFlags, MaxNumBounds);
            OwnedTypeAndIncludeFlags = reader.ReadRawArrItems(OwnedTypeAndIncludeFlags, MaxNumBounds);



            var childTransforms = CurrentMatrices.Items ?? LastMatrices.Items;
            var childFlags1 = TypeAndIncludeFlags.Items;
            var childFlags2 = OwnedTypeAndIncludeFlags.Items;
            var children = Bounds.Items;
            if (children != null)
            {
                for (int i = 0; i < children.Length; i++)
                {
                    var child = children[i];
                    if (child != null)
                    {
                        child.Parent = this;

                        var xform = ((childTransforms != null) && (i < childTransforms.Length)) ? childTransforms[i] : Matrix4x4.Identity;
                        //xform.Row4(Vector4.UnitW);
                        xform.M44 = 1.0f;
                        child.Transform = xform;
                        child.TransformInv = Matrix4x4Ext.Invert(xform);
                        child.CompositeFlags1 = ((childFlags1 != null) && (i < childFlags1.Length)) ? childFlags1[i] : new Rsc7BoundCompositeChildrenFlags();
                        child.CompositeFlags2 = ((childFlags2 != null) && (i < childFlags2.Length)) ? childFlags2[i] : new Rsc7BoundCompositeChildrenFlags();

                        //if ((child.CompositeFlags1.Flags1 != child.CompositeFlags2.Flags1) || (child.CompositeFlags1.Flags2 != child.CompositeFlags2.Flags2))
                        //{ } //no hits

                        child.PartTransform = new Matrix3x4(xform);
                    }
                }
            }



            PartChildren = children;
            UpdateBounds();



            #region RESEARCH
            ////if (BVH != null)
            ////{
            ////    var cap = Math.Max(BVH.Nodes.EntriesCount + 2, ChildrenCount1 * 2 + 1);
            ////    var diff = BVH.Nodes.EntriesCapacity - cap;
            ////    if (diff != 0)
            ////    { }//no hit
            ////}
            //if (ChildrenTransformation1 != null)
            //{
            //    foreach (var m in ChildrenTransformation1)
            //    {
            //        switch (m.Flags1)
            //        {
            //            case 0:
            //            case 0x7f800001: //only in yft's!
            //            case 0x80000000: //only in yft's! = -0
            //                break;
            //            default:
            //                break;//no hit
            //        }
            //        switch (m.Flags2)
            //        {
            //            case 1:
            //            case 0: //only in yft's!
            //            case 0x7f800001: //only in yft's!
            //            case 0x80000000: //only in yft's! = -0
            //                break;
            //            default:
            //                break;//no hit
            //        }
            //        switch (m.Flags3)
            //        {
            //            case 1:
            //            case 0: //only in yft's!
            //            case 0x7f800001: //only in yft's!
            //            case 0x80000000: //only in yft's! = -0
            //                break;
            //            default:
            //                break;//no hit
            //        }
            //        switch (m.Flags4)
            //        {
            //            case 0:
            //            case 0x7f800001: //only in yft's!
            //            case 0x42f9c6a4: //only in yft!  = 124.888f
            //            case 0x42f94c3a: //only in yft!  = 124.649f
            //            case 0x42f33400: //only in yft!  = 121.602f
            //            case 0x42f4793c: //only in yft!  = 122.237f
            //            case 0x42f2d6a2: //only in yft!  = 121.419f
            //            case 0x42eca103:
            //            case 0x42ede882:
            //            case 0x42e6ec74:
            //            case 0x42e26655:
            //            case 0x42e2ac9e:
            //            case 0x42eb1c90:
            //            case 0x4474bd4d:
            //            case 0x433b2027:
            //                break;
            //            default:
            //                break;//+ more! in yft's! it really seems like a float...
            //        }
            //    }
            //}


            //if ((ChildrenTransformation1 != null) && (ChildrenTransformation2 != null))
            //{
            //    //if (ChildrenTransformation1.Length != ChildrenTransformation2.Length)
            //    //{ }//no hits
            //    //else
            //    //{
            //    //    for (int i = 0; i < ChildrenTransformation1.Length; i++)
            //    //    {
            //    //        if (ChildrenTransformation1[i] != ChildrenTransformation2[i])
            //    //        { }//no hits
            //    //    }
            //    //}
            //}
            //else
            //{ }//no hits
            //if (ChildrenFlags1 != null)
            //{ }
            //else
            //{ }//some props ydr's
            //if (ChildrenFlags2 != null)
            //{ }
            //else
            //{ }//some props ydr's
            #endregion
        }
        public override void Write(Rsc7DataWriter writer)
        {
            UpdateStuffBeforeSaving();

            base.Write(writer);

            writer.WriteRawPtrArr(Bounds);
            writer.WriteRawArrPtr(CurrentMatrices);
            writer.WriteRawArrPtr(LastMatrices);
            writer.WriteRawArrPtr(LocalBoxMinMaxs);
            writer.WriteRawArrPtr(TypeAndIncludeFlags);
            writer.WriteRawArrPtr(OwnedTypeAndIncludeFlags);
            writer.WriteUInt16(MaxNumBounds);
            writer.WriteUInt16(NumBounds);
            writer.WriteUInt32(Unknown_A4h);
            writer.WritePtr(BVH);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Bounds = new(reader.ReadNodeArray("Bounds", Create));
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteNodeArray("Bounds", Bounds.Items);
        }

        public void UpdateStuffBeforeSaving()
        {
            MaxNumBounds = (ushort)(Bounds.Items?.Length ?? 0);
            NumBounds = MaxNumBounds;

            UpdateChildrenFlags();
            UpdateChildrenTransformations();
            BuildBVH();
        }

        public void BuildBVH()
        {

            var children = Bounds.Items;
            if (children == null)
            {
                BVH = new Rsc7Ptr<Rsc7BVH>();
                return;
            }
            if (children.Length <= 5) //composites only get BVHs if they have 6 or more children.
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc7Ptr<Rsc7BVH>();
                return;
            }
            if (BVH.Item != null)
            {
                //var tnodes = BVHBuilder.Unbuild(BVH.Item);
            }
            else
            {
                ////why are we here? yft's hit this... (and when loading XML!)
                //if (!(Owner is FragPhysicsLOD) && !(Owner is FragPhysArchetype) && !(Owner is VerletCloth))
                //{ }
            }
            //if (Owner is FragPhysArchetype fpa) //############## TODO: reinstate for fragments
            //{
            //    if (fpa == fpa.Owner?.Archetype2) //for destroyed yft archetype, don't use a BVH.
            //    {
            //        BVH = new Rsc7Ptr<Rsc7BVH>();
            //        return;
            //    }
            //}

            var items = new List<Rsc7BVHBuilderItem>();
            for (int i = 0; i < children.Length; i++)
            {
                var child = children[i];
                if (child != null)
                {
                    var cbox = new BoundingBox(child.BoxMin, child.BoxMax);
                    var tcbox = cbox.Transform(child.PartTransform.To4x4());
                    var it = new Rsc7BVHBuilderItem();
                    it.Min = tcbox.Minimum;
                    it.Max = tcbox.Maximum;
                    it.Index = i;
                    it.Bounds = child;
                    items.Add(it);
                }
                else
                {
                    items.Add(null);//items need to have correct count to set the correct capacity for the BVH!
                }
            }

            var bvh = Rsc7BVHBuilder.Build(items, 1); //composites have BVH item threshold of 1

            BoxMin = bvh.BoundingBoxMin.XYZ();
            BoxMax = bvh.BoundingBoxMax.XYZ();
            BoxCenter = bvh.BoundingBoxCenter.XYZ();
            SphereCenter = BoxCenter;
            SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new Rsc7Ptr<Rsc7BVH>() { Item = bvh };

        }

        public void UpdateChildrenFlags()
        {
            var children = Bounds.Items;
            if (children == null)
            {
                TypeAndIncludeFlags = new();
                OwnedTypeAndIncludeFlags = new();
                return;
            }
            if (OwnerIsFragment)//don't use flags in fragments
            {
                TypeAndIncludeFlags = new();
                OwnedTypeAndIncludeFlags = new();
                return;
            }

            var cf1 = new List<Rsc7BoundCompositeChildrenFlags>();
            var cf2 = new List<Rsc7BoundCompositeChildrenFlags>();

            foreach (var child in children)
            {
                var f1 = new Rsc7BoundCompositeChildrenFlags();
                var f2 = new Rsc7BoundCompositeChildrenFlags();
                if (child != null)
                {
                    f1 = child.CompositeFlags1;
                    f2 = child.CompositeFlags2;
                }
                cf1.Add(f1);
                cf2.Add(f2);
            }

            TypeAndIncludeFlags = new(cf1.ToArray());
            OwnedTypeAndIncludeFlags = new(cf2.ToArray());
        }

        public void UpdateChildrenBounds()
        {
            var children = Bounds.Items;
            if (children == null)
            {
                LocalBoxMinMaxs = new();
                return;
            }

            var cbl = new List<BoundingBox4>();
            foreach (var child in children)
            {
                var aabb = new BoundingBox4();
                if (child != null)
                {
                    aabb.Min = new Vector4(child.BoxMin, float.Epsilon);
                    aabb.Max = new Vector4(child.BoxMax, child.Margin);
                }
                cbl.Add(aabb);
            }

            LocalBoxMinMaxs = new(cbl.ToArray());

        }

        public void UpdateChildrenTransformations()
        {
            var children = Bounds.Items;
            if (children == null)
            {
                CurrentMatrices = new();
                LastMatrices = new();
                return;
            }

            var ct1 = new List<Matrix4x4>();
            foreach (var child in children)
            {
                var m = Matrix4x4.Identity;
                if (child != null)
                {
                    m = child.Transform;// new Matrix(child.Transform);
                }

                //if (OwnerIsFragment)//TODO: check is this is really needed!
                //{
                //    m.Flags1 = 0x7f800001;
                //    m.Flags2 = 0x7f800001;
                //    m.Flags3 = 0x7f800001;
                //    m.Flags4 = 0x7f800001;
                //}
                //else
                //{
                //    //m.Column4 = new Vector4(0.0f, float.Epsilon, float.Epsilon, 0.0f);//is this right? TODO: check!
                //    m.Flags1 = 0;
                //    m.Flags2 = 1;
                //    m.Flags3 = 1;
                //    m.Flags4 = 0;
                //}

                ct1.Add(m);
            }

            CurrentMatrices = new(ct1.ToArray());
            LastMatrices = new(); //TODO: does this need to be set???

        }


    }
    [TC(typeof(EXP))] public struct Rsc7BoundCompositeChildrenFlags
    {
        public Rsc7BoundCompositeFlags TypeFlags { get; set; } //type(s) for this object
        public Rsc7BoundCompositeFlags IncludeFlags { get; set; } //what type(s) this object can collide with
        public override string ToString()
        {
            return TypeFlags.ToString() + ", " + IncludeFlags.ToString();
        }
    }
    [Flags] public enum Rsc7BoundCompositeFlags : uint
    {
        NONE = 0u,
        UNKNOWN = 1u,
        MAP_WEAPON = 1u << 1,
        MAP_DYNAMIC = 1u << 2,
        MAP_ANIMAL = 1u << 3,
        MAP_COVER = 1u << 4,
        MAP_VEHICLE = 1u << 5,
        VEHICLE_NOT_BVH = 1u << 6,
        VEHICLE_BVH = 1u << 7,
        VEHICLE_BOX = 1u << 8,
        PED = 1u << 9,
        RAGDOLL = 1u << 10,
        ANIMAL = 1u << 11,
        ANIMAL_RAGDOLL = 1u << 12,
        OBJECT = 1u << 13,
        OBJECT_ENV_CLOTH = 1u << 14,
        PLANT = 1u << 15,
        PROJECTILE = 1u << 16,
        EXPLOSION = 1u << 17,
        PICKUP = 1u << 18,
        FOLIAGE = 1u << 19,
        FORKLIFT_FORKS = 1u << 20,
        TEST_WEAPON = 1u << 21,
        TEST_CAMERA = 1u << 22,
        TEST_AI = 1u << 23,
        TEST_SCRIPT = 1u << 24,
        TEST_VEHICLE_WHEEL = 1u << 25,
        GLASS = 1u << 26,
        MAP_RIVER = 1u << 27,
        SMOKE = 1u << 28,
        UNSMASHED = 1u << 29,
        MAP_STAIRS = 1u << 30,
        MAP_DEEP_SURFACE = 1u << 31,
    }



    public enum Rsc7BoundPolygonType : byte
    {
        Triangle = 0,
        Sphere = 1,
        Capsule = 2,
        Box = 3,
        Cylinder = 4,
    }
    [TC(typeof(EXP))] public abstract class Rsc7BoundPolygon
    {
        public Rsc7BoundPolygonType Type { get; set; }
        public Rsc7BoundGeometry Owner { get; set; } //for browsing/editing convenience
        public Rsc7BoundMaterial Material
        {
            get
            {
                return Owner?.GetMaterialByIndex(MaterialIndex) ?? new Rsc7BoundMaterial();
            }
        }
        public int MaterialIndex { get; set; }
        public Vector3[] VertexPositions
        {
            get
            {
                var inds = VertexIndices;
                var va = new Vector3[inds.Length];
                if (Owner != null)
                {
                    for (int i = 0; i < inds.Length; i++)
                    {
                        va[i] = Owner.GetVertexPos(inds[i]);
                    }
                }
                return va;
            }
            set
            {
                if (value == null) return;
                var inds = VertexIndices;
                if (Owner != null)
                {
                    var imax = Math.Min(inds.Length, value.Length);
                    for (int i = 0; i < imax; i++)
                    {
                        Owner.SetVertexPos(inds[i], value[i]);
                    }
                }
            }
        }
        public int Index { get; set; } //for editing convenience, not stored
        public abstract Vector3 BoxMin { get; }
        public abstract Vector3 BoxMax { get; }
        public abstract Vector3 Scale { get; set; }
        public abstract Vector3 Position { get; set; }
        public abstract Quaternion Orientation { get; set; }
        public abstract int[] VertexIndices { get; set; }
        public abstract void Read(BinaryReader br);
        public abstract void Write(BinaryWriter bw);
        public override string ToString()
        {
            return Type.ToString();
        }
        public virtual string Title
        {
            get
            {
                return Type.ToString() + " " + Index.ToString();
            }
        }
        public abstract string MetaString { get; }
        public abstract void SetMetaString(string[] parts);

        public static Rsc7BoundPolygon Create(Rsc7BoundPolygonType type)
        {
            Rsc7BoundPolygon p = null;
            switch (type)
            {
                case Rsc7BoundPolygonType.Triangle:
                    p = new Rsc7BoundPolygonTriangle();
                    break;
                case Rsc7BoundPolygonType.Sphere:
                    p = new Rsc7BoundPolygonSphere();
                    break;
                case Rsc7BoundPolygonType.Capsule:
                    p = new Rsc7BoundPolygonCapsule();
                    break;
                case Rsc7BoundPolygonType.Box:
                    p = new Rsc7BoundPolygonBox();
                    break;
                case Rsc7BoundPolygonType.Cylinder:
                    p = new Rsc7BoundPolygonCylinder();
                    break;
                default:
                    break;
            }
            return p;
        }

        public static Rsc7BoundPolygon Create(string metaString, Rsc7BoundGeometry owner, int index)
        {
            if (string.IsNullOrEmpty(metaString)) return null;
            var parts = metaString.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length < 2) return null;
            var type = parts[0];
            int.TryParse(parts[1], out var matInd);

            Rsc7BoundPolygon p = null;
            switch (type)
            {
                case "Box":
                    p = new Rsc7BoundPolygonBox();
                    break;
                case "Sph":
                    p = new Rsc7BoundPolygonSphere();
                    break;
                case "Cap":
                    p = new Rsc7BoundPolygonCapsule();
                    break;
                case "Cyl":
                    p = new Rsc7BoundPolygonCylinder();
                    break;
                case "Tri":
                    p = new Rsc7BoundPolygonTriangle();
                    break;
            }
            if (p != null)
            {
                p.Owner = owner;
                p.Index = index;
                p.MaterialIndex = matInd;
                p.SetMetaString(parts);
            }
            return p;
        }

    }
    [TC(typeof(EXP))] public class Rsc7BoundPolygonTriangle : Rsc7BoundPolygon
    {
        public float triArea { get; set; }
        public ushort triIndex1 { get; set; }
        public ushort triIndex2 { get; set; }
        public ushort triIndex3 { get; set; }
        public short edgeIndex1 { get; set; }
        public short edgeIndex2 { get; set; }
        public short edgeIndex3 { get; set; }

        public int vertIndex1 { get { return (triIndex1 & 0x7FFF); } set { triIndex1 = (ushort)((value & 0x7FFF) + (vertFlag1 ? 0x8000 : 0)); } }
        public int vertIndex2 { get { return (triIndex2 & 0x7FFF); } set { triIndex2 = (ushort)((value & 0x7FFF) + (vertFlag2 ? 0x8000 : 0)); } }
        public int vertIndex3 { get { return (triIndex3 & 0x7FFF); } set { triIndex3 = (ushort)((value & 0x7FFF) + (vertFlag3 ? 0x8000 : 0)); } }
        public bool vertFlag1 { get { return (triIndex1 & 0x8000) > 0; } set { triIndex1 = (ushort)(vertIndex1 + (value ? 0x8000 : 0)); } }
        public bool vertFlag2 { get { return (triIndex2 & 0x8000) > 0; } set { triIndex2 = (ushort)(vertIndex2 + (value ? 0x8000 : 0)); } }
        public bool vertFlag3 { get { return (triIndex3 & 0x8000) > 0; } set { triIndex3 = (ushort)(vertIndex3 + (value ? 0x8000 : 0)); } }

        public Vector3 Vertex1
        {
            get { return (Owner != null) ? Owner.GetVertexPos(vertIndex1) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(vertIndex1, value); }
        }
        public Vector3 Vertex2
        {
            get { return (Owner != null) ? Owner.GetVertexPos(vertIndex2) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(vertIndex2, value); }
        }
        public Vector3 Vertex3
        {
            get { return (Owner != null) ? Owner.GetVertexPos(vertIndex3) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(vertIndex3, value); }
        }

        public override Vector3 BoxMin
        {
            get
            {
                return Vector3.Min(Vector3.Min(Vertex1, Vertex2), Vertex3);
            }
        }
        public override Vector3 BoxMax
        {
            get
            {
                return Vector3.Max(Vector3.Max(Vertex1, Vertex2), Vertex3);
            }
        }
        public override Vector3 Scale
        {
            get
            {
                if (ScaleCached.HasValue) return ScaleCached.Value;
                ScaleCached = Vector3.One;
                return Vector3.One;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var cen = (v1 + v2 + v3) * (1.0f / 3.0f);
                var trans = value / Scale;
                var ori = Orientation;
                var orinv = Quaternion.Inverse(ori);
                Vertex1 = cen + ori.Multiply(trans * orinv.Multiply(v1 - cen));
                Vertex2 = cen + ori.Multiply(trans * orinv.Multiply(v2 - cen));
                Vertex3 = cen + ori.Multiply(trans * orinv.Multiply(v3 - cen));
                ScaleCached = value;
            }
        }
        public override Vector3 Position
        {
            get
            {
                return (Vertex1 + Vertex2 + Vertex3) * (1.0f / 3.0f);
            }
            set
            {
                var offset = value - Position;
                Vertex1 += offset;
                Vertex2 += offset;
                Vertex3 += offset;
            }
        }
        public override Quaternion Orientation
        {
            get
            {
                if (OrientationCached.HasValue) return OrientationCached.Value;
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var dir = v2 - v1;
                var side = Vector3.Cross((v3 - v1), dir);
                var up = Vector3.Normalize(Vector3.Cross(dir, side));
                var ori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, side, up));
                OrientationCached = ori;
                return ori;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var cen = (v1 + v2 + v3) * (1.0f / 3.0f);
                var trans = value * Quaternion.Inverse(Orientation);
                Vertex1 = cen + trans.Multiply(v1 - cen);
                Vertex2 = cen + trans.Multiply(v2 - cen);
                Vertex3 = cen + trans.Multiply(v3 - cen);
                OrientationCached = value;
            }
        }
        private Quaternion? OrientationCached;
        private Vector3? ScaleCached;

        public override int[] VertexIndices
        {
            get
            {
                return new[] { vertIndex1, vertIndex2, vertIndex3 };
            }
            set
            {
                if (value?.Length >= 3)
                {
                    vertIndex1 = value[0];
                    vertIndex2 = value[1];
                    vertIndex3 = value[2];
                }
            }
        }

        public void SetEdgeIndex(int edgeid, short polyindex)
        {
            switch (edgeid)
            {
                case 1:
                    if (edgeIndex1 != polyindex)
                    { }
                    edgeIndex1 = polyindex;
                    break;
                case 2:
                    if (edgeIndex2 != polyindex)
                    { }
                    edgeIndex2 = polyindex;
                    break;
                case 3:
                    if (edgeIndex3 != polyindex)
                    { }
                    edgeIndex3 = polyindex;
                    break;
                default:
                    break;
            }
        }

        public Rsc7BoundPolygonTriangle()
        {
            Type = Rsc7BoundPolygonType.Triangle;
        }
        public override void Read(BinaryReader br)
        {
            triArea = br.ReadSingle();
            triIndex1 = br.ReadUInt16();
            triIndex2 = br.ReadUInt16();
            triIndex3 = br.ReadUInt16();
            edgeIndex1 = br.ReadInt16();
            edgeIndex2 = br.ReadInt16();
            edgeIndex3 = br.ReadInt16();
        }
        public override void Write(BinaryWriter bw)
        {
            bw.Write(triArea);
            bw.Write(triIndex1);
            bw.Write(triIndex2);
            bw.Write(triIndex3);
            bw.Write(edgeIndex1);
            bw.Write(edgeIndex2);
            bw.Write(edgeIndex3);
        }
        public override string ToString()
        {
            return base.ToString() + ": " + vertIndex1.ToString() + ", " + vertIndex2.ToString() + ", " + vertIndex3.ToString();
        }
        public override string MetaString => $"Tri {MaterialIndex} {vertIndex1} {vertIndex2} {vertIndex3} {vertFlag1} {vertFlag2} {vertFlag3}";
        public override void SetMetaString(string[] parts)
        {
            if (parts.Length >= 8)
            {
                ushort.TryParse(parts[2], out var index1);
                ushort.TryParse(parts[3], out var index2);
                ushort.TryParse(parts[4], out var index3);
                bool.TryParse(parts[5], out var f1);
                bool.TryParse(parts[6], out var f2);
                bool.TryParse(parts[7], out var f3);
                vertIndex1 = index1;
                vertIndex2 = index2;
                vertIndex3 = index3;
                vertFlag1 = f1;
                vertFlag2 = f2;
                vertFlag3 = f3;
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundPolygonSphere : Rsc7BoundPolygon
    {
        public ushort sphereType { get; set; }
        public ushort sphereIndex { get; set; }
        public float sphereRadius { get; set; }
        public uint unused0 { get; set; }
        public uint unused1 { get; set; }

        public override Vector3 BoxMin
        {
            get
            {
                return Position - new Vector3(sphereRadius);
            }
        }
        public override Vector3 BoxMax
        {
            get
            {
                return Position + new Vector3(sphereRadius);
            }
        }
        public override Vector3 Scale
        {
            get
            {
                return new Vector3(sphereRadius);
            }
            set
            {
                sphereRadius = value.X;
            }
        }
        public override Vector3 Position
        {
            get { return (Owner != null) ? Owner.GetVertexPos(sphereIndex) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(sphereIndex, value); }
        }
        public override Quaternion Orientation
        {
            get
            {
                return Quaternion.Identity;
            }
            set
            {
            }
        }

        public override int[] VertexIndices
        {
            get
            {
                return new[] { (int)sphereIndex };
            }
            set
            {
                if (value?.Length >= 1)
                {
                    sphereIndex = (ushort)value[0];
                }
            }
        }

        public Rsc7BoundPolygonSphere()
        {
            Type = Rsc7BoundPolygonType.Sphere;
        }
        public override void Read(BinaryReader br)
        {
            sphereType = br.ReadUInt16();
            sphereIndex = br.ReadUInt16();
            sphereRadius = br.ReadSingle();
            unused0 = br.ReadUInt32();
            unused1 = br.ReadUInt32();
        }
        public override void Write(BinaryWriter bw)
        {
            bw.Write(sphereType);
            bw.Write(sphereIndex);
            bw.Write(sphereRadius);
            bw.Write(unused0);
            bw.Write(unused1);
        }
        public override string ToString()
        {
            return base.ToString() + ": " + sphereIndex.ToString() + ", " + sphereRadius.ToString();
        }
        public override string MetaString => $"Sph {MaterialIndex} {sphereIndex} {FloatUtil.ToString(sphereRadius)}";
        public override void SetMetaString(string[] parts)
        {
            if (parts.Length >= 4)
            {
                ushort.TryParse(parts[2], out var index);
                FloatUtil.TryParse(parts[3], out var radius);
                sphereIndex = index;
                sphereRadius = radius;
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundPolygonCapsule : Rsc7BoundPolygon
    {
        public ushort capsuleType { get; set; }
        public ushort capsuleIndex1 { get; set; }
        public float capsuleRadius { get; set; }
        public ushort capsuleIndex2 { get; set; }
        public ushort unused0 { get; set; }
        public uint unused1 { get; set; }

        public Vector3 Vertex1
        {
            get { return (Owner != null) ? Owner.GetVertexPos(capsuleIndex1) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(capsuleIndex1, value); }
        }
        public Vector3 Vertex2
        {
            get { return (Owner != null) ? Owner.GetVertexPos(capsuleIndex2) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(capsuleIndex2, value); }
        }

        public override Vector3 BoxMin
        {
            get
            {
                return Vector3.Min(Vertex1, Vertex2) - new Vector3(capsuleRadius);
            }
        }
        public override Vector3 BoxMax
        {
            get
            {
                return Vector3.Max(Vertex1, Vertex2) + new Vector3(capsuleRadius);
            }
        }
        public override Vector3 Scale
        {
            get
            {
                if (ScaleCached.HasValue) return ScaleCached.Value;
                ScaleCached = Vector3.One;
                return Vector3.One;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var cen = (v1 + v2) * 0.5f;
                var trans = value / Scale;
                var ori = Orientation;
                var orinv = Quaternion.Inverse(ori);
                Vertex1 = cen + ori.Multiply(trans * orinv.Multiply(v1 - cen));
                Vertex2 = cen + ori.Multiply(trans * orinv.Multiply(v2 - cen));
                capsuleRadius = trans.X * capsuleRadius;
                ScaleCached = value;
            }
        }
        public override Vector3 Position
        {
            get
            {
                return (Vertex1 + Vertex2) * 0.5f;
            }
            set
            {
                var offset = value - Position;
                Vertex1 += offset;
                Vertex2 += offset;
            }
        }
        public override Quaternion Orientation
        {
            get
            {
                if (OrientationCached.HasValue) return OrientationCached.Value;
                var v1 = Vertex1;
                var v2 = Vertex2;
                var dir = v2 - v1;
                var up = Vector3.Normalize(dir.GetPerpVec());
                var ori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, dir, up));
                OrientationCached = ori;
                return ori;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var cen = (v1 + v2) * 0.5f;
                var trans = value * Quaternion.Inverse(Orientation);
                Vertex1 = cen + trans.Multiply(v1 - cen);
                Vertex2 = cen + trans.Multiply(v2 - cen);
                OrientationCached = value;
            }
        }
        private Quaternion? OrientationCached;
        private Vector3? ScaleCached;

        public override int[] VertexIndices
        {
            get
            {
                return new[] { (int)capsuleIndex1, (int)capsuleIndex2 };
            }
            set
            {
                if (value?.Length >= 2)
                {
                    capsuleIndex1 = (ushort)value[0];
                    capsuleIndex2 = (ushort)value[1];
                }
            }
        }

        public Rsc7BoundPolygonCapsule()
        {
            Type = Rsc7BoundPolygonType.Capsule;
        }
        public override void Read(BinaryReader br)
        {
            capsuleType = br.ReadUInt16();
            capsuleIndex1 = br.ReadUInt16();
            capsuleRadius = br.ReadSingle();
            capsuleIndex2 = br.ReadUInt16();
            unused0 = br.ReadUInt16();
            unused1 = br.ReadUInt32();
        }
        public override void Write(BinaryWriter bw)
        {
            bw.Write(capsuleType);
            bw.Write(capsuleIndex1);
            bw.Write(capsuleRadius);
            bw.Write(capsuleIndex2);
            bw.Write(unused0);
            bw.Write(unused1);
        }
        public override string ToString()
        {
            return base.ToString() + ": " + capsuleIndex1.ToString() + ", " + capsuleIndex2.ToString() + ", " + capsuleRadius.ToString();
        }
        public override string MetaString => $"Cap {MaterialIndex} {capsuleIndex1} {capsuleIndex2} {FloatUtil.ToString(capsuleRadius)}";
        public override void SetMetaString(string[] parts)
        {
            if (parts.Length >= 5)
            {
                ushort.TryParse(parts[2], out var index1);
                ushort.TryParse(parts[3], out var index2);
                FloatUtil.TryParse(parts[4], out var radius);
                capsuleIndex1 = index1;
                capsuleIndex2 = index2;
                capsuleRadius = radius;
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundPolygonBox : Rsc7BoundPolygon
    {
        public uint boxType { get; set; }
        public short boxIndex1 { get; set; }
        public short boxIndex2 { get; set; }
        public short boxIndex3 { get; set; }
        public short boxIndex4 { get; set; }
        public uint unused0 { get; set; }

        public Vector3 Vertex1
        {
            get { return (Owner != null) ? Owner.GetVertexPos(boxIndex1) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(boxIndex1, value); }
        }
        public Vector3 Vertex2
        {
            get { return (Owner != null) ? Owner.GetVertexPos(boxIndex2) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(boxIndex2, value); }
        }
        public Vector3 Vertex3
        {
            get { return (Owner != null) ? Owner.GetVertexPos(boxIndex3) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(boxIndex3, value); }
        }
        public Vector3 Vertex4
        {
            get { return (Owner != null) ? Owner.GetVertexPos(boxIndex4) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(boxIndex4, value); }
        }

        public override Vector3 BoxMin
        {
            get
            {
                return Vector3.Min(Vector3.Min(Vector3.Min(Vertex1, Vertex2), Vertex3), Vertex4);
            }
        }
        public override Vector3 BoxMax
        {
            get
            {
                return Vector3.Max(Vector3.Max(Vector3.Max(Vertex1, Vertex2), Vertex3), Vertex4);
            }
        }
        public override Vector3 Scale
        {
            get
            {
                if (ScaleCached.HasValue) return ScaleCached.Value;
                ScaleCached = Vector3.One;
                return Vector3.One;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var v4 = Vertex4;
                var cen = (v1 + v2 + v3 + v4) * 0.25f;
                var trans = value / Scale;
                var ori = Orientation;
                var orinv = Quaternion.Inverse(ori);
                Vertex1 = cen + ori.Multiply(trans * orinv.Multiply(v1 - cen));
                Vertex2 = cen + ori.Multiply(trans * orinv.Multiply(v2 - cen));
                Vertex3 = cen + ori.Multiply(trans * orinv.Multiply(v3 - cen));
                Vertex4 = cen + ori.Multiply(trans * orinv.Multiply(v4 - cen));
                ScaleCached = value;
            }
        }
        public override Vector3 Position
        {
            get
            {
                return (Vertex1 + Vertex2 + Vertex3 + Vertex4) * 0.25f;
            }
            set
            {
                var offset = value - Position;
                Vertex1 += offset;
                Vertex2 += offset;
                Vertex3 += offset;
                Vertex4 += offset;
            }
        }
        public override Quaternion Orientation
        {
            get
            {
                if (OrientationCached.HasValue) return OrientationCached.Value;
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var v4 = Vertex4;
                var dir = (v1+v4) - (v2+v3);
                var up = Vector3.Normalize((v3+v4) - (v1+v2));
                var ori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, dir, up));
                OrientationCached = ori;
                return ori;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var v3 = Vertex3;
                var v4 = Vertex4;
                var cen = (v1 + v2 + v3 + v4) * 0.25f;
                var trans = value * Quaternion.Inverse(Orientation);
                Vertex1 = cen + trans.Multiply(v1 - cen);
                Vertex2 = cen + trans.Multiply(v2 - cen);
                Vertex3 = cen + trans.Multiply(v3 - cen);
                Vertex4 = cen + trans.Multiply(v4 - cen);
                OrientationCached = value;
            }
        }
        private Quaternion? OrientationCached;
        private Vector3? ScaleCached;

        public override int[] VertexIndices
        {
            get
            {
                return new[] { (int)boxIndex1, (int)boxIndex2, (int)boxIndex3, (int)boxIndex4 };
            }
            set
            {
                if (value?.Length >= 2)
                {
                    boxIndex1 = (short)value[0];
                    boxIndex2 = (short)value[1];
                    boxIndex3 = (short)value[2];
                    boxIndex4 = (short)value[3];
                }
            }
        }

        public Rsc7BoundPolygonBox()
        {
            Type = Rsc7BoundPolygonType.Box;
        }
        public override void Read(BinaryReader br)
        {
            boxType = br.ReadUInt32();
            boxIndex1 = br.ReadInt16();
            boxIndex2 = br.ReadInt16();
            boxIndex3 = br.ReadInt16();
            boxIndex4 = br.ReadInt16();
            unused0 = br.ReadUInt32();
        }
        public override void Write(BinaryWriter bw)
        {
            bw.Write(boxType);
            bw.Write(boxIndex1);
            bw.Write(boxIndex2);
            bw.Write(boxIndex3);
            bw.Write(boxIndex4);
            bw.Write(unused0);
        }
        public override string ToString()
        {
            return base.ToString() + ": " + boxIndex1.ToString() + ", " + boxIndex2.ToString() + ", " + boxIndex3.ToString() + ", " + boxIndex4.ToString();
        }
        public override string MetaString => $"Box {MaterialIndex} {boxIndex1} {boxIndex2} {boxIndex3} {boxIndex4}";
        public override void SetMetaString(string[] parts)
        {
            if (parts.Length >= 6)
            {
                short.TryParse(parts[2], out var index1);
                short.TryParse(parts[3], out var index2);
                short.TryParse(parts[4], out var index3);
                short.TryParse(parts[5], out var index4);
                boxIndex1 = index1;
                boxIndex2 = index2;
                boxIndex3 = index3;
                boxIndex4 = index4;
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundPolygonCylinder : Rsc7BoundPolygon
    {
        public ushort cylinderType { get; set; }
        public ushort cylinderIndex1 { get; set; }
        public float cylinderRadius { get; set; }
        public ushort cylinderIndex2 { get; set; }
        public ushort unused0 { get; set; }
        public uint unused1 { get; set; }

        public Vector3 Vertex1
        {
            get { return (Owner != null) ? Owner.GetVertexPos(cylinderIndex1) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(cylinderIndex1, value); }
        }
        public Vector3 Vertex2
        {
            get { return (Owner != null) ? Owner.GetVertexPos(cylinderIndex2) : Vector3.Zero; }
            set { if (Owner != null) Owner.SetVertexPos(cylinderIndex2, value); }
        }

        public override Vector3 BoxMin
        {
            get
            {
                return Vector3.Min(Vertex1, Vertex2) - new Vector3(cylinderRadius);//not perfect but meh
            }
        }
        public override Vector3 BoxMax
        {
            get
            {
                return Vector3.Max(Vertex1, Vertex2) + new Vector3(cylinderRadius);//not perfect but meh
            }
        }
        public override Vector3 Scale
        {
            get
            {
                if (ScaleCached.HasValue) return ScaleCached.Value;
                ScaleCached = Vector3.One;
                return Vector3.One;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var cen = (v1 + v2) * 0.5f;
                var trans = value / Scale;
                var ori = Orientation;
                var orinv = Quaternion.Inverse(ori);
                Vertex1 = cen + ori.Multiply(trans * orinv.Multiply(v1 - cen));
                Vertex2 = cen + ori.Multiply(trans * orinv.Multiply(v2 - cen));
                cylinderRadius = trans.X * cylinderRadius;
                ScaleCached = value;
            }
        }
        public override Vector3 Position
        {
            get
            {
                return (Vertex1 + Vertex2) * 0.5f;
            }
            set
            {
                var offset = value - Position;
                Vertex1 += offset;
                Vertex2 += offset;
            }
        }
        public override Quaternion Orientation
        {
            get
            {
                if (OrientationCached.HasValue) return OrientationCached.Value;
                var v1 = Vertex1;
                var v2 = Vertex2;
                var dir = v2 - v1;
                var up = Vector3.Normalize(dir.GetPerpVec());
                var ori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, dir, up));
                OrientationCached = ori;
                return ori;
            }
            set
            {
                var v1 = Vertex1;
                var v2 = Vertex2;
                var cen = (v1 + v2) * 0.5f;
                var trans = value * Quaternion.Inverse(Orientation);
                Vertex1 = cen + trans.Multiply(v1 - cen);
                Vertex2 = cen + trans.Multiply(v2 - cen);
                OrientationCached = value;
            }
        }
        private Quaternion? OrientationCached;
        private Vector3? ScaleCached;

        public override int[] VertexIndices
        {
            get
            {
                return new[] { (int)cylinderIndex1, (int)cylinderIndex2 };
            }
            set
            {
                if (value?.Length >= 2)
                {
                    cylinderIndex1 = (ushort)value[0];
                    cylinderIndex2 = (ushort)value[1];
                }
            }
        }

        public Rsc7BoundPolygonCylinder()
        {
            Type = Rsc7BoundPolygonType.Cylinder;
        }
        public override void Read(BinaryReader br)
        {
            cylinderType = br.ReadUInt16();
            cylinderIndex1 = br.ReadUInt16();
            cylinderRadius = br.ReadSingle();
            cylinderIndex2 = br.ReadUInt16();
            unused0 = br.ReadUInt16();
            unused1 = br.ReadUInt32();
        }
        public override void Write(BinaryWriter bw)
        {
            bw.Write(cylinderType);
            bw.Write(cylinderIndex1);
            bw.Write(cylinderRadius);
            bw.Write(cylinderIndex2);
            bw.Write(unused0);
            bw.Write(unused1);
        }
        public override string ToString()
        {
            return base.ToString() + ": " + cylinderIndex1.ToString() + ", " + cylinderIndex2.ToString() + ", " + cylinderRadius.ToString();
        }
        public override string MetaString => $"Cyl {MaterialIndex} {cylinderIndex1} {cylinderIndex2} {FloatUtil.ToString(cylinderRadius)}";
        public override void SetMetaString(string[] parts)
        {
            if (parts.Length >= 5)
            {
                ushort.TryParse(parts[2], out var index1);
                ushort.TryParse(parts[3], out var index2);
                FloatUtil.TryParse(parts[4], out var radius);
                cylinderIndex1 = index1;
                cylinderIndex2 = index2;
                cylinderRadius = radius;
            }
        }
    }


    [TC(typeof(EXP))] public struct Rsc7BoundEdgeRef //convenience struct for updating edge indices
    {
        public int Vertex1 { get; set; }
        public int Vertex2 { get; set; }

        public Rsc7BoundEdgeRef(int i1, int i2)
        {
            Vertex1 = Math.Min(i1, i2);
            Vertex2 = Math.Max(i1, i2);
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundEdge //convenience class for updating edge indices
    {
        public Rsc7BoundPolygonTriangle Triangle1 { get; set; }
        public Rsc7BoundPolygonTriangle Triangle2 { get; set; }
        public int EdgeID1 { get; set; }
        public int EdgeID2 { get; set; }

        public Rsc7BoundEdge(Rsc7BoundPolygonTriangle t1, int e1)
        {
            Triangle1 = t1;
            EdgeID1 = e1;
        }
    }



    [TC(typeof(EXP))] public class Rsc7BVH : Rsc7BlockBase
    {
        public override ulong BlockLength => 128;
        public Rsc7Arr32<Rsc7BVHNode> Nodes { get; set; }
        public uint Unknown_10h { get; set; } // 0x00000000
        public uint Unknown_14h { get; set; } // 0x00000000
        public uint Unknown_18h { get; set; } // 0x00000000
        public uint Unknown_1Ch { get; set; } // 0x00000000
        public Vector4 BoundingBoxMin { get; set; }
        public Vector4 BoundingBoxMax { get; set; }
        public Vector4 BoundingBoxCenter { get; set; }
        public Vector4 QuantumInverse { get; set; }
        public Vector4 Quantum { get; set; } // bounding box dimension / 2^16
        public Rsc7Arr<Rsc7BVHTreeInfo> Trees { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            Nodes = reader.ReadArr32<Rsc7BVHNode>();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            BoundingBoxMin = reader.ReadVector4();
            BoundingBoxMax = reader.ReadVector4();
            BoundingBoxCenter = reader.ReadVector4();
            QuantumInverse = reader.ReadVector4();
            Quantum = reader.ReadVector4();
            Trees = reader.ReadArr<Rsc7BVHTreeInfo>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteArr32(Nodes);
            writer.WriteUInt32(Unknown_10h);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteVector4(BoundingBoxMin);
            writer.WriteVector4(BoundingBoxMax);
            writer.WriteVector4(BoundingBoxCenter);
            writer.WriteVector4(QuantumInverse);
            writer.WriteVector4(Quantum);
            writer.WriteArr(Trees);
        }

    }
    [TC(typeof(EXP))] public struct Rsc7BVHTreeInfo
    {
        public short MinX { get; set; }
        public short MinY { get; set; }
        public short MinZ { get; set; }
        public short MaxX { get; set; }
        public short MaxY { get; set; }
        public short MaxZ { get; set; }
        public short NodeIndex1 { get; set; }
        public short NodeIndex2 { get; set; }

        public Vector3 Min
        {
            get { return new Vector3(MinX, MinY, MinZ); }
            set
            {
                MinX = (short)FloatUtil.Clamp(MathF.Floor(value.X), -32767, 32767);
                MinY = (short)FloatUtil.Clamp(MathF.Floor(value.Y), -32767, 32767);
                MinZ = (short)FloatUtil.Clamp(MathF.Floor(value.Z), -32767, 32767);
            }
        }
        public Vector3 Max
        {
            get { return new Vector3(MaxX, MaxY, MaxZ); }
            set
            {
                MaxX = (short)FloatUtil.Clamp(MathF.Ceiling(value.X), -32767, 32767);
                MaxY = (short)FloatUtil.Clamp(MathF.Ceiling(value.Y), -32767, 32767);
                MaxZ = (short)FloatUtil.Clamp(MathF.Ceiling(value.Z), -32767, 32767);
            }
        }

        public override string ToString()
        {
            return NodeIndex1.ToString() + ", " + NodeIndex2.ToString() + "  (" + (NodeIndex2 - NodeIndex1).ToString() + " nodes)";
        }
    }
    [TC(typeof(EXP))] public struct Rsc7BVHNode
    {
        public short MinX { get; set; }
        public short MinY { get; set; }
        public short MinZ { get; set; }
        public short MaxX { get; set; }
        public short MaxY { get; set; }
        public short MaxZ { get; set; }
        public short ItemId { get; set; }
        public short ItemCount { get; set; }

        public Vector3 Min
        {
            get { return new Vector3(MinX, MinY, MinZ); }
            set
            {
                MinX = (short)FloatUtil.Clamp(MathF.Floor(value.X), -32767, 32767);
                MinY = (short)FloatUtil.Clamp(MathF.Floor(value.Y), -32767, 32767);
                MinZ = (short)FloatUtil.Clamp(MathF.Floor(value.Z), -32767, 32767);
            }
        }
        public Vector3 Max
        {
            get { return new Vector3(MaxX, MaxY, MaxZ); }
            set
            {
                MaxX = (short)FloatUtil.Clamp(MathF.Ceiling(value.X), -32767, 32767);
                MaxY = (short)FloatUtil.Clamp(MathF.Ceiling(value.Y), -32767, 32767);
                MaxZ = (short)FloatUtil.Clamp(MathF.Ceiling(value.Z), -32767, 32767);
            }
        }

        public override string ToString()
        {
            return ItemId.ToString() + ": " + ItemCount.ToString();
        }
    }

    public class Rsc7BVHBuilder
    {
        public static int MaxNodeItemCount = 4; //item threshold: 1 for composites, 4 for geometries
        public static int MaxTreeNodeCount = 127; //max number of nodes found in any tree


        public static Rsc7BVH Build(List<Rsc7BVHBuilderItem> items, int itemThreshold)
        {
            if (items == null) return null;
            var bvh = new Rsc7BVH();
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            var nodes = new List<Rsc7BVHBuilderNode>();
            var trees = new List<Rsc7BVHBuilderNode>();
            var iteml = new List<Rsc7BVHBuilderItem>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;
                iteml.Add(item);
                min = Vector3.Min(min, item.Min);
                max = Vector3.Max(max, item.Max);
            }
            var cen = (min + max) * 0.5f;
            bvh.BoundingBoxMin = new Vector4(min, float.NaN);
            bvh.BoundingBoxMax = new Vector4(max, float.NaN);
            bvh.BoundingBoxCenter = new Vector4(cen, float.NaN);
            bvh.Quantum = new Vector4(Vector3.Max((min - cen).Abs(), (max - cen).Abs()) / 32767.0f, float.NaN);
            bvh.QuantumInverse = new Vector4(new Vector3(1.0f) / bvh.Quantum.XYZ(), float.NaN);

            var root = new Rsc7BVHBuilderNode();
            root.Items = iteml.ToList();
            root.Build(itemThreshold);
            root.GatherNodes(nodes);
            root.GatherTrees(trees);


            if (itemThreshold > 1) //need to reorder items, since they need to be grouped by node for the node's item index
            {
                items.Clear();
                foreach (var node in nodes)
                {
                    if (node.Items != null)
                    {
                        foreach (var item in node.Items)
                        {
                            item.Index = items.Count;
                            items.Add(item);
                        }
                    }
                }
            }
            else //don't need to reorder items, since nodes only have one item and one item index
            { }

            var bvhtrees = new List<Rsc7BVHTreeInfo>();
            var bvhnodes = new List<Rsc7BVHNode>();
            var qi = bvh.QuantumInverse.XYZ();
            var c = bvh.BoundingBoxCenter.XYZ();
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var id = ((node.Items?.Count ?? 0) > 0) ? node.Items[0].Index : 0;
                var tn = node.TotalNodes;
                var bn = new Rsc7BVHNode();
                bn.Min = (node.Min - c) * qi;
                bn.Max = (node.Max - c) * qi;
                bn.ItemCount = (short)((tn <= 1) ? node.TotalItems : 0);
                bn.ItemId = (short)((tn <= 1) ? id : node.TotalNodes);
                bvhnodes.Add(bn);
            }

            for (int i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                var bt = new Rsc7BVHTreeInfo();
                bt.Min = (tree.Min - c) * qi;
                bt.Max = (tree.Max - c) * qi;
                bt.NodeIndex1 = (short)tree.Index;
                bt.NodeIndex2 = (short)(tree.Index + tree.TotalNodes);
                bvhtrees.Add(bt);
            }


            var nodecount = bvhnodes.Count;
            var treecount = bvhtrees.Count;
            if (itemThreshold <= 1) //for composites, capacity needs to be (numchildren*2)+1, with empty nodes filling up the space..
            {
                var capacity = (items.Count * 2) + 1;
                var emptynode = new Rsc7BVHNode();
                emptynode.ItemId = 1;
                while (bvhnodes.Count < capacity)
                {
                    bvhnodes.Add(emptynode);
                }
            }

            bvh.Nodes = new Rsc7Arr32<Rsc7BVHNode>() { Items = bvhnodes.ToArray(), Count = (uint)nodecount };
            bvh.Trees = new Rsc7Arr<Rsc7BVHTreeInfo>() { Items = bvhtrees.ToArray(), Count = (ushort)treecount, Capacity = (ushort)treecount };

            return bvh;
        }

        public static Rsc7BVHBuilderNode[] Unbuild(Rsc7BVH bvh)
        {
            if ((bvh?.Trees.Items == null) || (bvh?.Nodes.Items == null)) return null;

            var nodes = new List<Rsc7BVHBuilderNode>();
            foreach (var tree in bvh.Trees.Items)
            {
                var bnode = new Rsc7BVHBuilderNode();
                bnode.Unbuild(bvh, tree.NodeIndex1, tree.NodeIndex2);
                nodes.Add(bnode);
                //MaxTreeNodeCount = Math.Max(MaxTreeNodeCount, tree.NodeIndex2 - tree.NodeIndex1);
            }
            return nodes.ToArray();
        }

    }
    public class Rsc7BVHBuilderNode
    {
        public List<Rsc7BVHBuilderNode> Children;
        public List<Rsc7BVHBuilderItem> Items;
        public Vector3 Min;
        public Vector3 Max;
        public int Index;

        public int TotalNodes
        {
            get
            {
                int c = 1;
                if (Children != null)
                {
                    foreach (var child in Children)
                    {
                        c += child.TotalNodes;
                    }
                }
                return c;
            }
        }
        public int TotalItems
        {
            get
            {
                int c = Items?.Count ?? 0;
                if (Children != null)
                {
                    foreach (var child in Children)
                    {
                        c += child.TotalItems;
                    }
                }
                return c;
            }
        }

        public void Build(int itemThreshold)
        {
            UpdateMinMax();
            if (Items == null) return;
            if (Items.Count <= itemThreshold) return;

            var avgsum = Vector3.Zero;
            foreach (var item in Items)
            {
                avgsum += item.Min;
                avgsum += item.Max;
            }
            var avg = avgsum * (0.5f / Items.Count);
            int countx = 0, county = 0, countz = 0;
            foreach (var item in Items)
            {
                var icen = (item.Min + item.Max) * 0.5f;
                if (icen.X < avg.X) countx++;
                if (icen.Y < avg.Y) county++;
                if (icen.Z < avg.Z) countz++;
            }
            var target = Items.Count / 2.0f;
            var dx = Math.Abs(target - countx);
            var dy = Math.Abs(target - county);
            var dz = Math.Abs(target - countz);
            int axis = -1;
            if ((dx <= dy) && (dx <= dz)) axis = 0; //x seems best
            else if (dy <= dz) axis = 1; //y seems best
            else axis = 2; //z seems best

            var l1 = new List<Rsc7BVHBuilderItem>();
            var l2 = new List<Rsc7BVHBuilderItem>();
            foreach (var item in Items)
            {
                var icen = (item.Min + item.Max) * 0.5f;
                bool s = false;
                switch (axis)
                {
                    default:
                    case 0: s = (icen.X > avg.X); break;
                    case 1: s = (icen.Y > avg.Y); break;
                    case 2: s = (icen.Z > avg.Z); break;
                }
                if (s) l1.Add(item);
                else l2.Add(item);
            }

            if ((l1.Count == 0) || (l2.Count == 0)) //don't get stuck in a stack overflow...
            {
                var l3 = new List<Rsc7BVHBuilderItem>();//we can recover from this...
                l3.AddRange(l1);
                l3.AddRange(l2);
                if (l3.Count > 0)
                {
                    l3.Sort((a, b) =>
                    {
                        var c = a.Min.CompareTo(b.Min); if (c != 0) return c;
                        return a.Max.CompareTo(b.Max);
                    });
                    l1.Clear();
                    l2.Clear();
                    var hidx = l3.Count / 2;
                    for (int i = 0; i < hidx; i++) l1.Add(l3[i]);
                    for (int i = hidx; i < l3.Count; i++) l2.Add(l3[i]);
                }
                else
                { return; }//nothing to see here?
            }

            Items = null;
            Children = new List<Rsc7BVHBuilderNode>();

            var n1 = new Rsc7BVHBuilderNode();
            n1.Items = l1;
            n1.Build(itemThreshold);
            Children.Add(n1);

            var n2 = new Rsc7BVHBuilderNode();
            n2.Items = l2;
            n2.Build(itemThreshold);
            Children.Add(n2);

            Children.Sort((a, b) =>
            {
                return b.TotalItems.CompareTo(a.TotalItems);
            }); //is this necessary?

        }
        public void UpdateMinMax()
        {
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            if (Items != null)
            {
                foreach (var item in Items)
                {
                    min = Vector3.Min(min, item.Min);
                    max = Vector3.Max(max, item.Max);
                }
            }
            if (Children != null)
            {
                foreach (var child in Children)
                {
                    child.UpdateMinMax();
                    min = Vector3.Min(min, child.Min);
                    max = Vector3.Max(max, child.Max);
                }
            }
            Min = min;
            Max = max;
        }
        public void GatherNodes(List<Rsc7BVHBuilderNode> nodes)
        {
            Index = nodes.Count;
            nodes.Add(this);
            if (Children != null)
            {
                foreach (var child in Children)
                {
                    child.GatherNodes(nodes);
                }
            }
        }
        public void GatherTrees(List<Rsc7BVHBuilderNode> trees)
        {
            if ((TotalNodes > Rsc7BVHBuilder.MaxTreeNodeCount) && ((Children?.Count ?? 0) > 0))
            {
                foreach (var child in Children)
                {
                    child.GatherTrees(trees);
                }
            }
            else
            {
                trees.Add(this);
            }
        }

        public void Unbuild(Rsc7BVH bvh, int nodeIndex1, int nodeIndex2)
        {
            var q = bvh.Quantum.XYZ();
            var c = bvh.BoundingBoxCenter.XYZ();
            var nodeitems = bvh.Nodes.Items;
            int nodeind = nodeIndex1;
            int lastind = nodeIndex2;
            while (nodeind < lastind)
            {
                var node = nodeitems[nodeind];
                if (node.ItemCount <= 0) //intermediate node with child nodes
                {
                    Children = new List<Rsc7BVHBuilderNode>();
                    var cind1 = nodeind + 1;
                    var lcind = nodeind + node.ItemId; //(child node count)
                    while (cind1 < lcind)
                    {
                        var cnode = nodeitems[cind1];
                        var ccount = (cnode.ItemCount <= 0) ? cnode.ItemId : 1;
                        var cind2 = cind1 + ccount;
                        var chi = new Rsc7BVHBuilderNode();
                        chi.Unbuild(bvh, cind1, cind2);
                        Children.Add(chi);
                        cind1 = cind2;
                    }
                    nodeind += node.ItemId;
                }
                else //leaf node, with polygons
                {
                    Items = new List<Rsc7BVHBuilderItem>();
                    for (int i = 0; i < node.ItemCount; i++)
                    {
                        var item = new Rsc7BVHBuilderItem();
                        item.Index = node.ItemId + i;
                        Items.Add(item);
                    }
                    //BVHBuilder.MaxNodeItemCount = Math.Max(BVHBuilder.MaxNodeItemCount, node.ItemCount);
                    nodeind++;
                }
                Min = node.Min * q + c;
                Max = node.Max * q + c;
            }
        }

        public override string ToString()
        {
            var fstr = (Children != null) ? (TotalNodes.ToString() + ", 0 - ") : (Items != null) ? ("i, " + TotalItems.ToString() + " - ") : "error!";
            var cstr = (Children != null) ? (Children.Count.ToString() + " children") : "";
            var istr = (Items != null) ? (Items.Count.ToString() + " items") : "";
            if (string.IsNullOrEmpty(cstr)) return fstr + istr;
            if (string.IsNullOrEmpty(istr)) return fstr + cstr;
            return cstr + ", " + istr;
        }
    }
    public class Rsc7BVHBuilderItem
    {
        public Vector3 Min;
        public Vector3 Max;
        public int Index;
        public Rsc7Bounds Bounds;
        public Rsc7BoundPolygon Polygon;
    }



    [Flags] public enum Rsc7BoundMaterialFlags : ushort
    {
        NONE = 0,
        FLAG_STAIRS = 1,
        FLAG_NOT_CLIMBABLE = 1 << 1,
        FLAG_SEE_THROUGH = 1 << 2,
        FLAG_SHOOT_THROUGH = 1 << 3,
        FLAG_NOT_COVER = 1 << 4,
        FLAG_WALKABLE_PATH = 1 << 5,
        FLAG_NO_CAM_COLLISION = 1 << 6,
        FLAG_SHOOT_THROUGH_FX = 1 << 7,
        FLAG_NO_DECAL = 1 << 8,
        FLAG_NO_NAVMESH = 1 << 9,
        FLAG_NO_RAGDOLL = 1 << 10,
        FLAG_VEHICLE_WHEEL = 1 << 11,
        FLAG_NO_PTFX = 1 << 12,
        FLAG_TOO_STEEP_FOR_PLAYER = 1 << 13,
        FLAG_NO_NETWORK_SPAWN = 1 << 14,
        FLAG_NO_CAM_COLLISION_ALLOW_CLIPPING = 1 << 15,
    }
    [TC(typeof(EXP))] public struct Rsc7BoundMaterial : MetaNode
    {

        public uint Data1;
        public uint Data2;

        public Rsc7BoundsMaterialType Type
        {
            get => (Rsc7BoundsMaterialType)(Data1 & 0xFFu);
            set => Data1 = ((Data1 & 0xFFFFFF00u) | ((byte)value & 0xFFu));
        }

        public byte ProceduralId
        {
            get => (byte)((Data1 >> 8) & 0xFFu);
            set => Data1 = ((Data1 & 0xFFFF00FFu) | ((value & 0xFFu) << 8));
        }

        public byte RoomId
        {
            get => (byte)((Data1 >> 16) & 0x1Fu);
            set => Data1 = ((Data1 & 0xFFE0FFFFu) | ((value & 0x1Fu) << 16));
        }

        public byte PedDensity
        {
            get => (byte)((Data1 >> 21) & 0x7u);
            set => Data1 = ((Data1 & 0xFF1FFFFFu) | ((value & 0x7u) << 21));
        }

        public Rsc7BoundMaterialFlags Flags
        {
            get => (Rsc7BoundMaterialFlags)(((Data1 >> 24) & 0xFFu) | ((Data2 & 0xFFu) << 8));
            set
            {
                Data1 = (Data1 & 0x00FFFFFFu) | (((ushort)value & 0x00FFu) << 24);
                Data2 = (Data2 & 0xFFFFFF00u) | (((ushort)value & 0xFF00u) >> 8);
            }
        }

        public byte MaterialColorIndex
        {
            get => (byte)((Data2 >> 8) & 0xFFu);
            set => Data2 = ((Data2 & 0xFFFF00FFu) | ((value & 0xFFu) << 8));
        }

        public ushort Unk4
        {
            get => (ushort)((Data2 >> 16) & 0xFFFFu);
            set => Data2 = ((Data2 & 0x0000FFFFu) | ((value & 0xFFFFu) << 16));
        }

        public void Read(MetaNodeReader reader)
        {
            Type = reader.ReadByte("Type");
            ProceduralId = reader.ReadByte("ProceduralID");
            RoomId = reader.ReadByte("RoomID");
            PedDensity = reader.ReadByte("PedDensity");
            Flags = reader.ReadEnum<Rsc7BoundMaterialFlags>("Flags");
            MaterialColorIndex = reader.ReadByte("MaterialColourIndex");
            Unk4 = reader.ReadUInt16("Unk");
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteByte("Type", Type);
            writer.WriteByte("ProceduralID", ProceduralId);
            writer.WriteByte("RoomID", RoomId);
            writer.WriteByte("PedDensity", PedDensity);
            writer.WriteEnum("Flags", Flags);
            writer.WriteByte("MaterialColourIndex", MaterialColorIndex);
            writer.WriteUInt16("Unk", Unk4);
        }

        public override string ToString()
        {
            return Data1.ToString() + ", " + Data2.ToString() + ", "
                + Type.ToString() + ", " + ProceduralId.ToString() + ", " + RoomId.ToString() + ", " + PedDensity.ToString() + ", "
                + Flags.ToString() + ", " + MaterialColorIndex.ToString() + ", " + Unk4.ToString();
        }

    }
    [TC(typeof(EXP))] public struct Rsc7BoundsMaterialType
    {
        public byte Index { get; set; }

        public Rsc7BoundsMaterialData MaterialData
        {
            get
            {
                return Rsc7BoundsMaterialTypes.GetMaterial(this);
            }
        }
        public Colour Colour
        {
            get
            {
                var mat = MaterialData;
                if (mat != null)
                {
                    return mat.Colour;
                }
                return Colour.Red;
            }
        }

        public override string ToString()
        {
            return Rsc7BoundsMaterialTypes.GetMaterialName(this);
        }

        public static implicit operator byte(Rsc7BoundsMaterialType matType)
        {
            return matType.Index;  //implicit conversion
        }

        public static implicit operator Rsc7BoundsMaterialType(byte b)
        {
            return new Rsc7BoundsMaterialType() { Index = b };
        }
    }
    [TC(typeof(EXP))] public class Rsc7BoundsMaterialData
    {
        public string Name { get; set; }
        public string Filter { get; set; }
        public string FXGroup { get; set; }
        public string VFXDisturbanceType { get; set; }
        public string RumbleProfile { get; set; }
        public string ReactWeaponType { get; set; }
        public string Friction { get; set; }
        public string Elasticity { get; set; }
        public string Density { get; set; }
        public string TyreGrip { get; set; }
        public string WetGrip { get; set; }
        public string TyreDrag { get; set; }
        public string TopSpeedMult { get; set; }
        public string Softness { get; set; }
        public string Noisiness { get; set; }
        public string PenetrationResistance { get; set; }
        public string SeeThru { get; set; }
        public string ShootThru { get; set; }
        public string ShootThruFX { get; set; }
        public string NoDecal { get; set; }
        public string Porous { get; set; }
        public string HeatsTyre { get; set; }
        public string Material { get; set; }

        public Colour Colour { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
    public static class Rsc7BoundsMaterialTypes
    {
        private static Dictionary<string, Colour> ColourDict;
        public static List<Rsc7BoundsMaterialData> Materials;

        public static void Init(Rpf7FileManager fman)
        {
            //Core.Engine.Console.Write("Rsc7BoundsMaterialTypes", "Initialising Bounds Material Types...");

            var dic = new Dictionary<string, Colour>();
            string filename2 = "common.rpf\\data\\effects\\materialfx.dat";
            string txt2 = fman.GetFileUTF8Text(filename2);
            AddMaterialfxDat(txt2, dic);

            ColourDict = dic;

            var list = new List<Rsc7BoundsMaterialData>();
            string filename = "common.rpf\\data\\materials\\materials.dat";

            ////######## TODO: correctly handle DLC
            //if (fman.EnableDlc)
            {
                filename = "update\\update.rpf\\common\\data\\materials\\materials.dat";
            }

            string txt = fman.GetFileUTF8Text(filename);
            AddMaterialsDat(txt, list);

            Materials = list;
        }

        //Only gets the colors
        private static void AddMaterialfxDat(string txt, Dictionary<string, Colour> dic)
        {
            dic.Clear();
            if (txt == null) return;

            string[] lines = txt.Split('\n');
            string startLine = "MTLFX_TABLE_START";
            string endLine = "MTLFX_TABLE_END";

            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];

                if (line[0] == '#') continue;
                if (line.StartsWith(startLine)) continue;
                if (line.StartsWith(endLine)) break;

                string[] parts = line.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length < 5) continue; // FXGroup R G B ...

                int cp = 0;
                Colour c = new Colour();
                c.A = 0xFF;
                string fxgroup = string.Empty;
                for (int p = 0; p < parts.Length; p++)
                {
                    string part = parts[p].Trim();
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    switch (cp)
                    {
                        case 0: fxgroup = part; break;
                        case 1: c.R = byte.Parse(part); break;
                        case 2: c.G = byte.Parse(part); break;
                        case 3: c.B = byte.Parse(part); break;
                    }
                    cp++;
                }
                dic.Add(fxgroup, c);
            }
        }

        private static void AddMaterialsDat(string txt, List<Rsc7BoundsMaterialData> list)
        {
            list.Clear();
            if (txt == null) return;
            string[] lines = txt.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.Length < 20) continue;
                if (line[0] == '#') continue;
                string[] parts = line.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 10) continue;
                int cp = 0;
                var d = new Rsc7BoundsMaterialData();
                for (int p = 0; p < parts.Length; p++)
                {
                    string part = parts[p].Trim();
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    switch (cp)
                    {
                        case 0: d.Name = part; break;
                        case 1: d.Filter = part; break;
                        case 2: d.FXGroup = part; break;
                        case 3: d.VFXDisturbanceType = part; break;
                        case 4: d.RumbleProfile = part; break;
                        case 5: d.ReactWeaponType = part; break;
                        case 6: d.Friction = part; break;
                        case 7: d.Elasticity = part; break;
                        case 8: d.Density = part; break;
                        case 9: d.TyreGrip = part; break;
                        case 10: d.WetGrip = part; break;
                        case 11: d.TyreDrag = part; break;
                        case 12: d.TopSpeedMult = part; break;
                        case 13: d.Softness = part; break;
                        case 14: d.Noisiness = part; break;
                        case 15: d.PenetrationResistance = part; break;
                        case 16: d.SeeThru = part; break;
                        case 17: d.ShootThru = part; break;
                        case 18: d.ShootThruFX = part; break;
                        case 19: d.NoDecal = part; break;
                        case 20: d.Porous = part; break;
                        case 21: d.HeatsTyre = part; break;
                        case 22: d.Material = part; break;
                    }
                    cp++;
                }
                if (cp != 23)
                { }

                Colour c;
                if ((ColourDict != null) && (ColourDict.TryGetValue(d.FXGroup, out c)))
                {
                    d.Colour = c;
                }
                else
                {
                    d.Colour = new Colour(0xFFCCCCCC);
                }


                list.Add(d);
            }


            //StringBuilder sb = new StringBuilder();
            //foreach (var d in list)
            //{
            //    sb.AppendLine(d.Name);
            //}
            //string names = sb.ToString();

        }


        public static Rsc7BoundsMaterialData GetMaterial(Rsc7BoundsMaterialType type)
        {
            if (Materials == null) return null;
            if (type.Index >= Materials.Count) return null;
            return Materials[type.Index];
        }

        public static Rsc7BoundsMaterialData GetMaterial(byte index)
        {
            if (Materials == null) return null;
            if ((int)index >= Materials.Count) return null;
            return Materials[index];
        }

        public static string GetMaterialName(Rsc7BoundsMaterialType type)
        {
            var m = GetMaterial(type);
            if (m == null) return string.Empty;
            return m.Name;
        }

        public static Colour GetMaterialColour(Rsc7BoundsMaterialType type)
        {
            var m = GetMaterial(type);
            if (m == null) return new Colour(0xFFCCCCCC);
            return m.Colour;
        }
    }

}
