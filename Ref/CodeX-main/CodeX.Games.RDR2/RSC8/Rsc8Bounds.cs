using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.RPF8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Xml;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.RDR2.RSC8
{

    [TC(typeof(EXP))] public class Rsc8BoundsDictionary : Rsc8FileBase
    {
        public override ulong BlockLength => 64;

        public uint Unknown_10h { get; set; } // 0x00000001
        public uint Unknown_14h { get; set; } // 0x00000001
        public uint Unknown_18h { get; set; } // 0x00000001
        public uint Unknown_1Ch { get; set; } // 0x00000001
        public Rsc8Arr<JenkHash> Hashes;
        public Rsc8PtrArr<Rsc8Bounds> Bounds { get; set; }

        //TODO: is this even used by anything?

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Bounds = reader.ReadPtrArr(Rsc8Bounds.Create);
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);

            //writer.Write(Unknown_10h);
            //writer.Write(Unknown_14h);
            //writer.Write(Unknown_18h);
            //writer.Write(Unknown_1Ch);
            //writer.Write(Hashes);
            //writer.Write(Bounds);
        }
    }

    public enum Rsc8BoundsType : byte
    {
        None = 255, //not contained in files, but used as a placeholder in XML conversion
        Sphere = 0,
        Capsule = 1,
        TaperedCapsule = 2,
        Box = 3,
        Geometry = 4,
        GeometryBVH = 5,
        Composite = 6,
        Triangle = 7,
        Disc = 8,
        Cylinder = 9,
        Plane = 10,
        MorphGeometry = 11,
        Ring = 12,
        Cloth = 13,
    }
    [TC(typeof(EXP))] public class Rsc8Bounds : Collider, Rsc8Block
    {
        public virtual ulong BlockLength => 112;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8BlockMap> BlockMap { get; set; }
        public Rsc8BoundsType Type { get; set; }
        public byte Unknown_11h { get; set; } //0 or 64  - flag?
        public ushort Unknown_12h { get; set; } // 0x00000000
        public float SphereRadius { get; set; }
        public uint Unknown_18h { get; set; } // 0x00000000
        public uint Unknown_1Ch { get; set; } // 0x00000000
        public Vector3 BoxMax { get; set; }
        public float Margin { get; set; }
        public Vector3 BoxMin { get; set; }
        public uint Unknown_3Ch { get; set; } = 1; //1
        public Vector3 BoxCenter { get; set; }
        public Rsc8BoundMaterial1 Material { get; set; }
        public Vector3 SphereCenter { get; set; }
        public Rsc8BoundMaterial2 Material2 { get; set; }
        public Vector3 Inertia { get; set; }
        public float MassVal { get; set; }//Mass used by physics could be different...

        public bool HasChanged { get; set; } = false;
        public Rsc8BoundComposite Parent { get; set; }
        public object OwnerYbn { get; set; }
        public object Owner { get; set; }
        public string OwnerName { get; set; }
        public bool OwnerIsFragment //########### TODO: reinstate for fragments
        {
            get
            {
                return false;// ((Owner is FragPhysicsLOD) || (Owner is FragPhysArchetype) || (Owner is FragDrawable));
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

        public Rsc8BoundCompositeChildrenFlags CompositeFlags1 { get; set; }
        public Rsc8BoundCompositeChildrenFlags CompositeFlags2 { get; set; }



        public Rsc8Bounds() { }
        public Rsc8Bounds(Rsc8BoundsType type)
        {
            Type = type;
            InitCollider(GetEngineType(type));
        }

        private void TestUnknowns()
        {
            switch (Unknown_11h)
            {
                case 0:
                case 64:
                    break;
                default:
                    break;
            }
            if (Unknown_12h != 0)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_1Ch != 0)
            { }
            switch (Unknown_3Ch)
            {
                case 1:
                case 2: //found in .yft
                //case 0: //GTAV: only found in .ypt
                    break;
                default:
                    break;
            }
        }

        public virtual void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc8BlockMap>();
            Type = (Rsc8BoundsType)reader.ReadByte();
            Unknown_11h = reader.ReadByte();
            Unknown_12h = reader.ReadUInt16();
            SphereRadius = reader.ReadSingle();
            Unknown_18h = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            BoxMax = reader.ReadVector3();
            Margin = reader.ReadSingle();
            BoxMin = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            BoxCenter = reader.ReadVector3();
            Material = new Rsc8BoundMaterial1(reader.ReadUInt32());
            SphereCenter = reader.ReadVector3();
            Material2 = new Rsc8BoundMaterial2(reader.ReadUInt32());
            Inertia = reader.ReadVector3();
            MassVal = reader.ReadSingle();

#if DEBUG
            TestUnknowns();
#endif
        }
        public virtual void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
            writer.WriteByte((byte)Type);
            writer.WriteByte(Unknown_11h);
            writer.WriteUInt16(Unknown_12h);
            writer.WriteSingle(SphereRadius);
            writer.WriteUInt32(Unknown_18h);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteVector3(BoxMax);
            writer.WriteSingle(Margin);
            writer.WriteVector3(BoxMin);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector3(BoxCenter);
            writer.WriteUInt32(Material.Data);
            writer.WriteVector3(SphereCenter);
            writer.WriteUInt32(Material2.Data);
            writer.WriteVector3(Inertia);
            writer.WriteSingle(MassVal);
        }

        public override void Read(MetaNodeReader reader)
        {
            //base.Read(reader);
            //Type = reader.ReadEnum("@type", Rsc8BoundsType.None);
            BoxMin = reader.ReadVector3("BoxMin");
            BoxMax = reader.ReadVector3("BoxMax");
            BoxCenter = reader.ReadVector3("BoxCenter");
            SphereCenter = reader.ReadVector3("SphereCenter");
            SphereRadius = reader.ReadSingle("SphereRadius");
            Margin = reader.ReadSingle("Margin");
            MassVal = reader.ReadSingle("Mass");
            Inertia = reader.ReadVector3("Inertia");
            Unknown_11h = reader.ReadByte("Unknown_11h");
            Unknown_3Ch = reader.ReadUInt32("Unknown_3Ch", 1);
            Material = new Rsc8BoundMaterial1(reader, "Material");
            Material2 = new Rsc8BoundMaterial2(reader, "Material");
            Transform = reader.ReadMatrix4x4("Transform", Matrix4x4.Identity);
            TransformInv = Matrix4x4Ext.Invert(Transform);
            CompositeFlags1 = new Rsc8BoundCompositeChildrenFlags()
            {
                TypeFlags = reader.ReadEnum("TypeFlags", Rsc8BoundFlags.NONE),
                IncludeFlags = reader.ReadEnum("IncludeFlags", Rsc8BoundFlags.NONE)
            };
            CompositeFlags2 = new Rsc8BoundCompositeChildrenFlags()
            {
                TypeFlags = reader.ReadEnum("OwnedTypeFlags", Rsc8BoundFlags.NONE),
                IncludeFlags = reader.ReadEnum("OwnedIncludeFlags", Rsc8BoundFlags.NONE)
            };
        }
        public override void Write(MetaNodeWriter writer)
        {
            //base.Write(writer);
            writer.WriteString("@type", Type.ToString());
            writer.WriteUInt32("@version", 2);
            if (BoxMin != default) writer.WriteVector3("BoxMin", BoxMin);
            if (BoxMax != default) writer.WriteVector3("BoxMax", BoxMax);
            if (BoxCenter != default) writer.WriteVector3("BoxCenter", BoxCenter);
            if (SphereCenter != default) writer.WriteVector3("SphereCenter", SphereCenter);
            if (SphereRadius != 0.0f) writer.WriteSingle("SphereRadius", SphereRadius);
            if (Margin != 0.0f) writer.WriteSingle("Margin", Margin);
            if (MassVal != 0.0f) writer.WriteSingle("Mass", MassVal);
            if (Inertia != default) writer.WriteVector3("Inertia", Inertia);
            if (Unknown_11h != 0) writer.WriteByte("Unknown_11h", Unknown_11h);
            if (Unknown_3Ch != 1) writer.WriteUInt32("Unknown_3Ch", Unknown_3Ch);
            Material.Write(writer, "Material");
            Material2.Write(writer, "Material");
            if (Transform != Matrix4x4.Identity) writer.WriteMatrix4x4("Transform", Transform);
            if (CompositeFlags1.TypeFlags != 0) writer.WriteEnum("TypeFlags", CompositeFlags1.TypeFlags);
            if (CompositeFlags1.IncludeFlags != 0) writer.WriteEnum("IncludeFlags", CompositeFlags1.IncludeFlags);
            if (CompositeFlags2.TypeFlags != 0) writer.WriteEnum("OwnedTypeFlags", CompositeFlags2.TypeFlags);
            if (CompositeFlags2.IncludeFlags != 0) writer.WriteEnum("OwnedIncludeFlags", CompositeFlags2.IncludeFlags);
        }

        public static Rsc8Bounds Create(string typeName)
        {
            if (Enum.TryParse(typeName, out Rsc8BoundsType type))
            {
                return Create(type);
            }
            return null;
        }
        public static Rsc8Bounds Create(Rsc8DataReader reader)
        {
            reader.Position += 16;
            var type = (Rsc8BoundsType)reader.ReadByte();
            reader.Position -= 17;
            return Create(type);
        }
        public static Rsc8Bounds Create(Rsc8BoundsType type)
        {
            switch (type)
            {
                case Rsc8BoundsType.None: return null;
                case Rsc8BoundsType.Sphere: return new Rsc8BoundSphere();
                case Rsc8BoundsType.Capsule: return new Rsc8BoundCapsule();
                case Rsc8BoundsType.TaperedCapsule: return new Rsc8BoundTaperedCapsule();
                case Rsc8BoundsType.Box: return new Rsc8BoundBox();
                case Rsc8BoundsType.Geometry: return new Rsc8BoundGeometry();
                case Rsc8BoundsType.GeometryBVH: return new Rsc8BoundBVH();
                case Rsc8BoundsType.Composite: return new Rsc8BoundComposite();
                case Rsc8BoundsType.Triangle: return new Rsc8BoundTriangle();
                case Rsc8BoundsType.Disc: return new Rsc8BoundDisc();
                case Rsc8BoundsType.Cylinder: return new Rsc8BoundCylinder();
                case Rsc8BoundsType.Plane: return new Rsc8BoundPlane();
                case Rsc8BoundsType.MorphGeometry: return new Rsc8BoundMorphGeometry();
                case Rsc8BoundsType.Ring: return new Rsc8BoundRing();
                case Rsc8BoundsType.Cloth: return new Rsc8BoundCloth();
                default: return null; // throw new Exception("Unknown bound type");
            }
        }

        public virtual void CopyFrom(Rsc8Bounds other)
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
            Material2 = other.Material2;
            Inertia = other.Inertia;
            MassVal = other.MassVal;
        }

        public static ColliderType GetEngineType(Rsc8BoundsType t)
        {
            switch (t)
            {
                case Rsc8BoundsType.Sphere: return ColliderType.Sphere;
                case Rsc8BoundsType.Capsule: return ColliderType.Capsule;
                case Rsc8BoundsType.TaperedCapsule: return ColliderType.Capsule2;
                case Rsc8BoundsType.Box: return ColliderType.Box;
                case Rsc8BoundsType.Geometry: return ColliderType.Mesh;
                case Rsc8BoundsType.GeometryBVH: return ColliderType.Mesh;
                case Rsc8BoundsType.Composite: return ColliderType.None;
                case Rsc8BoundsType.Triangle: return ColliderType.Triangle;
                case Rsc8BoundsType.Disc: return ColliderType.Cylinder;
                case Rsc8BoundsType.Cylinder: return ColliderType.Cylinder;
                case Rsc8BoundsType.Plane: return ColliderType.Box;
                case Rsc8BoundsType.MorphGeometry: return ColliderType.None;//TODO?
                case Rsc8BoundsType.Ring: return ColliderType.None;//TODO
                case Rsc8BoundsType.Cloth: return ColliderType.Cloth;
                default: return ColliderType.None;
            }
        }

        public override string ToString()
        {
            return $"{Type} : {BoxMin} : {BoxMax}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundSphere : Rsc8Bounds
    {
        public Rsc8BoundSphere() : base(Rsc8BoundsType.Sphere) { }
        private void InitSpherePart()
        {
            PartColour = Material.Colour;
            PartSize = new Vector3(SphereRadius, 0.0f, 0.0f);
            ComputeMass(ColliderType.Sphere, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitSpherePart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitSpherePart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundCapsule : Rsc8Bounds
    {
        public override ulong BlockLength => 128;

        public float HalfHeight { get; set; }
        public uint Unknown_74h { get; set; } // 0x00000000
        public uint Unknown_78h { get; set; } // 0x00000000
        public uint Unknown_7Ch { get; set; } // 0x00000000

        public Rsc8BoundCapsule() : base(Rsc8BoundsType.Capsule) { }
        private void InitCapsulePart()
        {
            PartColour = Material.Colour;
            PartSize = new Vector3(Margin, (SphereRadius - Margin) * 2.0f, 0.0f);//wtf
            ComputeMass(ColliderType.Capsule, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
            InitCapsulePart();
            if (Unknown_74h != 0)
            { }
            if (Unknown_78h != 0)
            { }
            if (Unknown_7Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(HalfHeight);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteUInt32(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle("HalfHeight");
            InitCapsulePart();
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (HalfHeight != 0.0f) writer.WriteSingle("HalfHeight", HalfHeight);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundTaperedCapsule : Rsc8Bounds
    {
        public override ulong BlockLength => 144;

        public float HalfHeight { get; set; }
        public float Unknown_74h { get; set; }
        public float Unknown_78h { get; set; }
        public float Unknown_7Ch { get; set; }
        public float Unknown_80h { get; set; }
        public uint Unknown_84h { get; set; }
        public uint Unknown_88h { get; set; } = 12667;
        public uint Unknown_8Ch { get; set; }

        public Rsc8BoundTaperedCapsule() : base(Rsc8BoundsType.TaperedCapsule) { }
        private void InitTaperedCapsulePart()
        {
            PartColour = Material.Colour;
            PartSize = new Vector3(Margin, (SphereRadius - Margin) * 2.0f, 0.0f);//wtf
            ComputeMass(ColliderType.Capsule2, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle();
            Unknown_74h = reader.ReadSingle();
            Unknown_78h = reader.ReadSingle();
            Unknown_7Ch = reader.ReadSingle();
            Unknown_80h = reader.ReadSingle();
            Unknown_84h = reader.ReadUInt32();
            Unknown_88h = reader.ReadUInt32();
            Unknown_8Ch = reader.ReadUInt32();
            InitTaperedCapsulePart();
            if (Unknown_84h != 0)
            { }
            if (Unknown_88h != 12667)//????
            { }
            if (Unknown_8Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(HalfHeight);
            writer.WriteSingle(Unknown_74h);
            writer.WriteSingle(Unknown_78h);
            writer.WriteSingle(Unknown_7Ch);
            writer.WriteSingle(Unknown_80h);
            writer.WriteUInt32(Unknown_84h);
            writer.WriteUInt32(Unknown_88h);
            writer.WriteUInt32(Unknown_8Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle("HalfHeight");
            Unknown_74h = reader.ReadSingle("Unknown74");
            Unknown_78h = reader.ReadSingle("Unknown78");
            Unknown_7Ch = reader.ReadSingle("Unknown7C");
            Unknown_80h = reader.ReadSingle("Unknown80");
            InitTaperedCapsulePart();
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (HalfHeight != 0.0f) writer.WriteSingle("HalfHeight", HalfHeight);
            if (Unknown_74h != 0.0f) writer.WriteSingle("Unknown74", Unknown_74h);
            if (Unknown_78h != 0.0f) writer.WriteSingle("Unknown78", Unknown_78h);
            if (Unknown_7Ch != 0.0f) writer.WriteSingle("Unknown7C", Unknown_7Ch);
            if (Unknown_80h != 0.0f) writer.WriteSingle("Unknown80", Unknown_80h);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundBox : Rsc8Bounds
    {
        public Rsc8BoundBox() : base(Rsc8BoundsType.Box) { }
        private void InitBoxPart()
        {
            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitBoxPart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitBoxPart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundTriangle : Rsc8Bounds
    {
        public Rsc8BoundTriangle() : base(Rsc8BoundsType.Triangle) { }
        private void InitTrianglePart()
        {
            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Triangle, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitTrianglePart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitTrianglePart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundDisc : Rsc8Bounds
    {
        public override ulong BlockLength => 128;

        public uint Unknown_70h { get; set; } // 0x00000000
        public uint Unknown_74h { get; set; } // 0x00000000
        public uint Unknown_78h { get; set; } // 0x00000000
        public uint Unknown_7Ch { get; set; } // 0x00000000

        public Rsc8BoundDisc() : base(Rsc8BoundsType.Disc) { }
        private void InitDiscPart()
        {
            PartColour = Material.Colour;
            PartSize = new Vector3(SphereRadius, Margin * 2.0f, 0.0f);//wtf
            ComputeMass(ColliderType.Cylinder, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt32();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
            InitDiscPart();
            if (Unknown_70h != 0)
            { }
            if (Unknown_74h != 0)
            { }
            if (Unknown_78h != 0)
            { }
            if (Unknown_7Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt32(Unknown_70h);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteUInt32(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitDiscPart();
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundCylinder : Rsc8Bounds
    {
        public override ulong BlockLength => 128;

        public float HalfHeight { get; set; }
        public uint Unknown_74h { get; set; } // 0x00000000
        public uint Unknown_78h { get; set; } // 0x00000000
        public uint Unknown_7Ch { get; set; } // 0x00000000

        public Rsc8BoundCylinder() : base(Rsc8BoundsType.Cylinder) { }
        private void InitCylinderPart()
        {
            var extent = (BoxMax - BoxMin).Abs();
            var length = extent.Y;
            var radius = extent.X * 0.5f;
            PartColour = Material.Colour;
            PartSize = new Vector3(radius, length, 0.0f);
            ComputeMass(ColliderType.Cylinder, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
            InitCylinderPart();
            if (Unknown_74h != 0)
            { }
            if (Unknown_78h != 0)
            { }
            if (Unknown_7Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteSingle(HalfHeight);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteUInt32(Unknown_78h);
            writer.WriteUInt32(Unknown_7Ch);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            HalfHeight = reader.ReadSingle("HalfHeight");
            InitCylinderPart();
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (HalfHeight != 0.0f) writer.WriteSingle("HalfHeight", HalfHeight);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundPlane : Rsc8Bounds
    {
        public Rsc8BoundPlane() : base(Rsc8BoundsType.Box) { }
        private void InitPlanePart()
        {
            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitPlanePart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitPlanePart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundMorphGeometry : Rsc8Bounds
    {
        public Rsc8BoundMorphGeometry() : base(Rsc8BoundsType.MorphGeometry) { }
        private void InitMorphPart()
        {
            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitMorphPart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitMorphPart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundRing : Rsc8Bounds
    {
        public Rsc8BoundRing() : base(Rsc8BoundsType.Ring) { }
        private void InitRingPart()
        {
            PartColour = Material.Colour;
            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Cylinder, PartSize, 1.0f);
            ComputeBodyInertia();
        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            InitRingPart();
        }
        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            InitRingPart();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundCloth : Rsc8Bounds
    {
        //public override long BlockLength => 128;

        //// TODO! length currently unknown!
        //public uint Unknown_70h { get; set; }
        //public uint Unknown_74h { get; set; }
        //public uint Unknown_78h { get; set; }
        //public uint Unknown_7Ch { get; set; }


        public Rsc8BoundCloth() : base(Rsc8BoundsType.Cloth) { }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            //Unknown_70h = reader.ReadUInt32();
            //Unknown_74h = reader.ReadUInt32();
            //Unknown_78h = reader.ReadUInt32();
            //Unknown_7Ch = reader.ReadUInt32();

        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);

            //writer.Write(Unknown_70h);
            //writer.Write(Unknown_74h);
            //writer.Write(Unknown_78h);
            //writer.Write(Unknown_7Ch);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundGeometry : Rsc8Bounds
    {
        public override ulong BlockLength => 304;

        public ulong Unknown_70h { get; set; } // 0x0000000000000000
        public Rsc8RawArr<Vector3S> VerticesShrunkData { get; set; } //damaged vertices? // need to multiply by Quantum   //found in some YFTs, same count as Vertices, and contents are similar
        public ushort Unknown_80h { get; set; } // 0x0000
        public ushort Unknown_82h { get; set; } //des_.ydr's? some extra data to read..?? is this some extra poly count?
        public uint Vertices2Count { get; set; } //always equal to VerticesCount
        public Rsc8RawArr<byte> PolygonsData { get; set; }
        public Vector3 Quantum { get; set; }
        public float QuantumW { get; set; }//not sure exactly what this is, but possibly for W component of vertices
        public Vector3 CenterGeom { get; set; }
        public float CenterGeomW { get; set; }//same as QuantumW, but for CenterGeom
        public Rsc8RawArr<Vector3S> VerticesData { get; set; } // need to multiply by Quantum
        public Rsc8RawArr<Colour> VertexColours { get; set; } //not sure, it seems like colours anyway, see eg. prologue03_10.ybn
        public Rsc8ArrArr<uint> Octants { get; set; }
        public uint VerticesCount { get; set; }
        public uint PolygonsCount { get; set; }
        public ulong Unknown_D8h { get; set; } // 0x0000000000000000
        public ulong Unknown_E0h { get; set; } // 0x0000000000000000
        public ulong Unknown_E8h { get; set; } // 0x0000000000000000
        public Rsc8RawArr<Rsc8BoundMaterial> Materials { get; set; }
        public Rsc8RawArr<Colour> MaterialColours { get; set; }
        public ulong Unknown_100h { get; set; } // 0x0000000000000000
        public ulong Unknown_108h { get; set; } // 0x0000000000000000
        public ulong Unknown_110h { get; set; } // 0x0000000000000000
        public Rsc8RawArr<byte> PolygonMaterialIndices { get; set; }
        public byte MaterialsCount { get; set; }
        public byte MaterialColoursCount { get; set; }
        public ushort Unknown_122h { get; set; } // 0x0000
        public uint Unknown_124h { get; set; } // 0x00000000
        public ulong Unknown_128h { get; set; } // 0x0000000000000000

        public Vector3[] Vertices { get; set; }
        public Vector3[] VerticesShrunk { get; set; }
        public Rsc8BoundPolygon[] Polygons { get; set; }


        public Rsc8BoundGeometry() : base(Rsc8BoundsType.Geometry) { }
        public Rsc8BoundGeometry(Rsc8BoundsType t) : base(t) { }
        protected void InitGeometryPart()
        {
            CreateMesh();

            PartSize = (BoxMax - BoxMin);// * 0.5f;
            ComputeMass(ColliderType.Box, PartSize, 1.0f);//just an approximation to work with
            ComputeBasicBodyInertia(ColliderType.Box, PartSize);//just an approximation to work with
        }

        private void TestGeomUnknowns()
        {
            if (VerticesCount != Vertices2Count)
            { }
            if (Unknown_70h != 0)
            { }
            if (Unknown_80h != 0)
            { }
            switch (Unknown_82h)
            {
                case 0:
                //case 1://ybns
                    break;
                default://des_.ydr's? some extra data to read..?? is this some extra poly count?
                    break;
            }
            if (Unknown_D8h != 0)
            { }
            if (Unknown_E0h != 0)
            { }
            if (Unknown_E8h != 0)
            { }
            if (Unknown_100h != 0)
            { }
            if (Unknown_108h != 0)
            { }
            if (Unknown_110h != 0)
            { }
            if (Unknown_122h != 0)
            { }
            if (Unknown_124h != 0)
            { }
            if (Unknown_128h != 0)
            { }


        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_70h = reader.ReadUInt64();
            VerticesShrunkData = reader.ReadRawArrPtr<Vector3S>();
            Unknown_80h = reader.ReadUInt16();
            Unknown_82h = reader.ReadUInt16();
            Vertices2Count = reader.ReadUInt32();
            PolygonsData = reader.ReadRawArrPtr<byte>();
            Quantum = reader.ReadVector3();
            QuantumW = reader.ReadSingle();
            CenterGeom = reader.ReadVector3();
            CenterGeomW = reader.ReadSingle();
            VerticesData = reader.ReadRawArrPtr<Vector3S>();
            VertexColours = reader.ReadRawArrPtr<Colour>();
            Octants = reader.ReadArrArrPtrs<uint>();
            VerticesCount = reader.ReadUInt32();
            PolygonsCount = reader.ReadUInt32();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt64();
            Materials = reader.ReadRawArrPtr<Rsc8BoundMaterial>();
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
                    VerticesShrunk[i] = (bv.Vector * Quantum);
                }
            }

            PolygonsData = reader.ReadRawArrItems(PolygonsData, PolygonsCount * 16);
            //ReadPolygons();

            VerticesData = reader.ReadRawArrItems(VerticesData, Vertices2Count);
            if (VerticesData.Items != null)
            {
                var verts = VerticesData.Items;
                Vertices = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var bv = verts[i];
                    Vertices[i] = (bv.Vector * Quantum);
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
                var mats = new Rsc8BoundMaterial[MaterialsCount];
                for (int i = 0; i < MaterialsCount; i++)
                {
                    mats[i] = Materials[i];
                }
                Materials = new Rsc8RawArr<Rsc8BoundMaterial>() { Items = mats };

            }


            InitGeometryPart();

#if DEBUG
            //TestGeomUnknowns();
            //CalculateQuantum();
            //UpdateEdgeIndices();
            //UpdateTriangleAreas();
#endif
        }
        public override void Write(Rsc8DataWriter writer)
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
            writer.WriteSingle(QuantumW);
            writer.WriteVector3(CenterGeom);
            writer.WriteSingle(CenterGeomW);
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
            //reader.ReadVector3("CenterGeom");

            Materials = new Rsc8RawArr<Rsc8BoundMaterial>() { Items = reader.ReadNodeArray<Rsc8BoundMaterial>("Materials") };
            MaterialColours = new Rsc8RawArr<Colour>() { Items = reader.ReadColourArray("MaterialColours") };
            Vertices = SetVerticesString(reader.ReadString("Vertices"));
            VertexColours = new Rsc8RawArr<Colour>() { Items = reader.ReadColourArray("VertexColours") };
            SetPolygonsString(reader.ReadString("Polygons"));

            if ((MaterialColours.Items != null) && (MaterialColours.Items.Length == 0)) MaterialColours = new Rsc8RawArr<Colour>();
            if ((VertexColours.Items != null) && (VertexColours.Items.Length == 0)) VertexColours = new Rsc8RawArr<Colour>();
        }
        public override void Write(MetaNodeWriter writer)
        {
            EnsurePolygons();

            base.Write(writer);
            //if (CenterGeom != default) writer.WriteVector3("CenterGeom", CenterGeom);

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
        public void CreatePolygons()
        {
            if (PolygonsCount == 0)
            {
                Polygons = null;
                return;
            }

            var polyMatInds = PolygonMaterialIndices.Items;
            var polyMatIndMax = polyMatInds?.Length ?? 0;
            var polygonData = PolygonsData.Items;
            Polygons = new Rsc8BoundPolygon[PolygonsCount];
            for (int i = 0; i < PolygonsCount; i++)
            {
                var offset = i * 16;
                byte b0 = polygonData[offset + 3];
                //polygonData[offset + 3] = (byte)(b0 & 0xF8);//mask it off
                var type = (Rsc8BoundPolyType)(b0 & 7);
                var p = new Rsc8BoundPolygon(type, this, i);
                p.Read(polygonData, offset);
                p.MaterialIndex = (i < polyMatIndMax) ? polyMatInds[i] : 0;
                Polygons[i] = p;
            }
        }

        public Vector3 GetVertexPos(int index)
        {
            var p = ((index >= 0) && (index < Vertices.Length)) ? Vertices[index] : Vector3.Zero;
            return Vector3.Transform(p + CenterGeom, Transform);
        }
        public void SetVertexPos(int index, Vector3 v)
        {
            if ((index >= 0) && (index < Vertices.Length))
            {
                var t = Vector3.Transform(v, TransformInv);
                Vertices[index] = t - CenterGeom;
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



        public int GetMaterialIndex(int polyIndex)
        {
            var matind = 0;
            var inds = PolygonMaterialIndices.Items;
            if ((inds != null) && (polyIndex < inds.Length))
            {
                matind = inds[polyIndex];
            }
            return matind;
        }
        public Rsc8BoundMaterial GetMaterialByIndex(int matIndex)
        {
            var mats = Materials.Items;
            if ((mats != null) && (matIndex < mats.Length))
            {
                return mats[matIndex];
            }
            return new Rsc8BoundMaterial();
        }
        public Rsc8BoundMaterial GetMaterial(int polyIndex)
        {
            var matind = GetMaterialIndex(polyIndex);
            return GetMaterialByIndex(matind);
        }
        public void SetMaterial(int polyIndex, Rsc8BoundMaterial mat)
        {
            //updates the shared material for the given poly.
            var matind = 0;
            var inds = PolygonMaterialIndices.Items;
            var mats = Materials.Items;
            if ((inds != null) && (polyIndex < inds.Length))
            {
                matind = inds[polyIndex];
            }
            if ((mats != null) && (matind < mats.Length))
            {
                mats[matind] = mat;
            }
        }
        public void SetMaterialIndex(int polyIndex, int matIndex)
        {
            var inds = PolygonMaterialIndices.Items;
            if ((inds != null) && (polyIndex < inds.Length))
            {
                inds[polyIndex] = (byte)matIndex;
            }
        }

        public void UpdateStuffBeforeSaving()
        {
            CalculateVertsShrunkByMargin();
            CalculateOctants();
            CalculateQuantum();
            BuildMaterials();
            UpdateEdgeIndices();
            UpdateTriangleAreas();
            UpdateVerticesData();
            UpdatePolygonsData();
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
            Octants = new Rsc8ArrArr<uint>() { Items = octants, Count = 8 };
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
                var tri = Polygons[i];
                if (tri == null) { continue; }

                var p1 = tri.GetVertex(tri.Triangle.vertIndex1);
                var p2 = tri.GetVertex(tri.Triangle.vertIndex2);
                var p3 = tri.GetVertex(tri.Triangle.vertIndex3);
                var p1Local = p1 - p2;
                var p3Local = p3 - p2;
                var normal = Vector3.Cross(p1Local, p3Local).GetSafeNormal();

                vertNormals[tri.Triangle.vertIndex1] += normal;
                vertNormals[tri.Triangle.vertIndex2] += normal;
                vertNormals[tri.Triangle.vertIndex3] += normal;
            }

            for (int i = 0; i < vertNormals.Length; i++)
            {
                if (vertNormals[i] == Vector3.Zero) { continue; }

                vertNormals[i] = vertNormals[i].GetSafeNormal();
            }

            return vertNormals;
        }

        public void CalculateMinMax()
        {
            //this needs more work.
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            if (Vertices != null)
            {
                foreach (var v in Vertices)
                {
                    min = Vector3.Min(min, v + CenterGeom);
                    max = Vector3.Max(max, v + CenterGeom);
                }
            }
            if (VerticesShrunk != null)
            {
                foreach (var v in VerticesShrunk)
                {
                    min = Vector3.Min(min, v + CenterGeom);
                    max = Vector3.Max(max, v + CenterGeom);
                }
            }
            var mind = min - BoxMin;
            var maxd = max - BoxMax;
            BoxMin = min;
            BoxMax = max;
        }
        
        public void CalculateQuantum()
        {
            var min = BoxMin;
            var max = BoxMax;
            var c = (min + max) * 0.5f;
            var maxsiz = (max - min) * 0.5f;
            var q = maxsiz / 32767.0f;
            var qd = (q - Quantum) * 32767.0f;
            var cd = c - CenterGeom;
            if (qd.Length() > 1e-5f)
            { }//this is pretty good, only a few hits here
            if (cd != Vector3.Zero)
            { }//no hits
            Quantum = q;
            CenterGeom = c;
        }

        public void BuildMaterials()
        {
            MaterialColoursCount = (byte)(MaterialColours.Items != null ? MaterialColours.Items.Length : 0);

            //update Materials and PolygonMaterialIndices arrays, using custom materials from polys and existing materials

            //var matdict = new Dictionary<Rsc8BoundMaterial, byte>();
            var matlist = new List<Rsc8BoundMaterial>();
            //var polymats = new List<byte>();

            //EnsurePolygons();
            //if (Polygons != null)
            //{
            //    foreach (var poly in Polygons)
            //    {
            //        var mat = poly.Material;
            //        if (matdict.TryGetValue(mat, out byte matidx))
            //        {
            //            polymats.Add(matidx);
            //        }
            //        else
            //        {
            //            matidx = (byte)matlist.Count;
            //            matdict.Add(mat, matidx);
            //            matlist.Add(mat);
            //            polymats.Add(matidx);
            //        }
            //    }
            //}

            matlist.AddRange(Materials.Items);
            MaterialsCount = (byte)matlist.Count;

            //add padding to the array for writing
            for (int i = matlist.Count; i < 4; i++)
            {
                matlist.Add(new Rsc8BoundMaterial());
            }

            Materials = new Rsc8RawArr<Rsc8BoundMaterial>() { Items = matlist.ToArray() };
            //PolygonMaterialIndices = new Rsc8RawArr<byte>() { Items = polymats.ToArray() };

        }

        public void UpdateEdgeIndices()
        {
            //update all triangle edge indices, based on shared vertex indices

            EnsurePolygons();
            if (Polygons == null)
            { return; }

            for (int i = 0; i < Polygons.Length; i++)
            {
                var poly = Polygons[i];
                if (poly != null)
                {
                    if (poly.Index != i)
                    { }
                    poly.Index = i;
                }
            }

            var edgedict = new Dictionary<Rsc8BoundEdgeRef, Rsc8BoundEdge>();
            foreach (var poly in Polygons)
            {
                if (poly.Type == Rsc8BoundPolyType.Triangle)
                {
                    ref var btri = ref poly.Triangle;
                    var e1 = new Rsc8BoundEdgeRef(btri.vertIndex1, btri.vertIndex2);
                    var e2 = new Rsc8BoundEdgeRef(btri.vertIndex2, btri.vertIndex3);
                    var e3 = new Rsc8BoundEdgeRef(btri.vertIndex3, btri.vertIndex1);

                    if (edgedict.TryGetValue(e1, out Rsc8BoundEdge edge1))
                    {
                        if (edge1.Triangle2 != null)
                        {
                            poly.SetEdgeIndex(1, (short)edge1.Triangle1.Index);
                        }
                        else
                        {
                            edge1.Triangle2 = poly;
                            edge1.EdgeID2 = 1;
                        }
                    }
                    else
                    {
                        edgedict[e1] = new Rsc8BoundEdge(poly, 1);
                    }
                    if (edgedict.TryGetValue(e2, out Rsc8BoundEdge edge2))
                    {
                        if (edge2.Triangle2 != null)
                        {
                            poly.SetEdgeIndex(2, (short)edge2.Triangle1.Index);
                        }
                        else
                        {
                            edge2.Triangle2 = poly;
                            edge2.EdgeID2 = 2;
                        }
                    }
                    else
                    {
                        edgedict[e2] = new Rsc8BoundEdge(poly, 2);
                    }
                    if (edgedict.TryGetValue(e3, out Rsc8BoundEdge edge3))
                    {
                        if (edge3.Triangle2 != null)
                        {
                            poly.SetEdgeIndex(3, (short)edge3.Triangle1.Index);
                        }
                        else
                        {
                            edge3.Triangle2 = poly;
                            edge3.EdgeID2 = 3;
                        }
                    }
                    else
                    {
                        edgedict[e3] = new Rsc8BoundEdge(poly, 3);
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
                if (poly.Type == Rsc8BoundPolyType.Triangle)
                {
                    ref var btri = ref poly.Triangle;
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

            EnsurePolygons();
            if (Polygons == null)
            { return; }

            foreach (var poly in Polygons)
            {
                if (poly.Type == Rsc8BoundPolyType.Triangle)
                {
                    ref var btri = ref poly.Triangle;
                    var v1 = poly.GetVertex(btri.vertIndex1);
                    var v2 = poly.GetVertex(btri.vertIndex1);
                    var v3 = poly.GetVertex(btri.vertIndex1);
                    var area = TriangleMath.Area(ref v1, ref v2, ref v3);
                    if (float.IsNormal(area) == false) area = float.Epsilon;
                    //if (Math.Abs(btri.triArea - area) > Math.Max(area*0.1f,0.1f))
                    //{ }//ehh good enough
                    if (btri.triArea > 1e-10f)
                    { }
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
                VerticesData = new Rsc8RawArr<Vector3S>() { Items = verts };
            }
            else
            {
                VerticesData = new Rsc8RawArr<Vector3S>();
            }
            if ((VerticesShrunk != null) && (VerticesShrunk.Length > 0))
            {
                var verts = new Vector3S[VerticesShrunk.Length];
                for (int i = 0; i < VerticesShrunk.Length; i++)
                {
                    var vq = VerticesShrunk[i] / Quantum;
                    verts[i] = new Vector3S(vq);
                }
                VerticesShrunkData = new Rsc8RawArr<Vector3S>() { Items = verts };
            }
            else
            {
                VerticesShrunkData = new Rsc8RawArr<Vector3S>();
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
                for (int i = 0; i < Polygons.Length; i++)
                {
                    var p = Polygons[i];
                    var o = i * 16;
                    var n = o + 3;
                    p.Write(polydata, o);
                    var t = (byte)p.Type;
                    var b = polydata[n];
                    polydata[n] = (byte)((b & 0xF8) | (t & 7)); //add the poly types back in!
                    polymats[i] = (byte)p.MaterialIndex;
                }
                PolygonsData = new Rsc8RawArr<byte>() { Items = polydata };
                PolygonMaterialIndices = new Rsc8RawArr<byte> { Items = polymats };
            }
            else
            {
                PolygonsData = new Rsc8RawArr<byte>();
                PolygonMaterialIndices = new Rsc8RawArr<byte>();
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
            var polys = new Rsc8BoundPolygon[polystrs.Length];
            for (int i = 0; i < polystrs.Length; i++)
            {
                polys[i] = new Rsc8BoundPolygon(polystrs[i], this, i);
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

            var matcount = Materials.Items?.Length ?? 0;
            var matcols = new Colour[matcount];
            for (int i = 0; i < matcount; i++)
            {
                matcols[i] = Materials.Items[i].Data1.Colour;
            }

            Colour getMaterialColour(int matind)
            {
                var matcol = Colour.White;
                if (matind < matcols.Length)
                {
                    matcol = matcols[matind];
                }
                return matcol;
            }
            void addVertex(int index, Vector3 norm, Colour matcol)
            {
                var c = verts.Count;
                verts.Add(new ShapeVertex()
                {
                    Position = new Vector4(Vertices[index] + CenterGeom, 1),
                    Normal = norm,
                    Colour = (usevertexcolours && (VertexColours.Items != null)) ? VertexColours.Items[index] : matcol,
                    Texcoord = Vector2.Zero,
                    Tangent = Vector3.Zero
                });
                indsl.Add((ushort)c);
            }
            void createChildMeshAndReset()
            {
                var mesh = Shape.Create("BoundGeometry", verts.ToArray(), indsl.ToArray());
                verts.Clear();
                indsl.Clear();
                var part = new Collider(ColliderType.Mesh);
                part.PartMesh = mesh;
                part.UpdateBounds();
                children.Add(part);
            }

            var polygonData = PolygonsData.Items;
            for (int i = 0; i < PolygonsCount; i++)
            {
                //var p = Polygons[i];
                //var matind = p.MaterialIndex;

                var offset = i * 16;
                byte b0 = polygonData[offset + 3];
                //polygonData[offset + 3] = (byte)(b0 & 0xF8);//mask it off
                var type = (Rsc8BoundPolyType)(b0 & 7);
                var matind = GetMaterialIndex(i);

                var matcol = getMaterialColour(matind);
                var matcolparam = (uint)(matcol.ToRgba() << 8);

                if (type == Rsc8BoundPolyType.Triangle)
                {
                    if (verts.Count >= 65000)
                    {
                        createChildMeshAndReset();//don't overflow the index buffer!
                    }
                    var ptri = BufferUtil.ReadStruct<Rsc8BoundPolyTriangle>(polygonData, offset);
                    var v1 = Vertices[ptri.vertIndex1];
                    var v2 = Vertices[ptri.vertIndex2];
                    var v3 = Vertices[ptri.vertIndex3];
                    var e1 = Vector3.Normalize(v2 - v1);
                    var e2 = Vector3.Normalize(v3 - v1);
                    var nm = Vector3.Normalize(Vector3.Cross(e1, e2));//ouch
                    addVertex(ptri.vertIndex1, nm, matcol);
                    addVertex(ptri.vertIndex2, nm, matcol);
                    addVertex(ptri.vertIndex3, nm, matcol);
                }
                else if (type == Rsc8BoundPolyType.Sphere)
                {
                    var psph = BufferUtil.ReadStruct<Rsc8BoundPolySphere>(polygonData, offset);
                    var v1 = Vertices[psph.vertIndex] + CenterGeom;
                    inst.Matrix = Matrix3x4.CreateTranslation(v1);
                    inst.ParamX = psph.sphereRadius;
                    inst.ParamY = psph.sphereRadius;
                    inst.ParamZ = psph.sphereRadius;
                    inst.ParamW = matcolparam + 2;//signal to use sphere transform
                    spheres.Add(inst);
                }
                else if (type == Rsc8BoundPolyType.Capsule)
                {
                    var pcap = BufferUtil.ReadStruct<Rsc8BoundPolyCapsule>(polygonData, offset);
                    var v1 = Vertices[pcap.vertIndex1];
                    var v2 = Vertices[pcap.vertIndex2];
                    var t = v1 + CenterGeom;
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
                else if (type == Rsc8BoundPolyType.Box)
                {
                    var pbox = BufferUtil.ReadStruct<Rsc8BoundPolyBox>(polygonData, offset);
                    var v1 = Vertices[pbox.vertIndex1];
                    var v2 = Vertices[pbox.vertIndex2];
                    var v3 = Vertices[pbox.vertIndex3];
                    var v4 = Vertices[pbox.vertIndex4];
                    var x = (v1 + v2) - (v3 + v4);
                    var y = (v1 + v3) - (v2 + v4);
                    var z = (v1 + v4) - (v2 + v3);
                    var t = (v1 + v2 + v3 + v4) * 0.25f + CenterGeom;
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
                else if (type == Rsc8BoundPolyType.Cylinder)
                {
                    var pcyl = BufferUtil.ReadStruct<Rsc8BoundPolyCylinder>(polygonData, offset);
                    var v1 = Vertices[pcyl.vertIndex1];
                    var v2 = Vertices[pcyl.vertIndex2];
                    var t = v1 + CenterGeom;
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
    [TC(typeof(EXP))] public class Rsc8BoundBVH : Rsc8BoundGeometry
    {
        public override ulong BlockLength => 336;

        public Rsc8Ptr<Rsc8BVH> BVH { get; set; }
        public ulong Unknown_138h { get; set; } // 0x0000000000000000
        public ushort Unknown_140h { get; set; } = 0xFFFF; // 0xFFFF
        public ushort Unknown_142h { get; set; } // 0, 1, 256  (flags?)
        public uint Unknown_144h { get; set; } // 0x00000000
        public ulong Unknown_148h { get; set; } // 0x0000000000000000

        public Rsc8BoundBVH() : base(Rsc8BoundsType.GeometryBVH) { }

        private void TestBVHUnknowns()
        {
            if (Unknown_138h != 0)
            { }
            if (Unknown_140h != 0xFFFF)
            { }
            switch (Unknown_142h)
            {
                case 0:
                case 1:
                case 256:
                    break;
                default:
                    break;
            }
            if (Unknown_144h != 0)
            { }
            if (Unknown_148h != 0)
            { }

            if (BVH.Item != null)
            {
                var bvh = BVH.Item;
                if (bvh.BoundingBoxMin.XYZ() != BoxMin)
                { }
                if (bvh.BoundingBoxMax.XYZ() != BoxMax)
                { }
                //if (bvh.BoundingBoxCenter.XYZ() != BoxCenter)
                //{ }//these don't match
                if (bvh.Quantum.XYZ() != Quantum)
                { }
            }

        }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            BVH = reader.ReadPtrPtr<Rsc8BVH>();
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

#if DEBUG
            TestBVHUnknowns();
#endif
        }
        public override void Write(Rsc8DataWriter writer)
        {
            CalculateQuantum();//CenterGeom needs to be updated before building BVH!
            BuildBVH(false);
            base.Write(writer);
            writer.WritePtr(BVH);
            writer.WriteUInt64(Unknown_138h);
            writer.WriteUInt16(Unknown_140h);
            writer.WriteUInt16(Unknown_142h);
            writer.WriteUInt32(Unknown_144h);
            writer.WriteUInt64(Unknown_148h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Unknown_142h = reader.ReadUInt16("Unknown_142h");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            if (Unknown_142h != 0) writer.WriteUInt16("Unknown_142h", Unknown_142h);
        }


        public void BuildBVH(bool updateParent = true)
        {
            EnsurePolygons();
            if ((Polygons?.Length ?? 0) <= 0) //in some des_ drawables?
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc8Ptr<Rsc8BVH>(); //Position = BVH.Position
                return;
            }
            if (BVH.Item != null)
            {
                //var tnodes = BVHBuilder.Unbuild(BVH.Item);
            }

            var items = new List<Rsc8BVHBuilderItem>();
            var margin = new Vector3(Margin);
            for (int i = 0; i < Polygons.Length; i++)
            {
                var poly = Polygons[i];
                if (poly != null)
                {
                    var it = new Rsc8BVHBuilderItem();
                    it.Min = poly.BoxMin - margin;
                    it.Max = poly.BoxMax + margin;
                    it.Index = i;
                    it.Polygon = poly;
                    items.Add(it);
                }
            }

            var bvh = Rsc8BVHBuilder.Build(items, 4); //geometries have BVH item threshold of 4

            var newpolys = new Rsc8BoundPolygon[items.Count];
            var itemlookup = new short[items.Count];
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
                    poly.Index = i;
                    if (poly.Type == Rsc8BoundPolyType.Triangle)
                    {
                        ref var ptri = ref poly.Triangle;
                        ptri.edgeIndex1 = ((ptri.edgeIndex1 >= 0) && (ptri.edgeIndex1 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex1] : (short)-1;
                        ptri.edgeIndex2 = ((ptri.edgeIndex2 >= 0) && (ptri.edgeIndex2 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex2] : (short)-1;
                        ptri.edgeIndex3 = ((ptri.edgeIndex3 >= 0) && (ptri.edgeIndex3 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex3] : (short)-1;
                    }
                }
            }
            Polygons = newpolys;
            UpdatePolygonsData();

            //BoxMin = bvh.BoundingBoxMin.XYZ();
            //BoxMax = bvh.BoundingBoxMax.XYZ();
            //BoxCenter = bvh.BoundingBoxCenter.XYZ();
            //SphereCenter = BoxCenter;
            //SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new Rsc8Ptr<Rsc8BVH>() { Item = bvh };

            if (updateParent && (Parent != null)) //only update parent when live editing in world view!
            {
                Parent.BuildBVH();
            }
        }


    }
    [TC(typeof(EXP))] public class Rsc8BoundComposite : Rsc8Bounds
    {
        public override ulong BlockLength => 176;

        public Rsc8RawPtrArr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8RawArr<Matrix4x4> CurrentMatrices { get; set; }
        public Rsc8RawArr<Matrix4x4> LastMatrices { get; set; }
        public Rsc8RawArr<Rsc8BoundCompositeChildrenFlags> TypeAndIncludeFlags { get; set; }
        public Rsc8RawArr<Rsc8BoundCompositeChildrenFlags> OwnedTypeAndIncludeFlags { get; set; }
        public ushort MaxNumBounds { get; set; }
        public ushort NumBounds { get; set; }
        public uint Unknown_A4h { get; set; } // 0x00000000
        public Rsc8Ptr<Rsc8BVH> BVH { get; set; }

        public Rsc8Bounds[] ChildrenArr { get => Bounds.Items; }//this is just for the property grid..
        private bool NoBVH;//used when importing XML in the case where no BVH should be created

        public Rsc8BoundComposite() : base(Rsc8BoundsType.Composite) { }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            Bounds = reader.ReadRawPtrArrPtr<Rsc8Bounds>();
            CurrentMatrices = reader.ReadRawArrPtr<Matrix4x4>();
            LastMatrices = reader.ReadRawArrPtr<Matrix4x4>();
            TypeAndIncludeFlags = reader.ReadRawArrPtr<Rsc8BoundCompositeChildrenFlags>();
            OwnedTypeAndIncludeFlags = reader.ReadRawArrPtr<Rsc8BoundCompositeChildrenFlags>();
            MaxNumBounds = reader.ReadUInt16();
            NumBounds = reader.ReadUInt16();
            Unknown_A4h = reader.ReadUInt32();
            BVH = reader.ReadPtr<Rsc8BVH>();


            Bounds = reader.ReadRawPtrArrItems(Bounds, MaxNumBounds, Create);
            CurrentMatrices = reader.ReadRawArrItems(CurrentMatrices, MaxNumBounds);
            LastMatrices = reader.ReadRawArrItems(LastMatrices, MaxNumBounds);
            TypeAndIncludeFlags = reader.ReadRawArrItems(TypeAndIncludeFlags, MaxNumBounds);
            OwnedTypeAndIncludeFlags = reader.ReadRawArrItems(OwnedTypeAndIncludeFlags, MaxNumBounds);



            var childTransforms = CurrentMatrices.Items ?? LastMatrices.Items;
            var childFlags1 = TypeAndIncludeFlags.Items;
            var childFlags2 = (OwnedTypeAndIncludeFlags.Items != childFlags1) ? OwnedTypeAndIncludeFlags.Items : null;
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
                        child.CompositeFlags1 = ((childFlags1 != null) && (i < childFlags1.Length)) ? childFlags1[i] : new Rsc8BoundCompositeChildrenFlags();
                        child.CompositeFlags2 = ((childFlags2 != null) && (i < childFlags2.Length)) ? childFlags2[i] : new Rsc8BoundCompositeChildrenFlags();

                        //if ((child.CompositeFlags1.Flags1 != child.CompositeFlags2.Flags1) || (child.CompositeFlags1.Flags2 != child.CompositeFlags2.Flags2))
                        //{ } //no hits

                        child.PartTransform = new Matrix3x4(xform);


                        //only enable physics for things that peds should collide with..
                        //TODO: setup collision groups and use those instead!
                        var f = Rsc8BoundFlags.CF_PED_TYPE;
                        var g = child.CompositeFlags1.IncludeFlags;
                        var enable = (g & f) != 0;
                        child.DisablePhysics = !enable;
                    }
                }
            }



            PartChildren = children;
            UpdateBounds();


            if (Unknown_A4h != 0)
            { }
            if (CurrentMatrices.Position != LastMatrices.Position)
            { }//hits in yld (maybe also yft?)
            if (CurrentMatrices.Items != LastMatrices.Items)
            { }//hits in yld (maybe also yft?)
            if (TypeAndIncludeFlags.Position != OwnedTypeAndIncludeFlags.Position)
            { }//no hit currently - perhaps frgments use this?
        }
        public override void Write(Rsc8DataWriter writer)
        {
            UpdateStuffBeforeSaving();

            base.Write(writer);
            writer.WriteRawPtrArr(Bounds);
            writer.WriteRawArrPtr(CurrentMatrices);
            writer.WriteRawArrPtr(LastMatrices);//TODO: these should be packed into the same array as CurrentMatrices, but with extra offset in the pointer! see .yld files
            writer.WriteRawArrPtr(TypeAndIncludeFlags);//(probably same as above with these flags arrays)
            writer.WriteRawArrPtr(OwnedTypeAndIncludeFlags);
            writer.WriteUInt16(MaxNumBounds);
            writer.WriteUInt16(NumBounds);
            writer.WriteUInt32(Unknown_A4h);
            writer.WritePtr(BVH);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Bounds = new Rsc8RawPtrArr<Rsc8Bounds>() { Items = reader.ReadNodeArray("Bounds", Create) };
            NoBVH = reader.ReadBool("NoBVH");
        }
        public override void Write(MetaNodeWriter writer)
        {
            base.Write(writer);
            writer.WriteNodeArray("Bounds", Bounds.Items);
            
            if (((Bounds.Items?.Length ?? 0) >= 6) && (BVH.Item == null))
            {
                writer.WriteBool("NoBVH", true);//some (dynamic?) composites don't use a BVH.. need a signal for this
            }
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
            if (NoBVH)
            {
                BVH = new Rsc8Ptr<Rsc8BVH>();
                return;
            }
            var children = Bounds.Items;
            if (children == null)
            {
                BVH = new Rsc8Ptr<Rsc8BVH>();
                return;
            }
            if (children.Length <= 5) //composites only get BVHs if they have 6 or more children.
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc8Ptr<Rsc8BVH>();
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
            //        BVH = new Rsc8Ptr<Rsc8BVH>();
            //        return;
            //    }
            //}

            var items = new List<Rsc8BVHBuilderItem>();
            for (int i = 0; i < children.Length; i++)
            {
                var child = children[i];
                if (child != null)
                {
                    var cbox = new BoundingBox(child.BoxMin, child.BoxMax);
                    var tcbox = cbox.Transform(child.Transform);
                    var it = new Rsc8BVHBuilderItem();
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

            var bvh = Rsc8BVHBuilder.Build(items, 1, BoxMin, BoxMax); //composites have BVH item threshold of 1

            //BoxMin = bvh.BoundingBoxMin.XYZ();
            //BoxMax = bvh.BoundingBoxMax.XYZ();
            //BoxCenter = bvh.BoundingBoxCenter.XYZ();
            //SphereCenter = BoxCenter;
            //SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new Rsc8Ptr<Rsc8BVH>() { Item = bvh };

        }

        public void UpdateChildrenFlags()
        {
            var children = Bounds.Items;
            if (children == null)
            {
                TypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>();
                OwnedTypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>();
                return;
            }
            if (OwnerIsFragment)//don't use flags in fragments
            {
                TypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>();
                OwnedTypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>();
                return;
            }

            var cf1 = new List<Rsc8BoundCompositeChildrenFlags>();
            var cf2 = new List<Rsc8BoundCompositeChildrenFlags>();

            var usecf1 = false;
            var usecf2 = false;
            foreach (var child in children)
            {
                var f1 = new Rsc8BoundCompositeChildrenFlags();
                var f2 = new Rsc8BoundCompositeChildrenFlags();
                if (child != null)
                {
                    f1 = child.CompositeFlags1;
                    f2 = child.CompositeFlags2;
                    if ((f1.TypeFlags != 0) || (f1.IncludeFlags != 0))
                    {
                        usecf1 = true;
                    }
                    if ((f2.TypeFlags != 0) || (f2.IncludeFlags != 0))
                    {
                        usecf2 = true;
                    }
                }
                cf1.Add(f1);
                cf2.Add(f2);
            }

            TypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>() { Items = (usecf1 ? cf1.ToArray() : null) };
            OwnedTypeAndIncludeFlags = new Rsc8RawArr<Rsc8BoundCompositeChildrenFlags>() { Items = (usecf2 ? cf2.ToArray() : TypeAndIncludeFlags.Items) };
        }

        public void UpdateChildrenTransformations()
        {
            var children = Bounds.Items;
            if (children == null)
            {
                CurrentMatrices = new Rsc8RawArr<Matrix4x4>();
                LastMatrices = new Rsc8RawArr<Matrix4x4>();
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

                //if (OwnerIsFragment)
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

            var duplicate = false;

            CurrentMatrices = new Rsc8RawArr<Matrix4x4>() { Items = ct1.ToArray() };
            LastMatrices = new Rsc8RawArr<Matrix4x4>() { Items = (duplicate ? ct1.ToArray() : CurrentMatrices.Items) };

        }


    }
    [TC(typeof(EXP))] public struct Rsc8BoundCompositeChildrenFlags
    {
        public Rsc8BoundFlags TypeFlags { get; set; } //type(s) for this object
        public Rsc8BoundFlags IncludeFlags { get; set; } //what type(s) this object can collide with
        public override string ToString()
        {
            return TypeFlags.ToString() + ", " + IncludeFlags.ToString();
        }
    }
    [Flags] public enum Rsc8BoundFlags : ulong
    {
        NONE = 0ul,
        CF_VOID_TYPE_BIT = 1ul,
        CF_MAP_TYPE_WEAPON = 1ul << 1,
        CF_MAP_TYPE_MOVER = 1ul << 2,
        CF_MAP_TYPE_HORSE = 1ul << 3,
        CF_COVER_TYPE = 1ul << 4,
        CF_MAP_TYPE_VEHICLE = 1ul << 5,
        CF_VEHICLE_NON_BVH_TYPE = 1ul << 6,
        CF_VEHICLE_BVH_TYPE = 1ul << 7,
        CF_BOX_VEHICLE_TYPE = 1ul << 8,
        CF_PED_TYPE = 1ul << 9,
        CF_RAGDOLL_TYPE = 1ul << 10,
        CF_HORSE_TYPE = 1ul << 11,
        CF_HORSE_RAGDOLL_TYPE = 1ul << 12,
        CF_OBJECT_TYPE = 1ul << 13,
        CF_ENVCLOTH_OBJECT_TYPE = 1ul << 14,
        CF_PLANT_TYPE = 1ul << 15,
        CF_PROJECTILE_TYPE = 1ul << 16,
        CF_EXPLOSION_TYPE = 1ul << 17,
        CF_PICKUP_TYPE = 1ul << 18,
        CF_FOLIAGE_TYPE = 1ul << 19,
        CF_FORKLIFT_FORKS_TYPE = 1ul << 20,
        CF_WEAPON_TEST = 1ul << 21,
        CF_CAMERA_TEST = 1ul << 22,
        CF_AI_TEST = 1ul << 23,
        CF_SCRIPT_TEST = 1ul << 24,
        CF_WHEEL_TEST = 1ul << 25,
        CF_GLASS_TYPE = 1ul << 26,
        CF_RIVER_TYPE = 1ul << 27,
        CF_SMOKE_TYPE = 1ul << 28,
        CF_UNSMASHED_TYPE = 1ul << 29,
        CF_STAIR_SLOPE_TYPE = 1ul << 30,
        CF_DEEP_SURFACE_TYPE = 1ul << 31,
        CF_NO_HORSE_WALKABLE_TYPE = 1ul << 32,
        CF_MAP_TYPE_AI_MOVER = 1ul << 33,
        CF_HORSE_AVOIDANCE = 1ul << 34,
        CF_MAP_TYPE_CAMERA = 1ul << 35,
    }


    public enum Rsc8BoundPolyType : byte
    {
        Triangle = 0,
        Sphere = 1,
        Capsule = 2,
        Box = 3,
        Cylinder = 4,
    }
    public struct Rsc8BoundPolyTriangle
    {
        public float triArea;
        public ushort vertIndex1;
        public ushort vertIndex2;
        public ushort vertIndex3;
        public short edgeIndex1;
        public short edgeIndex2;
        public short edgeIndex3;
    }
    public struct Rsc8BoundPolySphere
    {
        public ushort vertIndex;
        public ushort sphereType;
        public float sphereRadius;
        public uint unused0;
        public uint unused1;
    }
    public struct Rsc8BoundPolyCapsule
    {
        public ushort vertIndex1;
        public ushort capsuleType;
        public float capsuleRadius;
        public ushort vertIndex2;
        public ushort unused0;
        public uint unused1;
    }
    public struct Rsc8BoundPolyBox
    {
        public uint boxType;
        public short vertIndex1;
        public short vertIndex2;
        public short vertIndex3;
        public short vertIndex4;
        public uint unused0;
    }
    public struct Rsc8BoundPolyCylinder
    {
        public ushort vertIndex1;
        public ushort cylinderType;
        public float cylinderRadius;
        public ushort vertIndex2;
        public ushort unused0;
        public uint unused1;
    }
    
    [TC(typeof(EXP))] public class Rsc8BoundPolygon //convenience class for doing operations on polygons
    {
        public int Index { get; set; }
        public Rsc8BoundGeometry Owner { get; private set; }
        public Rsc8BoundPolyType Type { get; private set; }
        public Rsc8BoundPolyBox Box;
        public Rsc8BoundPolySphere Sphere;
        public Rsc8BoundPolyCapsule Capsule;
        public Rsc8BoundPolyCylinder Cylinder;
        public Rsc8BoundPolyTriangle Triangle;
        public Rsc8BoundMaterial Material
        {
            get
            {
                //return Owner?.GetMaterial(Index) ?? new Rsc8BoundMaterial();
                return Owner?.GetMaterialByIndex(MaterialIndex) ?? new Rsc8BoundMaterial();
            }
        }
        public int MaterialIndex { get; set; }
        public Vector3 BoxMin
        { 
            get
            {
                switch (Type)
                {
                    case Rsc8BoundPolyType.Box: return Vector3.Min(Vector3.Min(Vector3.Min(GetVertex(Box.vertIndex1), GetVertex(Box.vertIndex2)), GetVertex(Box.vertIndex3)), GetVertex(Box.vertIndex4));
                    case Rsc8BoundPolyType.Sphere: return GetVertex(Sphere.vertIndex) - new Vector3(Sphere.sphereRadius);
                    case Rsc8BoundPolyType.Capsule: return Vector3.Min(GetVertex(Capsule.vertIndex1), GetVertex(Capsule.vertIndex2)) - new Vector3(Capsule.capsuleRadius);
                    case Rsc8BoundPolyType.Cylinder: return Vector3.Min(GetVertex(Cylinder.vertIndex1), GetVertex(Cylinder.vertIndex2)) - new Vector3(Cylinder.cylinderRadius);//not perfect but meh
                    case Rsc8BoundPolyType.Triangle: return Vector3.Min(Vector3.Min(GetVertex(Triangle.vertIndex1), GetVertex(Triangle.vertIndex2)), GetVertex(Triangle.vertIndex3));
                    default: return Vector3.Zero;
                }
            }
        }
        public Vector3 BoxMax
        {
            get
            {
                switch (Type)
                {
                    case Rsc8BoundPolyType.Box: return Vector3.Max(Vector3.Max(Vector3.Max(GetVertex(Box.vertIndex1), GetVertex(Box.vertIndex2)), GetVertex(Box.vertIndex3)), GetVertex(Box.vertIndex4));
                    case Rsc8BoundPolyType.Sphere: return GetVertex(Sphere.vertIndex) + new Vector3(Sphere.sphereRadius);
                    case Rsc8BoundPolyType.Capsule: return Vector3.Max(GetVertex(Capsule.vertIndex1), GetVertex(Capsule.vertIndex2)) + new Vector3(Capsule.capsuleRadius);
                    case Rsc8BoundPolyType.Cylinder: return Vector3.Max(GetVertex(Cylinder.vertIndex1), GetVertex(Cylinder.vertIndex2)) + new Vector3(Cylinder.cylinderRadius);//not perfect but meh
                    case Rsc8BoundPolyType.Triangle: return Vector3.Max(Vector3.Max(GetVertex(Triangle.vertIndex1), GetVertex(Triangle.vertIndex2)), GetVertex(Triangle.vertIndex3));
                    default: return Vector3.Zero;
                }
            }
        }

        public Rsc8BoundPolygon(Rsc8BoundPolyType type, Rsc8BoundGeometry owner, int index)
        {
            Type = type;
            Owner = owner;
            Index = index;
        }
        public Rsc8BoundPolygon(string str, Rsc8BoundGeometry owner, int index)
        {
            Owner = owner;
            Index = index;
            MetaString = str;
        }

        public void Read(byte[] data, int offset)
        {
            switch (Type)
            {
                case Rsc8BoundPolyType.Box: Box = BufferUtil.ReadStruct<Rsc8BoundPolyBox>(data, offset); break;
                case Rsc8BoundPolyType.Sphere: Sphere = BufferUtil.ReadStruct<Rsc8BoundPolySphere>(data, offset); break;
                case Rsc8BoundPolyType.Capsule: Capsule = BufferUtil.ReadStruct<Rsc8BoundPolyCapsule>(data, offset); break;
                case Rsc8BoundPolyType.Cylinder: Cylinder= BufferUtil.ReadStruct<Rsc8BoundPolyCylinder>(data, offset); break;
                case Rsc8BoundPolyType.Triangle: Triangle = BufferUtil.ReadStruct<Rsc8BoundPolyTriangle>(data, offset); break;
                default:
                    break;
            }
        }
        public void Write(byte[] data, int offset)
        {
            switch (Type)
            {
                case Rsc8BoundPolyType.Box: BufferUtil.WriteStruct(data, offset, ref Box); break;
                case Rsc8BoundPolyType.Sphere: BufferUtil.WriteStruct(data, offset, ref Sphere); break;
                case Rsc8BoundPolyType.Capsule: BufferUtil.WriteStruct(data, offset, ref Capsule); break;
                case Rsc8BoundPolyType.Cylinder: BufferUtil.WriteStruct(data, offset, ref Cylinder); break;
                case Rsc8BoundPolyType.Triangle: BufferUtil.WriteStruct(data, offset, ref Triangle); break;
                default:
                    break;
            }
        }

        public string MetaString
        {
            get
            {
                switch (Type)
                {
                    case Rsc8BoundPolyType.Box: return $"Box {MaterialIndex} {Box.vertIndex1} {Box.vertIndex2} {Box.vertIndex3} {Box.vertIndex4}";
                    case Rsc8BoundPolyType.Sphere: return $"Sph {MaterialIndex} {Sphere.vertIndex} {FloatUtil.ToString(Sphere.sphereRadius)}";
                    case Rsc8BoundPolyType.Capsule: return $"Cap {MaterialIndex} {Capsule.vertIndex1} {Capsule.vertIndex2} {FloatUtil.ToString(Capsule.capsuleRadius)}";
                    case Rsc8BoundPolyType.Cylinder: return $"Cyl {MaterialIndex} {Cylinder.vertIndex1} {Cylinder.vertIndex2} {FloatUtil.ToString(Cylinder.cylinderRadius)}";
                    case Rsc8BoundPolyType.Triangle: return $"Tri {MaterialIndex} {Triangle.vertIndex1} {Triangle.vertIndex2} {Triangle.vertIndex3}";
                    default: return null;
                }
            }
            set
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length < 2) return;
                var type = parts[0];
                int.TryParse(parts[1], out var matInd);
                MaterialIndex = matInd;
                switch (type)
                {
                    case "Box":
                        Type = Rsc8BoundPolyType.Box;
                        if (parts.Length >= 6)
                        {
                            short.TryParse(parts[2], out Box.vertIndex1);
                            short.TryParse(parts[3], out Box.vertIndex2);
                            short.TryParse(parts[4], out Box.vertIndex3);
                            short.TryParse(parts[5], out Box.vertIndex4);
                        }
                        break;
                    case "Sph":
                        Type = Rsc8BoundPolyType.Sphere;
                        if (parts.Length >= 4)
                        {
                            ushort.TryParse(parts[2], out Sphere.vertIndex);
                            FloatUtil.TryParse(parts[3], out Sphere.sphereRadius);
                        }
                        break;
                    case "Cap":
                        Type = Rsc8BoundPolyType.Capsule;
                        if (parts.Length >= 5)
                        {
                            ushort.TryParse(parts[2], out Capsule.vertIndex1);
                            ushort.TryParse(parts[3], out Capsule.vertIndex2);
                            FloatUtil.TryParse(parts[4], out Capsule.capsuleRadius);
                        }
                        break;
                    case "Cyl":
                        Type = Rsc8BoundPolyType.Cylinder;
                        if (parts.Length >= 5)
                        {
                            ushort.TryParse(parts[2], out Cylinder.vertIndex1);
                            ushort.TryParse(parts[3], out Cylinder.vertIndex2);
                            FloatUtil.TryParse(parts[4], out Cylinder.cylinderRadius);
                        }
                        break;
                    case "Tri":
                        Type = Rsc8BoundPolyType.Triangle;
                        if (parts.Length >= 5)
                        {
                            ushort.TryParse(parts[2], out Triangle.vertIndex1);
                            ushort.TryParse(parts[3], out Triangle.vertIndex2);
                            ushort.TryParse(parts[4], out Triangle.vertIndex3);
                        }
                        break;
                }
            }
        }


        public Vector3 GetVertex(int i)
        {
            return (Owner != null) ? Owner.GetVertexPos(i) : Vector3.Zero;
        }


        public void SetEdgeIndex(int edgeid, short polyindex)
        {
            if (Type != Rsc8BoundPolyType.Triangle) return;
            switch (edgeid)
            {
                case 1:
                    if (Triangle.edgeIndex1 != polyindex)
                    { }
                    Triangle.edgeIndex1 = polyindex;
                    break;
                case 2:
                    if (Triangle.edgeIndex2 != polyindex)
                    { }
                    Triangle.edgeIndex2 = polyindex;
                    break;
                case 3:
                    if (Triangle.edgeIndex3 != polyindex)
                    { }
                    Triangle.edgeIndex3 = polyindex;
                    break;
                default:
                    break;
            }
        }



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
    }
    [TC(typeof(EXP))] public struct Rsc8BoundEdgeRef //convenience struct for updating edge indices
    {
        public int Vertex1 { get; set; }
        public int Vertex2 { get; set; }

        public Rsc8BoundEdgeRef(int i1, int i2)
        {
            Vertex1 = Math.Min(i1, i2);
            Vertex2 = Math.Max(i1, i2);
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundEdge //convenience class for updating edge indices
    {
        public Rsc8BoundPolygon Triangle1 { get; set; }
        public Rsc8BoundPolygon Triangle2 { get; set; }
        public int EdgeID1 { get; set; }
        public int EdgeID2 { get; set; }

        public Rsc8BoundEdge(Rsc8BoundPolygon t1, int e1)
        {
            Triangle1 = t1;
            EdgeID1 = e1;
        }
    }


    [TC(typeof(EXP))] public class Rsc8BVH : Rsc8BlockBase
    {
        public override ulong BlockLength => 112;
        public Vector4 BoundingBoxMin { get; set; }
        public Vector4 BoundingBoxMax { get; set; }
        public Vector4 BoundingBoxCenter { get; set; }
        public Vector4 QuantumInverse { get; set; }
        public Vector4 Quantum { get; set; } // bounding box dimension / 2^16
        public Rsc8Arr32<Rsc8BVHNode> Nodes { get; set; }
        public ulong Unknown_60h { get; set; } // 0x0000000000000000
        public ulong Unknown_68h { get; set; } // 0x0000000000000000
        //public Rsc8Arr<Rsc8BVHTreeInfo> Trees { get; set; }//TODO: where have the trees gone??? - maybe after the end the nodes array...?

        public override void Read(Rsc8DataReader reader)
        {
            BoundingBoxMin = reader.ReadVector4();
            BoundingBoxMax = reader.ReadVector4();
            BoundingBoxCenter = reader.ReadVector4();
            QuantumInverse = reader.ReadVector4();
            Quantum = reader.ReadVector4();
            Nodes = reader.ReadArr32<Rsc8BVHNode>();
            Unknown_60h = reader.ReadUInt64();
            Unknown_68h = reader.ReadUInt64();
            //Trees = reader.ReadArr<Rsc8BVHTreeInfo>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteVector4(BoundingBoxMin);
            writer.WriteVector4(BoundingBoxMax);
            writer.WriteVector4(BoundingBoxCenter);
            writer.WriteVector4(QuantumInverse);
            writer.WriteVector4(Quantum);
            writer.WriteArr32(Nodes);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt64(Unknown_68h);
            //writer.Write(Trees);
        }

    }
    [TC(typeof(EXP))] public struct Rsc8BVHTreeInfo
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
    [TC(typeof(EXP))] public struct Rsc8BVHNode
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

    public class Rsc8BVHBuilder
    {
        public static int MaxNodeItemCount = 4; //item threshold: 1 for composites, 4 for geometries
        public static int MaxTreeNodeCount = 127; //max number of nodes found in any tree


        public static Rsc8BVH Build(List<Rsc8BVHBuilderItem> items, int itemThreshold, Vector3? forceMin = null, Vector3? forceMax = null)
        {
            if (items == null) return null;
            var bvh = new Rsc8BVH();
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            var nodes = new List<Rsc8BVHBuilderNode>();
            var trees = new List<Rsc8BVHBuilderNode>();
            var iteml = new List<Rsc8BVHBuilderItem>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;
                iteml.Add(item);
                min = Vector3.Min(min, item.Min);
                max = Vector3.Max(max, item.Max);
            }
            if (forceMin != null) min = forceMin.Value;
            if (forceMax != null) max = forceMax.Value;
            var cen = (min + max) * 0.5f;
            bvh.BoundingBoxMin = new Vector4(min, 1e-45f);
            bvh.BoundingBoxMax = new Vector4(max, 0);
            bvh.BoundingBoxCenter = new Vector4(cen, 0);
            bvh.Quantum = new Vector4(Vector3.Max((min - cen).Abs(), (max - cen).Abs()) / 32767.0f, 0);
            bvh.QuantumInverse = new Vector4(new Vector3(1.0f) / bvh.Quantum.XYZ(), float.NaN);

            var root = new Rsc8BVHBuilderNode();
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

            var bvhtrees = new List<Rsc8BVHTreeInfo>();
            var bvhnodes = new List<Rsc8BVHNode>();
            var qi = bvh.QuantumInverse.XYZ();
            var c = bvh.BoundingBoxCenter.XYZ();
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var id = ((node.Items?.Count ?? 0) > 0) ? node.Items[0].Index : 0;
                var tn = node.TotalNodes;
                var bn = new Rsc8BVHNode();
                bn.Min = (node.Min - c) * qi;
                bn.Max = (node.Max - c) * qi;
                bn.ItemCount = (short)((tn <= 1) ? node.TotalItems : 0);
                bn.ItemId = (short)((tn <= 1) ? id : node.TotalNodes);
                bvhnodes.Add(bn);
            }

            for (int i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                var bt = new Rsc8BVHTreeInfo();
                bt.Min = (tree.Min - c) * qi;
                bt.Max = (tree.Max - c) * qi;
                bt.NodeIndex1 = (short)tree.Index;
                bt.NodeIndex2 = (short)(tree.Index + tree.TotalNodes);
                bvhtrees.Add(bt);
            }


            var nodecount = bvhnodes.Count;
            if (itemThreshold <= 1) //for composites, capacity needs to be (numchildren*2)+1, with empty nodes filling up the space..
            {
                var capacity = (items.Count * 2) + 1;
                var emptynode = new Rsc8BVHNode();
                emptynode.ItemId = 1;
                while (bvhnodes.Count < capacity)
                {
                    bvhnodes.Add(emptynode);
                }
            }

            bvh.Nodes = new Rsc8Arr32<Rsc8BVHNode>(bvhnodes.ToArray()) { Count = (uint)nodecount };
            //bvh.Trees = new Rsc8Arr<Rsc8BVHTreeInfo>(bvhtrees.ToArray());

            return bvh;
        }

        public static Rsc8BVHBuilderNode[] Unbuild(Rsc8BVH bvh)
        {
            //TODO: fix this for RDR...
            //if ((bvh?.Trees.Items == null) || (bvh?.Nodes.Items == null)) return null;

            var nodes = new List<Rsc8BVHBuilderNode>();
            //foreach (var tree in bvh.Trees.Items)
            //{
            //    var bnode = new Rsc8BVHBuilderNode();
            //    bnode.Unbuild(bvh, tree.NodeIndex1, tree.NodeIndex2);
            //    nodes.Add(bnode);
            //    //MaxTreeNodeCount = Math.Max(MaxTreeNodeCount, tree.NodeIndex2 - tree.NodeIndex1);
            //}
            return nodes.ToArray();
        }

    }
    public class Rsc8BVHBuilderNode
    {
        public List<Rsc8BVHBuilderNode> Children;
        public List<Rsc8BVHBuilderItem> Items;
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

            var l1 = new List<Rsc8BVHBuilderItem>();
            var l2 = new List<Rsc8BVHBuilderItem>();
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
                var l3 = new List<Rsc8BVHBuilderItem>();//we can recover from this...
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
            Children = new List<Rsc8BVHBuilderNode>();

            var n1 = new Rsc8BVHBuilderNode();
            n1.Items = l1;
            n1.Build(itemThreshold);
            Children.Add(n1);

            var n2 = new Rsc8BVHBuilderNode();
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
        public void GatherNodes(List<Rsc8BVHBuilderNode> nodes)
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
        public void GatherTrees(List<Rsc8BVHBuilderNode> trees)
        {
            if ((TotalNodes > Rsc8BVHBuilder.MaxTreeNodeCount) && ((Children?.Count ?? 0) > 0))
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

        public void Unbuild(Rsc8BVH bvh, int nodeIndex1, int nodeIndex2)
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
                    Children = new List<Rsc8BVHBuilderNode>();
                    var cind1 = nodeind + 1;
                    var lcind = nodeind + node.ItemId; //(child node count)
                    while (cind1 < lcind)
                    {
                        var cnode = nodeitems[cind1];
                        var ccount = (cnode.ItemCount <= 0) ? cnode.ItemId : 1;
                        var cind2 = cind1 + ccount;
                        var chi = new Rsc8BVHBuilderNode();
                        chi.Unbuild(bvh, cind1, cind2);
                        Children.Add(chi);
                        cind1 = cind2;
                    }
                    nodeind += node.ItemId;
                }
                else //leaf node, with polygons
                {
                    Items = new List<Rsc8BVHBuilderItem>();
                    for (int i = 0; i < node.ItemCount; i++)
                    {
                        var item = new Rsc8BVHBuilderItem();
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
    public class Rsc8BVHBuilderItem
    {
        public Vector3 Min;
        public Vector3 Max;
        public int Index;
        public Rsc8Bounds Bounds;
        public Rsc8BoundPolygon Polygon;
    }



    [Flags] public enum Rsc8BoundMaterialFlags : ushort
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
    [TC(typeof(EXP))] public struct Rsc8BoundMaterial : MetaNode
    {
        public Rsc8BoundMaterial1 Data1;
        public Rsc8BoundMaterial2 Data2;

        public void Read(MetaNodeReader reader)
        {
            Data1.Read(reader);
            Data2.Read(reader);
        }
        public void Write(MetaNodeWriter writer)
        {
            Data1.Write(writer);
            Data2.Write(writer);
        }

        public override string ToString()
        {
            return $"{Data1} | {Data2}";
        }
    }
    [TC(typeof(EXP))] public struct Rsc8BoundMaterial1
    {
        public uint Data;

        public ushort Hash
        {
            get => (ushort)(Data & 0xFFFFu);
            set => Data = ((Data & 0xFFFF0000u) | (value & 0xFFFFu));
        }
        public byte ProceduralId
        {
            get => (byte)((Data >> 16) & 0xFFu);
            set => Data = ((Data & 0xFF00FFFFu) | ((value & 0xFFu) << 16));
        }
        public byte RoomId
        {
            get => (byte)((Data >> 24) & 0x1Fu);
            set => Data = ((Data & 0xE0FFFFFFu) | ((value & 0x1Fu) << 24));
        }
        public byte PedDensity
        {
            get => (byte)((Data >> 29) & 0x7u);
            set => Data = ((Data & 0x1FFFFFFFu) | ((value & 0x7u) << 29));
        }

        public Rsc8BoundsMaterialData Material
        {
            get
            {
                return Rsc8BoundsMaterialTypes.GetMaterial(Hash);
            }
        }
        public Colour Colour
        {
            get
            {
                var m = Material;
                if (m != null) return m.Colour;
                return Colour.Red;
            }
        }
        public string Name
        {
            get
            {
                return Material?.Name ?? Hash.ToString();
            }
            set
            {
                if (string.IsNullOrEmpty(value)) Hash = 0;
                else Hash = Rsc8BoundsMaterialTypes.GetMaterialHash(value);
            }
        }

        public Rsc8BoundMaterial1(uint v)
        {
            Data = v;
        }
        public Rsc8BoundMaterial1(MetaNodeReader reader, string prefix = "")
        {
            Read(reader, prefix);
        }

        public void Read(MetaNodeReader reader, string prefix = "")
        {
            //Hash = reader.ReadUInt16(prefix + "Hash");
            Name = reader.ReadString(prefix + "Name");
            ProceduralId = reader.ReadByte(prefix + "ProcID");
            RoomId = reader.ReadByte(prefix + "RoomID");
            PedDensity = reader.ReadByte(prefix + "PedDens");
        }
        public void Write(MetaNodeWriter writer, string prefix = "")
        {
            //if (Hash != 0) writer.WriteUInt16(prefix + "Hash", Hash);
            if (Hash != 0) writer.WriteString(prefix + "Name", Name);
            if (ProceduralId != 0) writer.WriteByte(prefix + "ProcID", ProceduralId);
            if (RoomId != 0) writer.WriteByte(prefix + "RoomID", RoomId);
            if (PedDensity != 0) writer.WriteByte(prefix + "PedDens", PedDensity);
        }

        public override string ToString()
        {
            return (Material?.Name ?? "###ERROR###") + ": " + Hash.ToString() + ", " + ProceduralId.ToString() + ", " + RoomId.ToString() + ", " + PedDensity.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc8BoundMaterial2
    {
        public uint Data;

        public Rsc8BoundMaterialFlags Flags
        {
            get => (Rsc8BoundMaterialFlags)(Data & 0xFFFFu);
            set
            {
                Data = (Data & 0xFFFF0000u) | ((ushort)value & 0xFFFFu);
            }
        }
        public ushort Unk
        {
            get => (ushort)((Data >> 16) & 0xFFFFu);
            set => Data = ((Data & 0x0000FFFFu) | ((value & 0xFFFFu) << 16));
        }

        public Rsc8BoundMaterial2(uint v)
        {
            Data = v;
        }
        public Rsc8BoundMaterial2(MetaNodeReader reader, string prefix = "")
        {
            Read(reader, prefix);
        }

        public void Read(MetaNodeReader reader, string prefix = "")
        {
            Flags = reader.ReadEnum(prefix + "Flags", Rsc8BoundMaterialFlags.NONE);
            Unk = reader.ReadUInt16(prefix + "Unk");
        }
        public void Write(MetaNodeWriter writer, string prefix = "")
        {
            if (Flags != Rsc8BoundMaterialFlags.NONE) writer.WriteEnum(prefix + "Flags", Flags);
            if (Unk != 0) writer.WriteUInt16(prefix + "Unk", Unk);
        }

        public override string ToString()
        {
            return Flags.ToString() + ", " + Unk.ToString();
        }
    }
    [TC(typeof(EXP))] public class Rsc8BoundsMaterialData
    {
        public string Name { get; set; }
        public string Filter { get; set; }
        public string VFXGroup { get; set; }
        public string VFXDisturbanceType { get; set; }
        public string RumbleProfile { get; set; }
        public string ReactWeaponType { get; set; }
        public float Friction { get; set; }
        public float Elasticity { get; set; }
        public float Density { get; set; }
        public float TireGrip { get; set; }
        public float WetGripMult { get; set; }
        public float TireDrag { get; set; }
        public float TopSpeedMult { get; set; }
        public float Softness { get; set; }
        public float PenetrationResistance { get; set; }
        public string Flags { get; set; }

        public Colour Colour { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
    public static class Rsc8BoundsMaterialTypes
    {
        public static List<Rsc8BoundsMaterialData> Materials;
        public static Dictionary<ushort, Rsc8BoundsMaterialData> MaterialsByHash;
        public static Dictionary<string, Rsc8BoundsMaterialData> MaterialsByName;

        public static void Init(Rpf8FileManager fman)
        {
            //Core.Engine.Console.Write("Rsc8BoundsMaterialTypes", "Initialising Bounds Material Types...");

            var list = new List<Rsc8BoundsMaterialData>();
            string filename = "common_0.rpf\\data\\materials\\materials.meta";

            ////######## TODO: correctly handle DLC
            //if (fman.EnableDlc)
            {
                filename = "update_1.rpf\\common\\data\\materials\\materials.meta";
            }

            var xml = fman.GetFileXml(filename);
            AddMaterialsDat(xml, list);

            Materials = list;

            var dict = new Dictionary<ushort, Rsc8BoundsMaterialData>();
            var dict2 = new Dictionary<string, Rsc8BoundsMaterialData>();
            foreach (var m in list)
            {
                var h = GetMaterialHash(m.Name);
                dict[h] = m;
                dict2[m.Name] = m;
            }
            MaterialsByHash = dict;
            MaterialsByName = dict2;
        }

        private static void AddMaterialsDat(XmlDocument xml, List<Rsc8BoundsMaterialData> list)
        {
            list.Clear();
            if (xml == null) return;

            var materials = xml.DocumentElement.SelectNodes("materials/Item");
            foreach (XmlElement item in materials)
            {
                var d = new Rsc8BoundsMaterialData();
                d.Name = Xml.GetChildInnerText(item, "name");
                d.Filter = Xml.GetChildInnerText(item, "filter");
                d.VFXGroup = Xml.GetChildInnerText(item, "vfxGroup");
                d.VFXDisturbanceType = Xml.GetChildInnerText(item, "vfxDisturbanceType");
                d.RumbleProfile = Xml.GetChildInnerText(item, "rumbleProfile");
                d.ReactWeaponType = Xml.GetChildInnerText(item, "reactWeaponType");
                d.Friction = Xml.GetChildFloatAttribute(item, "friction");
                d.Elasticity = Xml.GetChildFloatAttribute(item, "elasticity");
                d.Density = Xml.GetChildFloatAttribute(item, "density");
                d.TireGrip = Xml.GetChildFloatAttribute(item, "tireGrip");
                d.WetGripMult = Xml.GetChildFloatAttribute(item, "wetGripMult");
                d.TireDrag = Xml.GetChildFloatAttribute(item, "tireDrag");
                d.TopSpeedMult = Xml.GetChildFloatAttribute(item, "topSpeedMult");
                d.Softness = Xml.GetChildFloatAttribute(item, "softness");
                d.PenetrationResistance = Xml.GetChildFloatAttribute(item, "penetrationResistance");
                d.Flags = Xml.GetChildInnerText(item, "flags");

                d.Colour = CreateMaterialColour(d.VFXGroup);

                list.Add(d);
            }

            //StringBuilder sb = new StringBuilder();
            //foreach (var d in list)
            //{
            //    sb.AppendLine(d.Name);
            //}
            //string names = sb.ToString();

        }

        private static Colour CreateMaterialColour(string fxgroup)
        {
            switch (fxgroup)
            {
                case "VFXGROUP_VOID": return new Colour(0, 0, 0);
                case "VFXGROUP_CONCRETE": return new Colour(145, 145, 145);
                case "VFXGROUP_TARMAC": return new Colour(90, 90, 90);
                case "VFXGROUP_STONE": return new Colour(185, 185, 185);
                case "VFXGROUP_STONE_DIRT": return new Colour(180, 175, 165);
                case "VFXGROUP_PAVING": return new Colour(200, 165, 130);
                case "VFXGROUP_BRICK": return new Colour(195, 95, 30);
                case "VFXGROUP_SANDSTONE": return new Colour(215, 195, 150);
                case "VFXGROUP_SANDSTONE_BRITTLE": return new Colour(205, 180, 120);
                case "VFXGROUP_GRAVEL": return new Colour(235, 235, 235);
                case "VFXGROUP_GRAVEL_LARGE": return new Colour(235, 235, 235);
                case "VFXGROUP_GRAVEL_MUDDY": return new Colour(235, 215, 215);
                case "VFXGROUP_GRAVEL_DEEP": return new Colour(235, 225, 225);
                case "VFXGROUP_GRAVEL_MUDDY_DEEP": return new Colour(225, 225, 225);
                case "VFXGROUP_GRAVEL_DIRT": return new Colour(245, 235, 235);
                case "VFXGROUP_GRAVEL_GRASS": return new Colour(235, 255, 235);
                case "VFXGROUP_MUD_HARD": return new Colour(115, 105, 85);
                case "VFXGROUP_MUD_SOFT": return new Colour(105, 95, 75);
                case "VFXGROUP_MUD_DEEP": return new Colour(105, 95, 75);
                case "VFXGROUP_MUD_UNDERWATER": return new Colour(75, 65, 50);
                case "VFXGROUP_MARSH": return new Colour(105, 155, 75);
                case "VFXGROUP_MARSH_DEEP": return new Colour(95, 145, 65);
                case "VFXGROUP_CLAY": return new Colour(160, 160, 160);
                case "VFXGROUP_DIRT_DRY": return new Colour(175, 160, 140);
                case "VFXGROUP_DIRT_DRY_DEEP": return new Colour(165, 150, 130);
                case "VFXGROUP_DIRT_GRASS": return new Colour(165, 180, 130);
                case "VFXGROUP_SOIL": return new Colour(105, 115, 75);
                case "VFXGROUP_SOIL_DEEP": return new Colour(95, 105, 65);
                case "VFXGROUP_SAND_COMPACT": return new Colour(250, 240, 220);
                case "VFXGROUP_SAND_WET": return new Colour(190, 185, 165);
                case "VFXGROUP_SAND_DRY_DEEP": return new Colour(120, 110, 95);
                case "VFXGROUP_SAND_WET_DEEP": return new Colour(110, 100, 85);
                case "VFXGROUP_QUICKSAND": return new Colour(130, 120, 105);
                case "VFXGROUP_TAR_PIT": return new Colour(80, 80, 80);
                case "VFXGROUP_ICE": return new Colour(200, 250, 255);
                case "VFXGROUP_SNOW_LOOSE": return new Colour(255, 255, 255);
                case "VFXGROUP_SNOW_COMPACT": return new Colour(255, 255, 255);
                case "VFXGROUP_SLUSH": return new Colour(235, 255, 255);
                case "VFXGROUP_MANURE": return new Colour(110, 70, 70);
                case "VFXGROUP_MOSS": return new Colour(110, 190, 110);
                case "VFXGROUP_ASH": return new Colour(110, 110, 110);
                case "VFXGROUP_COAL": return new Colour(30, 30, 30);
                case "VFXGROUP_WOOD": return new Colour(155, 130, 95);
                case "VFXGROUP_WOOD_POLISHED": return new Colour(155, 130, 95);
                case "VFXGROUP_WOOD_ROTTEN": return new Colour(155, 130, 95);
                case "VFXGROUP_WOOD_BURNING": return new Colour(155, 130, 95);
                case "VFXGROUP_WOOD_BURNT": return new Colour(155, 130, 95);
                case "VFXGROUP_WOOD_DUSTY": return new Colour(165, 145, 110);
                case "VFXGROUP_WOOD_SPLINTER": return new Colour(170, 150, 125);
                case "VFXGROUP_WOOD_SOLID_SMALL": return new Colour(155, 130, 95);
                case "VFXGROUP_METAL": return new Colour(155, 180, 190);
                case "VFXGROUP_METAL_THIN": return new Colour(155, 180, 190);
                case "VFXGROUP_METAL_SOLID_SMALL": return new Colour(155, 180, 190);
                case "VFXGROUP_CERAMIC": return new Colour(220, 210, 195);
                case "VFXGROUP_MARBLE": return new Colour(195, 155, 145);
                case "VFXGROUP_LAMINATE": return new Colour(240, 230, 185);
                case "VFXGROUP_CARPET_FABRIC": return new Colour(250, 100, 100);
                case "VFXGROUP_CARPET_FABRIC_DUSTY": return new Colour(250, 100, 100);
                case "VFXGROUP_LINOLEUM": return new Colour(205, 150, 80);
                case "VFXGROUP_PLASTER_BRITTLE": return new Colour(225, 225, 225);
                case "VFXGROUP_RUBBER": return new Colour(70, 70, 70);
                case "VFXGROUP_PLASTIC": return new Colour(255, 250, 210);
                case "VFXGROUP_PLASTIC_HOLLOW": return new Colour(255, 250, 210);
                case "VFXGROUP_CARDBOARD": return new Colour(120, 115, 95);
                case "VFXGROUP_PAPER": return new Colour(230, 225, 220);
                case "VFXGROUP_MATTRESS_FOAM": return new Colour(230, 235, 240);
                case "VFXGROUP_FEATHERS": return new Colour(230, 230, 230);
                case "VFXGROUP_LEATHER": return new Colour(150, 100, 85);
                case "VFXGROUP_WICKER": return new Colour(180, 130, 105);
                case "VFXGROUP_TERRACOTTA": return new Colour(220, 180, 105);
                case "VFXGROUP_HEMP_SACK": return new Colour(180, 140, 115);
                case "VFXGROUP_GRASS": return new Colour(130, 205, 75);
                case "VFXGROUP_GRASS_DEAD": return new Colour(190, 205, 150);
                case "VFXGROUP_GRASS_LUSH": return new Colour(130, 235, 75);
                case "VFXGROUP_GRASS_SHORT": return new Colour(130, 205, 75);
                case "VFXGROUP_CROP_HUSK": return new Colour(240, 205, 125);
                case "VFXGROUP_HAY": return new Colour(240, 205, 125);
                case "VFXGROUP_BUSHES": return new Colour(85, 160, 30);
                case "VFXGROUP_BUSHES_SPARSE": return new Colour(85, 160, 30);
                case "VFXGROUP_BUSHES_DENSE": return new Colour(85, 160, 30);
                case "VFXGROUP_TREE_BARK": return new Colour(115, 100, 70);
                case "VFXGROUP_TREE_PINE": return new Colour(115, 100, 70);
                case "VFXGROUP_TREE_PINE_SNOW": return new Colour(145, 130, 100);
                case "VFXGROUP_FLOWERS": return new Colour(200, 180, 190);
                case "VFXGROUP_TWIGS": return new Colour(90, 100, 50);
                case "VFXGROUP_LEAVES": return new Colour(70, 100, 50);
                case "VFXGROUP_LEAVES_TOBACCO": return new Colour(70, 100, 50);
                case "VFXGROUP_LEAVES_MAPLE": return new Colour(70, 100, 50);
                case "VFXGROUP_LEAVES_OAK": return new Colour(70, 100, 50);
                case "VFXGROUP_LEAVES_FICUS": return new Colour(70, 100, 50);
                case "VFXGROUP_PINE_NEEDLES": return new Colour(90, 100, 60);
                case "VFXGROUP_CACTUS": return new Colour(110, 195, 55);
                case "VFXGROUP_CLOTH": return new Colour(230, 235, 235);
                case "VFXGROUP_GLASS": return new Colour(205, 240, 255);
                case "VFXGROUP_GLASS_SHOOT_THROUGH": return new Colour(205, 240, 255);
                case "VFXGROUP_GLASS_BULLETPROOF": return new Colour(205, 240, 255);
                case "VFXGROUP_CAR_GLASS": return new Colour(210, 245, 245);
                case "VFXGROUP_CAR_METAL": return new Colour(255, 255, 255);
                case "VFXGROUP_CAR_WOOD": return new Colour(155, 130, 95);
                case "VFXGROUP_CAR_PLASTIC": return new Colour(255, 255, 255);
                case "VFXGROUP_PUDDLE": return new Colour(55, 145, 230);
                case "VFXGROUP_LIQUID_WATER": return new Colour(55, 145, 230);
                case "VFXGROUP_LIQUID_BLOOD": return new Colour(205, 5, 5);
                case "VFXGROUP_LIQUID_OIL": return new Colour(80, 65, 65);
                case "VFXGROUP_LIQUID_PETROL": return new Colour(70, 100, 120);
                case "VFXGROUP_GENERIC": return new Colour(255, 0, 255);
                case "VFXGROUP_FRESH_MEAT": return new Colour(255, 55, 20);
                case "VFXGROUP_DRIED_MEAT": return new Colour(185, 100, 85);
                case "VFXGROUP_PELT_FUR": return new Colour(185, 130, 95);
                case "VFXGROUP_BONE": return new Colour(225, 220, 200);
                case "VFXGROUP_PED_HEAD": return new Colour(255, 55, 20);
                case "VFXGROUP_PED_CAPSULE": return new Colour(255, 55, 20);
                case "VFXGROUP_PED_TORSO": return new Colour(255, 55, 20);
                case "VFXGROUP_PED_LIMB": return new Colour(185, 100, 85);
                case "VFXGROUP_PED_FOOT": return new Colour(185, 100, 85);
                default: return new Colour(0xFFCCCCCC);
            }
        }


        public static Rsc8BoundsMaterialData GetMaterial(string name)
        {
            if (MaterialsByName == null) return null;
            MaterialsByName.TryGetValue(name, out var m);
            return m;
        }
        public static Rsc8BoundsMaterialData GetMaterial(ushort hash)
        {
            if (MaterialsByHash == null) return null;
            MaterialsByHash.TryGetValue(hash, out var m);
            return m;
        }

        public static ushort GetMaterialHash(string name)
        {
            if(string.IsNullOrEmpty(name)) return 12667;
            uint hash = 0;
            for (int i = 0; i < name.Length; i++)
            {
                var c = (byte)name[i];
                hash = c + 16 * hash;
                if ((hash & 0xF0000000) != 0)
                {
                    hash ^= hash & 0xF0000000 ^ ((hash & 0xF0000000) >> 24);
                }
            }
            ushort h = (ushort)(hash % 0x7FED + 18);
            return h;
        }
    }

}
