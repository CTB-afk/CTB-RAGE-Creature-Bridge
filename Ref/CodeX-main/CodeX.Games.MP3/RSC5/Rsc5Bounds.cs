using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.RPF4;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.MP3.RSC5
{

    public class Rsc5BoundsFile : Rsc5BlockBase
    {
        public override ulong BlockLength => 12;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public Rsc5Ptr<Rsc5Bounds> Bounds { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            Bounds = reader.ReadPtr<Rsc5Bounds>(Rsc5Bounds.Create);
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5BoundsDictionary : Rsc5BlockBase
    {
        public override ulong BlockLength => 24;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public JenkHash ParentDictionary { get; set; }
        public uint UsageCount { get; set; }
        public Rsc5Arr<JenkHash> Hashes { get; set; }
        public Rsc5PtrArr<Rsc5Bounds> Bounds { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            ParentDictionary = reader.ReadUInt32();
            UsageCount = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Bounds = reader.ReadPtrArr<Rsc5Bounds>(Rsc5Bounds.Create);
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public enum Rsc5BoundsType : byte
    {
        None = 255, //not contained in files, but used as a placeholder in XML conversion
        Sphere = 0,
        Capsule = 1,
        TaperedCapsule = 2,
        Box = 3,
        Geometry = 4,
        CurvedGeometry = 5,
        Grid = 6,
        Ribbon = 7,
        GeometryBVH = 8,
        Surface = 9,
        Composite = 10,
    }
    [TC(typeof(EXP))] public class Rsc5Bounds : Piece, Rsc5Block
    {
        public virtual ulong BlockLength => 112;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public Rsc5BoundsType Type { get; set; }
        public byte Unknown_9h { get; set; } // 0x00000000
        public ushort Unknown_Ah { get; set; } // 0x00000000
        public float SphereRadius { get; set; }
        public Vector3 BoxMax { get; set; }
        public float Margin { get; set; }
        public Vector3 BoxMin { get; set; }
        public uint Unknown_2Ch { get; set; }
        public Vector3 BoxCenter { get; set; }
        public uint Unknown_3Ch { get; set; }
        public Vector3 SphereCenter { get; set; }
        public uint Unknown_4Ch { get; set; }
        public Vector3 Unknown_50h { get; set; }
        public uint Unknown_5Ch { get; set; }
        public float Unknown_60h { get; set; }
        public float Unknown_64h { get; set; }
        public float Unknown_68h { get; set; }
        public uint Unknown_6Ch { get; set; }

        public byte RoomId
        {
            get
            {
                return 0;
            }
            set
            {
                // TODO
            }
        }
        public byte PedDensity
        {
            get
            {
                return 0;
            }
            set
            {
                // TODO
            }
        }

        public bool HasChanged { get; set; } = false;
        public Rsc5BoundComposite Parent { get; set; }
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

        public Rsc5BoundCompositeChildrenFlags CompositeFlags1 { get; set; }
        public Rsc5BoundCompositeChildrenFlags CompositeFlags2 { get; set; }


        public virtual Vector3 Scale
        {
            get
            {
                return Transform.Scale();
            }
            set
            {
                var m = Transform;
                m.Scale(value);
                Transform = m;
                TransformInv = Matrix4x4Ext.Invert(m);
            }
        }
        public virtual Vector3 Position
        {
            get
            {
                return Transform.Translation;
            }
            set
            {
                var m = Transform;
                m.Translation = value;
                Transform = m;
                TransformInv = Matrix4x4Ext.Invert(m);
            }
        }
        public virtual Quaternion Orientation
        {
            get
            {
                return Transform.ToQuaternion();
            }
            set
            {
                var m = value.ToMatrix();
                m.Translation = Transform.Translation;
                m.Scale(Transform.Scale());
                Transform = m;
                TransformInv = Matrix4x4Ext.Invert(m);
            }
        }

        public virtual void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            Type = (Rsc5BoundsType)reader.ReadByte();
            Unknown_9h = reader.ReadByte();
            Unknown_Ah = reader.ReadUInt16();
            SphereRadius = reader.ReadSingle(); // 0xC
            BoxMax = reader.ReadVector3(); // 0x10
            Margin = reader.ReadSingle();
            BoxMin = reader.ReadVector3(); // 0x20
            Unknown_2Ch = reader.ReadUInt32();
            BoxCenter = reader.ReadVector3(); // 0x30
            Unknown_3Ch = reader.ReadUInt32();
            SphereCenter = reader.ReadVector3(); // 0x40
            Unknown_4Ch = reader.ReadUInt32();
            Unknown_50h = reader.ReadVector3(); // 0x50
            Unknown_5Ch = reader.ReadUInt32();
            Unknown_60h = reader.ReadSingle();
            Unknown_64h = reader.ReadSingle();
            Unknown_68h = reader.ReadSingle();
            Unknown_6Ch = reader.ReadUInt32();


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
        public virtual void Write(Rsc5DataWriter writer)
        {
            //writer.Write(VFT);
            //writer.Write(BlockMap);
            //writer.Write((byte)Type);
            //writer.Write(Unknown_11h);
            //writer.Write(Unknown_12h);
            //writer.Write(SphereRadius);
            //writer.Write(Unknown_18h);
            //writer.Write(Unknown_1Ch);
            //writer.Write(BoxMax);
            //writer.Write(Margin);
            //writer.Write(BoxMin);
            //writer.Write(Unknown_3Ch);
            //writer.Write(BoxCenter);
            //writer.Write(MaterialIndex);
            //writer.Write(ProceduralId);
            //writer.Write(RoomId_and_PedDensity);
            //writer.Write(UnkFlags);
            //writer.Write(SphereCenter);
            //writer.Write(PolyFlags);
            //writer.Write(MaterialColorIndex);
            //writer.Write(Unknown_5Eh);
            //writer.Write(Unknown_60h);
            //writer.Write(Volume);
        }

        public static Rsc5Bounds Create(Rsc5DataReader reader)
        {
            reader.Position += 8;
            var type = (Rsc5BoundsType)reader.ReadByte();
            reader.Position -= 9;
            switch (type)
            {
                case Rsc5BoundsType.None: return null;
                case Rsc5BoundsType.Sphere: return new Rsc5BoundSphere();
                case Rsc5BoundsType.Capsule: return new Rsc5BoundCapsule();
                case Rsc5BoundsType.Box: return new Rsc5BoundBox();
                case Rsc5BoundsType.Geometry: return new Rsc5BoundGeometry();
                case Rsc5BoundsType.GeometryBVH: return new Rsc5BoundBVH();
                case Rsc5BoundsType.Composite: return new Rsc5BoundComposite();
                default: return null; // throw new Exception("Unknown bound type");
            }
        }

        public virtual void CopyFrom(Rsc5Bounds other)
        {
            if (other == null) return;
            SphereRadius = other.SphereRadius;
            BoxMax = other.BoxMax;
            Margin = other.Margin;
            BoxMin = other.BoxMin;
            Unknown_2Ch = other.Unknown_2Ch;
            BoxCenter = other.BoxCenter;
            Unknown_3Ch = other.Unknown_3Ch;
            SphereCenter = other.SphereCenter;
            Unknown_4Ch = other.Unknown_4Ch;
            Unknown_50h = other.Unknown_50h;
            Unknown_5Ch = other.Unknown_5Ch;
            Unknown_60h = other.Unknown_60h;
            Unknown_64h = other.Unknown_64h;
            Unknown_68h = other.Unknown_68h;
            Unknown_6Ch = other.Unknown_6Ch;
        }

    }
    [TC(typeof(EXP))] public class Rsc5BoundSphere : Rsc5Bounds
    { }
    [TC(typeof(EXP))] public class Rsc5BoundCapsule : Rsc5Bounds
    {
        public override ulong BlockLength => 128;

        public uint Unknown_70h { get; set; } // 0x00000000
        public uint Unknown_74h { get; set; } // 0x00000000
        public uint Unknown_78h { get; set; } // 0x00000000
        public uint Unknown_7Ch { get; set; } // 0x00000000

        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            Unknown_70h = reader.ReadUInt32();
            Unknown_74h = reader.ReadUInt32();
            Unknown_78h = reader.ReadUInt32();
            Unknown_7Ch = reader.ReadUInt32();
        }
        public override void Write(Rsc5DataWriter writer)
        {
            base.Write(writer);

            //writer.Write(Unknown_70h);
            //writer.Write(Unknown_74h);
            //writer.Write(Unknown_78h);
            //writer.Write(Unknown_7Ch);
        }
    }
    [TC(typeof(EXP))] public class Rsc5BoundBox : Rsc5Bounds
    { }
    [TC(typeof(EXP))] public class Rsc5BoundGeometry : Rsc5Bounds
    {
        public override ulong BlockLength => 192;

        public uint Unknown_70h { get; set; } // 0x00000000
        public Rsc5RawArr<Rsc5BoundVertex> Vertices2Data { get; set; } //damaged vertices? // need to multiply by Quantum   //found in some YFTs, same count as Vertices, and contents are similar
        public ushort Unknown_78h { get; set; } // 0x0000
        public ushort Unknown_7Ah { get; set; } //des_.ydr's? some extra data to read..?? is this some extra poly count?
        public uint Vertices2Count { get; set; } //always equal to VerticesCount
        public Rsc5RawArr<byte> PolygonsData { get; set; }
        public Vector3 Quantum { get; set; }
        public float Unknown_8Ch { get; set; }
        public Vector3 CenterGeom { get; set; }
        public float Unknown_9Ch { get; set; }
        public Rsc5RawArr<Rsc5BoundVertex> VerticesData { get; set; } // need to multiply by Quantum
        public uint VerticesCount { get; set; }
        public uint PolygonsCount { get; set; }
        public uint Unknown_ACh { get; set; } // 0x00000000
        public Rsc5RawArr<Rsc5BoundMaterial> Materials { get; set; }
        public Rsc5RawArr<Rsc5BoundMaterialColour> MaterialColours { get; set; }
        public uint Unknown_B4h { get; set; } // 0x00000000
        public Rsc5RawArr<byte> PolygonMaterialIndices { get; set; }
        public byte MaterialsCount { get; set; }
        public byte Unknown_BCh { get; set; }
        public ushort Unknown_BDh { get; set; }
        public byte Unknown_BFh { get; set; }

        public Vector3[] Vertices { get; set; }
        public Vector3[] Vertices2 { get; set; }
        public Rsc5BoundPolygon[] Polygons { get; set; }


        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            // rage::phBoundPolyhedron
            Unknown_70h = reader.ReadUInt32();
            Vertices2Data = reader.ReadRawArrPtr<Rsc5BoundVertex>(); // m_unkPtr1 (0x74)
            Unknown_78h = reader.ReadUInt16(); // 0x78
            Unknown_7Ah = reader.ReadUInt16();
            PolygonsData = reader.ReadRawArrPtr<byte>(); // 0x7C
            Quantum = reader.ReadVector3(); // 0x80
            Unknown_8Ch = reader.ReadSingle(); // 0x8C
            CenterGeom = reader.ReadVector3(); // 0x90
            Unknown_9Ch = reader.ReadSingle(); // 0x9C
            VerticesData = reader.ReadRawArrPtr<Rsc5BoundVertex>(); // 0xA0
            VerticesCount = reader.ReadUInt32();
            PolygonsCount = reader.ReadUInt32(); // 0xA8
            Unknown_ACh = reader.ReadUInt32(); // m_unkVal1 (0xAC)

            // rage::phBoundGeometry 
            Materials = reader.ReadRawArrPtr<Rsc5BoundMaterial>(); // 0xB0
            Unknown_B4h = reader.ReadUInt32();
            PolygonMaterialIndices = reader.ReadRawArrPtr<byte>(); // 0xB8
            Unknown_BCh = reader.ReadByte(); // 0xBC
            Unknown_BDh = reader.ReadUInt16(); // 0xBD
            Unknown_BFh = reader.ReadByte(); // 0xBF


            //Vertices2Data = reader.ReadRawArrItems(Vertices2Data, Vertices2Count);
            //if (Vertices2Data.Items != null) //seems to be in YFT's
            //{
            //    var verts2 = Vertices2Data.Items;
            //    Vertices2 = new Vector3[verts2.Length];
            //    for (int i = 0; i < verts2.Length; i++)
            //    {
            //        var bv = verts2[i];
            //        Vertices2[i] = (bv.Vector * Quantum) + CenterGeom;
            //    }
            //}

            PolygonsData = reader.ReadRawArrItems(PolygonsData, PolygonsCount * 16);
            ReadPolygons();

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

            Materials = reader.ReadRawArrItems(Materials, (MaterialsCount < 4) ? 4u : MaterialsCount);
            //MaterialColours = reader.ReadRawArrItems(MaterialColours, MaterialsCount);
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
                var mats = new Rsc5BoundMaterial[MaterialsCount];
                for (int i = 0; i < MaterialsCount; i++)
                {
                    mats[i] = Materials[i];
                }
                Materials = new Rsc5RawArr<Rsc5BoundMaterial>() { Items = mats };

            }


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

        }
        public override void Write(Rsc5DataWriter writer)
        {
            UpdateStuffBeforeSaving();


            base.Write(writer);
        }



        private void ReadPolygons()
        {
            if(PolygonsCount==0)
            { return; }

            var polygonData = PolygonsData.Items;
            using (var ms = new MemoryStream(polygonData))
            {
                var br = new BinaryReader(ms);
                Polygons = new Rsc5BoundPolygon[PolygonsCount];
                for (int i = 0; i < PolygonsCount; i++)
                {
                    var offset = i * 16;
                    ms.Position = offset;
                    byte b0 = polygonData[offset];
                    polygonData[offset] = (byte)(b0 & 0xF8);//mask it off
                    var type = (Rsc5BoundPolygonType)(b0 & 7);
                    var p = CreatePolygon(type);
                    if (p != null)
                    {
                        p.Index = i;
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
        public Rsc5BoundMaterial GetMaterialByIndex(int matIndex)
        {
            var mats = Materials.Items;
            if ((mats != null) && (matIndex < mats.Length))
            {
                return mats[matIndex];
            }
            return new Rsc5BoundMaterial();
        }
        public Rsc5BoundMaterial GetMaterial(int polyIndex)
        {
            var matind = GetMaterialIndex(polyIndex);
            return GetMaterialByIndex(matind);
        }
        public void SetMaterial(int polyIndex, Rsc5BoundMaterial mat)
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


        public void UpdateStuffBeforeSaving()
        {
            BuildMaterials();
            CalculateQuantum();
            UpdateEdgeIndices();
            UpdateTriangleAreas();

            if (Vertices2 != null)
            {
                var verts = new List<Rsc5BoundVertex>();
                foreach (var v in Vertices2)
                {
                    var vq = (v - CenterGeom) / Quantum;
                    var vs = new Rsc5BoundVertex(vq);
                    verts.Add(vs);
                }
                Vertices2Data = new Rsc5RawArr<Rsc5BoundVertex>() { Items = verts.ToArray() };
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

                PolygonsData = new Rsc5RawArr<byte>() { Items = polydata.ToArray() };
            }
            if (Vertices != null)
            {
                var verts = new List<Rsc5BoundVertex>();
                foreach (var v in Vertices)
                {
                    var vq = (v - CenterGeom) / Quantum;
                    var vs = new Rsc5BoundVertex(vq);
                    verts.Add(vs);
                }
                VerticesData = new Rsc5RawArr<Rsc5BoundVertex>() { Items = verts.ToArray() };
            }

            VerticesCount = (uint)(Vertices != null ? Vertices.Length : 0);
            Vertices2Count = VerticesCount;
            PolygonsCount = (uint)(Polygons != null ? Polygons.Length : 0);
            //MaterialsCount = (byte)(Materials != null ? Materials.ItemCount : 0);//this is updated by BuildMaterials, and the array could include padding!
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
            if (Vertices2 != null)
            {
                foreach (var v in Vertices2)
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

            var matdict = new Dictionary<Rsc5BoundMaterial, byte>();
            var matlist = new List<Rsc5BoundMaterial>();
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
                matlist.Add(new Rsc5BoundMaterial());
            }

            Materials = new Rsc5RawArr<Rsc5BoundMaterial>() { Items = matlist.ToArray() };
            PolygonMaterialIndices = new Rsc5RawArr<byte>() { Items = polymats.ToArray() };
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

            var edgedict = new Dictionary<Rsc5BoundEdgeRef, Rsc5BoundEdge>();
            foreach (var poly in Polygons)
            {
                if (poly is Rsc5BoundPolygonTriangle btri)
                {
                    var e1 = new Rsc5BoundEdgeRef(btri.vertIndex1, btri.vertIndex2);
                    var e2 = new Rsc5BoundEdgeRef(btri.vertIndex2, btri.vertIndex3);
                    var e3 = new Rsc5BoundEdgeRef(btri.vertIndex3, btri.vertIndex1);

                    if (edgedict.TryGetValue(e1, out Rsc5BoundEdge edge1))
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
                        edgedict[e1] = new Rsc5BoundEdge(btri, 1);
                    }
                    if (edgedict.TryGetValue(e2, out Rsc5BoundEdge edge2))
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
                        edgedict[e2] = new Rsc5BoundEdge(btri, 2);
                    }
                    if (edgedict.TryGetValue(e3, out Rsc5BoundEdge edge3))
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
                        edgedict[e3] = new Rsc5BoundEdge(btri, 3);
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
                if (poly is Rsc5BoundPolygonTriangle btri)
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

            var edgedict = new Dictionary<Rsc5BoundEdgeRef, Rsc5BoundEdge>();
            foreach (var poly in Polygons)
            {
                if (poly is Rsc5BoundPolygonTriangle btri)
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

        public bool DeletePolygon(Rsc5BoundPolygon p)
        {
            if (Polygons != null)
            {
                var polys = Polygons.ToList();
                var polymats = PolygonMaterialIndices.Items.ToList();
                var idx = polys.IndexOf(p);
                if (idx >= 0)
                {
                    polys.RemoveAt(idx);
                    polymats.RemoveAt(idx);
                    Polygons = polys.ToArray();
                    PolygonMaterialIndices = new Rsc5RawArr<byte>() { Items = polymats.ToArray() };
                    PolygonsCount = (uint)polys.Count;

                    for (int i = 0; i < Polygons.Length; i++)
                    {
                        var poly = Polygons[i];
                        if (poly is Rsc5BoundPolygonTriangle btri)
                        {
                            if (btri.edgeIndex1 == idx) btri.edgeIndex1 = -1;
                            if (btri.edgeIndex1 > idx) btri.edgeIndex1--;
                            if (btri.edgeIndex2 == idx) btri.edgeIndex2 = -1;
                            if (btri.edgeIndex2 > idx) btri.edgeIndex2--;
                            if (btri.edgeIndex3 == idx) btri.edgeIndex3 = -1;
                            if (btri.edgeIndex3 > idx) btri.edgeIndex3--;
                        }
                        poly.Index = i;
                    }

                    var verts = p.VertexIndices;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        if (DeleteVertex(verts[i], false)) //delete any orphaned vertices
                        {
                            verts = p.VertexIndices;//vertex indices will have changed, need to continue with the new ones!
                        }
                    }

                    return true;
                }

            }
            return false;
        }

        public bool DeleteVertex(int index, bool deletePolys = true)
        {
            if (Vertices != null)
            {
                if (!deletePolys)
                {
                    //if not deleting polys, make sure this vertex isn't used by any
                    foreach (var poly in Polygons)
                    {
                        var pverts = poly.VertexIndices;
                        for (int i = 0; i < pverts.Length; i++)
                        {
                            if (pverts[i] == index)
                            {
                                return false;
                            }
                        }
                    }
                }

                var verts = Vertices.ToList();
                var verts2 = Vertices2?.ToList();
                verts.RemoveAt(index);
                verts2?.RemoveAt(index);
                Vertices = verts.ToArray();
                Vertices2 = verts2?.ToArray();
                VerticesCount = (uint)verts.Count;
                Vertices2Count = VerticesCount;


                if (Polygons != null)
                {
                    var delpolys = new List<Rsc5BoundPolygon>();

                    foreach (var poly in Polygons)
                    {
                        var pverts = poly.VertexIndices;
                        for (int i = 0; i < pverts.Length; i++)
                        {
                            if (pverts[i] == index)
                            {
                                delpolys.Add(poly);
                            }
                            if (pverts[i] > index)
                            {
                                pverts[i]--;
                            }
                        }
                        poly.VertexIndices = pverts;
                    }

                    if (deletePolys)
                    {
                        foreach (var delpoly in delpolys)
                        {
                            DeletePolygon(delpoly);
                        }
                    }
                    else
                    {
                        if (delpolys.Count > 0)
                        { } //this shouldn't happen! shouldn't have deleted the vertex if it is used by polys
                    }
                }

                return true;
            }
            return false;
        }


        public int AddVertex()
        {
            var verts = Vertices?.ToList() ?? new List<Vector3>();
            var verts2 = Vertices2?.ToList();
            var index = verts.Count;

            verts.Add(Vector3.Zero);
            verts2?.Add(Vector3.Zero);

            Vertices = verts.ToArray();
            Vertices2 = verts2?.ToArray();
            VerticesCount = (uint)verts.Count;
            Vertices2Count = VerticesCount;

            return index;
        }

        public Rsc5BoundPolygon AddPolygon(Rsc5BoundPolygonType type)
        {
            var p = CreatePolygon(type);

            var polys = Polygons?.ToList() ?? new List<Rsc5BoundPolygon>();
            var polymats = PolygonMaterialIndices.Items?.ToList() ?? new List<byte>();

            p.Index = polys.Count;
            polys.Add(p);
            polymats.Add(0);

            Polygons = polys.ToArray();
            PolygonMaterialIndices = new Rsc5RawArr<byte>() { Items = polymats.ToArray() };
            PolygonsCount = (uint)polys.Count;

            var vinds = p.VertexIndices; //just get the required array size
            if (vinds != null)
            {
                for (int i = 0; i < vinds.Length; i++)
                {
                    vinds[i] = AddVertex();
                }
                p.VertexIndices = vinds;
            }

            return p;
        }

        private Rsc5BoundPolygon CreatePolygon(Rsc5BoundPolygonType type)
        {
            Rsc5BoundPolygon p = null;
            switch (type)
            {
                case Rsc5BoundPolygonType.Triangle:
                    p = new Rsc5BoundPolygonTriangle();
                    break;
                case Rsc5BoundPolygonType.Sphere:
                    p = new Rsc5BoundPolygonSphere();
                    break;
                case Rsc5BoundPolygonType.Capsule:
                    p = new Rsc5BoundPolygonCapsule();
                    break;
                case Rsc5BoundPolygonType.Box:
                    p = new Rsc5BoundPolygonBox();
                    break;
                case Rsc5BoundPolygonType.Cylinder:
                    p = new Rsc5BoundPolygonCylinder();
                    break;
                default:
                    break;
            }
            if (p != null)
            {
                p.Owner = this;
            }
            return p;
        }
    }
    [TC(typeof(EXP))] public class Rsc5BoundBVH : Rsc5BoundGeometry
    {
        public override ulong BlockLength => 220;

        public Rsc5Ptr<Rsc5BVH> BVH { get; set; }
        public uint Unknown_138h { get; set; } // 0x00000000
        public uint Unknown_13Ch { get; set; } // 0x00000000
        public ushort Unknown_140h { get; set; } = 0xFFFF; // 0xFFFF
        public ushort Unknown_142h { get; set; } // 0x0000
        public uint Unknown_144h { get; set; } // 0x00000000
        public uint Unknown_148h { get; set; } // 0x00000000
        public uint Unknown_14Ch { get; set; } // 0x00000000

        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            BVH = reader.ReadPtrPtr<Rsc5BVH>();
            Unknown_138h = reader.ReadUInt32();
            Unknown_13Ch = reader.ReadUInt32();
            Unknown_140h = reader.ReadUInt16();
            Unknown_142h = reader.ReadUInt16();
            Unknown_144h = reader.ReadUInt32();
            Unknown_148h = reader.ReadUInt32();
            Unknown_14Ch = reader.ReadUInt32();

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
        public override void Write(Rsc5DataWriter writer)
        {
            base.Write(writer);

            //writer.Write(BVH);
            //writer.Write(Unknown_138h);
            //writer.Write(Unknown_13Ch);
            //writer.Write(Unknown_140h);
            //writer.Write(Unknown_142h);
            //writer.Write(Unknown_144h);
            //writer.Write(Unknown_148h);
            //writer.Write(Unknown_14Ch);
        }



        public void BuildBVH(bool updateParent = true)
        {
            if ((Polygons?.Length ?? 0) <= 0) //in some des_ drawables?
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc5Ptr<Rsc5BVH>(); //Position = BVH.Position
                return;
            }
            if (BVH.Item != null)
            {
                //var tnodes = BVHBuilder.Unbuild(BVH.Item);
            }

            var items = new List<Rsc5BVHBuilderItem>();
            for (int i = 0; i < Polygons.Length; i++)
            {
                var poly = Polygons[i];
                if (poly != null)
                {
                    var it = new Rsc5BVHBuilderItem();
                    it.Min = poly.BoxMin;
                    it.Max = poly.BoxMax;
                    it.Index = i;
                    it.Polygon = poly;
                    items.Add(it);
                }
            }

            var bvh = Rsc5BVHBuilder.Build(items, 4); //geometries have BVH item threshold of 4

            var newpolys = new Rsc5BoundPolygon[items.Count];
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
                    if (poly is Rsc5BoundPolygonTriangle ptri)
                    {
                        ptri.edgeIndex1 = ((ptri.edgeIndex1 >= 0) && (ptri.edgeIndex1 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex1] : (short)-1;
                        ptri.edgeIndex2 = ((ptri.edgeIndex2 >= 0) && (ptri.edgeIndex2 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex2] : (short)-1;
                        ptri.edgeIndex3 = ((ptri.edgeIndex3 >= 0) && (ptri.edgeIndex3 < itemlookup.Length)) ? itemlookup[ptri.edgeIndex3] : (short)-1;
                    }
                }
            }
            Polygons = newpolys;
            PolygonMaterialIndices = new Rsc5RawArr<byte>() { Items = newpolymats };

            BoxMin = bvh.BoundingBoxMin.XYZ();
            BoxMax = bvh.BoundingBoxMax.XYZ();
            BoxCenter = bvh.BoundingBoxCenter.XYZ();
            SphereCenter = BoxCenter;
            SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new Rsc5Ptr<Rsc5BVH>() { Item = bvh };

            if (updateParent && (Parent != null)) //only update parent when live editing in world view!
            {
                Parent.BuildBVH();
            }
        }


    }
    [TC(typeof(EXP))] public class Rsc5BoundComposite : Rsc5Bounds
    {
        public override ulong BlockLength => 144;

        public Rsc5RawPtrArr<Rsc5Bounds> Children { get; set; }
        public Rsc5RawArr<Matrix4x4> ChildrenTransformation1 { get; set; }
        public Rsc5RawArr<Matrix4x4> ChildrenTransformation2 { get; set; }
        public Rsc5RawArr<BoundingBox4> ChildrenBoundingBoxes { get; set; }
        public Rsc5RawArr<Rsc5BoundCompositeChildrenFlags> ChildrenFlags1 { get; set; }
        public Rsc5RawArr<Rsc5BoundCompositeChildrenFlags> ChildrenFlags2 { get; set; }
        public ushort ChildrenCount1 { get; set; }
        public ushort ChildrenCount2 { get; set; }
        public uint Unknown_A4h { get; set; } // 0x00000000
        public Rsc5Ptr<Rsc5BVH> BVH { get; set; }


        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            Children = reader.ReadRawPtrArrPtr<Rsc5Bounds>();
            ChildrenTransformation1 = reader.ReadRawArrPtr<Matrix4x4>();
            ChildrenTransformation2 = reader.ReadRawArrPtr<Matrix4x4>();
            ChildrenBoundingBoxes = reader.ReadRawArrPtr<BoundingBox4>();
            ChildrenFlags1 = reader.ReadRawArrPtr<Rsc5BoundCompositeChildrenFlags>();
            ChildrenFlags2 = reader.ReadRawArrPtr<Rsc5BoundCompositeChildrenFlags>();
            ChildrenCount1 = reader.ReadUInt16();
            ChildrenCount2 = reader.ReadUInt16();
            //Unknown_A4h = reader.ReadUInt32();
            BVH = reader.ReadPtr<Rsc5BVH>();


            Children = reader.ReadRawPtrArrItems(Children, ChildrenCount1, Create);
            ChildrenTransformation1 = reader.ReadRawArrItems(ChildrenTransformation1, ChildrenCount1);
            ChildrenTransformation2 = reader.ReadRawArrItems(ChildrenTransformation2, ChildrenCount1);
            ChildrenBoundingBoxes = reader.ReadRawArrItems(ChildrenBoundingBoxes, ChildrenCount1);
            ChildrenFlags1 = reader.ReadRawArrItems(ChildrenFlags1, ChildrenCount1);
            ChildrenFlags2 = reader.ReadRawArrItems(ChildrenFlags2, ChildrenCount1);



            var childTransforms = ChildrenTransformation1.Items ?? ChildrenTransformation2.Items;
            var childFlags1 = ChildrenFlags1.Items;
            var childFlags2 = ChildrenFlags2.Items;
            var children = Children.Items;
            if (children != null)
            {
                for (int i = 0; i < children.Length; i++)
                {
                    var child = children[i];
                    if (child != null)
                    {
                        child.Parent = this;

                        var xform = ((childTransforms != null) && (i < childTransforms.Length)) ? childTransforms[i] : Matrix4x4.Identity;
                        xform.Row4(Vector4.UnitW);
                        child.Transform = xform;
                        child.TransformInv = Matrix4x4Ext.Invert(xform);
                        child.CompositeFlags1 = ((childFlags1 != null) && (i < childFlags1.Length)) ? childFlags1[i] : new Rsc5BoundCompositeChildrenFlags();
                        child.CompositeFlags2 = ((childFlags2 != null) && (i < childFlags2.Length)) ? childFlags2[i] : new Rsc5BoundCompositeChildrenFlags();

                        //if ((child.CompositeFlags1.Flags1 != child.CompositeFlags2.Flags1) || (child.CompositeFlags1.Flags2 != child.CompositeFlags2.Flags2))
                        //{ } //no hits
                    }
                }
            }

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
        public override void Write(Rsc5DataWriter writer)
        {
            base.Write(writer);

            //writer.Write(Children);
            //writer.Write(ChildrenTransformation1);
            //writer.Write(ChildrenTransformation2);
            //writer.Write(ChildrenBoundingBoxes);
            //writer.Write(ChildrenFlags1);
            //writer.Write(ChildrenFlags2);
            //writer.Write(ChildrenCount1);
            //writer.Write(ChildrenCount2);
            //writer.Write(Unknown_A4h);
            //writer.Write(BVH);
        }


        public void BuildBVH()
        {

            var children = Children.Items;
            if (children == null)
            {
                BVH = new Rsc5Ptr<Rsc5BVH>();
                return;
            }
            if (children.Length <= 5) //composites only get BVHs if they have 6 or more children.
            {
                if (BVH.Item != null)
                { }
                BVH = new Rsc5Ptr<Rsc5BVH>();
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
            //        BVH = new Rsc5Ptr<Rsc5BVH>();
            //        return;
            //    }
            //}

            var items = new List<Rsc5BVHBuilderItem>();
            for (int i = 0; i < children.Length; i++)
            {
                var child = children[i];
                if (child != null)
                {
                    var cbox = new BoundingBox(child.BoxMin, child.BoxMax);
                    var tcbox = cbox.Transform(child.Position, child.Orientation, child.Scale);
                    var it = new Rsc5BVHBuilderItem();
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

            var bvh = Rsc5BVHBuilder.Build(items, 1); //composites have BVH item threshold of 1

            BoxMin = bvh.BoundingBoxMin.XYZ();
            BoxMax = bvh.BoundingBoxMax.XYZ();
            BoxCenter = bvh.BoundingBoxCenter.XYZ();
            SphereCenter = BoxCenter;
            SphereRadius = (BoxMax - BoxCenter).Length();

            BVH = new Rsc5Ptr<Rsc5BVH>() { Item = bvh };

        }

        public void UpdateChildrenFlags()
        {
            var children = Children.Items;
            if (children == null)
            {
                ChildrenFlags1 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>();
                ChildrenFlags2 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>();
                return;
            }
            if (OwnerIsFragment)//don't use flags in fragments
            {
                ChildrenFlags1 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>();
                ChildrenFlags2 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>();
                return;
            }

            var cf1 = new List<Rsc5BoundCompositeChildrenFlags>();
            var cf2 = new List<Rsc5BoundCompositeChildrenFlags>();

            foreach (var child in children)
            {
                var f1 = new Rsc5BoundCompositeChildrenFlags();
                var f2 = new Rsc5BoundCompositeChildrenFlags();
                if (child != null)
                {
                    f1 = child.CompositeFlags1;
                    f2 = child.CompositeFlags2;
                }
                cf1.Add(f1);
                cf2.Add(f2);
            }

            ChildrenFlags1 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = cf1.ToArray() };
            ChildrenFlags2 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = cf2.ToArray() };
        }

        public void UpdateChildrenBounds()
        {
            var children = Children.Items;
            if (children == null)
            {
                ChildrenBoundingBoxes = new Rsc5RawArr<BoundingBox4>();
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

            ChildrenBoundingBoxes = new Rsc5RawArr<BoundingBox4>() { Items = cbl.ToArray() };

        }

        public void UpdateChildrenTransformations()
        {
            var children = Children.Items;
            if (children == null)
            {
                ChildrenTransformation1 = new Rsc5RawArr<Matrix4x4>();
                ChildrenTransformation2 = new Rsc5RawArr<Matrix4x4>();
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

            ChildrenTransformation1 = new Rsc5RawArr<Matrix4x4>() { Items = ct1.ToArray() };
            ChildrenTransformation2 = new Rsc5RawArr<Matrix4x4>(); //TODO: does this need to be set???

        }



        public bool DeleteChild(Rsc5Bounds child)
        {
            var childs = Children.Items;
            if (childs != null)
            {
                var children = childs.ToList();
                var transforms1 = ChildrenTransformation1.Items?.ToList();
                var transforms2 = ChildrenTransformation2.Items?.ToList();
                var bboxes = ChildrenBoundingBoxes.Items?.ToList();
                var flags1 = ChildrenFlags1.Items?.ToList();
                var flags2 = ChildrenFlags2.Items?.ToList();
                var idx = children.IndexOf(child);
                if (idx >= 0)
                {
                    children.RemoveAt(idx);
                    transforms1?.RemoveAt(idx);
                    transforms2?.RemoveAt(idx);
                    bboxes?.RemoveAt(idx);
                    flags1?.RemoveAt(idx);
                    flags2?.RemoveAt(idx);
                    Children = new Rsc5RawPtrArr<Rsc5Bounds>() { Items = children.ToArray() };
                    ChildrenTransformation1 = new Rsc5RawArr<Matrix4x4>() { Items = transforms1?.ToArray() };
                    ChildrenTransformation2 = new Rsc5RawArr<Matrix4x4>() { Items = transforms2?.ToArray() };
                    ChildrenBoundingBoxes = new Rsc5RawArr<BoundingBox4>() { Items = bboxes?.ToArray() };
                    ChildrenFlags1 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = flags1?.ToArray() };
                    ChildrenFlags2 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = flags2?.ToArray() };
                    BuildBVH();
                    return true;
                }
            }
            return false;
        }

        public void AddChild(Rsc5Bounds child)
        {
            var children = Children.Items?.ToList() ?? new List<Rsc5Bounds>();
            var transforms1 = ChildrenTransformation1.Items?.ToList() ?? new List<Matrix4x4>();
            var transforms2 = ChildrenTransformation2.Items?.ToList() ?? new List<Matrix4x4>();
            var bboxes = ChildrenBoundingBoxes.Items?.ToList() ?? new List<BoundingBox4>();
            var flags1 = ChildrenFlags1.Items?.ToList();
            var flags2 = ChildrenFlags2.Items?.ToList();

            child.Parent = this;

            children.Add(child);
            transforms1.Add(Matrix4x4.Identity);
            transforms2.Add(Matrix4x4.Identity);
            bboxes.Add(new BoundingBox4());//will get updated later
            flags1?.Add(new Rsc5BoundCompositeChildrenFlags());
            flags2?.Add(new Rsc5BoundCompositeChildrenFlags());
            Children = new Rsc5RawPtrArr<Rsc5Bounds>() { Items = children.ToArray() };
            ChildrenTransformation1 = new Rsc5RawArr<Matrix4x4>() { Items = transforms1.ToArray() };
            ChildrenTransformation2 = new Rsc5RawArr<Matrix4x4>() { Items = transforms2.ToArray() };
            ChildrenBoundingBoxes = new Rsc5RawArr<BoundingBox4>() { Items = bboxes.ToArray() };
            ChildrenFlags1 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = flags1?.ToArray() };
            ChildrenFlags2 = new Rsc5RawArr<Rsc5BoundCompositeChildrenFlags>() { Items = flags2?.ToArray() };
            BuildBVH();
            UpdateChildrenBounds();

        }

    }
    [TC(typeof(EXP))] public struct Rsc5BoundCompositeChildrenFlags
    {
        public Rsc5BoundCompositeFlags Flags1 { get; set; }
        public Rsc5BoundCompositeFlags Flags2 { get; set; }
        public override string ToString()
        {
            return Flags1.ToString() + ", " + Flags2.ToString();
        }
    }
    [Flags] public enum Rsc5BoundCompositeFlags : uint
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



    public enum Rsc5BoundPolygonType : byte
    {
        Triangle = 0,
        Sphere = 1,
        Capsule = 2,
        Box = 3,
        Cylinder = 4,
    }
    [TC(typeof(EXP))] public abstract class Rsc5BoundPolygon
    {
        public Rsc5BoundPolygonType Type { get; set; }
        public Rsc5BoundGeometry Owner { get; set; } //for browsing/editing convenience
        public Rsc5BoundMaterial Material
        {
            get
            {
                if (MaterialCustom.HasValue) return MaterialCustom.Value;
                return Owner?.GetMaterial(Index) ?? new Rsc5BoundMaterial();
            }
            set
            {
                MaterialCustom = value;
            }
        }
        public Rsc5BoundMaterial? MaterialCustom; //for editing, when assigning a new material.
        public int MaterialIndex
        {
            get { return Owner?.GetMaterialIndex(Index) ?? -1; }
        }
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
    }
    [TC(typeof(EXP))] public class Rsc5BoundPolygonTriangle : Rsc5BoundPolygon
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

        public Rsc5BoundPolygonTriangle()
        {
            Type = Rsc5BoundPolygonType.Triangle;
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
    }
    [TC(typeof(EXP))] public class Rsc5BoundPolygonSphere : Rsc5BoundPolygon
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

        public Rsc5BoundPolygonSphere()
        {
            Type = Rsc5BoundPolygonType.Sphere;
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
    }
    [TC(typeof(EXP))] public class Rsc5BoundPolygonCapsule : Rsc5BoundPolygon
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

        public Rsc5BoundPolygonCapsule()
        {
            Type = Rsc5BoundPolygonType.Capsule;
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
    }
    [TC(typeof(EXP))] public class Rsc5BoundPolygonBox : Rsc5BoundPolygon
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

        public Rsc5BoundPolygonBox()
        {
            Type = Rsc5BoundPolygonType.Box;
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
    }
    [TC(typeof(EXP))] public class Rsc5BoundPolygonCylinder : Rsc5BoundPolygon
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

        public Rsc5BoundPolygonCylinder()
        {
            Type = Rsc5BoundPolygonType.Cylinder;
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
    }


    [TC(typeof(EXP))] public struct Rsc5BoundEdgeRef //convenience struct for updating edge indices
    {
        public int Vertex1 { get; set; }
        public int Vertex2 { get; set; }

        public Rsc5BoundEdgeRef(int i1, int i2)
        {
            Vertex1 = Math.Min(i1, i2);
            Vertex2 = Math.Max(i1, i2);
        }
    }
    [TC(typeof(EXP))] public class Rsc5BoundEdge //convenience class for updating edge indices
    {
        public Rsc5BoundPolygonTriangle Triangle1 { get; set; }
        public Rsc5BoundPolygonTriangle Triangle2 { get; set; }
        public int EdgeID1 { get; set; }
        public int EdgeID2 { get; set; }

        public Rsc5BoundEdge(Rsc5BoundPolygonTriangle t1, int e1)
        {
            Triangle1 = t1;
            EdgeID1 = e1;
        }
    }


    [TC(typeof(EXP))] public struct Rsc5BoundVertex
    {
        public short X { get; set; }
        public short Y { get; set; }
        public short Z { get; set; }

        public Rsc5BoundVertex(Vector3 v)
        {
            X = (short)v.X;
            Y = (short)v.Y;
            Z = (short)v.Z;
        }

        public Vector3 Vector
        {
            get { return new Vector3(X, Y, Z); }
            set { X = (short)value.X; Y = (short)value.Y; Z = (short)value.Z; }
        }
    }



    [TC(typeof(EXP))] public class Rsc5BVH : Rsc5BlockBase
    {
        public override ulong BlockLength => 88;
        public Rsc5Arr32<Rsc5BVHNode> Nodes { get; set; }
        public uint Unknown_10h { get; set; } // 0x00000000
        public Vector4 BoundingBoxMin { get; set; }
        public Vector4 BoundingBoxMax { get; set; }
        public Vector4 BoundingBoxCenter { get; set; }
        public Vector4 QuantumInverse { get; set; }
        public Vector4 Quantum { get; set; } // bounding box dimension / 2^16
        public Rsc5Arr<Rsc5BVHTreeInfo> Trees { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            Nodes = reader.ReadArr32<Rsc5BVHNode>();
            Unknown_10h = reader.ReadUInt32();
            BoundingBoxMin = reader.ReadVector4();
            BoundingBoxMax = reader.ReadVector4();
            QuantumInverse = reader.ReadVector4();
            Quantum = reader.ReadVector4();
            //Trees = reader.ReadArr<Rsc5BVHTreeInfo>();

            if (Unknown_10h != 0)
            {

            }
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
            //writer.Write(Nodes);
            //writer.Write(Unknown_10h);
            //writer.Write(Unknown_14h);
            //writer.Write(Unknown_18h);
            //writer.Write(Unknown_1Ch);
            //writer.Write(BoundingBoxMin);
            //writer.Write(BoundingBoxMax);
            //writer.Write(BoundingBoxCenter);
            //writer.Write(QuantumInverse);
            //writer.Write(Quantum);
            //writer.Write(Trees);
        }

    }
    [TC(typeof(EXP))] public struct Rsc5BVHTreeInfo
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
            set { MinX = (short)value.X; MinY = (short)value.Y; MinZ = (short)value.Z; }
        }
        public Vector3 Max
        {
            get { return new Vector3(MaxX, MaxY, MaxZ); }
            set { MaxX = (short)value.X; MaxY = (short)value.Y; MaxZ = (short)value.Z; }
        }

        public override string ToString()
        {
            return NodeIndex1.ToString() + ", " + NodeIndex2.ToString() + "  (" + (NodeIndex2 - NodeIndex1).ToString() + " nodes)";
        }
    }
    [TC(typeof(EXP))] public struct Rsc5BVHNode
    {
        public short MinX { get; set; }
        public short MinY { get; set; }
        public short MinZ { get; set; }
        public short MaxX { get; set; }
        public short MaxY { get; set; }
        public short MaxZ { get; set; }
        public short ItemId { get; set; }
        public byte ItemCount { get; set; }
        public byte Padding { get; set; }

        public Vector3 Min
        {
            get { return new Vector3(MinX, MinY, MinZ); }
            set { MinX = (short)value.X; MinY = (short)value.Y; MinZ = (short)value.Z; }
        }
        public Vector3 Max
        {
            get { return new Vector3(MaxX, MaxY, MaxZ); }
            set { MaxX = (short)value.X; MaxY = (short)value.Y; MaxZ = (short)value.Z; }
        }
        //public short ItemCount
        //{
        //    get { return 1; }
        //    set { }
        //}

        public override string ToString()
        {
            return ItemId.ToString() + ": " + ItemCount.ToString();
        }
    }

    public class Rsc5BVHBuilder
    {
        public static int MaxNodeItemCount = 4; //item threshold: 1 for composites, 4 for geometries
        public static int MaxTreeNodeCount = 127; //max number of nodes found in any tree


        public static Rsc5BVH Build(List<Rsc5BVHBuilderItem> items, int itemThreshold)
        {
            if (items == null) return null;
            var bvh = new Rsc5BVH();
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            var nodes = new List<Rsc5BVHBuilderNode>();
            var trees = new List<Rsc5BVHBuilderNode>();
            var iteml = new List<Rsc5BVHBuilderItem>();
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

            var root = new Rsc5BVHBuilderNode();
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

            var bvhtrees = new List<Rsc5BVHTreeInfo>();
            var bvhnodes = new List<Rsc5BVHNode>();
            var qi = bvh.QuantumInverse.XYZ();
            var c = bvh.BoundingBoxCenter.XYZ();
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var id = ((node.Items?.Count ?? 0) > 0) ? node.Items[0].Index : 0;
                var tn = node.TotalNodes;
                var bn = new Rsc5BVHNode();
                bn.Min = (node.Min - c) * qi;
                bn.Max = (node.Max - c) * qi;
                bn.ItemCount = (byte)((tn <= 1) ? node.TotalItems : 0);
                bn.ItemId = (short)((tn <= 1) ? id : node.TotalNodes);
                bvhnodes.Add(bn);
            }

            for (int i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                var bt = new Rsc5BVHTreeInfo();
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
                var emptynode = new Rsc5BVHNode();
                emptynode.ItemId = 1;
                while (bvhnodes.Count < capacity)
                {
                    bvhnodes.Add(emptynode);
                }
            }

            bvh.Nodes = new Rsc5Arr32<Rsc5BVHNode>() { Items = bvhnodes.ToArray(), Count = (uint)nodecount };
            bvh.Trees = new Rsc5Arr<Rsc5BVHTreeInfo>() { Items = bvhtrees.ToArray() };

            return bvh;
        }

        public static Rsc5BVHBuilderNode[] Unbuild(Rsc5BVH bvh)
        {
            if ((bvh?.Trees.Items == null) || (bvh?.Nodes.Items == null)) return null;

            var nodes = new List<Rsc5BVHBuilderNode>();
            foreach (var tree in bvh.Trees.Items)
            {
                var bnode = new Rsc5BVHBuilderNode();
                bnode.Unbuild(bvh, tree.NodeIndex1, tree.NodeIndex2);
                nodes.Add(bnode);
                //MaxTreeNodeCount = Math.Max(MaxTreeNodeCount, tree.NodeIndex2 - tree.NodeIndex1);
            }
            return nodes.ToArray();
        }

    }
    public class Rsc5BVHBuilderNode
    {
        public List<Rsc5BVHBuilderNode> Children;
        public List<Rsc5BVHBuilderItem> Items;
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

            var l1 = new List<Rsc5BVHBuilderItem>();
            var l2 = new List<Rsc5BVHBuilderItem>();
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
                var l3 = new List<Rsc5BVHBuilderItem>();//we can recover from this...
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
            Children = new List<Rsc5BVHBuilderNode>();

            var n1 = new Rsc5BVHBuilderNode();
            n1.Items = l1;
            n1.Build(itemThreshold);
            Children.Add(n1);

            var n2 = new Rsc5BVHBuilderNode();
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
        public void GatherNodes(List<Rsc5BVHBuilderNode> nodes)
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
        public void GatherTrees(List<Rsc5BVHBuilderNode> trees)
        {
            if ((TotalNodes > Rsc5BVHBuilder.MaxTreeNodeCount) && ((Children?.Count ?? 0) > 0))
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

        public void Unbuild(Rsc5BVH bvh, int nodeIndex1, int nodeIndex2)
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
                    Children = new List<Rsc5BVHBuilderNode>();
                    var cind1 = nodeind + 1;
                    var lcind = nodeind + node.ItemId; //(child node count)
                    while (cind1 < lcind)
                    {
                        var cnode = nodeitems[cind1];
                        var ccount = (cnode.ItemCount <= 0) ? cnode.ItemId : 1;
                        var cind2 = cind1 + ccount;
                        var chi = new Rsc5BVHBuilderNode();
                        chi.Unbuild(bvh, cind1, cind2);
                        Children.Add(chi);
                        cind1 = cind2;
                    }
                    nodeind += node.ItemId;
                }
                else //leaf node, with polygons
                {
                    Items = new List<Rsc5BVHBuilderItem>();
                    for (int i = 0; i < node.ItemCount; i++)
                    {
                        var item = new Rsc5BVHBuilderItem();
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
    public class Rsc5BVHBuilderItem
    {
        public Vector3 Min;
        public Vector3 Max;
        public int Index;
        public Rsc5Bounds Bounds;
        public Rsc5BoundPolygon Polygon;
    }



    [Flags] public enum Rsc5BoundMaterialFlags : ushort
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
    [TC(typeof(EXP))] public struct Rsc5BoundMaterial //: IMetaXmlItem
    {

        public uint Data1;
        public uint Data2;

        public Rsc5BoundsMaterialType Type
        {
            get => (Rsc5BoundsMaterialType)(Data1 & 0xFFu);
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

        public Rsc5BoundMaterialFlags Flags
        {
            get => (Rsc5BoundMaterialFlags)(((Data1 >> 24) & 0xFFu) | ((Data2 & 0xFFu) << 8));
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


        //public void WriteXml(StringBuilder sb, int indent)
        //{
        //    YbnXml.ValueTag(sb, indent, "Type", Type.Index.ToString());
        //    YbnXml.ValueTag(sb, indent, "ProceduralID", ProceduralId.ToString());
        //    YbnXml.ValueTag(sb, indent, "RoomID", RoomId.ToString());
        //    YbnXml.ValueTag(sb, indent, "PedDensity", PedDensity.ToString());
        //    YbnXml.StringTag(sb, indent, "Flags", Flags.ToString());
        //    YbnXml.ValueTag(sb, indent, "MaterialColourIndex", MaterialColorIndex.ToString());
        //    YbnXml.ValueTag(sb, indent, "Unk", Unk4.ToString());
        //}
        //public void ReadXml(XmlNode node)
        //{
        //    Type = (byte)Xml.GetChildUIntAttribute(node, "Type", "value");
        //    ProceduralId = (byte)Xml.GetChildUIntAttribute(node, "ProceduralID", "value");
        //    RoomId = (byte)Xml.GetChildUIntAttribute(node, "RoomID", "value");
        //    PedDensity = (byte)Xml.GetChildUIntAttribute(node, "PedDensity", "value");
        //    Flags = Xml.GetChildEnumInnerText<EBoundMaterialFlags>(node, "Flags");
        //    MaterialColorIndex = (byte)Xml.GetChildUIntAttribute(node, "MaterialColourIndex", "value");
        //    Unk4 = (ushort)Xml.GetChildUIntAttribute(node, "Unk", "value");
        //}

        public override string ToString()
        {
            return Data1.ToString() + ", " + Data2.ToString() + ", "
                + Type.ToString() + ", " + ProceduralId.ToString() + ", " + RoomId.ToString() + ", " + PedDensity.ToString() + ", "
                + Flags.ToString() + ", " + MaterialColorIndex.ToString() + ", " + Unk4.ToString();
        }

    }
    [TC(typeof(EXP))] public struct Rsc5BoundMaterialColour
    {
        public byte R { get; set; }
        public byte G { get; set; }
        public byte B { get; set; }
        public byte A { get; set; } //GIMS EVO saves this as "opacity" 0-100
        public override string ToString()
        {
            //return Type.ToString() + ", " + Unk0.ToString() + ", " + Unk1.ToString() + ", " + Unk2.ToString();
            return R.ToString() + ", " + G.ToString() + ", " + B.ToString() + ", " + A.ToString();
        }
    }
    [TC(typeof(EXP))] public struct Rsc5BoundsMaterialType
    {
        public byte Index { get; set; }

        public Rsc5BoundsMaterialData MaterialData
        {
            get
            {
                return Rsc5BoundsMaterialTypes.GetMaterial(this);
            }
        }

        public override string ToString()
        {
            return Rsc5BoundsMaterialTypes.GetMaterialName(this);
        }

        public static implicit operator byte(Rsc5BoundsMaterialType matType)
        {
            return matType.Index;  //implicit conversion
        }

        public static implicit operator Rsc5BoundsMaterialType(byte b)
        {
            return new Rsc5BoundsMaterialType() { Index = b };
        }
    }
    [TC(typeof(EXP))] public class Rsc5BoundsMaterialData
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
    public static class Rsc5BoundsMaterialTypes
    {
        private static Dictionary<string, Colour> ColourDict;
        public static List<Rsc5BoundsMaterialData> Materials;

        public static void Init(Rpf4FileManager fman)
        {
            //Core.Engine.Console.Write("Rsc5BoundsMaterialTypes", "Initialising Bounds Material Types...");

            var dic = new Dictionary<string, Colour>();
            string filename2 = "common.rpf\\data\\effects\\materialfx.dat";
            string txt2 = fman.GetFileUTF8Text(filename2);
            AddMaterialfxDat(txt2, dic);

            ColourDict = dic;

            var list = new List<Rsc5BoundsMaterialData>();
            string filename = "common.rpf\\data\\materials\\materials.dat";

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

            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];

                if (line[0] == '#') continue;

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

        private static void AddMaterialsDat(string txt, List<Rsc5BoundsMaterialData> list)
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
                var d = new Rsc5BoundsMaterialData();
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


        public static Rsc5BoundsMaterialData GetMaterial(Rsc5BoundsMaterialType type)
        {
            if (Materials == null) return null;
            if (type.Index >= Materials.Count) return null;
            return Materials[type.Index];
        }

        public static Rsc5BoundsMaterialData GetMaterial(byte index)
        {
            if (Materials == null) return null;
            if ((int)index >= Materials.Count) return null;
            return Materials[index];
        }

        public static string GetMaterialName(Rsc5BoundsMaterialType type)
        {
            var m = GetMaterial(type);
            if (m == null) return string.Empty;
            return m.Name;
        }

        public static Colour GetMaterialColour(Rsc5BoundsMaterialType type)
        {
            var m = GetMaterial(type);
            if (m == null) return new Colour(0xFFCCCCCC);
            return m.Colour;
        }
    }

}
