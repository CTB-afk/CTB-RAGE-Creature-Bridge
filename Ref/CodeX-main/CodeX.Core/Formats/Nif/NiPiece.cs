using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Formats.Nif
{
    [TC(typeof(EXP))] public class NiPiece : Piece
    {
        public NiObject NiObject { get; set; }

        public List<NiMesh> MainMeshes = new List<NiMesh>();
        public List<NiMesh> MarkerMeshes = new List<NiMesh>();
        public List<Bone> NodeBones = new List<Bone>();

        public NiModel MainModel;
        public NiModel MarkerModel;


        public NiPiece(NiObject obj)
        {
            NiObject = obj;
            MetersPerUnit = 0.01428f;//[SKYRIM]: A game unit is 1.428 cm or 0.5625" //TODO: move this into skyrim code!


            if (obj is NiNode nin)
            {
                RecurseNode(nin);
            }
            else if (obj is NiAVObject nio)
            {
                TryCreateMesh(nio);
            }

            if (NodeBones.Count > 0)
            {
                var root = NodeBones[0];
                var rtxf = root.AbsTransform;
                var needsbones = false;
                if (rtxf.IsIdentity == false)
                { needsbones = true; }
                if (NodeBones.Count > 1)
                { needsbones = true; }

                if (needsbones)
                {
                    var skel = new Skeleton();
                    skel.Bones = NodeBones.ToArray();
                    skel.UpdateBoneTransforms(false);
                    Skeleton = skel;
                }
                else
                { }
            }


            var models = new List<NiModel>();
            if (MainMeshes.Count > 0)
            {
                MainModel = new NiModel() { Meshes = MainMeshes.ToArray() };
                models.Add(MainModel);
            }
            if (MarkerMeshes.Count > 0)
            {
                MarkerModel = new NiModel() { Meshes = MarkerMeshes.ToArray() };
                models.Add(MarkerModel);
            }
            if (models.Count > 0)
            {
                var lod = new PieceLod() { Models = models.ToArray(), LodDist = 10000.0f };
                Lods = new[] { lod };

                BoundingBox = new BoundingBox(new Vector3(-1000.0f), new Vector3(1000.0f));
                BoundingSphere = new BoundingSphere(Vector3.Zero, 1000.0f);

                UpdateAllModels();
                UpdateBounds();
            }


        }



        private void RecurseNode(NiNode n, Bone parentBone = null)
        {
            if (n is BSFadeNode bsfn) { }
            else if (n is BSTreeNode bstn) { }
            else if (n is BSLeafAnimNode bsla) { }
            else if (n is BSMasterParticleSystem bsmps) { }
            else if (n is NiBillboardNode nibn) { }
            else if (n is NiSwitchNode) { }
            else if (n is BSValueNode) { }
            else if (n is BSOrderedNode) { }
            else if (n is BSMultiBoundNode) { }
            else if (n is BSBlastNode) { }
            else if (n is BSDamageStage) { }
            else if (n.GetType() != typeof(NiNode))
            { }


            var nodeBone = parentBone;
            var nxmat = n.LocalMatrix;
            var forceCreateBone = (nxmat.IsIdentity == false) || (parentBone == null);//TODO: other conditions?
            if (forceCreateBone || (parentBone != null))
            {
                var pxmat = parentBone?.AbsTransform ?? Matrix4x4.Identity;
                var nrot = Quaternion.CreateFromRotationMatrix((Matrix4x4)n.rotation);
                nodeBone = new Bone();
                nodeBone.Parent = parentBone;
                nodeBone.LocalTransform = nxmat;
                nodeBone.AbsTransform = nxmat * pxmat;
                nodeBone.AnimTransform = nodeBone.AbsTransform;
                nodeBone.AnimTransformInv = Matrix4x4Ext.Invert(nodeBone.AnimTransform);
                nodeBone.Position = n.translation;
                nodeBone.Rotation = nrot;
                nodeBone.Scale = new Vector3(n.scale);
                nodeBone.Index = NodeBones.Count;
                NodeBones.Add(nodeBone);
            }



            if (n.children != null)
            {
                foreach (var child in n.children)
                {
                    if (child == null) continue;
                    var cobj = child.Item;
                    
                    TryCreateMesh(cobj, nodeBone);
                    
                    if (cobj is NiNode cnode)
                    {
                        RecurseNode(cnode, nodeBone);
                    }

                }
            }

        }



        private NiMesh TryCreateMesh(NiAVObject o, Bone parentBone = null)
        {
            var meshBone = parentBone;
            var nxmat = o.LocalMatrix;
            var forceCreateBone = (nxmat.IsIdentity == false);//TODO: other conditions?
            //o.translation = Vector3.Zero;

            if (forceCreateBone)
            {
                var pxmat = parentBone?.AbsTransform ?? Matrix4x4.Identity;
                var nrot = Quaternion.CreateFromRotationMatrix((Matrix4x4)o.rotation);
                meshBone = new Bone();
                meshBone.Parent = parentBone;
                meshBone.LocalTransform = nxmat;
                meshBone.AbsTransform = nxmat * pxmat;
                meshBone.AnimTransform = meshBone.AbsTransform;
                meshBone.AnimTransformInv = Matrix4x4Ext.Invert(meshBone.AnimTransform);
                meshBone.Position = o.translation;
                meshBone.Rotation = nrot;
                meshBone.Scale = new Vector3(o.scale);
                meshBone.Index = NodeBones.Count;
                NodeBones.Add(meshBone);
            }


            NiMesh mesh = null;
            if (o is NiTriShape nits)
            {
                mesh = new NiMesh(nits);
            }
            else if (o is NiTriStrips nitst)
            {
                mesh = new NiMesh(nitst);
            }
            else if (o is BSLODTriShape bslts)
            {
                mesh = new NiMesh(bslts);
            }
            else if (o is BSDynamicTriShape bsdts)
            {
                mesh = new NiMesh(bsdts);
            }
            else if (o is BSTriShape bsts)
            {
                mesh = new NiMesh(bsts);
            }
            else
            { }

            if (mesh != null)
            {
                if ((mesh.VertexData == null) || (mesh.Indices == null))
                {
                    mesh = null;//abort
                }
            }

            if (mesh != null)
            {
                if (mesh.IsEditorMarker)
                {
                    MarkerMeshes.Add(mesh);
                }
                else
                {
                    MainMeshes.Add(mesh);
                }

                mesh.BoneIndex = meshBone?.Index ?? 0;
            }

            return mesh;
        }


    }



    [TC(typeof(EXP))] public class NiModel : Model
    {


    }


    [TC(typeof(EXP))] public class NiMesh : Mesh
    {
        public NiObject NiObject { get; set; }
        public string[] textureSet { get; set; }
        public bool IsEditorMarker { get; set; }

        public NiMesh(NiTriShape triShape)
        {
            if (triShape == null) return;

            SetNiObject(triShape);

            SetBounds(triShape.boundingBox);//is this always all zeroes? NiTriShapeData has a bounding sphere in it

            var tsdata = triShape.data?.Item as NiTriShapeData;
            if (tsdata == null)
            { }

            SetTriShapeData(tsdata, triShape);

            SetupShader(triShape.bsProperties ?? triShape.properties);
        }
        public NiMesh(NiTriStrips triStrips)
        {
            if (triStrips == null) return;

            SetNiObject(triStrips);

            var tsdata = triStrips.data?.Item as NiTriStripsData;
            if (tsdata == null)
            { }

            SetTriStripsData(tsdata, triStrips);

            SetupShader(triStrips.bsProperties ?? triStrips.properties);
        }
        public NiMesh(BSLODTriShape triShape)
        {
            if (triShape == null) return;

            SetNiObject(triShape);

            SetBounds(triShape.boundingBox);//is this always all zeroes? NiTriShapeData has a bounding sphere in it

            var tsdata = triShape.data?.Item as NiTriShapeData;
            if (tsdata == null)
            { }

            SetTriShapeData(tsdata, triShape);

            SetupShader(triShape.bsProperties);
        }
        public NiMesh(BSTriShape triShape)
        {
            if (triShape == null) return;

            SetNiObject(triShape);
            var bs = new BoundingSphere(triShape.boundingSphere.XYZ(), triShape.boundingSphere.W);
            if (bs.Radius <= 0)
            {
                bs.Radius = 100.0f;//need something here!
            }

            var header = NiObject.File.Header;

            if (header.UserVersion == 12)
            {
                if (header.UserVersion2 >= 130) // Fallout 4/Fallout 76
                {
                    VertexLayout = GetEngineLayoutFO4(triShape.vertexDesc);
                }
                else if (header.UserVersion2 == 100) // Skyrim Special Edition
                {
                    VertexLayout = GetEngineLayoutSSE(triShape.vertexDesc);
                }
            }

            if (VertexLayout == null) throw new Exception($"Can't create NiMesh for {header.UserVersion} - {header.UserVersion2}");

            VertexData = triShape.vertexData;
            Indices = triShape.indexData;
            VertexCount = triShape.numVertices;
            VertexStride = VertexLayout.Stride;
            BoundingSphere = bs;
            BoundingBox = new BoundingBox(bs.Center - new Vector3(bs.Radius), bs.Center + new Vector3(bs.Radius));


            var skin = triShape.skin?.Item as NiSkinInstance;
            if (skin != null)
            {
                var partition = skin?.skinPartition?.Item;
                if (partition != null)
                {
                    if (VertexData != null)
                    { }

                    VertexData = partition.vertexData;

                    if ((partition.skinPartitionBlocks != null) && (partition.skinPartitionBlocks.Length > 0))
                    {
                        if (partition.skinPartitionBlocks.Length > 1)
                        { }//TODO!!! need a separate mesh for each skin partition block
                        var blk0 = partition.skinPartitionBlocks[0];

                        Indices = blk0.triangles;
                        VertexCount = blk0.numVertices;

                    }
                    else
                    { }

                }
                else
                { }
            }


            SetupShader(triShape.shaderProperty?.Item);

        }
        public NiMesh(BSDynamicTriShape triShape) //: this((BSTriShape)triShape)
        {
            if (triShape == null) return;

            SetNiObject(triShape);
            ////TODO: investigate vertex stride issues here
            //var layout = GetEngineLayoutSSE(triShape.vertexDesc);

        }


        private void SetNiObject(NiObject o)
        {
            NiObject = o;

            if (o is NiAVObject niav)
            {
                IsEditorMarker = niav.name?.ToLowerInvariant().Contains("editormarker") ?? false;
            }

        }


        private void SetBounds(NiBoundingBox box)
        {
            if (box.translation != Vector3.Zero)
            { }
            if (box.radius != Vector3.Zero)
            { }
        }

        private void SetTriShapeData(NiTriShapeData tsdata, NiGeometry geom)
        {
            if (tsdata == null) return;

            SetGeometryData(tsdata, geom);

            Indices = tsdata.triangles;
            if (Indices == null)
            { }
        }

        private void SetTriStripsData(NiTriStripsData tsdata, NiGeometry geom)
        {
            if (tsdata == null) return;

            SetGeometryData(tsdata, geom);

            if (tsdata.points == null)
            { return; }//what to do here? do we just assume tri strips from vertex order?

            var inds = new List<ushort>();
            foreach (var strip in tsdata.points)//let's just generate indices from the tri strips
            {
                if (strip == null) continue;
                var ntris = strip.Length - 2;
                if (ntris <= 0) continue;
                inds.Add(strip[0]);
                inds.Add(strip[1]);
                inds.Add(strip[2]);
                for (int i = 1; i < ntris; i++)
                {
                    var odd = (i & 1) == 1;
                    inds.Add(strip[i]);
                    inds.Add(strip[i + (odd ? 2 : 1)]);
                    inds.Add(strip[i + (odd ? 1 : 2)]);
                }
            }
            Indices = inds.ToArray();

        }

        private void SetGeometryData(NiGeometryData gdata, NiGeometry geom)
        {
            if (gdata == null) return;

            //concatenate triShape vertex data into single byte array

            VertexLayout = GetEngineLayout(gdata);
            VertexStride = VertexLayout.Stride;
            VertexCount = gdata.numVertices;
            var data = new byte[VertexStride * VertexCount];
            var offset = 0;
            if (gdata.vertices != null)
            {
                BufferUtil.WriteArray(data, offset, gdata.vertices); offset += VertexCount * 12;
            }
            if (gdata.normals != null)
            {
                BufferUtil.WriteArray(data, offset, gdata.normals); offset += VertexCount * 12;
            }
            if (gdata.vertexColors != null)
            {
                BufferUtil.WriteArray(data, offset, gdata.vertexColors); offset += VertexCount * 16;
            }
            if (gdata.uvSets != null)
            {
                for (int i = 0; i < gdata.uvSets.Length; i++)
                {
                    if (gdata.uvSets[i] == null) continue;
                    BufferUtil.WriteArray(data, offset, gdata.uvSets[i]); offset += VertexCount * 8;
                }
            }
            if (gdata.tangents != null)
            {
                BufferUtil.WriteArray(data, offset, gdata.tangents); offset += VertexCount * 12;
            }
            if (gdata.bitangents != null)
            {
                BufferUtil.WriteArray(data, offset, gdata.bitangents); offset += VertexCount * 12;
            }

            if ((gdata.uvSets != null) && (gdata.normals != null) && (gdata.tangents == null))
            {
                //need tangents for this mesh....
                //for oblivion, these are stored in the geometry's extraDataList...
                NiBinaryExtraData tsdata = null;
                if (geom.extraDataList != null)
                {
                    foreach (var edata in geom.extraDataList)
                    {
                        if (edata.Item == null) continue;
                        if (edata.Item is NiBinaryExtraData bdata)
                        {
                            if (bdata.data == null) continue;
                            if (bdata.data.Length != VertexCount * 24)
                            { continue; }
                            if (bdata.name == "Tangent space (binormal & tangent vectors)")
                            {
                                tsdata = bdata;
                                break;
                            }
                        }
                    }
                }
                if (tsdata != null)
                {
                    var bc = VertexCount * 12;
                    Buffer.BlockCopy(tsdata.data, bc, data, offset, bc);
                    offset += bc;
                }
                else
                {
                    //what to do here? maybe tangents aren't needed
                    var t = Vector3.UnitX;
                    for (int i = 0; i < VertexCount; i++)
                    {
                        BufferUtil.WriteStruct(data, offset, ref t);
                        offset += 12;
                    }
                }

            }

            if (offset != data.Length)
            { }

            VertexData = data;


            var bs = new BoundingSphere(gdata.center, gdata.radius);
            if (bs.Radius <= 0)
            {
                bs.Radius = 100.0f;//need something here!
            }
            BoundingSphere = bs;
            BoundingBox = new BoundingBox(bs.Center - new Vector3(bs.Radius), bs.Center + new Vector3(bs.Radius));
        }

        private void SetupShader(NiPtr<NiProperty>[] properties)
        {
            NiProperty shaderprop = null;
            NiMaterialProperty matprop = null;
            NiTexturingProperty texprop = null;
            NiVertexColorProperty vcprop = null;
            if (properties != null)
            {
                foreach (var bsprop in properties)
                {
                    var p = bsprop?.Item;
                    if (p is BSLightingShaderProperty bslsp)
                    {
                        shaderprop = bslsp;
                    }
                    else if (p is BSShaderNoLightingProperty bssnlp)
                    {
                        shaderprop = bssnlp;
                    }
                    else if (p is BSShaderPPLightingProperty bsspplp)
                    {
                        shaderprop = bsspplp;
                    }
                    else if (p is TallGrassShaderProperty tgsp)
                    {
                        shaderprop = tgsp;
                    }
                    else if (p is BSEffectShaderProperty bsesp)
                    {
                        shaderprop = bsesp;
                    }
                    else if (p is BSWaterShaderProperty bswsh)
                    {
                        shaderprop = bswsh;
                    }
                    else if (p is BSSkyShaderProperty bsssh)
                    {
                        shaderprop = bsssh;
                    }
                    else if (p is NiMaterialProperty mp)
                    {
                        matprop = mp;
                    }
                    else if (p is NiTexturingProperty tp)
                    {
                        texprop = tp;
                    }
                    else if (p is NiVertexColorProperty vcp)
                    {
                        vcprop = vcp;
                    }
                }
            }
            if (shaderprop == null)
            { }
            SetupShader(shaderprop);

            if (texprop != null)
            {
                if (texprop.shaderTextures != null)
                { }

                var texs = new List<string>();
                void addtex(TexDesc td)
                {
                    texs.Add(td?.source?.Item?.fileName);
                }
                addtex(texprop.baseTexture);
                addtex(texprop.normalTexture ?? texprop.bumpMapTexture);
                addtex(texprop.glossTexture);
                addtex(texprop.glowTexture);

                if (string.IsNullOrEmpty(texs[1]) && !string.IsNullOrEmpty(texs[0]))
                {
                    texs[1] = texs[0].Replace(".dds", "_n.dds");
                }

                textureSet = texs.ToArray();

                switch (texprop.applyMode)
                {
                    case ApplyMode.APPLY_MODULATE:
                        ShaderBucket = ShaderBucket.Alpha1;//this isn't really ideal, it seems to apply to almost everything in oblivion
                        ShaderState = ShaderState.Alpha;
                        break;
                }

                ShaderInputs.SetFloat(0xDF918855, 2.0f);//"BumpScale"
                ShaderInputs.SetUInt32(0xE0D5A584, 0); //"NormalMapConfig"

            }
            else
            { }

            if (matprop != null)
            {
                if (matprop.alpha != 1.0f)
                {
                    //ShaderInputs.SetFloat(0x4D52C5FF, matprop.alpha); //"AlphaScale"
                    //ShaderBucket = ShaderBucket.Alpha1;
                }
            }
        }
        private void SetupShader(NiProperty sp)
        {

            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderInputs.SetFloat(0xDF918855, 1.5f);//"BumpScale"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetUInt32(0xE0D5A584, 50); //"NormalMapConfig" - swap tangents and bitangents mode
            ShaderInputs.SetUInt32(0x249983FD, 50); //"ParamsMapConfig" - skyrimSE mode
            ShaderInputs.SetUInt32(0x2905BED7, 1); //"ColourTintMode"


            /*
             * from aers re skyrim LOD land meshes and noise:
            #if (defined(WORLD_MAP) || defined(LODLANDNOISE)) && !defined(LODOBJECTS)
                float v_LODBlendFactor = smoothstep(0.4, 1.0, dot(v_Diffuse.xyz, float3(0.550000, 0.550000, 0.550000)));
            #if !defined(WORLD_MAP)
                v_LODBlendFactor = 0.800 * v_LODBlendFactor;
            #endif
            #endif
            #if defined(LODLANDNOISE)
                float2 v_NoiseCoords = v_TexCoords * 3;
                float v_TexNoise = TexLODNoiseSampler.Sample(LODNoiseSampler, v_NoiseCoords.xy).x;
                float v_Noise = lerp(v_TexNoise, 0.370000, v_LODBlendFactor) * 0.833333 + 0.370000;
                v_Diffuse.xyz = v_Diffuse.xyz * v_Noise;
            #endif
             */


            if (sp is BSLightingShaderProperty bslsh)
            {
                textureSet = bslsh.textureSet?.Item?.textures;
                if (textureSet == null)
                { }


                var sf1 = bslsh.shaderFlags1;
                var sf2 = bslsh.shaderFlags2;
                if ((sf1 & SkyrimShaderPropertyFlags1.SLSF1_DECAL) != 0)
                {
                    ShaderBucket = ShaderBucket.Decal1;
                    ShaderState = ShaderState.Decal;
                }
                if ((sf1 & SkyrimShaderPropertyFlags1.SLSF1_DYNAMIC_DECAL) != 0)
                {
                    ShaderBucket = ShaderBucket.Decal1;
                    ShaderState = ShaderState.Decal;
                }
                //if ((sf1 & SkyrimShaderPropertyFlags1.SLSF1_VERTEX_ALPHA) != 0)
                //{
                //    ShaderBucket = ShaderBucket.Decal;
                //}
                if ((sf2 & SkyrimShaderPropertyFlags2.SLSF2_DOUBLE_SIDED) != 0)
                {
                    ShaderBucket = ShaderBucket.Alpha1;
                    ShaderState = ShaderState.Alpha;//TODO: use SolidDS?
                }
                if ((sf2 & SkyrimShaderPropertyFlags2.SLSF2_LOD_LANDSCAPE) != 0)
                {
                    ShaderInputs.SetFloat(0x4D52C5FF, 0.0f);//"AlphaScale"
                }
                if ((sf2 & SkyrimShaderPropertyFlags2.SLSF2_LOD_OBJECTS) != 0)
                {
                    ShaderInputs.SetUInt32(0x249983FD, 51); //"ParamsMapConfig" - skyrimSE terrain LODs mode
                }




                switch (bslsh.skyrimShaderType)
                {
                    case ShaderType.DEFAULT:
                    case ShaderType.ENVIRONMENT_MAP:
                    case ShaderType.GLOW_SHADER:
                    case ShaderType.EYE_ENVMAP:
                    case ShaderType.SKIN_TINT:
                    case ShaderType.MULTILAYER_PARALLAX:
                    case ShaderType.SPARKLE_SNOW:
                    case ShaderType.HAIR_TINT:
                    case ShaderType.HEIGHTMAP:
                        break;
                    case ShaderType.WORLDMAP4:
                        ShaderInputs.SetUInt32(0x249983FD, 51); //"ParamsMapConfig" - skyrimSE terrain LODs mode
                        ShaderInputs.SetUInt32(0xE0D5A584, 2); //"NormalMapConfig" - direct normalmap output mode 2
                        break;
                    default:
                        break;
                }

            }
            else if (sp is BSShaderPPLightingProperty bsspplp)
            {
                textureSet = bsspplp.textureSet?.Item?.textures;
                if (textureSet == null)
                { }
            }
            else if (sp is BSShaderNoLightingProperty bssnlp)
            {
                textureSet = new string[3];
                textureSet[0] = bssnlp.rootMaterialName;
            }
            else if (sp is TallGrassShaderProperty tgsp)
            {
                textureSet = new string[3];
                textureSet[0] = tgsp.fileName;
            }
            else if (sp is BSEffectShaderProperty bsesh)
            {
                SetCoreShader<CloudShader>(ShaderBucket.CloudAndFog);
                ShaderInputs = Shader.CreateShaderInputs();
                ShaderInputs.SetUInt32(0x513B8AD8, 1); //"DoubleSided"


                textureSet = new string[3];
                textureSet[0] = string.IsNullOrEmpty(bsesh.sourceTexture) ? bsesh.greyscaleTexture : bsesh.sourceTexture;
                textureSet[2] = bsesh.greyscaleTexture;
            }
            else if (sp is BSWaterShaderProperty bswsh)
            {
                //TODO: water shader
            }
            else if (sp is BSSkyShaderProperty bsssh)
            {
                textureSet = new string[3];
                textureSet[0] = bsssh.sourceTexture;
            }
            else if (sp != null)
            { }
            else
            { }




        }



        private VertexLayout GetEngineLayoutSSE(BSVertexDesc desc)
        {
            ulong formats = 0;
            ulong semantics = 0;
            int offset = 0;
            void addElement(VertexElementFormat f, char s)
            {
                var si = VertexLayout.GetSemanticIndex(s);
                formats += (((ulong)f) & 0xF) << offset;
                semantics += (((ulong)si) & 0x7) << offset;
                offset += 4;
            }
            if (desc.IsFullPrecision) addElement(VertexElementFormat.Float4, 'P');
            if (desc.HasPosition) addElement(VertexElementFormat.Float4, 'P');
            if (desc.HasTexcoord0) addElement(VertexElementFormat.Half2, 'T');
            if (desc.HasTexcoord1) addElement(VertexElementFormat.Half2, 'T');
            if (desc.HasNormals) addElement(VertexElementFormat.Colour, 'N');
            if (desc.HasTangents) addElement(VertexElementFormat.Colour, 'X');
            if (desc.HasColours) addElement(VertexElementFormat.Colour, 'C');
            if (desc.HasBoneWeights) addElement(VertexElementFormat.Half4, 'W');
            if (desc.HasBoneWeights) addElement(VertexElementFormat.UByte4, 'I');

            var layout = new VertexLayout(formats, semantics);

            if (layout.Stride != desc.Stride)
            { }

            return layout;
        }

        private VertexLayout GetEngineLayoutFO4(BSVertexDesc desc)
        {
            ulong formats = 0;
            ulong semantics = 0;
            int offset = 0;
            void addElement(VertexElementFormat f, char s)
            {
                var si = VertexLayout.GetSemanticIndex(s);
                formats += (((ulong)f) & 0xF) << offset;
                semantics += (((ulong)si) & 0x7) << offset;
                offset += 4;
            }
            if (desc.HasPosition && desc.IsFullPrecision) addElement(VertexElementFormat.Float4, 'P');
            if (desc.HasPosition && !desc.IsFullPrecision) addElement(VertexElementFormat.Half4, 'P');
            if (desc.HasTexcoord0) addElement(VertexElementFormat.Half2, 'T');
            if (desc.HasTexcoord1) addElement(VertexElementFormat.Half2, 'T');
            if (desc.HasNormals) addElement(VertexElementFormat.Colour, 'N');
            if (desc.HasTangents) addElement(VertexElementFormat.Colour, 'X');
            if (desc.HasColours) addElement(VertexElementFormat.Colour, 'C');
            if (desc.HasBoneWeights) addElement(VertexElementFormat.Half4, 'W');
            if (desc.HasBoneWeights) addElement(VertexElementFormat.UByte4, 'I');
            if (desc.HasEyeData) addElement(VertexElementFormat.Float, 'E');

            var layout = new VertexLayout(formats, semantics);

            if (layout.Stride != desc.Stride)
            { }

            return layout;
        }


        private VertexLayout GetEngineLayout(NiGeometryData data)
        {
            ulong formats = 0;
            ulong semantics = 0;
            int offset = 0;
            void addElement(VertexElementFormat f, char s)
            {
                var si = VertexLayout.GetSemanticIndex(s);
                formats += (((ulong)f) & 0xF) << offset;
                semantics += (((ulong)si) & 0x7) << offset;
                offset += 4;
            }

            if (data.vertices != null) addElement(VertexElementFormat.Float3, 'P');
            if (data.normals != null) addElement(VertexElementFormat.Float3, 'N');
            if (data.vertexColors != null) addElement(VertexElementFormat.Float4, 'C');
            if (data.uvSets != null)
            {
                for (int i = 0; i < data.uvSets.Length; i++)
                {
                    if (data.uvSets[i] == null) continue;
                    addElement(VertexElementFormat.Float2, 'T');
                }
            }
            if (data.tangents != null) addElement(VertexElementFormat.Float3, 'X');
            if (data.bitangents != null) addElement(VertexElementFormat.Float3, 'Y');

            if ((data.uvSets != null) && (data.normals != null) && (data.tangents == null))
            {
                addElement(VertexElementFormat.Float3, 'X');//need tangents also for this mesh..!
            }

            var layout = new VertexLayout(formats, semantics);
            layout.NonInterleaved = true;

            //if (layout.Stride != desc.Stride)
            //{ }

            return layout;
        }

    }



}
