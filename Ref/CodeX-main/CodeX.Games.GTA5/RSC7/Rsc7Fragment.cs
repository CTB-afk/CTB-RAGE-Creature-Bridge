using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Xml;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{
    [TC(typeof(EXP))] public class Rsc7Fragment : Rsc7FileBase
    {
        public override ulong BlockLength => 304;
        public ulong Unknown_10h; // 0x0000000000000000
        public ulong Unknown_18h; // 0x0000000000000000
        public Vector3 BoundingSphereCenter { get; set; }
        public float BoundingSphereRadius { get; set; }
        public Rsc7Ptr<Rsc7FragDrawable> Drawable { get; set; }
        public Rsc7RawPtrArr<Rsc7FragDrawable> DrawableArray { get; set; }
        public Rsc7RawLst<Rsc7String> DrawableArrayNames { get; set; }
        public uint DrawableArrayCount { get; set; }
        public int DrawableArrayFlag { get; set; }  // 0, -1   (DrawableArray flag: 0 when ArrayCount>0, -1 when not)
        public ulong Unknown_50h; // 0x0000000000000000
        public Rsc7Str NameRef { get; set; }
        public Rsc7PtrArr<Rsc7EnvironmentCloth> Cloths { get; set; }
        public ulong Unknown_70h; // 0x0000000000000000
        public ulong Unknown_78h; // 0x0000000000000000
        public ulong Unknown_80h; // 0x0000000000000000
        public ulong Unknown_88h; // 0x0000000000000000
        public ulong Unknown_90h; // 0x0000000000000000
        public ulong Unknown_98h; // 0x0000000000000000
        public ulong Unknown_A0h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7FragBoneTransforms> BoneTransforms { get; set; }
        public int Unknown_B0h { get; set; } // 0, 944, 1088, 1200
        public int Unknown_B4h; //0x00000000
        public int Unknown_B8h { get; set; } // -364 to 16976, multiple of 16!
        public int Unknown_BCh { get; set; } // 0, -1
        public int Unknown_C0h { get; set; } // 0, 256, 512, 768, 1024, 65280
        public int Unknown_C4h { get; set; } // 1, 3, 65, 67
        public int Unknown_C8h = -1; // -1
        public float Unknown_CCh { get; set; }
        public float GravityFactor { get; set; }
        public float BuoyancyFactor { get; set; }
        public byte Unknown_D8h; // 0x00
        public byte GlassWindowsCount { get; set; }
        public ushort Unknown_DAh; // 0x0000
        public uint Unknown_DCh; // 0x00000000
        public Rsc7RawPtrArr<Rsc7FragGlassWindow> GlassWindows { get; set; }
        public ulong Unknown_E8h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7FragPhysLODGroup> PhysicsLODGroup { get; set; }
        public Rsc7Ptr<Rsc7FragDrawable> DrawableCloth { get; set; }
        public ulong Unknown_100h; // 0x0000000000000000
        public ulong Unknown_108h; // 0x0000000000000000
        public Rsc7Lst<Rsc7LightAttributes> LightAttributes { get; set; }
        public Rsc7Ptr<Rsc7FragVehicleGlassWindows> VehicleGlassWindows { get; set; }
        public ulong Unknown_128h; // 0x0000000000000000


        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            BoundingSphereCenter = reader.ReadVector3();
            BoundingSphereRadius = reader.ReadSingle();
            Drawable = reader.ReadPtr<Rsc7FragDrawable>();
            DrawableArray = reader.ReadRawPtrArrPtr<Rsc7FragDrawable>();
            DrawableArrayNames = reader.ReadRawLstPtr<Rsc7String>();
            DrawableArrayCount = reader.ReadUInt32();
            DrawableArrayFlag = reader.ReadInt32();
            Unknown_50h = reader.ReadUInt64();
            NameRef = reader.ReadStr();
            Cloths = reader.ReadPtrArr<Rsc7EnvironmentCloth>();
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Unknown_A0h = reader.ReadUInt64();
            BoneTransforms = reader.ReadPtr<Rsc7FragBoneTransforms>();
            Unknown_B0h = reader.ReadInt32();
            Unknown_B4h = reader.ReadInt32();
            Unknown_B8h = reader.ReadInt32();
            Unknown_BCh = reader.ReadInt32();
            Unknown_C0h = reader.ReadInt32();
            Unknown_C4h = reader.ReadInt32();
            Unknown_C8h = reader.ReadInt32();
            Unknown_CCh = reader.ReadSingle();
            GravityFactor = reader.ReadSingle();
            BuoyancyFactor = reader.ReadSingle();
            Unknown_D8h = reader.ReadByte();
            GlassWindowsCount = reader.ReadByte();
            Unknown_DAh = reader.ReadUInt16();
            Unknown_DCh = reader.ReadUInt32();
            GlassWindows = reader.ReadRawPtrArrPtr<Rsc7FragGlassWindow>();
            Unknown_E8h = reader.ReadUInt64();
            PhysicsLODGroup = reader.ReadPtr<Rsc7FragPhysLODGroup>();
            DrawableCloth = reader.ReadPtr<Rsc7FragDrawable>();
            Unknown_100h = reader.ReadUInt64();
            Unknown_108h = reader.ReadUInt64();
            LightAttributes = reader.ReadLst<Rsc7LightAttributes>();
            VehicleGlassWindows = reader.ReadPtr<Rsc7FragVehicleGlassWindows>();
            Unknown_128h = reader.ReadUInt64();

            DrawableArray = reader.ReadRawPtrArrItems(DrawableArray, DrawableArrayCount);
            DrawableArrayNames = reader.ReadRawLstItems(DrawableArrayNames, DrawableArrayCount);
            GlassWindows = reader.ReadRawPtrArrItems(GlassWindows, GlassWindowsCount);


            if (Drawable.Item != null)
            {
                Drawable.Item.Lights = LightAttributes.Items;
                if ((LightAttributes.Items != null) && (Drawable.Item.SkeletonRef.Item != null))
                {
                    foreach (var light in LightAttributes.Items)
                    {
                        light.AttachToSkeleton(Drawable.Item.SkeletonRef.Item);
                        light.Piece = Drawable.Item;
                    }
                }
                if (LightAttributes.Items != null)
                {
                    Drawable.Item.UpdateBounds();
                }

                var plod1c = PhysicsLODGroup.Item?.PhysicsLOD1.Item?.Children.Items;
                var shadergroup = Drawable.Item.ShaderGroup.Item;
                if ((shadergroup != null) && (plod1c != null))
                {
                    foreach (var child in plod1c)
                    {
                        var cd1 = child.Drawable1.Item;
                        if (cd1 != null)
                        {
                            if (cd1.ShaderGroup.Item == null)
                            {
                                cd1.AssignGeometryShaders(shadergroup);
                            }
                        }
                    }
                }
            }
        }

    }

    [TC(typeof(EXP))] public class Rsc7FragDrawable : Rsc7DrawableBase
    {
        public override ulong BlockLength => 336;
        public ulong Unknown_0A8h; // 0x0000000000000000
        public Matrix4x4 FragMatrix { get; set; }
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }
        public Rsc7Arr<ulong> FragMatricesInds { get; set; }
        public Rsc7Arr<Matrix4x4> FragMatrices { get; set; }//capacity always 1?
        public ulong Unknown_118h; // 0x0000000000000000
        public ulong Unknown_120h; // 0x0000000000000000
        public ulong Unknown_128h; // 0x0000000000000000
        public Rsc7Str NameRef { get; set; }
        public ulong Unknown_138h; // 0x0000000000000000
        public ulong Unknown_140h; // 0x0000000000000000
        public ulong Unknown_148h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            Unknown_0A8h = reader.ReadUInt64();
            FragMatrix = reader.ReadStruct<Matrix4x4>();
            Bounds = reader.ReadPtr(Rsc7Bounds.Create);
            FragMatricesInds = reader.ReadArr<ulong>();
            FragMatrices = reader.ReadArr<Matrix4x4>();
            Unknown_118h = reader.ReadUInt64();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();
            NameRef = reader.ReadStr();
            Unknown_138h = reader.ReadUInt64();
            Unknown_140h = reader.ReadUInt64();
            Unknown_148h = reader.ReadUInt64();

            Name = NameRef.Value;
            Collider = Bounds.Item;
        }

    }

    [TC(typeof(EXP))] public class Rsc7FragBoneTransforms : Rsc7BlockBase
    {
        public override ulong BlockLength => (ulong)(32 + ((Items?.Length ?? 0) * 48));
        public ulong Unknown_00h; // 0x0000000000000000
        public ulong Unknown_08h; // 0x0000000000000000
        public byte ItemCount1 { get; set; }
        public byte ItemCount2 { get; set; }
        public ushort Unknown_12h { get; set; } // 0, 1
        public uint Unknown_14h; // 0x00000000
        public ulong Unknown_18h; // 0x0000000000000000
        public Matrix3x4[] Items { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            ItemCount1 = reader.ReadByte();
            ItemCount2 = reader.ReadByte();
            Unknown_12h = reader.ReadUInt16();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt64();
            Items = reader.ReadArray<Matrix3x4>(ItemCount1, false);
        }
        public override void Write(Rsc7DataWriter writer)
        {
            //writer.Write(Unknown_00h);
            //writer.Write(Unknown_08h);
            //writer.Write(ItemCount1);
            //writer.Write(ItemCount2);
            //writer.Write(Unknown_12h);
            //writer.Write(Unknown_14h);
            //writer.Write(Unknown_18h);
            //writer.Write(Items);
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragGlassWindow : Rsc7BlockBase
    {
        public override ulong BlockLength => 112;
        public Matrix4x4 Projection { get; set; }
        public Rsc7VertexDeclaration VertexDeclaration { get; set; } //this all equates to VertexTypePNCTT
        public float Thickness { get; set; } //probably
        public ushort UnkUshort1 = 2; //2
        public ushort Flags { get; set; }//512, 768, 1280 etc ... flags
        public float UnkFloat18 { get; set; } //another scale in UV space..?
        public float UnkFloat19 { get; set; } //(as above, Vector2)
        public Vector3 Tangent { get; set; }
        public uint UnkUint4 = 0x7f800001; // 0x7f800001

        public byte FlagsLo { get { return (byte)((Flags >> 0) & 0xFF); } }
        public byte FlagsHi { get { return (byte)((Flags >> 8) & 0xFF); } }
        public Rsc7FragPhysGroup Group { get; set; }
        public Rsc7FragPhysLOD GroupLOD { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            Projection = reader.ReadStruct<Matrix4x4>();
            VertexDeclaration = reader.ReadBlock<Rsc7VertexDeclaration>();
            Thickness = reader.ReadSingle();
            UnkUshort1 = reader.ReadUInt16();
            Flags = reader.ReadUInt16();
            UnkFloat18 = reader.ReadSingle();
            UnkFloat19 = reader.ReadSingle();
            Tangent = reader.ReadVector3();
            UnkUint4 = reader.ReadUInt32();

        }

        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragVehicleGlassWindows : Rsc7BlockBase
    {
        public override ulong BlockLength => TotalLength;
        public uint Unknown_0h { get; set; } = 0x56475748; // "VGWH"   ...vehicle glass window H..?
        public ushort Unknown_4h { get; set; } = 112;// = length of item headers
        public ushort ItemCount { get; set; }
        public uint TotalLength { get; set; }
        public WindowOffset[] WindowOffsets { get; set; }
        public uint UnkUint0 { get; set; } = 0;
        public Window[] Windows { get; set; }



        public override void Read(Rsc7DataReader reader)
        {
            Unknown_0h = reader.ReadUInt32(); // "VGWH"   ...vehicle glass window H..?
            Unknown_4h = reader.ReadUInt16(); //112 = length of item headers
            ItemCount = reader.ReadUInt16();
            TotalLength = reader.ReadUInt32();
            WindowOffsets = reader.ReadArray<WindowOffset>(ItemCount + (ItemCount & 1u), false); //offsets in here start at just after UnkUint0
            UnkUint0 = reader.ReadUInt32();//0

            if (WindowOffsets == null) return;

            ulong coffset = (ulong)(16 + WindowOffsets.Length * 8);

            Windows = new Window[ItemCount];
            for (int i = 0; i < ItemCount; i++)
            {
                var rpos = reader.Position;
                var u = new Window();
                u.Read(reader);
                Windows[i] = u;
                coffset += reader.Position - rpos;

                var padd = (16 - (coffset % 16)) % 16;
                if (padd > 0)
                {
                    u.Padding = reader.ReadBytes((int)padd);
                    coffset += padd;

                    //foreach (var b in u.Padding)
                    //{
                    //    if (b != 0)
                    //    { }
                    //}
                }
            }

            //if (coffset != TotalLength)
            //{ }
            //if (Unknown_4h != 112)
            //{ }//no hit
            //if (UnkUint0 != 0)
            //{ }//no hit

            //// just testing
            //BuildOffsets();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }


        [TC(typeof(EXP))] public struct WindowOffset
        {
            public uint ItemID { get; set; }
            public uint Offset { get; set; }
            public override string ToString()
            {
                return ItemID.ToString() + ": " + Offset.ToString();
            }
        }
        [TC(typeof(EXP))] public class Window
        {
            public Matrix4x4 Projection { get; set; } //NOTE: M44 is not actually part of this matrix, what actually is it? the value needs to be 1.0 for projection to be correct, but file contains other values. maybe some scaling factor?
            public uint UnkUint1 { get; set; } = 0x56475743; // "VGWC"    vehicle glass window C..?
            public ushort ItemID { get; set; }
            public ushort UnkUshort1 { get; set; }
            public ushort ShatterMapWidth { get; set; } //max value of all End1 and End2 in ItemDatas, plus 1
            public ushort ItemDataCount { get; set; }//count of item data arrays
            public ushort ItemDataByteLength { get; set; }//total byte length of ItemDatas plus byte length of ItemDataOffsets
            public ushort UnkUshort3; // 0
            public uint UnkUint2; // 0
            public uint UnkUint3; // 0
            public float UnkFloat17 { get; set; }
            public float UnkFloat18 { get; set; }
            public ushort UnkUshort4 { get; set; } //0, 1
            public ushort UnkUshort5 { get; set; } //2, 2050
            public float CracksTextureTiling { get; set; } // UV multiplier for the "shattered" cracks texture that is applied when the window is broken
            public uint UnkUint4; // 0
            public uint UnkUint5; // 0
            public ushort[] ShatterMapRowOffsets { get; set; }//byte offsets for shatter map array
            public WindowShatterMapRow[] ShatterMap { get; set; }

            public byte[] Padding { get; set; }//should just be leftover padding, TODO: getrid of this

            public uint ItemDataLength
            {
                get
                {
                    uint bc = (ShatterMapRowOffsets != null) ? ItemDataCount * 2u : 0;
                    if (ShatterMap != null)
                    {
                        foreach (var u in ShatterMap)
                        {
                            bc += u.TotalLength;
                        }
                    }
                    return bc;
                }
            }
            public uint TotalLength
            {
                get
                {
                    uint bc = 112;
                    //bc += (uint)(Padding?.Length??0);
                    bc += ItemDataLength;
                    return bc;
                }
            }

            public void Read(Rsc7DataReader reader)
            {
                Projection = reader.ReadStruct<Matrix4x4>();
                UnkUint1 = reader.ReadUInt32(); //0x56475743 "VGWC"
                ItemID = reader.ReadUInt16();
                UnkUshort1 = reader.ReadUInt16();
                ShatterMapWidth = reader.ReadUInt16();
                ItemDataCount = reader.ReadUInt16();//count of item data arrays
                ItemDataByteLength = reader.ReadUInt16();//total byte length of ItemDatas plus byte length of ItemDataOffsets
                UnkUshort3 = reader.ReadUInt16();//0
                UnkUint2 = reader.ReadUInt32();//0
                UnkUint3 = reader.ReadUInt32();//0
                UnkFloat17 = reader.ReadSingle();
                UnkFloat18 = reader.ReadSingle();
                UnkUshort4 = reader.ReadUInt16();//0, 1
                UnkUshort5 = reader.ReadUInt16();//2, 2050
                CracksTextureTiling = reader.ReadSingle();
                UnkUint4 = reader.ReadUInt32();//0
                UnkUint5 = reader.ReadUInt32();//0


                if (ItemDataByteLength != 0)//sometimes this is 0 and UnkUshort3>0, which is weird
                {
                    ShatterMapRowOffsets = reader.ReadArray<ushort>(ItemDataCount, false);//byte offsets for following array
                    ShatterMap = new WindowShatterMapRow[ItemDataCount];
                    for (int i = 0; i < ItemDataCount; i++)
                    {
                        //var toffset = ItemDataOffsets[i];
                        var u = new WindowShatterMapRow();
                        u.Read(reader);
                        ShatterMap[i] = u;
                    }
                }
                else
                { }


                //switch (UnkUshort1)
                //{
                //    case 3:
                //    case 4:
                //    case 5:
                //    case 6:
                //    case 7:
                //    case 8:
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
                //        break;
                //    default:
                //        break;
                //}
                //switch (UnkUshort2)
                //{
                //    case 1:
                //    case 10:
                //    case 15:
                //    case 20:
                //    case 22:
                //    case 23:
                //    case 25:
                //    case 26:
                //    case 28:
                //    case 29:
                //    case 32:
                //    case 34:
                //    case 36:
                //    case 37:
                //    case 39:
                //    case 41:
                //    case 46:
                //    case 47:
                //    case 48:
                //    case 49:
                //    case 50:
                //    case 51:
                //    case 52:
                //    case 53:
                //    case 54:
                //    case 55:
                //    case 56:
                //    case 57:
                //    case 58:
                //    case 59:
                //    case 61:
                //    case 66:
                //    case 74:
                //    case 77:
                //    case 106:
                //        break;
                //    default:
                //        break;//+more...
                //}
                //if (UnkUshort3 != 0)
                //{ }//no hit
                //if ((UnkUint2 != 0) || (UnkUint3 != 0) || (UnkUint4 != 0) || (UnkUint5 != 0))
                //{ }//no hit
                //if ((UnkUshort4 != 0) && (UnkUshort4 != 1))  //1 in carbonrs.yft, policeb.yft, vader.yft
                //{ }//no hit
                //if ((UnkUshort5 != 2) && (UnkUshort5 != 2050))  //2050 in cablecar.yft, submersible2.yft 
                //{ }//no hit
                //if (UnkFloat4 != 0)
                //{ }//no hit
                //if (UnkFloat8 != 0)
                //{ }//no hit
                //if (UnkFloat12 != 0)
                //{ }//no hit

                ////testing!
                //BuildOffsets();
            }
            public void Write(Rsc7DataWriter writer)
            {
                //writer.Write(Projection);
                //writer.Write(UnkUint1);
                //writer.Write(ItemID);
                //writer.Write(UnkUshort1);
                //writer.Write(ShatterMapWidth);
                //writer.Write(ItemDataCount);
                //writer.Write(ItemDataByteLength);
                //writer.Write(UnkUshort3);
                //writer.Write(UnkUint2);
                //writer.Write(UnkUint3);
                //writer.Write(UnkFloat17);
                //writer.Write(UnkFloat18);
                //writer.Write(UnkUshort4);
                //writer.Write(UnkUshort5);
                //writer.Write(CracksTextureTiling);
                //writer.Write(UnkUint4);
                //writer.Write(UnkUint5);
                //writer.WriteStructs(ShatterMapRowOffsets);

                //if (ShatterMap != null)
                //{
                //    foreach (var ud in ShatterMap)
                //    {
                //        ud.Write(writer);
                //    }
                //}

                ////if (Padding != null)
                ////{
                ////    writer.Write(Padding);
                ////}

            }
            public void WriteXml(StringBuilder sb, int indent)
            {
                Xml.ValueTag(sb, indent, "ItemID", ItemID.ToString());
                Xml.ValueTag(sb, indent, "UnkUshort1", UnkUshort1.ToString());
                Xml.ValueTag(sb, indent, "UnkUshort4", UnkUshort4.ToString());
                Xml.ValueTag(sb, indent, "UnkUshort5", UnkUshort5.ToString());
                Xml.OpenTag(sb, indent, "Projection");
                Xml.WriteRawArrayContent(sb, indent + 1, Projection.ToArray(), FloatUtil.ToString, 4);
                Xml.CloseTag(sb, indent, "Projection");
                Xml.ValueTag(sb, indent, "UnkFloat17", FloatUtil.ToString(UnkFloat17));
                Xml.ValueTag(sb, indent, "UnkFloat18", FloatUtil.ToString(UnkFloat18));
                Xml.ValueTag(sb, indent, "CracksTextureTiling", FloatUtil.ToString(CracksTextureTiling));
                if (ShatterMap != null)
                {
                    Xml.OpenTag(sb, indent, "ShatterMap");
                    var cind = indent + 1;
                    foreach (var item in ShatterMap)
                    {
                        Xml.Indent(sb, cind);
                        item.WriteLine(sb, ShatterMapWidth);
                    }
                    Xml.CloseTag(sb, indent, "ShatterMap");
                }
            }
            public void ReadXml(XmlNode node)
            {
                ItemID = (ushort)Xml.GetChildUIntAttribute(node, "ItemID", "value");
                UnkUshort1 = (ushort)Xml.GetChildUIntAttribute(node, "UnkUshort1", "value");
                UnkUshort4 = (ushort)Xml.GetChildUIntAttribute(node, "UnkUshort4", "value");
                UnkUshort5 = (ushort)Xml.GetChildUIntAttribute(node, "UnkUshort5", "value");
                Projection = Xml.GetChildMatrix(node, "Projection");
                UnkFloat17 = Xml.GetChildFloatAttribute(node, "UnkFloat17", "value");
                UnkFloat18 = Xml.GetChildFloatAttribute(node, "UnkFloat18", "value");
                CracksTextureTiling = Xml.GetChildFloatAttribute(node, "CracksTextureTiling", "value");
                var smnode = node.SelectSingleNode("ShatterMap");
                if (smnode != null)
                {
                    var smlist = new List<WindowShatterMapRow>();
                    var smstr = smnode.InnerText.Trim();
                    var smstrs = smstr.Split('\n');
                    foreach (var smrstr in smstrs)
                    {
                        var rstr = smrstr.Trim();
                        var smr = new WindowShatterMapRow();
                        smr.ReadLine(rstr);
                        smlist.Add(smr);
                    }
                    ShatterMap = smlist.ToArray();
                }
                BuildOffsets();
            }

            public void BuildOffsets()
            {
                var o = 0u;
                var offs = new List<ushort>();
                var maxend = 0;

                if (ShatterMap != null)
                {
                    foreach (var item in ShatterMap)
                    {
                        offs.Add((ushort)o);
                        o += item.TotalLength;
                        var dl = item.DataLength + item.Start1;
                        maxend = Math.Max(Math.Max(maxend, item.End1), item.End2);
                    }
                    o += (uint)(ShatterMap.Length * 2);
                }

                ////testing
                //if ((ItemDataOffsets?.Length ?? 0) != offs.Count)
                //{ }
                //else
                //{
                //    for (int i = 0; i < offs.Count; i++)
                //    {
                //        if (ItemDataOffsets[i] != offs[i])
                //        { }//no hit!
                //    }
                //}

                ShatterMapRowOffsets = offs.ToArray();

                ////testing
                //if (ItemDataByteLength != o)
                //{ }//no hit!
                ItemDataByteLength = (ushort)o;

                ItemDataCount = (ushort)(ShatterMap?.Length ?? 0);

                //if (UnkUshort2 != maxend + 1)
                //{ }//no hit
                ShatterMapWidth = (ushort)(maxend + 1);

            }

            public override string ToString()
            {
                return ItemID.ToString() + ": " + UnkUshort1.ToString() + ": " + ShatterMapWidth.ToString() + ": " + ItemDataCount.ToString() + ": " + ItemDataByteLength.ToString() + ": " + UnkUshort3.ToString();
            }
        }
        [TC(typeof(EXP))] public class WindowShatterMapRow
        {
            public byte Start1 { get; set; }
            public byte End1 { get; set; }
            public byte[] Data1 { get; set; }
            public byte Start2 { get; set; }
            public byte End2 { get; set; }
            public byte[] Data2 { get; set; }

            public uint DataLength
            {
                get
                {
                    uint bc = 0;
                    bc += (uint)(Data1?.Length ?? 0);
                    bc += (uint)(Data2?.Length ?? 0);
                    return bc;
                }
            }
            public uint TotalLength
            {
                get
                {
                    uint bc = 2;
                    bc += DataLength;
                    if (Data1 != null) bc++;
                    if (Start2 != 255) bc++;
                    return bc;
                }
            }


            public void Read(Rsc7DataReader reader)
            {
                Start1 = reader.ReadByte();
                End1 = reader.ReadByte();

                int n = (End1 - Start1) + 1;
                if (n > 0)
                {
                    Data1 = reader.ReadBytes(n);
                    Start2 = reader.ReadByte();

                    if (Start2 != 255)
                    {
                        End2 = reader.ReadByte();

                        var n2 = (End2 - Start2) + 1;
                        if (n2 > 0)
                        {
                            Data2 = reader.ReadBytes(n2);
                        }
                    }
                }
                else
                { }

            }
            public void Write(Rsc7DataWriter writer)
            {
                //writer.Write(Start1);
                //writer.Write(End1);

                //if (Data1 != null)
                //{
                //    writer.Write(Data1);
                //    writer.Write(Start2);

                //    if (Start2 != 255)
                //    {
                //        writer.Write(End2);

                //        if (Data2 != null)
                //        {
                //            writer.Write(Data2);
                //        }
                //    }
                //}


            }
            public void WriteXml(StringBuilder sb, int indent)
            {
                Xml.ValueTag(sb, indent, "Start1", Start1.ToString());
                if (Data1 != null)
                {
                    Xml.WriteRawArray(sb, indent, "Data1", Data1);
                }
                if (Data2 != null)
                {
                    Xml.ValueTag(sb, indent, "Start2", Start2.ToString());
                    Xml.WriteRawArray(sb, indent, "Data2", Data2);
                }
            }
            public void ReadXml(XmlNode node)
            {
                Data1 = Xml.GetChildRawByteArray(node, "Data1", 10); if ((Data1?.Length ?? 0) == 0) Data1 = null;
                Data2 = Xml.GetChildRawByteArray(node, "Data2", 10); if ((Data2?.Length ?? 0) == 0) Data2 = null;
                Start1 = (byte)Xml.GetChildUIntAttribute(node, "Start1", "value");
                End1 = (byte)(Start1 + (Data1?.Length ?? 0) - 1);
                if (Data2 != null)
                {
                    Start2 = (byte)Xml.GetChildUIntAttribute(node, "Start2", "value");
                    End2 = (byte)(Start2 + (Data2?.Length ?? 0) - 1);
                }
                else
                {
                    Start2 = 255;
                    End2 = 0;
                }
            }


            public void WriteLine(StringBuilder sb, int width)
            {
                int cpos = 0;
                if (Data1 != null)
                {
                    for (int i = 0; i < Start1; i++)
                    {
                        sb.Append("##");
                    }
                    for (int i = 0; i < Data1.Length; i++)
                    {
                        sb.Append(Xml.FormatHexByte(Data1[i]));
                    }
                    cpos = Start1 + Data1.Length;
                }
                if (Data2 != null)
                {
                    for (int i = cpos; i < Start2; i++)
                    {
                        sb.Append("--");
                    }
                    for (int i = 0; i < Data2.Length; i++)
                    {
                        sb.Append(Xml.FormatHexByte(Data2[i]));
                    }
                    cpos = Start2 + Data2.Length;
                }
                for (int i = cpos; i < width; i++)
                {
                    sb.Append("##");
                }
                sb.AppendLine();
            }
            public void ReadLine(string s)
            {

                var d1 = new List<byte>();
                var d2 = new List<byte>();
                bool b1 = false;
                bool b2 = false;
                var s1 = 0;
                var s2 = 255;
                var e1 = 0;
                var e2 = 0;
                var l = s.Length / 2;
                for (int i = 0; i < l; i++)
                {
                    var sc = s.Substring(i * 2, 2);
                    if (sc == "##")
                    {
                        if (!b1)
                        {
                            s1 = i + 1;
                        }
                        else
                        {
                            break;
                        }
                    }
                    else if (sc == "--")
                    {
                        s2 = i + 1;
                        b2 = true;
                    }
                    else
                    {
                        b1 = true;
                        byte val = Convert.ToByte(sc, 16);
                        if (b2)
                        {
                            d2.Add(val);
                            e2 = i;
                        }
                        else
                        {
                            d1.Add(val);
                            e1 = i;
                            if ((val == 255) && (i == 0))
                            {
                                s2 = i + 1;
                                b2 = true;
                            }
                        }
                    }
                }

                Start1 = (byte)s1;
                Start2 = (byte)s2;
                End1 = (byte)e1;
                End2 = (byte)e2;
                Data1 = (d1.Count > 0) ? d1.ToArray() : null;
                Data2 = (d2.Count > 0) ? d2.ToArray() : null;

            }

            public int GetValue(int x)
            {
                if (x < 0) return -1;
                if (Data1 != null)
                {
                    if (x < Start1) return -1;
                    var cpos = x - Start1;
                    if (cpos < Data1.Length) return Data1[cpos];
                }
                if (Data2 != null)
                {
                    if (x < Start2) return 256;
                    var cpos = x - Start2;
                    if (cpos < Data2.Length) return Data2[cpos];
                }
                return -1;
            }

            public override string ToString()
            {
                return Start1.ToString() + ": " + End1.ToString() + ", " + Start2.ToString() + ": " + End2.ToString();
            }
        }

    }

    [TC(typeof(EXP))] public class Rsc7FragPhysLODGroup : Rsc7BlockBase
    {
        public override ulong BlockLength => 48;
        public ulong VFT { get; set; } = 0x00000001406056B0;
        public ulong Unknown_08h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7FragPhysLOD> PhysicsLOD1 { get; set; }
        public Rsc7Ptr<Rsc7FragPhysLOD> PhysicsLOD2 { get; set; }
        public Rsc7Ptr<Rsc7FragPhysLOD> PhysicsLOD3 { get; set; }
        public ulong Unknown_28h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            PhysicsLOD1 = reader.ReadPtr<Rsc7FragPhysLOD>();
            PhysicsLOD2 = reader.ReadPtr<Rsc7FragPhysLOD>();
            PhysicsLOD3 = reader.ReadPtr<Rsc7FragPhysLOD>();
            Unknown_28h = reader.ReadUInt64();
        }

        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysLOD : Rsc7BlockBase
    {
        public override ulong BlockLength => 304;
        public ulong VFT { get; set; } = 0x00000001406056D8;
        public ulong Unknown_08h; // 0x0000000000000000
        public uint Unknown_10h; // 0x00000000
        public float Unknown_14h { get; set; }
        public float Unknown_18h { get; set; }
        public float Unknown_1Ch { get; set; }
        public Rsc7Ptr<Rsc7FragPhysArticulatedBodyType> ArticulatedBodyType { get; set; }
        public Rsc7RawArr<float> ChildrenUnkFloats { get; set; }
        public Vector4 PositionOffset { get; set; } //W=0x7f800001, 0x7fc00001
        public Vector4 Unknown_40h { get; set; } //W=0x7f800001, 0x7fc00001
        public Vector4 Unknown_50h { get; set; } //W=0x7f800001
        public Vector4 DampingLinearC { get; set; } //W=0x7f800001
        public Vector4 DampingLinearV { get; set; } //W=0x7f800001
        public Vector4 DampingLinearV2 { get; set; } //W=0x7f800001
        public Vector4 DampingAngularC { get; set; } //W=0x7f800001
        public Vector4 DampingAngularV { get; set; } //W=0x7f800001
        public Vector4 DampingAngularV2 { get; set; } //W=0x7f800001
        public Rsc7RawLst<Rsc7String> GroupNames { get; set; } //fixed length strings (40 chars), also possibly an extra ulong VFT after the pointers?
        public Rsc7RawPtrArr<Rsc7FragPhysGroup> Groups { get; set; }
        public Rsc7RawPtrArr<Rsc7FragPhysChild> Children { get; set; }
        public Rsc7Ptr<Rsc7FragPhysArchetype> Archetype1 { get; set; }
        public Rsc7Ptr<Rsc7FragPhysArchetype> Archetype2 { get; set; }
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }
        public Rsc7RawArr<Vector4> ChildrenInertiaTensors { get; set; }
        public Rsc7RawArr<Vector4> ChildrenUnkVecs { get; set; }
        public Rsc7Ptr<Rsc7FragPhysTransforms> FragTransforms { get; set; }
        public Rsc7RawArr<byte> UnknownData1 { get; set; }
        public Rsc7RawArr<byte> UnknownData2 { get; set; }
        public byte UnknownData1Count { get; set; }
        public byte UnknownData2Count { get; set; }
        public byte GroupsCount { get; set; }
        public byte RootGroupsCount { get; set; }
        public byte Unknown_11Ch = 1; // 0x01
        public byte ChildrenCount { get; set; }
        public byte ChildrenCount2 { get; set; }
        public byte Unknown_11Fh; // 0x00
        public ulong Unknown_120h; // 0x0000000000000000
        public ulong Unknown_128h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt32();
            Unknown_14h = reader.ReadSingle();
            Unknown_18h = reader.ReadSingle();
            Unknown_1Ch = reader.ReadSingle();
            ArticulatedBodyType = reader.ReadPtr<Rsc7FragPhysArticulatedBodyType>();
            ChildrenUnkFloats = reader.ReadRawArrPtr<float>();
            PositionOffset = reader.ReadVector4();
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            DampingLinearC = reader.ReadVector4();
            DampingLinearV = reader.ReadVector4();
            DampingLinearV2 = reader.ReadVector4();
            DampingAngularC = reader.ReadVector4();
            DampingAngularV = reader.ReadVector4();
            DampingAngularV2 = reader.ReadVector4();
            GroupNames = reader.ReadRawLstPtr<Rsc7String>();
            Groups = reader.ReadRawPtrArrPtr<Rsc7FragPhysGroup>();
            Children = reader.ReadRawPtrArrPtr<Rsc7FragPhysChild>();
            Archetype1 = reader.ReadPtr<Rsc7FragPhysArchetype>();
            Archetype2 = reader.ReadPtr<Rsc7FragPhysArchetype>();
            Bounds = reader.ReadPtr(Rsc7Bounds.Create);
            ChildrenInertiaTensors = reader.ReadRawArrPtr<Vector4>();
            ChildrenUnkVecs = reader.ReadRawArrPtr<Vector4>();
            FragTransforms = reader.ReadPtr<Rsc7FragPhysTransforms>();
            UnknownData1 = reader.ReadRawArrPtr<byte>();
            UnknownData2 = reader.ReadRawArrPtr<byte>();
            UnknownData1Count = reader.ReadByte();
            UnknownData2Count = reader.ReadByte();
            GroupsCount = reader.ReadByte();
            RootGroupsCount = reader.ReadByte();
            Unknown_11Ch = reader.ReadByte();
            ChildrenCount = reader.ReadByte();
            ChildrenCount2 = reader.ReadByte();
            Unknown_11Fh = reader.ReadByte();
            Unknown_120h = reader.ReadUInt64();
            Unknown_128h = reader.ReadUInt64();

            ChildrenUnkFloats = reader.ReadRawArrItems(ChildrenUnkFloats, ChildrenCount);
            GroupNames = reader.ReadRawLstItems(GroupNames, GroupsCount, r => new Rsc7String(40));
            Groups = reader.ReadRawPtrArrItems(Groups, GroupsCount);
            Children = reader.ReadRawPtrArrItems(Children, ChildrenCount);
            ChildrenInertiaTensors = reader.ReadRawArrItems(ChildrenInertiaTensors, ChildrenCount);
            ChildrenUnkVecs = reader.ReadRawArrItems(ChildrenUnkVecs, ChildrenCount);
            UnknownData1 = reader.ReadRawArrItems(UnknownData1, UnknownData1Count);
            UnknownData2 = reader.ReadRawArrItems(UnknownData2, UnknownData2Count);

        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysArticulatedBodyType : Rsc7BlockBase
    {
        public override ulong BlockLength => 176;
        public ulong VFT { get; set; } = 0x000000014062B8F8;
        public ulong Unknown_08h; // 0x0000000000000000
        public uint[] ItemIndices { get; set; } // array of 22 uints
        public uint Unknown_68h; // 0x00000000
        public float Unknown_6Ch = 1.0f; // 1.0f
        public ulong Unknown_70h; // 0x0000000000000000
        public Rsc7RawPtrArr<Rsc7FragPhysJoint> Joints { get; set; }
        public Rsc7RawArr<Vector4> UnknownVectors { get; set; }
        public byte UnknownVectorsCount { get; set; }
        public byte JointsCount { get; set; }
        public byte[] ItemFlags { get; set; } //array of 22 bytes, could be joint types?
        public ulong Unknown_A0h; // 0x0000000000000000
        public ulong Unknown_A8h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            ItemIndices = reader.ReadArray<uint>(22, false);
            Unknown_68h = reader.ReadUInt32();
            Unknown_6Ch = reader.ReadSingle();
            Unknown_70h = reader.ReadUInt64();
            Joints = reader.ReadRawPtrArrPtr<Rsc7FragPhysJoint>();
            UnknownVectors = reader.ReadRawArrPtr<Vector4>();
            UnknownVectorsCount = reader.ReadByte();
            JointsCount = reader.ReadByte();
            ItemFlags = reader.ReadBytes(22);
            Unknown_A0h = reader.ReadUInt64();
            Unknown_A8h = reader.ReadUInt64();

            Joints = reader.ReadRawPtrArrItems(Joints, JointsCount, Rsc7FragPhysJoint.Create);
            UnknownVectors = reader.ReadRawArrItems(UnknownVectors, UnknownVectorsCount);

        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysJoint : Rsc7BlockBase
    {
        public override ulong BlockLength => 32;
        public ulong VFT { get; set; } // 0x00000001xxxxxxxx
        public ulong Unknown_08h; // 0x0000000000000000
        public float Unknown_10h = 0.825f; // 0x3F533333 (0.825f)
        public byte Unknown_14h; // 0x00
        public JointType Type { get; set; }
        public byte FragIndex1 { get; set; }
        public byte FragIndex2 { get; set; }
        public ulong Unknown_18h; // 0x0000000000000000

        public enum JointType : byte
        {
            DOF1 = 0,
            DOF3 = 1,
        }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadSingle();
            Unknown_14h = reader.ReadByte();
            Type = (JointType)reader.ReadByte();
            FragIndex1 = reader.ReadByte();
            FragIndex2 = reader.ReadByte();
            Unknown_18h = reader.ReadUInt64();
        }

        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }


        public static Rsc7FragPhysJoint Create(JointType type)
        {
            switch (type)
            {
                case JointType.DOF1: return new Rsc7FragPhysJoint1Dof();
                case JointType.DOF3: return new Rsc7FragPhysJoint3Dof();
                default: return null;// throw new Exception("Unknown type");
            }
        }
        public static Rsc7FragPhysJoint Create(Rsc7DataReader reader)
        {
            reader.Position += 21;
            var type = (JointType)reader.ReadByte();
            reader.Position -= 22;
            return Create(type);
        }

    }

    [TC(typeof(EXP))] public class Rsc7FragPhysJoint1Dof : Rsc7FragPhysJoint
    {
        public override ulong BlockLength => 176;
        public Vector4 Unknown_20h { get; set; }
        public Vector4 Unknown_30h { get; set; }
        public Vector4 Unknown_40h { get; set; }
        public Vector4 Unknown_50h { get; set; }
        public Vector4 Unknown_60h { get; set; }
        public Vector4 Unknown_70h { get; set; }
        public Vector4 Unknown_80h { get; set; }
        public Vector4 Unknown_90h { get; set; }
        public Vector4 Unknown_A0h { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4();
            Unknown_30h = reader.ReadVector4();
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            Unknown_60h = reader.ReadVector4();
            Unknown_70h = reader.ReadVector4();
            Unknown_80h = reader.ReadVector4();
            Unknown_90h = reader.ReadVector4();
            Unknown_A0h = reader.ReadVector4();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            //writer.Write(Unknown_20h);
            //writer.Write(Unknown_30h);
            //writer.Write(Unknown_40h);
            //writer.Write(Unknown_50h);
            //writer.Write(Unknown_60h);
            //writer.Write(Unknown_70h);
            //writer.Write(Unknown_80h);
            //writer.Write(Unknown_90h);
            //writer.Write(Unknown_A0h);
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysJoint3Dof : Rsc7FragPhysJoint
    {
        public override ulong BlockLength => 240;
        public Vector4 Unknown_20h { get; set; }
        public Vector4 Unknown_30h { get; set; }
        public Vector4 Unknown_40h { get; set; }
        public Vector4 Unknown_50h { get; set; }
        public Vector4 Unknown_60h { get; set; }
        public Vector4 Unknown_70h { get; set; }
        public Vector4 Unknown_80h { get; set; }
        public Vector4 Unknown_90h { get; set; }
        public Vector4 Unknown_A0h { get; set; }
        public Vector4 Unknown_B0h { get; set; } // 0x00000000
        public Vector4 Unknown_C0h { get; set; } = new Vector4(1e8f); // 0x4CBEBC20  1e8f
        public Vector4 Unknown_D0h { get; set; } = new Vector4(-1e8f); // 0xCCBEBC20 -1e8f
        public Vector4 Unknown_E0h { get; set; } // 0x00000000

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_20h = reader.ReadVector4();
            Unknown_30h = reader.ReadVector4();
            Unknown_40h = reader.ReadVector4();
            Unknown_50h = reader.ReadVector4();
            Unknown_60h = reader.ReadVector4();
            Unknown_70h = reader.ReadVector4();
            Unknown_80h = reader.ReadVector4();
            Unknown_90h = reader.ReadVector4();
            Unknown_A0h = reader.ReadVector4();
            Unknown_B0h = reader.ReadVector4();
            Unknown_C0h = reader.ReadVector4();
            Unknown_D0h = reader.ReadVector4();
            Unknown_E0h = reader.ReadVector4();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            //writer.Write(Unknown_20h);
            //writer.Write(Unknown_30h);
            //writer.Write(Unknown_40h);
            //writer.Write(Unknown_50h);
            //writer.Write(Unknown_60h);
            //writer.Write(Unknown_70h);
            //writer.Write(Unknown_80h);
            //writer.Write(Unknown_90h);
            //writer.Write(Unknown_A0h);
            //writer.Write(Unknown_B0h);
            //writer.Write(Unknown_C0h);
            //writer.Write(Unknown_D0h);
            //writer.Write(Unknown_E0h);
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysGroup : Rsc7BlockBase
    {
        public override ulong BlockLength => 176;
        public float Unknown_00h; // 0x00000000
        public float Unknown_04h; // 0x00000000
        public float Unknown_08h; // 0x00000000
        public float Unknown_0Ch; // 0x00000000
        public float Strength { get; set; }
        public float ForceTransmissionScaleUp { get; set; }
        public float ForceTransmissionScaleDown { get; set; }
        public float JointStiffness { get; set; }
        public float MinSoftAngle1 { get; set; }
        public float MaxSoftAngle1 { get; set; }
        public float MaxSoftAngle2 { get; set; }
        public float MaxSoftAngle3 { get; set; }
        public float RotationSpeed { get; set; }
        public float RotationStrength { get; set; }
        public float RestoringStrength { get; set; }
        public float RestoringMaxTorque { get; set; }
        public float LatchStrength { get; set; }
        public float Mass { get; set; }
        public float Unknown_48h; // 0x00000000
        public byte ChildGroupIndex { get; set; } //index of the first child group of this group, 255 if no children - calc on XML import! (from ParentIndex)
        public byte ParentIndex { get; set; } //index of the parent group.
        public byte ChildIndex { get; set; } //index of first BoundComposite child, AND fragment child - calc on XML import! (from FragPhysTypeChild.GroupIndex)
        public byte ChildCount { get; set; } //number of BoundComposite children, AND fragment children - calc on XML import! (from FragPhysTypeChild.GroupIndex)
        public byte ChildGroupCount { get; set; } //number of groups with this as the direct parent - calc on XML import! (from ParentIndex)
        public byte UnkByte51 { get; set; } = 255; //0xFF  (always)
        public byte GlassWindowIndex { get; set; }//GlassWindows index
        public byte GlassFlags { get; set; }//flags: 1=?, 2=glass, 4=?, ...
        public float MinDamageForce { get; set; }
        public float DamageHealth { get; set; }
        public float UnkFloat5C { get; set; }
        public float UnkFloat60 { get; set; }
        public float UnkFloat64 { get; set; }
        public float UnkFloat68 { get; set; }
        public float UnkFloat6C { get; set; }
        public float UnkFloat70 { get; set; }
        public float UnkFloat74 { get; set; }
        public float UnkFloat78 { get; set; }
        public float Unknown_7Ch; // 0x00000000
        public string Name { get; set; }//40 chars embedded here
        public float UnkFloatA8 { get; set; }
        public float Unknown_ACh; // 0x00000000

        public override void Read(Rsc7DataReader reader)
        {
            Unknown_00h = reader.ReadSingle();
            Unknown_04h = reader.ReadSingle();
            Unknown_08h = reader.ReadSingle();
            Unknown_0Ch = reader.ReadSingle();
            Strength = reader.ReadSingle();
            ForceTransmissionScaleUp = reader.ReadSingle();
            ForceTransmissionScaleDown = reader.ReadSingle();
            JointStiffness = reader.ReadSingle();
            MinSoftAngle1 = reader.ReadSingle();
            MaxSoftAngle1 = reader.ReadSingle();
            MaxSoftAngle2 = reader.ReadSingle();
            MaxSoftAngle3 = reader.ReadSingle();
            RotationSpeed = reader.ReadSingle();
            RotationStrength = reader.ReadSingle();
            RestoringStrength = reader.ReadSingle();
            RestoringMaxTorque = reader.ReadSingle();
            LatchStrength = reader.ReadSingle();
            Mass = reader.ReadSingle();
            Unknown_48h = reader.ReadSingle();
            ChildGroupIndex = reader.ReadByte();
            ParentIndex = reader.ReadByte();
            ChildIndex = reader.ReadByte();
            ChildCount = reader.ReadByte();
            ChildGroupCount = reader.ReadByte();
            UnkByte51 = reader.ReadByte();
            GlassWindowIndex = reader.ReadByte();
            GlassFlags = reader.ReadByte();
            MinDamageForce = reader.ReadSingle();
            DamageHealth = reader.ReadSingle();
            UnkFloat5C = reader.ReadSingle();
            UnkFloat60 = reader.ReadSingle();
            UnkFloat64 = reader.ReadSingle();
            UnkFloat68 = reader.ReadSingle();
            UnkFloat6C = reader.ReadSingle();
            UnkFloat70 = reader.ReadSingle();
            UnkFloat74 = reader.ReadSingle();
            UnkFloat78 = reader.ReadSingle();
            Unknown_7Ch = reader.ReadSingle();
            Name = Encoding.ASCII.GetString(reader.ReadBytes(40)).Trim('\0');
            UnkFloatA8 = reader.ReadSingle();
            Unknown_ACh = reader.ReadSingle();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysChild : Rsc7BlockBase
    {
        public override ulong BlockLength => 256;
        public ulong VFT { get; set; } = 0x0000000140606F10;
        public float PristineMass { get; set; }
        public float DamagedMass { get; set; }
        public ushort GroupIndex { get; set; }
        public ushort BoneTag { get; set; }
        public uint Unknown_14h; // 0x00000000
        public ulong Unknown_18h; // 0x0000000000000000
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000
        public ulong Unknown_30h; // 0x0000000000000000
        public ulong Unknown_38h; // 0x0000000000000000
        public ulong Unknown_40h; // 0x0000000000000000
        public ulong Unknown_48h; // 0x0000000000000000
        public ulong Unknown_50h; // 0x0000000000000000
        public ulong Unknown_58h; // 0x0000000000000000
        public ulong Unknown_60h; // 0x0000000000000000
        public ulong Unknown_68h; // 0x0000000000000000
        public ulong Unknown_70h; // 0x0000000000000000
        public ulong Unknown_78h; // 0x0000000000000000
        public ulong Unknown_80h; // 0x0000000000000000
        public ulong Unknown_88h; // 0x0000000000000000
        public ulong Unknown_90h; // 0x0000000000000000
        public ulong Unknown_98h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7FragDrawable> Drawable1 { get; set; }
        public Rsc7Ptr<Rsc7FragDrawable> Drawable2 { get; set; }
        public Rsc7Ptr<Rsc7FragPhysEvtSet> EvtSet { get; set; }
        public ulong Unknown_B8h; // 0x0000000000000000
        public ulong Unknown_C0h; // 0x0000000000000000
        public ulong Unknown_C8h; // 0x0000000000000000
        public ulong Unknown_D0h; // 0x0000000000000000
        public ulong Unknown_D8h; // 0x0000000000000000
        public ulong Unknown_E0h; // 0x0000000000000000
        public ulong Unknown_E8h; // 0x0000000000000000
        public ulong Unknown_F0h; // 0x0000000000000000
        public ulong Unknown_F8h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            PristineMass = reader.ReadSingle();
            DamagedMass = reader.ReadSingle();
            GroupIndex = reader.ReadUInt16();
            BoneTag = reader.ReadUInt16();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadUInt64();
            Unknown_68h = reader.ReadUInt64();
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();
            Unknown_90h = reader.ReadUInt64();
            Unknown_98h = reader.ReadUInt64();
            Drawable1 = reader.ReadPtr<Rsc7FragDrawable>();
            Drawable2 = reader.ReadPtr<Rsc7FragDrawable>();
            EvtSet = reader.ReadPtr<Rsc7FragPhysEvtSet>();
            Unknown_B8h = reader.ReadUInt64();
            Unknown_C0h = reader.ReadUInt64();
            Unknown_C8h = reader.ReadUInt64();
            Unknown_D0h = reader.ReadUInt64();
            Unknown_D8h = reader.ReadUInt64();
            Unknown_E0h = reader.ReadUInt64();
            Unknown_E8h = reader.ReadUInt64();
            Unknown_F0h = reader.ReadUInt64();
            Unknown_F8h = reader.ReadUInt64();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysEvtSet : Rsc7BlockBase
    {
        public override ulong BlockLength => 48;
        public ulong VFT { get; set; } = 0x00000001406068A8;
        public ulong Unknown_08h; // 0x0000000000000000
        public ulong Unknown_10h; // 0x0000000000000000
        public ulong Unknown_18h; // 0x0000000000000000
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            //writer.Write(VFT);
            //writer.Write(Unknown_08h);
            //writer.Write(Unknown_10h);
            //writer.Write(Unknown_18h);
            //writer.Write(Unknown_20h);
            //writer.Write(Unknown_28h);
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysArchetype : Rsc7BlockBase
    {
        public override ulong BlockLength => 224;
        public ulong VFT { get; set; } = 0x000000014062C988;
        public ulong Unknown_08h; // 0x0000000000000000
        public ulong Unknown_10h = 2; // 0x0000000000000002
        public Rsc7Str Name { get; set; }
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }
        public uint Unknown_28h = 1; // 0x00000001
        public uint Unknown_2Ch = 0xFFFFFFFF; // 0xFFFFFFFF
        public uint Unknown_30h = 0x00010000; // 0x00010000
        public uint Unknown_34h; // 0x00000000
        public ulong Unknown_38h; // 0x0000000000000000
        public float Mass { get; set; } //in pounds, of course
        public float MassInv { get; set; } // 1.0 / Mass
        public float Unknown_48h { get; set; } = 1.0f; // 1.0f
        public float Unknown_4Ch { get; set; } = 150.0f; // 150.0f
        public float Unknown_50h { get; set; } = 6.2831855f; // 6.2831855f = 2*pi
        public float Unknown_54h { get; set; } = 1.0f; // 1.0f
        public ulong Unknown_58h; // 0x0000000000000000
        public Vector4 InertiaTensor { get; set; } //W=0x7fc00001
        public Vector4 InertiaTensorInv { get; set; } // 1.0 / InertiaTensor   W=0x7fc00001
        public Vector4 Unknown_80h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001
        public Vector4 Unknown_90h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001
        public Vector4 Unknown_A0h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001
        public Vector4 Unknown_B0h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001
        public Vector4 Unknown_C0h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001
        public Vector4 Unknown_D0h { get; set; } = Vector4.Zero; // 0.0 0.0 0.0 0x7f800001

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            Name = reader.ReadStr();
            Bounds = reader.ReadPtr(Rsc7Bounds.Create);
            Unknown_28h = reader.ReadUInt32();
            Unknown_2Ch = reader.ReadUInt32();
            Unknown_30h = reader.ReadUInt32();
            Unknown_34h = reader.ReadUInt32();
            Unknown_38h = reader.ReadUInt64();
            Mass = reader.ReadSingle();
            MassInv = reader.ReadSingle();
            Unknown_48h = reader.ReadSingle();
            Unknown_4Ch = reader.ReadSingle();
            Unknown_50h = reader.ReadSingle();
            Unknown_54h = reader.ReadSingle();
            Unknown_58h = reader.ReadUInt64();
            InertiaTensor = reader.ReadVector4();
            InertiaTensorInv = reader.ReadVector4();
            Unknown_80h = reader.ReadVector4();
            Unknown_90h = reader.ReadVector4();
            Unknown_A0h = reader.ReadVector4();
            Unknown_B0h = reader.ReadVector4();
            Unknown_C0h = reader.ReadVector4();
            Unknown_D0h = reader.ReadVector4();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    [TC(typeof(EXP))] public class Rsc7FragPhysTransforms : Rsc7BlockBase
    {
        public override ulong BlockLength => (ulong)(32 + ((Matrices?.Length ?? 0) * 64));
        public ulong VFT { get; set; } = 0x0000000140602810;
        public ulong Unknown_08h; // 0x0000000000000000
        public uint MatricesCount { get; set; }
        public uint Unknown_14h; // 0x00000000
        public ulong Unknown_18h; // 0x0000000000000000
        public Matrix4x4[] Matrices { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_08h = reader.ReadUInt64();
            MatricesCount = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            Unknown_18h = reader.ReadUInt64();
            Matrices = reader.ReadArray<Matrix4x4>(MatricesCount, false);
        }
        public override void Write(Rsc7DataWriter writer)
        {
            MatricesCount = (uint)(Matrices?.Length ?? 0);
            //writer.Write(VFT);
            //writer.Write(Unknown_08h);
            //writer.Write(MatricesCount);
            //writer.Write(Unknown_14h);
            //writer.Write(Unknown_18h);
            //writer.WriteArray(Matrices);
            throw new NotImplementedException();
        }
    }

}
