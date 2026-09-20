using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.GTA5.RSC7
{

    [TC(typeof(EXP))] public class Rsc7DrawableDictionary<T> : Rsc7FileBase, MetaNode where T: Rsc7DrawableBase, new()
    {
        public override ulong BlockLength => 64;
        public ulong Unknown_10h; // 0x0000000000000000
        public ulong Unknown_18h = 1; // 0x0000000000000001
        public Rsc7Arr<JenkHash> Hashes { get; set; }
        public Rsc7PtrArr<T> Drawables { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Drawables = reader.ReadPtrArr<T>();

            if ((Hashes.Items != null) && (Drawables.Items != null))
            {
                var imax = Math.Min(Hashes.Items.Length, Drawables.Items.Length);
                for (int i = 0; i < imax; i++)
                {
                    Drawables.Items[i].NameHash = Hashes.Items[i];
                }
            }

            //if (Unknown_10h != 0)
            //{ }
            //if (Unknown_18h != 1)
            //{ }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Drawables);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<T>("Drawables"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 1);
            writer.WriteNodeArray("Drawables", Drawables.Items);
        }


        public void Build(IEnumerable<T> drawables)
        {
            var list = new List<Tuple<JenkHash, T>>();
            foreach (var d in drawables)
            {
                list.Add(new Tuple<JenkHash, T>(d.NameHash, d));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var drbarr = new T[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                drbarr[i] = item.Item2;
            }

            Hashes = new Rsc7Arr<JenkHash>(hasharr);
            Drawables = new Rsc7PtrArr<T>(drbarr);
        }

    }
    [TC(typeof(EXP))] public class Rsc7DrawablePtfx : Rsc7DrawableBase
    {
        public override ulong BlockLength => 176;
        public ulong UnkPointer { get; set; }

        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);
            UnkPointer = reader.ReadUInt64();
            if (UnkPointer != 0)
            { }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(UnkPointer);
        }
    }
    [TC(typeof(EXP))] public class Rsc7Drawable : Rsc7DrawableBase
    {
        public override ulong BlockLength => 208;
        public Rsc7Str NameRef { get; set; }
        public Rsc7Lst<Rsc7LightAttributes> LightAttributes { get; set; }
        public ulong UnkPointer { get; set; } 
        public Rsc7Ptr<Rsc7Bounds> Bounds { get; set; }


        public override void Read(Rsc7DataReader reader)
        {
            base.Read(reader);

            NameRef = reader.ReadStr();
            LightAttributes = reader.ReadLst<Rsc7LightAttributes>();
            UnkPointer = reader.ReadUInt64();
            Bounds = reader.ReadPtr(Rsc7Bounds.Create);

            Name = NameRef.Value;

            Collider = Bounds.Item;
            if (Bounds.Item != null)
            {
                Bounds.Item.Owner = this;
            }



            if (UnkPointer != 0)
            { }

            Lights = LightAttributes.Items;
            if ((LightAttributes.Items != null) && (SkeletonRef.Item != null))
            {
                foreach (var light in LightAttributes.Items)
                {
                    light.AttachToSkeleton(SkeletonRef.Item);
                    light.Piece = this;
                }
            }
            if (Lights != null)
            {
                UpdateBounds();
            }
        }
        public override void Write(Rsc7DataWriter writer)
        {
            base.Write(writer);
            writer.WriteStr(NameRef);
            writer.WriteLst(LightAttributes);
            writer.WriteUInt64(UnkPointer);
            writer.WritePtr(Bounds);
        }
        public override void Read(MetaNodeReader reader)
        {
            NameRef = new Rsc7Str(reader.ReadString("Name"));
            Name = NameRef.Value;
            base.Read(reader);
            LightAttributes = new(reader.ReadNodeArray<Rsc7LightAttributes>("Lights"));
            Bounds = new(reader.ReadNode("Bounds", Rsc7Bounds.Create));
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 0);
            if (Name != null) writer.WriteString("Name", Name);
            base.Write(writer);
            writer.WriteNodeArray("Lights", LightAttributes.Items);
            writer.WriteNode("Bounds", Bounds.Item);
        }

        public override string ToString()
        {
            return NameRef.Value;
        }
    }
    [TC(typeof(EXP))] public class Rsc7DrawableBase : Piece, Rsc7Block
    {
        public virtual ulong BlockLength => 168;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; }
        public Rsc7Ptr<Rsc7BlockMap> BlockMap { get; set; }
        public Rsc7Ptr<Rsc7ShaderGroup> ShaderGroup { get; set; }
        public Rsc7Ptr<Rsc7Skeleton> SkeletonRef { get; set; }
        public Vector3 BoundingSphereCenter { get; set; }
        public float BoundingSphereRadius { get; set; }
        public Vector3 BoundingBoxMin { get; set; }
        public uint Unknown_3Ch { get; set; } = 0x7f800001;
        public Vector3 BoundingBoxMax { get; set; }
        public uint Unknown_4Ch { get; set; } = 0x7f800001;
        public Rsc7Ptr<Rsc7DrawableLod> LodHigh { get; set; }
        public Rsc7Ptr<Rsc7DrawableLod> LodMed { get; set; }
        public Rsc7Ptr<Rsc7DrawableLod> LodLow { get; set; }
        public Rsc7Ptr<Rsc7DrawableLod> LodVlow { get; set; }
        public float LodDistHigh { get; set; }
        public float LodDistMed { get; set; }
        public float LodDistLow { get; set; }
        public float LodDistVlow { get; set; }
        public uint RenderMaskFlagsHigh { get; set; }
        public uint RenderMaskFlagsMed { get; set; }
        public uint RenderMaskFlagsLow { get; set; }
        public uint RenderMaskFlagsVlow { get; set; }
        public Rsc7Ptr<Rsc7Joints> Joints { get; set; }
        public ushort Unknown_98h { get; set; } // 0x0000
        public ushort Unknown_9Ah { get; set; }
        public uint Unknown_9Ch { get; set; } // 0x00000000
        public Rsc7Ptr<Rsc7DrawableLod> LodDefault { get; set; }

        public byte FlagsHigh
        {
            get { return (byte)(RenderMaskFlagsHigh & 0xFF); }
            set { RenderMaskFlagsHigh = (RenderMaskFlagsHigh & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsMed
        {
            get { return (byte)(RenderMaskFlagsMed & 0xFF); }
            set { RenderMaskFlagsMed = (RenderMaskFlagsMed & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsLow
        {
            get { return (byte)(RenderMaskFlagsLow & 0xFF); }
            set { RenderMaskFlagsLow = (RenderMaskFlagsLow & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsVlow
        {
            get { return (byte)(RenderMaskFlagsVlow & 0xFF); }
            set { RenderMaskFlagsVlow = (RenderMaskFlagsVlow & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte RenderMaskHigh
        {
            get { return (byte)((RenderMaskFlagsHigh >> 8) & 0xFF); }
            set { RenderMaskFlagsHigh = (RenderMaskFlagsHigh & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte RenderMaskMed
        {
            get { return (byte)((RenderMaskFlagsMed >> 8) & 0xFF); }
            set { RenderMaskFlagsMed = (RenderMaskFlagsMed & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte RenderMaskLow
        {
            get { return (byte)((RenderMaskFlagsLow >> 8) & 0xFF); }
            set { RenderMaskFlagsLow = (RenderMaskFlagsLow & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte RenderMaskVlow
        {
            get { return (byte)((RenderMaskFlagsVlow >> 8) & 0xFF); }
            set { RenderMaskFlagsVlow = (RenderMaskFlagsVlow & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }


        public JenkHash NameHash { get; set; }


        public object Owner { get; set; }


        public virtual void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc7BlockMap>();
            ShaderGroup = reader.ReadPtr<Rsc7ShaderGroup>();
            SkeletonRef = reader.ReadPtr<Rsc7Skeleton>();
            BoundingSphereCenter = reader.ReadVector3();
            BoundingSphereRadius = reader.ReadSingle();
            BoundingBoxMin = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            BoundingBoxMax = reader.ReadVector3();
            Unknown_4Ch = reader.ReadUInt32();
            LodHigh = reader.ReadPtr<Rsc7DrawableLod>();
            LodMed = reader.ReadPtr<Rsc7DrawableLod>();
            LodLow = reader.ReadPtr<Rsc7DrawableLod>();
            LodVlow = reader.ReadPtr<Rsc7DrawableLod>();
            LodDistHigh = reader.ReadSingle();
            LodDistMed = reader.ReadSingle();
            LodDistLow = reader.ReadSingle();
            LodDistVlow = reader.ReadSingle();
            RenderMaskFlagsHigh = reader.ReadUInt32();
            RenderMaskFlagsMed = reader.ReadUInt32();
            RenderMaskFlagsLow = reader.ReadUInt32();
            RenderMaskFlagsVlow = reader.ReadUInt32();
            Joints = reader.ReadPtr<Rsc7Joints>();
            Unknown_98h = reader.ReadUInt16();
            Unknown_9Ah = reader.ReadUInt16();
            Unknown_9Ch = reader.ReadUInt32();
            LodDefault = reader.ReadPtr<Rsc7DrawableLod>();

            Lods = new[] { LodHigh.Item, LodMed.Item, LodLow.Item, LodVlow.Item };
            if (LodHigh.Item != null) LodHigh.Item.LodDist = LodDistHigh;
            if (LodMed.Item != null) LodMed.Item.LodDist = LodDistMed;
            if (LodLow.Item != null) LodLow.Item.LodDist = LodDistLow;
            if (LodVlow.Item != null) LodVlow.Item.LodDist = LodDistVlow;


            UpdateAllModels();
            SetSkeleton(SkeletonRef.Item);
            AssignGeometryShaders(ShaderGroup.Item);
            CreateTexturePack(reader.FileEntry);

            //BoundingBox = new BoundingBox(BoundingBoxMin, BoundingBoxMax);
            //BoundingSphere = new BoundingSphere(BoundingSphereCenter, BoundingSphereRadius);

            UpdateBounds();

            BoundingSphere = new BoundingSphere(BoundingBox.Center, BoundingSphereRadius);


            #region RESEARCH

            //long pad(long o) => ((16 - (o % 16)) % 16);
            //long listlength(DrawableModel[] list)
            //{
            //    long l = 16;
            //    l += (list.Length) * 8;
            //    foreach (var m in list) l += pad(l) + m.BlockLength;
            //    return l;
            //}
            //var ptr = (long)DrawableModelsPointer;
            //if (DrawableModels?.High != null)
            //{
            //    if (ptr != (long)DrawableModelsHighPointer)
            //    { }//no hit
            //    ptr += listlength(DrawableModels?.High);
            //}
            //if (DrawableModels?.Med != null)
            //{
            //    ptr += pad(ptr);
            //    if (ptr != (long)DrawableModelsMediumPointer)
            //    { }//no hit
            //    ptr += listlength(DrawableModels?.Med);
            //}
            //if (DrawableModels?.Low != null)
            //{
            //    ptr += pad(ptr);
            //    if (ptr != (long)DrawableModelsLowPointer)
            //    { }//no hit
            //    ptr += listlength(DrawableModels?.Low);
            //}
            //if (DrawableModels?.VLow != null)
            //{
            //    ptr += pad(ptr);
            //    if (ptr != (long)DrawableModelsVeryLowPointer)
            //    { }//no hit
            //    ptr += listlength(DrawableModels?.VLow);
            //}


            //switch (Unknown_3Ch)
            //{
            //    case 0x7f800001:
            //    case 0: //only in yft's!
            //        break;
            //    default:
            //        break;
            //}
            //switch (Unknown_4Ch)
            //{
            //    case 0x7f800001:
            //    case 0: //only in yft's!
            //        break;
            //    default:
            //        break;
            //}
            //if ((DrawableModelsHigh?.data_items != null) != (Unknown_80h != 0))
            //{ }//no hit
            //if ((DrawableModelsMedium?.data_items != null) != (Unknown_84h != 0))
            //{ }//no hit
            //if ((DrawableModelsLow?.data_items != null) != (Unknown_88h != 0))
            //{ }//no hit
            //if ((DrawableModelsVeryLow?.data_items != null) != (Unknown_8Ch != 0))
            //{ }//no hit
            //if ((Unknown_80h & 0xFFFF0000) > 0)
            //{ }//no hit
            //if ((Unknown_84h & 0xFFFF0000) > 0)
            //{ }//no hit
            //if ((Unknown_88h & 0xFFFF0000) > 0)
            //{ }//no hit
            //if ((Unknown_8Ch & 0xFFFF0000) > 0)
            //{ }//no hit
            //BuildRenderMasks();

            //switch (FlagsHigh)
            //{
            //    case 2:
            //    case 1:
            //    case 13:
            //    case 4:
            //    case 12:
            //    case 5:
            //    case 3:
            //    case 8:
            //    case 9:
            //    case 15:
            //    case 130:
            //    case 11:
            //    case 10:
            //    case 7:
            //    case 131:
            //    case 129:
            //    case 75:
            //    case 69:
            //    case 6:
            //    case 64:
            //    case 14:
            //    case 77:
            //    case 73:
            //    case 76:
            //    case 71:
            //    case 79:
            //    case 65:
            //    case 0://some yft's have null HD models
            //    case 19:
            //    case 51:
            //        break;
            //    default:
            //        break;
            //}
            //switch (FlagsMed)
            //{
            //    case 0:
            //    case 1:
            //    case 9:
            //    case 8:
            //    case 13:
            //    case 3:
            //    case 2:
            //    case 5:
            //    case 11:
            //    case 15:
            //    case 10:
            //    case 12:
            //    case 4:
            //    case 7:
            //    case 51:
            //        break;
            //    default:
            //        break;
            //}
            //switch (FlagsLow)
            //{
            //    case 0:
            //    case 9:
            //    case 1:
            //    case 8:
            //    case 5:
            //    case 3:
            //    case 13:
            //    case 2:
            //    case 11:
            //    case 15:
            //    case 4:
            //    case 7:
            //    case 51:
            //        break;
            //    default:
            //        break;
            //}
            //switch (FlagsVlow)
            //{
            //    case 0:
            //    case 1:
            //    case 9:
            //    case 3:
            //    case 7:
            //    case 5:
            //    case 49:
            //    case 51:
            //    case 11:
            //        break;
            //    default:
            //        break;
            //}
            //switch (Unknown_98h)
            //{
            //    case 0:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (Unknown_9Ah)//wtf isthis? flags?
            //{
            //    case 18:
            //    case 33:
            //    case 34:
            //    case 46:
            //    case 58:
            //    case 209:
            //    case 71:
            //    case 172:
            //    case 64:
            //    case 122:
            //    case 96:
            //    case 248:
            //    case 147:
            //    case 51:
            //    case 159:
            //    case 134:
            //    case 108:
            //    case 83:
            //    case 336:
            //    case 450:
            //    case 197:
            //    case 374:
            //    case 184:
            //    case 310:
            //    case 36:
            //    case 386:
            //    case 285:
            //    case 260:
            //    case 77:
            //    case 361:
            //    case 235:
            //    case 91:
            //    case 223:
            //    case 1207:
            //    case 2090:
            //    case 45:
            //    case 52:
            //    case 526:
            //    case 3081:
            //    case 294:
            //    case 236:
            //    case 156:
            //        break;
            //    default://still lots more..
            //        break;
            //}
            #endregion
        }
        public virtual void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
            writer.WritePtr(ShaderGroup);
            writer.WritePtr(SkeletonRef);
            writer.WriteVector3(BoundingSphereCenter);
            writer.WriteSingle(BoundingSphereRadius);
            writer.WriteVector3(BoundingBoxMin);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector3(BoundingBoxMax);
            writer.WriteUInt32(Unknown_4Ch);
            writer.WritePtr(LodHigh);//TODO: reinstate DrawableModelsBlock?
            writer.WritePtr(LodMed);
            writer.WritePtr(LodLow);
            writer.WritePtr(LodVlow);
            writer.WriteSingle(LodDistHigh);
            writer.WriteSingle(LodDistMed);
            writer.WriteSingle(LodDistLow);
            writer.WriteSingle(LodDistVlow);
            writer.WriteUInt32(RenderMaskFlagsHigh);
            writer.WriteUInt32(RenderMaskFlagsMed);
            writer.WriteUInt32(RenderMaskFlagsLow);
            writer.WriteUInt32(RenderMaskFlagsVlow);
            writer.WritePtr(Joints);
            writer.WriteUInt16(Unknown_98h);
            writer.WriteUInt16(Unknown_9Ah);
            writer.WriteUInt32(Unknown_9Ch);
            writer.WritePtr(LodDefault);
        }

        public override void Read(MetaNodeReader reader)
        {
            NameHash = new JenkHash(reader.ReadString("Hash"));
            BoundingSphereCenter = reader.ReadVector3("BoundingSphereCenter");
            BoundingSphereRadius = reader.ReadSingle("BoundingSphereRadius");
            BoundingBoxMin = reader.ReadVector3("BoundingBoxMin");
            BoundingBoxMax = reader.ReadVector3("BoundingBoxMax");
            LodDistHigh = reader.ReadSingle("LodDistHigh");
            LodDistMed = reader.ReadSingle("LodDistMed");
            LodDistLow = reader.ReadSingle("LodDistLow");
            LodDistVlow = reader.ReadSingle("LodDistVlow");
            FlagsHigh = reader.ReadByte("FlagsHigh");
            FlagsMed = reader.ReadByte("FlagsMed");
            FlagsLow = reader.ReadByte("FlagsLow");
            FlagsVlow = reader.ReadByte("FlagsVlow");
            ShaderGroup = new(reader.ReadNode<Rsc7ShaderGroup>("ShaderGroup"));
            SkeletonRef = new(reader.ReadNode<Rsc7Skeleton>("Skeleton"));
            Joints = new(reader.ReadNode<Rsc7Joints>("Joints"));
            LodHigh = new(new(reader.ReadNodeArray<Rsc7DrawableModel>("DrawableModelsHigh")));
            LodMed = new(new(reader.ReadNodeArray<Rsc7DrawableModel>("DrawableModelsMedium")));
            LodLow = new(new(reader.ReadNodeArray<Rsc7DrawableModel>("DrawableModelsLow")));
            LodVlow = new(new(reader.ReadNodeArray<Rsc7DrawableModel>("DrawableModelsVeryLow")));
            BuildMasks();
        }
        public override void Write(MetaNodeWriter writer)
        {
            if (NameHash != 0) writer.WriteString("Hash", NameHash.ToString());
            if (BoundingSphereCenter != default) writer.WriteVector3("BoundingSphereCenter", BoundingSphereCenter);
            if (BoundingSphereRadius != default) writer.WriteSingle("BoundingSphereRadius", BoundingSphereRadius);
            if (BoundingBoxMin != default) writer.WriteVector3("BoundingBoxMin", BoundingBoxMin);
            if (BoundingBoxMax != default) writer.WriteVector3("BoundingBoxMax", BoundingBoxMax);
            if (LodDistHigh != 0) writer.WriteSingle("LodDistHigh", LodDistHigh);
            if (LodDistMed != 0) writer.WriteSingle("LodDistMed", LodDistMed);
            if (LodDistLow != 0) writer.WriteSingle("LodDistLow", LodDistLow);
            if (LodDistVlow != 0) writer.WriteSingle("LodDistVlow", LodDistVlow);
            if (FlagsHigh != 0) writer.WriteByte("FlagsHigh", FlagsHigh);
            if (FlagsMed != 0) writer.WriteByte("FlagsMed", FlagsMed);
            if (FlagsLow != 0) writer.WriteByte("FlagsLow", FlagsLow);
            if (FlagsVlow != 0) writer.WriteByte("FlagsVlow", FlagsVlow);
            writer.WriteNode("ShaderGroup", ShaderGroup.Item);
            writer.WriteNode("Skeleton", SkeletonRef.Item);
            writer.WriteNode("Joints", Joints.Item);
            writer.WriteNodeArray("DrawableModelsHigh", LodHigh.Item?.ModelsData.Items);
            writer.WriteNodeArray("DrawableModelsMedium", LodMed.Item?.ModelsData.Items);
            writer.WriteNodeArray("DrawableModelsLow", LodLow.Item?.ModelsData.Items);
            writer.WriteNodeArray("DrawableModelsVeryLow", LodVlow.Item?.ModelsData.Items);
        }

        public void AssignGeometryShaders(Rsc7ShaderGroup shaderGrp)
        {
            if (AllModels == null) return;
            //TODO: assign embedded textures and parameters etc....




            //if (shaderGrp != null)
            //{
            //    ShaderGroup = shaderGrp;
            //}

            //map the shaders to the geometries
            var shaders = shaderGrp?.Shaders.Items;
            if (shaders != null)
            {
                foreach (Rsc7DrawableModel model in AllModels)
                {
                    var geoms = model?.Geometries.Items;
                    if (geoms == null) continue;

                    int geomcount = geoms.Length;
                    for (int i = 0; i < geomcount; i++)
                    {
                        var geom = geoms[i];
                        var sid = geom.ShaderID;
                        var shader = (sid < shaders.Length) ? shaders[sid] : null;
                        geom.SetShaderRef(shader);
                    }
                }
            }
            else
            {
            }

        }

        public void SetSkeleton(Rsc7Skeleton skel)
        {
            Skeleton = skel;

            if (AllModels == null) return;

            var bones = skel?.Bones;
            if (bones == null) return;

            var origbones = (skel != SkeletonRef.Item) ? SkeletonRef.Item?.BonesRef.Item?.Items : null;

            foreach (Rsc7DrawableModel model in AllModels)
            {
                if (model == null) continue;
                if (model.Meshes == null) continue;

                var boneidx = model.BoneIndex;
                if ((model.HasSkin == 0) && (boneidx < bones.Length))
                {
                    foreach (var mesh in model.Meshes)
                    {
                        mesh.BoneIndex = boneidx;
                    }
                }
                if (model.HasSkin == 1)
                {
                    foreach (var mesh in model.Meshes)
                    {
                        var geom = mesh as Rsc7DrawableGeometry;
                        if (geom == null) continue;
                        var boneids = geom.BoneIds.Items;
                        if (boneids != null)
                        {
                            var boneinds = new int[boneids.Length];
                            for (int i = 0; i < boneinds.Length; i++)
                            {
                                if (origbones != null)//make sure to preseve original bone ordering!
                                {
                                    var origbone = origbones[boneids[i]];
                                    if ((origbone != null) && skel.BonesMap.TryGetValue(origbone.Tag, out var newbone))
                                    {
                                        boneinds[i] = newbone.Index;
                                    }
                                    else
                                    {
                                        boneinds[i] = boneids[i];
                                    }
                                }
                                else
                                {
                                    boneinds[i] = boneids[i];
                                }
                            }
                            geom.Rig = new SkeletonRig(skel, true, boneinds);
                        }
                        else
                        {
                            geom.Rig = new SkeletonRig(skel, true);
                        }
                        geom.RigMode = MeshRigMode.MeshRig;
                        geom.IsSkin = true;
                    }
                }
            }

        }

        private void CreateTexturePack(GameArchiveFileInfo e)
        {
            var txd = ShaderGroup.Item?.TextureDictionary.Item;
            if (txd == null) return;

            var txp = new TexturePack(e) { Textures = new Dictionary<string, Texture>() };
            var texs = txd.Textures.Items;
            if (texs != null)
            {
                for (int i = 0; i < texs.Length; i++)
                {
                    var tex = texs[i];
                    if (tex == null) continue;
                    txp.Textures[tex.Name] = tex;
                    tex.Pack = txp;
                }
            }
            TexturePack = txp;
        }


        public void BuildMasks()
        {
            var hmask = BuildMask(LodHigh.Item?.ModelsData.Items);
            var mmask = BuildMask(LodMed.Item?.ModelsData.Items);
            var lmask = BuildMask(LodLow.Item?.ModelsData.Items);
            var vmask = BuildMask(LodVlow.Item?.ModelsData.Items);

            ////just testing
            //if (hmask != RenderMaskHigh)
            //{ }//no hit
            //if (mmask != RenderMaskMed)
            //{ }//no hit
            //if (lmask != RenderMaskLow)
            //{ }//no hit
            //if (vmask != RenderMaskVlow)
            //{ }//no hit

            RenderMaskHigh = hmask;
            RenderMaskMed = mmask;
            RenderMaskLow = lmask;
            RenderMaskVlow = vmask;

        }
        private byte BuildMask(Rsc7DrawableModel[] models)
        {
            byte mask = 0;
            if (models != null)
            {
                foreach (var model in models)
                {
                    mask = (byte)(mask | model.RenderMask);
                }
            }
            return mask;
        }


    }
    [TC(typeof(EXP))] public class Rsc7DrawableLod : PieceLod, Rsc7Block
    {
        public ulong BlockLength => 16;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public Rsc7PtrArr<Rsc7DrawableModel> ModelsData { get; set; }

        public Rsc7DrawableLod() { }
        public Rsc7DrawableLod(Rsc7DrawableModel[] models)
        {
            ModelsData = new(models);
            Models = ModelsData.Items;
        }

        public void Read(Rsc7DataReader reader)
        {
            ModelsData = reader.ReadPtrArr<Rsc7DrawableModel>();
            Models = ModelsData.Items;
        }
        public void Write(Rsc7DataWriter writer)
        {
            writer.WritePtrArr(ModelsData);
        }
    }
    [TC(typeof(EXP))] public class Rsc7DrawableModel : Model, Rsc7Block
    {
        public ulong BlockLength
        {
            get 
            {
                //this crazyness exists to force a particular block layout when saving, same as vanilla files
                var off = (ulong)48;
                var geocount = Geometries.Count;
                var geoms = Geometries.Items;
                off += (geocount * 2u); //ShaderMapping
                if (geocount == 1) off += 6;
                else off += ((16 - (off % 16)) % 16);
                off += (geocount * 8u); //Geometries pointers
                off += ((16 - (off % 16)) % 16);
                off += (geocount + ((geocount > 1) ? 1u : 0)) * 32; //BoundsData
                for (int i = 0; i < geocount; i++)
                {
                    var geom = (geoms != null) ? geoms[i] : null;
                    if (geom != null)
                    {
                        off += ((16 - (off % 16)) % 16);
                        off += geom.BlockLength; //Geometries
                    }
                }
                return off;
            }
        }
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; } = 0x140610A98;
        public Rsc7PtrArr<Rsc7DrawableGeometry> Geometries { get; set; }
        public Rsc7RawArr<BoundingBox4> BoundsData { get; set; }
        public Rsc7RawArr<ushort> ShaderMapping { get; set; }
        public uint SkeletonBinding { get; set; }//4th byte is bone index, 2nd byte for skin meshes
        public ushort RenderMaskFlags { get; set; } //First byte is called "Mask" in GIMS EVO
        public ushort GeometriesCount3 { get; set; } //always equal to Geometries.Count, is it ShaderMappingCount?
        

        public byte BoneIndex
        {
            get  { return (byte)((SkeletonBinding >> 24) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0x00FFFFFF) + ((value & 0xFFu) << 24); }
        }
        public byte SkeletonBindUnk2 //always 0
        {
            get { return (byte)((SkeletonBinding >> 16) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0xFF00FFFF) + ((value & 0xFFu) << 16); }
        }
        public byte HasSkin //only 0 or 1
        {
            get { return (byte)((SkeletonBinding >> 8) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte SkeletonBindUnk1 //only 0 or 43 (in rare cases, see below)
        {
            get { return (byte)((SkeletonBinding >> 0) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0xFFFFFF00) + ((value & 0xFFu) << 0); }
        }
        public byte RenderMask
        {
            get { return (byte)((RenderMaskFlags >> 0) & 0xFF); }
            set { RenderMaskFlags = (ushort)((RenderMaskFlags & 0xFF00u) + ((value & 0xFFu) << 0)); }
        }
        public byte Flags
        {
            get { return (byte)((RenderMaskFlags >> 8) & 0xFF); }
            set { RenderMaskFlags = (ushort)((RenderMaskFlags & 0xFFu) + ((value & 0xFFu) << 8)); }
        }


        public void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Geometries = reader.ReadPtrArr<Rsc7DrawableGeometry>();
            BoundsData = reader.ReadRawArrPtr<BoundingBox4>();
            ShaderMapping = reader.ReadRawArrPtr<ushort>();
            SkeletonBinding = reader.ReadUInt32();
            RenderMaskFlags = reader.ReadUInt16();
            GeometriesCount3 = reader.ReadUInt16();

            var geocount = Geometries.Count;
            ShaderMapping = reader.ReadRawArrItems(ShaderMapping, geocount);
            BoundsData = reader.ReadRawArrItems(BoundsData, (geocount > 1 ? geocount + 1u : geocount));

            var geoms = Geometries.Items;
            if (geoms != null)
            {
                var shaderMapping = ShaderMapping.Items;
                var boundsData = BoundsData.Items;
                for (int i = 0; i < geoms.Length; i++)
                {
                    var geom = geoms[i];
                    if (geom != null)
                    {
                        geom.ShaderID = ((shaderMapping != null) && (i < shaderMapping.Length)) ? shaderMapping[i] : (ushort)0;
                        geom.AABB = (boundsData != null) ? ((boundsData.Length > 1) && ((i + 1) < boundsData.Length)) ? boundsData[i + 1] : boundsData[0] : new BoundingBox4();
                        
                        geom.BoundingBox = new BoundingBox(geom.AABB.Min.XYZ(), geom.AABB.Max.XYZ());
                        geom.BoundingSphere = new BoundingSphere(geom.BoundingBox.Center, geom.BoundingBox.Size.Length() * 0.5f);
                    }
                }
            }


            Meshes = Geometries.Items;

            RenderInMainView = ((RenderMaskFlags & 0x1) > 0);
            RenderInShadowView = ((RenderMaskFlags & 0x2) > 0);
            RenderInEnvmapView = ((RenderMaskFlags & 0x4) > 0);


            #region RESEARCH

            //var pos = (ulong)reader.Position;
            //var off = (ulong)0;
            //if (ShaderMappingPointer != (pos + off))
            //{ }//no hit
            //off += (ulong)(GeometriesCount1 * 2); //ShaderMapping
            //if (GeometriesCount1 == 1) off += 6;
            //else off += ((16 - (off % 16)) % 16);
            //if (GeometriesPointer != (pos + off))
            //{ }//no hit
            //off += (ulong)(GeometriesCount1 * 8); //Geometries pointers
            //off += ((16 - (off % 16)) % 16);
            //if (BoundsPointer != (pos + off))
            //{ }//no hit
            //off += (ulong)((GeometriesCount1 + ((GeometriesCount1 > 1) ? 1 : 0)) * 32); //BoundsData
            //if ((GeometryPointers != null) && (Geometries != null))
            //{
            //    for (int i = 0; i < GeometriesCount1; i++)
            //    {
            //        var geomptr = GeometryPointers[i];
            //        var geom = Geometries[i];
            //        if (geom != null)
            //        {
            //            off += ((16 - (off % 16)) % 16);
            //            if (geomptr != (pos + off))
            //            { }//no hit
            //            off += (ulong)geom.BlockLength;
            //        }
            //        else
            //        { }//no hit
            //    }
            //}
            //else
            //{ }//no hit

            //if (SkeletonBindUnk2 != 0)
            //{ }//no hit
            //switch (SkeletonBindUnk1)
            //{
            //    case 0:
            //        break;
            //    case 43://des_plog_light_root.ydr, des_heli_scrapyard_skin002.ydr, v_74_it1_ceiling_smoke_02_skin.ydr, buzzard2.yft, vader.yft, zombiea.yft
            //        break;
            //    default:
            //        break;//no hit
            //}
            //switch (HasSkin)
            //{
            //    case 0:
            //    case 1:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unknown_4h != 1)
            //{ }//no hit
            //if (Unknown_14h != 0)
            //{ }//no hit
            #endregion
        }
        public void Write(Rsc7DataWriter writer)
        {
            var geocount = Geometries.Count;
            GeometriesCount3 = geocount;//is this correct?
            
            long pad(long o) => ((16 - (o % 16)) % 16);
            var off = 48L;
            var shaderMappingPointer = (ulong)off;
            off += (geocount * 2); //ShaderMapping
            if (geocount == 1) off += 6;
            else off += pad(off);
            var geometriesPointer = (ulong)off;
            off += (geocount * 8); //Geometries pointers
            off += pad(off);
            var boundsPointer = (ulong)off;
            var boundsCount = (BoundsData.Items?.Length ?? 0);
            off += boundsCount * 32; //BoundsData
            var geometryPointers = new ulong[geocount];
            for (int i = 0; i < geocount; i++)
            {
                var geom = (Geometries.Items != null) ? Geometries.Items[i] : null;
                if (geom != null)
                {
                    off += pad(off);
                    geometryPointers[i] = (ulong)off;
                    off += (long)geom.BlockLength; //Geometries
                }
            }



            writer.WriteUInt64(VFT);
            writer.WritePtrEmbed(Geometries.Items, this, geometriesPointer);
            writer.WriteUInt16(Geometries.Count);
            writer.WriteUInt16(Geometries.Count);
            writer.WriteUInt32(0);//14h
            writer.WritePtrEmbed(BoundsData.Items, this, boundsPointer);
            writer.WritePtrEmbed(ShaderMapping.Items, this, shaderMappingPointer);
            writer.WriteUInt32(SkeletonBinding);
            writer.WriteUInt16(RenderMaskFlags);
            writer.WriteUInt16(GeometriesCount3);


            for (int i = 0; i < geocount; i++)
            {
                writer.WriteUInt16(ShaderMapping[i]);
            }
            if (geocount == 1)
            {
                writer.WriteBytes(new byte[6]);
            }
            else
            {
                writer.WritePadding(16);
            }
            for (int i = 0; i < geocount; i++)
            {
                var geom = (Geometries.Items != null) ? Geometries.Items[i] : null;
                writer.WritePtrEmbed(geom, this, geometryPointers[i]);
                writer.AddBlockRef(geom, this, geometryPointers[i]);
            }
            writer.WritePadding(16);
            for (int i = 0; i < boundsCount; i++)
            {
                writer.WriteStruct(BoundsData[i]);
            }
            for (int i = 0; i < geocount; i++)
            {
                var geom = (Geometries.Items != null) ? Geometries.Items[i] : null;
                if (geom != null)
                {
                    writer.WritePadding(16);
                    geom.Write(writer);
                }
            }

        }

        public override void Read(MetaNodeReader reader)
        {
            RenderMask = reader.ReadByte("RenderMask", 0xFF);
            Flags = reader.ReadByte("Flags");
            HasSkin = reader.ReadByte("HasSkin");
            BoneIndex = reader.ReadByte("BoneIndex");
            SkeletonBindUnk1 = reader.ReadByte("Unknown1");
            Geometries = new(reader.ReadNodeArray<Rsc7DrawableGeometry>("Geometries"));

            var geoms = Geometries.Items;
            var gcnt = geoms?.Length ?? 0;
            var smaps = (gcnt > 0) ? new ushort[gcnt] : null;
            var boundsCount = (uint)(gcnt > 1 ? gcnt + 1 : gcnt);
            var bndoff = (gcnt > 1) ? 1 : 0;
            var gbnds = new BoundingBox4[boundsCount];
            var min = new Vector4(float.MaxValue);
            var max = new Vector4(float.MinValue);
            for (int i = 0; i < gcnt; i++)
            {
                var geom = geoms[i];
                smaps[i] = geom.ShaderID;
                gbnds[i + bndoff] = geom.AABB;
                min = Vector4.Min(min, geom.AABB.Min);
                max = Vector4.Max(max, geom.AABB.Max);
            }
            if (gbnds.Length > 1)
            {
                gbnds[0] = new BoundingBox4 { Min = min, Max = max };
            }
            BoundsData = new(gbnds);
            ShaderMapping = new(smaps);
            GeometriesCount3 = (ushort)gcnt;
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteByte("RenderMask", RenderMask);
            writer.WriteByte("Flags", Flags);
            writer.WriteByte("HasSkin", HasSkin);
            writer.WriteByte("BoneIndex", BoneIndex);
            writer.WriteByte("Unknown1", SkeletonBindUnk1);
            writer.WriteNodeArray("Geometries", Geometries.Items);
        }

        public long MemoryUsage
        {
            get
            {
                long val = 0;
                var geoms = Geometries.Items;
                if (geoms != null)
                {
                    foreach(var geom in geoms)
                    {
                        if (geom == null) continue;
                        if (geom.VertexData != null)
                        {
                            val += geom.VertexData.Length;
                        }
                        var ibi = geom.IndexBuffer.Item;
                        if (ibi != null)
                        {
                            val += ibi.IndicesCount * 4;
                        }
                        var vbi = geom.VertexBuffer.Item;
                        if (vbi != null)
                        {
                            if ((vbi.Data1.Items != null) && (vbi.Data1.Items != geom.VertexData))
                            {
                                val += vbi.Data1.Items.Length;
                            }
                            if ((vbi.Data2.Items != null) && (vbi.Data2.Items != geom.VertexData))
                            {
                                val += vbi.Data2.Items.Length;
                            }
                        }
                    }
                }
                if (BoundsData.Items != null)
                {
                    val += BoundsData.Items.Length * 32;
                }
                return val;
            }
        }


        public override string ToString()
        {
            var geocount = Geometries.Items?.Length ?? 0;
            return "(" + geocount.ToString() + " geometr" + (geocount != 1 ? "ies)" : "y)");
        }

    }
    [TC(typeof(EXP))] public class Rsc7DrawableGeometry : Mesh, Rsc7Block
    {
        public ulong BlockLength
        {
            get 
            {
                ulong l = 152;
                var boneIds = BoneIds.Items;
                if (boneIds != null)
                {
                    if (boneIds.Length > 4) l += 8;
                    l += (uint)(boneIds.Length) * 2;
                }
                return l;
            }
        }
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; } = 0x140618798;
        public ulong Unknown_8h; // 0x0000000000000000
        public ulong Unknown_10h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7VertexBuffer> VertexBuffer { get; set; }
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000
        public ulong Unknown_30h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7IndexBuffer> IndexBuffer { get; set; }
        public ulong Unknown_40h; // 0x0000000000000000
        public ulong Unknown_48h; // 0x0000000000000000
        public ulong Unknown_50h; // 0x0000000000000000
        public uint IndicesCount { get; set; }
        public uint TrianglesCount { get; set; }
        //public ushort VertexCount { get; set; } //inherited from Mesh
        public ushort Unknown_62h = 3; // 0x0003 // indices per primitive (triangle)
        public uint Unknown_64h; // 0x00000000
        public Rsc7RawArr<ushort> BoneIds { get; set; }//data is embedded at the end of this struct
        //public ushort VertexStride { get; set; } //inherited from Mesh
        public ushort BoneIdsCount { get; set; }
        public uint Unknown_74h; // 0x00000000
        public Rsc7RawArr<byte> VertexDataRef { get; set; }
        public ulong Unknown_80h; // 0x0000000000000000
        public ulong Unknown_88h; // 0x0000000000000000
        public ulong Unknown_90h; // 0x0000000000000000
        
        public Rsc7ShaderFX ShaderRef { get; set; }//written by parent DrawableBase, using ShaderID
        public ushort ShaderID { get; set; }//read/written by parent model
        public BoundingBox4 AABB { get; set; }//read/written by parent model


        public Rsc7DrawableGeometry()
        {
        }
        public void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            VertexBuffer = reader.ReadPtr<Rsc7VertexBuffer>();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            IndexBuffer = reader.ReadPtr<Rsc7IndexBuffer>();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            IndicesCount = reader.ReadUInt32();
            TrianglesCount = reader.ReadUInt32();
            VertexCount = reader.ReadUInt16();
            Unknown_62h = reader.ReadUInt16();
            Unknown_64h = reader.ReadUInt32();
            BoneIds = reader.ReadRawArrPtr<ushort>();
            VertexStride = reader.ReadUInt16();
            BoneIdsCount = reader.ReadUInt16();
            Unknown_74h = reader.ReadUInt32();
            VertexDataRef = reader.ReadRawArrPtr<byte>();
            Unknown_80h = reader.ReadUInt64();
            Unknown_88h = reader.ReadUInt64();
            Unknown_90h = reader.ReadUInt64();

            if (VertexBuffer.Item != null) //hack to fix stupid "locked" things
            {
                //VertexData = VertexBuffer.Item.Data1.Items ?? VertexBuffer.Item.Data2.Items;
                if (VertexCount == 0)
                {
                    VertexCount = (int)VertexBuffer.Item.VertexCount;
                }
            }

            VertexDataRef = reader.ReadRawArrItems(VertexDataRef, (uint)(VertexStride * VertexCount));
            VertexData = VertexDataRef.Items;

            Indices = IndexBuffer.Item?.Indices.Items;

            BoneIds = reader.ReadRawArrItems(BoneIds, BoneIdsCount);


            //TODO: setup engine vertex layout and shader etc
            VertexLayout = VertexBuffer.Item?.Layout.Item?.GetEngineLayout();


            #region RESEARCH
            //if (BoneIds.Items != null) //skinned mesh bones to use? peds, also yft props...
            //{
            //}
            //if (BoneIdsPointer != 0)
            //{
            //    var pos = (ulong)reader.Position;
            //    if (BoneIdsCount > 4) pos += 8;
            //    if (BoneIdsPointer != pos)
            //    { }//no hit - interesting alignment, boneids array always packed after this struct
            //}

            //if (VertexBuffer.Item != null)
            //{
            //    //VertexData = VertexBuffer.Item.Data1.Items ?? VertexBuffer.Item.Data2.Items;
            //    //if (VertexCount == 0)
            //    //{
            //    //    VertexCount = (int)VertexBuffer.Item.VertexCount;
            //    //}
            //    //if (VertexBuffer.Data1 != VertexBuffer.Data2)
            //    //{ }//no hit
            //    //if (VertexDataPointer == 0)
            //    //{ }//no hit
            //    //else if (VertexDataPointer != VertexBuffer.DataPointer1)
            //    //{
            //    //    ////some mods hit here!
            //    //    //try
            //    //    //{
            //    //    //    this.VertexData = reader.ReadBlockAt<VertexData>(
            //    //    //        this.VertexDataPointer, // offset
            //    //    //        this.VertexStride,
            //    //    //        this.VerticesCount,
            //    //    //        this.VertexBuffer.Info
            //    //    //    );
            //    //    //}
            //    //    //catch
            //    //    //{ }
            //    //}
            //    //if (VertexStride != VertexBuffer.VertexStride)
            //    //{ }//no hit
            //    //if (VertexStride != (VertexBuffer.Info?.Stride ?? 0))
            //    //{ }//no hit
            //}
            //else
            //{ }//no hit


            //if (Unknown_4h != 1)
            //{ }
            //if (Unknown_8h != 0)
            //{ }
            //if (Unknown_10h != 0)
            //{ }
            //if (Unknown_20h != 0)
            //{ }
            //if (Unknown_28h != 0)
            //{ }
            //if (Unknown_30h != 0)
            //{ }
            //if (Unknown_40h != 0)
            //{ }
            //if (Unknown_48h != 0)
            //{ }
            //if (Unknown_50h != 0)
            //{ }
            //if (Unknown_64h != 0)
            //{ }
            //if (Unknown_74h != 0)
            //{ }
            //if (Unknown_80h != 0)
            //{ }
            //if (Unknown_88h != 0)
            //{ }
            //if (Unknown_90h != 0)
            //{ }
            #endregion
        }
        public void Write(Rsc7DataWriter writer)
        {
            VertexDataRef = new(VertexData);
            VertexCount = (int)(VertexBuffer.Item != null ? VertexBuffer.Item.VertexCount : 0); //TODO: fix?
            VertexStride = (VertexBuffer.Item != null ? VertexBuffer.Item.VertexStride : 0); //TODO: fix?
            IndicesCount = (IndexBuffer.Item != null ? IndexBuffer.Item.IndicesCount : 0); //TODO: fix?
            TrianglesCount = IndicesCount / 3;

            var boneids = BoneIds.Items;
            var boneidsptr = (boneids != null) ? (ulong)(152 + ((boneids.Length > 4) ? 8 : 0)) : 0;
            BoneIdsCount = (ushort)(BoneIds.Items?.Length ?? 0);

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WritePtr(VertexBuffer);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WritePtr(IndexBuffer);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt32(IndicesCount);
            writer.WriteUInt32(TrianglesCount);
            writer.WriteUInt16((ushort)VertexCount);
            writer.WriteUInt16(Unknown_62h);
            writer.WriteUInt32(Unknown_64h);
            writer.WritePtrEmbed(BoneIds.Items, this, boneidsptr);
            writer.WriteUInt16((ushort)VertexStride);
            writer.WriteUInt16(BoneIdsCount);
            writer.WriteUInt32(Unknown_74h);
            writer.WriteRawArrPtr(VertexDataRef);
            writer.WriteUInt64(Unknown_80h);
            writer.WriteUInt64(Unknown_88h);
            writer.WriteUInt64(Unknown_90h);
            if (boneids != null)
            {
                if (boneids.Length > 4)
                {
                    writer.WriteUInt64(0);
                }
                for (int i = 0; i < boneids.Length; i++)
                {
                    writer.WriteUInt16(boneids[i]);
                }
            }

        }

        public override void Read(MetaNodeReader reader)
        {
            ShaderID = reader.ReadUInt16("ShaderIndex");
            var bbmin = reader.ReadVector4("BoundingBoxMin");
            var bbmax = reader.ReadVector4("BoundingBoxMax");
            AABB = new BoundingBox4(bbmin, bbmax);
            BoundingBox = new BoundingBox(bbmin.XYZ(), bbmax.XYZ());
            BoneIds = new(reader.ReadUInt16Array("BoneIDs"));

            var flags = reader.ReadUInt16("Flags");
            var types = reader.ReadEnum<Rsc7VertexDeclarationTypes>("LayoutType");

            base.Read(reader);

            IndexBuffer = new(new(Indices));
            VertexBuffer = new(new Rsc7VertexBuffer(VertexCount, VertexStride, flags, VertexData, VertexLayout, types));
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt16("ShaderIndex", ShaderID);
            if (AABB.Min != default) writer.WriteVector4("BoundingBoxMin", AABB.Min);
            if (AABB.Max != default) writer.WriteVector4("BoundingBoxMax", AABB.Max);
            writer.WriteUInt16Array("BoneIDs", BoneIds.Items);

            var vb = VertexBuffer.Item;
            var vl = vb?.Layout.Item;
            if ((vb != null) && (vb.Flags != 0)) writer.WriteUInt16("Flags", vb.Flags);
            if (vl != null) writer.WriteEnum("LayoutType", vl.Types);

            base.Write(writer);

        }


        public void SetShaderRef(Rsc7ShaderFX shader)
        {
            ShaderRef = shader;

            if (shader != null)
            {

                switch (shader.Name)
                {
                    #region default
                    case 0xe4df46d5://"default"
                    case 0x2f4b79d0://"default_spec"
                    case 0xd4156c86://"default_detail"
                    case 0x15406984://"default_tnt"
                    case 0xc9aac531://"default_um"
                    case 0xeaabbc5a://"default_terrain_wet"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region normal
                    case 0x4f485502://"normal"
                    case 0x38dd00df://"normal_spec"
                    case 0xa6dd8d99://"normal_spec_detail_tnt"
                    case 0x5fb135d1://"normal_spec_pxm"
                    case 0x464a2606://"normal_spec_reflect_emissivenight"
                    case 0xd7c59e09://"normal_spec_detail"
                    case 0xf829494a://"normal_reflect"
                    case 0x1510ebe7://"normal_decal"
                    case 0x6473cd91://"normal_spec_decal_pxm"
                    case 0x6cd4735b://"normal_spec_tnt"
                    case 0x1c1c2570://"normal_spec_decal"
                    case 0x19074229://"normal_detail"
                    case 0x1b147031://"normal_tnt"
                    case 0x2143cd55://"normal_spec_reflect"
                    case 0x27a1bdb0://"normal_cubemap_reflect"
                    case 0xbfb3a6d2://"normal_spec_cubemap_reflect"
                    case 0x938e49f1://"normal_decal_tnt"
                    case 0xac8c0806://"normal_um"
                    case 0x6fbf8acf://"normal_um_tnt"
                    case 0x4697ea6f://"normal_spec_wrinkle"
                    case 0x71bacc0d://"normal_spec_decal_tnt"
                    case 0x5a242d91://"normal_diffspec_detail_dpm_tnt"
                    case 0x698b18e5://"normal_diffspec"
                    case 0x7a5b66f3://"normal_diffspec_detail"
                    case 0xb50b181d://"normal_diffspec_detail_dpm"
                    case 0x5f270f50://"normal_spec_detail_dpm_vertdecal_tnt"
                    case 0x848f3c54://"normal_reflect_decal"
                    case 0x12a99bc9://"normal_spec_detail_dpm"
                    case 0x9843e682://"normal_diffspec_tnt"
                    case 0x126d79a2://"normal_spec_um"
                    case 0xbaac9b33://"normal_spec_dpm"
                    case 0x002195ab://"normal_decal_pxm"
                    case 0xd503eed2://"normal_pxm"
                    case 0xdd131a87://"normal_detail_dpm"
                    case 0xe3417217://"normal_spec_decal_detail"
                    case 0xaa650daf://"normal_spec_emissive"
                    case 0xc63d63f8://"normal_spec_pxm_tnt"
                    case 0x2f8bc40d://"normal_spec_batch"
                    case 0x4bb15898://"normal_spec_detail_dpm_tnt"
                    case 0x2248a6bf://"normal_diffspec_detail_tnt"
                    case 0x7c11bcba://"normal_terrain_wet"
                    case 0xfc64670a://"normal_pxm_tnt"
                    case 0x955e9c3c://"normal_spec_decal_nopuddle"
                    case 0x0099a5d5://"normal_decal_pxm_tnt"
                    case 0xf5d7a727://"normal_spec_reflect_decal"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region spec
                    case 0x7204a391://"spec"
                    case 0xed86862a://"spec_reflect"
                    case 0xa4f28a79://"spec_decal"
                    case 0xbf4b354a://"spec_tnt"
                    case 0x48eb3653://"spec_reflect_decal"
                    case 0x75b0706e://"spec_twiddle_tnt"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region decal
                    case 0xf08729d4://"decal"
                    case 0xc8d38fcc://"decal_normal_only"
                    case 0x14e49f72://"decal_tnt"
                    case 0x37c6e600://"decal_glue"
                    case 0xe8f01193://"decal_spec_only"
                    case 0x1f98bd87://"decal_emissive_only"
                    case 0xd94d6305://"decal_dirt"
                    case 0x1ab91784://"decal_diff_only_um"
                    case 0xd5738c1b://"decal_emissivenight_only"
                    case 0xae556d0e://"decal_amb_only"
                    case 0x56a60f25://"decal_shadow_only"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region cutout
                    case 0x4fa432a7://"cutout_fence"
                    case 0x063762cf://"cutout_fence_normal"
                    case 0x56a2ae25://"cutout_hard"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region emissive
                    case 0x8f245469://"emissive"
                    case 0xb08c6435://"emissivenight"
                    case 0xe3a69ef4://"emissive_speclum"
                    case 0xb44fd60e://"emissive_additive_alpha"
                    case 0x0c3a3e76://"emissivestrong"
                    case 0x15c92c35://"emissive_tnt"
                    case 0x92c006a9://"emissive_clip"
                    case 0x21abe462://"emissivenight_geomnightonly"
                    case 0x97b4896e://"emissive_additive_uv_alpha"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region parallax
                    case 0x20c330f5://"parallax"
                    case 0xa9c79955://"parallax_specmap"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region reflect
                    case 0x98bc393e://"reflect"
                    case 0x45f9ed91://"reflect_decal"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region mirror
                    case 0x0b316929://"mirror_default"
                    case 0xfe999a18://"mirror_decal"
                    case 0x6020a5f6://"mirror_crack"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region ped
                    case 0x34d90761://"ped"
                    case 0x297b46e9://"ped_default"
                    case 0x66d4abf7://"ped_fur"
                    case 0x603f1257://"ped_wrinkle"
                    case 0x4221fa89://"ped_hair_spiked"
                    case 0x934fa33f://"ped_hair_cutout_alpha"
                    case 0xcfdc0d22://"ped_decal"
                    case 0x44789aa6://"ped_alpha"
                    case 0x1e2ec776://"ped_cloth"
                    case 0x6d77de1b://"ped_decal_exp"
                    case 0xdb41829e://"ped_enveff"
                    case 0x117e38ad://"ped_default_enveff"
                    case 0x512410f2://"ped_wrinkle_cs"
                    case 0xccdf1b33://"ped_decal_nodiff"
                    case 0x936879cc://"ped_default_cloth"
                    case 0x846c045e://"ped_wrinkle_cloth"
                    case 0xa91dbbce://"ped_palette"
                    case 0x1c92a859://"ped_default_palette"
                    case 0x4c10b625://"ped_decal_decoration"
                    case 0x9baf37fa://"ped_nopeddamagedecals"
                    case 0x243d02ae://"ped_default_mp"
                    case 0x83fb2c58://"ped_wrinkle_enveff"
                    case 0x9bbed9d0://"ped_wrinkle_cloth_enveff"
                    case 0xaa0cc812://"ped_cloth_enveff"
                    case 0x6f83f1e2://"ped_emissive"
                        SetupPedShader(shader);
                        break;
                    #endregion
                    #region cloth
                    case 0x5b8159ec://"cloth_default"
                    case 0xbdc29ccc://"cloth_normal_spec"
                    case 0x95536566://"cloth_spec_alpha"
                    case 0xc92cbed1://"cloth_normal_spec_tnt"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region weapon
                    case 0x8676a645://"weapon_normal_spec_tnt"
                    case 0x5ff02c23://"weapon_normal_spec_detail_palette"
                    case 0x2098ad32://"weapon_normal_spec_cutout_palette"
                    case 0x3dc5551f://"weapon_normal_spec_alpha"
                    case 0x59b24d3d://"weapon_emissivestrong_alpha"
                    case 0x9905a1ed://"weapon_normal_spec_palette"
                    case 0x71a93f43://"weapon_normal_spec_detail_tnt"
                    case 0x642cfd79://"weapon_emissive_tnt"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region vehicle
                    case 0xf9fb7331://"vehicle_paint1"
                    case 0x2327939b://"vehicle_paint1_enveff"
                    case 0xede85b0b://"vehicle_paint2"
                    case 0x0fe76347://"vehicle_paint2_enveff"
                    case 0xe029bf8e://"vehicle_paint3"
                    case 0xec8e929d://"vehicle_paint3_enveff"
                    case 0x982de28e://"vehicle_paint3_lvr"
                    case 0xc0cb80d2://"vehicle_paint4"
                    case 0xaba4513d://"vehicle_paint4_enveff"
                    case 0x72d0ac88://"vehicle_paint4_emissive"
                    case 0xe498076b://"vehicle_paint5_enveff"
                    case 0xa17c4234://"vehicle_paint6"
                    case 0xc30069b8://"vehicle_paint6_enveff"
                    case 0x953229a0://"vehicle_paint7"
                    case 0x6e94ccc6://"vehicle_paint7_enveff"
                    case 0x86598bef://"vehicle_paint8"
                    case 0x77f6ef2a://"vehicle_paint9"
                        SetupVehiclePaintShader(shader);
                        break;
                    case 0x1d5f09ce://"vehicle_tire"
                    case 0xd963b58b://"vehicle_mesh"
                    case 0xed5d39c0://"vehicle_mesh_enveff"
                    case 0xa62a444e://"vehicle_mesh2_enveff"
                    case 0xc9866cc2://"vehicle_vehglass_inner"
                    case 0xf5579485://"vehicle_interior"
                    case 0x2a92aee4://"vehicle_interior2"
                    case 0x0a853c1a://"vehicle_shuts"
                    case 0xe515a6e7://"vehicle_lightsemissive"
                    case 0xffe6fbea://"vehicle_badges"
                    case 0x8a7a2bef://"vehicle_licenseplate"
                    case 0x0f8bd089://"vehicle_dash_emissive"
                    case 0x7c98d207://"vehicle_vehglass"
                    case 0x79218a98://"vehicle_dash_emissive_opaque"
                    case 0x60d16e80://"vehicle_detail"
                    case 0x1fa3ecee://"vehicle_detail2"
                    case 0x57fd87b6://"vehicle_decal"
                    case 0x7a016de7://"vehicle_decal2"
                    case 0x2a996272://"vehicle_blurredrotor"
                    case 0xd387e65d://"vehicle_blurredrotor_emissive"
                    case 0xedbc397a://"vehicle_basic"
                    case 0x833b47f2://"vehicle_emissive_opaque"
                    case 0x5e1a9cb5://"vehicle_emissive_alpha"
                    case 0x39960ea5://"vehicle_track"
                    case 0x2932ddcc://"vehicle_track_ammo"
                    case 0x84fb9684://"vehicle_track_emissive"
                    case 0xf36cfb59://"vehicle_track2"
                    case 0x0fa9ece2://"vehicle_track2_emissive"
                    case 0x9341b630://"vehicle_cloth"
                    case 0x5c4bce0d://"vehicle_cloth2"
                    case 0x2ce663ab://"vehicle_generic"
                    case 0x2239ab26://"vehicle_cutout"
                        SetupVehicleMeshShader(shader);
                        break;
                    #endregion
                    #region sky
                    case 0xbd37f63e://"sky_system"
                    case 0xe013c993://"clouds_animsoft"
                    case 0x727a5985://"clouds_altitude"
                    case 0x68f5078b://"clouds_fast"
                    case 0x1f9fb43b://"clouds_anim"
                    case 0xf45250cd://"clouds_soft"
                    case 0x3672ee6d://"clouds_fog"
                        SetupSkyShader(shader);
                        break;
                    #endregion
                    #region water
                    case 0x07569ca0://"water_fountain"
                    case 0xe585594f://"water_shallow"
                    case 0x38b8a4bb://"water_river"
                    case 0x81cc67b3://"water_riverocean"
                    case 0xdb72e78f://"water_riverlod"
                    case 0xc01539a0://"water_terrainfoam"
                    case 0x489b68b7://"water_poolenv"
                    case 0x0b273b78://"water_riverfoam"
                    case 0x938e5d80://"water_rivershallow"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region glass
                    case 0x85aba20b://"glass_env"
                    case 0xc5098ee2://"glass_pv_env"
                    case 0x629c08dc://"glass_displacement"
                    case 0xa587608a://"glass_normal_spec_reflect"
                    case 0xd9f8c9bf://"glass"
                    case 0x1a910b87://"glass_emissive"
                    case 0x706a3722://"glass_pv"
                    case 0xa9a6eb84://"glass_spec"
                    case 0xb680ab5c://"glass_reflect"
                    case 0xb8c7819b://"glass_breakable"
                    case 0x451700e5://"glass_emissivenight"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    #region grass
                    case 0x72623394://"grass"
                    case 0x3627511f://"grass_fur"
                    case 0xdaa2be7f://"grass_fur_mask"
                    case 0x10d73576://"grass_batch"
                        SetupGrassShader(shader);
                        break;
                    #endregion
                    #region trees
                    case 0xa157712e://"trees_lod"
                    case 0x646a7334://"trees_lod_tnt"
                    case 0x5791780f://"trees"
                    case 0x78b69914://"trees_tnt"
                    case 0xe31afeb8://"trees_normal"
                    case 0x970ad6ac://"trees_normal_spec"
                    case 0x0aa15ef3://"trees_normal_diffspec"
                    case 0x2e42b9e2://"trees_normal_spec_tnt"
                    case 0x4fa7bbcd://"trees_normal_diffspec_tnt"
                    case 0xb60ae4d9://"trees_shadow_proxy"
                    case 0x6fc19de0://"trees_lod2" //this probably needs its own billboard shader
                        SetupTreesShader(shader);
                        break;
                    #endregion
                    #region terrain
                    case 0x08327e14://"terrain_cb_w_4lyr_lod"
                    case 0x26f44b20://"terrain_cb_w_4lyr_2tex_blend_pxm_spm"
                    case 0x9727947c://"terrain_cb_w_4lyr_2tex_blend_lod"
                    case 0xf4b9c22c://"terrain_cb_w_4lyr_pxm"
                    case 0xb5dc8364://"terrain_cb_w_4lyr"
                    case 0x9b081dc2://"terrain_cb_w_4lyr_spec_pxm"
                    case 0x943081a5://"terrain_cb_w_4lyr_2tex_blend_pxm"
                    case 0x8a0b759d://"terrain_cb_w_4lyr_2tex_blend"
                    case 0xcab475d5://"terrain_cb_w_4lyr_pxm_spm"
                    case 0x26894ef4://"terrain_cb_w_4lyr_spec"
                    case 0xb989de51://"terrain_cb_w_4lyr_2tex"
                    case 0x8f3df5bd://"terrain_cb_4lyr_2tex"
                    case 0xec585e67://"terrain_cb_w_4lyr_cm_pxm_tnt"
                    case 0x18e4a4a5://"terrain_cb_w_4lyr_cm_tnt"
                    case 0x119d5b03://"terrain_cb_w_4lyr_cm"
                    case 0xfd51e359://"terrain_cb_w_4lyr_spec_int"
                    case 0x8355bdd9://"terrain_cb_4lyr"
                    case 0x708f32fa://"terrain_cb_w_4lyr_2tex_pxm"
                    case 0xf98200c6://"terrain_cb_w_4lyr_cm_pxm"
                    case 0xe8aa4c60://"terrain_cb_w_4lyr_spec_int_pxm"
                    case 0x2caafe59://"blend_2lyr"
                        SetupTerrainShader(shader);
                        break;
                    #endregion
                    #region misc
                    case 0x01605013://"cable"
                    case 0xb8f9baf0://"radar"
                    case 0x4ba72c6f://"ptfx_model"
                    case 0xe5d7af85://"cpv_only"
                    case 0x3d88f3f5://"minimap"
                    case 0xe05f1a42://"distance_map"
                    case 0xb0f74d23://"albedo_alpha"
                        SetupDefaultShader(shader);
                        break;
                    #endregion
                    default:
                        SetupDefaultShader(shader);
                        break;
                }


                var bucket = shader.RenderBucket;
                switch (bucket)
                {
                    case 0: SetShaderBucket(ShaderBucket.Solid); break;//solid
                    case 1: SetShaderBucket(ShaderBucket.Alpha1); break;//alpha 
                    case 2: SetShaderBucket(ShaderBucket.Decal1); break;//decal
                    case 3: SetShaderBucket(ShaderBucket.Alpha2); break;//cutout
                    case 6: SetShaderBucket(ShaderBucket.Alpha2); break;//water
                    case 7: SetShaderBucket(ShaderBucket.Alpha2); break;//glass
                    default:
                        break;
                }

            }

        }
        private void SetupDefaultShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"
            if (IsSkin)
            {
                ShaderInputs.SetUInt32(0xD46CA1D9, 1);//"MeshSkinMode"  1:4xbones, optional cloth
            }

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[5];

            var sfresnel = 0.96f;
            var sintensitymult = 0.3f;
            var sfalloffmult = 50.0f;
            var sintmask = 1.0f;

            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            #region used textures
                            case 0xF1FE2B71://diffusesampler
                            case 0x50022388://platebgsampler
                            case 0x1cf5b657://texturesamp
                            case 0x605fcc60://distancemapsampler
                                Textures[0] = tex;
                                break;
                            case 0x46B7C64F://bumpsampler
                            case 0x65DF0BCE://platebgbumpsampler
                            case 0x8ac11cb0://normalsampler
                                Textures[1] = tex;
                                break;
                            case 0x608799C6://specsampler
                                Textures[2] = tex;
                                break;
                            case 0x485F22B0://flowsampler
                            case 0x991ECEBE://fogsampler
                            case 0xC2B08918://foamsampler
                                if (Textures[0] == null) Textures[0] = tex;
                                break;
                            case 0xca4299e4://detailsampler
                                Textures[3] = tex;
                                break;
                            case 0xf648a067://tintpalettesampler
                                tex.Sampler = TextureSampler.PointWrap;
                                Textures[4] = tex;
                                ShaderInputs.SetUInt32(0x2905BED7, 1);//"ColourTintMode"
                                break;
                            #endregion
                            #region unused textures
                            case 0x88cc3d90://lookupsampler
                            case 0xf165e62b://heightsampler
                            case 0xc5bbae28://environmentsampler
                            case 0x037eb699://diffuseextrasampler
                            case 0x86cb389d://wrinklemasksampler_0
                            case 0xd4a3d449://wrinklemasksampler_1
                            case 0xb0660bce://wrinklemasksampler_2
                            case 0xbda82652://wrinklemasksampler_3
                            case 0x883768d9://wrinklesampler_a
                            case 0x09bbebe0://wrinklesampler_b
                            case 0x0ad3a268://diffusesampler2
                            case 0x2f0b625e://volumesampler
                            case 0x92bc3625://noisesampler
                            case 0x7f354429://anisonoisespecsampler
                            case 0xbbf891f0://snowsampler
                            case 0x0be242c5://wrinklemasksampler_4
                            case 0x1dbbe678://wrinklemasksampler_5
                            case 0xab98831e://texturesamplerdiffpal
                            case 0xb1dd9ffc://gmirrorcracksampler
                            case 0x7e9a27fe://dirtsampler
                            case 0x7a141f5c://fontsampler
                            case 0xbb302c18://fontnormalsampler
                            case 0x0294945c://snowsampler0
                            case 0x11a73281://snowsampler1
                            case 0x70e23e69://"bumpsampler2"
                            case 0xbc38845d://??? blank_normal
                            case 0x55393736://???  lowrider_lvr_1  (vehicle_paint3_lvr)
                                break;
                            #endregion
                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        #region default
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat(0xDF918855, parm.Vector.X);//"BumpScale"
                            break;
                        case 0x27b9b2fa://"specularfresnel"         //~0.3-1, low for metals, ~0.96 for nonmetals
                            sfresnel = parm.Vector.X;
                            break;
                        case 0xf418334f://"specularintensitymult"   //0-1, final multiplier?
                            sintensitymult = parm.Vector.X;
                            break;
                        case 0x87744680://"specularfalloffmult"     //10-150+?, higher is shinier
                            sfalloffmult = parm.Vector.X;
                            break;
                        case 0xff11711d://"specmapintmask"          //always 1?
                            sintmask = parm.Vector.X;
                            break;
                        case 0x5eebed48://"emissivemultiplier"
                            ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(parm.Vector.X * 0.02f));//"EmissiveMult"
                            break;
                        case 0x32dd9ff5://"wetnessmultiplier"       //indication of porosity?
                        case 0xb51e2e8f://"detailsettings"
                        case 0xe9437406://"hardalphablend"
                        case 0x4620a35d://"usetessellation"
                        case 0xba54c190://"globalanimuv1"
                        case 0xd79bfc1e://"globalanimuv0"
                        case 0x948a54f2://"matmaterialcolorscale"
                        case 0xfdd796cf://"tintpaletteselector"
                        case 0x0e710045://"parallaxselfshadowamount"
                        case 0x13ba4503://"heightbias"
                        case 0x38757622://"heightscale"
                        case 0x3bc8669f://"reflectivepower"
                        case 0xc72ea263://"umglobaloverrideparams"
                        case 0x21ffda1a://"umglobalparams"
                        case 0xb3f978f0://"specdesaturateexponent"
                        case 0x2ab72b48://"specdesaturateintensity"
                        case 0x73529a7c://"tessellationmultiplier"
                        case 0x81db4c55://"parallaxscalebias"
                        case 0xdbb6bf5b://"ambientdecalmask"
                            break;
                        #endregion
                        #region radar
                        case 0x614ed177://"clippingplane"
                        case 0x5a7625df://"diffusecol"
                            break;
                        #endregion;
                        #region cable
                        case 0xc5574322://"alphatestvalue"
                        case 0xd4108f2c://"gcableparams"
                        case 0xf5d26f89://"gviewproj"
                        case 0x07de6684://"shader_cableemissive"
                        case 0x974c6f03://"shader_cableambient"
                        case 0x06e11655://"shader_cablediffuse2"
                        case 0x6ae0586a://"shader_cablediffuse"
                        case 0x01fb89df://"shader_windamount"
                        case 0x8ff24649://"shader_fadeexponent"
                        case 0x84a43fbb://"shader_radiusscale"
                            break;
                        #endregion
                        #region glass
                        case 0xb84d48a2://"decaltint"
                        case 0xc7503fa9://"crackdecalbumpalphathreshold"
                        case 0x80773567://"crackdecalbumpamount"
                        case 0xcbdbf631://"crackedgebumpamount"
                        case 0x2b8ea03b://"crackdecalbumptilescale"
                        case 0x1d5b899b://"crackedgebumptilescale"
                        case 0x5106c3fb://"brokenspecularcolor"
                        case 0x345a4189://"brokendiffusecolor"
                        case 0x4552bd35://"displparams"
                            break;
                        #endregion
                        #region mirror
                        case 0x1d9dfdb6://"gmirrordebugparams"
                        case 0x707c72c5://"gmirrorbounds"
                        case 0x3ad6afa7://"gmirrordistortionamount"
                        case 0x5d1b34f4://"gmirrorcrackamount"
                            break;
                        #endregion
                        #region dirt
                        case 0x3e95fa90://"dirtdecalmask"
                            break;
                        #endregion
                        #region weapon
                        case 0x28e1926b://"specular2color"
                        case 0xea3526e6://"specular2colorintensity"
                        case 0x257df714://"specular2factor"
                        case 0x9d226f7c://"paletteselector"
                            break;
                        #endregion
                        #region wrinkle
                        case 0x49187ebc://"wrinklemaskstrengths3"
                        case 0x008f6da7://"wrinklemaskstrengths2"
                        case 0xee05c894://"wrinklemaskstrengths1"
                        case 0xdc5ba540://"wrinklemaskstrengths0"
                            break;
                        #endregion
                        #region ped
                        case 0x1a06bf4b://"envefffatthickness"
                        case 0xee2fc969://"stubblecontrol"
                        case 0xcff5eadf://"furbendparams"
                        case 0x1a6b71d3://"furglobalparams"
                        case 0x947c2a14://"furattencoef"
                        case 0xf0017cb5://"furaoblend"
                        case 0x7f644b1b://"furstiffness"
                        case 0xb85f80b0://"furselfshadowmin"
                        case 0x3c20327a://"furnoiseuvscale"
                        case 0x553e1d35://"furlength"
                        case 0x0f21cc6b://"furmaxlayers"
                        case 0xb3485fe4://"furminlayers"
                        case 0x6063ce32://"ordernumber"
                        case 0x15a413a7://"anisotropicalphabias"
                        case 0xcefe3244://"specularnoisemapuvscalefactor"
                        case 0x63c2fc31://"anisotropicspecularcolour"
                        case 0x1dccadc4://"anisotropicspecularexponent"
                        case 0x17f0c457://"anisotropicspecularintensity"
                            break;
                        #endregion
                        #region water
                        case 0xe9c969fb://"fogcolor"
                        case 0xebdba3f6://"specularfalloff"
                        case 0xa95fc535://"specularintensity"
                        case 0xd3cd3e65://"ripplescale"
                        case 0xb9470b30://"ripplebumpiness"
                        case 0x45e94323://"ripplespeed"
                        case 0xaef7b610://"heightopacity"
                        case 0x28c2377e://"wavemovement"
                        case 0x1074f838://"waterheight"
                        case 0x88e19e2f://"waveoffset"
                            break;
                        #endregion
                        #region distance_map (signs)
                        case 0xb3a79c9a://"fillcolor"
                            break;
                        #endregion
                        #region batch
                        case 0x407f8395://"glodfadetilescale"
                        case 0x9eb9f4b4://"glodfadepower"
                        case 0xc28f4fc7://"glodfaderange"
                        case 0x742c34cb://"glodfadestartdist"
                        case 0x5d82554d://"vecbatchaabbmin"
                        //case 0xfd3d498c://"gscalerange"
                        //case 0xa186f243://"vecbatchaabbdelta"
                            break;
                        #endregion
                        #region vehicle
                        case 0xdac8f5e7://"envefftextileuv"
                        case 0x90f4fd1b://"enveffscale"
                        case 0xa114f369://"enveffthickness"
                        case 0xa2e041b8://"specular2color_dirlerp"
                        case 0x44546346://"dirtcolor"
                        case 0xec247f19://"dirtlevelmod"
                        case 0x185f047c://"matdiffusecolor"
                        case 0x7be0df5b://"matwheelworldviewproj"
                        case 0xbd720b18://"matwheelworld"
                        case 0xf38696b0://"tyredeformparams2"
                        case 0x5dc44eb2://"tyredeformparams"
                        case 0x505f2850://"damagedwheeloffsets"
                        case 0x0041e541://"damagetextureoffset"
                        case 0x168b499d://"damagemultiplier"
                        case 0x84f7d5d9://"boundradius"
                        case 0xf948e930://"dimmersetpacked"
                        case 0x455bbba5://"distepsilonscalemin"
                        case 0x601e5d15://"distmapcenterval"
                        case 0x0572eb1b://"fontnormalscale"
                        case 0x6e12f49e://"licenseplatefonttint"
                        case 0xb3c19d6b://"licenseplatefontextents"
                        case 0x4dadde1a://"numletters"
                        case 0x59495f93://"lettersize"
                        case 0x339b7281://"letterindex2"
                        case 0x6aee612a://"letterindex1"
                        case 0x6a99768c://"diffuse2specmod"
                        case 0x5e0e088c://"matdiffusecolor2"
                        case 0x5549d131://"spectextileuv"
                        case 0xa7d8c84b://"diffusetextileuv"
                        case 0xe019fd7a://"trackanimuv"
                        case 0xd9000d9f://???
                        case 0xed3f35ee://???
                        case 0x3d19b44d://???
                            break;
                        #endregion

                        default:
                            break;
                    }
                }
            }





            ShaderInputs.SetFloat(0xDA9702A9, FloatUtil.Saturate(sintensitymult * (1.0f - ((sfresnel - 0.1f) / 0.86f))));//"MeshMetallicity"
            ShaderInputs.SetFloat(0x92176B1A, FloatUtil.Saturate(0.0f));// ((sfalloffmult)-10.0f) / 500.0f));//"MeshSmoothness"
            ShaderInputs.SetFloat(0x57C22E45, FloatUtil.Saturate(sintensitymult));//"MeshParamsMult"



            var db = s.RenderBucket;
            if (db == 2)
            {
                var decalMasks = Vector4.One; //albedo, normal, params, irradiance
                var decalMode = 1u;
                switch (s.Name)
                {
                    case 0xf08729d4://"decal"
                    case 0x14e49f72://"decal_tnt"
                    case 0x37c6e600://"decal_glue"
                    case 0xd94d6305://"decal_dirt"
                    case 0x1510ebe7://"normal_decal"
                    case 0x938e49f1://"normal_decal_tnt"
                    case 0x002195ab://"normal_decal_pxm"
                    case 0x0099a5d5://"normal_decal_pxm_tnt"
                    case 0x1c1c2570://"normal_spec_decal"
                    case 0x6473cd91://"normal_spec_decal_pxm"
                    case 0x71bacc0d://"normal_spec_decal_tnt"
                    case 0xe3417217://"normal_spec_decal_detail"
                    case 0x955e9c3c://"normal_spec_decal_nopuddle"
                    case 0xf5d7a727://"normal_spec_reflect_decal"
                    case 0x848f3c54://"normal_reflect_decal"
                    case 0xa4f28a79://"spec_decal"
                    case 0x48eb3653://"spec_reflect_decal"
                    case 0x45f9ed91://"reflect_decal"
                    case 0xc01539a0://"water_terrainfoam"
                    case 0xcfdc0d22://"ped_decal"
                    case 0x6d77de1b://"ped_decal_exp"
                    case 0x4c10b625://"ped_decal_decoration"
                    case 0xe05f1a42://"distance_map"
                    case 0x4f485502://"normal"
                    case 0x7a016de7://"vehicle_decal2"
                        break;
                    case 0x1ab91784://"decal_diff_only_um"
                        decalMasks = new Vector4(1, 0, 0, 0);
                        break;
                    case 0xc8d38fcc://"decal_normal_only"
                        decalMasks = new Vector4(0, 1, 0, 0);
                        break;
                    case 0xe8f01193://"decal_spec_only"
                        decalMasks = new Vector4(0, 0, 1, 0);
                        break;
                    case 0xae556d0e://"decal_amb_only"
                        decalMasks = new Vector4(0, 0, 0, 1);
                        break;
                    case 0x1f98bd87://"decal_emissive_only"
                    case 0xd5738c1b://"decal_emissivenight_only" //is this right?
                        decalMasks = new Vector4(1, 0, 0, 1);
                        break;
                    case 0xccdf1b33://"ped_decal_nodiff"
                        decalMasks = new Vector4(0, 1, 1, 1);
                        break;
                    case 0x56a60f25://"decal_shadow_only"
                        decalMasks = new Vector4(0, 0, 0, 1); //what is this exactly?
                        break;
                    default:
                        break;
                }
                ShaderInputs.SetFloat4(0x5C3AB6E9, decalMasks); //"DecalMasks"
                ShaderInputs.SetUInt32(0x0188ECE8, decalMode);  //"DecalMode"
            }
            if (db == 3)
            {
                ShaderInputs.SetUInt32(0x26E8F6BB, 1); //"NormalDoubleSided"  //flip normals if they are facing away from the camera
            }


            switch (s.Name)
            {
                case 0xC9AAC531://"default_um"
                case 0xAC8C0806://"normal_um"
                case 0x126D79A2://"normal_spec_um"
                case 0x36D01886://"cutout_um"
                case 0xA9CA3846://"normal_cutout_um"
                    ShaderInputs.SetUInt32(0x65DD2E63, 5); //"MeshWindMode"  //gtav wind mode
                    ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                    ShaderInputs.SetFloat(0xB52CC88F, 0);//MathF.Max(MathF.Max(BoundingBox.Maximum.Z, BoundingBox.Size.Z) * 3, 5)); //"MeshWindHeight"
                    EnsureTextures(6);//forces shader to use extended mode for second vertex colour
                    Textures[3] = Noise.Perm;
                    break;
            }

        }
        private void SetupVehiclePaintShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 0.0f); //"AlphaScale" //(disable alpha)
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"
            if (IsSkin)
            {
                ShaderInputs.SetUInt32(0xD46CA1D9, 1);//"MeshSkinMode"  1:4xbones, optional cloth
            }

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[8];//use extended default shader

            var sfresnel = 0.96f;
            var sintensitymult = 1.0f;
            var sfalloffmult = 50.0f;
            var sintmask = 1.0f;

            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            case 0xF1FE2B71://diffusesampler
                                Textures[0] = tex;
                                break;
                            case 0x46B7C64F://bumpsampler
                                Textures[1] = tex;
                                break;
                            case 0x608799C6://specsampler
                                Textures[2] = tex;
                                break;
                            case 0x0ad3a268://diffusesampler2
                            case 0x55393736://???  lowrider_lvr_1  (vehicle_paint3_lvr)
                                Textures[5] = tex;
                                ShaderInputs.SetUInt32(0x5F9326E5, 2); //"TextureMode"
                                break;
                            case 0x7e9a27fe://dirtsampler
                            case 0x0294945c://snowsampler0
                            case 0x11a73281://snowsampler1
                            case 0xbc38845d://??? blank_normal
                            case 0x70e23e69://"bumpsampler2"
                                break;
                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat(0xDF918855, parm.Vector.X);//"BumpScale"
                            break;
                        case 0x27b9b2fa://"specularfresnel"         //~0.3-1, low for metals, ~0.96 for nonmetals
                            sfresnel = parm.Vector.X;
                            break;
                        case 0xf418334f://"specularintensitymult"   //0-1, final multiplier?
                            sintensitymult = parm.Vector.X + 0.7f;
                            break;
                        case 0x87744680://"specularfalloffmult"     //10-150+?, higher is shinier
                            sfalloffmult = parm.Vector.X;
                            break;
                        case 0xff11711d://"specmapintmask"          //always 1?
                            sintmask = parm.Vector.X;
                            break;
                        case 0x5eebed48://"emissivemultiplier"
                            ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(parm.Vector.X * 0.02f));//"EmissiveMult"
                            break;

                        case 0xdac8f5e7://"envefftextileuv"
                        case 0x90f4fd1b://"enveffscale"
                        case 0xa114f369://"enveffthickness"
                        case 0x6a99768c://"diffuse2specmod"
                        case 0x3bc8669f://"reflectivepower"
                        case 0xa2e041b8://"specular2color_dirlerp"
                        case 0x28e1926b://"specular2color"
                        case 0x44546346://"dirtcolor"
                        case 0xec247f19://"dirtlevelmod"
                        case 0x5e0e088c://"matdiffusecolor2"
                        case 0x185f047c://"matdiffusecolor"
                        case 0x505f2850://"damagedwheeloffsets"
                        case 0x0041e541://"damagetextureoffset"
                        case 0x168b499d://"damagemultiplier"
                        case 0x84f7d5d9://"boundradius"
                        case 0xea3526e6://"specular2colorintensity"
                        case 0x257df714://"specular2factor"
                        case 0x5549d131://"spectextileuv"
                        case 0xa7d8c84b://"diffusetextileuv"
                        case 0x3d19b44d://???
                            break;

                        default:
                            break;
                    }
                }
            }


            ShaderInputs.SetFloat(0xDA9702A9, FloatUtil.Saturate((1.0f - ((sfresnel - 0.1f) / 0.86f))));//"MeshMetallicity"
            ShaderInputs.SetFloat(0x92176B1A, FloatUtil.Saturate(sintensitymult));// ((sfalloffmult)-10.0f) / 500.0f));//"MeshSmoothness"
            ShaderInputs.SetFloat(0x57C22E45, FloatUtil.Saturate(0.0f));//"MeshParamsMult"



            var db = s.RenderBucket;
            if (db == 2)
            {
                var decalMasks = Vector4.One; //albedo, normal, params, irradiance
                var decalMode = 1u;
                ShaderInputs.SetFloat4(0x5C3AB6E9, decalMasks); //"DecalMasks"
                ShaderInputs.SetUInt32(0x0188ECE8, decalMode);  //"DecalMode"
            }
            if (db == 3)
            {
                ShaderInputs.SetUInt32(0x26E8F6BB, 1); //"NormalDoubleSided"  //flip normals if they are facing away from the camera
            }
        }
        private void SetupVehicleMeshShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"
            if (IsSkin)
            {
                ShaderInputs.SetUInt32(0xD46CA1D9, 1);//"MeshSkinMode"  1:4xbones, optional cloth
            }

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[8];//use extended default shader
            var sfresnel = 0.96f;
            var sintensitymult = 0.3f;
            var sfalloffmult = 50.0f;
            var sintmask = 1.0f;

            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            case 0xF1FE2B71://diffusesampler
                            case 0x50022388://platebgsampler
                                Textures[0] = tex;
                                break;
                            case 0x46B7C64F://bumpsampler
                            case 0x65DF0BCE://platebgbumpsampler
                                Textures[1] = tex;
                                break;
                            case 0x608799C6://specsampler
                                Textures[2] = tex;
                                break;
                            case 0xca4299e4://detailsampler
                                Textures[3] = tex;
                                break;
                            case 0x0ad3a268://diffusesampler2
                                Textures[5] = tex;
                                ShaderInputs.SetUInt32(0x5F9326E5, 2); //"TextureMode"
                                break;
                            case 0x7a141f5c://fontsampler
                                Textures[5] = tex;
                                break;
                            case 0xbb302c18://fontnormalsampler
                                Textures[6] = tex;
                                break;
                            case 0x7e9a27fe://dirtsampler
                            case 0x0294945c://snowsampler0
                            case 0x11a73281://snowsampler1
                                break;
                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat(0xDF918855, parm.Vector.X);//"BumpScale"
                            break;
                        case 0x27b9b2fa://"specularfresnel"         //~0.3-1, low for metals, ~0.96 for nonmetals
                            sfresnel = parm.Vector.X;
                            break;
                        case 0xf418334f://"specularintensitymult"   //0-1, final multiplier?
                            sintensitymult = parm.Vector.X;
                            break;
                        case 0x87744680://"specularfalloffmult"     //10-150+?, higher is shinier
                            sfalloffmult = parm.Vector.X;
                            break;
                        case 0xff11711d://"specmapintmask"          //always 1?
                            sintmask = parm.Vector.X;
                            break;
                        case 0x5eebed48://"emissivemultiplier"
                            ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(parm.Vector.X * 0.02f));//"EmissiveMult"
                            break;
                        case 0xdac8f5e7://"envefftextileuv"
                        case 0x90f4fd1b://"enveffscale"
                        case 0xa114f369://"enveffthickness"
                        case 0x3bc8669f://"reflectivepower"
                        case 0xa2e041b8://"specular2color_dirlerp"
                        case 0x44546346://"dirtcolor"
                        case 0xec247f19://"dirtlevelmod"
                        case 0x185f047c://"matdiffusecolor"
                        case 0x505f2850://"damagedwheeloffsets"
                        case 0x0041e541://"damagetextureoffset"
                        case 0x168b499d://"damagemultiplier"
                        case 0x84f7d5d9://"boundradius"
                        case 0x7be0df5b://"matwheelworldviewproj"
                        case 0xbd720b18://"matwheelworld"
                        case 0xf38696b0://"tyredeformparams2"
                        case 0x5dc44eb2://"tyredeformparams"
                        case 0xf948e930://"dimmersetpacked"
                        case 0x455bbba5://"distepsilonscalemin"
                        case 0x601e5d15://"distmapcenterval"
                        case 0x0572eb1b://"fontnormalscale"
                        case 0x6e12f49e://"licenseplatefonttint"
                        case 0xb3c19d6b://"licenseplatefontextents"
                        case 0x4dadde1a://"numletters"
                        case 0x59495f93://"lettersize"
                        case 0x339b7281://"letterindex2"
                        case 0x6aee612a://"letterindex1"
                        case 0xb51e2e8f://"detailsettings"
                        case 0x5549d131://"spectextileuv"
                        case 0xd9000d9f://???
                        case 0xe019fd7a://"trackanimuv"
                        case 0xed3f35ee://???
                        case 0x6a99768c://"diffuse2specmod"
                        case 0x5e0e088c://"matdiffusecolor2"
                            break;
                        default:
                            break;

                    }
                }
            }





            ShaderInputs.SetFloat(0xDA9702A9, FloatUtil.Saturate((1.0f - ((sfresnel - 0.4f) / 0.56f))));//"MeshMetallicity"
            ShaderInputs.SetFloat(0x92176B1A, FloatUtil.Saturate(sintensitymult));// ((sfalloffmult)-10.0f) / 500.0f));//"MeshSmoothness"
            ShaderInputs.SetFloat(0x57C22E45, FloatUtil.Saturate(0.75f));//"MeshParamsMult"



            var db = s.RenderBucket;
            if (db == 2)
            {
                var decalMasks = Vector4.One; //albedo, normal, params, irradiance
                var decalMode = 1u;
                switch (s.Name)
                {
                    case 0x7a016de7://"vehicle_decal2"
                        break;
                    default:
                        break;
                }
                ShaderInputs.SetFloat4(0x5C3AB6E9, decalMasks); //"DecalMasks"
                ShaderInputs.SetUInt32(0x0188ECE8, decalMode);  //"DecalMode"
            }
            if (db == 3)
            {
                ShaderInputs.SetUInt32(0x26E8F6BB, 1); //"NormalDoubleSided"  //flip normals if they are facing away from the camera
            }

        }
        private void SetupTerrainShader(Rsc7ShaderFX s)
        {
            SetCoreShader<BlendShader>(ShaderBucket.Solid);
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat4(0x7CB163F5, Vector4.Zero);//"BumpScales"
            ShaderInputs.SetFloat4(0xAD966CCC, new Vector4(1, 1, 0, 0));//"UVScaleOffset"
            ShaderInputs.SetFloat4(0x640811D6, Vector4.One);//"UVIndices"
            ShaderInputs.SetFloat4(0x401BDDBB, Vector4.One);//"UVLookupIndex"
            ShaderInputs.SetFloat4(0xA83AA336, new Vector4(0.0f));//"LODColourLevels" //actually tintPaletteSelector

            uint blendMode = 1;
            switch (s.Name)
            {
                case 0x08327e14://"terrain_cb_w_4lyr_lod"
                    blendMode = 1;
                    break;
                case 0xb989de51://"terrain_cb_w_4lyr_2tex"
                case 0x8a0b759d://"terrain_cb_w_4lyr_2tex_blend"
                case 0x9727947c://"terrain_cb_w_4lyr_2tex_blend_lod"
                case 0x26f44b20://"terrain_cb_w_4lyr_2tex_blend_pxm_spm"
                case 0x943081a5://"terrain_cb_w_4lyr_2tex_blend_pxm"
                case 0x708f32fa://"terrain_cb_w_4lyr_2tex_pxm"
                case 0xb5dc8364://"terrain_cb_w_4lyr"
                case 0x26894ef4://"terrain_cb_w_4lyr_spec"
                case 0x9b081dc2://"terrain_cb_w_4lyr_spec_pxm"
                case 0xf4b9c22c://"terrain_cb_w_4lyr_pxm"
                case 0xcab475d5://"terrain_cb_w_4lyr_pxm_spm"
                case 0xfd51e359://"terrain_cb_w_4lyr_spec_int"
                case 0xe8aa4c60://"terrain_cb_w_4lyr_spec_int_pxm"
                    blendMode = 2;
                    break;
                case 0x119d5b03://"terrain_cb_w_4lyr_cm"
                case 0xf98200c6://"terrain_cb_w_4lyr_cm_pxm"
                    blendMode = 3;
                    break;
                case 0x18e4a4a5://"terrain_cb_w_4lyr_cm_tnt"
                case 0xec585e67://"terrain_cb_w_4lyr_cm_pxm_tnt"
                    blendMode = 4;
                    break;
                case 0x8355bdd9://"terrain_cb_4lyr"
                case 0x8f3df5bd://"terrain_cb_4lyr_2tex"
                case 0x2caafe59://"blend_2lyr"
                    blendMode = 1;
                    break;
                default:
                    break;
            }
            ShaderInputs.SetUInt32(0x9B920BD, blendMode);//"BlendMode"

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[16];//albedo(0-3); normal(0-3); params(0-3); masks; lodcolour; lodnorm; height;
            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            case 0xd52b11df://texturesampler_layer0
                                Textures[0] = tex;
                                break;
                            case 0x2420afd1://texturesampler_layer1
                                Textures[1] = tex;
                                break;
                            case 0x31934ab6://texturesampler_layer2
                                Textures[2] = tex;
                                break;
                            case 0x78b758fd://texturesampler_layer3
                                Textures[3] = tex;
                                break;
                            case 0x3fff9563://bumpsampler_layer0
                                Textures[4] = tex;
                                break;
                            case 0x54cdbeff://bumpsampler_layer1
                                Textures[5] = tex;
                                break;
                            case 0xa3a2dca8://bumpsampler_layer2
                                Textures[6] = tex;
                                break;
                            case 0xb1597815://bumpsampler_layer3
                                Textures[7] = tex;
                                break;
                            case 0x2e8e5039://heightmapsamplerlayer0
                                Textures[8] = tex;
                                break;
                            case 0x9936a58c://heightmapsamplerlayer1
                                Textures[9] = tex;
                                break;
                            case 0x8be08ae0://heightmapsamplerlayer2
                                Textures[10] = tex;
                                break;
                            case 0x85b0fe81://heightmapsamplerlayer3
                                Textures[11] = tex;
                                break;

                            case 0x88cc3d90://lookupsampler
                                Textures[12] = tex;
                                ShaderInputs.SetUInt32(0xC1F6297F, 1);//"MasksMode"
                                break;
                            case 0xf648a067://tintpalettesampler
                                tex.Sampler = TextureSampler.PointWrap;
                                Textures[13] = tex;
                                break;

                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat4(0x7CB163F5, new Vector4(parm.Vector.X));//"BumpScales"
                            break;
                        case 0xbcf48c51://"materialwetnessmultiplier"
                        case 0xad4c52e0://"bumpselfshadowamount"
                        case 0xf418334f://"specularintensitymult"
                        case 0x87744680://"specularfalloffmult"
                        case 0x4620a35d://"usetessellation"
                        case 0xbc710e59://"heightbias3"
                        case 0x5b99b862://"heightscale3"
                        case 0xc95fa836://"heightbias2"
                        case 0x81de04ea://"heightscale2"
                        case 0x30e17734://"heightbias1"
                        case 0x7128637f://"heightscale1"
                        case 0x2010d597://"heightbias0"
                        case 0xa751cfd1://"heightscale0"
                        case 0x0e710045://"parallaxselfshadowamount"
                        case 0xf8a5b0da://"specintensityadjust"
                        case 0x3f1564c7://"specularintensitymultspecmap"
                        case 0x0d89b4ab://"specfalloffadjust"
                        case 0xa3d8627a://"specularfalloffmultspecmap"
                        case 0x32dd9ff5://"wetnessmultiplier"
                        case 0xfdd796cf://"tintpaletteselector"
                            break;
                        default:
                            break;
                    }
                }
            }
        }
        private void SetupGrassShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 2.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
            ShaderInputs.SetUInt32(0x2905BED7, 1); //"ColourTintMode"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            if (s.Name == 0x10d73576)//"grass_batch"
            {
                ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
                ShaderInputs.SetUInt32(0x65DD2E63, 1); //"MeshWindMode"  //grass wind mode
                ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                ShaderInputs.SetFloat(0xB52CC88F, BoundingBox.Size.Z); //"MeshWindHeight"
                Textures = new Texture[5];
                Textures[3] = Noise.Perm;
            }
            else
            {
                Textures = new Texture[3];
            }
            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            case 0xF1FE2B71://diffusesampler
                                Textures[0] = tex;
                                break;


                            //fur:
                            case 0x46B7C64F://bumpsampler
                                ShaderInputs.SetUInt32(0x2905BED7, 0); //"ColourTintMode" //TOTAL HACK to turn off tinting for grass fur
                                Textures[1] = tex;
                                break;
                            case 0x608799C6://specsampler
                                Textures[2] = tex;
                                break;
                            case 0x65e15377://comboheightsamplerfur01
                            case 0xaea56292://comboheightsamplerfur23
                            case 0x958eb755://comboheightsamplerfur45
                            case 0x533d9fb8://comboheightsamplerfur67
                            case 0xbd772afa://stipplesampler
                            case 0xe23133b8://furmasksampler
                            case 0xaf9c8381://diffusehfsampler
                                break;
                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        case 0x38ee77ab://"galphatocoveragescale"
                            ShaderInputs.SetFloat(0x4D52C5FF, parm.Vector.X); //"AlphaScale"
                            break;
                        case 0x4d15c563://"shadowfalloff"
                        case 0x38a2f7f5://"alphatest"
                        case 0x377ec8ce://"alphascale"
                        case 0xe557c30e://"_fakedgrassnormal"
                        case 0xbc242376://"umovementparams"
                        case 0xfd3ddac7://"fadealphalod2distfar0"
                        case 0x4d2367d1://"fadealphalod2dist"
                        case 0xd4623cc4://"fadealphalod1dist"
                        case 0xd8d5c09f://"fadealphadistumtimer"
                        case 0xba8b599e://"_vecvehcoll3r"
                        case 0x776c535d://"_vecvehcoll3m"
                        case 0x948b8da3://"_vecvehcoll3b"
                        case 0xd0d40bc7://"_vecvehcoll2r"
                        case 0x11d10dc0://"_vecvehcoll2m"
                        case 0x5bf6a1f2://"_vecvehcoll2b"
                        case 0x6da7468f://"_vecvehcoll1r"
                        case 0xde702857://"_vecvehcoll1m"
                        case 0xc6f87968://"_vecvehcoll1b"
                        case 0xdb24a724://"_vecvehcoll0r"
                        case 0x7a7965cf://"_vecvehcoll0m"
                        case 0xcd3d0b51://"_vecvehcoll0b"
                        case 0x499e4a30://"_veccollparams"
                        case 0x83ecbf37://"_dimensionlod2"
                        case 0x7a349c20://"vecplayerpos"
                        case 0xe7e830c1://"veccamerapos"
                        case 0xbce6048d://"groundcolor"
                        case 0x51178072://"plantcolor"
                        case 0x045667b9://"matgrasstransform"
                            break;

                        //fur:
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat(0xDF918855, parm.Vector.X);//"BumpScale"
                            break;
                        case 0x2a670f69://"furshadow47"
                        case 0x41d91335://"furshadow03"
                        case 0xff245382://"furalphaclip47"
                        case 0x114d742c://"furalphaclip03"
                        case 0xf6dfe913://"furalphadistance"
                        case 0x3582987d://"furuvscales"
                        case 0x42ebbdcf://"furlayerparams"
                        case 0x4620a35d://"usetessellation"
                        case 0x32dd9ff5://"wetnessmultiplier"
                        case 0xff11711d://"specmapintmask"
                        case 0xf418334f://"specularintensitymult"
                        case 0x87744680://"specularfalloffmult"
                        case 0x27b9b2fa://"specularfresnel"
                            break;

                        //batch:
                        case 0x407f8395://"glodfadetilescale"
                        case 0x9eb9f4b4://"glodfadepower"
                        case 0xc28f4fc7://"glodfaderange"
                        case 0x742c34cb://"glodfadestartdist"
                        case 0x92e7d306://?
                        case 0x8409a33a://"galphatest"
                        case 0x9827b3ed://"gwindbendscalevar"
                        case 0x2a4b9dc7://"gwindbendingglobals"
                        case 0xfd3d498c://"gscalerange"
                        case 0xa186f243://"vecbatchaabbdelta"
                        case 0x5d82554d://"vecbatchaabbmin"
                            break;

                        default:
                            break;
                    }
                }
            }
        }
        private void SetupTreesShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 2.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"
            //ShaderInputs.SetUInt32(0x26E8F6BB, 1); //"NormalDoubleSided"  //flip normals if they are facing away from the camera

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[5];
            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            case 0xF1FE2B71://diffusesampler
                                Textures[0] = tex;
                                break;
                            case 0x46B7C64F://bumpsampler
                                Textures[1] = tex;
                                break;
                            case 0x608799C6://specsampler
                                Textures[2] = tex;
                                break;
                            case 0xf648a067://"tintpalettesampler"
                                tex.Sampler = TextureSampler.PointWrap;
                                Textures[4] = tex;
                                ShaderInputs.SetUInt32(0x2905BED7, 1);//"ColourTintMode"
                                break;
                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        case 0xf6712b81://"bumpiness"
                            ShaderInputs.SetFloat(0xDF918855, parm.Vector.X);//"BumpScale"
                            break;
                        case 0x377ec8ce://"alphascale"
                            ShaderInputs.SetFloat(0x4D52C5FF, parm.Vector.X); //"AlphaScale"
                            break;
                        case 0x4d15c563://"shadowfalloff"
                        case 0x38a2f7f5://"alphatest"
                        case 0x6db8e46f://"selfshadowing"
                        case 0xe0d28d44://"usetreenormals"
                        case 0x0c6fa156://"windglobalparams"
                        case 0x21ffda1a://"umglobalparams"
                        case 0xff11711d://"specmapintmask"
                        case 0xf418334f://"specularintensitymult"
                        case 0x87744680://"specularfalloffmult"
                        case 0x27b9b2fa://"specularfresnel"
                        case 0xfdd796cf://"tintpaletteselector"
                            break;

                        case 0x41e69fbe://"treelod2normal"
                        case 0x744e7500://"treelod2params"
                            break;

                        default:
                            break;
                    }
                }
            }


            switch (s.Name)
            {
                case 0xa157712e://"trees_lod"
                case 0x646a7334://"trees_lod_tnt"
                    break;
                case 0x5791780f://"trees"
                case 0x78b69914://"trees_tnt"
                case 0xe31afeb8://"trees_normal"
                case 0x970ad6ac://"trees_normal_spec"
                case 0x0aa15ef3://"trees_normal_diffspec"
                case 0x2e42b9e2://"trees_normal_spec_tnt"
                case 0x4fa7bbcd://"trees_normal_diffspec_tnt"
                case 0xb60ae4d9://"trees_shadow_proxy"
                //case 0x6fc19de0://"trees_lod2" //this probably needs its own billboard shader
                    ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
                    ShaderInputs.SetUInt32(0x65DD2E63, 5); //"MeshWindMode"  //gtav wind mode
                    ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                    ShaderInputs.SetFloat(0xB52CC88F, MathF.Max(MathF.Max(BoundingBox.Maximum.Z, BoundingBox.Size.Z) * 3, 5)); //"MeshWindHeight"
                    Textures[3] = Noise.Perm;
                    break;
            }

        }
        private void SetupSkyShader(Rsc7ShaderFX s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 1); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            Textures = new Texture[3];

            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 0)
                {
                    var tex = parm.Texture;
                    if (tex != null)
                    {
                        switch (parm.Hash)
                        {
                            //sky_system
                            case 0xcc5c77fc://perlinsampler
                            case 0x3344cee3://highdetailsampler
                            case 0xf745c599://starfieldsampler
                            case 0x5b709d2a://moonsampler
                                break;

                            //clouds
                            case 0x8ac11cb0://normalsampler
                                Textures[1] = tex;
                                break;
                            case 0xe43044d6://densitysampler
                            case 0x874fd28b://detaildensitysampler
                            case 0xad1518e5://detailnormalsampler
                            case 0x9a35e36c://detaildensity2sampler
                            case 0x77755b8f://detailnormal2sampler
                                break;

                            default:
                                break;
                        }
                    }
                }
                else
                {

                    switch (parm.Hash)
                    {
                        #region sky_system
                        case 0x229f9d0f://"debugcloudsparams"
                        case 0x723da98d://"noisephase"
                        case 0xe15c7aa5://"noisedensityoffset"
                        case 0x3aaba477://"noisesoftness"
                        case 0x0b37698b://"noisethreshold"
                        case 0xf98cbcea://"noisescale"
                        case 0x514fb02f://"noisefrequency"
                        case 0x83f07e59://"mooncolor"
                        case 0xbcc436dc://"lunarcycle"
                        case 0x8b9afb5d://"moonintensity"
                        case 0x077058ae://"moonposition"
                        case 0xcfb33aca://"moondirection"
                        case 0x66915a48://"starfieldintensity"
                        case 0xf04c79fb://"speedconstants"
                        case 0x1808cc54://"horizonlevel"
                        case 0x4647a8ee://"effectsconstants"
                        case 0x67cb6062://"smallcloudcolorhdr"
                        case 0x16748424://"smallcloudconstants"
                        case 0x6e30e7c0://"cloudconstants2"
                        case 0x5bf7434d://"cloudconstants1"
                        case 0x81d5c15e://"clouddetailconstants"
                        case 0xdb7313bf://"cloudshadowminusbasecolourtimesshadowstrength"
                        case 0xb9fa3b61://"cloudmidcolour"
                        case 0x0c5efad9://"cloudbaseminusmidcolour"
                        case 0xafd624bf://"sunposition"
                        case 0x9b6972ea://"sundirection"
                        case 0x5c32aa8b://"sunconstants"
                        case 0x405e1a56://"sundisccolorhdr"
                        case 0x3e8d0382://"suncolorhdr"
                        case 0x3522fd1f://"suncolor"
                        case 0xf68abdaa://"hdrintensity"
                        case 0x77886744://"skyplaneparams"
                        case 0xd524e91a://"skyplanecolor"
                        case 0x002ac014://"zenithconstants"
                        case 0xb4592d88://"zenithtransitioncolor"
                        case 0x523f5189://"zenithcolor"
                        case 0xa4cc5a5b://"azimuthtransitionposition"
                        case 0x9f26ba95://"azimuthtransitioncolor"
                        case 0x6fb9487f://"azimuthwestcolor"
                        case 0x3e478b00://"azimutheastcolor"
                            break;
                        #endregion
                        #region clouds
                        case 0x652f6472://"cloudlayeranimscale3"
                        case 0xad26745f://"cloudlayeranimscale2"
                        case 0xa0e05bd3://"cloudlayeranimscale1"
                        case 0xe885f554://"gsoftparticlerange"
                        case 0x86b1e21a://"grescaleuv3"
                        case 0x7a00c8b8://"grescaleuv2"
                        case 0x2b2aab0d://"grescaleuv1"
                        case 0xd13d7466://"guvoffset3"
                        case 0x8aa2672d://"guvoffset2"
                        case 0x98e703ba://"guvoffset1"
                        case 0x07c150ef://"gcamerapos"
                        case 0x52bd00bc://"gcloudviewproj"
                        case 0xc4b23e96://"guvoffset"
                        case 0xccf657aa://"ganimblendweights"
                        case 0x2badee99://"ganimsculpt"
                        case 0xf82166c9://"ganimcombine"
                        case 0x95d12386://"gnearfarqmult"
                        case 0x31ab9738://"gwraplighting_msaaref"
                        case 0x17b7ac6e://"gscalediffusefillambient"
                        case 0x89363bdc://"gpiercinglightpower_strength_normalstrength_thickness"
                        case 0x3ad81b66://"gscatterg_gsquared_phasemult_scale"
                        case 0xb56dd95a://"gdensityshiftscale"
                        case 0xc3d07779://"gbouncecolor"
                        case 0x952d996b://"gambientcolor"
                        case 0xc7a732a6://"gcloudcolor"
                        case 0xb33e5862://"gsuncolor"
                        case 0x77c59bbb://"gsundirection"
                        case 0xc01dbb19://"gwestcolor"
                        case 0x8b08cbb2://"geastminuswestcolor"
                        case 0xc66b7df1://"gskycolor"
                            break;
                        #endregion

                        default:
                            break;
                    }
                }
            }
        }
        private void SetupPedShader(Rsc7ShaderFX s)
        {
            SetupDefaultShader(s);

            if (s == null) return;
            var parms = s.ParametersList.Item?.Parameters;
            if (parms == null) return;
            bool isHair = false;
            switch (s.Name)
            {
                case 0x4221fa89://"ped_hair_spiked"
                //case 0x934fa33f://"ped_hair_cutout_alpha"
                    isHair = true;
                    break;
                //case 0x34d90761://"ped"
                //case 0x297b46e9://"ped_default"
                //case 0x66d4abf7://"ped_fur"
                //case 0x603f1257://"ped_wrinkle"
                //case 0xcfdc0d22://"ped_decal"
                //case 0x44789aa6://"ped_alpha"
                //case 0x1e2ec776://"ped_cloth"
                //case 0x6d77de1b://"ped_decal_exp"
                //case 0xdb41829e://"ped_enveff"
                //case 0x117e38ad://"ped_default_enveff"
                //case 0x512410f2://"ped_wrinkle_cs"
                //case 0xccdf1b33://"ped_decal_nodiff"
                //case 0x936879cc://"ped_default_cloth"
                //case 0x846c045e://"ped_wrinkle_cloth"
                //case 0xa91dbbce://"ped_palette"
                //case 0x1c92a859://"ped_default_palette"
                //case 0x4c10b625://"ped_decal_decoration"
                //case 0x9baf37fa://"ped_nopeddamagedecals"
                //case 0x243d02ae://"ped_default_mp"
                //case 0x83fb2c58://"ped_wrinkle_enveff"
                //case 0x9bbed9d0://"ped_wrinkle_cloth_enveff"
                //case 0xaa0cc812://"ped_cloth_enveff"
                //case 0x6f83f1e2://"ped_emissive"
                //    break;
                default:
                    break;
            }
            var sfresnel = 0.96f;
            var sintensitymult = 0.3f;
            var sfalloffmult = 50.0f;
            var sintmask = 1.0f;
            for (int p = 0; p < parms.Length; p++)
            {
                var parm = parms[p];
                if (parm.DataType == 1)
                {
                    switch (parm.Hash)
                    {
                        case 0x27b9b2fa://"specularfresnel"         //~0.3-1, low for metals, ~0.96 for nonmetals
                            sfresnel = parm.Vector.X;
                            break;
                        case 0xf418334f://"specularintensitymult"   //0-1, final multiplier?
                            sintensitymult = parm.Vector.X;
                            break;
                        case 0x87744680://"specularfalloffmult"     //10-150+?, higher is shinier
                            sfalloffmult = parm.Vector.X;
                            break;
                        case 0xff11711d://"specmapintmask"          //always 1?
                            sintmask = parm.Vector.X;
                            break;
                        case 0x6063ce32://"ordernumber"
                            if (isHair && (parm.Vector.X > 0)) Enabled = false;//DISABLE MESSED UP BAD HAIR UNTIL SHADER FIX
                            break;
                        case 0x1a06bf4b://"envefffatthickness"
                        case 0xee2fc969://"stubblecontrol"
                        case 0xcff5eadf://"furbendparams"
                        case 0x1a6b71d3://"furglobalparams"
                        case 0x947c2a14://"furattencoef"
                        case 0xf0017cb5://"furaoblend"
                        case 0x7f644b1b://"furstiffness"
                        case 0xb85f80b0://"furselfshadowmin"
                        case 0x3c20327a://"furnoiseuvscale"
                        case 0x553e1d35://"furlength"
                        case 0x0f21cc6b://"furmaxlayers"
                        case 0xb3485fe4://"furminlayers"
                        case 0x15a413a7://"anisotropicalphabias"
                        case 0xcefe3244://"specularnoisemapuvscalefactor"
                        case 0x63c2fc31://"anisotropicspecularcolour"
                        case 0x1dccadc4://"anisotropicspecularexponent"
                        case 0x17f0c457://"anisotropicspecularintensity"
                        case 0x21ffda1a://"umglobalparams"
                        case 0xf6712b81://"bumpiness"
                        case 0xb51e2e8f://"detailsettings"
                        case 0x5eebed48://"emissivemultiplier"
                            break;
                        default:
                            break;
                    }
                }
            }

            //TODO: try fix skin PBR params..
            var metal = FloatUtil.Saturate(sintensitymult * (1.0f - ((sfresnel - 0.1f) / 0.86f)));
            var smooth = 0.0f;
            var mult = FloatUtil.Saturate(sintensitymult * 0.75f);
            ShaderInputs.SetFloat(0xDA9702A9, metal);//"MeshMetallicity"
            ShaderInputs.SetFloat(0x92176B1A, smooth);//"MeshSmoothness"
            ShaderInputs.SetFloat(0x57C22E45, mult);//"MeshParamsMult"

        }

        public override string ToString()
        {
            return VertexCount.ToString() + " verts, " + (ShaderRef?.ToString() ?? "NULL SHADER)");
        }
    }



    [TC(typeof(EXP))] public class Rsc7IndexBuffer : Rsc7BlockBase
    {
        public override ulong BlockLength => 96;
        public ulong VFT { get; set; } = 0x14061D158;
        public uint IndicesCount { get; set; }
        public uint Unknown_Ch; // 0x00000000
        public Rsc7RawArr<ushort> Indices { get; set; }
        public ulong Unknown_18h; // 0x0000000000000000
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000
        public ulong Unknown_30h; // 0x0000000000000000
        public ulong Unknown_38h; // 0x0000000000000000
        public ulong Unknown_40h; // 0x0000000000000000
        public ulong Unknown_48h; // 0x0000000000000000
        public ulong Unknown_50h; // 0x0000000000000000
        public ulong Unknown_58h; // 0x0000000000000000

        public Rsc7IndexBuffer() { }
        public Rsc7IndexBuffer(ushort[] indices)
        {
            IndicesCount = (uint)(indices?.Length ?? 0);
            Indices = new(indices);
        }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            IndicesCount = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            Indices = reader.ReadRawArrPtr<ushort>();
            Unknown_18h = reader.ReadUInt64();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            Unknown_30h = reader.ReadUInt64();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();

            Indices = reader.ReadRawArrItems(Indices, IndicesCount);


            //if (Unknown_4h != 1)
            //{ }
            //if (Unknown_Ch != 0)
            //{ }
            //if (Unknown_18h != 0)
            //{ }
            //if (Unknown_20h != 0)
            //{ }
            //if (Unknown_28h != 0)
            //{ }
            //if (Unknown_30h != 0)
            //{ }
            //if (Unknown_38h != 0)
            //{ }
            //if (Unknown_40h != 0)
            //{ }
            //if (Unknown_48h != 0)
            //{ }
            //if (Unknown_50h != 0)
            //{ }
            //if (Unknown_58h != 0)
            //{ }

        }
        public override void Write(Rsc7DataWriter writer)
        {
            IndicesCount = (uint)(Indices.Items != null ? Indices.Items.Length : 0);

            writer.WriteUInt64(VFT);
            writer.WriteUInt32(IndicesCount);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteRawArrPtr(Indices);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt64(Unknown_30h);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
        }

    }
    [TC(typeof(EXP))] public class Rsc7VertexBuffer : Rsc7BlockBase
    {
        public override ulong BlockLength => 128;
        public ulong VFT { get; set; } = 0x14061D3F8;
        public ushort VertexStride { get; set; }
        public ushort Flags { get; set; } //only 0 or 1024
        public uint Unknown_Ch; // 0x00000000
        public Rsc7RawArr<byte> Data1 { get; set; }
        public uint VertexCount { get; set; }
        public uint Unknown_1Ch; // 0x00000000
        public Rsc7RawArr<byte> Data2 { get; set; }
        public ulong Unknown_28h; // 0x0000000000000000
        public Rsc7Ptr<Rsc7VertexDeclaration> Layout { get; set; }
        public ulong Unknown_38h; // 0x0000000000000000
        public ulong Unknown_40h; // 0x0000000000000000
        public ulong Unknown_48h; // 0x0000000000000000
        public ulong Unknown_50h; // 0x0000000000000000
        public ulong Unknown_58h; // 0x0000000000000000
        public ulong Unknown_60h; // 0x0000000000000000
        public ulong Unknown_68h; // 0x0000000000000000
        public ulong Unknown_70h; // 0x0000000000000000
        public ulong Unknown_78h; // 0x0000000000000000

        public Rsc7VertexBuffer() { }
        public Rsc7VertexBuffer(int vertexCount, int vertexStride, ushort flags, byte[] vertexData, VertexLayout vertexLayout, Rsc7VertexDeclarationTypes types)
        {
            VertexCount = (uint)vertexCount;
            VertexStride = (ushort)vertexStride;
            Flags = flags;
            Data1 = new(vertexData);
            Data2 = new(vertexData);
            Layout = new(new(vertexLayout, types));
        }

        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            VertexStride = reader.ReadUInt16();
            Flags = reader.ReadUInt16();
            Unknown_Ch = reader.ReadUInt32();
            Data1 = reader.ReadRawArrPtr<byte>();
            VertexCount = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            Data2 = reader.ReadRawArrPtr<byte>();
            Unknown_28h = reader.ReadUInt64();
            Layout = reader.ReadPtr<Rsc7VertexDeclaration>();
            Unknown_38h = reader.ReadUInt64();
            Unknown_40h = reader.ReadUInt64();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt64();
            Unknown_58h = reader.ReadUInt64();
            Unknown_60h = reader.ReadUInt64();
            Unknown_68h = reader.ReadUInt64();
            Unknown_70h = reader.ReadUInt64();
            Unknown_78h = reader.ReadUInt64();

            var datalen = VertexCount * VertexStride;

            Data1 = reader.ReadRawArrItems(Data1, datalen);
            Data2 = reader.ReadRawArrItems(Data2, datalen);


            if (Data1.Position != Data2.Position)
            { }

            //switch (Flags)
            //{
            //    case 0:
            //        break;
            //    case 1024://micro flag? //micro_brow_down.ydr, micro_chin_pointed.ydr
            //        break;
            //    default:
            //        break;
            //}

            //if (Unknown_4h != 1)
            //{ }
            //if (Unknown_Ch != 0)
            //{ }
            //if (Unknown_1Ch != 0)
            //{ }
            //if (Unknown_28h != 0)
            //{ }
            //if (Unknown_38h != 0)
            //{ }
            //if (Unknown_40h != 0)
            //{ }
            //if (Unknown_48h != 0)
            //{ }
            //if (Unknown_50h != 0)
            //{ }
            //if (Unknown_58h != 0)
            //{ }
            //if (Unknown_60h != 0)
            //{ }
            //if (Unknown_68h != 0)
            //{ }
            //if (Unknown_70h != 0)
            //{ }
            //if (Unknown_78h != 0)
            //{ }

        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt16(VertexStride);
            writer.WriteUInt16(Flags);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteRawArrPtr(Data1);
            writer.WriteUInt32(VertexCount);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteRawArrPtr(Data2);
            writer.WriteUInt64(Unknown_28h);
            writer.WritePtr(Layout);
            writer.WriteUInt64(Unknown_38h);
            writer.WriteUInt64(Unknown_40h);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt64(Unknown_50h);
            writer.WriteUInt64(Unknown_58h);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt64(Unknown_68h);
            writer.WriteUInt64(Unknown_70h);
            writer.WriteUInt64(Unknown_78h);
        }


        
        public override string ToString()
        {
            var cstr = "Count: " + VertexCount.ToString();
            if (Layout.Item == null) return "!NULL LAYOUT! - " + cstr;
            return "Type: " + Layout.Item.Flags.ToString() + ", " + cstr;
        }

    }
    [TC(typeof(EXP))] public class Rsc7VertexDeclaration : Rsc7BlockBase
    {
        public override ulong BlockLength => 16;

        public uint Flags { get; set; }
        public ushort Stride { get; set; }
        public byte Unknown_6h { get; set; }//0
        public byte Count { get; set; }
        public Rsc7VertexDeclarationTypes Types { get; set; }


        public Rsc7VertexDeclaration() { }
        public Rsc7VertexDeclaration(VertexLayout engineLayout, Rsc7VertexDeclarationTypes types)
        {
            //Stride = (ushort)engineLayout.Stride;
            Types = types;

            var flagidx = 0;
            var formats = engineLayout.Formats;
            var semantics = engineLayout.Semantics;
            var flags = 0u;
            for (int i = 0; i < 16; i++)
            {
                var f = (VertexElementFormat)((formats >> (i * 4)) & 0xF);
                if (f == VertexElementFormat.None) break;
                var t = GetFileComponentType(f);
                if (t == Rsc7VertexComponentType.Nothing) break;
                var u = GetFileElementSemanticIndex((int)((semantics >> (i * 4)) & 7));
                if (i > 0) flagidx++;
                if (flagidx < u) flagidx = u;
                for (var n = flagidx; n < 16; n++)
                {
                    var typetest = (Rsc7VertexComponentType)((((ulong)types) >> (n * 4)) & 0xF);
                    if (typetest == t)
                    {
                        flagidx = n;
                        break;
                    }
                }
                flags += (1u << flagidx);
            }
            Flags = flags;


            UpdateCountAndStride();
            
            if (Stride != engineLayout.Stride)
            { }//sanity check
            var test = GetEngineLayout();
            if (test.Formats != engineLayout.Formats)
            { }//sanity check
            if (test.Semantics != engineLayout.Semantics)
            { }//sanity check
        }

        public override void Read(Rsc7DataReader reader)
        {
            Flags = reader.ReadUInt32();
            Stride = reader.ReadUInt16();
            Unknown_6h = reader.ReadByte();
            Count = reader.ReadByte();
            Types = (Rsc7VertexDeclarationTypes)reader.ReadUInt64();

            ////just testing!
            //UpdateCountAndStride();
            //if (Unknown_6h != 0)
            //{ }//no hit

        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(Flags);
            writer.WriteUInt16(Stride);
            writer.WriteByte(Unknown_6h);
            writer.WriteByte(Count);
            writer.WriteUInt64((ulong)Types);
        }

        public Rsc7VertexComponentType GetComponentType(int index)
        {
            //index is the flags bit index
            return (Rsc7VertexComponentType)(((ulong)Types >> (index * 4)) & 0x0000000F);
        }

        public void UpdateCountAndStride()
        {
            var cnt = 0;
            var str = 0;
            for (int k = 0; k < 16; k++)
            {
                if (((Flags >> k) & 0x1) == 1)
                {
                    var componentType = GetComponentType(k);
                    str += Rsc7VertexComponentTypes.GetSizeInBytes(componentType);
                    cnt++;
                }
            }

            ////just testing
            //if (Count != cnt)
            //{ }//no hit
            //if (Stride != str)
            //{ }//no hit

            Count = (byte)cnt;
            Stride = (ushort)str;
        }

        public VertexLayout GetEngineLayout()
        {
            ulong formats = 0;
            ulong semantics = 0;
            int eidx = 0;
            var types = (ulong)Types;
            for (int i = 0; i < 16; i++)
            {
                if (((Flags >> i) & 1) == 1)
                {
                    var t = (Rsc7VertexComponentType)((types >> (i * 4)) & 0xF);
                    var efmt = GetEngineElementFormat(t);
                    var esem = GetEngineElementSemantic(i);
                    var o4 = eidx * 4;
                    formats += (((ulong)efmt) << o4);
                    semantics += (((ulong)esem) << o4);
                    eidx++;
                }
            }

            var vl = new VertexLayout(formats, semantics);

            return vl;
        }
        private static VertexElementFormat GetEngineElementFormat(Rsc7VertexComponentType t)
        {
            switch (t)
            {
                case Rsc7VertexComponentType.Half2: return VertexElementFormat.Half2;
                case Rsc7VertexComponentType.Float: return VertexElementFormat.Float;
                case Rsc7VertexComponentType.Half4: return VertexElementFormat.Half4;
                case Rsc7VertexComponentType.FloatUnk: return VertexElementFormat.Float;
                case Rsc7VertexComponentType.Float2: return VertexElementFormat.Float2;
                case Rsc7VertexComponentType.Float3: return VertexElementFormat.Float3;
                case Rsc7VertexComponentType.Float4: return VertexElementFormat.Float4;
                case Rsc7VertexComponentType.UByte4: return VertexElementFormat.UByte4;
                case Rsc7VertexComponentType.Colour: return VertexElementFormat.Colour;
                case Rsc7VertexComponentType.Dec3N: return VertexElementFormat.Dec3N;
                default: 
                    return VertexElementFormat.None;
            }
        }
        private static byte GetEngineElementSemantic(int i)
        {
            switch (i)
            {
                default:
                case 0: return 0; //"POSITION"
                case 1: return 1; //"BLENDWEIGHTS"
                case 2: return 2; //"BLENDINDICES"
                case 3: return 3; //"NORMAL"
                case 4:
                case 5: return 4; //"COLOR"
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                case 11:
                case 12:
                case 13: return 5; //"TEXCOORD"
                case 14: return 6; //"TANGENT"
                case 15: return 7; //"BINORMAL"
            }
            /*
            private static string[] CodeXSemanticNames =
            {
                0:"POSITION",
                1:"BLENDWEIGHTS",
                2:"BLENDINDICES",
                3:"NORMAL",
                4:"COLOR",
                5:"TEXCOORD",
                6:"TANGENT",
                7:"BINORMAL",
            };
            private static string[] RageSemanticNames =
            {
                Position = 0,
                BlendWeights = 1,
                BlendIndices = 2,
                Normal = 3,
                Colour0 = 4,
                Colour1 = 5,
                TexCoord0 = 6,
                TexCoord1 = 7,
                TexCoord2 = 8,
                TexCoord3 = 9,
                TexCoord4 = 10,
                TexCoord5 = 11,
                TexCoord6 = 12,
                TexCoord7 = 13,
                Tangent = 14,
                Binormal = 15,
            };
             */
        }
        private static int GetFileElementSemanticIndex(int s)
        {
            //convert engine semantic index into file format minimum element index (reverse of above)
            switch (s)
            {
                default:
                case 0: return 0;//"POSITION"
                case 1: return 1; //"BLENDWEIGHTS"
                case 2: return 2; //"BLENDINDICES"
                case 3: return 3; //"NORMAL"
                case 4: return 5; //"COLOR"
                case 5: return 13; //"TEXCOORD"
                case 6: return 14; //"TANGENT"
                case 7: return 15; //"BINORMAL"
            }
        }

        private static Rsc7VertexComponentType GetFileComponentType(VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.Half2: return Rsc7VertexComponentType.Half2;
                case VertexElementFormat.Float: return Rsc7VertexComponentType.Float;
                case VertexElementFormat.Half4: return Rsc7VertexComponentType.Half4;
                case VertexElementFormat.Float2: return Rsc7VertexComponentType.Float2;
                case VertexElementFormat.Float3: return Rsc7VertexComponentType.Float3;
                case VertexElementFormat.Float4: return Rsc7VertexComponentType.Float4;
                case VertexElementFormat.UByte4: return Rsc7VertexComponentType.UByte4;
                case VertexElementFormat.Colour: return Rsc7VertexComponentType.Colour;
                case VertexElementFormat.Dec3N: return Rsc7VertexComponentType.Dec3N;
                default: return Rsc7VertexComponentType.Nothing;
            }
        }

        public override string ToString()
        {
            return Stride.ToString() + ": " + Count.ToString() + ": " + Flags.ToString() + ": " + Types.ToString(); 
        }
    }
    public enum Rsc7VertexDeclarationTypes : ulong
    {
        GTAV1 = 0x7755555555996996, // GTAV - used by most drawables
        GTAV2 = 0x030000000199A006, // GTAV - used on cloth?
        GTAV3 = 0x0300000001996006, // GTAV - used on cloth?
        GTAV4 = 0x7655555555996996, // GTAV - used by FragGlassWindow

        //Types4 = 0x0000000007097007, // Max Payne 3
        //Types5 = 0x0700000007097977, // Max Payne 3
        //Types6 = 0x0700000007997977, // Max Payne 3
        //Types7 = 0x0700007777097977, // Max Payne 3
        //Types8 = 0x0700007777997977, // Max Payne 3
    }
    public enum Rsc7VertexComponentType : byte
    {
        Nothing = 0,
        Half2 = 1,
        Float = 2,
        Half4 = 3,
        FloatUnk = 4,
        Float2 = 5,
        Float3 = 6,
        Float4 = 7,
        UByte4 = 8,
        Colour = 9,
        Dec3N = 10,
        Unk1 = 11,
        Unk2 = 12,
        Unk3 = 13,
        Unk4 = 14,
        Unk5 = 15,
    }
    public static class Rsc7VertexComponentTypes
    {
        public static int GetSizeInBytes(Rsc7VertexComponentType type)
        {
            switch (type)
            {
                case Rsc7VertexComponentType.Nothing: return 0;
                case Rsc7VertexComponentType.Half2: return 4;
                case Rsc7VertexComponentType.Float: return 4;
                case Rsc7VertexComponentType.Half4: return 8;
                case Rsc7VertexComponentType.FloatUnk: return 0;
                case Rsc7VertexComponentType.Float2: return 8;
                case Rsc7VertexComponentType.Float3: return 12;
                case Rsc7VertexComponentType.Float4: return 16;
                case Rsc7VertexComponentType.UByte4: return 4;
                case Rsc7VertexComponentType.Colour: return 4;
                case Rsc7VertexComponentType.Dec3N: return 4;
                default: return 0;
            }
        }
        public static int GetComponentCount(Rsc7VertexComponentType type)
        {
            switch (type)
            {
                case Rsc7VertexComponentType.Nothing: return 0;
                case Rsc7VertexComponentType.Half2: return 2;
                case Rsc7VertexComponentType.Float: return 1;
                case Rsc7VertexComponentType.Half4: return 4;
                case Rsc7VertexComponentType.FloatUnk: return 0;
                case Rsc7VertexComponentType.Float2: return 2;
                case Rsc7VertexComponentType.Float3: return 3;
                case Rsc7VertexComponentType.Float4: return 4;
                case Rsc7VertexComponentType.UByte4: return 4;
                case Rsc7VertexComponentType.Colour: return 4;
                case Rsc7VertexComponentType.Dec3N: return 3;
                default: return 0;
            }
        }
    }



    [TC(typeof(EXP))] public class Rsc7ShaderGroup : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; } = 0x1406137F0;
        public Rsc7Ptr<Rsc7TextureDictionary> TextureDictionary { get; set; }
        public Rsc7PtrArr<Rsc7ShaderFX> Shaders { get; set; }
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000
        public uint ShaderGroupBlocksSize { get; set; }
        public uint Unknown_34h; // 0x00000000
        public ulong Unknown_38h; // 0x0000000000000000

        public int TotalParameters
        {
            get
            {
                int c = 0;
                var items = Shaders.Items;
                if (items != null)
                {
                    foreach (var s in items)
                    {
                        c += s.ParameterCount;
                    }
                }
                return c;
            }
        }


        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            TextureDictionary = reader.ReadPtr<Rsc7TextureDictionary>();
            Shaders = reader.ReadPtrArr<Rsc7ShaderFX>();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            ShaderGroupBlocksSize = reader.ReadUInt32();
            Unknown_34h = reader.ReadUInt32();
            Unknown_38h = reader.ReadUInt64();


            #region RESEARCH
            //var cnt = 8 + ((ShadersCount1 > 0) ? ShadersCount1-1 : 0) * 3;
            //if (cnt != Unknown_30h)
            //{ }

            //if (Unknown_4h != 1)
            //{ }
            //if (Unknown_1Ch != 0)
            //{ }
            //if (Unknown_20h != 0)
            //{ }
            //if (Unknown_28h != 0)
            //{ }
            //if (Unknown_34h != 0)
            //{ }
            //if (Unknown_38h != 0)
            //{ }
            #endregion
        }
        public override void Write(Rsc7DataWriter writer)
        {

            // In vanilla files this includes the size of the Shaders array, ShaderFX blocks and, sometimes,
            // ShaderParametersBlocks since they are placed contiguously after the ShaderGroup in the file.
            // But CW doesn't always do this so we only include the ShaderGroup size.
            ShaderGroupBlocksSize = (uint)BlockLength / 16;

            writer.WriteUInt64(VFT);
            writer.WritePtr(TextureDictionary);
            writer.WritePtrArr(Shaders);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt32(ShaderGroupBlocksSize);
            writer.WriteUInt32(Unknown_34h);
            writer.WriteUInt64(Unknown_38h);
        }

        public void Read(MetaNodeReader reader)
        {
            TextureDictionary = new(reader.ReadNode<Rsc7TextureDictionary>("TextureDictionary"));
            Shaders = new(reader.ReadNodeArray<Rsc7ShaderFX>("Shaders"));

            //replace textures in shader params with embedded ones if they were imported
            if ((TextureDictionary.Item != null) && (Shaders.Items != null))
            {
                var td = new Dictionary<JenkHash, Rsc7Texture>();
                var txd = TextureDictionary.Item;
                var ths = txd.Hashes.Items;
                var txs = txd.Textures.Items;
                var imax = Math.Min(txs?.Length ?? 0, ths?.Length ?? 0);
                for (int i = 0; i < imax; i++) td[ths[i]] = txs[i];
                foreach (var shader in Shaders.Items)
                {
                    var sps = shader.ParametersList.Item?.Parameters;
                    if (sps == null) continue;
                    foreach (var sp in sps)
                    {
                        if (sp.Texture == null) continue;
                        var th = new JenkHash(sp.Texture.Name?.ToLowerInvariant());
                        if (th == 0) continue;
                        if (td.TryGetValue(th, out var tex))
                        {
                            sp.Texture = tex;
                        }
                    }
                }
            }
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNode("TextureDictionary", TextureDictionary.Item);
            writer.WriteNodeArray("Shaders", Shaders.Items);
        }
    }
    [TC(typeof(EXP))] public class Rsc7ShaderFX : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 48;
        public Rsc7Ptr<Rsc7ShaderParametersBlock> ParametersList { get; set; }
        public JenkHash Name { get; set; } //decal_emissive_only, emissive, spec
        public uint Unknown_Ch; // 0x00000000
        public byte ParameterCount { get; set; }
        public byte RenderBucket { get; set; } // 2, 0, 
        public ushort Unknown_12h { get; set; } = 32768; // 32768    HasComment?
        public ushort ParameterSize { get; set; } //112, 208, 320    (with 16h) 10485872, 17826000, 26214720
        public ushort ParameterDataSize { get; set; } //160, 272, 400 
        public JenkHash FileName { get; set; } //decal_emissive_only.sps, emissive.sps, spec.sps
        public uint Unknown_1Ch; // 0x00000000
        public uint RenderBucketMask { get; set; } //65284, 65281  DrawBucketMask?   (1<<bucket) | 0xFF00
        public ushort Unknown_24h; // 0x0000
        public byte Unknown_26h; // 0x00
        public byte TextureParametersCount { get; set; }
        public ulong Unknown_28h; // 0x0000000000000000

        public override void Read(Rsc7DataReader reader)
        {
            ParametersList = reader.ReadPtrPtr<Rsc7ShaderParametersBlock>();
            Name = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            ParameterCount = reader.ReadByte();
            RenderBucket = reader.ReadByte();
            Unknown_12h = reader.ReadUInt16();
            ParameterSize = reader.ReadUInt16();
            ParameterDataSize = reader.ReadUInt16();
            FileName = reader.ReadUInt32();
            Unknown_1Ch = reader.ReadUInt32();
            RenderBucketMask = reader.ReadUInt32();
            Unknown_24h = reader.ReadUInt16();
            Unknown_26h = reader.ReadByte();
            TextureParametersCount = reader.ReadByte();
            Unknown_28h = reader.ReadUInt64();

            ParametersList = reader.ReadPtrItem(ParametersList, (_) => new Rsc7ShaderParametersBlock(this, ParameterCount));


            #region RESEARCH
            //// just testing...
            //if (Unknown_12h != 32768)
            //{
            //    if (Unknown_12h != 0)//des_aquaduct_root, rig_root_skin.... destructions?
            //    { }//no hit
            //}
            //if (RenderBucketMask != ((1 << RenderBucket) | 0xFF00))
            //{ }//no hit
            //if (ParameterSize != ParametersList?.ParametersSize)
            //{ }//no hit
            ////if (ParameterDataSize != ParametersList?.ParametersDataSize)
            //{
            //    var diff = ParameterDataSize - (ParametersList?.BlockLength ?? 0);
            //    switch (diff)
            //    {
            //        case 32:
            //        case 36:
            //        case 40:
            //        case 44:
            //            break;
            //        default:
            //            break;//no hit
            //    }
            //}
            //if (Unknown_24h != 0)
            //{ }//no hit
            //if (Unknown_26h != 0)
            //{ }//no hit
            //if (Unknown_Ch != 0)
            //{ }//no hit
            //if (Unknown_1Ch != 0)
            //{ }//no hit
            //if (Unknown_28h != 0)
            //{ }//no hit
            #endregion
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WritePtr(ParametersList);
            writer.WriteUInt32(Name);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteByte(ParameterCount);
            writer.WriteByte(RenderBucket);
            writer.WriteUInt16(Unknown_12h);
            writer.WriteUInt16(ParameterSize);
            writer.WriteUInt16(ParameterDataSize);
            writer.WriteUInt32(FileName);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteUInt32(RenderBucketMask);
            writer.WriteUInt16(Unknown_24h);
            writer.WriteByte(Unknown_26h);
            writer.WriteByte(TextureParametersCount);
            writer.WriteUInt64(Unknown_28h);
        }

        public void Read(MetaNodeReader reader)
        {
            Name = reader.ReadJenkHash("Name");
            FileName = reader.ReadJenkHash("FileName");
            RenderBucket = reader.ReadByte("RenderBucket");
            RenderBucketMask = ((1u << RenderBucket) | 0xFF00u);
            ParametersList = new(new(reader.ReadNodeArray<Rsc7ShaderParameter>("Parameters")));
            ParametersList.Item.Owner = this;//probably not needed?
            ParameterCount = (byte)ParametersList.Item.Count;
            ParameterSize = ParametersList.Item.ParametersSize;
            ParameterDataSize = ParametersList.Item.ParametersDataSize;//is it right?
            TextureParametersCount = ParametersList.Item.TextureParamsCount;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteJenkHash("Name", Name);
            writer.WriteJenkHash("FileName", FileName);
            writer.WriteByte("RenderBucket", RenderBucket);
            writer.WriteNodeArray("Parameters", ParametersList.Item?.Parameters);
        }


        public override string ToString()
        {
            return Name.ToString() + " (" + FileName.ToString() + ")";
        }
    }
    [TC(typeof(EXP))] public class Rsc7ShaderParameter : MetaNode
    {
        public byte DataType { get; set; } //0: texture, 1: vector4
        public byte Unknown_1h { get; set; }
        public ushort Unknown_2h; // 0x0000
        public uint Unknown_4h; // 0x00000000
        public ulong DataPointer { get; set; }

        public JenkHash Hash { get; set; }
        public Rsc7TextureBase Texture { get; set; }
        public Vector4 Vector { get; set; }
        public Vector4[] Array { get; set; }

        public void Read(Rsc7DataReader reader)
        {
            DataType = reader.ReadByte();
            Unknown_1h = reader.ReadByte();
            Unknown_2h = reader.ReadUInt16();
            Unknown_4h = reader.ReadUInt32();
            DataPointer = reader.ReadUInt64();
        }
        public void Write(Rsc7DataWriter writer, Rsc7ShaderParametersBlock owner, ref ulong ptr)
        {
            writer.WriteByte(DataType);
            writer.WriteByte(Unknown_1h);
            writer.WriteUInt16(Unknown_2h);
            writer.WriteUInt32(Unknown_4h);

            if (DataType == 0)
            {
                var p = new Rsc7Ptr<Rsc7TextureBase>(Texture);
                writer.WritePtr(p);
            }
            else
            {
                writer.WritePtrEmbed(owner, owner, ptr);//WriteUInt64(DataPointer);
                switch (DataType)
                {
                    case 1:
                        ptr += 16;//vector4
                        break;
                    default:
                        ptr += 16 * (uint)(Array?.Length ?? 0);//vector4 array
                        break;
                }
            }

        }

        public void Read(MetaNodeReader reader)
        {
            Hash = new(reader.ReadString("@name"));
            var typestr = reader.ReadString("@type");
            if (typestr == "Texture")
            {
                DataType = 0;
                var name = reader.ReadString("Name");
                if (!string.IsNullOrEmpty(name))
                {
                    Texture = new() { Name = name, Unknown_32h = 2 };//TODO: are other texture properties ok here?
                }
            }
            else if (typestr == "Vector")
            {
                DataType = 1;
                var v = Vector4.Zero;
                v.X = FloatUtil.Parse(reader.ReadString("@x"));
                v.Y = FloatUtil.Parse(reader.ReadString("@y"));
                v.Z = FloatUtil.Parse(reader.ReadString("@z"));
                v.W = FloatUtil.Parse(reader.ReadString("@w"));
                Vector = v;
            }
            else if (typestr == "Array")
            {
                Array = reader.ReadVector4Array("Values");
                if ((Array == null) && (Array.Length < 2))
                {
                    var arr = Array;
                    BufferUtil.ExpandArray(ref arr, 2);
                    Array = arr;
                }
                DataType = (byte)(Array?.Length ?? 2);
            }

        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("@name", Hash.ToString());
            var typestr = "";
            if (DataType == 0) typestr = "Texture";
            else if (DataType == 1) typestr = "Vector";
            else if (DataType > 1) typestr = "Array";
            writer.WriteString("@type", typestr);
            if (DataType == 0)
            {
                writer.WriteString("Name", Texture?.Name);
            }
            else if (DataType == 1)
            {
                writer.WriteString("@x", FloatUtil.ToString(Vector.X));
                writer.WriteString("@y", FloatUtil.ToString(Vector.Y));
                writer.WriteString("@z", FloatUtil.ToString(Vector.Z));
                writer.WriteString("@w", FloatUtil.ToString(Vector.W));
            }
            else if (DataType > 1)
            {
                writer.WriteVector4Array("Values", Array);
            }
        }

        public override string ToString()
        {
            var n = Hash.ToString() + ": ";
            if (Texture != null) return n + Texture.ToString();
            if (Array != null) return n + "Count: " + Array.Length.ToString();
            if (DataType != 0) return n + Vector.ToString();
            return n + DataType.ToString() + ": " + DataPointer.ToString();
        }
    }
    [TC(typeof(EXP))] public class Rsc7ShaderParametersBlock : Rsc7BlockBase
    {

        public override ulong BlockLength
        {
            get
            {
                var bsize = BaseSize;
                var psize = ParametersDataSize;
                return bsize + psize*4u;
            }
        }

        public ulong BaseSize
        {
            get
            {
                ulong offset = 32;
                foreach (var x in Parameters)
                {
                    offset += 16u;
                    offset += 16u * x.DataType;
                }

                offset += (uint)Parameters.Length * 4u;
                return offset;
            }
        }
        public ushort ParametersSize
        {
            get
            {
                ushort size = (ushort)((Parameters?.Length??0) * 16);
                foreach (var x in Parameters)
                {
                    size += (ushort)(16 * x.DataType);
                }
                return size;
            }
        }
        public ushort ParametersDataSize
        {
            get
            {
                var size = BaseSize;
                if ((size % 16) != 0) size += (16 - (size % 16));
                return (ushort)size;
            }
        }

        public byte TextureParamsCount
        {
            get
            {
                byte c = 0;
                foreach (var x in Parameters)
                {
                    if (x.DataType == 0) c++;
                }
                return c;
            }
        }

        public Rsc7ShaderFX Owner { get; set; }
        public int Count { get; set; }
        public Rsc7ShaderParameter[] Parameters { get; set; }
        public JenkHash[] Hashes { get; set; }



        public Rsc7ShaderParametersBlock() { }
        public Rsc7ShaderParametersBlock(Rsc7ShaderFX owner, int count)
        {
            Owner = owner;
            Count = count;
        }
        public Rsc7ShaderParametersBlock(Rsc7ShaderParameter[] parameters)
        {
            Parameters = parameters;
            if (Parameters != null)
            {
                Count = parameters.Length;
                Hashes = new JenkHash[parameters.Length];
                for (int i = 0; i < parameters.Length; i++)
                {
                    Hashes[i] = parameters[i]?.Hash ?? 0;
                }
            }
        }
        
        public override void Read(Rsc7DataReader reader)
        {
            var paras = new Rsc7ShaderParameter[Count];
            for (int i = 0; i < Count; i++)
            {
                var p = new Rsc7ShaderParameter();
                p.Read(reader);
                paras[i] = p;
            }

            //uint offset = 0;
            for (int i = 0; i < Count; i++)
            {
                var p = paras[i];

                // read reference data
                switch (p.DataType)
                {
                    case 0:
                        //offset += 0;
                        p.Texture = reader.ReadBlock<Rsc7TextureBase>(p.DataPointer);
                        break;
                    case 1:
                        //offset += 16u;
                        if (p.DataPointer != reader.Position)
                        { }
                        p.Vector = reader.ReadStruct<Vector4>();// (long)p.DataPointer);
                        break;
                    default:
                        //offset += 16u * p.DataType;
                        if (p.DataPointer != reader.Position)
                        { }
                        p.Array = reader.ReadArray<Vector4>(p.DataType, false);//p.DataPointer, 
                        break;
                }
            }
            //reader.Position += offset; //Vector4 data gets embedded here... but why pointers in params also???

            var hashes = new JenkHash[Count];
            for (int i = 0; i < Count; i++)
            {
                hashes[i] = reader.ReadUInt32();
                paras[i].Hash = hashes[i];
            }

            Parameters = paras;
            Hashes = hashes;


            #region RESEARCH
            ////testing padding area at the end of the block...
            //var psiz1 = Owner.ParameterDataSize;
            //var psiz2 = ParametersDataSize;
            //if (psiz1 != psiz2)
            //{ }//no hit
            //var unk0 = reader.ReadStructs<MetaHash>(8);
            //foreach (var u0i in unk0)
            //{
            //    if (u0i != 0)
            //    { }//no hit
            //}
            //if (Owner.Unknown_12h != 0)
            //{
            //    var unk1 = reader.ReadStructs<MetaHash>(psiz1);
            //    foreach (var u1i in unk1)
            //    {
            //        if (u1i != 0)
            //        { break; }//no hit
            //    }
            //}


            //// just testing...
            //for (int i = 0; i < Parameters.Length; i++)
            //{
            //    var param = Parameters[i];
            //    if (param.DataType == 0)
            //    {
            //        if (param.Unknown_1h != ((param.Data == null) ? 10 : (i + 2)))
            //        { }
            //    }
            //    else
            //    {
            //        if (param.Unknown_1h != (160 + ((Parameters.Length - 1) - i)))
            //        { }
            //    }
            //}
            //if (Parameters.Length > 0)
            //{
            //    var lparam = Parameters[Parameters.Length - 1];
            //    switch(lparam.Unknown_1h)
            //    {
            //        case 192:
            //        case 160:
            //        case 177:
            //        case 161:
            //        case 156:
            //        case 162:
            //        case 157:
            //        case 149:
            //        case 178:
            //        case 72:
            //        case 153:
            //        case 133:
            //            break;
            //        case 64://in ydd's
            //        case 130:
            //        case 180:
            //            break;
            //        default:
            //            break;
            //    }
            //}
            #endregion

        }
        public override void Write(Rsc7DataWriter writer)
        {

            // write parameter infos
            var ptr = (ulong)ParametersSize;
            foreach (var f in Parameters)
            {
                f.Write(writer, this, ref ptr);
            }

            // write vector data
            for (int i = 0; i < Parameters.Length; i++)
            {
                var param = Parameters[i];
                switch (param.DataType)
                {
                    case 0://(texture)
                        break;
                    case 1:
                        writer.WriteVector4(param.Vector);
                        break;
                    default:
                        writer.WriteStructArray(param.Array);
                        break;
                }
            }

            // write hashes
            foreach (var h in Hashes)
            {
                writer.WriteUInt32((uint)h);
            }


            //write end padding stuff
            var psiz = ParametersDataSize;
            writer.WriteBytes(new byte[32 + psiz*4]);
        }

    }



    [TC(typeof(EXP))] public class Rsc7Skeleton : Skeleton, Rsc7Block
    {
        public ulong BlockLength => 112;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public ulong VFT { get; set; } = 0x140613CA0;
        public ulong Unknown_8h; // 0x0000000000000000
        public Rsc7PtrArr<Rsc7SkeletonBoneTag> BoneTags { get; set; }
        public Rsc7Ptr<Rsc7SkeletonBonesBlock> BonesRef { get; set; }
        public Rsc7RawArr<Matrix4x4> TransformationsInverted { get; set; }
        public Rsc7RawArr<Matrix4x4> Transformations { get; set; }
        public Rsc7RawArr<short> ParentIndices { get; set; }
        public Rsc7RawArr<short> ChildIndices { get; set; }//mapping child->parent indices, first child index, then parent
        public ulong Unknown_48h; // 0x0000000000000000
        public JenkHash Unknown_50h { get; set; }
        public JenkHash Unknown_54h { get; set; }
        public JenkHash Unknown_58h { get; set; }
        public ushort Unknown_5Ch { get; set; } = 1; // 0x0001
        public ushort BonesCount { get; set; }
        public ushort ChildIndicesCount { get; set; }
        public ushort Unknown_62h; // 0x0000
        public uint Unknown_64h; // 0x00000000
        public ulong Unknown_68h; // 0x0000000000000000


        public Dictionary<ushort, Rsc7Bone> BonesMap { get; set; }//for convienience finding bones by tag



        public void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            BoneTags = reader.ReadPtrArr<Rsc7SkeletonBoneTag>();
            BonesRef = reader.ReadPtrPtr<Rsc7SkeletonBonesBlock>();
            TransformationsInverted = reader.ReadRawArrPtr<Matrix4x4>();
            Transformations = reader.ReadRawArrPtr<Matrix4x4>();
            ParentIndices = reader.ReadRawArrPtr<short>();
            ChildIndices = reader.ReadRawArrPtr<short>();
            Unknown_48h = reader.ReadUInt64();
            Unknown_50h = reader.ReadUInt32();
            Unknown_54h = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt16();
            BonesCount = reader.ReadUInt16();
            ChildIndicesCount = reader.ReadUInt16();
            Unknown_62h = reader.ReadUInt16();
            Unknown_64h = reader.ReadUInt32();
            Unknown_68h = reader.ReadUInt64();

            BonesRef = new Rsc7Ptr<Rsc7SkeletonBonesBlock>() { Position = (BonesRef.Position != 0) ? (BonesRef.Position - 16) : 0 };
            BonesRef = reader.ReadPtrItem(BonesRef, (_) => new Rsc7SkeletonBonesBlock(BonesCount));
            TransformationsInverted = reader.ReadRawArrItems(TransformationsInverted, BonesCount);
            Transformations = reader.ReadRawArrItems(Transformations, BonesCount);
            ParentIndices = reader.ReadRawArrItems(ParentIndices, BonesCount);
            ChildIndices = reader.ReadRawArrItems(ChildIndices, ChildIndicesCount);


            Bones = BonesRef.Item?.Items;

            AssignBoneParents();

            BuildBonesMap();

            UpdateBoneTransforms();


            #region testing
            //BuildIndices();//testing!
            //BuildBoneTags();//testing!
            //BuildTransformations();//testing!
            //if (BoneTagsCount != Math.Min(BonesCount, BoneTagsCapacity))
            //{ }//no hits

            //if (BonesPointer != 0)
            //{
            //    var bhdr = reader.ReadStructAt<ResourcePointerListHeader>((long)BonesPointer - 16);
            //    if (bhdr.Pointer != BonesCount)
            //    { }//no hit
            //    if ((bhdr.Count != 0) || (bhdr.Capacity != 0) || (bhdr.Unknown != 0))
            //    { }//no hit
            //}

            //if (Unknown_8h != 0)
            //{ }
            //if (Unknown_48h != 0)
            //{ }
            //if (Unknown_62h != 0)
            //{ }
            //if (Unknown_64h != 0)
            //{ }
            //if (Unknown_68h != 0)
            //{ }
            #endregion
        }
        public void Write(Rsc7DataWriter writer)
        {
            BonesCount = (ushort)(BonesRef.Item?.Items != null ? BonesRef.Item.Items.Length : 0);
            ChildIndicesCount = (ushort)(ChildIndices.Items != null ? ChildIndices.Items.Length : 0);

            var bd = BonesRef.Item;
            writer.WriteBlock(bd);

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WritePtrArr(BoneTags);
            writer.WritePtrEmbed(bd, bd, 0x10);
            writer.WriteRawArrPtr(TransformationsInverted);
            writer.WriteRawArrPtr(Transformations);
            writer.WriteRawArrPtr(ParentIndices);
            writer.WriteRawArrPtr(ChildIndices);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt32(Unknown_50h);
            writer.WriteUInt32(Unknown_54h);
            writer.WriteUInt32(Unknown_58h);
            writer.WriteUInt16(Unknown_5Ch);
            writer.WriteUInt16(BonesCount);
            writer.WriteUInt16(ChildIndicesCount);
            writer.WriteUInt16(Unknown_62h);
            writer.WriteUInt32(Unknown_64h);
            writer.WriteUInt64(Unknown_68h);
        }

        public override void Read(MetaNodeReader reader)
        {
            var unk1C = reader.ReadUInt32("Unknown1C");
            Unknown_50h = reader.ReadUInt32("Unknown50");
            Unknown_54h = reader.ReadUInt32("Unknown54");
            Unknown_58h = reader.ReadUInt32("Unknown58");
            BonesRef = new(new(reader.ReadNodeArray<Rsc7Bone>("Bones")));
            Bones = BonesRef.Item?.Items;

            BuildIndices();
            BuildBoneTags();
            AssignBoneParents();
            BuildTransformations();
            BuildBonesMap();

            var bt = BoneTags;
            bt.Unknown = unk1C;
            BoneTags = bt;
        }
        public override void Write(MetaNodeWriter writer)
        {
            if (BoneTags.Unknown != 0) writer.WriteUInt32("Unknown1C", BoneTags.Unknown);
            writer.WriteUInt32("Unknown50", Unknown_50h);
            writer.WriteUInt32("Unknown54", Unknown_54h);
            writer.WriteUInt32("Unknown58", Unknown_58h);
            writer.WriteNodeArray("Bones", BonesRef.Item?.Items);
        }



        public void AssignBoneParents()
        {
            var bones = BonesRef.Item;
            var pinds = ParentIndices.Items;
            if ((bones?.Items != null) && (pinds != null))
            {
                var maxcnt = Math.Min(bones.Items.Length, pinds.Length);
                for (int i = 0; i < maxcnt; i++)
                {
                    var bone = bones.Items[i];
                    var pind = pinds[i];
                    if ((pind >= 0) && (pind < bones.Items.Length))
                    {
                        bone.Parent = bones.Items[pind];
                    }
                }
            }
        }

        public void BuildBonesMap()
        {
            BonesMap = new Dictionary<ushort, Rsc7Bone>();
            var bones = BonesRef.Item;
            if (bones?.Items != null)
            {
                var xf = Transformations.Items;
                var xfi = TransformationsInverted.Items;
                for (int i = 0; i < bones.Items.Length; i++)
                {
                    var bone = bones.Items[i];
                    if (bone == null) return;
                    BonesMap[bone.Tag] = bone;
                    bone.UpdateAnimTransform();
                    bone.AbsTransform = bone.AnimTransform;
                    bone.BindTransformInv = (i < (xfi?.Length ?? 0)) ? xfi[i] : Matrix4x4Ext.Invert(bone.AnimTransform);
                    bone.BindTransformInv.M44 = 1.0f;
                    bone.UpdateSkinTransform();
                    bone.TransformUnk = (i < (xf?.Length ?? 0)) ? xf[i].Column4() : Vector4.Zero;//still dont know what this is
                }
            }
        }

        public void BuildIndices()
        {
            var parents = new List<short>();
            var childs = new List<short>();
            var rbones = BonesRef.Item;
            if (rbones?.Items != null)
            {

                //crazy breadth-wise limited to 4 algorithm for generating the ChildIndices

                var tbones = rbones.Items.ToList();
                var rootbones = tbones.Where(b => (b.ParentIndex < 0)).ToList();
                for (int i = 0; i < tbones.Count; i++)
                {
                    var bone = rbones.Items[i];
                    var pind = bone.ParentIndex;
                    parents.Add(pind);
                }

                List<Rsc7Bone> getChildren(Rsc7Bone b)
                {
                    var r = new List<Rsc7Bone>();
                    if (b == null) return r;
                    for (int i = 0; i < tbones.Count; i++)
                    {
                        var tb = tbones[i];
                        if (tb.ParentIndex == b.Index)
                        {
                            r.Add(tb);
                        }
                    }
                    return r;
                }
                List<Rsc7Bone> getAllChildren(List<Rsc7Bone> bones)
                {
                    var l = new List<Rsc7Bone>();
                    foreach (var b in bones)
                    {
                        var children = getChildren(b);
                        l.AddRange(children);
                    }
                    return l;
                }
                
                var layers = new List<List<Rsc7Bone>>();
                var layer = getAllChildren(rootbones);
                while (layer.Count > 0)
                {
                    var numbones = Math.Min(layer.Count, 4);
                    var inslayer = layer.GetRange(0, numbones);
                    var extlayer = getAllChildren(inslayer);
                    layers.Add(inslayer);
                    layer.RemoveRange(0, numbones);
                    layer.InsertRange(0, extlayer);
                }



                foreach (var l in layers)
                {
                    Rsc7Bone lastbone = null;
                    foreach (var b in l)
                    {
                        childs.Add((short)b.Index);
                        childs.Add(b.ParentIndex);
                        lastbone = b;
                    }
                    if (lastbone != null)
                    {
                        var npad = 8 - (childs.Count % 8);
                        if (npad < 8)
                        {
                            for (int i = 0; i < npad; i += 2)
                            {
                                childs.Add((short)lastbone.Index);
                                childs.Add(lastbone.ParentIndex);
                            }
                        }
                    }
                }





                //////just testing
                //var numchilds = ChildIndices?.Length ?? 0;
                //int diffstart = -1;
                //int diffend = -1;
                //int ndiff = Math.Abs(numchilds - childs.Count);
                //int maxchilds = Math.Min(numchilds, childs.Count);
                //for (int i = 0; i < maxchilds; i++)
                //{
                //    var oc = ChildIndices[i];
                //    var nc = childs[i];
                //    if (nc != oc)
                //    {
                //        if (diffstart < 0) diffstart = i;
                //        diffend = i;
                //        ndiff++; 
                //    }
                //}
                //if (ndiff > 0)
                //{
                //    var difffrac = ((float)ndiff) / ((float)numchilds);
                //}
                //if (numchilds != childs.Count)
                //{ }




                //var numbones = Bones.Items.Length;
                //var numchilds = ChildIndices?.Length ?? 0;
                //for (int i = 0; i < numchilds; i += 2)
                //{
                //    var bind = ChildIndices[i];
                //    var pind = ChildIndices[i + 1];
                //    if (bind > numbones)
                //    { continue; }//shouldn't happen
                //    var bone = Bones.Items[bind];
                //    if (bone == null)
                //    { continue; }//shouldn't happen
                //    if (pind != bone.ParentIndex)
                //    { }//shouldn't happen?
                //}




            }

            ParentIndices = new((parents.Count > 0) ? parents.ToArray() : null);
            ChildIndices = new((childs.Count > 0) ? childs.ToArray() : null);

        }

        public void BuildBoneTags()
        {
            var tags = new List<Rsc7SkeletonBoneTag>();
            var bones = BonesRef.Item;
            if (bones?.Items != null)
            {
                for (int i = 0; i < bones.Items.Length; i++)
                {
                    var bone = bones.Items[i];
                    var tag = new Rsc7SkeletonBoneTag();
                    tag.BoneTag = bone.Tag;
                    tag.BoneIndex = (uint)i;
                    tags.Add(tag);
                }
            }

            if (tags.Count < 2)
            {
                if (BoneTags.Items != null)
                { }
                BoneTags = new Rsc7PtrArr<Rsc7SkeletonBoneTag>();
                return;
            }

            var newtags = Rsc7DataMap.Build(tags, true, BoneTags.Items);

            BoneTags = new(newtags.ToArray()) { Capacity = (ushort)tags.Count };


        }

        public void BuildTransformations()
        {
            var transforms = new List<Matrix4x4>();
            var transformsinv = new List<Matrix4x4>();
            var bones = BonesRef.Item;
            if (bones?.Items != null)
            {
                foreach (var bone in bones.Items)
                {
                    var pos = bone.Position;
                    var ori = bone.Rotation;
                    var sca = bone.Scale;
                    var m = Matrix4x4Ext.Transformation(sca, ori, pos);//(local transform)
                    m.Column4(bone.TransformUnk);// new Vector4(0, 4, -3, 0);//???

                    var pbone = bone.Parent;
                    while (pbone != null)
                    {
                        pos = pbone.Rotation.Multiply(pos /** pbone.Scale*/) + pbone.Position;
                        ori = pbone.Rotation * ori;
                        pbone = pbone.Parent;
                    }
                    var m2 = Matrix4x4Ext.Transformation(Vector3.One, ori, pos);//(global transform)
                    var mi = Matrix4x4Ext.Invert(m2);
                    mi.Column4(Vector4.Zero);

                    transforms.Add(m);
                    transformsinv.Add(mi);
                }
            }

            //if (Transformations != null) //just testing! - all ok
            //{
            //    if (Transformations.Length != transforms.Count)
            //    { }
            //    else
            //    {
            //        for (int i = 0; i < Transformations.Length; i++)
            //        {
            //            if (Transformations[i].Column1 != transforms[i].Column1)
            //            { }
            //            if (Transformations[i].Column2 != transforms[i].Column2)
            //            { }
            //            if (Transformations[i].Column3 != transforms[i].Column3)
            //            { }
            //            if (Transformations[i].Column4 != transforms[i].Column4)
            //            { }
            //        }
            //    }
            //    if (TransformationsInverted.Length != transformsinv.Count)
            //    { }
            //    else
            //    {
            //        for (int i = 0; i < TransformationsInverted.Length; i++)
            //        {
            //            if (TransformationsInverted[i].Column4 != transformsinv[i].Column4)
            //            { }
            //        }
            //    }
            //}

            Transformations = new((transforms.Count > 0) ? transforms.ToArray() : null);
            TransformationsInverted = new((transformsinv.Count > 0) ? transformsinv.ToArray() : null);

        }


    }
    [TC(typeof(EXP))] public class Rsc7SkeletonBonesBlock : Rsc7BlockBase
    {
        public override ulong BlockLength
        {
            get
            {
                ulong length = 16;
                if (Items != null)
                {
                    foreach (Rsc7Bone b in Items)
                    {
                        length += b.BlockLength;
                    }
                }
                return length;
            }
        }
        public uint BonesCount { get; set; }
        public uint Count { get; set; }
        public uint Unk0; // 0
        public uint Unk1; // 0
        public uint Unk2; // 0
        public Rsc7Bone[] Items { get; set; }

        public Rsc7SkeletonBonesBlock() { }
        public Rsc7SkeletonBonesBlock(uint bonesCount) { BonesCount = bonesCount; }
        public Rsc7SkeletonBonesBlock(Rsc7Bone[] bones)
        {
            Items = bones;
            Count = (uint)(bones?.Length ?? 0);
            BonesCount = Count;
        }

        public override void Read(Rsc7DataReader reader)
        {
            Count = reader.ReadUInt32();
            Unk0 = reader.ReadUInt32();
            Unk1 = reader.ReadUInt32();
            Unk2 = reader.ReadUInt32();

            var count = BonesCount;// (uint)parameters[0];
            var items = new Rsc7Bone[count];
            for (uint i = 0; i < count; i++)
            {
                items[i] = reader.ReadBlock<Rsc7Bone>();
            }
            Items = items;


            //if (Count != count)
            //{ }//no hit
            //if (Unk0 != 0)
            //{ }//no hit
            //if (Unk1 != 0)
            //{ }//no hit
            //if (Unk2 != 0)
            //{ }//no hit

        }
        public override void Write(Rsc7DataWriter writer)
        {
            Count = (uint)(Items?.Length ?? 0);

            writer.WriteUInt32(Count);
            writer.WriteUInt32(Unk0);
            writer.WriteUInt32(Unk1);
            writer.WriteUInt32(Unk2);

            foreach (var b in Items)
            {
                b.Write(writer);
            }
        }

    }
    [TC(typeof(EXP))] public class Rsc7SkeletonBoneTag : Rsc7BlockBase, Rsc7DataMapEntry<Rsc7SkeletonBoneTag>
    {
        public override ulong BlockLength => 16;
        public uint MapKey { get => BoneTag; set => BoneTag = value; }
        public Rsc7SkeletonBoneTag MapNext { get => Next.Item; set => Next = new(value); }
        public uint BoneTag { get; set; }
        public uint BoneIndex { get; set; }
        public Rsc7Ptr<Rsc7SkeletonBoneTag> Next { get; set; } //don't know why it's linked here, probably hash map optimisation

        public override void Read(Rsc7DataReader reader)
        {
            BoneTag = reader.ReadUInt32();
            BoneIndex = reader.ReadUInt32();
            Next = reader.ReadPtr<Rsc7SkeletonBoneTag>();
        }
        public override void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(BoneTag);
            writer.WriteUInt32(BoneIndex);
            writer.WritePtr(Next);
        }

        public override string ToString()
        {
            return BoneTag.ToString() + ": " + BoneIndex.ToString();
        }

    }
    [TC(typeof(EXP))] public class Rsc7Bone : Bone, Rsc7Block
    {
        public ulong BlockLength => 80;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public Quaternion Rotation { get; set; } //inherited from Bone
        //public Vector3 Position { get; set; } //inherited from Bone
        public uint Unknown_1Ch; // 0x00000000 RHW?
        //public Vector3 Scale { get; set; } //inherited from Bone
        public float Unknown_2Ch { get; set; } = 1.0f; // 1.0  RHW?
        public short NextSiblingIndex { get; set; } //limb end index? IK chain?
        public short ParentIndex { get; set; }
        public uint Unknown_34h; // 0x00000000
        public Rsc7Str NameRef { get; set; }
        public Rsc7BoneFlags Flags { get; set; }
        //public short Index { get; set; } //inherited from Bone
        public ushort Tag { get; set; }
        public short Index2 { get; set; }//always same as Index
        public ulong Unknown_48h; // 0x0000000000000000


        public Vector4 TransformUnk { get; set; } //unknown value (column 4) from skeleton's transform array, used for IO purposes


        public void Read(Rsc7DataReader reader)
        {
            Rotation = reader.ReadVector4().ToQuaternion();
            Position = reader.ReadVector3();
            Unknown_1Ch = reader.ReadUInt32();
            Scale = reader.ReadVector3();
            Unknown_2Ch = reader.ReadSingle();
            NextSiblingIndex = reader.ReadInt16();
            ParentIndex = reader.ReadInt16();
            Unknown_34h = reader.ReadUInt32();
            NameRef = reader.ReadStr();
            Flags = (Rsc7BoneFlags)reader.ReadUInt16();
            Index = reader.ReadInt16();
            Tag = reader.ReadUInt16();
            Index2 = reader.ReadInt16();
            Unknown_48h = reader.ReadUInt64();

            Name = NameRef.Value;

            //if (Index2 != Index)
            //{ }//no hits

            AnimRotation = Rotation;
            AnimTranslation = Position;
            AnimScale = Scale;


            //if (Unknown_1Ch != 0)
            //{ }
            //if (Unknown_34h != 0)
            //{ }
            //if (Unknown_48h != 0)
            //{ }

        }
        public void Write(Rsc7DataWriter writer)
        {
            writer.WriteVector4(Rotation.ToVector4());
            writer.WriteVector3(Position);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteVector3(Scale);
            writer.WriteSingle(Unknown_2Ch);
            writer.WriteInt16(NextSiblingIndex);
            writer.WriteInt16(ParentIndex);
            writer.WriteUInt32(Unknown_34h);
            writer.WriteStr(NameRef);
            writer.WriteUInt16((ushort)Flags);
            writer.WriteInt16((short)Index);
            writer.WriteUInt16(Tag);
            writer.WriteInt16(Index2);
            writer.WriteUInt64(Unknown_48h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Name = reader.ReadString("Name");
            NameRef = new(Name);
            Tag = reader.ReadUInt16("Tag");
            Index = reader.ReadInt16("Index");
            ParentIndex = reader.ReadInt16("ParentIndex");
            NextSiblingIndex = reader.ReadInt16("SiblingIndex");
            Flags = reader.ReadEnum<Rsc7BoneFlags>("Flags");
            Position = reader.ReadVector3("Translation");
            Rotation = reader.ReadVector4("Rotation").ToQuaternion();
            Scale = reader.ReadVector3("Scale");
            TransformUnk = reader.ReadVector4("TransformUnk");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", Name);
            writer.WriteUInt16("Tag", Tag);
            writer.WriteInt16("Index", (short)Index);
            writer.WriteInt16("ParentIndex", ParentIndex);
            writer.WriteInt16("SiblingIndex", NextSiblingIndex);
            writer.WriteEnum("Flags", Flags);
            writer.WriteVector3("Translation", Position);
            writer.WriteVector4("Rotation", Rotation.ToVector4());
            writer.WriteVector3("Scale", Scale);
            writer.WriteVector4("TransformUnk", TransformUnk);
        }

        public override string ToString()
        {
            return Tag.ToString() + ": " + Name;
        }


        public static uint ElfHash_Uppercased(string str)
        {
            uint hash = 0;
            uint x = 0;
            uint i = 0;

            for (i = 0; i < str.Length; i++)
            {
                var c = ((byte)str[(int)i]);
                if ((byte)(c - 'a') <= 25u) // to uppercase
                    c -= 32;

                hash = (hash << 4) + c;

                if ((x = hash & 0xF0000000) != 0)
                {
                    hash ^= (x >> 24);
                }

                hash &= ~x;
            }

            return hash;
        }
        public static ushort CalculateBoneHash(string boneName)
        {
            return (ushort)(ElfHash_Uppercased(boneName) % 0xFE8F + 0x170);
        }

    }
    [TC(typeof(EXP))] public class Rsc7Joints : Rsc7BlockBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; } = 0x140617C60;
        public ulong Unknown_8h; // 0x0000000000000000
        public Rsc7RawArr<Rsc7JointRotationLimit> RotationLimits { get; set; }
        public Rsc7RawArr<Rsc7JointTranslationLimit> TranslationLimits { get; set; }
        public ulong Unknown_20h; // 0x0000000000000000
        public ulong Unknown_28h; // 0x0000000000000000
        public ushort RotationLimitsCount { get; set; }
        public ushort TranslationLimitsCount { get; set; }
        public ushort Unknown_34h; // 0x0000
        public ushort Unknown_36h = 1; // 0x0001
        public ulong Unknown_38h; // 0x0000000000000000


        public override void Read(Rsc7DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            RotationLimits = reader.ReadRawArrPtr<Rsc7JointRotationLimit>();
            TranslationLimits = reader.ReadRawArrPtr<Rsc7JointTranslationLimit>();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            RotationLimitsCount = reader.ReadUInt16();
            TranslationLimitsCount = reader.ReadUInt16();
            Unknown_34h = reader.ReadUInt16();
            Unknown_36h = reader.ReadUInt16();
            Unknown_38h = reader.ReadUInt64();

            RotationLimits = reader.ReadRawArrItems(RotationLimits, RotationLimitsCount);
            TranslationLimits = reader.ReadRawArrItems(TranslationLimits, TranslationLimitsCount);

            //if (Unknown_8h != 0)
            //{ }
            //if (Unknown_20h != 0)
            //{ }
            //if (Unknown_28h != 0)
            //{ }
            //if (Unknown_34h != 0)
            //{ }
            //if (Unknown_36h != 1)
            //{ }
            //if (Unknown_38h != 0)
            //{ }


        }
        public override void Write(Rsc7DataWriter writer)
        {
            RotationLimitsCount = (ushort)(RotationLimits.Items != null ? RotationLimits.Items.Length : 0);
            TranslationLimitsCount = (ushort)(TranslationLimits.Items != null ? TranslationLimits.Items.Length : 0);

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteRawArrPtr(RotationLimits);
            writer.WriteRawArrPtr(TranslationLimits);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WriteUInt16(RotationLimitsCount);
            writer.WriteUInt16(TranslationLimitsCount);
            writer.WriteUInt16(Unknown_34h);
            writer.WriteUInt16(Unknown_36h);
            writer.WriteUInt64(Unknown_38h);
        }

        public void Read(MetaNodeReader reader)
        {
            RotationLimits = new(reader.ReadStructArray<Rsc7JointRotationLimit>("RotationLimits"));
            TranslationLimits = new(reader.ReadStructArray<Rsc7JointTranslationLimit>("TranslationLimits"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("RotationLimits", RotationLimits.Items);
            writer.WriteStructArray("TranslationLimits", TranslationLimits.Items);
        }
    }
    [TC(typeof(EXP))] public struct Rsc7JointRotationLimit
    {
        public uint Unknown_0h; // 0x00000000
        public uint Unknown_4h; // 0x00000000
        public ushort BoneId;
        public ushort Unknown_Ah;
        public uint Unknown_Ch; // 0x00000001
        public uint Unknown_10h; // 0x00000003
        public uint Unknown_14h; // 0x00000000
        public uint Unknown_18h; // 0x00000000
        public uint Unknown_1Ch; // 0x00000000
        public uint Unknown_20h; // 0x00000000
        public uint Unknown_24h; // 0x00000000
        public uint Unknown_28h; // 0x00000000
        public float Unknown_2Ch; // 1.0
        public uint Unknown_30h; // 0x00000000
        public uint Unknown_34h; // 0x00000000
        public uint Unknown_38h; // 0x00000000
        public uint Unknown_3Ch; // 0x00000000
        public float Unknown_40h; // 1.0
        public uint Unknown_44h; // 0x00000000
        public uint Unknown_48h; // 0x00000000
        public uint Unknown_4Ch; // 0x00000000
        public float Unknown_50h; // -pi
        public float Unknown_54h; // pi
        public float Unknown_58h; // 1.0
        public Vector3 Min;
        public Vector3 Max;
        public float Unknown_74h; // pi
        public float Unknown_78h; // -pi
        public float Unknown_7Ch; // pi
        public float Unknown_80h; // pi
        public float Unknown_84h; // -pi
        public float Unknown_88h; // pi
        public float Unknown_8Ch; // pi
        public float Unknown_90h; // -pi
        public float Unknown_94h; // pi
        public float Unknown_98h; // pi
        public float Unknown_9Ch; // -pi
        public float Unknown_A0h; // pi
        public float Unknown_A4h; // pi
        public float Unknown_A8h; // -pi
        public float Unknown_ACh; // pi
        public float Unknown_B0h; // pi
        public float Unknown_B4h; // -pi
        public float Unknown_B8h; // pi
        public uint Unknown_BCh; // 0x00000100

        public void Init()
        {
            var pi = MathF.PI;
            Unknown_0h = 0;
            Unknown_4h = 0;
            BoneId = 0;
            Unknown_Ah = 0;
            Unknown_Ch = 1;
            Unknown_10h = 3;
            Unknown_14h = 0;
            Unknown_18h = 0;
            Unknown_1Ch = 0;
            Unknown_20h = 0;
            Unknown_24h = 0;
            Unknown_28h = 0;
            Unknown_2Ch = 1.0f;
            Unknown_30h = 0;
            Unknown_34h = 0;
            Unknown_38h = 0;
            Unknown_3Ch = 0;
            Unknown_40h = 1.0f;
            Unknown_44h = 0;
            Unknown_48h = 0;
            Unknown_4Ch = 0;
            Unknown_50h = -pi;
            Unknown_54h = pi;
            Unknown_58h = 1.0f;
            Min = Vector3.Zero;
            Max = Vector3.Zero;
            Unknown_74h = pi;
            Unknown_78h = -pi;
            Unknown_7Ch = pi;
            Unknown_80h = pi;
            Unknown_84h = -pi;
            Unknown_88h = pi;
            Unknown_8Ch = pi;
            Unknown_90h = -pi;
            Unknown_94h = pi;
            Unknown_98h = pi;
            Unknown_9Ch = -pi;
            Unknown_A0h = pi;
            Unknown_A4h = pi;
            Unknown_A8h = -pi;
            Unknown_ACh = pi;
            Unknown_B0h = pi;
            Unknown_B4h = -pi;
            Unknown_B8h = pi;
            Unknown_BCh = 0x100;
        }
    }
    [TC(typeof(EXP))] public struct Rsc7JointTranslationLimit
    {
        public uint Unknown_0h; // 0x00000000
        public uint Unknown_4h; // 0x00000000
        public uint BoneId;
        public uint Unknown_Ch; // 0x00000000
        public uint Unknown_10h; // 0x00000000
        public uint Unknown_14h; // 0x00000000
        public uint Unknown_18h; // 0x00000000
        public uint Unknown_1Ch; // 0x00000000
        public Vector3 Min;
        public uint Unknown_2Ch; // 0x00000000
        public Vector3 Max;
        public uint Unknown_3Ch; // 0x00000000
    }
    [Flags] public enum Rsc7BoneFlags : ushort
    {
        None = 0,
        RotX = 0x1,
        RotY = 0x2,
        RotZ = 0x4,
        LimitRotation = 0x8,
        TransX = 0x10,
        TransY = 0x20,
        TransZ = 0x40,
        LimitTranslation = 0x80,
        ScaleX = 0x100,
        ScaleY = 0x200,
        ScaleZ = 0x400,
        LimitScale = 0x800,
        Unk0 = 0x1000,
        Unk1 = 0x2000,
        Unk2 = 0x4000,
        Unk3 = 0x8000,
    }
    public enum Rsc7PedBoneId : ushort // List of BoneTags which are hardcoded/not calculated using ElfHash and CalculateBoneHash
    {
        SKEL_ROOT = 0x0,
        SKEL_Pelvis = 0x2E28,
        SKEL_L_Thigh = 0xE39F,
        SKEL_L_Calf = 0xF9BB,
        SKEL_L_Foot = 0x3779,
        SKEL_L_Toe0 = 0x83C,
        EO_L_Foot = 0x84C5,
        EO_L_Toe = 0x68BD,
        IK_L_Foot = 0xFEDD,
        PH_L_Foot = 0xE175,
        MH_L_Knee = 0xB3FE,
        SKEL_R_Thigh = 0xCA72,
        SKEL_R_Calf = 0x9000,
        SKEL_R_Foot = 0xCC4D,
        SKEL_R_Toe0 = 0x512D,
        EO_R_Foot = 0x1096,
        EO_R_Toe = 0x7163,
        IK_R_Foot = 0x8AAE,
        PH_R_Foot = 0x60E6,
        MH_R_Knee = 0x3FCF,
        RB_L_ThighRoll = 0x5C57,
        RB_R_ThighRoll = 0x192A,
        SKEL_Spine_Root = 0xE0FD,
        SKEL_Spine0 = 0x5C01,
        SKEL_Spine1 = 0x60F0,
        SKEL_Spine2 = 0x60F1,
        SKEL_Spine3 = 0x60F2,
        SKEL_L_Clavicle = 0xFCD9,
        SKEL_L_UpperArm = 0xB1C5,
        SKEL_L_Forearm = 0xEEEB,
        SKEL_L_Hand = 0x49D9,
        SKEL_L_Finger00 = 0x67F2,
        SKEL_L_Finger01 = 0xFF9,
        SKEL_L_Finger02 = 0xFFA,
        SKEL_L_Finger10 = 0x67F3,
        SKEL_L_Finger11 = 0x1049,
        SKEL_L_Finger12 = 0x104A,
        SKEL_L_Finger20 = 0x67F4,
        SKEL_L_Finger21 = 0x1059,
        SKEL_L_Finger22 = 0x105A,
        SKEL_L_Finger30 = 0x67F5,
        SKEL_L_Finger31 = 0x1029,
        SKEL_L_Finger32 = 0x102A,
        SKEL_L_Finger40 = 0x67F6,
        SKEL_L_Finger41 = 0x1039,
        SKEL_L_Finger42 = 0x103A,
        PH_L_Hand = 0xEB95,
        IK_L_Hand = 0x8CBD,
        RB_L_ForeArmRoll = 0xEE4F,
        RB_L_ArmRoll = 0x1470,
        MH_L_Elbow = 0x58B7,
        SKEL_R_Clavicle = 0x29D2,
        SKEL_R_UpperArm = 0x9D4D,
        SKEL_R_Forearm = 0x6E5C,
        SKEL_R_Hand = 0xDEAD,
        SKEL_R_Finger00 = 0xE5F2,
        SKEL_R_Finger01 = 0xFA10,
        SKEL_R_Finger02 = 0xFA11,
        SKEL_R_Finger10 = 0xE5F3,
        SKEL_R_Finger11 = 0xFA60,
        SKEL_R_Finger12 = 0xFA61,
        SKEL_R_Finger20 = 0xE5F4,
        SKEL_R_Finger21 = 0xFA70,
        SKEL_R_Finger22 = 0xFA71,
        SKEL_R_Finger30 = 0xE5F5,
        SKEL_R_Finger31 = 0xFA40,
        SKEL_R_Finger32 = 0xFA41,
        SKEL_R_Finger40 = 0xE5F6,
        SKEL_R_Finger41 = 0xFA50,
        SKEL_R_Finger42 = 0xFA51,
        PH_R_Hand = 0x6F06,
        IK_R_Hand = 0x188E,
        RB_R_ForeArmRoll = 0xAB22,
        RB_R_ArmRoll = 0x90FF,
        MH_R_Elbow = 0xBB0,
        SKEL_Neck_1 = 0x9995,
        SKEL_Head = 0x796E,
        IK_Head = 0x322C,
        FACIAL_facialRoot = 0xFE2C,
        FB_L_Brow_Out_000 = 0xE3DB,
        FB_L_Lid_Upper_000 = 0xB2B6,
        FB_L_Eye_000 = 0x62AC,
        FB_L_CheekBone_000 = 0x542E,
        FB_L_Lip_Corner_000 = 0x74AC,
        FB_R_Lid_Upper_000 = 0xAA10,
        FB_R_Eye_000 = 0x6B52,
        FB_R_CheekBone_000 = 0x4B88,
        FB_R_Brow_Out_000 = 0x54C,
        FB_R_Lip_Corner_000 = 0x2BA6,
        FB_Brow_Centre_000 = 0x9149,
        FB_UpperLipRoot_000 = 0x4ED2,
        FB_UpperLip_000 = 0xF18F,
        FB_L_Lip_Top_000 = 0x4F37,
        FB_R_Lip_Top_000 = 0x4537,
        FB_Jaw_000 = 0xB4A0,
        FB_LowerLipRoot_000 = 0x4324,
        FB_LowerLip_000 = 0x508F,
        FB_L_Lip_Bot_000 = 0xB93B,
        FB_R_Lip_Bot_000 = 0xC33B,
        FB_Tongue_000 = 0xB987,
        RB_Neck_1 = 0x8B93,
        SPR_L_Breast = 0xFC8E,
        SPR_R_Breast = 0x885F,
        IK_Root = 0xDD1C,
        SKEL_Neck_2 = 0x5FD4,
        SKEL_Pelvis1 = 0xD003,
        SKEL_PelvisRoot = 0x45FC,
        SKEL_SADDLE = 0x9524,
        MH_L_CalfBack = 0x1013,
        MH_L_ThighBack = 0x600D,
        SM_L_Skirt = 0xC419,
        MH_R_CalfBack = 0xB013,
        MH_R_ThighBack = 0x51A3,
        SM_R_Skirt = 0x7712,
        SM_M_BackSkirtRoll = 0xDBB,
        SM_L_BackSkirtRoll = 0x40B2,
        SM_R_BackSkirtRoll = 0xC141,
        SM_M_FrontSkirtRoll = 0xCDBB,
        SM_L_FrontSkirtRoll = 0x9B69,
        SM_R_FrontSkirtRoll = 0x86F1,
        SM_CockNBalls_ROOT = 0xC67D,
        SM_CockNBalls = 0x9D34,
        MH_L_Finger00 = 0x8C63,
        MH_L_FingerBulge00 = 0x5FB8,
        MH_L_Finger10 = 0x8C53,
        MH_L_FingerTop00 = 0xA244,
        MH_L_HandSide = 0xC78A,
        MH_Watch = 0x2738,
        MH_L_Sleeve = 0x933C,
        MH_R_Finger00 = 0x2C63,
        MH_R_FingerBulge00 = 0x69B8,
        MH_R_Finger10 = 0x2C53,
        MH_R_FingerTop00 = 0xEF4B,
        MH_R_HandSide = 0x68FB,
        MH_R_Sleeve = 0x92DC,
        FACIAL_jaw = 0xB21,
        FACIAL_underChin = 0x8A95,
        FACIAL_L_underChin = 0x234E,
        FACIAL_chin = 0xB578,
        FACIAL_chinSkinBottom = 0x98BC,
        FACIAL_L_chinSkinBottom = 0x3E8F,
        FACIAL_R_chinSkinBottom = 0x9E8F,
        FACIAL_tongueA = 0x4A7C,
        FACIAL_tongueB = 0x4A7D,
        FACIAL_tongueC = 0x4A7E,
        FACIAL_tongueD = 0x4A7F,
        FACIAL_tongueE = 0x4A80,
        FACIAL_L_tongueE = 0x35F2,
        FACIAL_R_tongueE = 0x2FF2,
        FACIAL_L_tongueD = 0x35F1,
        FACIAL_R_tongueD = 0x2FF1,
        FACIAL_L_tongueC = 0x35F0,
        FACIAL_R_tongueC = 0x2FF0,
        FACIAL_L_tongueB = 0x35EF,
        FACIAL_R_tongueB = 0x2FEF,
        FACIAL_L_tongueA = 0x35EE,
        FACIAL_R_tongueA = 0x2FEE,
        FACIAL_chinSkinTop = 0x7226,
        FACIAL_L_chinSkinTop = 0x3EB3,
        FACIAL_chinSkinMid = 0x899A,
        FACIAL_L_chinSkinMid = 0x4427,
        FACIAL_L_chinSide = 0x4A5E,
        FACIAL_R_chinSkinMid = 0xF5AF,
        FACIAL_R_chinSkinTop = 0xF03B,
        FACIAL_R_chinSide = 0xAA5E,
        FACIAL_R_underChin = 0x2BF4,
        FACIAL_L_lipLowerSDK = 0xB9E1,
        FACIAL_L_lipLowerAnalog = 0x244A,
        FACIAL_L_lipLowerThicknessV = 0xC749,
        FACIAL_L_lipLowerThicknessH = 0xC67B,
        FACIAL_lipLowerSDK = 0x7285,
        FACIAL_lipLowerAnalog = 0xD97B,
        FACIAL_lipLowerThicknessV = 0xC5BB,
        FACIAL_lipLowerThicknessH = 0xC5ED,
        FACIAL_R_lipLowerSDK = 0xA034,
        FACIAL_R_lipLowerAnalog = 0xC2D9,
        FACIAL_R_lipLowerThicknessV = 0xC6E9,
        FACIAL_R_lipLowerThicknessH = 0xC6DB,
        FACIAL_nose = 0x20F1,
        FACIAL_L_nostril = 0x7322,
        FACIAL_L_nostrilThickness = 0xC15F,
        FACIAL_noseLower = 0xE05A,
        FACIAL_L_noseLowerThickness = 0x79D5,
        FACIAL_R_noseLowerThickness = 0x7975,
        FACIAL_noseTip = 0x6A60,
        FACIAL_R_nostril = 0x7922,
        FACIAL_R_nostrilThickness = 0x36FF,
        FACIAL_noseUpper = 0xA04F,
        FACIAL_L_noseUpper = 0x1FB8,
        FACIAL_noseBridge = 0x9BA3,
        FACIAL_L_nasolabialFurrow = 0x5ACA,
        FACIAL_L_nasolabialBulge = 0xCD78,
        FACIAL_L_cheekLower = 0x6907,
        FACIAL_L_cheekLowerBulge1 = 0xE3FB,
        FACIAL_L_cheekLowerBulge2 = 0xE3FC,
        FACIAL_L_cheekInner = 0xE7AB,
        FACIAL_L_cheekOuter = 0x8161,
        FACIAL_L_eyesackLower = 0x771B,
        FACIAL_L_eyeball = 0x1744,
        FACIAL_L_eyelidLower = 0x998C,
        FACIAL_L_eyelidLowerOuterSDK = 0xFE4C,
        FACIAL_L_eyelidLowerOuterAnalog = 0xB9AA,
        FACIAL_L_eyelashLowerOuter = 0xD7F6,
        FACIAL_L_eyelidLowerInnerSDK = 0xF151,
        FACIAL_L_eyelidLowerInnerAnalog = 0x8242,
        FACIAL_L_eyelashLowerInner = 0x4CCF,
        FACIAL_L_eyelidUpper = 0x97C1,
        FACIAL_L_eyelidUpperOuterSDK = 0xAF15,
        FACIAL_L_eyelidUpperOuterAnalog = 0x67FA,
        FACIAL_L_eyelashUpperOuter = 0x27B7,
        FACIAL_L_eyelidUpperInnerSDK = 0xD341,
        FACIAL_L_eyelidUpperInnerAnalog = 0xF092,
        FACIAL_L_eyelashUpperInner = 0x9B1F,
        FACIAL_L_eyesackUpperOuterBulge = 0xA559,
        FACIAL_L_eyesackUpperInnerBulge = 0x2F2A,
        FACIAL_L_eyesackUpperOuterFurrow = 0xC597,
        FACIAL_L_eyesackUpperInnerFurrow = 0x52A7,
        FACIAL_forehead = 0x9218,
        FACIAL_L_foreheadInner = 0x843,
        FACIAL_L_foreheadInnerBulge = 0x767C,
        FACIAL_L_foreheadOuter = 0x8DCB,
        FACIAL_skull = 0x4221,
        FACIAL_foreheadUpper = 0xF7D6,
        FACIAL_L_foreheadUpperInner = 0xCF13,
        FACIAL_L_foreheadUpperOuter = 0x509B,
        FACIAL_R_foreheadUpperInner = 0xCEF3,
        FACIAL_R_foreheadUpperOuter = 0x507B,
        FACIAL_L_temple = 0xAF79,
        FACIAL_L_ear = 0x19DD,
        FACIAL_L_earLower = 0x6031,
        FACIAL_L_masseter = 0x2810,
        FACIAL_L_jawRecess = 0x9C7A,
        FACIAL_L_cheekOuterSkin = 0x14A5,
        FACIAL_R_cheekLower = 0xF367,
        FACIAL_R_cheekLowerBulge1 = 0x599B,
        FACIAL_R_cheekLowerBulge2 = 0x599C,
        FACIAL_R_masseter = 0x810,
        FACIAL_R_jawRecess = 0x93D4,
        FACIAL_R_ear = 0x1137,
        FACIAL_R_earLower = 0x8031,
        FACIAL_R_eyesackLower = 0x777B,
        FACIAL_R_nasolabialBulge = 0xD61E,
        FACIAL_R_cheekOuter = 0xD32,
        FACIAL_R_cheekInner = 0x737C,
        FACIAL_R_noseUpper = 0x1CD6,
        FACIAL_R_foreheadInner = 0xE43,
        FACIAL_R_foreheadInnerBulge = 0x769C,
        FACIAL_R_foreheadOuter = 0x8FCB,
        FACIAL_R_cheekOuterSkin = 0xB334,
        FACIAL_R_eyesackUpperInnerFurrow = 0x9FAE,
        FACIAL_R_eyesackUpperOuterFurrow = 0x140F,
        FACIAL_R_eyesackUpperInnerBulge = 0xA359,
        FACIAL_R_eyesackUpperOuterBulge = 0x1AF9,
        FACIAL_R_nasolabialFurrow = 0x2CAA,
        FACIAL_R_temple = 0xAF19,
        FACIAL_R_eyeball = 0x1944,
        FACIAL_R_eyelidUpper = 0x7E14,
        FACIAL_R_eyelidUpperOuterSDK = 0xB115,
        FACIAL_R_eyelidUpperOuterAnalog = 0xF25A,
        FACIAL_R_eyelashUpperOuter = 0xE0A,
        FACIAL_R_eyelidUpperInnerSDK = 0xD541,
        FACIAL_R_eyelidUpperInnerAnalog = 0x7C63,
        FACIAL_R_eyelashUpperInner = 0x8172,
        FACIAL_R_eyelidLower = 0x7FDF,
        FACIAL_R_eyelidLowerOuterSDK = 0x1BD,
        FACIAL_R_eyelidLowerOuterAnalog = 0x457B,
        FACIAL_R_eyelashLowerOuter = 0xBE49,
        FACIAL_R_eyelidLowerInnerSDK = 0xF351,
        FACIAL_R_eyelidLowerInnerAnalog = 0xE13,
        FACIAL_R_eyelashLowerInner = 0x3322,
        FACIAL_L_lipUpperSDK = 0x8F30,
        FACIAL_L_lipUpperAnalog = 0xB1CF,
        FACIAL_L_lipUpperThicknessH = 0x37CE,
        FACIAL_L_lipUpperThicknessV = 0x38BC,
        FACIAL_lipUpperSDK = 0x1774,
        FACIAL_lipUpperAnalog = 0xE064,
        FACIAL_lipUpperThicknessH = 0x7993,
        FACIAL_lipUpperThicknessV = 0x7981,
        FACIAL_L_lipCornerSDK = 0xB1C,
        FACIAL_L_lipCornerAnalog = 0xE568,
        FACIAL_L_lipCornerThicknessUpper = 0x7BC,
        FACIAL_L_lipCornerThicknessLower = 0xDD42,
        FACIAL_R_lipUpperSDK = 0x7583,
        FACIAL_R_lipUpperAnalog = 0x51CF,
        FACIAL_R_lipUpperThicknessH = 0x382E,
        FACIAL_R_lipUpperThicknessV = 0x385C,
        FACIAL_R_lipCornerSDK = 0xB3C,
        FACIAL_R_lipCornerAnalog = 0xEE0E,
        FACIAL_R_lipCornerThicknessUpper = 0x54C3,
        FACIAL_R_lipCornerThicknessLower = 0x2BBA,
        MH_MulletRoot = 0x3E73,
        MH_MulletScaler = 0xA1C2,
        MH_Hair_Scale = 0xC664,
        MH_Hair_Crown = 0x1675,
        SM_Torch = 0x8D6,
        FX_Light = 0x8959,
        FX_Light_Scale = 0x5038,
        FX_Light_Switch = 0xE18E,
        BagRoot = 0xAD09,
        BagPivotROOT = 0xB836,
        BagPivot = 0x4D11,
        BagBody = 0xAB6D,
        BagBone_R = 0x937,
        BagBone_L = 0x991,
        SM_LifeSaver_Front = 0x9420,
        SM_R_Pouches_ROOT = 0x2962,
        SM_R_Pouches = 0x4141,
        SM_L_Pouches_ROOT = 0x2A02,
        SM_L_Pouches = 0x4B41,
        SM_Suit_Back_Flapper = 0xDA2D,
        SPR_CopRadio = 0x8245,
        SM_LifeSaver_Back = 0x2127,
        MH_BlushSlider = 0xA0CE,
        SKEL_Tail_01 = 0x347,
        SKEL_Tail_02 = 0x348,
        MH_L_Concertina_B = 0xC988,
        MH_L_Concertina_A = 0xC987,
        MH_R_Concertina_B = 0xC8E8,
        MH_R_Concertina_A = 0xC8E7,
        MH_L_ShoulderBladeRoot = 0x8711,
        MH_L_ShoulderBlade = 0x4EAF,
        MH_R_ShoulderBladeRoot = 0x3A0A,
        MH_R_ShoulderBlade = 0x54AF,
        FB_R_Ear_000 = 0x6CDF,
        SPR_R_Ear = 0x63B6,
        FB_L_Ear_000 = 0x6439,
        SPR_L_Ear = 0x5B10,
        FB_TongueA_000 = 0x4206,
        FB_TongueB_000 = 0x4207,
        FB_TongueC_000 = 0x4208,
        SKEL_L_Toe1 = 0x1D6B,
        SKEL_R_Toe1 = 0xB23F,
        SKEL_Tail_03 = 0x349,
        SKEL_Tail_04 = 0x34A,
        SKEL_Tail_05 = 0x34B,
        SPR_Gonads_ROOT = 0xBFDE,
        SPR_Gonads = 0x1C00,
        FB_L_Brow_Out_001 = 0xE3DB,
        FB_L_Lid_Upper_001 = 0xB2B6,
        FB_L_Eye_001 = 0x62AC,
        FB_L_CheekBone_001 = 0x542E,
        FB_L_Lip_Corner_001 = 0x74AC,
        FB_R_Lid_Upper_001 = 0xAA10,
        FB_R_Eye_001 = 0x6B52,
        FB_R_CheekBone_001 = 0x4B88,
        FB_R_Brow_Out_001 = 0x54C,
        FB_R_Lip_Corner_001 = 0x2BA6,
        FB_Brow_Centre_001 = 0x9149,
        FB_UpperLipRoot_001 = 0x4ED2,
        FB_UpperLip_001 = 0xF18F,
        FB_L_Lip_Top_001 = 0x4F37,
        FB_R_Lip_Top_001 = 0x4537,
        FB_Jaw_001 = 0xB4A0,
        FB_LowerLipRoot_001 = 0x4324,
        FB_LowerLip_001 = 0x508F,
        FB_L_Lip_Bot_001 = 0xB93B,
        FB_R_Lip_Bot_001 = 0xC33B,
        FB_Tongue_001 = 0xB987
    };



    public enum Rsc7LightType : byte
    {
        Point = 1,
        Spot = 2,
        Capsule = 4,
    }
    [TC(typeof(EXP))] public class Rsc7LightAttributes : Light, Rsc7Block
    {
        public ulong BlockLength => 168;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;

        public uint Unknown_0h { get; set; } // 0x00000000
        public uint Unknown_4h { get; set; } // 0x00000000
        public Vector3 Position { get; set; }
        public uint Unknown_14h { get; set; } // 0x00000000
        public byte ColorR { get; set; }
        public byte ColorG { get; set; }
        public byte ColorB { get; set; }
        public byte Flashiness { get; set; }
        public float Intensity { get; set; }
        public uint Flags { get; set; }
        public ushort BoneId { get; set; }
        public Rsc7LightType Type { get; set; }
        public byte GroupId { get; set; }
        public uint TimeFlags { get; set; }
        public float Falloff { get; set; }
        public float FalloffExponent { get; set; }
        public Vector3 CullingPlaneNormal { get; set; }
        public float CullingPlaneOffset { get; set; }
        public byte ShadowBlur { get; set; }
        public byte Unknown_45h { get; set; }
        public ushort Unknown_46h { get; set; }
        public uint Unknown_48h { get; set; } // 0x00000000
        public float VolumeIntensity { get; set; }
        public float VolumeSizeScale { get; set; }
        public byte VolumeOuterColorR { get; set; }
        public byte VolumeOuterColorG { get; set; }
        public byte VolumeOuterColorB { get; set; }
        public byte LightHash { get; set; }
        public float VolumeOuterIntensity { get; set; }
        public float CoronaSize { get; set; }
        public float VolumeOuterExponent { get; set; }
        public byte LightFadeDistance { get; set; }
        public byte ShadowFadeDistance { get; set; }
        public byte SpecularFadeDistance { get; set; }
        public byte VolumetricFadeDistance { get; set; }
        public float ShadowNearClip { get; set; }
        public float CoronaIntensity { get; set; }
        public float CoronaZBias { get; set; }
        public Vector3 Direction { get; set; }
        public Vector3 Tangent { get; set; }
        public float ConeInnerAngle { get; set; }
        public float ConeOuterAngle { get; set; }
        public Vector3 Extent { get; set; }
        public JenkHash ProjectedTextureHash { get; set; }
        public uint Unknown_A4h { get; set; } // 0x00000000

        public bool UpdateRenderable = false; //used by model light form


        public bool FlagShadowsStaticCasters => (Flags & 0x80) != 0;
        public bool FlagShadowsDynamicCasters => (Flags & 0x100) != 0;
        public bool FlagDisabled => (Flags & 0x8000) != 0;



        public Quaternion Orientation
        {
            get
            {
                Vector3 tx = new Vector3();
                Vector3 ty = new Vector3();

                switch (Type)
                {
                    case Rsc7LightType.Point:
                        return Quaternion.Identity;
                    case Rsc7LightType.Spot:
                        tx = Vector3.Normalize(Tangent);
                        ty = Vector3.Normalize(Vector3.Cross(Direction, Tangent));
                        break;
                    case Rsc7LightType.Capsule:
                        tx = -Vector3.Normalize(Tangent);
                        ty = Vector3.Normalize(Vector3.Cross(Direction, Tangent));
                        break;
                }

                var m = new Matrix4x4();
                m.Row1(new Vector4(tx, 0));
                m.Row2(new Vector4(ty, 0));
                m.Row3(new Vector4(Direction, 0));
                return Quaternion.CreateFromRotationMatrix(m);
            }
            set
            {
                var inv = Quaternion.Inverse(Orientation);
                var delta = value * inv;
                Direction = Vector3.Normalize(delta.Multiply(Direction));
                Tangent = Vector3.Normalize(delta.Multiply(Tangent));
            }
        }

        public void Read(Rsc7DataReader reader)
        {
            //read structure data
            Unknown_0h = reader.ReadUInt32();
            Unknown_4h = reader.ReadUInt32();
            Position = reader.ReadVector3();
            Unknown_14h = reader.ReadUInt32();
            ColorR = reader.ReadByte();
            ColorG = reader.ReadByte();
            ColorB = reader.ReadByte();
            Flashiness = reader.ReadByte();
            Intensity = reader.ReadSingle();
            Flags = reader.ReadUInt32();
            BoneId = reader.ReadUInt16();
            Type = (Rsc7LightType)reader.ReadByte();
            GroupId = reader.ReadByte();
            TimeFlags = reader.ReadUInt32();
            Falloff = reader.ReadSingle();
            FalloffExponent = reader.ReadSingle();
            CullingPlaneNormal = reader.ReadVector3();
            CullingPlaneOffset = reader.ReadSingle();
            ShadowBlur = reader.ReadByte();
            Unknown_45h = reader.ReadByte();
            Unknown_46h = reader.ReadUInt16();
            Unknown_48h = reader.ReadUInt32();
            VolumeIntensity = reader.ReadSingle();
            VolumeSizeScale = reader.ReadSingle();
            VolumeOuterColorR = reader.ReadByte();
            VolumeOuterColorG = reader.ReadByte();
            VolumeOuterColorB = reader.ReadByte();
            LightHash = reader.ReadByte();
            VolumeOuterIntensity = reader.ReadSingle();
            CoronaSize = reader.ReadSingle();
            VolumeOuterExponent = reader.ReadSingle();
            LightFadeDistance = reader.ReadByte();
            ShadowFadeDistance = reader.ReadByte();
            SpecularFadeDistance = reader.ReadByte();
            VolumetricFadeDistance = reader.ReadByte();
            ShadowNearClip = reader.ReadSingle();
            CoronaIntensity = reader.ReadSingle();
            CoronaZBias = reader.ReadSingle();
            Direction = reader.ReadVector3();
            Tangent = reader.ReadVector3();
            ConeInnerAngle = reader.ReadSingle();
            ConeOuterAngle = reader.ReadSingle();
            Extent = reader.ReadVector3();
            ProjectedTextureHash = reader.ReadUInt32();
            Unknown_A4h = reader.ReadUInt32();

            Params.Position = Position;
            Params.Direction = Direction;
            Params.TangentX = Tangent;
            Params.Intensity = Intensity;
            Params.Type = GetEngineLightType(Type);
            Params.Colour1 = new Vector3(ColorR, ColorG, ColorB) * Intensity * 0.2f / 255.0f;
            Params.Range = Falloff;
            Params.Power = FalloffExponent;
            Params.Angle1 = Math.Min(ConeInnerAngle, ConeOuterAngle) * 0.01745329f;
            Params.Angle2 = Math.Max(ConeInnerAngle, ConeOuterAngle) * 0.01745329f;
            Params.Extents = Extent * 0.5f;
            Params.CastShadows = FlagShadowsStaticCasters;// || FlagShadowsDynamicCasters;
            Params.ShadowNearClip = ShadowNearClip;// Falloff * 0.001f;
            UpdateBoundingBox();
        }
        public void Write(Rsc7DataWriter writer)
        {
            writer.WriteUInt32(Unknown_0h);
            writer.WriteUInt32(Unknown_4h);
            writer.WriteVector3(Position);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteByte(ColorR);
            writer.WriteByte(ColorG);
            writer.WriteByte(ColorB);
            writer.WriteByte(Flashiness);
            writer.WriteSingle(Intensity);
            writer.WriteUInt32(Flags);
            writer.WriteUInt16(BoneId);
            writer.WriteByte((byte)Type);
            writer.WriteByte(GroupId);
            writer.WriteUInt32(TimeFlags);
            writer.WriteSingle(Falloff);
            writer.WriteSingle(FalloffExponent);
            writer.WriteVector3(CullingPlaneNormal);
            writer.WriteSingle(CullingPlaneOffset);
            writer.WriteByte(ShadowBlur);
            writer.WriteByte(Unknown_45h);
            writer.WriteUInt16(Unknown_46h);
            writer.WriteUInt32(Unknown_48h);
            writer.WriteSingle(VolumeIntensity);
            writer.WriteSingle(VolumeSizeScale);
            writer.WriteByte(VolumeOuterColorR);
            writer.WriteByte(VolumeOuterColorG);
            writer.WriteByte(VolumeOuterColorB);
            writer.WriteByte(LightHash);
            writer.WriteSingle(VolumeOuterIntensity);
            writer.WriteSingle(CoronaSize);
            writer.WriteSingle(VolumeOuterExponent);
            writer.WriteByte(LightFadeDistance);
            writer.WriteByte(ShadowFadeDistance);
            writer.WriteByte(SpecularFadeDistance);
            writer.WriteByte(VolumetricFadeDistance);
            writer.WriteSingle(ShadowNearClip);
            writer.WriteSingle(CoronaIntensity);
            writer.WriteSingle(CoronaZBias);
            writer.WriteVector3(Direction);
            writer.WriteVector3(Tangent);
            writer.WriteSingle(ConeInnerAngle);
            writer.WriteSingle(ConeOuterAngle);
            writer.WriteVector3(Extent);
            writer.WriteUInt32(ProjectedTextureHash);
            writer.WriteUInt32(Unknown_A4h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Position = reader.ReadVector3("Position");
            var colour = reader.ReadColour("Colour");
            ColorR = colour.R;
            ColorG = colour.G;
            ColorB = colour.B;
            Flashiness = reader.ReadByte("Flashiness");
            Intensity = reader.ReadSingle("Intensity");
            Flags = reader.ReadUInt32("Flags");
            BoneId = reader.ReadUInt16("BoneId");
            Type = reader.ReadEnum<Rsc7LightType>("Type");
            GroupId = reader.ReadByte("GroupId");
            TimeFlags = reader.ReadUInt32("TimeFlags");
            Falloff = reader.ReadSingle("Falloff");
            FalloffExponent = reader.ReadSingle("FalloffExponent");
            CullingPlaneNormal = reader.ReadVector3("CullingPlaneNormal");
            CullingPlaneOffset = reader.ReadSingle("CullingPlaneOffset");
            Unknown_45h = reader.ReadByte("Unknown45");
            Unknown_46h = reader.ReadUInt16("Unknown46");
            VolumeIntensity = reader.ReadSingle("VolumeIntensity");
            VolumeSizeScale = reader.ReadSingle("VolumeSizeScale");
            var vcolour = reader.ReadColour("VolumeOuterColour");
            VolumeOuterColorR = vcolour.R;
            VolumeOuterColorG = vcolour.G;
            VolumeOuterColorB = vcolour.B;
            LightHash = reader.ReadByte("LightHash");
            VolumeOuterIntensity = reader.ReadSingle("VolumeOuterIntensity");
            CoronaSize = reader.ReadSingle("CoronaSize");
            VolumeOuterExponent = reader.ReadSingle("VolumeOuterExponent");
            LightFadeDistance = reader.ReadByte("LightFadeDistance");
            ShadowBlur = reader.ReadByte("ShadowBlur");
            ShadowFadeDistance = reader.ReadByte("ShadowFadeDistance");
            SpecularFadeDistance = reader.ReadByte("SpecularFadeDistance");
            VolumetricFadeDistance = reader.ReadByte("VolumetricFadeDistance");
            ShadowNearClip = reader.ReadSingle("ShadowNearClip");
            CoronaIntensity = reader.ReadSingle("CoronaIntensity");
            CoronaZBias = reader.ReadSingle("CoronaZBias");
            Direction = reader.ReadVector3("Direction");
            Tangent = reader.ReadVector3("Tangent");
            ConeInnerAngle = reader.ReadSingle("ConeInnerAngle");
            ConeOuterAngle = reader.ReadSingle("ConeOuterAngle");
            Extent = reader.ReadVector3("Extent");
            ProjectedTextureHash = reader.ReadJenkHash("ProjectedTextureHash");
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteVector3("Position", Position);
            writer.WriteColour("Colour", new Colour(ColorR, ColorG, ColorB));
            writer.WriteByte("Flashiness", Flashiness);
            writer.WriteSingle("Intensity", Intensity);
            writer.WriteUInt32("Flags", Flags);
            writer.WriteUInt16("BoneId", BoneId);
            writer.WriteEnum("Type", Type);
            writer.WriteByte("GroupId", GroupId);
            writer.WriteUInt32("TimeFlags", TimeFlags);
            writer.WriteSingle("Falloff", Falloff);
            writer.WriteSingle("FalloffExponent", FalloffExponent);
            writer.WriteVector3("CullingPlaneNormal", CullingPlaneNormal);
            writer.WriteSingle("CullingPlaneOffset", CullingPlaneOffset);
            writer.WriteByte("Unknown45", Unknown_45h);
            writer.WriteUInt16("Unknown46", Unknown_46h);
            writer.WriteSingle("VolumeIntensity", VolumeIntensity);
            writer.WriteSingle("VolumeSizeScale", VolumeSizeScale);
            writer.WriteColour("VolumeOuterColour", new Colour(VolumeOuterColorR, VolumeOuterColorG, VolumeOuterColorB));
            writer.WriteByte("LightHash", LightHash);
            writer.WriteSingle("VolumeOuterIntensity", VolumeOuterIntensity);
            writer.WriteSingle("CoronaSize", CoronaSize);
            writer.WriteSingle("VolumeOuterExponent", VolumeOuterExponent);
            writer.WriteByte("LightFadeDistance", LightFadeDistance);
            writer.WriteByte("ShadowBlur", ShadowBlur);
            writer.WriteByte("ShadowFadeDistance", ShadowFadeDistance);
            writer.WriteByte("SpecularFadeDistance", SpecularFadeDistance);
            writer.WriteByte("VolumetricFadeDistance", VolumetricFadeDistance);
            writer.WriteSingle("ShadowNearClip", ShadowNearClip);
            writer.WriteSingle("CoronaIntensity", CoronaIntensity);
            writer.WriteSingle("CoronaZBias", CoronaZBias);
            writer.WriteVector3("Direction", Direction);
            writer.WriteVector3("Tangent", Tangent);
            writer.WriteSingle("ConeInnerAngle", ConeInnerAngle);
            writer.WriteSingle("ConeOuterAngle", ConeOuterAngle);
            writer.WriteVector3("Extent", Extent);
            writer.WriteJenkHash("ProjectedTextureHash", ProjectedTextureHash);
        }

        public void AttachToSkeleton(Rsc7Skeleton s)
        {
            if (s == null) return;
            if (s.BonesMap == null) return;
            if (s.BonesMap.TryGetValue(BoneId, out var bone))
            {
                Params.BoneIndex = bone.Index;
                Params.UseBone = true;
            }
        }

        public bool IsActive(int h)
        {
            if (FlagDisabled) return false;
            if ((h < 0) || (h > 23)) return true;
            return ((TimeFlags >> h) & 1) == 1;
        }


        public static LightType GetEngineLightType(Rsc7LightType t)
        {
            switch (t)
            {
                default:
                case Rsc7LightType.Spot: return LightType.Spot;
                case Rsc7LightType.Point: return LightType.Point;
                case Rsc7LightType.Capsule: return LightType.Capsule;
            }
        }

    }



}
