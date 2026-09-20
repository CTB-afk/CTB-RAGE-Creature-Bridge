using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Core.Shaders;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Numerics;
using CodeX.Core.Numerics;

namespace CodeX.Games.GTA4.RSC5
{
    public class Rsc5DrawableDictionary : Rsc5BlockBase
    {
        public override ulong BlockLength => 24;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public JenkHash ParentDictionary { get; set; }
        public uint UsageCount { get; set; }
        public Rsc5Arr<JenkHash> Hashes { get; set; }
        public Rsc5PtrArr<Rsc5Drawable> Drawables { get; set; }


        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            ParentDictionary = reader.ReadUInt32();
            UsageCount = reader.ReadUInt32();
            Hashes = reader.ReadArr<JenkHash>();
            Drawables = reader.ReadPtrArr<Rsc5Drawable>();

        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5DrawableBase : Piece, Rsc5Block
    {
        public virtual ulong BlockLength => 116;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5BlockMap> BlockMap { get; set; }
        public Rsc5Ptr<Rsc5ShaderGroup> ShaderGroup { get; set; }
        public Rsc5Ptr<Rsc5Skeleton> SkeletonRef { get; set; }
        public Vector4 BoundingCenter { get; set; }
        public Vector4 BoundingBoxMin { get; set; }
        public Vector4 BoundingBoxMax { get; set; }
        public Rsc5Ptr<Rsc5DrawableLod> DrawableModelsHigh { get; set; }
        public Rsc5Ptr<Rsc5DrawableLod> DrawableModelsMed { get; set; }
        public Rsc5Ptr<Rsc5DrawableLod> DrawableModelsLow { get; set; }
        public Rsc5Ptr<Rsc5DrawableLod> DrawableModelsVlow { get; set; }
        public float LodDistHigh { get; set; }
        public float LodDistMed { get; set; }
        public float LodDistLow { get; set; }
        public float LodDistVlow { get; set; }
        public int DrawBucketMaskHigh { get; set; }
        public int DrawBucketMaskMed { get; set; }
        public int DrawBucketMaskLow { get; set; }
        public int DrawBucketMaskVlow { get; set; }
        public float BoundingSphereRadius { get; set; }


        public virtual void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMap = reader.ReadPtr<Rsc5BlockMap>();
            ShaderGroup = reader.ReadPtr<Rsc5ShaderGroup>();
            SkeletonRef = reader.ReadPtr<Rsc5Skeleton>();
            BoundingCenter = reader.ReadVector4();
            BoundingBoxMin = reader.ReadVector4();
            BoundingBoxMax = reader.ReadVector4();
            DrawableModelsHigh = reader.ReadPtr<Rsc5DrawableLod>();
            DrawableModelsMed = reader.ReadPtr<Rsc5DrawableLod>();
            DrawableModelsLow = reader.ReadPtr<Rsc5DrawableLod>();
            DrawableModelsVlow = reader.ReadPtr<Rsc5DrawableLod>();
            LodDistHigh = reader.ReadSingle();
            LodDistMed = reader.ReadSingle();
            LodDistLow = reader.ReadSingle();
            LodDistVlow = reader.ReadSingle();
            DrawBucketMaskHigh = reader.ReadInt32();
            DrawBucketMaskMed = reader.ReadInt32();
            DrawBucketMaskLow = reader.ReadInt32();
            DrawBucketMaskVlow = reader.ReadInt32();
            BoundingSphereRadius = reader.ReadSingle();

            Lods = new PieceLod[4];
            Lods[0] = DrawableModelsHigh.Item;
            Lods[1] = DrawableModelsMed.Item;
            Lods[2] = DrawableModelsLow.Item;
            Lods[3] = DrawableModelsVlow.Item;
            if (DrawableModelsHigh.Item != null) DrawableModelsHigh.Item.LodDist = LodDistHigh;
            if (DrawableModelsMed.Item != null) DrawableModelsMed.Item.LodDist = LodDistMed;
            if (DrawableModelsLow.Item != null) DrawableModelsLow.Item.LodDist = LodDistLow;
            if (DrawableModelsVlow.Item != null) DrawableModelsVlow.Item.LodDist = LodDistVlow;

            BoundingBox = new BoundingBox(BoundingBoxMin.XYZ(), BoundingBoxMax.XYZ());
            BoundingSphere = new BoundingSphere(BoundingCenter.XYZ(), BoundingSphereRadius);

            UpdateAllModels();

            AssignShaders();

            SetSkeleton(SkeletonRef.Item);

            CreateTexturePack(reader.FileEntry);

        }
        public virtual void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }



        public void AssignShaders()
        {
            //assign embedded textures to mesh for rendering
            if ((ShaderGroup.Item?.Shaders.Items != null) && (AllModels != null))
            {
                var shaders = ShaderGroup.Item?.Shaders.Items;
                for (int i = 0; i < AllModels.Length; i++)
                {
                    var model = AllModels[i];
                    if (model.Meshes != null)
                    {
                        for (int j = 0; j < model.Meshes.Length; j++)
                        {
                            var mesh = model.Meshes[j] as Rsc5Geometry;
                            if (mesh != null)
                            {
                                var shader = (mesh.ShaderID < shaders.Length) ? shaders[mesh.ShaderID] : null;
                                mesh.SetShader(shader);
                            }
                        }
                    }
                }
            }

        }


        public void SetSkeleton(Rsc5Skeleton skel)
        {
            Skeleton = skel;

            if (AllModels != null)
            {
                var bones = skel?.Bones;
                foreach (Rsc5DrawableModel model in AllModels)
                {
                    var boneidx = model.BoneIndex;
                    if ((model.HasSkin == 0) && (bones != null) && (boneidx < bones.Length))
                    {
                        if (model.Meshes != null)
                        {
                            foreach (var mesh in model.Meshes)
                            {
                                mesh.BoneIndex = boneidx;
                            }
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
    }

    public class Rsc5Drawable : Rsc5DrawableBase
    {
        public override ulong BlockLength => 144;
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public Rsc5Lst<Rsc5Light> LightsArr { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            base.Read(reader);

            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();
            Unknown3 = reader.ReadUInt32();
            LightsArr = reader.ReadLst<Rsc5Light>();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();


            Lights = LightsArr.Items;
            if (Lights != null)
            {
                var box = BoundingBox;
                var sph = BoundingSphere;
                UpdateBounds();
                BoundingBox = new BoundingBox(Vector3.Min(box.Minimum, LightsBox.Minimum), Vector3.Max(box.Maximum, LightsBox.Maximum));
                BoundingSphere = new BoundingSphere(sph.Center, Math.Max(sph.Radius, BoundingSphere.Radius));
                foreach (var light in Lights)
                {
                    light.Piece = this;
                }
            }

            if (Unknown1 != 0)
            { }
            if (Unknown2 != 0)
            { }
            if (Unknown3 != 0)
            { }
            if (Unknown4 != 0xCDCDCDCD)
            { }
            if (Unknown5 != 0xCDCDCDCD)
            { }
        }
        public override void Write(Rsc5DataWriter writer)
        {
            base.Write(writer);
        }

    }

    public class Rsc5DrawableLod : PieceLod, Rsc5Block
    {
        public ulong BlockLength => 16;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public Rsc5PtrArr<Rsc5DrawableModel> ModelsArr { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }

        public void Read(Rsc5DataReader reader)
        {
            ModelsArr = reader.ReadPtrArr<Rsc5DrawableModel>();
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();

            Models = ModelsArr.Items;
        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5DrawableModel : Model, Rsc5Block
    {
        public ulong BlockLength => 32;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public Rsc5PtrArr<Rsc5Geometry> Geometries { get; set; }
        public uint GeometriesBoundsPtr { get; set; }
        public uint ShaderMappingPtr { get; set; }
        public uint SkeletonBinding { get; set; }//4th byte is bone index, 2nd byte for skin meshes
        public ushort RenderMaskFlags { get; set; }
        public ushort GeometriesCount { get; set; }
        public uint Unknown6 { get; set; }

        public BoundingBox4[] GeometriesBounds { get; set; }
        public ushort[] ShaderMappings { get; set; }


        public byte BoneIndex
        {
            get { return (byte)((SkeletonBinding >> 24) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0x00FFFFFF) + ((value & 0xFFu) << 24); }
        }
        public byte HasSkin //only 0 or 1
        {
            get { return (byte)((SkeletonBinding >> 8) & 0xFF); }
            set { SkeletonBinding = (SkeletonBinding & 0xFFFF00FF) + ((value & 0xFFu) << 8); }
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


        public void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Geometries = reader.ReadPtrArr<Rsc5Geometry>();
            GeometriesBoundsPtr = reader.ReadUInt32();
            ShaderMappingPtr = reader.ReadUInt32();
            SkeletonBinding = reader.ReadUInt32();
            RenderMaskFlags = reader.ReadUInt16();
            GeometriesCount = reader.ReadUInt16();
            Unknown6 = reader.ReadUInt32();

            GeometriesBounds = reader.ReadArray<BoundingBox4>(GeometriesCount, GeometriesBoundsPtr);
            ShaderMappings = reader.ReadArray<ushort>(GeometriesCount, ShaderMappingPtr);

            var geoms = Geometries.Items;
            if (geoms != null)
            {
                Meshes = new Mesh[geoms.Length];
                for (int i = 0; i < geoms.Length; i++)
                {
                    var geom = geoms[i];
                    if (geom != null)
                    {
                        geom.ShaderID = ((ShaderMappings != null) && (i < ShaderMappings.Length)) ? ShaderMappings[i] : (ushort)0;
                        geom.AABB = (GeometriesBounds != null) ? ((GeometriesBounds.Length > 1) &&
                            ((i + 1) < GeometriesBounds.Length)) ? GeometriesBounds[i + 1] : GeometriesBounds[0] : new BoundingBox4();

                        geom.BoundingBox = geom.AABB.ToBoundingBox();

                        Meshes[i] = geom;
                    }
                }
            }

        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5Geometry : Mesh, Rsc5Block
    {
        public ulong BlockLength => 80;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public Rsc5Ptr<Rsc5VertexBuffer> VertexBuffer { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public Rsc5Ptr<Rsc5IndexBuffer> IndexBuffer { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public uint IndexCount { get; private set; }
        public uint FaceCount { get; private set; }
        //public ushort VertexCount { get; private set; } //inherited from Mesh
        public ushort PrimitiveType { get; private set; }	// RAGE_PRIMITIVE_TYPE
        public uint Unknown9 { get; set; }
        //public ushort VertexStride { get; private set; } //inherited from Mesh
        public ushort Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public uint Unknown14 { get; set; }

        public Rsc5Shader ShaderRef { get; set; }
        public ushort ShaderID { get; set; } //updated from Rsc7DrawableModel
        public BoundingBox4 AABB { get; set; } //updated from Rsc7DrawableModel

        public Rsc5Geometry()
        {
        }
        public void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();
            VertexBuffer = reader.ReadPtr<Rsc5VertexBuffer>();
            Unknown3 = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();
            IndexBuffer = reader.ReadPtr<Rsc5IndexBuffer>();
            Unknown6 = reader.ReadUInt32();
            Unknown7 = reader.ReadUInt32();
            Unknown8 = reader.ReadUInt32();
            IndexCount = reader.ReadUInt32();
            FaceCount = reader.ReadUInt32();
            VertexCount = reader.ReadUInt16();
            PrimitiveType = reader.ReadUInt16();
            Unknown9 = reader.ReadUInt32();
            VertexStride = reader.ReadUInt16();
            Unknown10 = reader.ReadUInt16();
            Unknown11 = reader.ReadUInt32();
            Unknown12 = reader.ReadUInt32();
            Unknown13 = reader.ReadUInt32();
            Unknown14 = reader.ReadUInt32();

            VertexLayout = VertexBuffer.Item?.VertexLayout.Item?.VertexLayout;
            VertexData = VertexBuffer.Item?.Data1 ?? VertexBuffer.Item?.Data2;
            Indices = IndexBuffer.Item?.Indices;

            if (PrimitiveType != 3)
            { }
            if (VertexStride * VertexCount != VertexData.Length)
            { }
            if (IndexCount != Indices.Length)
            { }
        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }


        public void SetShader(Rsc5Shader shader)
        {
            ShaderRef = shader;
            if (shader == null) return;

            switch (shader.ShaderName.Value)
            {
                case "gta_default":
                case "gta_normal":
                case "gta_normal_spec":
                case "gta_normal_spec_reflect":
                case "gta_normal_spec_reflect_emissive":
                case "gta_normal_spec_reflect_emissivenight":
                case "gta_normal_spec_reflect_decal":
                case "gta_normal_spec_cubemap_reflect":
                case "gta_normal_reflect":
                case "gta_normal_reflect_decal":
                case "gta_normal_spec_decal":
                case "gta_normal_decal":
                case "gta_normal_cubemap_reflect":
                case "gta_spec_reflect":
                case "gta_spec":
                case "gta_reflect":
                case "gta_glass":
                case "gta_glass_reflect":
                case "gta_glass_spec":
                case "gta_glass_emissive":
                case "gta_glass_emissivenight":
                case "gta_glass_normal_spec_reflect":
                case "gta_emissive":
                case "gta_emissivenight":
                case "gta_emissivestrong":
                case "gta_diffuse_instance":
                case "gta_decal_glue":
                case "gta_decal_normal_only":
                case "gta_decal_dirt":
                case "gta_decal_amb_only":
                case "gta_cutout_fence":
                case "gta_ped":
                case "gta_ped_skin":
                case "gta_ped_skin_blendshape":
                case "gta_ped_reflect":
                case "gta_hair_sorted_alpha":
                case "gta_hair_sorted_alpha_exp":
                case "gta_vehicle_mesh":
                case "gta_vehicle_generic":
                case "gta_vehicle_vehglass":
                case "gta_vehicle_tire":
                case "gta_vehicle_rubber":
                case "gta_vehicle_paint1":
                case "gta_vehicle_paint2":
                case "gta_vehicle_paint3":
                case "gta_vehicle_interior":
                case "gta_vehicle_interior2":
                case "gta_vehicle_shuts":
                case "gta_vehicle_lightsemissive":
                case "gta_vehicle_badges":
                case "gta_vehicle_chrome":
                case "gta_vehicle_rims2":
                case "gta_wire":
                case "gta_parallax":
                case "gta_parallax_specmap":
                case "gta_cubemap_reflect":
                case "gta_radar":
                case "rage_default":
                    SetupDefaultShader(shader);
                    break;
                case "gta_terrain_va_2lyr":
                case "gta_terrain_va_3lyr":
                case "gta_terrain_va_4lyr":
                    SetupTerrainShader(shader);
                    break;
                case "gta_trees":
                    SetupTreesShader(shader);
                    break;
                default:
                    SetupDefaultShader(shader);
                    break;
            }

            switch (shader.DrawBucket)
            {
                case 0: SetShaderBucket(ShaderBucket.Solid); break; //solid
                case 1: SetShaderBucket(ShaderBucket.Solid); break; //glass/wire
                case 2: SetShaderBucket(ShaderBucket.Decal1); break; //decal
                case 3: SetShaderBucket(ShaderBucket.Alpha1); break; //alpha
                case 4: SetShaderBucket(ShaderBucket.Decal1); break; //emissive
                case 5: SetShaderBucket(ShaderBucket.Alpha1); break; //emissive alpha
                case 29: SetShaderBucket(ShaderBucket.Solid); break; //?? gta_vehicle_paint1
                case 30: SetShaderBucket(ShaderBucket.Solid); break; //?? gta_vehicle_paint1
                default:
                    break;
            }


            if (shader.DrawBucket == 2)
            {
                var decalMasks = Vector4.One; //albedo, normal, params, irradiance
                var decalMode = 1u;
                switch (shader.ShaderName.Value)
                {
                    case "gta_decal_normal_only":
                        decalMasks = new Vector4(0, 1, 0, 0);
                        break;
                    case "gta_default":
                    case "gta_spec":
                    case "gta_spec_reflect":
                    case "gta_normal_decal":
                    case "gta_normal_spec_decal":
                    case "gta_normal_spec_reflect_decal":
                    case "gta_normal_reflect_decal":
                    case "gta_reflect":
                    case "gta_decal_glue":
                    case "gta_decal_dirt":
                    case "gta_decal_amb_only":
                        break;
                    default:
                        break;
                }
                ShaderInputs.SetFloat4(0x5C3AB6E9, decalMasks); //"DecalMasks"
                ShaderInputs.SetUInt32(0x0188ECE8, decalMode);  //"DecalMode"
            }


        }
        private void SetupDefaultShader(Rsc5Shader s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 4); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"

            //var vlc = VertexLayout?.CodeString;
            //switch (vlc)
            //{
            //    case "PCT":
            //    case "PNCT":
            //    case "PNCTX":
            //    case "PNCTT":
            //    case "PNCTTX":
            //    case "PWINCT":
            //    case "PWINCTX":
            //    case "PWINCTT":
            //    case "PWINCTTX":
            //        break;
            //    default:
            //        break;
            //}

            float sfactor = 35;
            float scolfac = 0.2f;
            float reflpow = 0.2f;

            if (s.Params != null)
            {
                Textures = new Texture[3];
                for (int k = 0; k < s.Params.Length; k++)
                {
                    var prm = s.Params[k];
                    if (prm.Type == 0)
                    {
                        switch (prm.Hash) //TODO: more textures etc...
                        {
                            case 0x2b5170fd://"texturesampler"
                                Textures[0] = prm.Texture;
                                break;
                            case 0x46b7c64f://"bumpsampler"
                                Textures[1] = prm.Texture;
                                break;
                            case 0x608799c6://"specsampler"
                                Textures[2] = prm.Texture;
                                break;
                            case 0xc5bbae28://"environmentsampler"
                            case 0x7e9a27fe://"dirtsampler"
                            case 0x05645204://"texturesampler2"
                                break;
                            case 0xf6543dd6://"damagetexturesampler" null
                            case 0xe3ba8919://"damagespectexturesampler" null
                            case 0xd5588afc://"damagesampler" null
                            case 0xa78eaaa7://"damagevertbuffer" null
                                break;
                            default:
                                break;
                        }
                    }
                    else
                    {
                        switch (prm.Hash)
                        {
                            case 0xf6712b81://"bumpiness" eg 1
                                ShaderInputs.SetFloat(0xDF918855, prm.Vector.X);//"BumpScale"
                                break;
                            case 0xff11711d://"specmapintmask" eg 1,0,0,NaN
                                ShaderInputs.SetFloat4(0xB98C0F8D, prm.Vector);//"ParamsMasks"
                                break;
                            case 0x166e0fd1://"specularfactor" eg 35
                                sfactor = prm.Vector.X;
                                break;
                            case 0x484a5ebd://"specularcolorfactor" eg 0.2
                                scolfac = prm.Vector.X;
                                break;
                            case 0x3bc8669f://"reflectivepower" eg 0.2
                                reflpow = prm.Vector.X;
                                break;
                            case 0x5eebed48://"emissivemultiplier" eg 80
                                ShaderInputs.SetFloat(0x83DDF493, FloatUtil.Saturate(prm.Vector.X * 0.0025f));//"EmissiveMult"
                                break;
                            case 0x84153dd7://"luminanceconstants" eg 0.2125, 0.7154, 0.0721, 0
                            case 0x948a54f2://"matmaterialcolorscale" eg 1,1,1,1
                            case 0x185f047c://"matdiffusecolor" eg 1,1,1,NaN
                            case 0x5e0e088c://"matdiffusecolor2" eg 1,1,1,1
                            case 0xfc2bc0aa://"shadowmap_res" eg 1280
                            case 0xf07391a4://"facetmask" eg Vector4[4] : (-1,0), (1,0), (0,-1), (0,1)
                            case 0x1d6ce221://"gbonedamage0" eg Vector4[14] : 0's
                            case 0xcd5f0a56://"gbonedamageenabled" eg 0
                            case 0xc5cd0e78://"subcolor" eg 0.2, 0.0825, 0.025, 1
                            case 0x1e7c18f3://"subscatwrap" eg 0.4
                            case 0x3b397bbc://"subscatwidth" eg 0.15
                            case 0xd79bfc1e://"globalanimuv0" eg 1, 0
                            case 0xba54c190://"globalanimuv1" eg 0, 1
                            case 0x1eaef6f0://"drawbucket" eg 2 int(!)
                            case 0x6063ce32://"ordernumber" eg 0 (int?)
                            case 0xbbcf983d://"switchon" eg 0 (int?)
                            case 0x84f7d5d9://"boundradius" eg 0
                            case 0x02d01730://"dirtlevel" eg 1
                            case 0x44546346://"dirtcolor" eg 0.231372, 0.223529, 0.203921, 0
                            case 0x94d7098f://"specularfactored" eg 1
                            case 0x4a8804fe://"specularcolorfactored" eg 1
                            case 0x288fd3fa://"reflectivepowered" eg 1
                            case 0x104e0b0e://"zshiftscale" eg 0.002
                            case 0xa38c0e4a://"zshift" eg 0.0004
                            case 0x3a7d3d1d://"gworldinstancematrix" eg 0
                            case 0x001d37b7://"gworldinstanceinversetranspose" eg 0
                            case 0x4e96f308://"tyredeformswitchon" eg 1 (int!)
                            case 0x5dc44eb2://"tyredeformparams" eg 0,0,0,1
                            case 0xf38696b0://"tyredeformparams2" eg 0.262, 1495.05, 0, 0
                            case 0xa8a03862://"matwheeltransform" eg 0
                            case 0x0c451b1a://"fade_thickness" eg 0.09 (gta_wire)
                            case 0x81db4c55://"parallaxscalebias" eg 0.05
                            case 0x00e67f02://"imposterdir" eg Vector4[8] : (1,0,0,0),(0.5773503,0.5773503,-0.5773503,0), ....  (gta_trees)
                            case 0x1c8b0aff://"normtable" eg Vector4[16] : (normals)   (gta_trees)
                            case 0x1105818b://"altremap" eg Vector4[16] : 0,2,6,8,...  (gta_trees)
                            case 0x3e95fa90://"dirtdecalmask" eg 1,0,0,NaN   (gta_decal_dirt)
                            case 0x5a7625df://"diffusecol" eg 1,1,1,1   (gta_radar)
                            case 0xdbb6bf5b://"ambientdecalmask" eg 1   (gta_decal_amb_only)
                            case 0xcc26609b://"specular2factored" eg 40             (gta_vehicle_paint1)
                            case 0x7717edc1://"specular2colorintensityed" eg 1.7    (gta_vehicle_paint1)
                            case 0x28e1926b://"specular2color" eg 0,0.5,0,0         (gta_vehicle_paint1)
                            case 0x5acbe867://"dimmerset" eg Vector4[15] : 0's      (gta_vehicle_paint1)
                            case 0x6a99768c://"diffuse2specmod" eg 0.2              (gta_vehicle_paint3)
                            case 0x257df714://"specular2factor" eg 100              (gta_vehicle_rims2)
                            case 0xf8b1f013://"specular2colorintensityre" eg 1.7    (gta_vehicle_rims2)
                                break;
                            default:
                                break;
                        }
                    }
                }
            }


            var fac = FloatUtil.Saturate(sfactor / 100.0f);
            //var metallic = FloatUtil.Saturate((scolfac - 0.5f) / 0.5f) * fac;
            //ShaderInputs.SetFloat(0x57C22E45, 1.0f);//"MeshParamsMult"
            ShaderInputs.SetFloat(0x57C22E45, fac);//"MeshParamsMult"
            ShaderInputs.SetFloat(0x92176B1A, 0.3f);//"MeshSmoothness"
            //ShaderInputs.SetFloat(0x92176B1A, fac);//"MeshSmoothness"
            //ShaderInputs.SetFloat(0xDA9702A9, metallic);//"MeshMetallicity"


        }
        private void SetupTerrainShader(Rsc5Shader s)
        {
            SetCoreShader<BlendShader>(ShaderBucket.Solid);
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat4(0x7CB163F5, Vector4.Zero);//"BumpScales"
            ShaderInputs.SetFloat4(0xAD966CCC, new Vector4(1, 1, 0, 0));//"UVScaleOffset"
            ShaderInputs.SetFloat4(0x640811D6, Vector4.One);//"UVIndices"
            ShaderInputs.SetFloat4(0x401BDDBB, Vector4.One);//"UVLookupIndex"
            ShaderInputs.SetFloat4(0xA83AA336, new Vector4(0.0f));//"LODColourLevels"

            uint blendMode = 12;
            switch (s.ShaderName.Value)
            {
                case "gta_terrain_va_2lyr": blendMode = 12; break; //PNCTTT
                case "gta_terrain_va_3lyr": blendMode = 13; break; //PNCTTTTT
                case "gta_terrain_va_4lyr": blendMode = 14; break; //PNCTTTTTT
            }
            ShaderInputs.SetUInt32(0x9B920BD, blendMode);//"BlendMode"


            if (s.Params != null)
            {
                Textures = new Texture[4];
                for (int k = 0; k < s.Params.Length; k++)
                {
                    var prm = s.Params[k];
                    if (prm.Type == 0)
                    {
                        switch (prm.Hash) //TODO: more textures etc...
                        {
                            case 0xd52b11df://"texturesampler_layer0"
                                Textures[0] = prm.Texture;
                                break;
                            case 0x2420afd1://"texturesampler_layer1"
                                Textures[1] = prm.Texture;
                                break;
                            case 0x31934ab6://"texturesampler_layer2"
                                Textures[2] = prm.Texture;
                                break;
                            case 0x78b758fd://"texturesampler_layer3"
                                Textures[3] = prm.Texture;
                                break;
                            default:
                                break;
                        }
                    }
                    else
                    {
                        switch (prm.Hash)
                        {
                            case 0x84153dd7://"luminanceconstants" eg 0.2125, 0.7154, 0.0721, 0
                            case 0x1948c16c://"materialdiffuse" eg 1,1,1,NaN
                                break;
                            default:
                                break;
                        }
                    }
                }
            }

        }
        private void SetupTreesShader(Rsc5Shader s)
        {
            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetUInt32(0x249983FD, 4); //"ParamsMapConfig"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetFloat4(0x1C2824ED, Vector4.One);//"NoiseSettings"

            ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
            ShaderInputs.SetUInt32(0x65DD2E63, 4); //"MeshWindMode"  //gtaiv wind mode
            ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
            ShaderInputs.SetFloat(0xB52CC88F, 0);//25);// BoundingBox.Size.Z); //"MeshWindHeight"
            Textures = new Texture[5];
            Textures[3] = Noise.Perm;

            //var vlc = VertexLayout?.SemanticsString;
            //switch (vlc)
            //{
            //    case "PNCT":
            //        break;
            //    default:
            //        break;
            //}

            float sfactor = 35;

            if (s.Params != null)
            {

                for (int k = 0; k < s.Params.Length; k++)
                {
                    var prm = s.Params[k];
                    if (prm.Type == 0)
                    {
                        switch (prm.Hash) //TODO: more textures etc...
                        {
                            case 0x2b5170fd://"texturesampler"
                                Textures[0] = prm.Texture;
                                break;
                            default:
                                break;
                        }
                    }
                    else
                    {
                        switch (prm.Hash)
                        {
                            case 0x84153dd7://"luminanceconstants" eg 0.2125, 0.7154, 0.0721, 0
                            case 0xfc2bc0aa://"shadowmap_res" eg 1280
                            case 0xf07391a4://"facetmask" eg Vector4[4] : (-1,0), (1,0), (0,-1), (0,1)
                            case 0x00e67f02://"imposterdir" eg Vector4[8] : (1,0,0,0),(0.5773503,0.5773503,-0.5773503,0), ....  (gta_trees)
                            case 0x1c8b0aff://"normtable" eg Vector4[16] : (normals)   (gta_trees)
                            case 0x1105818b://"altremap" eg Vector4[16] : 0,2,6,8,...  (gta_trees)
                                break;
                            default:
                                break;
                        }
                    }
                }
            }


            var fac = FloatUtil.Saturate(sfactor / 100.0f);
            ShaderInputs.SetFloat(0x57C22E45, fac);//"MeshParamsMult"
            ShaderInputs.SetFloat(0x92176B1A, 0.3f);//"MeshSmoothness"
            //ShaderInputs.SetFloat(0xDA9702A9, metallic);//"MeshMetallicity"
        }

    }


    public class Rsc5IndexBuffer : Rsc5BlockBase
    {
        public override ulong BlockLength => 48;
        public uint VFT { get; set; }
        public uint IndicesCount { get; set; }
        public uint IndicesPtr { get; set; }
        public uint Unknown1 { get; set; } // offset ?
        public uint Unknown2 { get; set; } // offset ?
        public uint Unknown3 { get; set; } // offset ?
        public uint Unknown4 { get; set; } // offset ?
        public uint Unknown5 { get; set; } // offset ?
        public uint Unknown6 { get; set; } // offset ?
        public uint Unknown7 { get; set; } // offset ?
        public uint Unknown8 { get; set; } // offset ?
        public uint Unknown9 { get; set; } // offset ?
        public ushort[] Indices { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            IndicesCount = reader.ReadUInt32();
            IndicesPtr = reader.ReadUInt32();
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();
            Unknown3 = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();
            Unknown6 = reader.ReadUInt32();
            Unknown7 = reader.ReadUInt32();
            Unknown8 = reader.ReadUInt32();
            Unknown9 = reader.ReadUInt32();
            Indices = reader.ReadArray<ushort>(IndicesCount, IndicesPtr);
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5VertexBuffer : Rsc5BlockBase
    {
        public override ulong BlockLength => 32;
        public uint VFT { get; set; }
        public ushort VertexCount { get; set; }
        public ushort Unknown1 { get; set; }
        public uint Data1Ptr { get; set; }
        public uint VertexStride { get; set; }
        public Rsc5Ptr<Rsc5VertexLayout> VertexLayout { get; set; }
        public uint Unknown2 { get; set; }
        public uint Data2Ptr { get; set; } //offset ?  
        public uint Unknown4 { get; set; } //offset ?
        public byte[] Data1 { get; set; }
        public byte[] Data2 { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            VertexCount = reader.ReadUInt16();
            Unknown1 = reader.ReadUInt16();
            Data1Ptr = reader.ReadUInt32();
            VertexStride = reader.ReadUInt32();
            VertexLayout = reader.ReadPtr<Rsc5VertexLayout>();
            Unknown2 = reader.ReadUInt32();
            Data2Ptr = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();
            Data1 = reader.ReadBytes(Data1Ptr, (int)(VertexCount * VertexStride));
            if (Data2Ptr == Data1Ptr)
            {
                Data2 = Data1;
            }
            else
            {
                Data2 = reader.ReadBytes(Data2Ptr, (int)(VertexCount * VertexStride));
            }
        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5VertexLayout : Rsc5BlockBase
    {
        public override ulong BlockLength => 16;
        public uint Flags { get; set; }
        public ushort Stride { get; set; }
        public byte Unknown1 { get; set; }
        public byte Count { get; set; }
        public ulong DeclarationTypes { get; set; }

        public VertexLayout VertexLayout { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            Flags = reader.ReadUInt32();
            Stride = reader.ReadUInt16();
            Unknown1 = reader.ReadByte();
            Count = reader.ReadByte();
            DeclarationTypes = reader.ReadUInt64(); //0x6755555555996996

            switch (DeclarationTypes)
            {
                case 0x6755555555996996:
                    break;
                default:
                    break;
            }

            ulong t = DeclarationTypes;// 0x7755555555996996;//GTA element types
            ulong types = 0;
            ulong semantics = 0;
            int n = 0;
            for (int i = 0; i < 16; i++)
            {
                if (((Flags >> i) & 1) != 0)
                {
                    var i4 = i * 4;
                    var n4 = n * 4;
                    var ef = GetEngineElementFormat((Rsc5VertexElementType)((t >> i4) & 0xF));
                    var si = GetEngineSemanticIndex((Rsc5VertexElementSemantic)i);
                    types += (((ulong)ef) << n4);
                    semantics += (((ulong)si) << n4);
                    n++;
                }
            }
            VertexLayout = new VertexLayout(types, semantics);

            if (VertexLayout.Stride != Stride)
            { }
            if (VertexLayout.ElementCount != Count)
            { }

        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public VertexElementFormat GetEngineElementFormat(Rsc5VertexElementType t)
        {
            switch (t)
            {
                default:
                case Rsc5VertexElementType.Nothing: return VertexElementFormat.None;
                case Rsc5VertexElementType.Float:
                case Rsc5VertexElementType.FloatUnk: return VertexElementFormat.Float;
                case Rsc5VertexElementType.Float2: return VertexElementFormat.Float2;
                case Rsc5VertexElementType.Float3: return VertexElementFormat.Float3;
                case Rsc5VertexElementType.Float4: return VertexElementFormat.Float4;
                case Rsc5VertexElementType.Colour: return VertexElementFormat.Colour;
                case Rsc5VertexElementType.UByte4: return VertexElementFormat.UByte4;
                case Rsc5VertexElementType.Half2: return VertexElementFormat.Half2;
                case Rsc5VertexElementType.Half4: return VertexElementFormat.Half4;
                case Rsc5VertexElementType.Dec3N: return VertexElementFormat.Dec3N;
            }
        }
        public byte GetEngineSemanticIndex(Rsc5VertexElementSemantic s)
        {
            switch (s)
            {
                default:
                case Rsc5VertexElementSemantic.Position: return 0;
                case Rsc5VertexElementSemantic.BlendWeights: return 1;
                case Rsc5VertexElementSemantic.BlendIndices: return 2;
                case Rsc5VertexElementSemantic.Normal: return 3;
                case Rsc5VertexElementSemantic.Colour0: return 4;
                case Rsc5VertexElementSemantic.Colour1: return 4;
                case Rsc5VertexElementSemantic.TexCoord0: return 5;
                case Rsc5VertexElementSemantic.TexCoord1: return 5;
                case Rsc5VertexElementSemantic.TexCoord2: return 5;
                case Rsc5VertexElementSemantic.TexCoord3: return 5;
                case Rsc5VertexElementSemantic.TexCoord4: return 5;
                case Rsc5VertexElementSemantic.TexCoord5: return 5;
                case Rsc5VertexElementSemantic.TexCoord6: return 5;
                case Rsc5VertexElementSemantic.TexCoord7: return 5;
                case Rsc5VertexElementSemantic.Tangent: return 6;
                case Rsc5VertexElementSemantic.Binormal: return 7;
            }
        }

        public override string ToString()
        {
            return Flags.ToString();
        }
    }

    public enum Rsc5VertexElementType : byte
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

    public enum Rsc5VertexElementSemantic : byte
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
    }


    public class Rsc5Skeleton : Skeleton, Rsc5Block
    {
        public ulong BlockLength => 64;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint BonesPtr { get; set; }
        public uint UnknownIntsPtr { get; set; }
        public uint Transforms1Ptr { get; set; }
        public uint Transforms2Ptr { get; set; }
        public uint Transforms3Ptr { get; set; }
        public ushort BoneCount { get; set; }
        public ushort Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Flags { get; set; }
        public Rsc5Arr<Rsc5BoneID> BoneIDs { get; set; }
        public uint Unknown3 { get; set; }
        public uint UnknownHash { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }

        public void Read(Rsc5DataReader reader)
        {
            BonesPtr = reader.ReadUInt32();
            UnknownIntsPtr = reader.ReadUInt32();
            Transforms1Ptr = reader.ReadUInt32();
            Transforms2Ptr = reader.ReadUInt32();
            Transforms3Ptr = reader.ReadUInt32();
            BoneCount = reader.ReadUInt16();
            Unknown1 = reader.ReadUInt16();
            Unknown2 = reader.ReadUInt32();
            Flags = reader.ReadUInt32();
            BoneIDs = reader.ReadArr<Rsc5BoneID>();
            Unknown3 = reader.ReadUInt32();
            UnknownHash = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();
            Unknown6 = reader.ReadUInt32();
            Unknown7 = reader.ReadUInt32();

            Bones = new Bone[BoneCount];
            var unkints = reader.ReadArray<uint>(BoneCount, UnknownIntsPtr);
            var xforms1 = reader.ReadArray<Matrix4x4>(BoneCount, Transforms1Ptr);
            var xforms2 = reader.ReadArray<Matrix4x4>(BoneCount, Transforms2Ptr);
            var xforms3 = reader.ReadArray<Matrix4x4>(BoneCount, Transforms3Ptr);
            for (uint i = 0; i < BoneCount; i++)
            {
                var b = reader.ReadBlock<Rsc5Bone>(BonesPtr + (i * 224));
                b.UnknownInt = (unkints != null) ? unkints[i] : 0;
                b.Transform1 = (xforms1 != null) ? xforms1[i] : Matrix4x4.Identity;
                b.Transform2 = (xforms2 != null) ? xforms2[i] : Matrix4x4.Identity;
                b.Transform3 = (xforms3 != null) ? xforms3[i] : Matrix4x4.Identity;
                Bones[i] = b;
            }
            for (uint i = 0; i < BoneCount; i++) //need to grab the references to the other bones here to avoid circular reads
            {
                var bone = (Rsc5Bone)Bones[i];
                var ns = bone.NextSibling;
                var fc = bone.FirstChild;
                var pr = bone.ParentRef;
                if (reader.BlockPool.TryGetValue(ns.Position, out var nsi)) ns.Item = nsi as Rsc5Bone;
                if (reader.BlockPool.TryGetValue(fc.Position, out var fci)) fc.Item = fci as Rsc5Bone;
                if (reader.BlockPool.TryGetValue(pr.Position, out var pri)) pr.Item = pri as Rsc5Bone;
                bone.NextSibling = ns;
                bone.FirstChild = fc;
                bone.ParentRef = pr;
                bone.Parent = pr.Item;
            }

            for (int i = 0; i < BoneCount; i++)
            {
                var bone = Bones[i];
                bone.UpdateAnimTransform();
                bone.AbsTransform = bone.AnimTransform;
                bone.BindTransformInv = Matrix4x4.Identity;//TODO!! //(i < (xfi?.Length ?? 0)) ? xfi[i] : Matrix.Invert(bone.AnimTransform);
                bone.BindTransformInv.M44 = 1.0f;
                bone.UpdateSkinTransform();
            }
            UpdateBoneTransforms();

            BuildBonesDictionary();

        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5Bone : Bone, Rsc5Block
    {
        public ulong BlockLength => 224;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public Rsc5Str NameStr { get; set; }
        public ushort Unknown1 { get; set; }
        public ushort Flags { get; set; }
        public Rsc5Ptr<Rsc5Bone> NextSibling { get; set; }
        public Rsc5Ptr<Rsc5Bone> FirstChild { get; set; }
        public Rsc5Ptr<Rsc5Bone> ParentRef { get; set; }
        //public ushort Index { get; set; } //inherited from Bone
        public ushort ID { get; set; }
        public ushort Mirror { get; set; }
        public ushort Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public Vector4 OrigPosition { get; set; }
        public Vector4 OrigRotationEuler { get; set; }
        public Vector4 OrigRotation { get; set; }
        public Vector4 OrigScale { get; set; }
        public Vector4 AbsolutePosition { get; set; }
        public Vector4 AbsoluteRotationEuler { get; set; }
        public Vector4 Sorient { get; set; }
        public Vector4 TranslationMin { get; set; }
        public Vector4 TranslationMax { get; set; }
        public Vector4 RotationMin { get; set; }
        public Vector4 RotationMax { get; set; }
        public Vector4 Unknown5 { get; set; }

        public uint UnknownInt { get; set; } //updated from Rsc5Skeleton
        public Matrix4x4 Transform1 { get; set; } //updated from Rsc5Skeleton
        public Matrix4x4 Transform2 { get; set; } //updated from Rsc5Skeleton
        public Matrix4x4 Transform3 { get; set; } //updated from Rsc5Skeleton

        public void Read(Rsc5DataReader reader)
        {
            NameStr = reader.ReadStr();
            Unknown1 = reader.ReadUInt16();
            Flags = reader.ReadUInt16();
            NextSibling = new Rsc5Ptr<Rsc5Bone>() { Position = reader.ReadUInt32() }; //reader.ReadPtr<Rsc5Bone>(); //###need to avoid circular reads here!
            FirstChild = new Rsc5Ptr<Rsc5Bone>() { Position = reader.ReadUInt32() }; //reader.ReadPtr<Rsc5Bone>();
            ParentRef = new Rsc5Ptr<Rsc5Bone>() { Position = reader.ReadUInt32() }; //reader.ReadPtr<Rsc5Bone>();
            Index = reader.ReadUInt16();
            ID = reader.ReadUInt16();
            Mirror = reader.ReadUInt16();
            Unknown3 = reader.ReadUInt16();
            Unknown4 = reader.ReadUInt32();
            OrigPosition = reader.ReadVector4();
            OrigRotationEuler = reader.ReadVector4();
            OrigRotation = reader.ReadVector4();
            OrigScale = reader.ReadVector4();
            AbsolutePosition = reader.ReadVector4();
            AbsoluteRotationEuler = reader.ReadVector4();
            Sorient = reader.ReadVector4();
            TranslationMin = reader.ReadVector4();
            TranslationMax = reader.ReadVector4();
            RotationMin = reader.ReadVector4(); // Minimum euler rotation maybe?
            RotationMax = reader.ReadVector4(); // Maximum euler rotation maybe?
            Unknown5 = reader.ReadVector4();

            Name = NameStr.Value;
            Position = OrigPosition.XYZ();
            Rotation = OrigRotation.ToQuaternion();
            Scale = Vector3.One;// OrigScale.XYZ();

            AnimRotation = Rotation;
            AnimTranslation = Position;
            AnimScale = Scale;

        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public struct Rsc5BoneID
    {
        public short ID { get; set; }
        public short Index { get; set; }

        public override string ToString()
        {
            return Index.ToString() + ": " + ID.ToString();
        }
    }


    public class Rsc5ShaderGroup : Rsc5BlockBase
    {
        public override ulong BlockLength => 84;
        public uint VFT { get; set; }
        public Rsc5Ptr<Rsc5TextureDictionary> TextureDictionary { get; set; }
        public Rsc5PtrArr<Rsc5Shader> Shaders { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public uint Unknown9 { get; set; }
        public uint Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public Rsc5Arr<uint> VertexDeclarationUsageFlags { get; set; }
        public Rsc5Arr<uint> UnknownData { get; set; }

        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            TextureDictionary = reader.ReadPtr<Rsc5TextureDictionary>();
            Shaders = reader.ReadPtrArr<Rsc5Shader>();
            Unknown1 = reader.ReadUInt32();
            Unknown2 = reader.ReadUInt32();
            Unknown3 = reader.ReadUInt32();
            Unknown4 = reader.ReadUInt32();
            Unknown5 = reader.ReadUInt32();
            Unknown6 = reader.ReadUInt32();
            Unknown7 = reader.ReadUInt32();
            Unknown8 = reader.ReadUInt32();
            Unknown9 = reader.ReadUInt32();
            Unknown10 = reader.ReadUInt32();
            Unknown11 = reader.ReadUInt32();
            Unknown12 = reader.ReadUInt32();
            VertexDeclarationUsageFlags = reader.ReadArr<uint>();
            UnknownData = reader.ReadArr<uint>();

        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }
    }

    public class Rsc5Shader : Rsc5BlockBase
    {
        public override ulong BlockLength => 96;
        public uint VFT { get; set; }
        public uint BlockMapAdress { get; set; }
        public byte Version { get; set; }//2
        public byte DrawBucket { get; set; }
        public byte UsageCount { get; set; }
        public byte Unknown3 { get; set; }
        public ushort Unknown4 { get; set; }
        public ushort ShaderIndex { get; set; }
        public uint Unknown5 { get; set; }
        public uint ParamsDataPtr { get; set; }
        public uint Unknown6 { get; set; }
        public uint ParamsCount { get; set; }
        public uint Unknown8 { get; set; }
        public uint ParamsTypesPtr { get; set; }
        public uint Hash { get; private set; }
        public uint Unknown9 { get; set; }
        public uint Unknown10 { get; set; }
        public uint ParamsNamesPtr { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public Rsc5Str ShaderName { get; set; }
        public Rsc5Str ShaderFileName { get; set; }
        public uint Unknown14 { get; set; }
        public uint Unknown15 { get; set; }
        public uint Unknown16 { get; set; }
        public uint Unknown17 { get; set; }
        public uint Unknown18 { get; set; }
        public Rsc5ShaderParam[] Params;


        public override void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            BlockMapAdress = reader.ReadUInt32();
            Version = reader.ReadByte();
            DrawBucket = reader.ReadByte();
            UsageCount = reader.ReadByte();
            Unknown3 = reader.ReadByte();
            Unknown4 = reader.ReadUInt16();
            ShaderIndex = reader.ReadUInt16();
            Unknown5 = reader.ReadUInt32();
            ParamsDataPtr = reader.ReadUInt32();
            Unknown6 = reader.ReadUInt32();
            ParamsCount = reader.ReadUInt32();
            Unknown8 = reader.ReadUInt32();
            ParamsTypesPtr = reader.ReadUInt32();
            Hash = reader.ReadUInt32();
            Unknown9 = reader.ReadUInt32();
            Unknown10 = reader.ReadUInt32();
            ParamsNamesPtr = reader.ReadUInt32();
            Unknown11 = reader.ReadUInt32();
            Unknown12 = reader.ReadUInt32();
            Unknown13 = reader.ReadUInt32();
            ShaderName = reader.ReadStr();
            ShaderFileName = reader.ReadStr();
            Unknown14 = reader.ReadUInt32();
            Unknown15 = reader.ReadUInt32();
            Unknown16 = reader.ReadUInt32();
            Unknown17 = reader.ReadUInt32();
            Unknown18 = reader.ReadUInt32();

            var pc = ParamsCount;
            var ptrs = reader.ReadArray<uint>(pc, ParamsDataPtr);
            var types = reader.ReadArray<byte>(pc, ParamsTypesPtr);
            var hashes = reader.ReadArray<uint>(pc, ParamsNamesPtr);
            Params = new Rsc5ShaderParam[pc];
            for (uint i = 0; i < pc; i++)
            {
                var p = new Rsc5ShaderParam();
                p.Hash = hashes[i];
                p.Type = types[i];
                switch (p.Type)
                {
                    case 0: //texture
                        p.Texture = reader.ReadBlock<Rsc5TextureBase>(ptrs[i]);
                        break;
                    case 1: //vector4
                        p.Vector = reader.ReadVector4(ptrs[i]);
                        break;
                    default: //array
                        p.Array = reader.ReadArray<Vector4>(p.Type, ptrs[i]);
                        break;
                }
                Params[i] = p;
            }


        }
        public override void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public override string ToString()
        {
            return ShaderName.Value;
        }
    }

    public class Rsc5ShaderParam
    {
        public JenkHash Hash { get; set; }
        public byte Type { get; set; } //0: texture, 1: vector4, 2+: vector4 array
        public Vector4 Vector { get; set; }
        public Vector4[] Array { get; set; }
        public Rsc5TextureBase Texture { get; set; }

        public override string ToString()
        {
            return Hash.ToString() + ": " + ((Type == 0) ? ("texture: " + Texture?.ToString() ?? "(none)") : ((Type > 1) ? ("array: count " + Type.ToString()) : ("vector4: " + Vector.ToString())));
        }
    }


    public enum Rsc5LightType : byte
    {
        Point = 1,
        Spot = 2,
    }
    public class Rsc5Light : Light, Rsc5Block
    {
        public ulong BlockLength => 104;
        public ulong FilePosition { get; set; }
        public bool IsPhysical => false;
        public uint VFT;
        public Vector3 Position;
        public Vector3 Direction;
        public Vector3 Tangent;
        public byte ColorR;
        public byte ColorG;
        public byte ColorB;
        public byte ColorA;
        public float LodDistance;
        public float VolumeIntensity;
        public float VolumeSize;
        public float LightAttenuationEnd;
        public float LightIntensity;
        public float CoronaSize;
        public float LightHotspot;
        public float LightFalloff;
        public uint Flags;
        public uint CoronaHash;
        public uint LumHash;
        public byte Flashiness;
        private ushort Unknown1;
        public Rsc5LightType Type;
        public float CoronaHDRMultiplier;
        public float LightFadeDistance;
        public float ShadowFadeDistance;
        public ushort BoneID;
        private ushort Unknown2;


        public void Read(Rsc5DataReader reader)
        {
            VFT = reader.ReadUInt32();
            Position = reader.ReadVector3();
            Direction = reader.ReadVector3();
            Tangent = reader.ReadVector3();
            ColorR = reader.ReadByte();
            ColorG = reader.ReadByte();
            ColorB = reader.ReadByte();
            ColorA = reader.ReadByte();
            LodDistance = reader.ReadSingle();
            VolumeIntensity = reader.ReadSingle();
            VolumeSize = reader.ReadSingle();
            LightAttenuationEnd = reader.ReadSingle();//range aka falloff
            LightIntensity = reader.ReadSingle();//power aka falloff exponent
            CoronaSize = reader.ReadSingle();
            LightHotspot = reader.ReadSingle();//inner angle deg
            LightFalloff = reader.ReadSingle();//outer angle deg
            Flags = reader.ReadUInt32();
            CoronaHash = reader.ReadUInt32();
            LumHash = reader.ReadUInt32();
            Flashiness = reader.ReadByte();
            Unknown1 = reader.ReadUInt16();
            Type = (Rsc5LightType)reader.ReadByte();
            CoronaHDRMultiplier = reader.ReadSingle();
            LightFadeDistance = reader.ReadSingle();
            ShadowFadeDistance = reader.ReadSingle();
            BoneID = reader.ReadUInt16();
            Unknown2 = reader.ReadUInt16();

            Params.BoneIndex = BoneID;
            Params.Position = Position;
            Params.Direction = Direction;
            Params.TangentX = Tangent;
            Params.Type = GetEngineLightType(Type);
            Params.Colour1 = new Vector3(ColorR, ColorG, ColorB) * 0.2f / 255.0f;
            Params.Range = LightAttenuationEnd;
            Params.Power = LightIntensity;
            Params.Angle1 = Math.Min(LightHotspot, LightFalloff) * 0.01745329f;
            Params.Angle2 = Math.Max(LightHotspot, LightFalloff) * 0.01745329f;
            Params.CastShadows = true;
            Params.ShadowNearClip = LightAttenuationEnd * 0.001f;
            UpdateBoundingBox();
        }
        public void Write(Rsc5DataWriter writer)
        {
            throw new NotImplementedException();
        }

        public void AttachToSkeleton(Rsc5Skeleton s)
        {
            if (s == null) return;
            //if (s.BonesMap == null) return;
            //if (s.BonesMap.TryGetValue(BoneID, out var bone))
            //{
            //    BoneIndex = bone.Index;
            //    UseBone = true;
            //}
        }


        public static LightType GetEngineLightType(Rsc5LightType t)
        {
            switch (t)
            {
                default:
                case Rsc5LightType.Spot: return LightType.Spot;
                case Rsc5LightType.Point: return LightType.Point;
            }
        }


    }

}
