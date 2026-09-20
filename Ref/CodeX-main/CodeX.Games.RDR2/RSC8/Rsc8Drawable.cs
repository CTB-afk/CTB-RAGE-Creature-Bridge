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

namespace CodeX.Games.RDR2.RSC8
{
    [TC(typeof(EXP))] public class Rsc8DrawableDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong Unknown_10h { get; set; }
        public ulong Unknown_18h { get; set; }
        public Rsc8Arr<JenkHash> Hashes { get; set; }
        public Rsc8PtrArr<Rsc8Drawable> Drawables { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Drawables = reader.ReadPtrArr<Rsc8Drawable>();

            if ((Hashes.Items != null) && (Drawables.Items != null))
            {
                var imax = Math.Min(Hashes.Items.Length, Drawables.Items.Length);
                for (int i = 0; i < imax; i++)
                {
                    Drawables.Items[i].NameHash = Hashes.Items[i];
                }
            }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Drawables);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc8Drawable>("Drawables"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 1);
            writer.WriteNodeArray("Drawables", Drawables.Items);
        }


        public void Build(IEnumerable<Rsc8Drawable> drawables)
        {
            var list = new List<Tuple<JenkHash, Rsc8Drawable>>();
            foreach (var d in drawables)
            {
                list.Add(new Tuple<JenkHash, Rsc8Drawable>(d.NameHash, d));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var drbarr = new Rsc8Drawable[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                drbarr[i] = item.Item2;
            }

            Hashes = new Rsc8Arr<JenkHash>(hasharr);
            Drawables = new Rsc8PtrArr<Rsc8Drawable>(drbarr);
        }

    }
    [TC(typeof(EXP))] public class Rsc8Drawable : Rsc8DrawableBase
    {
        public override ulong BlockLength => base.BlockLength + 32;
        public ulong Unknown_B0h { get; set; }
        public Rsc8Ptr<Rsc8Bounds> Bounds { get; set; }
        public Rsc8Ptr<Rsc8SamplerDictionary> SamplerDictionaryRef { get; set; }
        public ulong Unknown_C8h { get; set; }

        public Rsc8SamplerDictionary SamplerDictionary { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            Unknown_B0h = reader.ReadUInt64();
            Bounds = reader.ReadPtr(Rsc8Bounds.Create);
            SamplerDictionaryRef = reader.ReadPtr<Rsc8SamplerDictionary>();
            Unknown_C8h = reader.ReadUInt64();

            Collider = Bounds.Item;
            if (Bounds.Item != null)
            {
                Bounds.Item.Owner = this;
            }
            if (SamplerDictionaryRef.Item != null)
            {
                SamplerDictionary = SamplerDictionaryRef.Item;
                SamplerDictionary.Owner = this;
            }

            //if (Unknown_B0h != 0)
            //{ }
            //if (Unknown_C8h != 0)
            //{ }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);

            writer.WriteUInt64(Unknown_B0h);
            writer.WritePtr(Bounds);
            writer.WritePtr(SamplerDictionaryRef);
            writer.WriteUInt64(Unknown_C8h);
        }

        public override void Read(MetaNodeReader reader)
        {
            base.Read(reader);
            Bounds = new(reader.ReadNode("Bounds", Rsc8Bounds.Create));
            SamplerDictionaryRef = new(reader.ReadNode<Rsc8SamplerDictionary>("SamplerDictionary"));
            Collider = Bounds.Item;
            SamplerDictionary = SamplerDictionaryRef.Item;
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("@version", 1);
            base.Write(writer);
            writer.WriteNode("Bounds", Bounds.Item);
            writer.WriteNode("SamplerDictionary", SamplerDictionaryRef.Item);
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawablePtfx : Rsc8DrawableBase
    {
        public override ulong BlockLength => base.BlockLength + 8;

        public ulong UnkPointer { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);

            UnkPointer = reader.ReadUInt64(); //TODO: is this still right??
            if (UnkPointer != 0)
            { }

        }
        public override void Write(Rsc8DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public override void Read(MetaNodeReader reader)
        {
        }
        public override void Write(MetaNodeWriter writer)
        {
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableBase : Piece, Rsc8Block
    {
        public virtual ulong BlockLength => 176;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8BlockMap> BlockMap { get; set; }
        public Rsc8Ptr<Rsc8ShaderGroup> ShaderGroup { get; set; }
        public Rsc8Ptr<Rsc8Skeleton> SkeletonData { get; set; } // m_skeletonData
        public Vector3 BoundingSphereCenter { get; set; }
        public float BoundingSphereRadius { get; set; }
        public Vector3 BoundingBoxMin { get; set; }
        public uint Unknown_3Ch { get; set; }
        public Vector3 BoundingBoxMax { get; set; }
        public uint Unknown_4Ch { get; set; }
        public Rsc8Ptr<Rsc8DrawableLod> LodHigh { get; set; }
        public Rsc8Ptr<Rsc8DrawableLod> LodMed { get; set; }
        public Rsc8Ptr<Rsc8DrawableLod> LodLow { get; set; }
        public Rsc8Ptr<Rsc8DrawableLod> LodVlow { get; set; }
        public float LodDistHigh { get; set; }
        public float LodDistMed { get; set; }
        public float LodDistLow { get; set; }
        public float LodDistVlow { get; set; }
        public uint MaskAndFlagsHigh { get; set; }
        public uint MaskAndFlagsMed { get; set; }
        public uint MaskAndFlagsLow { get; set; }
        public uint MaskAndFlagsVlow { get; set; }
        public Rsc8Ptr<Rsc8JointLimits> JointLimitData { get; set; } // m_jointLimitData
        public uint Unknown_98h { get; set; }
        public ushort NumExtraSkeletons { get; set; } // 0x0000
        public ushort Unknown_9Eh { get; set; } // Pad2
        public Rsc8RawPtrArr<Rsc8Skeleton> ExtraSkeletonRefs { get; set; }
        public Rsc8Str NameRef { get; set; }

        public Rsc8Skeleton[] ExtraSkeletons { get; set; }
        public JenkHash NameHash { get; set; }

        public byte FlagsHigh
        {
            get { return (byte)(MaskAndFlagsHigh & 0xFF); }
            set { MaskAndFlagsHigh = (MaskAndFlagsHigh & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsMed
        {
            get { return (byte)(MaskAndFlagsMed & 0xFF); }
            set { MaskAndFlagsMed = (MaskAndFlagsMed & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsLow
        {
            get { return (byte)(MaskAndFlagsLow & 0xFF); }
            set { MaskAndFlagsLow = (MaskAndFlagsLow & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte FlagsVlow
        {
            get { return (byte)(MaskAndFlagsVlow & 0xFF); }
            set { MaskAndFlagsVlow = (MaskAndFlagsVlow & 0xFFFFFF00) + (value & 0xFFu); }
        }
        public byte MaskHigh
        {
            get { return (byte)((MaskAndFlagsHigh >> 8) & 0xFF); }
            set { MaskAndFlagsHigh = (MaskAndFlagsHigh & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte MaskMed
        {
            get { return (byte)((MaskAndFlagsMed >> 8) & 0xFF); }
            set { MaskAndFlagsMed = (MaskAndFlagsMed & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte MaskLow
        {
            get { return (byte)((MaskAndFlagsLow >> 8) & 0xFF); }
            set { MaskAndFlagsLow = (MaskAndFlagsLow & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }
        public byte MaskVlow
        {
            get { return (byte)((MaskAndFlagsVlow >> 8) & 0xFF); }
            set { MaskAndFlagsVlow = (MaskAndFlagsVlow & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
        }



        public virtual void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            BlockMap = reader.ReadPtr<Rsc8BlockMap>();
            ShaderGroup = reader.ReadPtr<Rsc8ShaderGroup>();
            SkeletonData = reader.ReadPtr<Rsc8Skeleton>();  // m_skeletonData
            BoundingSphereCenter = reader.ReadVector3();
            BoundingSphereRadius = reader.ReadSingle();
            BoundingBoxMin = reader.ReadVector3();
            Unknown_3Ch = reader.ReadUInt32();
            BoundingBoxMax = reader.ReadVector3();
            Unknown_4Ch = reader.ReadUInt32();
            LodHigh = reader.ReadPtr<Rsc8DrawableLod>();
            LodMed = reader.ReadPtr<Rsc8DrawableLod>();
            LodLow = reader.ReadPtr<Rsc8DrawableLod>();
            LodVlow = reader.ReadPtr<Rsc8DrawableLod>();
            LodDistHigh = reader.ReadSingle();
            LodDistMed = reader.ReadSingle();
            LodDistLow = reader.ReadSingle();
            LodDistVlow = reader.ReadSingle();
            MaskAndFlagsHigh = reader.ReadUInt32();
            MaskAndFlagsMed = reader.ReadUInt32();
            MaskAndFlagsLow = reader.ReadUInt32();
            MaskAndFlagsVlow = reader.ReadUInt32();
            JointLimitData = reader.ReadPtr<Rsc8JointLimits>(); // m_jointLimitData
            Unknown_98h = reader.ReadUInt32();
            NumExtraSkeletons = reader.ReadUInt16();
            Unknown_9Eh = reader.ReadUInt16(); // Pad2
            ExtraSkeletonRefs = reader.ReadRawPtrArrPtr<Rsc8Skeleton>();
            NameRef = reader.ReadStr();
            Name = NameRef.Value;

            if (NumExtraSkeletons > 0)
            {
                ExtraSkeletonRefs = reader.ReadRawPtrArrItems(ExtraSkeletonRefs, NumExtraSkeletons);
                ExtraSkeletons = ExtraSkeletonRefs.Items;
            }

            Lods = new[] { LodHigh.Item, LodMed.Item, LodLow.Item, LodVlow.Item };
            if (LodHigh.Item != null) LodHigh.Item.LodDist = LodDistHigh;
            if (LodMed.Item != null) LodMed.Item.LodDist = LodDistMed;
            if (LodLow.Item != null) LodLow.Item.LodDist = LodDistLow;
            if (LodVlow.Item != null) LodVlow.Item.LodDist = LodDistVlow;

            UpdateAllModels();

            SetSkeleton(SkeletonData.Item);

            AssignShaders();

            CreateTexturePack(reader.FileEntry);

            UpdateBounds();

            //BoundingBox = new BoundingBox(BoundingBoxMin, BoundingBoxMax);
            //BoundingSphere = new BoundingSphere(BoundingCenter, BoundingSphereRadius);
            BoundingSphere = new BoundingSphere(BoundingBox.Center, BoundingSphereRadius);//is this necessary?


            //if (Unknown_3Ch != 0)
            //{ }//no hits
            //if (Unknown_4Ch != 0)
            //{ }//no hits
            //if (Unknown_98h != 0)
            //{ }//no hits
            //if (Unknown_9Eh != 0)
            //{ }//no hits
            //BuildMasks();
            //DebugSkeletons(reader);
        }
        public virtual void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(BlockMap);
            writer.WritePtr(ShaderGroup);
            writer.WritePtr(SkeletonData);
            writer.WriteVector3(BoundingSphereCenter);
            writer.WriteSingle(BoundingSphereRadius);
            writer.WriteVector3(BoundingBoxMin);
            writer.WriteUInt32(Unknown_3Ch);
            writer.WriteVector3(BoundingBoxMax);
            writer.WriteUInt32(Unknown_4Ch);
            writer.WritePtr(LodHigh);
            writer.WritePtr(LodMed);
            writer.WritePtr(LodLow);
            writer.WritePtr(LodVlow);
            writer.WriteSingle(LodDistHigh);
            writer.WriteSingle(LodDistMed);
            writer.WriteSingle(LodDistLow);
            writer.WriteSingle(LodDistVlow);
            writer.WriteUInt32(MaskAndFlagsHigh);
            writer.WriteUInt32(MaskAndFlagsMed);
            writer.WriteUInt32(MaskAndFlagsLow);
            writer.WriteUInt32(MaskAndFlagsVlow);
            writer.WritePtr(JointLimitData);
            writer.WriteUInt32(Unknown_98h);
            writer.WriteUInt16(NumExtraSkeletons);
            writer.WriteUInt16(Unknown_9Eh);
            writer.WriteRawPtrArr(ExtraSkeletonRefs);
            writer.WriteStr(NameRef);

        }

        public override void Read(MetaNodeReader reader)
        {
            NameRef = new Rsc8Str(reader.ReadString("Name"));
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
            ShaderGroup = new(reader.ReadNode<Rsc8ShaderGroup>("ShaderGroup"));
            SkeletonData = new(reader.ReadNode<Rsc8Skeleton>("Skeleton"));
            JointLimitData = new(reader.ReadNode<Rsc8JointLimits>("Joints"));
            LodHigh = new(reader.ReadNode<Rsc8DrawableLod>("LodHigh"));
            LodMed = new(reader.ReadNode<Rsc8DrawableLod>("LodMed"));
            LodLow = new(reader.ReadNode<Rsc8DrawableLod>("LodLow"));
            LodVlow = new(reader.ReadNode<Rsc8DrawableLod>("LodVlow"));
            ExtraSkeletonRefs = new(reader.ReadNodeArray<Rsc8Skeleton>("ExtraSkeletons"));
            Name = NameRef.Value;
            Skeleton = SkeletonData.Item;
            ExtraSkeletons = ExtraSkeletonRefs.Items;
            NumExtraSkeletons = (ushort)(ExtraSkeletons?.Length ?? 0);
            BuildMasks();
        }
        public override void Write(MetaNodeWriter writer)
        {
            if (Name != null) writer.WriteString("Name", Name);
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
            writer.WriteNode("Skeleton", SkeletonData.Item);
            writer.WriteNode("Joints", JointLimitData.Item);
            writer.WriteNode("LodHigh", LodHigh.Item);
            writer.WriteNode("LodMed", LodMed.Item);
            writer.WriteNode("LodLow", LodLow.Item);
            writer.WriteNode("LodVlow", LodVlow.Item);
            writer.WriteNodeArray("ExtraSkeletons", ExtraSkeletonRefs.Items);
        }


        public void AssignShaders()
        {
            var shaders = ShaderGroup.Item?.Shaders.Items;
            if ((shaders != null) && (AllModels != null))
            {
                for (int m = 0; m < AllModels.Length; m++)
                {
                    var model = AllModels[m] as Rsc8DrawableModel;
                    if (model?.Meshes != null)
                    {
                        var isskin = (model.HasSkin == 1);// && (model.BoneMapping.Items != null);
                        for (int n = 0; n < model.Meshes.Length; n++)
                        {
                            var geom = model.Meshes[n] as Rsc8DrawableGeometry;
                            if (geom != null)
                            {
                                geom.IsSkin = isskin;
                                var sid = geom.ShaderID;
                                var s = (sid < shaders.Length) ? shaders[sid] : null;
                                geom.SetShaderRef(s);
                            }
                        }
                    }
                }
            }
        }

        public void SetSkeleton(Rsc8Skeleton skel)
        {
            Skeleton = skel;
            if (skel == null) return;
            if (AllModels == null) return;

            var ptag = skel.ParentBoneTag;
            var bones = skel.Bones;
            var bonesmap = skel.BonesMap;

            foreach (Rsc8DrawableModel model in AllModels)
            {
                if (model == null) continue;
                if (model.Meshes == null) continue;

                var boneidx = model.BoneIndex;
                if ((model.HasSkin == 0) && (bones != null) && (boneidx < bones.Length))
                {
                    foreach (var mesh in model.Meshes)
                    {
                        mesh.BoneIndex = boneidx;
                    }
                }
                if (model.HasSkin == 1)
                {
                    var bonemap = model.BoneMapping.Items;
                    if (bonemap != null)
                    {
                        var boneinds = new int[bonemap.Length];
                        var skinok = (ptag == 0); //don't try attach to non-root skeletons! do this later in RDR2Peds
                        if (skinok && (bonesmap != null))
                        {
                            for (int i = 0; i < boneinds.Length; i++)
                            {
                                var bonetag = bonemap[i];
                                if (bonesmap.TryGetValue(bonetag, out var newbone))
                                {
                                    boneinds[i] = newbone.Index;
                                }
                                else
                                {
                                    boneinds[i] = 0;//don't go here really
                                }
                            }
                            model.Rig = new SkeletonRig(skel, true, boneinds);
                        }

                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh == null) continue;
                            mesh.RigMode = MeshRigMode.ModelRig;
                            mesh.IsSkin = skinok;
                        }
                    }
                    else
                    {
                        model.Rig = new SkeletonRig(skel, true);
                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh == null) continue;
                            mesh.RigMode = MeshRigMode.ModelRig;
                            mesh.IsSkin = true;
                        }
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
            var hmask = (LodDistHigh > 0) ? BuildMask(LodHigh.Item?.ModelsData.Items) : (byte)0;
            var mmask = (LodDistMed > 0) ? BuildMask(LodMed.Item?.ModelsData.Items) : (byte)0;
            var lmask = (LodDistLow > 0) ? BuildMask(LodLow.Item?.ModelsData.Items) : (byte)0;
            var vmask = (LodDistVlow > 0) ? BuildMask(LodVlow.Item?.ModelsData.Items) : (byte)0;

            ////just testing
            //if (hmask != MaskHigh)
            //{ }//no hits
            //if (mmask != MaskMed)
            //{ }//no hits
            //if (lmask != MaskLow)
            //{ }//no hits
            //if (vmask != MaskVlow)
            //{ }//no hits

            MaskHigh = hmask;
            MaskMed = mmask;
            MaskLow = lmask;
            MaskVlow = vmask;

        }
        private byte BuildMask(Rsc8DrawableModel[] models)
        {
            byte mask = 0;
            if (models != null)
            {
                foreach (var model in models)
                {
                    mask = (byte)(mask | model.Mask);
                }
            }
            return mask;
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableLod : PieceLod, Rsc8Block
    {
        public ulong BlockLength => 16;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public Rsc8PtrArr<Rsc8DrawableModel> ModelsData { get; set; }

        public void Read(Rsc8DataReader reader)
        {
            ModelsData = reader.ReadPtrArr<Rsc8DrawableModel>();
            Models = ModelsData.Items;
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WritePtrArr(ModelsData);
        }

        public override void Read(MetaNodeReader reader)
        {
            ModelsData = new(reader.ReadNodeArray<Rsc8DrawableModel>("Models"));
            Models = ModelsData.Items;
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Models", Models);
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableModel : Model, Rsc8Block
    {
        public ulong BlockLength => 64;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT { get; set; } = 0x0000000140610A98;
        public Rsc8PtrArr<Rsc8DrawableGeometry> Geometries { get; set; }    // m_geometries
        public Rsc8RawArr<BoundingBox4> GeometryBounds { get; set; }    // m_geometryBounds
        public Rsc8RawArr<ushort> ShaderMappings { get; set; }     // m_shaderMappings
        public Rsc8RawArr<ushort> BoneMapping { get; set; } //only in meta ped components (.#dd/.#ft)
        public byte BonesCount { get; set; } //bones count
        public byte HasSkin { get; set; } //only 0 or 1
        public byte BindUnk { get; set; } //always 0
        public byte BoneIndex { get; set; }
        public byte Mask { get; set; }
        public byte Flags { get; set; }
        public ushort ShaderMappingCount { get; set; } //always equal to Geometries.Count
        public ulong Unknown_38h { get; set; } // 0x0000000000000000


        public BoundingBox BoundingBox { get; set; }//created from first GeometryBounds item

        public void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();                         // rage::grmModel
            Geometries = reader.ReadPtrArr<Rsc8DrawableGeometry>();// m_geometries
            GeometryBounds = reader.ReadRawArrPtr<BoundingBox4>();// m_geometryBounds
            ShaderMappings = reader.ReadRawArrPtr<ushort>();    // m_shaderMappings
            BoneMapping = reader.ReadRawArrPtr<ushort>();
            BonesCount = reader.ReadByte();
            HasSkin = reader.ReadByte();
            BindUnk = reader.ReadByte();
            BoneIndex = reader.ReadByte();
            Mask = reader.ReadByte();
            Flags = reader.ReadByte();
            ShaderMappingCount = reader.ReadUInt16();       // m_shaderMappingCount
            Unknown_38h = reader.ReadUInt64();

            var geomCount = Geometries.Count;
            var boundsCount = (uint)(geomCount > 1 ? geomCount + 1 : geomCount);
            GeometryBounds = reader.ReadRawArrItems(GeometryBounds, boundsCount);
            ShaderMappings = reader.ReadRawArrItems(ShaderMappings, ShaderMappingCount);
            BoneMapping = reader.ReadRawArrItems(BoneMapping, BonesCount);

            Meshes = Geometries.Items;

            RenderInMainView = ((Mask & 0x1) > 0);
            RenderInShadowView = ((Mask & 0x2) > 0);
            RenderInEnvmapView = ((Mask & 0x4) > 0);

            if (Geometries.Items != null)
            {
                var smap = ShaderMappings.Items;
                var bdat = GeometryBounds.Items;
                for (int i = 0; i < Geometries.Items.Length; i++)
                {
                    var geom = Geometries.Items[i];
                    if (geom != null)
                    {
                        geom.ShaderID = ((smap != null) && (i < smap.Length)) ? smap[i] : (ushort)0;
                        geom.AABB = (bdat != null) ? ((bdat.Length > 1) && ((i + 1) < bdat.Length)) ? bdat[i + 1] : bdat[0] : new BoundingBox4();
                        
                        geom.BoundingBox = new BoundingBox(geom.AABB.Min.XYZ(), geom.AABB.Max.XYZ());
                        geom.BoundingSphere = new BoundingSphere(geom.BoundingBox.Center, geom.BoundingBox.Size.Length() * 0.5f);
                    }
                }
                if ((bdat != null) && (bdat.Length > 0))
                {
                    ref var bb = ref bdat[0];
                    BoundingBox = new BoundingBox(bb.Min.XYZ(), bb.Max.XYZ());
                }
            }


            //if (SkeletonBindUnk2 != 0)
            //{ }//no hits
            //switch (Flags)
            //{
            //    case 0:
            //    case 1://skin?
            //        break;
            //    default:
            //        break;//no hits
            //}
            //switch (HasSkin)
            //{
            //    case 0:
            //    case 1:
            //        break;
            //    default:
            //        break;//no hits
            //}
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtrArr(Geometries);
            writer.WriteRawArrPtr(GeometryBounds);
            writer.WriteRawArrPtr(ShaderMappings);
            writer.WriteRawArrPtr(BoneMapping);
            writer.WriteByte(BonesCount);
            writer.WriteByte(HasSkin);
            writer.WriteByte(BindUnk);
            writer.WriteByte(BoneIndex);
            writer.WriteByte(Mask);
            writer.WriteByte(Flags);
            writer.WriteUInt16(ShaderMappingCount);
            writer.WriteUInt64(Unknown_38h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Mask = reader.ReadByte("Mask", 0xFF);
            Flags = reader.ReadByte("Flags");
            HasSkin = reader.ReadBool("HasSkin") ? (byte)1 : (byte)0;
            BoneIndex = reader.ReadByte("BoneIndex");
            BoneMapping = new(reader.ReadUInt16Array("BoneMapping"));
            BoundingBox = new BoundingBox(reader.ReadVector3("BoundingBoxMin"), reader.ReadVector3("BoundingBoxMax"));
            Geometries = new(reader.ReadNodeArray<Rsc8DrawableGeometry>("Geometries"));

            var geoms = Geometries.Items;
            var gcnt = geoms?.Length ?? 0;
            var smaps = (gcnt > 0) ? new ushort[gcnt] : null;
            var boundsCount = (uint)(gcnt > 1 ? gcnt + 1 : gcnt);
            var bndoff = (gcnt > 1) ? 1 : 0;
            var gbnds = new BoundingBox4[boundsCount];
            gbnds[0] = new BoundingBox4(BoundingBox);
            for (int i = 0; i < gcnt; i++)
            {
                smaps[i] = geoms[i].ShaderID;
                gbnds[i + bndoff] = geoms[i].AABB;
            }
            GeometryBounds = new(gbnds);
            ShaderMappings = new(smaps);
            ShaderMappingCount = (ushort)gcnt;
            BonesCount = (byte)(BoneMapping.Items?.Length ?? 0);
        }
        public override void Write(MetaNodeWriter writer)
        {
            if (Mask != 0xFF) writer.WriteByte("Mask", Mask);
            if (Flags != 0) writer.WriteByte("Flags", Flags);
            if (HasSkin == 1) writer.WriteBool("HasSkin", true);
            if (BoneIndex != 0) writer.WriteByte("BoneIndex", BoneIndex);
            writer.WriteUInt16Array("BoneMapping", BoneMapping.Items);
            writer.WriteVector3("BoundingBoxMin", BoundingBox.Minimum);
            writer.WriteVector3("BoundingBoxMax", BoundingBox.Maximum);
            writer.WriteNodeArray("Geometries", Geometries.Items);
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableGeometry : Mesh, Rsc8Block
    {
        public ulong BlockLength => 64;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8DrawableVertexBuffer> VertexBuffer { get; set; }
        public Rsc8Ptr<Rsc8DrawableIndexBuffer> IndexBuffer { get; set; }
        public ulong BoneIdsPointer { get; set; }
        public ulong Unknown_20h { get; set; }
        public uint Unknown_28h { get; set; }
        public ushort BonesCount { get; set; }
        public ushort Unknown_2Eh { get; set; }
        public uint Unknown_30h { get; set; }
        public uint Unknown_34h { get; set; }
        public ulong Unknown_38h { get; set; }

        public Rsc8Shader ShaderRef { get; set; }//written by parent DrawableBase, using ShaderID
        public ushort ShaderID { get; set; }//read/written by parent model
        public BoundingBox4 AABB { get; set; }//read/written by parent model


        private void TestGeometryUnknowns()
        {
            if (BoneIdsPointer != 0)
            { } //no hits
            if (Unknown_20h != 0)
            { } //no hits
            if (Unknown_28h != 0)
            { } //no hits
            switch (Unknown_2Eh)
            {
                case 0:
                case 1:// reg_gri_snowafterwinter2.ydr
                case 2:// reg_bgv_glacier_int_05.ydr
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                case 11:
                case 12:
                case 13:
                case 14:
                case 15:
                case 16:
                case 17:
                case 18:
                case 19:
                case 20:
                case 21:
                case 22:
                case 23:
                case 24:
                case 25:// win_wnt1_int06_12_04.ydr
                case 26:
                case 27:
                case 28:
                case 29:
                case 30:
                case 31:
                case 32:
                case 33:
                case 34:
                case 35:
                case 36:// win_08.ydr
                case 37:
                case 38:
                case 39:
                case 40:
                case 41:
                case 42:
                case 43:
                case 44:
                case 45:
                case 46:
                case 47:
                case 48:
                case 49:
                case 50:
                    //+more...
                    break;
                default:
                    break;
            }
            switch (Unknown_30h)
            {
                case 0:
                case 128:// reg_gri_snowafterwinter2.ydr
                case 64:// reg_gri_snowafterwinter2.ydr
                case 4:// planter_01a.yft
                    break;
                default:
                    break;
            }
            if (Unknown_34h != 0)
            { } //no hits
            if (Unknown_38h != 0)
            { } //no hits
        }

        public void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            VertexBuffer = reader.ReadPtr<Rsc8DrawableVertexBuffer>();
            IndexBuffer = reader.ReadPtr<Rsc8DrawableIndexBuffer>();
            BoneIdsPointer = reader.ReadUInt64();//TODO: read bone IDs array
            Unknown_20h = reader.ReadUInt64(); // 0x20
            Unknown_28h = reader.ReadUInt32();
            BonesCount = reader.ReadUInt16();
            Unknown_2Eh = reader.ReadUInt16();
            Unknown_30h = reader.ReadUInt32();
            Unknown_34h = reader.ReadUInt32();
            Unknown_38h = reader.ReadUInt64();

            var vbuf = VertexBuffer.Item;
            if (vbuf != null)
            {
                VertexData = vbuf.VertexData.Items;
                VertexStride = vbuf.VertexStride;
                VertexCount = (int)vbuf.VertexCount;
                VertexLayout = vbuf.VertexFormat.Item?.GetEngineLayout();
                NonInterleaved = VertexLayout.NonInterleaved;
            }
            var ibuf = IndexBuffer.Item;
            if (ibuf != null)
            {
                Indices = ibuf.IndexData.Items;
            }

#if DEBUG
            TestGeometryUnknowns();
#endif
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(VertexBuffer);
            writer.WritePtr(IndexBuffer);
            writer.WriteUInt64(BoneIdsPointer);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt32(Unknown_28h);
            writer.WriteUInt16(BonesCount);
            writer.WriteUInt16(Unknown_2Eh);
            writer.WriteUInt32(Unknown_30h);
            writer.WriteUInt32(Unknown_34h);
            writer.WriteUInt64(Unknown_38h);
        }

        public override void Read(MetaNodeReader reader)
        {
            ShaderID = reader.ReadUInt16("ShaderID");
            var bbmin = reader.ReadVector3("BoundingBoxMin");
            var bbmax = reader.ReadVector3("BoundingBoxMax");
            BoundingBox = new BoundingBox(bbmin, bbmax);
            AABB = new BoundingBox4(BoundingBox);
            BonesCount = reader.ReadUInt16("BonesCount");
            Unknown_2Eh = reader.ReadUInt16("Unknown_2E");
            Unknown_30h = reader.ReadUInt32("Unknown_30");
            base.Read(reader);


            var isrv = new Rsc8ShaderResourceView();
            isrv.Dimension = Rsc8ShaderResourceViewDimension.Buffer;
            isrv.Unknown_08h = reader.ReadUInt64("ISRVUnknown08");
            var ibuf = new Rsc8DrawableIndexBuffer();
            ibuf.IndicesCount = (uint)(Indices?.Length ?? 0);
            ibuf.IndexData = new(Indices);
            ibuf.SRV = new(isrv);
            IndexBuffer = new(ibuf);

            var vsrv = new Rsc8ShaderResourceView();
            vsrv.Dimension = Rsc8ShaderResourceViewDimension.Buffer;
            vsrv.Unknown_08h = reader.ReadUInt64("VSRVUnknown08");
            var vcsi = reader.ReadUInt32("ColourSemantic");
            var vbuf = new Rsc8DrawableVertexBuffer();
            vbuf.VertexCount = (uint)VertexCount;
            vbuf.VertexStride = (ushort)VertexStride;
            vbuf.VertexData = new(VertexData);
            vbuf.VertexFormat = new(new(VertexLayout, VertexCount, vcsi));
            vbuf.SRV = new(vsrv);
            VertexBuffer = new(vbuf);

        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt16("ShaderID", ShaderID);
            if (AABB.Min.XYZ() != default) writer.WriteVector3("BoundingBoxMin", AABB.Min.XYZ());
            if (AABB.Max.XYZ() != default) writer.WriteVector3("BoundingBoxMax", AABB.Max.XYZ());
            if (BonesCount != 0) writer.WriteUInt16("BonesCount", BonesCount);
            if (Unknown_2Eh != 0) writer.WriteUInt16("Unknown_2E", Unknown_2Eh);
            if (Unknown_30h != 0) writer.WriteUInt32("Unknown_30", Unknown_30h);
            var isrv = IndexBuffer.Item?.SRV.Item;
            if (isrv != null)
            {
                if (isrv.Unknown_08h != 0) writer.WriteUInt64("ISRVUnknown08", isrv.Unknown_08h);
            }
            var vsrv = VertexBuffer.Item?.SRV.Item;
            if (vsrv != null)
            {
                if (vsrv.Unknown_08h != 0) writer.WriteUInt64("VSRVUnknown08", vsrv.Unknown_08h);
            }
            var vfmt = VertexBuffer.Item?.VertexFormat.Item;
            if (vfmt != null)
            {
                if (vfmt.ColourSemanticIndex != 0) writer.WriteUInt32("ColourSemantic", vfmt.ColourSemanticIndex);
            }
            base.Write(writer);
        }


        public void SetShaderRef(Rsc8Shader s)
        {
            ShaderRef = s;
            if (s == null) return;

            switch (s.NameHash)
            {
                #region default/normal/spec/dirt/decal
                case 0xe4df46d5://"default"
                case 0xc9aac531://"default_um"
                case 0x15406984://"default_tnt"
                case 0xd4156c86://"default_detail"
                case 0x2f4b79d0://"default_spec"
                case 0x38dd00df://"normal_spec"
                case 0x4f485502://"normal"
                case 0x19074229://"normal_detail"
                case 0x1510ebe7://"normal_decal"
                case 0x938e49f1://"normal_decal_tnt"
                case 0x1c1c2570://"normal_spec_decal"
                case 0x6cd4735b://"normal_spec_tnt"
                case 0xaa650daf://"normal_spec_emissive"
                case 0x12a99bc9://"normal_spec_detail_dpm"
                case 0xd7c59e09://"normal_spec_detail"
                case 0x1b147031://"normal_tnt"
                case 0x7204a391://"spec"
                case 0xa4f28a79://"spec_decal"
                case 0x906db73d://"dirt_normal"
                case 0xa45971a9://"dirt_normal_pxm"
                case 0xdb3d4589://"dirt_normal_spec"
                case 0xf08729d4://"decal"
                case 0x14e49f72://"decal_tnt"
                case 0xd94d6305://"decal_dirt"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region standard
                case 0xbcf03fc1://"standard"
                case 0x20852c79://"standard_lod"
                case 0x038e4490://"standard_alpha_with_fur"
                case 0xb2a11bd1://"standard_inst"
                case 0xbeacbf33://"standard_inst_dynamictint"
                case 0x00b1ecac://"standard_emissive"
                case 0x3dfae4e3://"standard_dynamictint"
                case 0x5d3b9bfa://"standard_cutout_hbb"
                case 0xd90edbb5://"standard_cloth"
                case 0x4fd1f714://"standard_fur"
                case 0x6a00337c://"standard_with_fur"
                case 0xade06b0c://"standard_ground"
                case 0x13990fd3://"standard_tnt"
                case 0x947e08e0://"standard_um_wind"
                case 0x30f1adcd://"standard_damagemodel"
                case 0xa477380d://"standard_dirt_ground"
                case 0x18ac9863://"standard_dirt_alpha"
                case 0xe7aeb297://"standard_dirt_pxm_ground"
                case 0x512937b5://"standard_dirt"
                case 0xaf83d7c6://"standard_dirt_pxm"
                case 0xe0b4c573://"standard_decal"
                case 0x037206ee://"standard_decal_hbb"
                case 0xd41ddcc3://"standard_decal_blend"
                case 0x0eda3a8b://"standard_decal_heightmap"
                case 0xd575813a://"standard_decal_tnt"
                case 0xec8e6107://"standard_decal_blend_ground"
                case 0x5ee453cc://"standard_decal_ground"
                case 0x5e927617://"standard_decal_normal_only"
                case 0x752cc369://"standard_weapon"
                case 0x81fedbdc://"standard_weapon_2lyr"
                case 0x8e8e8bde://"standard_weapon_slod"
                case 0x0b307131://"standard_weapon_2lyr_cutout"
                case 0x412da645://"standard_vehicle"
                case 0x35186d39://"standard_vehicle_decal"
                case 0xac0a4bd7://"standard_vehicle_decal_blend"
                case 0x389206d1://"standard_vehicle_alpha"
                case 0x570fcace://"standard_vehicle_wheel_2lyr"
                case 0x4dc0ac6a://"standard_vehicle_2lyr_alpha"
                case 0x4aa38282://"standard_vehicle_2lyr"
                case 0x3f5f96e3://"standard_vehicle_2lyr_clothmorph"
                case 0x469ebe36://"standard_vehicle_2lyr_decal"
                case 0x77d8ab27://"standard_2lyr"
                case 0xb217b263://"standard_2lyr_pxm"
                case 0x1251cae5://"standard_2lyr_pxm_ground"
                case 0xcd8ceb5e://"standard_2lyr_ground"
                case 0xed544c47://"standard_2lyr_procedural"
                case 0x3f92f785://"standard_2lyr_tnt"
                case 0x3bbd0e8c://"standard_2lyr_clothmorph"
                case 0x7a4fb19a://"standard_pxm"
                case 0xea9cce3a://"standard_pxm_decal"
                case 0x70746df0://"standard_pxm_decal_ground"
                case 0x89e9e4c9://"standard_pxm_ground"
                    SetupDefaultShader(s);
                    break;
                case 0xe3ba3129://"standard_alpha"
                case 0x706a491e://"standard_alpha_looking_glass"
                case 0x9a1c2a40://"standard_looking_glass_tube"
                case 0x5c884b59://"standard_glass"
                case 0x2fe574a4://"standard_glass_fp"
                case 0x6a817597://"standard_glass_breakable"
                case 0xfa9cc069://"standard_vehicle_glass"
                case 0xbed6d62c://"standard_mirror"
                    //DontCastShadows = true;
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region terrain
                case 0x6a36eb0a://"terrain_decal"
                    SetupDefaultShader(s);
                    break;
                case 0xd76ad078://"terrain_lod_grass_wetness"
                case 0x42a96d26://"terrain_lod_2lyr"
                case 0x31873a26://"terrain_lod_2lyr_grass_wetness"
                    SetupTerrainLodShader(s);
                    break;
                case 0x3614acb6://"terrain_slod"
                    SetupTerrainSlodShader(s);
                    break;
                case 0x39dc7754://"terrain_uber_2lyr_pxm_hbb"
                case 0xe87260a0://"terrain_uber_4lyr"
                case 0x9f6397e3://"terrain_uber_4lyr_hbb"
                case 0x3c497e4a://"terrain_uber_4lyr_pxm"
                case 0x770b903e://"terrain_uber_4lyr_pxm_hbb"
                case 0xa91fc138://"terrain_uber_4lyr_spx_dm_hbb"
                case 0xa592dae9://"terrain_uber_4lyr_spx_dm_hbb_1111"
                case 0x435b4e43://"terrain_uber_4lyr_spx_dm_hbb_1121"
                case 0xded0f9db://"terrain_uber_4lyr_spx_dm_hbb_1221"
                case 0x61b67683://"terrain_uber_4lyr_spx_dm_hbb_2111"
                case 0x27a95f41://"terrain_uber_4lyr_spx_dm_hbb_2221"
                case 0xe775ca5c://"terrain_uber_4lyr_mud"
                case 0xa9b256d3://"terrain_uber_4lyr_mud_dm_hbb"
                case 0x2cb19c4a://"terrain_uber_4lyr_quicksand_dm_hbb"
                case 0x7584b19b://"terrain_uber_4lyr_snow_dm_hbb"
                case 0x6e803e23://"terrain_uber_4lyr_snowglt_pxm_hbb"
                case 0xaeaf82e3://"terrain_uber_4lyr_snowglt_spx_dm_hbb"
                case 0x4f7d3fbe://"terrain_uber_3+1lyr_snow_dm_hbb"
                    SetupTerrainShader(s);
                    break;
                #endregion
                #region trees
                case 0x5791780f://"trees"
                case 0x3b403319://"trees_standard"
                case 0xf691a45f://"trees_standard_frag_movable"
                case 0xa157712e://"trees_lod"
                case 0x970ad6ac://"trees_normal_spec"
                case 0xeaa102e6://"trees_standard_frag"
                case 0xe31afeb8://"trees_normal"
                case 0x8a61f85f://"trunk_nodpm"
                case 0x21609928://"trunk_nodpm_decal_blend"
                case 0x25fc3d8e://"trunk_nodpm_decal_tnt"
                case 0x62c0c7c8://"trunk_nodpm_frag"
                case 0x483d3da1://"standard_tree"
                    SetupTreesShader(s);
                    break;
                #endregion
                #region grass
                case 0x3627511f://"grass_fur"
                case 0x10d73576://"grass_batch"
                case 0x6e5234a1://"grass_imposter_slod"
                case 0x6a4f2291://"grass_batch_floating_veg_no_bump"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region prop batch
                case 0x15305bec://"prop_batch"
                case 0xe1b144ec://"prop_2lyr_procedural_batch"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region campfire
                case 0xf95f3edc://"campfire_decal"
                case 0x53805ecf://"campfire_standard"
                case 0x958a932e://"campfire_standard_2lyr"
                case 0x39d21898://"campfire_standard_alpha"
                case 0xbd67c331://"campfire_standard_decal"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region emissive
                case 0x8f245469://"emissive"
                case 0xb89309a6://"emissive_additive_alpha_flipbook"
                case 0xa8bbad03://"emissive_additive_alpha_flipbook_fp"
                case 0x2eefd8e9://"emissive_alpha"
                case 0x0f5c77b8://"emissive_alpha_flipbook"
                case 0xb08c6435://"emissivenight"
                case 0xdd48c5a6://"emissivenight_additive_alpha_flipbook"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region water
                case 0x07569ca0://"water_fountain"
                case 0x38b8a4bb://"water_river"
                case 0x27a48605://"water_bucket"
                case 0xb4714d47://"water_river_highlod"
                case 0x8c9f00e0://"water_river_cave_highlod"
                case 0x489b68b7://"water_poolenv"
                case 0xdb72e78f://"water_riverlod"
                case 0x8b6aa6a4://"water_river_slod3"
                case 0xa6765cbb://"water_river_slod2"
                case 0x942fb82e://"water_river_slod1"
                case 0xc4e3ff8f://"water_riverwithfoam"
                case 0x414956f0://"water_riverwithfoam_highlod"
                case 0x54376245://"water_riverwithpollenlayer_highlod"
                case 0x274a9836://"water_river_oilfilm_highlod"
                case 0x3d79b35e://"water_waterfall_highlod"
                case 0xdb1550f6://"water_river_alpha_highlod"
                case 0xa956b9cc://"water_river_alpha"
                case 0x5013be81://"water_bath"
                    //SetupDefaultShader(s);
                    break;
                #endregion
                #region glass/reflections
                case 0xd9f8c9bf://"glass"
                case 0x85aba20b://"glass_env"
                case 0x629c08dc://"glass_displacement"
                case 0xb8c7819b://"glass_breakable"
                    DontCastShadows = true;
                    SetupDefaultShader(s);
                    break;
                case 0x0b316929://"mirror_default"
                case 0x98bc393e://"reflect"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region cloth
                case 0xbdc29ccc://"cloth_normal_spec"
                case 0x5b8159ec://"cloth_default"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region peds
                case 0x34d90761://"ped"
                case 0x7574b09b://"ped_standard"
                case 0x7dd2a845://"ped_standard_cloth"
                case 0xfe562866://"ped_standard_hair"
                case 0xcc5d1333://"ped_standard_hair_lod"
                case 0x92ca7852://"ped_standard_fur"
                case 0x210fbc6a://"ped_standard_skin"
                case 0x1f747353://"ped_standard_alpha"
                case 0xa9dfb1e7://"ped_standard_cutout"
                case 0x89a1cf72://"ped_standard_eye"
                case 0x801d25b1://"ped_standard_eye_emissive"
                case 0x1280e07f://"ped_standard_eye_retroreflect"
                case 0x15c42150://"ped_standard_wrinkle"
                case 0xf74149b5://"ped_standard_eye_cap"
                case 0x0a156515://"ped_standard_hair_alpha"
                case 0x2a6e3cff://"ped_standard_hair_normal"
                case 0x05e14454://"ped_standard_hat"
                case 0xe5acf189://"ped_standard_cloth_wrinkle"
                case 0xc499b7a7://"ped_standard_hair_cloth"
                case 0x86acf99a://"ped_slod_tint"
                case 0xb92431b7://"ped_skin"
                case 0x934fa33f://"ped_hair_cutout_alpha"
                case 0x5ab0b830://"ped_standard_skin_tattoo_bake"
                case 0x7b10334d://"ped_standard_skin_tint"
                case 0x8b21e952://"ped_emissive_additive_alpha_flipbook"
                case 0xf1345b4c://"horse_standard"
                    SetupDefaultShader(s);
                    ShaderInputs.SetUInt32(0x249983FD, 5); //"ParamsMapConfig"
                    ShaderInputs.SetFloat(0x57C22E45, 0.5f);//"MeshParamsMult"
                    //ShaderInputs.SetFloat(0x92176B1A, 0.3f);//"MeshSmoothness"
                    break;
                #endregion
                #region vehicle
                case 0xfc34f08b://"vehicle_water_stencil"
                case 0x2ce663ab://"vehicle_generic"
                    SetupDefaultShader(s);
                    break;
                #endregion
                #region miscellaneous
                case 0xe5d7af85://"cpv_only"
                case 0x79d14e7a://"silhouettelayer"
                case 0xbd37f63e://"sky_system"
                case 0x01605013://"cable"
                case 0xb8f9baf0://"radar"
                case 0x3d88f3f5://"minimap"
                case 0x4ba72c6f://"ptfx_model"
                    SetupDefaultShader(s);
                    break;
                #endregion
                default:
                    SetupDefaultShader(s);
                    break;
            }

            switch (s.DrawBucket & 0x7F)
            {
                case 0: SetShaderBucket(ShaderBucket.Solid); break;//solid
                case 1: SetShaderBucket(ShaderBucket.Alpha1); break;//glass? -TODO
                case 2: SetShaderBucket(ShaderBucket.Decal1); break;//decal
                case 3: SetShaderBucket(ShaderBucket.Alpha1); break;//alpha/foliage
                case 6: SetShaderBucket(ShaderBucket.Solid); break;//water
                default: SetShaderBucket(ShaderBucket.Solid); break;
            }
        }
        private void SetupDefaultShader(Rsc8Shader s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetUInt32(0x249983FD, 10); //"ParamsMapConfig" - RDR2 mode
            if (IsSkin)
            {
                ShaderInputs.SetUInt32(0xD46CA1D9, 2);//"MeshSkinMode"  2:8xbones, optional cloth?
            }

            var sp = s?.GetParams();
            if (sp == null) return;

            var shadername = s.NameHash;
            Textures = new Texture[5];
            var decalMasks = Vector4.One; //albedo, normal, params, irradiance
            for (int p = 0; p < sp.Length; p++)
            {
                var param = sp[p];
                var name = param.Info.Name;
                switch (param.Info.Type)
                {
                    case Rsc8ShaderParamType.CBuffer:
                        switch (name)
                        {
                            #region used params
                            case 0xf6712b81://"bumpiness"
                                ShaderInputs.SetFloat(0xDF918855, param.Vector.X);//"BumpScale"
                                break;
                            case 0x0bc0cd58://"decalblendopacitygbuffer0"
                                decalMasks.X = param.Vector.X;
                                break;
                            case 0x9db47191://"decalblendopacitygbuffer1"
                                decalMasks.Y = param.Vector.X;
                                break;
                            case 0x2be58df5://"decalblendopacitygbuffer2"
                                decalMasks.Z = param.Vector.X;
                                break;
                            case 0x39172858://"decalblendopacitygbuffer3"
                                decalMasks.W = param.Vector.X;
                                break;
                            #endregion
                            #region default
                            case 0xf08653a5://"tintoverride"
                            case 0x32dd9ff5://"wetnessmultiplier"
                            case 0x4620a35d://"usetessellation"
                            case 0xa6934c16://"marktaaghostingbit"
                            case 0x9fbba584://?
                            case 0x7cf9469a://?
                            case 0xfeb9ba87://?
                                break;
                            #endregion
                            #region sky_system
                            case 0x7f7bd29d://?
                            case 0x8f6d7280://?
                            case 0x9b6972ea://"sundirection"
                            case 0xcfb33aca://"moondirection"
                            case 0x8a88cf7f://?
                            case 0x379f29ad://?
                            case 0x65518511://?
                            case 0x7d32a11d://?
                            case 0x79f59aa3://?
                            case 0x0d659592://?
                            case 0x1f12b8ec://?
                            case 0xd847ab57://?
                            case 0x726c3e99://?
                            case 0x5c1ebb87://?
                            case 0x62c33212://?
                            case 0xcbdc25a3://?
                            case 0xfde66856://?
                            case 0xb4e0e534://?
                            case 0x8bed1616://?
                            case 0x04b81315://?
                            case 0x72c232a4://?
                            case 0x52589425://?
                            case 0xb8f8684a://?
                            case 0x33fa3056://?
                            case 0x50e8f931://?
                            case 0x98b9143b://?
                            case 0xdaf94945://?
                            case 0xe0001384://?
                            case 0xa7ce6416://?
                            case 0xed6a2eb6://?
                                break;
                            #endregion
                            #region standard_emissive
                            case 0xefcd993d://"intensity"
                                ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(param.Vector.X * 0.025f));//"EmissiveMult"
                                break;
                            case 0xd9394f28://"opacity"
                            case 0xc0b0dda1://"nightonly"
                            case 0x26fba7b2://"onofftimes"
                            case 0x6e6d1eae://"onofffades"
                            case 0x72c27ca3://"alphauvset"
                            case 0x01ebf396://"calcbyambientcol"
                            case 0xc25ad470://"calcbyambientintensity"
                            case 0x6e10256a://"calcbysuncol"
                            case 0xb7236878://"calcbysunintensity"
                            case 0xf622a69e://"mixamtcol"
                            case 0x24f3d13a://"blendamtcol"
                            case 0x21bd1f86://"blendamtintensity"
                            case 0x3fdca6d4://"diffusecolormultiplier"
                                break;
                            #endregion
                            #region standard_inst_dynamictint
                            case 0xfdd796cf://"tintpaletteselector"
                            case 0xb51e2e8f://"detailsettings"
                            case 0xcc2fed8e://"detailindexoverride"
                            case 0xb5fe3acb://"fresnel"
                            case 0xff11711d://"specmapintmask"
                            case 0x93f106ff://"pbrglassiness"
                            case 0x48a892c5://"pbrcavityrange"
                            case 0x9fe5f2b2://"pbrtweak_metallic"
                            case 0xd6659424://"pbrtweak_sheen"
                            case 0x3e9e055f://"pbrtweak_roughness"
                            case 0xe7851d21://"pbrtweak_ao"
                            case 0x37120671://"pbrtweak_translucency"
                            case 0x3942822d://"pbrtweak_fresnel"
                            case 0x1b5a9556://"pbrtweak_detail"
                            case 0x1c1acf8c://"pbrtweak_detailindex_"
                            case 0x48c7e72b://"pbrdetail_metallic"
                            case 0x1a33bfed://"pbrdetail_sheen"
                            case 0xa0c55c99://"pbrdetail_roughness"
                            case 0xc4b7d819://"pbrdetail_ao"
                            case 0x9861b27c://"pbrdetail_translucency"
                            case 0x66035c96://"porosity"
                            case 0xe9437406://"hardalphablend"
                            case 0x5ce9b178://"usepaintedwetness"
                            case 0x042a8b79://"haspuddleswitch"
                            case 0xd87b4f49://"puddleheightbias"
                            case 0xfb382d27://"puddlemaskscale"
                            case 0x381999f3://"translucencyastintmask"
                                break;
                            #endregion
                            #region emissive_alpha
                            case 0x5eebed48://"emissivemultiplier"
                                ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(param.Vector.X * 0.025f));//"EmissiveMult"
                                break;
                            #endregion
                            #region trees_standard
                            case 0x407f8395://"glodfadetilescale"
                            case 0x9220e886://"glodtransitionrange"
                            case 0x3e506e00://"foliagebranchbendpivot0"
                            case 0x7c001b29://"treehorizontalbendstartratio0"
                            case 0xbc31f720://"treehorizontalbendexp0"
                            case 0xca8e7281://"treehorizontalbendscale0"
                            case 0x6234769e://"treehorizontalbendupperbound0"
                            case 0x9c35a21b://"treeverticalbendexp0"
                            case 0xf44fad3d://"treeverticalbendscale0"
                            case 0x8d573582://"treeverticalbendupperbound0"
                            case 0xe42abc99://"windminmaxthreshholds0"
                            case 0xfd5ffaf7://"treemmspeed0"
                            case 0xc24e93d4://"treemmscale0"
                            case 0x6b71e660://?
                            case 0x377ec8ce://"alphascale"
                            case 0x4d15c563://"shadowfalloff"
                            case 0x8406db66://?
                            case 0x376b767a://?
                            case 0xd532e760://?
                            case 0x295d6036://"regiontintamount"
                                break;
                            #endregion
                            #region standard_2lyr
                            case 0x0f0ea676://"lyr0fresnel"
                            case 0xd42f04a8://"lyr0bumpiness"
                            case 0x52d8a564://"lyr0tint"
                            case 0x3f4b6d62://"lyr0uvset"
                            case 0x6022028b://"lyr0detailsettings"
                            case 0x579cda6b://"lyr0cavity"
                            case 0xcb80ed9f://"lyr0porosity"
                            case 0x088ae82a://"lyr0translucency"
                            case 0xb27bf833://"lyr1fresnel"
                            case 0x4aeb23e1://"lyr1bumpiness"
                            case 0x6f07eed1://"lyr1tint"
                            case 0x7346b832://"lyr1uvset"
                            case 0xefff27ff://"lyr1detailsettings"
                            case 0xe5748e07://"lyr1cavity"
                            case 0xbbd9a5dd://"lyr1porosity"
                            case 0x50d8095d://"lyr1translucency"
                            case 0xa88f9b63://"lyr1uvscale"
                            case 0x7e2ad953://"dirtintensity"
                            case 0x3d3ede5f://"busehardlight"
                            case 0x67b37bf1://"dirtroughness"
                            case 0xcbc6c5b3://"blendsoftness"
                            case 0xf50070cc://"controluvset"
                            case 0xf208e5ee://"invcontrol"
                            case 0x59eb15c5://"controlfilter"
                                break;
                            #endregion
                            #region standard_2lyr_pxm
                            case 0x03b9e07f://?
                            case 0x9c6679da://?
                            case 0x0377c339://?
                            case 0xffdd3584://?
                                break;
                            #endregion
                            #region standard_2lyr_procedural
                            case 0x5a66fb2a://"buseproceduralblend"
                            case 0x5960e75b://"proceduraldir"
                            case 0x565d0f22://"proceduralthreshold"
                                break;
                            #endregion
                            #region standard_2lyr_clothmorph
                            case 0x8ab18b46://"lyr0normaluvset"
                            case 0x0af958f4://"dirtuvset"
                                break;
                            #endregion
                            #region standard_dirt
                            case 0x3eecfe54://"dirtfactor"
                            case 0x458013dc://"dirtblend"
                            case 0xc8602a97://"diffuse2modspec"
                                break;
                            #endregion
                            #region standard_dirt_pxm
                            case 0x81db4c55://"parallaxscalebias"
                            case 0x38757622://"heightscale"
                            case 0x13ba4503://"heightbias"
                            case 0x0e710045://"parallaxselfshadowamount"
                                break;
                            #endregion
                            #region standard_decal_hbb
                            case 0x092df42f://"usefakecutout"
                            case 0xc812fa46://"heightfilter"
                            case 0x5ed7487b://"heightuvset"
                                break;
                            #endregion
                            #region standard_glass
                            case 0xee850962://"bloommod"
                                break;
                            #endregion
                            #region standard_glass_breakable
                            case 0x345a4189://"brokendiffusecolor"
                            case 0x5106c3fb://"brokenspecularcolor"
                            case 0x1d5b899b://"crackedgebumptilescale"
                            case 0x2b8ea03b://"crackdecalbumptilescale"
                            case 0xcbdbf631://"crackedgebumpamount"
                            case 0x80773567://"crackdecalbumpamount"
                            case 0xc7503fa9://"crackdecalbumpalphathreshold"
                            case 0xb84d48a2://"decaltint"
                                break;
                            #endregion
                            #region standard_fur
                            case 0xb0a6ff4a://"furminlayers0"
                            case 0xb5e828b8://"furmaxlayers0"
                            case 0xfa066b1e://"furlength0"
                            case 0xa021ff6e://"furlengthjitter0"
                            case 0xe0ab3cf2://"furfinlengthadjust0"
                            case 0x7d9d39d6://"furshellopacityadjust0"
                            case 0xc19a8993://"furfinopacityadjust0"
                            case 0x5ecf33e4://"shellfurblur0"
                            case 0xba76e08d://"finfurblur0"
                            case 0xf6329cd1://"newfuralpha0"
                            case 0xa6902f3e://"newfursoften0"
                            case 0xcc722b7d://"newfurfluffup"
                            case 0x44054373://"furstiffness0"
                            case 0xf662d131://"furpervtxstiffness0"
                            case 0x68130dd7://"furpervtxscriptedstiffness0"
                            case 0xc3689fd0://"furpervtxhacklesstiffness0"
                            case 0x95a3887e://"furdirtstiffness0"
                            case 0x8f7dcc57://"furwetstiffness0"
                            case 0x4971104a://"furgravitywindblend0"
                            case 0x7da8e5f6://"furnoiseuvscale0"
                            case 0xc4ba4ae7://"furselfshadowmin0"
                            case 0xba653f84://"furaoblend0"
                            case 0xaa20656c://"furaofurdepth0"
                            case 0xe5373ef6://"furbasetranslucencyadj0"
                            case 0x3b81d0da://"furtiptranslucencyadj0"
                            case 0xfc1fc225://"furmaskusingbluetint0"
                            case 0xaea6a2b8://"furattencoef0"
                            case 0xc3619944://"furbendwindinfluence0"
                            case 0xd74bf95c://"furbendwindmaxspeedclamp0"
                            case 0x0e303d24://"finlayercompensation0"
                            case 0xa38a7b5b://"shelllayerstart0"
                            case 0xe45d3879://"finstartposition0"
                            case 0x6c4ef4eb://"shellcompression0"
                            case 0xd1ddbdad://"fincompression0"
                            case 0x28b41dfb://"finlayerinc0"
                            case 0x985a4bc7://"furglobalparams0"
                            case 0x5c8bd42b://"furglobalparams1"
                                break;
                            #endregion
                            #region normal_spec
                            case 0xa1f60489://"specular"
                            case 0xa98e2243://"specularcolor"
                            case 0x83876745://"fresnelselector"
                                break;
                            #endregion
                            #region terrain_decal
                            case 0x0fedaa44://?
                            case 0x1caef69a://"tintblendamount"
                            case 0xdb26e4de://"tintintensity"
                            case 0x1bceea11://?
                            case 0xaed6191d://?
                            case 0xdb3df29e://"terrainfresnel"
                            case 0x4c80bf13://?
                                break;
                            #endregion
                            #region emissive_additive_alpha_flipbook
                            case 0x7da71c49://?
                            case 0x5b372208://?
                            case 0x13df6620://?
                            case 0x901622a8://?
                            case 0xa167a7df://?
                            case 0xc3ed65c9://?
                            case 0x92be836c://?
                            case 0x9a797291://?
                            case 0x35a9dff2://?
                            case 0xff567c48://?
                            case 0xb5e04a97://?
                            case 0x09c83185://?
                            case 0x3c765970://?
                                break;
                            #endregion
                            #region cable
                            case 0x6b1c4332://"radiusscale"
                            case 0x25990c39://"fadeexponent"
                            case 0x42c685dd://"windamount"
                            case 0x5df8ecde://"cablediffuse"
                            case 0xf46b1c9c://"cablediffuse2"
                            case 0xbaf88f75://"cableambient"
                            case 0x81afcc17://"cableemissive"
                                break;
                            #endregion
                            #region default_um
                            case 0x1c6524cb://?
                                break;
                            #endregion
                            #region grass_fur
                            case 0x42ebbdcf://"furlayerparams"
                            case 0x3582987d://"furuvscales"
                            case 0xf6dfe913://"furalphadistance"
                            case 0x114d742c://"furalphaclip03"
                            case 0xff245382://"furalphaclip47"
                            case 0x41d91335://"furshadow03"
                            case 0x2a670f69://"furshadow47"
                                break;
                            #endregion
                            #region grass_batch
                            case 0xcd9c9c36://?
                            case 0x51e058b4://?
                            case 0x9827b3ed://"gwindbendscalevar"
                            case 0x28307fe9://?
                            case 0x341bdabc://?
                            case 0xa6b23f05://?
                            case 0x4dd96ec9://?
                            case 0x9331bcb6://?
                            case 0x8409a33a://"galphatest"
                            case 0x493ab1b6://?
                            case 0xc8512e3d://?
                                break;
                            #endregion
                            #region decal_dirt
                            case 0x3e95fa90://"dirtdecalmask"
                                break;
                            #endregion
                            #region standard_vehicle
                            case 0xe9d92747://"dirttilescale"
                            case 0xcf80da9b://"dirttintchannel"
                            case 0x9b461882://"dirtalphachannel"
                            case 0x9bc95890://"maxdirtintensity"
                            case 0x7d8eee36://"maxsplatterstart"
                            case 0xb0d07d53://"maxsplatterend"
                            case 0x0f3b9d55://"maxmudintensity"
                                break;
                            #endregion
                            #region mirror_default
                            case 0x4dc15bf2://?
                                break;
                            #endregion
                            #region standard_um_wind
                            case 0x15c3c019://"umwindexponent0"
                            case 0xdb7b6a2f://"umwindscale0"
                            case 0x70849b48://"umwindnoiseratio0"
                            case 0x41dd5e86://"umwindnoisescaleminmax0"
                                break;
                            #endregion
                            #region radar
                            case 0xc194ef36://?
                            case 0x614ed177://"clippingplane"
                            case 0x70148243://"targetsize"
                            case 0xb04a9ad0://"distortionparams"
                            case 0x78ad7209://"manualdepthtest"
                                break;
                            #endregion
                            #region standard_vehicle_wheel_2lyr
                            case 0x4ca1f342://"lyr0maxwetness"
                            case 0xb98defb4://"lyr1maxwetness"
                            case 0xcc6e71ab://"dirtvertpushscale"
                            case 0x812e6719://"maxvertpushstart"
                            case 0x9a8c6855://"maxvertpushend"
                            case 0x81f2a56f://"maxshowdirttex"
                            case 0x27657f7c://"maxshowsplattertex"
                            case 0x4e52959d://"liverypalselector"
                            case 0xab42b7f2://"liverymatselector"
                            case 0x647ece0d://"debugshowlivery"
                            case 0xd99c269e://"engravingshow"
                            case 0xa3496f5b://"engravingmaskwidth"
                            case 0x684468a8://"engravingedgesmoothness"
                            case 0x4815dcf5://"engravingsampleoffset"
                            case 0x6acc6346://"engravingbumpiness"
                            case 0x50696c21://"engravingcavityamt"
                            case 0x83363bbe://"engravingdiffuseamt"
                            case 0x034e5962://"engravingselfshadowamt"
                            case 0xa59c5fe3://"controlfiltera"
                            case 0xade2706f://"controlfilterb"
                            case 0x37ff04aa://"controlfilterc"
                            case 0x0e0da2d7://"controltileamount"
                                break;
                            #endregion
                            #region prop_2lyr_procedural_batch
                            case 0xe43d3fb5://?
                            case 0x352c4a71://?
                            case 0xe9551e71://?
                                break;
                            #endregion
                            #region normal_spec_detail_dpm
                            case 0x73529a7c://"tessellationmultiplier"
                                break;
                            #endregion
                            #region vehicle_water_stencil
                            case 0x5e3028bb://?
                                break;
                            #endregion
                            #region vehicle_generic
                            case 0x92db11fb://?
                            case 0x7b8c45df://?
                            case 0xdac8f5e7://"envefftextileuv"
                                break;
                            #endregion
                            #region ped_standard
                            case 0xc236fa7f://"wrinkleaoscale"
                            case 0x22f30325://"wrinklebumpscale"
                            case 0x43373fc8://"_alphatocoveragescale"
                            case 0x26c91ccf://"roughnessbasedonalbedo"
                            case 0xdb203d02://"maxwetness"
                            case 0xd14b442b://"haswrinkleswitch"
                            case 0x04eeec0f://"hasclothswitch"
                            case 0x14a8d102://"umpedwindexponent0"
                            case 0xa1994833://"umpedwindscale0"
                            case 0xa09baf9d://"umpedwindnoiseratio0"
                            case 0x4a9daac9://"umpedwindnoisescaleminmax0"
                            case 0xdc50e20b://"dirtuvscale"
                            case 0x2d6ddb68://"snowmelt"
                            case 0x0c31a94a://"wrinklebasefadeoutend"
                            case 0x9a0f398b://"wrinklebasefadeoutamount"
                            case 0x082ad94f://"wrinklefadeinstart"
                            case 0xcff102ed://"wrinklemultiplier"
                                break;
                            #endregion
                            #region ped_standard_hair
                            case 0x51c47fd3://?
                                break;
                            #endregion
                            #region ped_standard_fur
                            case 0x6063ce32://"ordernumber"
                                break;
                            #endregion
                            #region ped_standard_skin
                            case 0x64c4d195://"deferredlightparams"
                            case 0x7f00968f://"deferredlightvolumeparams"
                            case 0x46e8186c://?
                            case 0xf2de2aa4://?
                                break;
                            #endregion
                            #region ped_standard_eye
                            case 0xe1691203://?
                            case 0x66c7f182://?
                            case 0x2ba7832e://?
                            case 0x77df9bb4://?
                            case 0x0701602c://?
                            case 0xe2936aad://?
                                break;
                            #endregion
                            #region ped_standard_eye_emissive
                            case 0xd6fc1d06://?
                                break;
                            #endregion
                            #region ped
                            case 0x50b5445a://"aomapintensity0"
                                break;
                            #endregion
                            #region ped_hair_cutout_alpha
                            case 0x1dccadc4://"anisotropicspecularexponent"
                            case 0x63c2fc31://"anisotropicspecularcolour"
                                break;
                            #endregion
                            #region ped_slod_tint
                            case 0xb51383cd://?
                                break;
                            #endregion
                            #region standard_weapon_2lyr
                            case 0xc7adf49b://"lyr0albedomodifier"
                            case 0x4473d497://"lyr0roughnessmodifier"
                            case 0x8ef82c3b://"lyr0metalnessmodifier"
                            case 0x2617a142://"lyr1tileamount"
                            case 0x44546346://"dirtcolor"
                            case 0x00191c1f://"sootroughness"
                            case 0xd8375b5c://"sootcolor"
                            case 0x1fcb228c://"engravingshowmaterial"
                            case 0x942cb0ab://"engravingmaterialthreshold"
                            case 0x3dfddc31://"engravingcreatebump"
                            case 0xb31b94c5://"engravinginvert"
                            case 0x307568fa://"useoverlayblend"
                                break;
                            #endregion
                            #region standard_weapon_2lyr_cutout
                            case 0x691e3533://"usetranslucency"
                                break;
                            #endregion
                            #region standard_looking_glass_tube
                            case 0x551b853c://"lookingglassdistortioncenter1"
                            case 0x86d9e8b8://"lookingglassdistortioncenter2"
                            case 0x6a5a00e2://"targetpositionspacked"
                            case 0xd06b9a44://"numtargets"
                            case 0x68d6159b://"backlightcolor"
                            case 0xc31d51ff://"backlightintensities"
                            case 0x90ad7593://"anglesnearfar"
                            case 0xf099c9f8://"aspectratios"
                            case 0x64e5c852://"_padding_0_"
                            case 0x879f14f0://"backlightoffset"
                                break;
                            #endregion
                            #region standard_alpha_looking_glass
                            case 0xe263a3bf://"lookingglassdistortionparams"
                                break;
                            #endregion
                            #region ptfx_model
                            case 0xea057402://?
                                break;
                            #endregion
                            default:
                                break;
                        }
                        break;
                    case Rsc8ShaderParamType.Unknown:
                        break;
                    case Rsc8ShaderParamType.Sampler:
                        break;
                    case Rsc8ShaderParamType.Texture:
                        var tex = param.Texture;
                        if (tex != null)
                        {
                            switch (name.Hash)
                            {
                                #region used textures
                                case 0xc8e8c282://"diffusetex"
                                case 0x346394ea://"lyr0diffusetex"
                                case 0x7d4f12e2://"lyr1diffusetex"
                                    Textures[0] = tex;
                                    break;
                                case 0x1e77bf4c://"bumptex"
                                case 0x84c69350://"lyr0normaltex"
                                case 0x58b6e707://"lyr1normaltex"
                                    Textures[1] = tex;
                                    break;
                                case 0xc6f46e79://"speculartex"
                                case 0x2bb2ede8://"lyr0materialatex"
                                case 0x4d56d7fe://"lyr1materialatex"
                                    Textures[2] = tex;
                                    break;
                                case 0x739e3d0d://"speculartex2"
                                case 0x3c4af3d4://"lyr0materialbtex"
                                case 0xfa0446c7://"lyr1materialbtex"
                                    break;
                                case 0x399a985f://"detailtexture"
                                    Textures[3] = tex;
                                    break;
                                case 0x2c8d7182://"tintpalettetex"
                                    tex.Sampler = TextureSampler.PointWrap;
                                    Textures[4] = tex;
                                    ShaderInputs.SetUInt32(0x2905BED7, 1);//"ColourTintMode"
                                    break;
                                #endregion
                                #region more textures
                                case 0xd7c38241://"bumptexture"         terrain_lod_2lyr_grass_wetness  eg. c_13_LOD_n
                                case 0x5462abc0://"bumptexture2"        terrain_lod_2lyr_grass_wetness  eg. c_13_cliff_LOD_n
                                case 0x9e3722e4://"speculartexture"     terrain_lod_2lyr_grass_wetness  eg. c_13_LOD_s
                                case 0xc7f84d36://"speculartexture2"    terrain_lod_2lyr_grass_wetness  eg. c_13_cliff_LOD_s
                                case 0xffb38cd5://"materialbtexture"    terrain_lod_2lyr_grass_wetness  eg. c_13_LOD_matB
                                case 0x8eb4938d://"materialbtexture2"   terrain_lod_2lyr_grass_wetness  eg. c_13_cliff_LOD_matB
                                case 0x97eaa692://"aotexturetex"
                                case 0x38ebcdb3://"controltexturetex"
                                case 0x7485dafb://"dirtdiffusetex"
                                case 0x0df47048://"diffusetex2"
                                case 0xf7864a2a://"heighttexture"
                                case 0x63031fb5://"noisetexture"
                                case 0xe4ce95ac://"comboheighttexturefur01"
                                case 0x10306a3f://"comboheighttexturefur23"
                                case 0x5500718e://"comboheighttexturefur45"
                                case 0xb44cade5://"comboheighttexturefur67"
                                case 0x04b87bd6://"stippletexture"
                                case 0xcc155f4b://"dirtnoisetex"
                                case 0x18346e42://"rustnoisetex"
                                case 0xc8a5eaa5://"engravingtexturetex"
                                case 0xbfdcc9b6://"albedopalettetex"
                                case 0x1d5c320b://"engravingsecondaytexture"
                                case 0x7f794826://"lookingglassblurtexture"
                                case 0x7d0d22b5://"albedooverridetex"
                                case 0x8fc59620://"flowtexture"
                                case 0x85261019://"fogtexture"
                                case 0x87c3e3a9://"foamtexture"
                                case 0x0cd27763://"detailtexarrayn"
                                case 0x1888e777://"occlusiontex"
                                case 0xf3b6cac3://"depthtexture"
                                case 0x51b156a7://"gbuffertexture0"
                                case 0x0d43cdcd://"gbuffertexture1"
                                case 0x97071119://"rawinstancebuffer"
                                case 0xd5b8a0fd://"exposuretexture"
                                case 0xe038a645://"distortiontexture"
                                case 0xe9f32960://                      default
                                case 0x56d855c5://                      default
                                case 0x4d50db90://                              sky_system
                                case 0x73a205af://"scatteringluttex"            sky_system
                                case 0x1e3f6af2://"fixedgatheredlighttex"       sky_system
                                case 0xa3f1be65://"transmittanceluttex"         sky_system
                                case 0xe17a6bff://"sumgatheredlighttex"         sky_system
                                case 0x9dacf178://                              sky_system
                                case 0x0ac1ba81://                              sky_system
                                case 0xbdeafe25://"smallhdrcubetex"             sky_system
                                case 0xce035f37://"tinyhdrtex"                  sky_system
                                case 0xd15eebcd://"aerialperspectiveslicedistr" sky_system
                                case 0x4ab802cd://"currentinscatterrm0"         sky_system
                                case 0xf855de4e://"currentinscatterrm1"         sky_system
                                case 0x01f8f194://"currentinscatterrm2"         sky_system
                                case 0xf0b67341://"batchdisabledbitfield"   trees_standard
                                case 0xcce63921://"computeinstancebuffer"   trees_standard
                                case 0x1ab3f264://"computedatabuffer"       trees_standard
                                case 0x72e4f4b6://                          water_river
                                case 0xadd19fd3://                          water_river
                                case 0xe992eea9://                          cable  eg. cable
                                case 0x9878de34://"mirrorreflection"        mirror_default
                                case 0xcea74024://                              grass_batch
                                case 0x4f7b90df://"cullspheres"                 grass_batch
                                case 0xb98434a7://                              grass_batch
                                case 0xefb6e324://                              grass_batch
                                case 0x7b0b2e84://                              grass_batch
                                case 0x07538bfc://"pushspheres"                 grass_batch
                                case 0xc3adf7ff://"pushspherespreviousframe"    grass_batch
                                case 0xc7ec4e28://"pushpivotbuffer"             grass_batch
                                case 0xbf67f3e8://                      grass_imposter_slod
                                case 0x81e387cc://"slodinfobuffer"      grass_imposter_slod   
                                case 0x9143179f://"impostertexarray1"   grass_imposter_slod
                                case 0xa2ed3af3://"impostertexarray2"   grass_imposter_slod
                                case 0xd2b459c8://"pollenlayer"             water_riverwithpollenlayer_highlod  eg. water_float_pollen_masks_01
                                case 0x03884d2f://"pollenlayerplacement"    water_riverwithpollenlayer_highlod  eg. a_water_pollen_weed_smp_22
                                case 0xf72bcd78://"placementtexture"        water_riverwithpollenlayer_highlod  eg. a_water_lan_c_pollution_01
                                case 0x78dd395b://"skinnedvertexdef"    ped_standard
                                case 0xb095a74d://"skinnedtangentsdef"  ped_standard
                                case 0x7c0055b9://"detailtexarrayd"     ped_standard
                                case 0x6239614e://"wrinklemasktexture"  ped_standard  eg. givemechecker
                                case 0x2a617f90://"wrinkletexture"      ped_standard  eg. givemechecker
                                case 0xe32da2c8://"svertsin"                    ped_standard_fur
                                case 0x6148ffd2://"scsvertexinputattributes"    ped_standard_fur
                                case 0x0814a7fc://"bloodflowmask"       ped_standard_skin  eg. givemechecker
                                case 0x3cdb799d://"horsesheentexture"   horse_standard  eg. p_c_horse_01_head_000_c0_000_shine
                                case 0x642529e2://"slodcolors"          ped_slod_tint
                                case 0x8d3bca95://"anisonoisespectexture"   ped_hair_cutout_alpha  eg. long_hair_noise
                                case 0x1f009b95://"batchcomputeparamsbuffer"    trunk_nodpm
                                case 0x30e2ee87://"tattooalbedo"    ped_standard_skin_tattoo_bake
                                case 0xeaed8eb0://"splatdiffusetex"     standard_vehicle_wheel_2lyr
                                case 0x0b957ed6://"splatnmrtex"         standard_vehicle_wheel_2lyr
                                case 0xb9f4bdac://"controltexturetexa"  standard_vehicle_wheel_2lyr
                                case 0x640111c6://"controltexturetexb"  standard_vehicle_wheel_2lyr
                                case 0xd877fab2://"controltexturetexc"  standard_vehicle_wheel_2lyr
                                case 0x7b21acbf://"vehtintpalettetex"   standard_vehicle_wheel_2lyr
                                case 0x49d08baa://"liverycontroltex"    standard_vehicle_wheel_2lyr
                                case 0xdf186a0e://?    vehicle_generic

                                    break;
                                #endregion
                                default:
                                    if (Textures[0] == null) Textures[0] = tex;
                                    break;
                            }
                        }
                        break;
                }

            }


            var db = s.DrawBucket & 0x7F;
            if (db == 2)
            {
                var decalMode = 1u;
                switch (s.NameHash)
                {
                    case 0xf08729d4://"decal"
                    case 0x14e49f72://"decal_tnt"
                    case 0xd94d6305://"decal_dirt"
                    case 0x1510ebe7://"normal_decal"
                    case 0x938e49f1://"normal_decal_tnt"
                    case 0x1c1c2570://"normal_spec_decal"
                    case 0xa4f28a79://"spec_decal"
                    case 0xe0b4c573://"standard_decal"
                    case 0xd575813a://"standard_decal_tnt"
                    case 0x037206ee://"standard_decal_hbb"
                    case 0xd41ddcc3://"standard_decal_blend"
                    case 0xec8e6107://"standard_decal_blend_ground"
                    case 0x5ee453cc://"standard_decal_ground"
                    case 0x0eda3a8b://"standard_decal_heightmap"
                    case 0xea9cce3a://"standard_pxm_decal"
                    case 0x70746df0://"standard_pxm_decal_ground"
                    case 0x35186d39://"standard_vehicle_decal"
                    case 0x21609928://"trunk_nodpm_decal_blend"
                    case 0x25fc3d8e://"trunk_nodpm_decal_tnt"
                    case 0x6a36eb0a://"terrain_decal"
                    case 0xf95f3edc://"campfire_decal"
                    case 0xbd67c331://"campfire_standard_decal"
                        break;
                    case 0x5e927617://"standard_decal_normal_only"
                        decalMasks = new Vector4(0, 1, 0, 0);
                        break;
                    default:
                        break;
                }
                ShaderInputs.SetFloat4(0x5C3AB6E9, decalMasks); //"DecalMasks"
                ShaderInputs.SetUInt32(0x0188ECE8, decalMode);  //"DecalMode"
            }
            switch (s.NameHash)
            {
                case 0x10d73576://"grass_batch"
                case 0x6a4f2291://"grass_batch_floating_veg_no_bump"
                    ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
                    ShaderInputs.SetUInt32(0x65DD2E63, 1); //"MeshWindMode"  //grass wind mode
                    ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                    ShaderInputs.SetFloat(0xB52CC88F, BoundingBox.Size.Z); //"MeshWindHeight"
                    Textures[3] = Noise.Perm;
                    break;
                case 0x15305bec://"prop_batch"
                case 0xe1b144ec://"prop_2lyr_procedural_batch"
                    break;
                default:
                    if (db == 3)
                    {
                        ShaderInputs.SetUInt32(0x26E8F6BB, 1); //"NormalDoubleSided"  //flip normals if they are facing away from the camera
                    }
                    break;
            }


        }
        private void SetupTerrainShader(Rsc8Shader s)
        {
            SetCoreShader<BlendShader>(ShaderBucket.Solid);
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat4(0x7CB163F5, Vector4.One);//"BumpScales"
            ShaderInputs.SetFloat4(0xAD966CCC, new Vector4(1,1,0,0));//"UVScaleOffset"
            ShaderInputs.SetFloat4(0x640811D6, Vector4.One);//"UVIndices"
            ShaderInputs.SetFloat4(0x401BDDBB, Vector4.One);//"UVLookupIndex"

            var sp = s.GetParams();
            if (sp == null) return;

            Textures = new Texture[16];//albedo(0-3); normal(0-3); params(0-3); height; masks; lodcolour; lodnorm;
            for (int p = 0; p < sp.Length; p++)
            {
                var param = sp[p];
                var name = param.Info.Name;
                switch (param.Info.Type)
                {
                    case Rsc8ShaderParamType.CBuffer:
                        switch (name.Hash)
                        {
                            case 0xf6712b81://"bumpiness"
                                ShaderInputs.SetFloat4(0x7CB163F5, param.Vector);//"BumpScales"         float4
                                break;
                            case 0xc8ccec64://"uvscalebias"
                                ShaderInputs.SetFloat4(0xAD966CCC, param.Vector);//"UVScaleOffset"      float4
                                break;
                            case 0x724bed95://"uvset"
                                ShaderInputs.SetFloat4(0x640811D6, param.Vector);//"UVIndices"          float4(1-3)
                                break;
                            case 0xf354f896://"lookupuvset"
                                ShaderInputs.SetFloat4(0x401BDDBB, param.Vector);//"UVLookupIndex"      float(1-3)
                                break;
                            case 0xdb26e4de://"tintintensity"
                                ShaderInputs.SetFloat4(0xA83AA336, param.Vector);//"LODColourLevels"    float4
                                break;
                            case 0x1caef69a://"tintblendamount"
                                ShaderInputs.SetFloat4(0x8D01D9A3, param.Vector);//"LODColourBlends"    float4
                                break;
                            case 0xb2339a6c://"hbbrangescale1234"
                                ShaderInputs.SetFloat4(0xB0379AA1, param.Vector);//"HBBScales"          float4
                                break;
                            case 0x03754af2://"hbbrangebias1234"
                                ShaderInputs.SetFloat4(0xFF6E0669, param.Vector);//"HBBOffsets"         float4
                                break;
                            case 0xcbc6c5b3://"blendsoftness"
                                break; //         float4
                            case 0xa53f2e56://"wetness"
                            case 0x66035c96://"porosity"
                            case 0xdb3df29e://"terrainfresnel"
                            case 0x5eb2a42d://"pxmenabled"
                            case 0xa7f79e8f://"pxmscales1234"
                            case 0x552311cb://"pxmbiases1234"
                            case 0xd87b4f49://"puddleheightbias"
                            case 0xfb382d27://"puddlemaskscale"
                            case 0xeb2d8045://"clamplookuptexture"
                            case 0xf3ec7ec9://"detailindices"
                            case 0x26cc8f94://"detailsettings0"
                            case 0x18827300://"detailsettings1"
                            case 0x0750d09d://"detailsettings2"
                            case 0xf92d3456://"detailsettings3"
                            case 0x0e710045://"parallaxselfshadowamount"
                            case 0x4620a35d://"usetessellation"
                            case 0x3e9e055f://"pbrtweak_roughness"
                            case 0xe7851d21://"pbrtweak_ao"
                            case 0x1b5a9556://"pbrtweak_detail"
                            case 0x1c1acf8c://"pbrtweak_detailindex_"
                            case 0x9fbba584://similar/same value as uvscalebias? (128, 128, 0, 0)
                            case 0x7cf9469a://eg. 0,0
                            case 0xfeb9ba87://eg. 1
                            case 0xabb3f4dc://eg. 0   terrain_uber_4lyr_quicksand_dm_hbb
                                break;
                            default:
                                break;
                        }
                        break;
                    case Rsc8ShaderParamType.Unknown:
                        break;
                    case Rsc8ShaderParamType.Sampler:
                        break;
                    case Rsc8ShaderParamType.Texture:
                        var tex = param.Texture;
                        switch (name.Hash)
                        {
                            case 0xce7b968e: Textures[0] = tex; break; //"diffusetexture_layer0"
                            case 0xd883aa9e: Textures[1] = tex; break;//"diffusetexture_layer1"
                            case 0x32b9df09: Textures[2] = tex; break;//"diffusetexture_layer2"
                            case 0x3d10f3b7: Textures[3] = tex; break;//"diffusetexture_layer3"
                            case 0x27dbd2be: Textures[4] = tex; break;//"bumptexture_layer0"
                            case 0x7e1f7f44: Textures[5] = tex; break;//"bumptexture_layer1"
                            case 0x4c759bf1: Textures[6] = tex; break;//"bumptexture_layer2"
                            case 0xde84c011: Textures[7] = tex; break;//"bumptexture_layer3"
                            case 0x3022de38: Textures[8] = tex; break;//"materialmapatexture_layer0"
                            case 0x42110214: Textures[9] = tex; break;//"materialmapatexture_layer1"
                            case 0x0cd6179f: Textures[10] = tex; break;//"materialmapatexture_layer2"
                            case 0x3ea37b39: Textures[11] = tex; break;//"materialmapatexture_layer3"
                            case 0xc075f9b6: Textures[12] = tex; break;//"lookuptexture"
                            case 0x3fb7964f: Textures[13] = tex; break;//"tinttexture"
                            case 0x1a016c7e: Textures[14] = tex; break;//"tintbumptexture"
                            case 0x87b61eaf: Textures[15] = tex; break;//"heighttexturex" //_dm_hbb only

                            case 0x56d855c5://unk
                            case 0x0cd27763://"detailtexarrayn"
                                break;

                            case 0x4661065f:
                                return;//one file, i_11__hd_0_1_-2.ydr seems corrupted somehow

                            default:
                                break;
                        }
                        break;
                }

            }

        }
        private void SetupTerrainLodShader(Rsc8Shader s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 12); //"ParamsMapConfig" - RDR2 terrain LOD mode
            ShaderInputs.SetUInt32(0xE0D5A584, 1); //"NormalMapConfig" - direct normalmap output mode
            var sp = s.GetParams();
            if (sp == null) return;

            Textures = new Texture[5];
            for (int p = 0; p < sp.Length; p++)
            {
                var param = sp[p];
                var name = param.Info.Name;
                switch (param.Info.Type)
                {
                    case Rsc8ShaderParamType.Texture:
                        var tex = param.Texture;
                        switch (name.Hash)
                        {
                            case 0xc8e8c282://"diffusetex"
                                Textures[0] = tex;
                                break;
                            case 0xd7c38241://"bumptexture"
                                Textures[1] = tex;
                                break;
                            case 0x9e3722e4://"speculartexture"
                                Textures[2] = tex;
                                break;
                            case 0xffb38cd5://"materialbtexture"
                                Textures[3] = tex;
                                break;
                            case 0x0df47048://"diffusetex2"
                                Textures[4] = tex;
                                break;
                            case 0x5462abc0://"bumptexture2"
                                //Textures[5] = tex;
                                break;
                            case 0xc7f84d36://"speculartexture2"
                                //Textures[6] = tex;
                                break;
                            case 0x8eb4938d://"materialbtexture2"
                                //Textures[7] = tex;
                                break;
                            case 0x56d855c5://?
                                break;
                            default:
                                break;
                        }
                        break;
                }
            }


        }
        private void SetupTerrainSlodShader(Rsc8Shader s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 11); //"ParamsMapConfig" - RDR2 terrain slods mode
            ShaderInputs.SetUInt32(0xE0D5A584, 1); //"NormalMapConfig" - direct normalmap output mode
            var sp = s.GetParams();
            if (sp == null) return;

            Textures = new Texture[3];
            for (int p = 0; p < sp.Length; p++)
            {
                var param = sp[p];
                var name = param.Info.Name;
                switch (param.Info.Type)
                {
                    case Rsc8ShaderParamType.Texture:
                        var tex = param.Texture;
                        switch (name.Hash)
                        {
                            case 0xc8e8c282://"diffusetex"
                                Textures[0] = tex;
                                break;
                            case 0xd7c38241://"bumptexture"
                                Textures[1] = tex;
                                break;
                            case 0x9e3722e4://"speculartexture"
                                Textures[2] = tex;
                                break;
                            default:
                                break;
                        }
                        break;
                }
            }
        }
        private void SetupTreesShader(Rsc8Shader s)
        {
            SetupDefaultShader(s);

            IsSkin = false;//skin mesh and instanced trees don't currently play nice together...

            switch (s.NameHash)
            {
                case 0xa157712e://"trees_lod"
                case 0x5791780f://"trees"
                case 0x3b403319://"trees_standard"
                case 0xf691a45f://"trees_standard_frag_movable"
                case 0x970ad6ac://"trees_normal_spec"
                case 0xeaa102e6://"trees_standard_frag"
                case 0xe31afeb8://"trees_normal"
                case 0x8a61f85f://"trunk_nodpm"
                case 0x21609928://"trunk_nodpm_decal_blend"
                case 0x25fc3d8e://"trunk_nodpm_decal_tnt"
                case 0x62c0c7c8://"trunk_nodpm_frag"
                case 0x483d3da1://"standard_tree"
                    ShaderInputs.SetUInt32(0x65DD2E63, 5); //"MeshWindMode"
                    ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                    ShaderInputs.SetFloat(0xB52CC88F, MathF.Max(MathF.Max(BoundingBox.Maximum.Z, BoundingBox.Size.Z) * 6, 5)); //"MeshWindHeight"
                    ShaderInputs.SetUInt32(0x26E8F6BB, 0); //"NormalDoubleSided"
                    Textures[3] = Noise.Perm;
                    break;
            }
            switch (s.NameHash)
            {
                case 0xa157712e://"trees_lod"
                case 0x5791780f://"trees"
                case 0x3b403319://"trees_standard"
                case 0x970ad6ac://"trees_normal_spec"
                case 0xeaa102e6://"trees_standard_frag"
                case 0xe31afeb8://"trees_normal"
                    ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
                    break;
            }
        }


        public override string ToString()
        {
            return base.ToString() + " " + (ShaderRef?.NameHash.ToString() ?? "");
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableIndexBuffer : Rsc8BlockBase
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; } = 0x00000001409123e0;
        public uint IndicesCount { get; set; }  // m_indexCount
        public ushort IndexSize { get; set; } = 2; // m_indexSize  //TODO: do we need to support 32bit indices?
        public ushort Unk1 { get; set; }
        public uint BindFlags { get; set; } = 0x0020a000;   // m_bindFlags
        public uint Unknown_14h { get; set; }
        public Rsc8RawArr<ushort> IndexData { get; set; }   // m_indexData
        public ulong Unknown_20h { get; set; }
        public ulong Unknown_28h { get; set; }
        public Rsc8Ptr<Rsc8ShaderResourceView> SRV { get; set; }
        public ulong Unknown_38h { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            IndicesCount = reader.ReadUInt32();
            IndexSize = reader.ReadUInt16();
            Unk1 = reader.ReadUInt16();
            BindFlags = reader.ReadUInt32();
            Unknown_14h = reader.ReadUInt32();
            IndexData = reader.ReadRawArrPtr<ushort>();
            Unknown_20h = reader.ReadUInt64();
            Unknown_28h = reader.ReadUInt64();
            SRV = reader.ReadPtr<Rsc8ShaderResourceView>();
            Unknown_38h = reader.ReadUInt64();

            IndexData = reader.ReadRawArrItems(IndexData, IndicesCount);

            //switch (VFT)
            //{
            //    case 0x00000001409123e0:
            //    case 0x0000000140910f88:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (IndexSize != 2)
            //{ }//no hit
            //if (Unk1 != 0)
            //{ }//no hit
            //if (BindFlags != 0x0020a000)
            //{ }//no hit
            //if (Unknown_14h != 0)
            //{ }//no hit
            //if (Unknown_20h != 0)
            //{ }//no hit
            //if (Unknown_28h != 0)
            //{ }//no hit
            //if (Unknown_38h != 0)
            //{ }//no hit
            //var srv = SRV.Item;
            //if (srv != null)
            //{
            //    switch (srv.Unknown_08h)
            //    {
            //        case 0:
            //        case 0x0000000004790ce0:
            //        case 0x00000000047a3120:
            //        case 0x00000000047a9650:
            //        case 0x00000000047915f0:
            //        case 0x0000000004792720:
            //        case 0x00000000047a8790:
            //        case 0x00000000047b4ce0:
            //            //+more..
            //            break;
            //        default:
            //            break;
            //    }
            //    if (srv.Dimension != Rsc8ShaderResourceViewDimension.Buffer)
            //    { }//no hit
            //    if (srv.Unknown_20h != 0)
            //    { }//no hit
            //    if (srv.Unknown_28h != 0)
            //    { }//no hit
            //    if (srv.Unknown_30h != 0)
            //    { }//no hit
            //    if (srv.Unknown_38h != 0)
            //    { }//no hit
            //}
            //else
            //{ }//no hit
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt32(IndicesCount);
            writer.WriteUInt16(IndexSize);
            writer.WriteUInt16(Unk1);
            writer.WriteUInt32(BindFlags);
            writer.WriteUInt32(Unknown_14h);
            writer.WriteRawArrPtr(IndexData);
            writer.WriteUInt64(Unknown_20h);
            writer.WriteUInt64(Unknown_28h);
            writer.WritePtr(SRV);
            writer.WriteUInt64(Unknown_38h);
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableVertexBuffer : Rsc8BlockBase
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; } = 0x0000000140912400;  // grcVertexBuffer
        public uint VertexCount { get; set; }       // m_vertexCount
        public ushort VertexStride { get; set; }
        public ushort Unk1 { get; set; }
        public uint BindFlags { get; set; } = 0x00209000;   // m_bindFlags
        public uint Unknown_Ch { get; set; }
        public Rsc8RawArr<byte> VertexData { get; set; }    // m_vertexData
        public ulong Pad1 { get; set; }             // m_pad
        public ulong Pad2 { get; set; }             // m_pad2
        public Rsc8Ptr<Rsc8ShaderResourceView> SRV { get; set; }   // m_srv
        public Rsc8Ptr<Rsc8DrawableVertexFormat> VertexFormat { get; set; }  // m_vertexFormat (rage::grcFvf)

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            VertexCount = reader.ReadUInt32();
            VertexStride = reader.ReadUInt16();
            Unk1 = reader.ReadUInt16();
            BindFlags = reader.ReadUInt32();
            Unknown_Ch = reader.ReadUInt32();
            VertexData = reader.ReadRawArrPtr<byte>();
            Pad1 = reader.ReadUInt64();
            Pad2 = reader.ReadUInt64();
            SRV = reader.ReadPtr<Rsc8ShaderResourceView>();
            VertexFormat = reader.ReadPtr<Rsc8DrawableVertexFormat>();

            VertexData = reader.ReadRawArrItems(VertexData, VertexCount * VertexStride);


            #region research
            //switch (VFT)
            //{
            //    case 0x0000000140912400:
            //    case 0x0000000140910fa8:
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Unk1 != 0)
            //{ }//no hit
            //if (BindFlags != 0x00209000)
            //{ }//no hit
            //if (Unknown_Ch != 0)
            //{ }//no hit
            //if (Pad1 != 0)
            //{ }//no hit
            //if (Pad2 != 0)
            //{ }//no hit
            //var srv = SRV.Item;
            //if (srv != null)
            //{
            //    switch (srv.Unknown_08h)
            //    {
            //        case 0:
            //        case 0x0000000004793090:
            //        case 0x00000000047a3b80:
            //        case 0x00000000047a9a20:
            //        case 0x00000000047917c0:
            //        case 0x0000000004795130:
            //        case 0x00000000047a9bd0:
            //        case 0x00000000047b5680:
            //            //+more..
            //            break;
            //        default:
            //            break;
            //    }
            //    if (srv.Dimension != Rsc8ShaderResourceViewDimension.Buffer)
            //    { }//no hit
            //    if (srv.Unknown_20h != 0)
            //    { }//no hit
            //    if (srv.Unknown_28h != 0)
            //    { }//no hit
            //    if (srv.Unknown_30h != 0)
            //    { }//no hit
            //    if (srv.Unknown_38h != 0)
            //    { }//no hit
            //}
            //else
            //{ }//no hit
            #endregion
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WriteUInt32(VertexCount);
            writer.WriteUInt16(VertexStride);
            writer.WriteUInt16(Unk1);
            writer.WriteUInt32(BindFlags);
            writer.WriteUInt32(Unknown_Ch);
            writer.WriteRawArrPtr(VertexData);
            writer.WriteUInt64(Pad1);
            writer.WriteUInt64(Pad2);
            writer.WritePtr(SRV);
            writer.WritePtr(VertexFormat);
        }
    }
    [TC(typeof(EXP))] public class Rsc8DrawableVertexFormat : Rsc8BlockBase
    {
        public override ulong BlockLength => 316;
        public uint[] Offsets { get; set; }//[52]
        public byte[] Sizes { get; set; }//[52]
        public byte[] Types { get; set; }//[52]
        public uint Data { get; set; }

        public bool HasSOA //seems to always be true
        {
            get => (Data & 1) > 0;
        }
        public bool Flag //seems to always be false
        {
            get => ((Data >> 1) & 1) > 0;
        }
        public byte VertexSize
        {
            get => (byte)((Data >> 2) & 0xFF);
            set => Data = (Data & 0xFFFFFC03) + ((value & 0xFFu) << 2);
        }
        public uint VertexCount
        {
            get => ((Data >> 10) & 0x3FFFFF);
            set => Data = (Data & 0x3FF) + ((value & 0x3FFFFF) << 10);
        }
        public VertexLayout EngineVertexLayout
        {
            get => GetEngineLayout();
        }
        public uint ColourSemanticIndex //some layouts start the colour semantics at an index other than 0
        {
            get
            {
                if (Types[24] != 0) return 0;
                if (Types[25] != 0) return 1;
                if (Types[26] != 0) return 2;
                if (Types[27] != 0) return 3;
                return 0;
            }
        }

        public Rsc8DrawableVertexFormat() { }
        public Rsc8DrawableVertexFormat(VertexLayout engineLayout, int vertexCount, uint colourSemIndex = 0)
        {
            var offs = new uint[52];
            var sizs = new byte[52];
            var typs = new byte[52];
            var stride = ((uint)engineLayout.Stride) & 0xFF;
            var count = ((uint)vertexCount) & 0x3FFFFF;
            var formats = engineLayout.Formats;
            var semantics = engineLayout.Semantics;
            var semcounts = new uint[8];
            semcounts[4] = colourSemIndex;//some formats have first colour semantic index other than 0
            var offset = 0u;
            for (int i = 0; i < 16; i++)
            {
                var i4 = i * 4;
                var efmt = (VertexElementFormat)((formats >> i4) & 0xF);
                if (efmt == VertexElementFormat.None) break;
                var esiz = (byte)VertexElementFormats.GetSizeInBytes(efmt);
                var esem = (uint)((semantics >> i4) & 0x7);
                ref var semi = ref semcounts[esem];
                var fei = GetFileElementIndex(esem, semi);
                var fef = (byte)GetFileElementFormat(efmt);
                offs[fei] = offset;
                sizs[fei] = esiz;
                typs[fei] = fef;
                offset += esiz * count;
                semi++;
            }
            Offsets = offs;
            Sizes = sizs;
            Types = typs;
            Data = 1 + (stride << 2) + (count << 10);
        }

        public override void Read(Rsc8DataReader reader)
        {
            Offsets = reader.ReadStructArray<uint>(52);
            Sizes = reader.ReadStructArray<byte>(52);
            Types = reader.ReadStructArray<byte>(52);
            Data = reader.ReadUInt32();

            //if (HasSOA == false)
            //{ }
            //if (Flag == true)
            //{ }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteStructArray<uint>(Offsets);
            writer.WriteStructArray<byte>(Sizes);
            writer.WriteStructArray<byte>(Types);
            writer.WriteUInt32(Data);
        }

        public VertexLayout GetEngineLayout()
        {
            ulong formats = 0;
            ulong semantics = 0;
            int eidx = 0;
            for (int i = 0; i < 52; i++)
            {
                //var o = Offsets[i];
                //var s = Sizes[i];
                var t = (Rsc8DrawableVertexElementFormat)Types[i];
                if (t != Rsc8DrawableVertexElementFormat.NONE)
                {
                    var i4 = eidx * 4;
                    var efmt = GetEngineElementFormat(t);
                    var esem = GetEngineElementSemantic(i);
                    formats += (((ulong)efmt) << i4);
                    semantics += (((ulong)esem) << i4);
                    eidx++;
                }
            }

            var vl = new VertexLayout(formats, semantics);
            vl.NonInterleaved = true;

            return vl;
        }

        private static VertexElementFormat GetEngineElementFormat(Rsc8DrawableVertexElementFormat f)
        {
            switch (f)
            {
                case Rsc8DrawableVertexElementFormat.R32G32B32A32_FLOAT: return VertexElementFormat.Float4;
                case Rsc8DrawableVertexElementFormat.R32G32B32_FLOAT: return VertexElementFormat.Float3;
                case Rsc8DrawableVertexElementFormat.R16G16B16A16_FLOAT: return VertexElementFormat.Half4;
                case Rsc8DrawableVertexElementFormat.R32G32_TYPELESS: return VertexElementFormat.Float2;
                case Rsc8DrawableVertexElementFormat.D3DX_R10G10B10A2: return VertexElementFormat.Dec3N;
                case Rsc8DrawableVertexElementFormat.R8G8B8A8_UNORM: return VertexElementFormat.Colour;
                case Rsc8DrawableVertexElementFormat.R8G8B8A8_UINT: return VertexElementFormat.UByte4;
                case Rsc8DrawableVertexElementFormat.R16G16_FLOAT: return VertexElementFormat.Half2;
                default: 
                    return VertexElementFormat.None;
            }
        }
        private static byte GetEngineElementSemantic(int i)
        {
            var i4 = i / 4;
            switch (i4)
            {
                default:
                case 0: return 0; //"POSITION"
                case 1: return 3; //"NORMAL"
                case 2: return 6; //"TANGENT"
                case 3: return 7; //"BINORMAL"
                case 4: return 1; //"BLENDWEIGHTS"
                case 5: return 2; //"BLENDINDICES"
                case 6: return 4; //"COLOR"
                case 7:
                case 8:
                case 9:
                case 10:
                case 11:
                case 12: return 5; //"TEXCOORD"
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
                00"POSITION",
                01"POSITION1",
                02"POSITION2",
                03"POSITION3",
                04"NORMAL",
                05"NORMAL1",
                06"NORMAL2",
                07"NORMAL3",
                08"TANGENT",
                09"TANGENT1",
                10"TANGENT2",
                11"TANGENT3",
                12"BINORMAL",
                13"BINORMAL1",
                14"BINORMAL2",
                15"BINORMAL3",
                16"BLENDWEIGHT",
                17"BLENDWEIGHT1",
                18"BLENDWEIGHT2",
                19"BLENDWEIGHT3",
                20"BLENDINDICIES",
                21"BLENDINDICIES1",
                22"BLENDINDICIES2",
                23"BLENDINDICIES3",
                24"COLOR0",
                25"COLOR1",
                26"COLOR2",
                27"COLOR3",
                28"TEXCOORD0",
                29"TEXCOORD1",
                30"TEXCOORD2",
                31"TEXCOORD3",
                32"TEXCOORD4",
                33"TEXCOORD5",
                34"TEXCOORD6",
                35"TEXCOORD7",
                36"TEXCOORD8",
                37"TEXCOORD9",
                38"TEXCOORD10",
                39"TEXCOORD11",
                40"TEXCOORD12",
                41"TEXCOORD13",
                42"TEXCOORD14",
                43"TEXCOORD15",
                44"TEXCOORD16",
                45"TEXCOORD17",
                46"TEXCOORD18",
                47"TEXCOORD19",
                48"TEXCOORD20",
                49"TEXCOORD21",
                50"TEXCOORD22",
                51"TEXCOORD23",
            };
             */
        }


        private static Rsc8DrawableVertexElementFormat GetFileElementFormat(VertexElementFormat f)
        {
            switch (f)
            {
                case VertexElementFormat.Float4: return Rsc8DrawableVertexElementFormat.R32G32B32A32_FLOAT;
                case VertexElementFormat.Float3: return Rsc8DrawableVertexElementFormat.R32G32B32_FLOAT;
                case VertexElementFormat.Half4: return Rsc8DrawableVertexElementFormat.R16G16B16A16_FLOAT;
                case VertexElementFormat.Float2: return Rsc8DrawableVertexElementFormat.R32G32_TYPELESS;
                case VertexElementFormat.Dec3N: return Rsc8DrawableVertexElementFormat.D3DX_R10G10B10A2;
                case VertexElementFormat.Colour: return Rsc8DrawableVertexElementFormat.R8G8B8A8_UNORM;
                case VertexElementFormat.UByte4: return Rsc8DrawableVertexElementFormat.R8G8B8A8_UINT;
                case VertexElementFormat.Half2: return Rsc8DrawableVertexElementFormat.R16G16_FLOAT;
                default:
                    return Rsc8DrawableVertexElementFormat.NONE;
            }
        }
        private static uint GetFileElementIndex(uint s, uint si)
        {
            //get the rage element index (0-51) given engine semantic and semantic index
            var i = 0u;
            switch (s)
            {
                case 0: i = 0; break;  //"POSITION"
                case 1: i = 16; break; //"BLENDWEIGHTS"
                case 2: i = 20; break; //"BLENDINDICES"
                case 3: i = 4; break;  //"NORMAL"
                case 4: i = 24; break; //"COLOR"
                case 5: i = 28; break; //"TEXCOORD"
                case 6: i = 8; break;  //"TANGENT"
                case 7: i = 12; break; //"BINORMAL"
            }
            return i + si;
        }


    }
    public enum Rsc8DrawableVertexElementFormat : byte
    {
        NONE = 0,
        R32G32B32A32_FLOAT = 2,
        R32G32B32_FLOAT = 6,
        R16G16B16A16_FLOAT = 10,
        R32G32_TYPELESS = 16,
        D3DX_R10G10B10A2 = 24,
        R8G8B8A8_UNORM = 28,
        R8G8B8A8_UINT = 30,
        R16G16_FLOAT = 34,
    }


    [TC(typeof(EXP))] public class Rsc8ShaderGroup : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong VFT { get; set; }
        public Rsc8Ptr<Rsc8TextureDictionary> TextureDictionary { get; set; }
        public Rsc8PtrArr<Rsc8Shader> Shaders { get; set; }
        public ulong unk20_Array { get; set; }
        public ushort unk20_Count { get; set; }
        public ushort unk20_Size { get; set; }
        public uint unk20_Pad { get; set; }
        public ulong unk30 { get; set; }
        public ulong unk38 { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            TextureDictionary = reader.ReadPtr<Rsc8TextureDictionary>();
            Shaders = reader.ReadPtrArr<Rsc8Shader>();
            unk20_Array = reader.ReadUInt64();//array of what exactly?? IV has Flags and unk, both uint array
            unk20_Count = reader.ReadUInt16();
            unk20_Size = reader.ReadUInt16();
            unk20_Pad = reader.ReadUInt32();
            unk30 = reader.ReadUInt64();
            unk38 = reader.ReadUInt64();

            //switch (VFT)
            //{
            //    case 0x0000000140912c88:
            //    case 0x0000000140911838:
            //        break;
            //    default:
            //        break;
            //}
            //if (unk20_Array != 0)
            //{ }
            //if (unk20_Count != 0)
            //{ }
            //if (unk30 != 0)
            //{ }
            //if(unk38!=0)
            //{ }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(VFT);
            writer.WritePtr(TextureDictionary);
            writer.WritePtrArr(Shaders);
            writer.WriteUInt64(unk20_Array);
            writer.WriteUInt16(unk20_Count);
            writer.WriteUInt16(unk20_Size);
            writer.WriteUInt32(unk20_Pad);
            writer.WriteUInt64(unk30);
            writer.WriteUInt64(unk38);
        }

        public void Read(MetaNodeReader reader)
        {
            TextureDictionary = new(reader.ReadNode<Rsc8TextureDictionary>("TextureDictionary"));
            Shaders = new(reader.ReadNodeArray<Rsc8Shader>("Shaders"));
            
            //replace textures in shader params with embedded ones if they were imported
            if ((TextureDictionary.Item != null) && (Shaders.Items != null))
            {
                var td = new Dictionary<JenkHash, Rsc8Texture>();
                var txd = TextureDictionary.Item;
                var ths = txd.Hashes.Items;
                var txs = txd.Textures.Items;
                var imax = Math.Min(txs?.Length ?? 0, ths?.Length ?? 0);
                for (int i = 0; i < imax; i++) td[ths[i]] = txs[i];
                foreach (var shader in Shaders.Items)
                {
                    var sps = shader.GetParams();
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
                    var texs = shader.Parameters.Item?.Textures;
                    if (texs != null)
                    {
                        for (int i = 0; i < texs.Length; i++)
                        {
                            var tex = texs[i];
                            if (tex == null) continue;
                            var th = new JenkHash(tex.Name?.ToLowerInvariant());
                            if (th == 0) continue;
                            if (td.TryGetValue(th, out var tex2))
                            {
                                texs[i] = tex2;
                            }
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
    [TC(typeof(EXP))] public class Rsc8Shader : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public JenkHash NameHash { get; set; }          // m_shaderHash
        public uint Unk_04 { get; set; } = 0x6d657461; //"meta"
        public Rsc8Ptr<Rsc8ShaderParams> Parameters { get; set; } // m_parameters
        public ulong TextureRefs { get; set; } //m_textureRefs
        public ulong UnknownsPtr { get; set; }//pointer to unknown type parameters data
        public Rsc8Ptr<Rsc8ShaderParamData> ParameterData { get; set; }// m_parameterData (sgaShaderParamData)
        public ulong Pad_28 { get; set; }
        public ulong Pad_30 { get; set; }
        public byte Unk_38 { get; set; }
        public byte DrawBucket { get; set; }
        public ushort ParameterDataSize { get; set; }
        public byte DrawBucketMask { get; set; }// 1<<DrawBucket
        public byte Unk_3D { get; set; } = 0xFF;
        public ushort Unk_3E { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            NameHash = reader.ReadUInt32();
            Unk_04 = reader.ReadUInt32();
            Parameters = reader.ReadPtrPtr<Rsc8ShaderParams>();
            TextureRefs = reader.ReadUInt64();
            UnknownsPtr = reader.ReadUInt64();
            ParameterData = reader.ReadPtr<Rsc8ShaderParamData>();
            Pad_28 = reader.ReadUInt64();
            Pad_30 = reader.ReadUInt64();
            Unk_38 = reader.ReadByte();
            DrawBucket = reader.ReadByte();
            ParameterDataSize = reader.ReadUInt16();
            DrawBucketMask = reader.ReadByte();
            Unk_3D = reader.ReadByte();
            Unk_3E = reader.ReadUInt16();

            var pdat = ParameterData.Item;
            if (pdat != null)
            {
                Parameters = reader.ReadPtrItem(Parameters, (rdr) => new Rsc8ShaderParams(pdat, TextureRefs, UnknownsPtr, ParameterDataSize));
            }
            //else
            //{ }//no hit

            //switch (Unk_04)
            //{
            //    case 0x6d657461: //"meta"
            //        break;
            //    default:
            //        break;//no hit
            //}
            //if (Pad_28 != 0)
            //{ }//no hit
            //if (Pad_30 != 0)
            //{ }//no hit
            //if (Unk_38 != 0)
            //{ }//no hit
            //if (DrawBucketMask != (1u << (DrawBucket & 0x7F)))
            //{ }//no hit
            //if (Unk_3D != 0xFF)
            //{ }//no hit
            //switch (Unk_3E)
            //{
            //    case 0:
            //    case 0x00f3://cen_e_01_stage1_a_mp.ydr
            //        break;
            //    default:
            //        break;//no hit
            //}
        }
        public override void Write(Rsc8DataWriter writer)
        {
            var p = Parameters.Item;
            if (p == null) throw new Exception($"Shader \"{NameHash}\" is missing Parameters object!");
            writer.WriteUInt32(NameHash);
            writer.WriteUInt32(Unk_04);
            writer.WritePtr(Parameters);
            writer.WritePtrEmbed(p.Textures, p, p.TexturesOffset);
            writer.WritePtrEmbed(p.Unknowns, p, p.UnknownsOffset);
            writer.WritePtr(ParameterData);
            writer.WriteUInt64(Pad_28);
            writer.WriteUInt64(Pad_30);
            writer.WriteByte(Unk_38);
            writer.WriteByte(DrawBucket);
            writer.WriteUInt16(ParameterDataSize);
            writer.WriteByte(DrawBucketMask);
            writer.WriteByte(Unk_3D);
            writer.WriteUInt16(Unk_3E);
        }

        public void Read(MetaNodeReader reader)
        {
            NameHash = new JenkHash(reader.ReadString("Name"));
            DrawBucket = reader.ReadByte("DrawBucket");
            if (reader.ReadBool("DrawBucketFlag")) DrawBucket |= 0x80;
            Unk_3E = reader.ReadUInt16("Unknown_3E");
            Parameters = new(reader.ReadNode<Rsc8ShaderParams>("Parameters"));
            ParameterData = new(Parameters.Item?.ParamsData);
            ParameterDataSize = (ushort)(Parameters.Item?.DataSize ?? 0);
            DrawBucketMask = (byte)(1u << DrawBucket);
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", NameHash.ToString());
            writer.WriteByte("DrawBucket", (byte)(DrawBucket & 0x7F));
            if (DrawBucket >= 0x80) writer.WriteBool("DrawBucketFlag", true);
            if (Unk_3E != 0) writer.WriteUInt16("Unknown_3E", Unk_3E);
            writer.WriteNode("Parameters", Parameters.Item);
        }


        public Rsc8ShaderParam[] GetParams()
        {
            var sp = Parameters.Item;
            return sp?.Params;
        }

        public override string ToString()
        {
            return NameHash.ToString();
        }
    }
    [TC(typeof(EXP))] public class Rsc8ShaderParams : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => (ulong)Math.Max(DataSize, 8);
        public Rsc8ShaderParam[] Params { get; set; }
        public Rsc8ShaderParamData ParamsData { get; set; }
        public ulong TexturesPtr { get; set; }
        public ulong UnknownsPtr { get; set; }
        public int DataSize { get; set; }
        public ulong[] BufferPtrs { get; set; }//4x copies of buffers.. buffer data immediately follows pointers array
        public Rsc8RawPtrArr<Rsc8TextureBase> TextureRefs { get; set; }//texture pointers embedded
        public Rsc8TextureBase[] Textures { get; set; }
        public ulong[] Unknowns { get; set; }//this always seems to be an array of 0's
        public byte[] Samplers { get; set; }//sampler register indices?
        public uint[] BufferSizes { get; set; }//sizes of all buffers
        public uint BuffersCount;
        public uint BuffersDataSize;
        public ulong TexturesOffset { get; set; }
        public ulong UnknownsOffset { get; set; }


        public Rsc8ShaderParams() { }
        public Rsc8ShaderParams(Rsc8ShaderParamData paramsdata, ulong texsptr, ulong unksptr, int datasize)
        {
            ParamsData = paramsdata;
            TexturesPtr = texsptr;
            UnknownsPtr = unksptr;
            DataSize = datasize;
        }

        public override void Read(Rsc8DataReader reader)
        {
            var infos = ParamsData?.Params;
            if (infos == null)
            { return; }

            var bcnt = ParamsData.NumBuffers;
            var spos = reader.Position;
            BufferPtrs = reader.ReadStructArray<ulong>(bcnt * 4u);//4x copies of buffers..
            BuffersCount = bcnt;
            BufferSizes = new uint[bcnt];//this might affect load performance slightly, but needed for XML and saving
            for (int i = 0; i < bcnt; i++)
            {
                BufferSizes[i] = (uint)(BufferPtrs[i + 1] - BufferPtrs[i]);
            }

            if (TexturesPtr != 0) TexturesOffset = TexturesPtr - spos;
            if (UnknownsPtr != 0) UnknownsOffset = UnknownsPtr - spos;

            var p0 = 0ul;
            var p1 = 0ul;
            if ((BufferPtrs != null) && (BufferPtrs.Length > bcnt))
            {
                p0 = BufferPtrs[0];
                p1 = BufferPtrs[bcnt];
            }
            var ptrslen = bcnt * 8 * 4;
            var bufslen = (int)(p1 - p0) * 4;
            var texslen = ParamsData.NumTextures * 8 * 4;
            var unkslen = ParamsData.NumUnknowns * 8 * 4;
            var smpslen = ParamsData.NumSamplers;
            var totlen = ptrslen + bufslen + texslen + unkslen + smpslen;
            BuffersDataSize = (uint)bufslen;
            if (DataSize != totlen)
            { }//no hit


            if (TexturesPtr != 0)
            {
                TextureRefs = new Rsc8RawPtrArr<Rsc8TextureBase>() { Position = TexturesPtr };
                TextureRefs = reader.ReadRawPtrArrItems(TextureRefs, ParamsData.NumTextures * 4u);
                Textures = TextureRefs.Items;
            }
            if (UnknownsPtr != 0)
            {
                reader.Position = UnknownsPtr;
                Unknowns = reader.ReadStructArray<ulong>(ParamsData.NumUnknowns * 4u);
            }
            if (ParamsData.NumSamplers > 0)
            {
                reader.Position = spos + (ulong)(ptrslen + bufslen + texslen + unkslen);
                Samplers = reader.ReadStructArray<byte>(ParamsData.NumSamplers);
            }

            reader.Position = spos;
            Params = new Rsc8ShaderParam[infos.Length];
            for (int i = 0; i < infos.Length; i++)
            {
                var info = infos[i];
                var pai = new Rsc8ShaderParam(info, this);
                Params[i] = pai;
                pai.Read(reader);
            }



        }
        public override void Write(Rsc8DataWriter writer)
        {
            var ptrslen = BuffersCount * 8 * 4;
            var bufslen = BuffersDataSize;
            var texslen = (uint)ParamsData.NumTextures * 8 * 4;
            var unkslen = (uint)ParamsData.NumUnknowns * 8 * 4;
            var smpslen = (uint)ParamsData.NumSamplers;
            var spos = writer.Position;
            var offset = ptrslen;
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < BufferSizes.Length; j++)
                {
                    writer.WritePtrEmbed(this, this, offset);
                    offset += BufferSizes[j];
                }
            }
            if (Params != null)
            {
                var bufsiz = bufslen / 4;
                var bufoffs = new uint[BufferSizes.Length];
                offset = 0;
                for (int i = 0; i < BufferSizes.Length; i++)
                {
                    bufoffs[i] = offset;
                    offset += BufferSizes[i];
                }
                for (int i = 0; i < 4; i++)
                {
                    var basepos = spos + ptrslen + ((uint)i * bufsiz);
                    for (int j = 0; j < Params.Length; j++)
                    {
                        Params[j].Write(writer, basepos, bufoffs);
                    }
                }
            }
            if (Textures != null)
            {
                writer.Position = spos + ptrslen + bufslen;
                for (int i = 0; i < Textures.Length; i++)
                {
                    writer.WritePtr(new Rsc8Ptr<Rsc8TextureBase>(Textures[i]));
                }
            }
            if (Unknowns != null)
            {
                writer.Position = spos + ptrslen + bufslen + texslen;
                for (int i = 0; i < Unknowns.Length; i++)
                {
                    writer.WriteUInt64(Unknowns[i]);
                }
            }
            if (Samplers != null)
            {
                writer.Position = spos + ptrslen + bufslen + texslen + unkslen;
                writer.WriteBytes(Samplers);
            }

        }

        public void Read(MetaNodeReader reader)
        {
            BufferSizes = reader.ReadUInt32Array("BufferSizes");
            BuffersCount = (uint)(BufferSizes?.Length ?? 0);
            var bds = 0u;
            if (BufferSizes != null) foreach (var bs in BufferSizes) bds += bs;
            BuffersDataSize = bds * 4;
            Params = reader.ReadNodeArray<Rsc8ShaderParam>("Items", t => new Rsc8ShaderParam(this));

            if (Params == null)
            { }

            var pcnt = Params?.Length ?? 0;
            var pinfos = new Rsc8ShaderParamInfo[pcnt];
            var bufcnt = (int)BuffersCount;
            var texcnt = 0;
            var unkcnt = 0;
            var smpcnt = 0;
            for (int i = 0; i < pcnt; i++)
            {
                pinfos[i] = Params[i].Info;
                switch (pinfos[i].Type)
                {
                    case Rsc8ShaderParamType.Texture: texcnt++; break;
                    case Rsc8ShaderParamType.Unknown: unkcnt++; break;
                    case Rsc8ShaderParamType.Sampler: smpcnt++; break;
                }
            }
            ParamsData = new Rsc8ShaderParamData()
            {
                NumBuffers = (byte)bufcnt,
                NumTextures = (byte)texcnt,
                NumUnknowns = (byte)unkcnt,
                NumSamplers = (byte)smpcnt,
                NumParams = (uint)pcnt,
                Params = pinfos
            };

            var texarr = new Rsc8TextureBase[texcnt * 4];
            var unkarr = new ulong[unkcnt * 4];
            var smparr = new byte[smpcnt];
            for (int i = 0; i < pcnt; i++)
            {
                var p = Params[i];
                var info = p.Info;
                pinfos[i] = info;
                switch (info.Type)
                {
                    case Rsc8ShaderParamType.Texture:
                        if (info.TextureIndex < texcnt) texarr[info.TextureIndex] = p.Texture;
                        break;
                    case Rsc8ShaderParamType.Unknown://this probably isn't necessary since these should all be 0
                        if (info.SamplerIndex < unkcnt) unkarr[info.SamplerIndex] = p.UnkVal;
                        break;
                    case Rsc8ShaderParamType.Sampler:
                        if (info.SamplerIndex < smpcnt) smparr[info.SamplerIndex] = p.Sampler;
                        break;
                }
                if (info.Type != Rsc8ShaderParamType.Texture) continue;
            }
            Textures = texarr;
            Unknowns = unkarr;
            Samplers = smparr;

            var ptrslen = bufcnt * 8 * 4;
            var bufslen = (int)BuffersDataSize;
            var texslen = ParamsData.NumTextures * 8 * 4;
            var unkslen = ParamsData.NumUnknowns * 8 * 4;
            var smpslen = ParamsData.NumSamplers;
            var totlen = ptrslen + bufslen + texslen + unkslen + smpslen;
            DataSize = totlen;

            TexturesOffset = (ulong)(ptrslen + bufslen);
            UnknownsOffset = TexturesOffset + (ulong)texslen;

        }
        public void Write(MetaNodeWriter writer)
        {
            if (BuffersCount > 0) writer.WriteUInt32Array("BufferSizes", BufferSizes);
            writer.WriteNodeArray("Items", Params);
        }
    }
    [TC(typeof(EXP))] public class Rsc8ShaderParam : MetaNode
    {
        public Rsc8ShaderParamInfo Info { get; set; }
        public Rsc8ShaderParams Owner { get; set; }
        public Rsc8TextureBase Texture { get; set; }
        public byte Sampler { get; set; }
        public ulong UnkVal { get; set; }
        public Vector4 Vector { get; set; }
        public Vector4[] Array { get; set; }


        public Rsc8ShaderParam() { }
        public Rsc8ShaderParam(Rsc8ShaderParams owner)
        {
            Owner = owner;
        }
        public Rsc8ShaderParam(Rsc8ShaderParamInfo info, Rsc8ShaderParams owner)
        {
            Info = info;
            Owner = owner;
        }

        public void Read(Rsc8DataReader reader)
        {
            switch (Info.Type)
            {
                default:
                case Rsc8ShaderParamType.Texture:
                    var texs = Owner.Textures;
                    if (texs != null)
                    {
                        var ti = Info.TextureIndex;
                        if (ti < texs.Length)
                        {
                            Texture = texs[ti];
                        }
                        else
                        { }
                    }
                    else
                    { }
                    break;
                case Rsc8ShaderParamType.Unknown:
                    var unks = Owner.Unknowns;
                    if (unks != null)
                    {
                        var si = Info.SamplerIndex;//.UnkIndex would probably be the same
                        if (si < unks.Length)
                        {
                            UnkVal = unks[si];
                        }
                        else
                        { }
                    }
                    else
                    { }
                    break;
                case Rsc8ShaderParamType.Sampler:
                    var smps = Owner.Samplers;
                    if (smps != null)
                    {
                        var si = Info.SamplerIndex;
                        if (si < smps.Length)
                        {
                            Sampler = smps[si];
                        }
                        else
                        { }
                    }
                    else
                    { }
                    break;
                case Rsc8ShaderParamType.CBuffer:
                    if ((Info.ParamLength) % 4 != 0)
                    { }
                    var cbi = Info.CBufferIndex;
                    var ptrs = Owner.BufferPtrs;
                    var baseptr = ((ptrs != null) && (ptrs.Length > cbi)) ? ptrs[cbi] : 0;
                    if (baseptr != 0)
                    {
                        reader.Position = baseptr + Info.ParamOffset;
                        uint fcnt = Info.ParamLength / 4u;
                        uint arrsiz = Info.ParamLength / 16u;
                        switch (fcnt)
                        {
                            case 0:
                                break;
                            case 1: Vector = new Vector4(reader.ReadSingle(), 0, 0, 0); break;
                            case 2: Vector = new Vector4(reader.ReadVector2(), 0, 0); break;
                            case 3: Vector = new Vector4(reader.ReadVector3(), 0); break;
                            case 4: Vector = reader.ReadVector4(); break;
                            default:
                                if (arrsiz == 0)
                                { }
                                Array = reader.ReadStructArray<Vector4>(arrsiz);
                                break;
                        }
                    }
                    else
                    { throw new Exception("Error reading shader parameter buffer!"); } // i_11__hd_0_1_-2.ydr
                    break;
            }
        }
        public void Write(Rsc8DataWriter writer, ulong basepos, uint[] bufoffs)
        {
            //this should write only the CBuffer data
            if (Info.Type != Rsc8ShaderParamType.CBuffer) return;

            var cbi = Info.CBufferIndex;
            if (cbi >= bufoffs.Length) return;
            var cbo = bufoffs[cbi];
            var po = cbo + Info.ParamOffset;
            writer.Position = basepos + po;

            uint fcnt = Info.ParamLength / 4u;
            uint arrsiz = Info.ParamLength / 16u;
            switch (fcnt)
            {
                case 0:
                    break;
                case 1: writer.WriteSingle(Vector.X); break;
                case 2: writer.WriteVector2(Vector.XY()); break;
                case 3: writer.WriteVector3(Vector.XYZ()); break;
                case 4: writer.WriteVector4(Vector); break;
                default:
                    if (arrsiz == 0)
                    { }
                    writer.WriteStructArray(Array);
                    break;
            }

        }

        public void Read(MetaNodeReader reader)
        {
            var info = new Rsc8ShaderParamInfo();
            info.Type = reader.ReadEnum<Rsc8ShaderParamType>("@type");
            info.Name = new JenkHash(reader.ReadString("@name"));
            switch (info.Type)
            {
                case Rsc8ShaderParamType.Texture:
                    info.TextureIndex = reader.ReadByte("@index");
                    var tn = reader.ReadString("@texture");
                    if (!string.IsNullOrEmpty(tn))
                    {
                        Texture = new Rsc8TextureBase() { Name = tn };
                        Texture.Flags = reader.ReadUInt32("@flags", 0x10000000u);
                        Texture.Dimension = Rsc8TextureDimension.Texture2D;
                        Texture.TileMode = Rsc8TextureTileMode.Auto;
                    }
                    //TODO: more texture attributes?
                    break;
                case Rsc8ShaderParamType.Unknown:
                    info.SamplerIndex = reader.ReadByte("@index");
                    //UnkVal = reader.ReadUInt64("@unk");
                    break;
                case Rsc8ShaderParamType.Sampler:
                    info.SamplerIndex = reader.ReadByte("@index");
                    Sampler = reader.ReadByte("@sampler");
                    break;
                case Rsc8ShaderParamType.CBuffer:
                    info.CBufferIndex = reader.ReadByte("@buffer");
                    info.ParamOffset = reader.ReadUInt16("@offset");
                    info.ParamLength = reader.ReadUInt16("@length");
                    uint fcnt = info.ParamLength / 4u;
                    uint arrsiz = info.ParamLength / 16u;
                    switch (fcnt)
                    {
                        case 0:
                            break;
                        case 1:
                            Vector = new(reader.ReadSingle("@x"), 0, 0, 0);
                            break;
                        case 2:
                            Vector = new(reader.ReadSingle("@x"), reader.ReadSingle("@y"), 0, 0);
                            break;
                        case 3:
                            Vector = new(reader.ReadSingle("@x"), reader.ReadSingle("@y"), reader.ReadSingle("@z"), 0);
                            break;
                        case 4:
                            Vector = new(reader.ReadSingle("@x"), reader.ReadSingle("@y"), reader.ReadSingle("@z"), reader.ReadSingle("@w"));
                            break;
                        default:
                            Array = reader.ReadVector4Array("Array");
                            break;
                    }
                    break;
            }
            Info = info;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteEnum("@type", Info.Type);
            writer.WriteString("@name", Info.Name.ToString());
            switch (Info.Type)
            {
                case Rsc8ShaderParamType.Texture:
                    writer.WriteByte("@index", Info.TextureIndex);
                    if (Texture != null)
                    {
                        writer.WriteString("@texture", Texture.Name);
                        if (Texture.Flags != 0x10000000u) writer.WriteUInt32("@flags", Texture.Flags);
                    }
                    //TODO: more texture attributes?
                    break;
                case Rsc8ShaderParamType.Unknown:
                    writer.WriteByte("@index", Info.SamplerIndex);
                    //writer.WriteUInt64("@unk", UnkVal);
                    break;
                case Rsc8ShaderParamType.Sampler:
                    writer.WriteByte("@index", Info.SamplerIndex);
                    writer.WriteByte("@sampler", Sampler);
                    break;
                case Rsc8ShaderParamType.CBuffer:
                    writer.WriteByte("@buffer", Info.CBufferIndex);
                    writer.WriteUInt16("@offset", Info.ParamOffset);
                    writer.WriteUInt16("@length", Info.ParamLength);
                    uint fcnt = Info.ParamLength / 4u;
                    uint arrsiz = Info.ParamLength / 16u;
                    switch (fcnt)
                    {
                        case 0:
                            break;
                        case 1:
                            writer.WriteSingle("@x", Vector.X);
                            break;
                        case 2:
                            writer.WriteSingle("@x", Vector.X);
                            writer.WriteSingle("@y", Vector.Y);
                            break;
                        case 3:
                            writer.WriteSingle("@x", Vector.X);
                            writer.WriteSingle("@y", Vector.Y);
                            writer.WriteSingle("@z", Vector.Z);
                            break;
                        case 4:
                            writer.WriteSingle("@x", Vector.X);
                            writer.WriteSingle("@y", Vector.Y);
                            writer.WriteSingle("@z", Vector.Z);
                            writer.WriteSingle("@w", Vector.W);
                            break;
                        default:
                            writer.WriteVector4Array("Array", Array);
                            break;
                    }
                    break;
            }
        }

        public override string ToString()
        {
            var n = Info.Type.ToString() + " " + Info.Name.ToString();
            switch (Info.Type)
            {
                default: return n;
                case Rsc8ShaderParamType.CBuffer:
                    uint fcnt = Info.ParamLength / 4u;
                    uint arrsiz = Info.ParamLength / 16u;
                    switch (fcnt)
                    {
                        case 1: return $"{n} : {Vector.X}";
                        case 2: return $"{n} : {Vector.X}, {Vector.Y}";
                        case 3: return $"{n} : {Vector.X}, {Vector.Y}, {Vector.Z}";
                        case 4: return $"{n} : {Vector.X}, {Vector.Y}, {Vector.Z}, {Vector.W}";
                        default: return $"{n} : {arrsiz} items";
                    }
                case Rsc8ShaderParamType.Texture: 
                    return n + " : " + (Texture?.ToString() ?? "(none)");
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc8ShaderParamData : Rsc8BlockBase
    {
        public override ulong BlockLength => 8 + NumParams * 8;
        public byte NumBuffers { get; set; }
        public byte NumTextures { get; set; }
        public byte NumUnknowns { get; set; }
        public byte NumSamplers { get; set; }
        public uint NumParams { get; set; }
        public Rsc8ShaderParamInfo[] Params { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            NumBuffers = reader.ReadByte();
            NumTextures = reader.ReadByte();
            NumUnknowns = reader.ReadByte();
            NumSamplers = reader.ReadByte();
            NumParams = reader.ReadUInt32();
            Params = reader.ReadStructArray<Rsc8ShaderParamInfo>(NumParams);
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteByte(NumBuffers);
            writer.WriteByte(NumTextures);
            writer.WriteByte(NumUnknowns);
            writer.WriteByte(NumSamplers);
            writer.WriteUInt32(NumParams);
            writer.WriteStructArray<Rsc8ShaderParamInfo>(Params);
        }
    }
    [TC(typeof(EXP))] public struct Rsc8ShaderParamInfo
    {
        public JenkHash Name { get; set; }
        public uint Data { get; set; }

        public Rsc8ShaderParamType Type { get => (Rsc8ShaderParamType)(Data & 0x3); set { Data = (Data & 0xFFFFFFF8) + (((uint)value) & 0x3); } }
        public byte TextureIndex { get => (byte)((Data >> 2) & 0xFF); set { Data = (Data & 0xFFFFFC03) + (((uint)value & 0xFF) << 2); } }
        public byte SamplerIndex { get => (byte)((Data >> 2) & 0xFF); set { Data = (Data & 0xFFFFFC03) + (((uint)value & 0xFF) << 2); } }
        public byte CBufferIndex { get => (byte)((Data >> 2) & 0x3F); set { Data = (Data & 0xFFFFFF03) + (((uint)value & 0x3F) << 2); } }
        public ushort ParamOffset { get => (ushort)((Data >> 8) & 0xFFF); set { Data = (Data & 0xFFF000FF) + (((uint)value & 0xFFF) << 8); } }
        public ushort ParamLength { get => (ushort)((Data >> 20) & 0xFFF); set { Data = (Data & 0x000FFFFF) + (((uint)value & 0xFFF) << 20); } }

        public override string ToString()
        {
            return Name.ToString() + ": " + Type.ToString() + ", " + TextureIndex.ToString() + ", " + ParamOffset.ToString() + ", " + ParamLength.ToString();
        }
    }
    public enum Rsc8ShaderParamType : byte
    {
        Texture = 0,
        Unknown = 1,
        Sampler = 2,
        CBuffer = 3,
    }
    public static class Rsc8ShadersXml
    {

        public static Dictionary<JenkHash, ShaderDataCollection> Data = new();

        public static void CollectDrawable(Rsc8DrawableBase d)
        {
            if (d?.AllModels == null) return;
            foreach (var model in d.AllModels)
            {
                if (model is not Rsc8DrawableModel rscmodel) continue;
                var geoms = rscmodel?.Geometries.Items;
                if (geoms == null) continue;
                foreach (var geom in geoms)
                {
                    var s = geom?.ShaderRef;
                    if (s == null) continue;
                    ShaderDataCollection dc = null;
                    if (!Data.TryGetValue(s.NameHash, out dc))
                    {
                        dc = new ShaderDataCollection();
                        dc.Name = s.NameHash.ToString();
                        Data.Add(s.NameHash, dc);
                    }
                    dc.AddShaderUse(s, geom);
                }
            }
        }

        public static string GetXml()
        {
            var list = Data.Values.ToList();
            list.Sort((a, b) => a.Name.CompareTo(b.Name));
            return XmlMetaNodeWriter.GetXml("RDR2Shaders", list.ToArray());
        }

        public class ShaderDataCollection : MetaNode
        {
            public string Name { get; set; }
            public Dictionary<byte, int> DrawBuckets { get; set; } = new();
            public Dictionary<VertexLayout, int> VertexLayouts { get; set; } = new();
            public Dictionary<uint[], int> BufferSizes { get; set; } = new();
            public Dictionary<JenkHash, ShaderParamDataCollection> Params { get; set; } = new();
            public int GeomCount { get; set; } = 0;

            public void AddShaderUse(Rsc8Shader s, Rsc8DrawableGeometry g)
            {
                GeomCount++;

                AddItem(s.DrawBucket, DrawBuckets);

                var vl = g.VertexLayout;
                if (vl != null)
                {
                    AddItem(vl, VertexLayouts);
                }

                var pobj = s.Parameters.Item;
                var parr = pobj?.Params;
                if (parr == null) return;

                var bsizes = pobj.BufferSizes;
                if (bsizes != null)
                {
                    uint[] foundkey = null;
                    foreach (var kvp in BufferSizes)
                    {
                        var exarr = kvp.Key;
                        if (exarr.Length != bsizes.Length) continue;
                        bool match = true;
                        for (int j = 0; j < exarr.Length; j++)
                        {
                            if (exarr[j] != bsizes[j])
                            {
                                match = false;
                                break;
                            }
                        }
                        if (match)
                        {
                            foundkey = exarr;
                            break;
                        }
                    }
                    if (foundkey != null)
                    {
                        BufferSizes[foundkey]++;
                    }
                    else
                    {
                        BufferSizes.Add(bsizes, 1);
                    }
                }

                for (int i = 0; i < parr.Length; i++)
                {
                    var p = parr[i];
                    var h = p.Info.Name;
                    var pd = GetItem(h, Params);
                    pd.Name = h;
                    pd.Type = p.Info.Type;
                    pd.Collect(p);
                }

            }

            public void Write(MetaNodeWriter writer)
            {
                writer.WriteString("Name", Name);
                writer.WriteByteArray("DrawBucket", GetSortedList(DrawBuckets).ToArray());
                var bsizes = GetSortedList(BufferSizes);
                var bstr = (bsizes.Count > 0) ? string.Join(" ", bsizes[0]) : "";
                writer.WriteString("BufferSizes", bstr);
                writer.WriteNodeArray("Params", Params.Values.ToArray());
            }
            public void Read(MetaNodeReader reader)
            { }
        }
        public class ShaderParamDataCollection : MetaNode
        {
            public JenkHash Name { get; set; }
            public Rsc8ShaderParamType Type { get; set; }
            public Dictionary<byte, int> TexIndex { get; set; } = new();
            public Dictionary<byte, int> UnkIndex { get; set; } = new();
            public Dictionary<byte, int> SmpIndex { get; set; } = new();
            public Dictionary<byte, int> SmpVals { get; set; } = new();
            public Dictionary<byte, int> BufIndex { get; set; } = new();
            public Dictionary<ushort, int> ValLengths { get; set; } = new();
            public Dictionary<ushort, int> ValOffsets { get; set; } = new();
            public Dictionary<Vector4, int> ValParams { get; set; } = new();
            public Dictionary<Vector4[], int> ArrParams { get; set; } = new();

            public void Collect(Rsc8ShaderParam p)
            {
                var type = p.Info.Type;
                if (type == Rsc8ShaderParamType.Texture)
                {
                    AddItem(p.Info.TextureIndex, TexIndex);
                }
                else if (type == Rsc8ShaderParamType.Unknown)
                {
                    AddItem(p.Info.SamplerIndex, UnkIndex);
                }
                else if (type == Rsc8ShaderParamType.Sampler)
                {
                    AddItem(p.Info.SamplerIndex, SmpIndex);
                    AddItem(p.Sampler, SmpVals);
                }
                else if (type == Rsc8ShaderParamType.CBuffer)
                {
                    AddItem(p.Info.CBufferIndex, BufIndex);
                    AddItem(p.Info.ParamLength, ValLengths);
                    AddItem(p.Info.ParamOffset, ValOffsets);

                    var arr = p.Array;
                    if (arr != null)
                    {
                        Vector4[] foundkey = null;
                        foreach (var kvp in ArrParams)
                        {
                            var exarr = kvp.Key;
                            if (exarr.Length != arr.Length) continue;
                            bool match = true;
                            for (int j = 0; j < exarr.Length; j++)
                            {
                                if (exarr[j] != arr[j])
                                {
                                    match = false;
                                    break;
                                }
                            }
                            if (match)
                            {
                                foundkey = exarr;
                                break;
                            }
                        }
                        if (foundkey != null)
                        {
                            ArrParams[foundkey]++;
                        }
                        else
                        {
                            ArrParams.Add(arr, 1);
                        }
                    }
                    else
                    {
                        AddItem(p.Vector, ValParams);
                    }
                }
            }

            public void Write(MetaNodeWriter writer)
            {
                writer.WriteEnum("@type", Type);
                writer.WriteString("@name", Name.ToString());
                if (Type == Rsc8ShaderParamType.Texture)
                {
                    if (TexIndex.Count > 0) writer.WriteString("@index", GetSortedList(TexIndex)[0].ToString());
                    if (TexIndex.Count > 1)
                    { }
                }
                else if (Type == Rsc8ShaderParamType.Unknown)
                {
                    if (UnkIndex.Count > 0) writer.WriteString("@index", GetSortedList(UnkIndex)[0].ToString());
                    if (UnkIndex.Count > 1)
                    { }
                }
                else if (Type == Rsc8ShaderParamType.Sampler)
                {
                    if (SmpIndex.Count > 0) writer.WriteString("@index", GetSortedList(SmpIndex)[0].ToString());
                    if (SmpVals.Count > 0) writer.WriteString("@sampler", GetSortedList(SmpVals)[0].ToString());
                    if (SmpIndex.Count > 1)
                    { }
                }
                else if (Type == Rsc8ShaderParamType.CBuffer)
                {
                    if (BufIndex.Count > 0) writer.WriteString("@buffer", GetSortedList(BufIndex)[0].ToString());
                    if (ValLengths.Count > 0) writer.WriteString("@length", GetSortedList(ValLengths)[0].ToString());
                    if (ValOffsets.Count > 0) writer.WriteString("@offset", GetSortedList(ValOffsets)[0].ToString());
                    if (ValParams.Count > 0)
                    {
                        var list = GetSortedList(ValParams);
                        var vla = (ValLengths.Count > 0) ? GetSortedList(ValLengths) : null;
                        var vl = (vla != null) ? vla[0] : 4;
                        switch (vl)
                        {
                            case 4:
                                writer.WriteString("@value", FloatUtil.ToString(list[0].X));
                                break;
                            case 8:
                                writer.WriteString("@value", FloatUtil.GetVector2String(list[0].XY()));
                                break;
                            case 12:
                                writer.WriteString("@value", FloatUtil.GetVector3String(list[0].XYZ()));
                                break;
                            case 16:
                            default:
                                writer.WriteString("@value", FloatUtil.GetVector4String(list[0]));
                                break;
                        }
                    }
                    if (ArrParams.Count > 0)
                    {
                        var list = GetSortedList(ArrParams);
                        var arr0 = list[0];
                        var list2 = new List<string>();
                        foreach (var val in arr0) list2.Add(FloatUtil.GetVector4String(val));
                        writer.WriteString("@value", string.Join(", ", list2));
                    }
                    if (BufIndex.Count > 1)
                    { }
                    if (ValLengths.Count > 1)
                    { }
                    if (ValOffsets.Count > 1)
                    { }
                }

            }
            public void Read(MetaNodeReader reader)
            { }
        }

        private static void AddItem<T>(T t, Dictionary<T, int> d)
        {
            if (d.ContainsKey(t))
            {
                d[t]++;
            }
            else
            {
                d[t] = 1;
            }
        }
        private static U GetItem<T, U>(T t, Dictionary<T, U> d) where U : new()
        {
            U r = default(U);
            if (!d.TryGetValue(t, out r))
            {
                r = new U();
                d[t] = r;
            }
            return r;
        }
        private static List<T> GetSortedList<T>(Dictionary<T, int> d)
        {
            var kvps = d.ToList();
            kvps.Sort((a, b) => { return b.Value.CompareTo(a.Value); });
            return kvps.Select((a) => { return a.Key; }).ToList();
        }
    }


    [TC(typeof(EXP))] public class Rsc8Skeleton : Skeleton, Rsc8Block
    {
        public ulong BlockLength => 104;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public ulong VFT { get; set; }
        public ulong Unknown_8h { get; set; }
        public Rsc8PtrArr<Rsc8SkeletonBoneTag> BoneTags { get; set; }
        public uint BoneTagsCount { get; set; }  // total number of bone tags actually in the BoneTags lookup
        public uint Unknown_24h { get; set; }
        public Rsc8RawLst<Rsc8SkeletonBone> BoneData { get; set; } // m_boneData, should be 0x28
        public Rsc8RawArr<Matrix4x4> BindPoseInv { get; set; }
        public Rsc8RawArr<Matrix4x4> BindPose { get; set; }
        public Rsc8Ptr<Rsc8SkeletonMappingBlock> MappingBlock { get; set; }
        public ulong Unknown_48h { get; set; }      // m_properties ?
        public JenkHash Unknown_50h { get; set; }
        public JenkHash Unknown_54h { get; set; }
        public JenkHash Unknown_58h { get; set; }
        public ushort Unknown_5Ch { get; set; } = 1;
        public ushort BonesCount { get; set; }      // m_bonesCount
        public ushort Unknown_60h { get; set; } //0x100, 0x101, 0
        public ushort ParentBoneTag { get; set; } // connect this whole skeleton to a bone from another skeleton
        public uint Unknown_64h { get; set; }

        public Dictionary<ushort, Rsc8SkeletonBone> BonesMap { get; set; }//for convienience finding bones by tag


        private void TestSkeletonUnknowns()
        {
            if (Unknown_8h != 0)
            { }
            switch (Unknown_24h)//maybe 2x ushorts? second one like Unknown_60h
            {
                case 0x01000000:
                case 0:
                    break;
                default:
                    break;
            }
            if (Unknown_48h != 0)
            { }
            if (Unknown_50h == 0)
            { }
            if (Unknown_54h == 0)
            { }
            if (Unknown_58h == 0)
            { }
            if (Unknown_5Ch != 1)
            { }
            switch (Unknown_60h)
            {
                case 0:
                case 0x100:
                case 0x101:
                    break;
                default:
                    break;
            }
            switch (ParentBoneTag)//these are all the values found
            {
                case 0:
                case 0x37cc:
                case 0xdb88:
                case 0x384e:
                case 0x1ae4:
                case 0xffc6:
                case 0x590e:
                case 0x872e:
                case 0x37cd:
                case 0x5226:
                case 0x384a:
                case 0x384b:
                case 0x384c:
                case 0x384d:
                case 0x37cb:
                case 0x37ce:
                case 0xbe1a:
                case 0xc76b:
                case 0x4a74:
                case 0x9739:
                case 0x3850:
                case 0x836e:
                case 0x9382:
                case 0x9737:
                case 0x973c:
                case 0x9738:
                case 0x9736:
                case 0x973a:
                case 0x973b:
                case 0x384f:
                case 0x7f76:
                case 0x7914:
                case 0xcf52:
                case 0x7612:
                case 0x3374:
                case 0xd3ab:
                case 0xd1ab:
                case 0xa930:
                case 0xd750:
                case 0x7f99:
                    break;
                default:
                    break;
            }
            if (Unknown_64h != 0)
            { }
            if (BoneTags.Capacity != 0)
            { }
        }

        public void Read(Rsc8DataReader reader)
        {
            VFT = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            BoneTags = reader.ReadPtrArr<Rsc8SkeletonBoneTag>();
            BoneTagsCount = reader.ReadUInt32();      // num bones again?
            Unknown_24h = reader.ReadUInt32();
            BoneData = reader.ReadRawLstPtr<Rsc8SkeletonBone>();     // m_boneData, should be 0x28
            BindPoseInv = reader.ReadRawArrPtr<Matrix4x4>();
            BindPose = reader.ReadRawArrPtr<Matrix4x4>();
            MappingBlock = reader.ReadPtrPtr<Rsc8SkeletonMappingBlock>();
            Unknown_48h = reader.ReadUInt64();      // m_properties ?
            Unknown_50h = reader.ReadUInt32();
            Unknown_54h = reader.ReadUInt32();
            Unknown_58h = reader.ReadUInt32();
            Unknown_5Ch = reader.ReadUInt16();
            BonesCount = reader.ReadUInt16();       // m_bonesCount
            Unknown_60h = reader.ReadUInt16();
            ParentBoneTag = reader.ReadUInt16();
            Unknown_64h = reader.ReadUInt32();

            BoneData = reader.ReadRawLstItems(BoneData, BonesCount);
            BindPoseInv = reader.ReadRawArrItems(BindPoseInv, BonesCount);
            BindPose = reader.ReadRawArrItems(BindPose, BonesCount);

            MappingBlock = reader.ReadPtrItem(MappingBlock, rdr => new Rsc8SkeletonMappingBlock() { BonesCount = BonesCount });

            Bones = BoneData.Items;

            AssignBoneParents();

            BuildBonesMap();

            UpdateBoneTransforms();


#if DEBUG
            TestSkeletonUnknowns();
            //BuildBoneTags();
            //BuildBindMatrices();
#endif
        }
        public void Write(Rsc8DataWriter writer)
        {
            var bd = new Rsc8SkeletonBoneData(BoneData.Items);
            writer.WriteBlock(bd);

            writer.WriteUInt64(VFT);
            writer.WriteUInt64(Unknown_8h);
            writer.WritePtrArr(BoneTags);
            writer.WriteUInt32(BoneTagsCount);
            writer.WriteUInt32(Unknown_24h);
            writer.WritePtrEmbed(bd, bd, 0x10);
            writer.WriteRawArrPtr(BindPoseInv);
            writer.WriteRawArrPtr(BindPose);
            writer.WritePtr(MappingBlock);
            writer.WriteUInt64(Unknown_48h);
            writer.WriteUInt32(Unknown_50h);
            writer.WriteUInt32(Unknown_54h);
            writer.WriteUInt32(Unknown_58h);
            writer.WriteUInt16(Unknown_5Ch);
            writer.WriteUInt16(BonesCount);
            writer.WriteUInt16(Unknown_60h);
            writer.WriteUInt16(ParentBoneTag);
            writer.WriteUInt32(Unknown_64h);
        }

        public override void Read(MetaNodeReader reader)
        {
            Unknown_24h = reader.ReadUInt32("Unknown_24");
            Unknown_50h = new JenkHash(reader.ReadString("Unknown_50"));
            Unknown_54h = new JenkHash(reader.ReadString("Unknown_54"));
            Unknown_58h = new JenkHash(reader.ReadString("Unknown_58"));
            Unknown_60h = reader.ReadUInt16("Unknown_60");
            ParentBoneTag = reader.ReadUInt16("ParentBoneTag");
            BoneData = new(reader.ReadNodeArray<Rsc8SkeletonBone>("Bones"));
            Bones = BoneData.Items;
            BonesCount = (ushort)(BoneData.Items?.Length ?? 0);
            BuildIndices();
            AssignBoneParents();
            BuildBoneTags();
            BuildBindMatrices();
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteUInt32("Unknown_24", Unknown_24h);
            writer.WriteString("Unknown_50", Unknown_50h.ToString());
            writer.WriteString("Unknown_54", Unknown_54h.ToString());
            writer.WriteString("Unknown_58", Unknown_58h.ToString());
            writer.WriteUInt16("Unknown_60", Unknown_60h);
            writer.WriteUInt16("ParentBoneTag", ParentBoneTag);
            writer.WriteNodeArray<Rsc8SkeletonBone>("Bones", BoneData.Items);
        }


        public void AssignBoneParents()
        {
            var bones = BoneData.Items;
            var pinds = MappingBlock.Item?.Indices;
            if ((bones != null) && (pinds != null))
            {
                var maxcnt = Math.Min(bones.Length, pinds.Length);
                for (int i = 0; i < maxcnt; i++)
                {
                    var bone = bones[i];
                    var pind = pinds[i];
                    //if (pind != bone.ParentIndex)
                    //{ }//no hits
                    if ((pind >= 0) && (pind < bones.Length))
                    {
                        bone.Parent = bones[pind];
                    }
                }
            }
        }

        public void ResetBoneBindPoses()
        {
            var bones = BoneData.Items;
            if (bones == null) return;
            var xf = BindPose.Items;
            var xfi = BindPoseInv.Items;
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;
                bone.BindTransformInv = (i < (xfi?.Length ?? 0)) ? xfi[i] : Matrix4x4Ext.Invert(bone.AnimTransform);
                bone.BindTransformInv.M44 = 1.0f;
                bone.TransformUnk = (i < (xf?.Length ?? 0)) ? xf[i].Column4() : Vector4.Zero;
            }
        }

        public void BuildBonesMap()
        {
            BonesMap = new Dictionary<ushort, Rsc8SkeletonBone>();
            var bones = BoneData.Items;
            if (bones == null) return;
            var xf = BindPose.Items;
            var xfi = BindPoseInv.Items;
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (bone == null) continue;
                BonesMap[bone.Tag] = bone;
                bone.UpdateAnimTransform();
                bone.AbsTransform = bone.AnimTransform;
                bone.BindTransformInv = (i < (xfi?.Length ?? 0)) ? xfi[i] : Matrix4x4Ext.Invert(bone.AnimTransform);
                bone.BindTransformInv.M44 = 1.0f;
                bone.UpdateSkinTransform();
                bone.TransformUnk = (i < (xf?.Length ?? 0)) ? xf[i].Column4() : Vector4.Zero;
            }
        }

        public void BuildIndices()
        {
            var parents = new List<short>();
            var bones = BoneData.Items;
            if (bones != null)
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    var bone = bones[i];
                    var pind = bone.ParentIndex;
                    parents.Add(pind);
                }
            }

            var mb = MappingBlock.Item;
            if (mb == null)
            {
                mb = new Rsc8SkeletonMappingBlock();
                MappingBlock = new(mb);
            }

            mb.Indices = (parents.Count > 0) ? parents.ToArray() : null;
            mb.BonesCount = (uint)parents.Count;

        }

        public void BuildBoneTags()
        {
            var tags = new List<Rsc8SkeletonBoneTag>();
            var bones = BoneData.Items;
            if (bones != null)
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    var bone = bones[i];
                    var tag = new Rsc8SkeletonBoneTag();
                    tag.BoneTag = bone.Tag;
                    tag.BoneIndex = (uint)i;
                    tags.Add(tag);
                }
            }

            var newtags = Rsc8DataMap.Build(tags, false, true, BoneTags.Items);
            if (newtags == null)
            {
                //if (BoneTags.Count != 0)
                //{ }//no hit
                //if (BoneTagsCount != 0)
                //{ }//no hit
                BoneTags = new();
                BoneTagsCount = 0;
                return;
            }
            //if (BoneTagsCount != tags.Count)
            //{ }//no hit

            BoneTags = new(newtags.ToArray()) { Capacity = 0 };
            BoneTagsCount = (uint)tags.Count;

        }

        public void BuildBindMatrices()
        {
            var mats = new List<Matrix4x4>();
            var matsinv = new List<Matrix4x4>();
            var bones = BoneData.Items;
            if (bones != null)
            {
                foreach (var bone in bones)
                {
                    var pos = bone.Position;
                    var ori = bone.Rotation;
                    var sca = bone.Scale;
                    var m = Matrix4x4Ext.Transformation(sca, ori, pos);
                    m.Column4(bone.TransformUnk);// new Vector4(0, 4, -3, 0);//???

                    var pbone = bone.Parent;
                    while (pbone != null)
                    {
                        pos = pbone.Rotation.Multiply(pos /** pbone.Scale*/) + pbone.Position;
                        ori = pbone.Rotation * ori;
                        pbone = pbone.Parent;
                    }
                    var m2 = Matrix4x4Ext.Transformation(sca, ori, pos);//(global transform)
                    var mi = Matrix4x4Ext.Invert(m2);
                    mi.Column4(Vector4.Zero);

                    mats.Add(m);
                    matsinv.Add(mi);
                }
            }

            //var bp = BindPose.Items;
            //if (bp != null) //just testing!
            //{
            //    if (bp.Length != mats.Count)
            //    { }//no hit
            //    else
            //    {
            //        for (int i = 0; i < bp.Length; i++)
            //        {
            //            var b = bp[i];
            //            var m = mats[i];
            //            var d1 = m.Column1() - b.Column1();
            //            var d2 = m.Column2() - b.Column2();
            //            var d3 = m.Column3() - b.Column3();
            //            var d4 = m.Column4() - b.Column4();
            //            if (d1.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d2.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d3.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d4 != Vector4.Zero)
            //            { }//no hit
            //        }
            //    }
            //}
            //else
            //{ }//no hit
            //var bpi = BindPoseInv.Items;
            //if (bpi != null)
            //{
            //    if (bpi.Length != matsinv.Count)
            //    { }//no hit
            //    else
            //    {
            //        for (int i = 0; i < bpi.Length; i++)
            //        {
            //            var bi = bpi[i];
            //            var mi = matsinv[i];
            //            var d1 = mi.Column1() - bi.Column1();
            //            var d2 = mi.Column2() - bi.Column2();
            //            var d3 = mi.Column3() - bi.Column3();
            //            var d4 = mi.Column4() - bi.Column4();
            //            if (d1.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d2.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d3.LengthSquared() > 1e-8f)
            //            { }//no hit
            //            if (d4.LengthSquared() > 1e-8f)
            //            { }//no hit
            //        }
            //    }
            //}
            //else
            //{ }//no hit

            BindPose = new((mats.Count > 0) ? mats.ToArray() : null);
            BindPoseInv = new((matsinv.Count > 0) ? matsinv.ToArray() : null);
        }


    }
    [TC(typeof(EXP))] public class Rsc8SkeletonBoneData : Rsc8BlockBase
    {
        //bones are arranged in a contiguous block with a 16-byte header which includes the bone count.
        //the reader just reads the bones array directly, since BoneData pointer skips the 16b header.
        //the writer needs to include the 16b header, so this class is used to write the bones block.
        public override ulong BlockLength => 16 + BonesCount * 80;
        public uint BonesCount { get; set; }
        public Rsc8SkeletonBone[] Bones { get; set; }

        public Rsc8SkeletonBoneData() { }
        public Rsc8SkeletonBoneData(Rsc8SkeletonBone[] bones)
        {
            Bones = bones;
            BonesCount = (uint)(bones?.Length ?? 0);
        }
        public override void Read(Rsc8DataReader reader)
        {
            //only use this for writing BoneData
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(BonesCount);
            writer.WriteUInt64(0);
            if (Bones != null)
            {
                foreach (var bone in Bones)
                {
                    bone.Write(writer);
                }
            }
        }
    }
    [TC(typeof(EXP))] public class Rsc8SkeletonBoneTag : Rsc8BlockBase, Rsc8DataMapEntry<Rsc8SkeletonBoneTag>
    {
        public override ulong BlockLength => 16;
        public uint MapKey { get => BoneTag; set => BoneTag = value; }
        public Rsc8SkeletonBoneTag MapNext { get => Next.Item; set => Next = new(value); }
        public uint BoneTag { get; set; }
        public uint BoneIndex { get; set; }
        public Rsc8Ptr<Rsc8SkeletonBoneTag> Next { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            BoneTag = reader.ReadUInt32();
            BoneIndex = reader.ReadUInt32();
            Next = reader.ReadPtr<Rsc8SkeletonBoneTag>();
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt32(BoneTag);
            writer.WriteUInt32(BoneIndex);
            writer.WritePtr(Next);
            //writer.WritePtrEmbed(Next.Item, Next.Item, 0);//embed ptr here?
        }
        public override string ToString()
        {
            return $"{BoneTag} : {BoneIndex}";
        }
    }
    [TC(typeof(EXP))] public class Rsc8SkeletonBone : Bone, Rsc8Block
    {
        public ulong BlockLength => 80;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        //public Quaternion Rotation { get; set; } //inherited from Bone
        //public Vector3 Position { get; set; } //inherited from Bone
        public uint Unknown_1Ch { get; set; }
        //public Vector3 Scale { get; set; } //inherited from Bone
        public float Unknown_2Ch { get; set; } = 1;
        public Rsc8Str NameRef { get; set; }
        public ulong PropertiesPtr { get; set; }
        public Rsc8SkeletonBoneFlags Flags { get; set; }
        public ushort Unknown_42h { get; set; } = 3;//usually 3, but can be 0 or 1 in fragments
        public short NextSiblingIndex { get; set; }//not sure about this
        public short ParentIndex { get; set; }
        public short Index0 { get; set; }
        public ushort Tag { get; set; }
        public short Index1 { get; set; }
        public short LastSiblingIndex { get; set; }//max child index? often same as NextSiblingIndex
        public Vector4 TransformUnk { get; set; } //unknown value (column 4) from skeleton's transform array, used for IO purposes

        public void Read(Rsc8DataReader reader)
        {
            Rotation = reader.ReadVector4().ToQuaternion();
            Position = reader.ReadVector3();
            Unknown_1Ch = reader.ReadUInt32();
            Scale = reader.ReadVector3();
            Unknown_2Ch = reader.ReadSingle();
            NameRef = reader.ReadStr();
            PropertiesPtr = reader.ReadUInt64();
            Flags = (Rsc8SkeletonBoneFlags)reader.ReadUInt16();
            Unknown_42h = reader.ReadUInt16();
            NextSiblingIndex = reader.ReadInt16();
            ParentIndex = reader.ReadInt16();
            Index0 = reader.ReadInt16();
            Tag = reader.ReadUInt16();
            Index1 = reader.ReadInt16();
            LastSiblingIndex = reader.ReadInt16();

            Name = NameRef.Value;
            Index = Index1;
            AnimRotation = Rotation;
            AnimTranslation = Position;
            AnimScale = Scale;

            //if (PropertiesPtr != 0)
            //{ }//no hit
            //if (Unknown_1Ch != 0)
            //{ }//no hit
            //if (Unknown_2Ch != 1)
            //{ }//no hit
            //switch (Unknown_42h)
            //{
            //    case 3:
            //    case 1://yft?
            //    case 0://yft?
            //        break;
            //    default:
            //        break;
            //}
            //if (Index0 != Index1)
            //{ }//no hit
            //if (LastSiblingIndex < NextSiblingIndex)
            //{ }//no hit
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WriteVector4(Rotation.ToVector4());
            writer.WriteVector3(Position);
            writer.WriteUInt32(Unknown_1Ch);
            writer.WriteVector3(Scale);
            writer.WriteSingle(Unknown_2Ch);
            writer.WriteStr(NameRef);
            writer.WriteUInt64(PropertiesPtr);
            writer.WriteUInt16((ushort)Flags);
            writer.WriteUInt16(Unknown_42h);
            writer.WriteInt16(NextSiblingIndex);
            writer.WriteInt16(ParentIndex);
            writer.WriteInt16(Index0);
            writer.WriteUInt16(Tag);
            writer.WriteInt16(Index1);
            writer.WriteInt16(LastSiblingIndex);
        }

        public override void Read(MetaNodeReader reader)
        {
            NameRef = new(reader.ReadString("Name"));
            Tag = reader.ReadUInt16("Tag");
            Flags = reader.ReadEnum<Rsc8SkeletonBoneFlags>("Flags");
            Index1 = reader.ReadInt16("Index");
            ParentIndex = reader.ReadInt16("ParentIndex");
            NextSiblingIndex = reader.ReadInt16("NextSiblingIndex");
            LastSiblingIndex = reader.ReadInt16("LastSiblingIndex");
            Unknown_42h = reader.ReadUInt16("Unknown_42", 3);
            Rotation = reader.ReadVector4("Rotation").ToQuaternion();
            Position = reader.ReadVector3("Position");
            Scale = reader.ReadVector3("Scale");
            TransformUnk = reader.ReadVector4("TransformUnk", new Vector4(0, 4, -3, 0));

            Name = NameRef.Value;
            Index = Index1;
            Index0 = Index1;
            AnimRotation = Rotation;
            AnimTranslation = Position;
            AnimScale = Scale;
        }
        public override void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", NameRef.Value);
            writer.WriteUInt16("Tag", Tag);
            writer.WriteEnum("Flags", Flags);
            writer.WriteInt16("Index", Index1);
            writer.WriteInt16("ParentIndex", ParentIndex);
            writer.WriteInt16("NextSiblingIndex", NextSiblingIndex);
            writer.WriteInt16("LastSiblingIndex", LastSiblingIndex);
            if (Unknown_42h != 3) writer.WriteUInt16("Unknown_42", Unknown_42h);
            writer.WriteVector4("Rotation", Rotation.ToVector4());
            writer.WriteVector3("Position", Position);
            writer.WriteVector3("Scale", Scale);
            if (TransformUnk != new Vector4(0, 4, -3, 0)) writer.WriteVector4("TransformUnk", TransformUnk);
        }
    }
    [Flags] public enum Rsc8SkeletonBoneFlags : ushort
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
    public enum Rsc8SkeletonPedBoneId : ushort
    {
        // List of BoneTags which are hardcoded/not calculated using ElfHash and CalculateBoneHash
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

    [TC(typeof(EXP))] public class Rsc8SkeletonMappingBlock : Rsc8BlockBase
    {
        //there's some wacky data lurking in skeletons...
        public override ulong BlockLength => (ulong)(BonesCount * 2 + ((DebugBlockCount == 0) ? 2 : (DebugBlockLength + DebugBlockCount * 2)));
        
        public uint BonesCount { get; set; }

        public short[] Indices { get; set; }
        public ushort DebugBlockCount { get; set; }
        public ushort DebugBlockLength { get; set; }
        public Rsc8SkeletonDebugBlock[] DebugBlocks { get; set; }
        public short[] DebugIndices { get; set; }


        public override void Read(Rsc8DataReader reader)
        {
            if (BonesCount == 0) return;

            Indices = reader.ReadArray<short>(BonesCount);

            DebugBlockCount = reader.ReadUInt16();
            if (DebugBlockCount != 0)
            {
                DebugBlockLength = reader.ReadUInt16();

                var finishPos = reader.Position + DebugBlockLength - 4; // -4 bytes of header
                var list = new List<Rsc8SkeletonDebugBlock>();//this isn't ideal
                while (reader.Position < finishPos)
                {
                    var db = new Rsc8SkeletonDebugBlock();
                    db.Read(reader);
                    list.Add(db);
                }
                DebugBlocks = list.ToArray();

                DebugIndices = reader.ReadArray<short>(DebugBlockCount);
            }

        }

        public override void Write(Rsc8DataWriter writer)
        {
            if (BonesCount == 0) return;

            writer.WriteStructArray(Indices);

            writer.WriteUInt16(DebugBlockCount);

            if (DebugBlockCount != 0)
            {
                writer.WriteUInt16(DebugBlockLength);

                foreach (var block in DebugBlocks)
                {
                    block.Write(writer);
                }

                writer.WriteArray(DebugIndices);
            }
        }
    }

    [TC(typeof(EXP))] public class Rsc8SkeletonDebugBlock
    {
        //there's some wacky data lurking in skeletons...
        //public override ulong BlockLength => (ulong)(2 + 2 + 2 + String.Length + 1);

        public ushort Unknown_0h { get; set; }
        public ushort Unknown_2h { get; set; }
        public ushort Unknown_4h { get; set; }
        public string String { get; set; }

        public void Read(Rsc8DataReader reader)
        {
            Unknown_0h = reader.ReadUInt16();
            Unknown_2h = reader.ReadUInt16();
            Unknown_4h = reader.ReadUInt16();
            String = reader.ReadStringNullTerminated();
        }
        public void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt16(Unknown_0h);
            writer.WriteUInt16(Unknown_2h);
            writer.WriteUInt16(Unknown_4h);
            writer.WriteStringNullTerminated(String);
        }

        public override string ToString()
        {
            return $"[{String}] {Unknown_0h} {Unknown_2h} {Unknown_4h}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8JointLimits : Rsc8BlockBase, MetaNode
    {
        public override ulong BlockLength => 0x60;//(>0x50, <=0x60)
        public ulong Unknown_00h { get; set; }
        public ulong Unknown_08h { get; set; }
        public ulong Unknown_10h { get; set; } = 1;
        public ulong Unknown_18h { get; set; }
        public Rsc8RawArr<Rsc8JointLimit> RotationLimits { get; set; }
        public Rsc8RawArr<Rsc8JointLimit> TranslationLimits { get; set; }
        public ulong Unknown_30h { get; set; }
        public ulong Unknown_38h { get; set; }
        public ulong Unknown_40h { get; set; }
        public uint Unknown_48h { get; set; }
        public ushort Unknown_4Ch { get; set; }
        public ushort RotationLimitsCount { get; set; }
        public ushort TranslationLimitsCount { get; set; }
        public ushort Unknown_52h { get; set; }
        public ushort Unknown_54h { get; set; }
        public ushort RotationLimitsCount2 { get; set; }
        public ushort TranslationLimitsCount2 { get; set; }
        public ushort Unknown_5Ah { get; set; }
        public uint Unknown_5Ch { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_00h = reader.ReadUInt64();//0
            Unknown_08h = reader.ReadUInt64();//0
            Unknown_10h = reader.ReadUInt64();//1
            Unknown_18h = reader.ReadUInt64();//0
            RotationLimits = reader.ReadRawArrPtr<Rsc8JointLimit>();
            TranslationLimits = reader.ReadRawArrPtr<Rsc8JointLimit>();
            Unknown_30h = reader.ReadUInt64();//0
            Unknown_38h = reader.ReadUInt64();//0
            Unknown_40h = reader.ReadUInt64();//0
            Unknown_48h = reader.ReadUInt32();//0
            Unknown_4Ch = reader.ReadUInt16();//0
            RotationLimitsCount = reader.ReadUInt16();
            TranslationLimitsCount = reader.ReadUInt16();
            Unknown_52h = reader.ReadUInt16();//0
            Unknown_54h = reader.ReadUInt16();//0
            RotationLimitsCount2 = reader.ReadUInt16();
            TranslationLimitsCount2 = reader.ReadUInt16();
            Unknown_5Ah = reader.ReadUInt16();//0
            Unknown_5Ch = reader.ReadUInt32();//0

            RotationLimits = reader.ReadRawArrItems(RotationLimits, RotationLimitsCount);
            TranslationLimits = reader.ReadRawArrItems(TranslationLimits, TranslationLimitsCount);


            //no hits
            if (Unknown_00h != 0)
            { }
            if (Unknown_08h != 0)
            { }
            if (Unknown_10h != 1)
            { }
            if (Unknown_18h != 0)
            { }
            if (Unknown_30h != 0)
            { }
            if (Unknown_38h != 0)
            { }
            if (Unknown_40h != 0)
            { }
            if (Unknown_48h != 0)
            { }
            if (Unknown_4Ch != 0)
            { }
            if ((RotationLimitsCount == 0) && (TranslationLimitsCount == 0))
            { }
            if (Unknown_52h != 0)
            { }
            if (Unknown_54h != 0)
            { }
            if (RotationLimitsCount2 != RotationLimitsCount)
            { }
            if (TranslationLimitsCount2 != TranslationLimitsCount)
            { }
            if (Unknown_5Ah != 0)
            { }
            if (Unknown_5Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_00h);//0
            writer.WriteUInt64(Unknown_08h);//0
            writer.WriteUInt64(Unknown_10h);//1
            writer.WriteUInt64(Unknown_18h);//0
            writer.WriteRawArrPtr(RotationLimits);
            writer.WriteRawArrPtr(TranslationLimits);
            writer.WriteUInt64(Unknown_30h);//0
            writer.WriteUInt64(Unknown_38h);//0
            writer.WriteUInt64(Unknown_40h);//0
            writer.WriteUInt32(Unknown_48h);//0
            writer.WriteUInt16(Unknown_4Ch);//0
            writer.WriteUInt16(RotationLimitsCount);
            writer.WriteUInt16(TranslationLimitsCount);
            writer.WriteUInt16(Unknown_52h);//0
            writer.WriteUInt16(Unknown_54h);//0
            writer.WriteUInt16(RotationLimitsCount2);
            writer.WriteUInt16(TranslationLimitsCount2);
            writer.WriteUInt16(Unknown_5Ah);//0
            writer.WriteUInt32(Unknown_5Ch);//0
        }

        public void Read(MetaNodeReader reader)
        {
            RotationLimits = new(reader.ReadStructArray<Rsc8JointLimit>("RotationLimits"));
            TranslationLimits = new(reader.ReadStructArray<Rsc8JointLimit>("TranslationLimits"));
            RotationLimitsCount = (ushort)(RotationLimits.Items?.Length ?? 0);
            RotationLimitsCount2 = RotationLimitsCount;
            TranslationLimitsCount = (ushort)(TranslationLimits.Items?.Length ?? 0);
            TranslationLimitsCount2 = TranslationLimitsCount;
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteStructArray("RotationLimits", RotationLimits.Items);
            writer.WriteStructArray("TranslationLimits", TranslationLimits.Items);
        }
    }
    [TC(typeof(EXP))] public struct Rsc8JointLimit
    {
        public Vector4 Min;
        public Vector4 Max;
        public ushort BoneTag;
        public ushort Unk0;
        public uint Unk1;
        public uint Unk2;
        public uint Unk3;
        public override string ToString()
        {
            return $"{BoneTag} : {Min} : {Max} : {Unk0},{Unk1},{Unk2},{Unk3}";
        }
    }

    [TC(typeof(EXP))] public class Rsc8SamplerDictionary : Rsc8FileBase, MetaNode
    {
        public override ulong BlockLength => 64;
        public ulong Unknown_10h { get; set; }
        public ulong Unknown_18h { get; set; }
        public Rsc8Arr<JenkHash> Hashes { get; set; }
        public Rsc8PtrArr<Rsc8DrawableSampler> Samplers { get; set; }

        public Rsc8Drawable Owner { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            base.Read(reader);
            Unknown_10h = reader.ReadUInt64();
            Unknown_18h = reader.ReadUInt64();
            Hashes = reader.ReadArr<JenkHash>();
            Samplers = reader.ReadPtrArr<Rsc8DrawableSampler>();

            if ((Hashes.Items != null) && (Samplers.Items != null))
            {
                var imax = Math.Min(Hashes.Items.Length, Samplers.Items.Length);
                for (int i = 0; i < imax; i++)
                {
                    Samplers.Items[i].NameHash = Hashes.Items[i];
                }
            }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            base.Write(writer);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteUInt64(Unknown_18h);
            writer.WriteArr(Hashes);
            writer.WritePtrArr(Samplers);
        }

        public void Read(MetaNodeReader reader)
        {
            Build(reader.ReadNodeArray<Rsc8DrawableSampler>("Samplers"));
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteNodeArray("Samplers", Samplers.Items);
        }

        public void Build(IEnumerable<Rsc8DrawableSampler> samplers)
        {
            var list = new List<Tuple<JenkHash, Rsc8DrawableSampler>>();
            foreach (var s in samplers)
            {
                list.Add(new Tuple<JenkHash, Rsc8DrawableSampler>(s.NameHash, s));
            }
            list.Sort((a, b) => a.Item1.Hash.CompareTo(b.Item1.Hash));

            var cnt = list.Count;
            var smparr = new Rsc8DrawableSampler[cnt];
            var hasharr = new JenkHash[cnt];
            for (int i = 0; i < cnt; i++)
            {
                var item = list[i];
                hasharr[i] = item.Item1;
                smparr[i] = item.Item2;
            }

            Hashes = new(hasharr);
            Samplers = new(smparr);
        }
    }
    [TC(typeof(EXP))] public struct Rsc8SamplerTri // rage__rmcDrawableSampler__Tri
    {
        public Vector4 Point1;
        public Vector4 Point2;
        public Vector4 Point3;
        public Vector4 Square1; // not sure, it's a (Point / 4)
        public Vector4 Square2;
        public Vector4 Square3;
        public Vector4 LengthSquare;
    }
    [TC(typeof(EXP))] public class Rsc8DrawableSampler : Rsc8BlockBase, MetaNode // rage__rmcDrawableSampler
    {
        public override ulong BlockLength => 160;

        public ulong Unknown_0h { get; set; }
        public ulong Unknown_8h { get; set; }
        public ulong Unknown_10h { get; set; } = 1;
        public Rsc8Arr<Rsc8SamplerTri> TrianglesData { get; set; }
        public Rsc8Arr<float> FloatsArray1 { get; set; }
        public Rsc8Arr<float> FloatsArray2 { get; set; }
        public Rsc8Arr<uint> IntsArray { get; set; }
        public Rsc8Ptr<Rsc8DrawableBase> Drawable { get; set; }
        public ulong Unknown_60h { get; set; }
        public ulong RuntimeData { get; set; } // should be empty
        public Vector3 BoundingBoxMin { get; set; }
        public float Unknown_7Ch { get; set; }
        public Vector3 BoundingBoxMax { get; set; }
        public float Unknown_8Ch { get; set; }
        public byte Unknown_90h { get; set; }//0,1
        public byte Unknown_91h { get; set; }//0,1
        public byte Unknown_92h { get; set; }//0,1
        public byte Unknown_93h { get; set; }
        public uint Unknown_94h { get; set; }
        public uint Unknown_98h { get; set; }
        public float Unknown_9Ch { get; set; }

        public JenkHash NameHash { get; set; }

        public override void Read(Rsc8DataReader reader)
        {
            Unknown_0h = reader.ReadUInt64();
            Unknown_8h = reader.ReadUInt64();
            Unknown_10h = reader.ReadUInt64();
            TrianglesData = reader.ReadArr<Rsc8SamplerTri>();
            FloatsArray1 = reader.ReadArr<float>();
            FloatsArray2 = reader.ReadArr<float>();
            IntsArray = reader.ReadArr<uint>();
            Drawable = reader.ReadPtr<Rsc8DrawableBase>();
            Unknown_60h = reader.ReadUInt64();
            RuntimeData = reader.ReadUInt64();
            BoundingBoxMin = reader.ReadVector3();
            Unknown_7Ch = reader.ReadSingle();
            BoundingBoxMax = reader.ReadVector3();
            Unknown_8Ch = reader.ReadSingle();
            Unknown_90h = reader.ReadByte(); // 0 or 1
            Unknown_91h = reader.ReadByte();
            Unknown_92h = reader.ReadByte();
            Unknown_93h = reader.ReadByte();
            Unknown_94h = reader.ReadUInt32();
            Unknown_98h = reader.ReadUInt32();
            Unknown_9Ch = reader.ReadSingle();


            //no hits
            if (Unknown_0h != 0)
            { }
            if (Unknown_8h != 0)
            { }
            if (Unknown_10h != 1)
            { }
            if (Unknown_60h != 0)
            { }
            if (RuntimeData != 0)
            { }
            if ((Unknown_90h != 0) && (Unknown_90h != 1))
            { }
            if ((Unknown_91h != 0) && (Unknown_91h != 1))
            { }
            if ((Unknown_92h != 0) && (Unknown_92h != 1))
            { }
            if (Unknown_93h != 0)
            { }
            if (Unknown_94h != 0)
            { }
            if (Unknown_98h != 0)
            { }
            if (Unknown_9Ch != 0)
            { }
        }
        public override void Write(Rsc8DataWriter writer)
        {
            writer.WriteUInt64(Unknown_0h);
            writer.WriteUInt64(Unknown_8h);
            writer.WriteUInt64(Unknown_10h);
            writer.WriteArr(TrianglesData);
            writer.WriteArr(FloatsArray1);
            writer.WriteArr(FloatsArray2);
            writer.WriteArr(IntsArray);
            writer.WritePtr(Drawable);
            writer.WriteUInt64(Unknown_60h);
            writer.WriteUInt64(RuntimeData);
            writer.WriteVector3(BoundingBoxMin);
            writer.WriteSingle(Unknown_7Ch);
            writer.WriteVector3(BoundingBoxMax);
            writer.WriteSingle(Unknown_8Ch);
            writer.WriteByte(Unknown_90h);
            writer.WriteByte(Unknown_91h);
            writer.WriteByte(Unknown_92h);
            writer.WriteByte(Unknown_93h);
            writer.WriteUInt32(Unknown_94h);
            writer.WriteUInt32(Unknown_98h);
            writer.WriteSingle(Unknown_9Ch);
        }

        public void Read(MetaNodeReader reader)
        {
            NameHash = new JenkHash(reader.ReadString("Name"));
            BoundingBoxMin = reader.ReadVector3("BoundingBoxMin");
            BoundingBoxMax = reader.ReadVector3("BoundingBoxMax");
            Unknown_90h = reader.ReadByte("Unknown_90");
            Unknown_91h = reader.ReadByte("Unknown_91");
            Unknown_92h = reader.ReadByte("Unknown_92");
            TrianglesData = new(reader.ReadStructArray<Rsc8SamplerTri>("TrianglesData"));
            FloatsArray1 = new(reader.ReadSingleArray("FloatsArray1"));
            FloatsArray2 = new(reader.ReadSingleArray("FloatsArray2"));
            IntsArray = new(reader.ReadUInt32Array("IntsArray"));
            Drawable = new(reader.ReadNode<Rsc8DrawableBase>("Drawable"));//TODO: handle subclasses???
        }
        public void Write(MetaNodeWriter writer)
        {
            writer.WriteString("Name", NameHash.ToString());
            writer.WriteVector3("BoundingBoxMin", BoundingBoxMin);
            writer.WriteVector3("BoundingBoxMax", BoundingBoxMax);
            writer.WriteByte("Unknown_90", Unknown_90h);
            writer.WriteByte("Unknown_91", Unknown_91h);
            writer.WriteByte("Unknown_92", Unknown_92h);
            writer.WriteStructArray("TrianglesData", TrianglesData.Items);
            writer.WriteSingleArray("FloatsArray1", FloatsArray1.Items);
            writer.WriteSingleArray("FloatsArray2", FloatsArray2.Items);
            writer.WriteUInt32Array("IntsArray", IntsArray.Items);
            writer.WriteNode("Drawable", Drawable.Item);//TODO: handle duplicates???
        }
    }

}
