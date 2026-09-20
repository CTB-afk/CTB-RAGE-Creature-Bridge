using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.CP77.W2RC
{
    [TC(typeof(EXP))] public class W2RCPiece : Piece
    {
        public W2RCFile File { get; set; }
        public DataBag2 CMesh { get; set; }
        public W2RCMeshChunk[] Chunks { get; set; }

        public W2RCPiece(DataBag2 cmesh, W2RCFile file)
        {
            File = file;
            CMesh = cmesh;
            if (cmesh == null) return;

            var boundingBox = GetBoundingBox4(cmesh, 0x9C727D67); //"boundingBox"
            BoundingBox = boundingBox.ToBoundingBox();
            BoundingSphere = new BoundingSphere(BoundingBox.Center, (BoundingBox.Maximum - BoundingBox.Minimum).Length() * 0.5f);

            var renderResourceBlob = cmesh.GetBag(0xEB821FEF); //"renderResourceBlob"
            if (renderResourceBlob == null) return; //TODO: handle CMesh without render resource, eg occlusion meshes

            //var lodLevelInfo = cmesh.GetEmbeddedArray<float>(0x875BFE9F);// "lodLevelInfo"  -is this always same as renderLODs?

            var header = renderResourceBlob.GetBag(0xC52E37FF); //"header"
            if (header == null) return;//there really should always be a header..

            var renderLODs = header.GetEmbeddedArray<float>(0x3E3BC000);// "renderLODs"
            if (renderLODs == null) return;//always should be something here...

            var renderChunks = header.GetEmbeddedArray<byte>(0xD6D77F90); //"renderChunks"
            if (renderChunks != null) { } //TODO: in a couple of cases, we get this instead of renderChunkInfos (eg. shop_e_aa)
            var renderChunkInfos = header.GetArray<DataBag2>(0xCE2274C6); //"renderChunkInfos"
            if (renderChunkInfos == null) return; //see above

            var topology = header.GetArray<DataBag2>(0x12FF2363); //"topology"
            if (topology == null) { }

            var quantizationScale = GetVector4(header, 0x241D7133); //"quantizationScale"
            var quantizationOffset = GetVector4(header, 0xACA446CF); //"quantizationOffset"
            var vertexBufferSize = header.GetUInt32(0x3F801105); //"vertexBufferSize"
            var indexBufferSize = header.GetUInt32(0xB4981D73); //"indexBufferSize"
            var indexBufferOffset = header.GetUInt32(0x6DADEF66); //"indexBufferOffset"

            var renderBuffer = renderResourceBlob.GetBag(0x853C086B); //"renderBuffer"
            if (renderBuffer == null) return;
            var renderBufferData = renderBuffer.Data;
            if (renderBufferData == null) return;
            var renderBufferDataOffset = renderBuffer.GetOffset(0x5EB5E655); //"data"

            var lodmeshes = new List<Mesh>[renderLODs.Length];
            Chunks = new W2RCMeshChunk[renderChunkInfos.Length];
            for (int i = 0; i < renderChunkInfos.Length; i++)
            {
                var rendChunk = renderChunkInfos[i];
                if (rendChunk == null) continue;

                var chunkVertices = rendChunk.GetBag(0x72BEE4A5); //"chunkVertices"
                var chunkIndices = rendChunk.GetBag(0xAE91B45B); //"chunkIndices"
                var numVertices = rendChunk.GetUInt16(0x41C6114C); //"numVertices"
                var numIndices = rendChunk.GetUInt32(0xF2F5FD9); //"numIndices"
                var vertexFactory = rendChunk.GetUInt8(0x4EDC892C); //"vertexFactory"
                var baseRenderMask = rendChunk.GetUInt16(0xFD759361); //"baseRenderMask"
                var mergedRenderMask = rendChunk.GetUInt16(0x89C4E3A9); //"mergedRenderMask"
                var renderMask = rendChunk.GetString(0xF105379A); //"renderMask"
                var lodMask = rendChunk.GetUInt8(0x6C56594C); //"lodMask"

                if (chunkVertices == null) continue;
                if (chunkIndices == null) continue;

                var teOffset = chunkIndices.GetUInt32(0x6001B681); //"teOffset"
                var pe = chunkIndices.GetString(0x70015DBE); //"pe"
                if (pe != "IBCT_IndexUShort") continue;//TODO: handle other index types?

                var byteOffsets = chunkVertices.GetEmbeddedArray<uint>(0x3D1C423A); //"byteOffsets"
                if (byteOffsets == null) continue;

                var vertexLayout = chunkVertices.GetBag(0xEB7211BB); //"vertexLayout"
                if (vertexLayout == null) continue;

                var elements = vertexLayout.GetArray<DataBag2>(0x7E5D1612); //"elements"
                if (elements == null) continue;

                var slotStrides = vertexLayout.GetEmbeddedArray<byte>(0x1B2A6607); //"slotStrides"
                if (slotStrides == null) continue;

                var slotMask = vertexLayout.GetUInt32(0x6A8D9A34); //"slotMask"
                var hash = vertexLayout.GetUInt32(0x3E818018); //"hash"


                ulong formats = 0;
                ulong semantics = 0;
                ulong usageInds = 0;
                ulong streamInds = 0;
                ulong streamOffs = 0;
                ulong streamCounts = 0;
                int eidx = 0;
                bool unpackPositions = false;
                bool gpuUnpackPositions = false;
                for (int e = 0; e < elements.Length; e++)
                {
                    var element = elements[e];
                    if (element == null) continue;

                    var type = element.GetString(0x3165B05D); //"type"
                    var usage = element.GetString(0xC30B87F0); //"usage"
                    var usageIndex = element.GetUInt8(0x3018A9DA); //"usageIndex"
                    var streamIndex = element.GetUInt8(0x00A4941E); //"streamIndex"
                    var streamType = element.GetString(0xE2E805AA); //"streamType"

                    switch (streamType)
                    {
                        case null:
                        case "ST_PerInstance":
                        case "ST_Invalid":
                            break;
                        default:
                            break;
                    }

                    var efmt = GetEngineElementFormat(type);
                    var esem = GetEngineSemanticIndex(usage);

                    if (esem == 255) continue;
                    if (usageIndex > 0) continue;//TODO: handle overloaded semantics
                    if (streamType != null) continue;//only include default elements (not instance buffer etc), maybe a better way to determine this
                    if (efmt == VertexElementFormat.None) continue;//only add elements with a currently handled type

                    var srcfmt = efmt;
                    if (usage == "PS_Position")//unpack position shorts into floats.
                    {
                        if (efmt == VertexElementFormat.Short4N)
                        {
                            //unpackPositions = true;
                            gpuUnpackPositions = true;
                        }
                        //else
                        //{ }//no hits here.. all positions seem to be Short4N
                        //efmt = VertexElementFormat.Float4;
                    }

                    var s4 = streamIndex * 4;
                    var streamOff = (byte)((streamCounts >> s4) & 0xF);
                    var esize = VertexElementFormats.GetSizeInBytes(srcfmt);
                    streamCounts += (((ulong)(esize / 4)) << s4);
                    if (streamOff > 4)
                    { }

                    var i4 = eidx * 4;
                    formats += (((ulong)efmt) << i4);
                    semantics += (((ulong)esem) << i4);
                    usageInds += (((ulong)usageIndex) << i4);
                    streamInds += (((ulong)streamIndex) << i4);
                    streamOffs += (((ulong)streamOff) << i4);
                    eidx++;
                }

                var vl = new VertexLayout(formats, semantics);
                vl.NonInterleaved = true;

                var vstride = vl.Stride;
                var vdatalen = vstride * numVertices;
                var vdata = new byte[vdatalen];
                var dstOff = 0;
                var qScale = quantizationScale / short.MaxValue;
                for (int e = 0; e < 16; e++)//this is all really unfortunate, perhaps upgrade engine VertexLayout to support arbitrary offsets and strides...
                {
                    var e4 = e * 4;
                    var fmt = (VertexElementFormat)((formats >> e4) & 0xF);
                    if (fmt == VertexElementFormat.None) break;
                    var sid = (byte)((streamInds) >> e4) & 0xF;
                    var siz = VertexElementFormats.GetSizeInBytes(fmt);
                    var byteSiz = siz * numVertices;
                    var byteOff = (sid < byteOffsets.Length) ? (int)byteOffsets[sid] : 0;
                    var slotStr = (sid < slotStrides.Length) ? (int)slotStrides[sid] : 0;
                    var srcOff = byteOff + renderBufferDataOffset;
                    var strOff = (byte)(((streamOffs) >> e4) & 0xF) * 4;
                    var sem = (byte)((semantics >> e4) & 0xF);
                    if (unpackPositions && (sem == 0))//unpack position shorts into floats.
                    {
                        for (int v = 0; v < numVertices; v++)
                        {
                            var soff = srcOff + v * slotStr + strOff;
                            var doff = dstOff + v * siz;
                            var vec = new Vector4();
                            vec.X = BufferUtil.ReadShort(renderBufferData, soff);
                            vec.Y = BufferUtil.ReadShort(renderBufferData, soff + 2);
                            vec.Z = BufferUtil.ReadShort(renderBufferData, soff + 4);
                            vec.W = BufferUtil.ReadShort(renderBufferData, soff + 6);
                            var vpos = vec * qScale + quantizationOffset;
                            BufferUtil.WriteStruct(vdata, doff, ref vpos);
                        }
                    }
                    else if ((slotStr != siz) || (strOff != 0))
                    {
                        for (int v = 0; v < numVertices; v++)
                        {
                            var soff = srcOff + v * slotStr + strOff;
                            var doff = dstOff + v * siz;
                            Buffer.BlockCopy(renderBufferData, soff, vdata, doff, siz);
                        }
                    }
                    else
                    {
                        Buffer.BlockCopy(renderBufferData, srcOff, vdata, dstOff, byteSiz);
                    }

                    if (((semantics >> e4) & 0xF) == 4)//"COLOUR" semantic = 4
                    {
                        var be = dstOff + byteSiz;
                        for (int v = 0; v < numVertices; v++)
                        {
                            var o = dstOff + v * siz;
                            var cv = BufferUtil.ReadUint(vdata, o);
                            if ((cv == 0) || (cv == 0xFF000000))//set any colours that are black to white.... just so we can see them
                            {
                                BufferUtil.WriteUint(vdata, o, 0xFFFFFFFF);
                            }
                        }
                    }

                    dstOff += byteSiz;
                }
                if (dstOff != vdatalen)
                { }//something went wrong..?


                var idata = new ushort[numIndices];
                var idsrcOff = (int)teOffset + (int)indexBufferOffset + renderBufferDataOffset;
                Buffer.BlockCopy(renderBufferData, idsrcOff, idata, 0, (int)numIndices * 2);

                var vxform = new Matrix3x4();
                vxform.Scale = quantizationScale.XYZ();
                vxform.Translation = quantizationOffset.XYZ();

                var mesh = new W2RCMeshChunk();
                mesh.VertexData = (vdata.Length > 0) ? vdata : null;
                mesh.VertexStride = vstride;
                mesh.VertexCount = numVertices;
                mesh.VertexLayout = vl;
                mesh.Indices = idata;
                mesh.BoundingBox = BoundingBox;
                mesh.BoundingSphere = BoundingSphere;
                mesh.MeshTransformMode = gpuUnpackPositions ? 1u : 0u;
                mesh.MeshTransform = vxform;

                Chunks[i] = mesh;

                for (int l = 0; l < renderLODs.Length; l++)
                {
                    if ((lodMask & (1 << l)) != 0)
                    {
                        var lodlist = lodmeshes[l];
                        if (lodlist == null)
                        {
                            lodlist = new List<Mesh>();
                            lodmeshes[l] = lodlist;
                        }
                        lodlist.Add(mesh);
                    }
                }
            }

            var lods = new PieceLod[renderLODs.Length];
            for (int l = 0; l < renderLODs.Length; l++)
            {
                var mlist = lodmeshes[l];
                if (mlist == null) continue;
                var rlid = l + 1;
                var plod = new PieceLod();
                var mlod = new Model(mlist.ToArray());
                plod.Models = new[] { mlod };
                plod.LodDist = (rlid < renderLODs.Length) ? renderLODs[rlid] : renderLODs[renderLODs.Length - 1] * 10.0f;
                lods[l] = plod;
            }
            Lods = lods;

            var materialEntries = cmesh.GetArray<DataBag2>(0xA0781173); //"materialEntries"
            if (materialEntries == null) { }
            var localMaterialBuffer = cmesh.GetBag(0xEBD0C1AD); //"localMaterialBuffer"
            if (localMaterialBuffer == null) { }
            var preloadLocalMaterialInstances = cmesh.GetArray<DataBag2>(0x1E5F8AFB); //"preloadLocalMaterialInstances"
            if (preloadLocalMaterialInstances == null) { }
            var inplaceResources = cmesh.GetArray<string>(0xAF72742); //"inplaceResources"
            if (inplaceResources == null) { }
            var appearances = cmesh.GetArray<DataBag2>(0x7271F76B); //"appearances"
            if (appearances == null) { }


            UpdateAllModels();
        }


        public static Vector4 GetVector4(DataBag2 bag, JenkHash f)
        {
            var v = bag.GetBag(f);
            if (v == null) return Vector4.Zero;
            Vector4 r;
            r.X = v.GetFloat(0x4AA61533); //"X"
            r.Y = v.GetFloat(0x38CF7186); //"Y"
            r.Z = v.GetFloat(0x6E30DC48); //"Z"
            r.W = v.GetFloat(0x11F523D2); //"W"
            return r;
        }
        public static BoundingBox4 GetBoundingBox4(DataBag2 bag, JenkHash f)
        {
            var b = bag.GetBag(f);
            if (b == null) return new BoundingBox4();
            var r = new BoundingBox4();
            r.Min = GetVector4(b, 0xC830DB8C); //"Min"
            r.Max = GetVector4(b, 0x1489A048); //"Max"
            return r;
        }

        private VertexElementFormat GetEngineElementFormat(string type)
        {
            switch (type)
            {
                case "PT_Short4N": return VertexElementFormat.Short4N;
                case "PT_Float16_2": return VertexElementFormat.Half2;
                case "PT_Float16_4": return VertexElementFormat.Half4;
                case "PT_Dec4": return VertexElementFormat.Dec3N;
                case "PT_Color": return VertexElementFormat.Colour;
                case "PT_UShort2": return VertexElementFormat.UShort2;
                case "PT_Float4": return VertexElementFormat.Float4;
                case "PT_UByte4": return VertexElementFormat.UByte4;
                case "PT_UByte4N": return VertexElementFormat.Colour;
                case "PT_UInt4"://TODO
                case "PT_UInt1"://TODO
                case "PT_Invalid":
                case null:
                    return VertexElementFormat.None;
                default:
                    return VertexElementFormat.None;
            }
        }
        private byte GetEngineSemanticIndex(string usage)
        {
            switch (usage)
            {
                case "PS_Position": return 0; //"POSITION",
                case "PS_TexCoord": return 5; //"TEXCOORD"
                case "PS_Normal": return 3; //"NORMAL"
                case "PS_Tangent": return 6; //"TANGENT"
                case "PS_Color": return 4; //"COLOR"
                case "PS_SkinIndices": return 2; //"BLENDINDICES"
                case "PS_SkinWeights": return 1; //"BLENDWEIGHTS"
                case "PS_DestructionIndices": //TODO return 2; //"BLENDINDICES"
                case "PS_MultilayerPaint"://TODO
                case "PS_InstanceTransform"://TODO
                case "PS_InstanceSkinningData"://TODO
                case "PS_BoneIndex"://TODO
                case "PS_ExtraData"://TODO
                case "PS_VehicleDmgNormal"://TODO
                case "PS_VehicleDmgPosition"://TODO
                case "PS_LightBlockerIntensity"://TODO
                case "PS_Invalid":
                    return 255; //"TEXCOORD"
                default:
                    return 255; //"TEXCOORD"
            }
        }






        public void LoadMaterials(Func<string, Texture> getTex, Func<string, W2RCFile> getMat)
        {
            var chunks = Chunks;
            if (chunks == null) return;

            var cmesh = CMesh;
            if (cmesh == null) return;

            var materialEntries = cmesh.GetArray<DataBag2>(0xA0781173); //"materialEntries" - always has value
            if (materialEntries == null) return;
            var localMaterialBuffer = cmesh.GetBag(0xEBD0C1AD); //"localMaterialBuffer"
            var preloadLocalMaterialInstances = cmesh.GetArray<DataBag2>(0x1E5F8AFB); //"preloadLocalMaterialInstances"
            var preloadExternalMaterials = cmesh.GetArray<string>(0x00032C33);//"preloadExternalMaterials"
            var inplaceResources = cmesh.GetArray<string>(0xAF72742); //"inplaceResources"
            var appearances = cmesh.GetArray<DataBag2>(0x7271F76B); //"appearances" - always has value
            if (appearances == null) return;

            DataBag2[] localMaterials = null;
            if (localMaterialBuffer != null)
            {
                var rawData = localMaterialBuffer.GetBag(0x6608400F);//"rawData"
                if (rawData != null)
                {
                    localMaterials = rawData.GetArray<DataBag2>(0x5EB5E655);//"data"
                }
            }


            var matinds = new Dictionary<string, ushort>();
            for (int i = 0; i < materialEntries.Length; i++)
            {
                var materialEntry = materialEntries[i];
                if (materialEntry == null) continue;
                var name = materialEntry.GetString(0xE6E17F14);//"name"
                var index = materialEntry.GetUInt16(0x91501139);//"index"
                var isLocalInstance = materialEntry.GetBoolean(0x7B081443);//"isLocalInstance"
                if (name != null)
                {
                    matinds[name] = index;
                }
                else
                { }
                if (isLocalInstance)
                {
                }
            }



            var app0 = (appearances.Length > 0) ? appearances[0] : null;//TODO: select other appearances?
            if (app0 == null) return;
            var chunkMaterials = app0.GetArray<string>(0xBB423731);//"chunkMaterials"
            if (chunkMaterials == null) return;
            if (chunkMaterials.Length < chunks.Length) return;
            for (int i = 0; i < chunks.Length; i++)
            {
                var mesh = chunks[i];
                var chunkMaterial = chunkMaterials[i];
                mesh.MaterialId = chunkMaterial;
                //need to get the materialEntry for this chunkMaterial,
                //and use its index into the preloadLocalMaterialInstances or localMaterials..
                //or? (if not local) how to know which material to use? lookup by short name?
                if (matinds.TryGetValue(chunkMaterial, out var matind) == false)
                { }

                DataBag2 material = null;
                DataBag2 materialLoc = null;
                DataBag2 materialPre = null;
                TexturePack materialPreTex = null;

                if ((localMaterials != null) && (matind < localMaterials.Length))
                {
                    material = localMaterials[matind];
                }
                if ((preloadLocalMaterialInstances != null) && (matind < preloadLocalMaterialInstances.Length))
                {
                    materialLoc = preloadLocalMaterialInstances[matind];
                }
                if ((preloadExternalMaterials != null) && (matind < preloadExternalMaterials.Length))
                {
                    var matname = preloadExternalMaterials[matind];
                    var materialPreFile = getMat(matname);
                    materialPre = materialPreFile?.Bag;
                    materialPreTex = materialPreFile?.TexturePack;
                }

                if (material == null) material = materialLoc;
                if (material == null) material = materialPre;

                var matPreTexDict = materialPreTex?.Textures;

                Texture getTex2(string texid)
                {
                    if (matPreTexDict != null)
                    {
                        if (matPreTexDict.TryGetValue(texid, out var tex))
                        {
                            return tex;
                        }
                    }
                    return getTex(texid);
                }


                mesh.Material = material;

                string albedostr = null;
                string normalstr = null;
                Texture albedotex = null;
                Texture normaltex = null;
                Texture paramstex = null;
                while (material != null)
                {
                    try
                    {
                        var values = material.GetBag(0x33429E55);//"values"
                        if (values != null)
                        {
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0xEAD733FC);//"Albedo"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0xE33C9042);//"DiffuseTexture"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x511F27E3);//"Diffuse"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x53213490);//"DiffuseMap"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0xE49C659B);//"BaseColor"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x4BF11F17);//"MaskTexture"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x1874320A);//"ParalaxTexture"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0xB48260AF);//"Emissive"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x9CFF2FC4);//"AdTexture"
                            }
                            if (string.IsNullOrEmpty(albedostr))
                            {
                                albedostr = values.GetString(0x283983);//"vertex_paint_tex"
                            }
                            if (string.IsNullOrEmpty(normalstr))
                            {
                                normalstr = values.GetString(0xD689B17F);//"Normal"
                            }
                            if (string.IsNullOrEmpty(normalstr))
                            {
                                normalstr = values.GetString(0x7C545BC0);//"GlobalNormal""
                            }
                            if (string.IsNullOrEmpty(normalstr))
                            {
                                normalstr = values.GetString(0x90E51D49);//"Flow"
                            }
                        }
                        var baseMaterial = material.GetString(0xDF73A2B1); //"baseMaterial"
                        var baseMatFile = getMat(baseMaterial);
                        material = baseMatFile?.Bag;
                        if (!string.IsNullOrEmpty(baseMaterial))
                        {
                            mesh.BaseMaterialId = baseMaterial;
                            mesh.BaseMaterial = material;
                        }
                        if ((matPreTexDict == null) && (baseMatFile != null))
                        {
                            matPreTexDict = baseMatFile.TexturePack?.Textures;
                        }
                    }
                    catch
                    { break; }
                }

                if (!string.IsNullOrEmpty(albedostr) && (albedotex == null))
                {
                    albedotex = getTex2(albedostr);
                }
                if (!string.IsNullOrEmpty(normalstr) && (normaltex == null))
                {
                    normaltex = getTex2(normalstr);
                }


                var chunktexs = mesh.Textures;
                if (chunktexs == null)
                {
                    chunktexs = new Texture[3];
                    mesh.Textures = chunktexs;
                }
                chunktexs[0] = albedotex;
                chunktexs[1] = normaltex;
                chunktexs[2] = paramstex;

                mesh.SetupShader();
            }

        }



    }

    [TC(typeof(EXP))] public class W2RCMeshChunk : Mesh
    {
        public string BaseMaterialId { get; set; }
        public DataBag2 BaseMaterial { get; set; }
        public string MaterialId { get; set; }
        public DataBag2 Material { get; set; }
        public string UsedMaterialId { get; set; }


        private void FindUsedMaterialId()
        {
            var matid = BaseMaterialId;
            if (BaseMaterial != null)
            {
                var name = BaseMaterial.GetString(0xE6E17F14);//"name"
                if (!string.IsNullOrEmpty(name))
                {
                    matid = name;
                }
            }
            if (string.IsNullOrEmpty(matid) && (Material != null))
            {
                var name = Material.GetString(0xE6E17F14);//"name"
                if (!string.IsNullOrEmpty(name))
                {
                    matid = name;
                }
            }
            if (string.IsNullOrEmpty(matid))
            {
                matid = MaterialId;
            }
            UsedMaterialId = matid;
        }

        public void SetupShader()
        {
            FindUsedMaterialId();

            var values = Material?.GetBag(0x33429E55);//"values"
            var alpha = false;
            var alpha1 = false;
            var decal = false;
            var terrain = false;

            switch (UsedMaterialId)
            {
                case "metal_base":
                case "metal_base_ui":
                case "metal_base_det":
                case "metal_base_det_dithered":
                case "metal_base_dithered":
                case "metal_base_proxy":
                case "metal_base_trafficlight_proxy":
                case "metal_base_animated_uv":
                case "metal_base_gradientmap_recolor":
                case "metal_base_vertexcolored":
                case "metal_base_parallax":
                case "metal_base_scrolling":
                    break;
                case "multilayered":
                    break;
                case "multilayered_terrain":
                    terrain = true;
                    break;
                case "ver_skinned_mov"://used by trees
                case "speedtree_3d_v8_twosided":
                case "speedtree_3d_v8_seams":
                    alpha = true;
                    break;
                case "speedtree_3d_v8_billboard":
                case "speedtree_3d_v8_onesided":
                    alpha1 = true;
                    break;
                case "window_parallax_interior":
                case "window_parallax_interior_proxy":
                case "window_very_long_distance":
                    break;
                case "glass":
                case "glass_onesided":
                case "glass_deferred":
                case "glass_window_rain":
                case "glass_cracked_edge":
                case "frosted_glass":
                    break;
                case "mesh_decal":
                case "mesh_decal_parallax":
                case "mesh_decal_emissive":
                case "mesh_decal_gradientmap_recolor":
                case "mesh_decal_gradientmap_recolor_emissive":
                    decal = true;
                    break;
                case "neon_tubes":
                case "neon_parallax":
                case "parallaxscreen":
                case "parallaxscreen_transparent":
                case "television_ad":
                case "proxy_ad":
                case "signages":
                case "light_gradients":
                case "lights_interactive":
                case "emissive_control":
                case "vehicle_glass":
                case "vehicle_glass_onesided":
                case "vehicle_glass_proxy":
                case "vehicle_lights":
                case "vehicle_lights_proxy":
                case "vehicle_destr_blendshape":
                case "vehicle_mesh_decal":
                case "global_water_patch":
                case "hologram":
                case "hologram_two_sided":
                case "particles_hologram":
                case "particles_generic_expanded":
                case "device_diode":
                case "device_diode_multi_state":
                case "diode_pavements":
                case "diode_pavements_ui":
                case "fillable_fluid":
                case "fillable_fluid_vertex":
                case "water_test":
                case "mirror":
                case "cable":
                case "cable_strip":
                case "pbr_layer":
                case "rift_noise":
                case "alt_halo":
                case "invisible":
                case "starfield":
                case "earth_globe":
                case "earth_globe_lights":
                case "fake_occluder":
                case "q116_mikoshi_floor":
                case "ml_int_common_a_floor_glass_a":
                case "base\\materials\\q116_mikoshi_walls.mt":
                case "base\\materials\\metal_base_det_vc.mt":
                case "base\\environment\\decoration\\garbage\\trash\\street_trash\\street_trash.mi":
                    break;
                default:
                    break;
            }



            var b = Core.Shaders.ShaderBucket.Solid;
            var s = Core.Shaders.ShaderState.SolidB;
            if (alpha) { b = Core.Shaders.ShaderBucket.Alpha1; s = Core.Shaders.ShaderState.Alpha; }
            if (alpha1) { b = Core.Shaders.ShaderBucket.Alpha1; s = Core.Shaders.ShaderState.AlphaB; }
            if (decal) { b = Core.Shaders.ShaderBucket.Decal1; s = Core.Shaders.ShaderState.DecalB; }


            SetDefaultShader();
            ShaderInputs = Shader.CreateShaderInputs();
            ShaderBucket = b;
            ShaderState = s;
            ShaderInputs.SetUInt32(0x14AB52EB, MeshTransformMode);//"MeshTransformMode"
            ShaderInputs.SetFloat3x4(0x467A3F64, MeshTransform);//"MeshTransform"
            ShaderInputs.SetFloat(0xDF918855, 1.0f);//"BumpScale"
            ShaderInputs.SetFloat(0x4D52C5FF, 1.0f); //"AlphaScale"
            ShaderInputs.SetUInt32(0xE0D5A584, 0); //"NormalMapConfig"
            ShaderInputs.SetUInt32(0x249983FD, 0); //"ParamsMapConfig"
            ShaderInputs.SetFloat4(0x5C3AB6E9, Vector4.One);//"DecalMasks"
            ShaderInputs.SetFloat4(0xB98C0F8D, Vector4.One);//"ParamsMasks"

            if (terrain)
            {
                var meshUVScaleOffset = new Vector4(0.5f);
                if (values != null)
                {
                    var UVGenScaleOffset = W2RCPiece.GetVector4(values, 0xC9CE3344);//"UVGenScaleOffset"
                    if (UVGenScaleOffset != Vector4.Zero)
                    {
                        var sca = MeshTransform.Scale;// PositionScale;
                        var tra = MeshTransform.Translation;// PositionTranslation;
                        meshUVScaleOffset.X = sca.X * UVGenScaleOffset.X;
                        meshUVScaleOffset.Y = sca.Y * UVGenScaleOffset.Y;
                        meshUVScaleOffset.Z = tra.X * UVGenScaleOffset.X + UVGenScaleOffset.Z;
                        meshUVScaleOffset.W = tra.Y * UVGenScaleOffset.Y + UVGenScaleOffset.W;
                    }
                }

                ShaderInputs.SetUInt32(0x01C01210, 2); //"MeshUVMode" - position input and MeshUVScaleOffset mode
                ShaderInputs.SetFloat4(0x9DBE8E24, meshUVScaleOffset);//"MeshUVScaleOffset"
                ShaderInputs.SetUInt32(0xE0D5A584, 7701); //"NormalMapConfig" - cyberpunk terrain mode
                //ShaderInputs.SetUInt32(0x249983FD, 0); //"ParamsMapConfig" - 
            }


        }

    }


    [TC(typeof(EXP))] public class W2RCPiecePack : PiecePack
    {

        public static W2RCPiecePack Get(W2RCFile file)
        {
            if (file == null) return null;
            if (file.Exports == null) return null;
            var hasmesh = false;
            for (int i = 0; i < file.Exports.Length; i++)
            {
                var export = file.Exports[i];
                if (IsMesh(export) == false) continue;
                hasmesh = true;
                break;
            }
            if (hasmesh == false) return null;

            var pack = new W2RCPiecePack();
            pack.Pieces = new Dictionary<JenkHash, Piece>();
            if (file.Embeds != null)
            {
                foreach (var kvp in file.Embeds)
                {
                    var embed = kvp.Value;
                    if (IsMesh(embed) == false) continue;
                    var piece = new W2RCPiece(embed, file);
                    piece.Name = kvp.Key;
                    if (pack.Piece == null) pack.Piece = piece;
                    pack.Pieces[new JenkHash(kvp.Key)] = piece;
                    JenkIndex.Ensure(kvp.Key, "CP77");
                }
            }
            if (pack.Piece == null)
            {
                for (int i = 0; i < file.Exports.Length; i++)
                {
                    var export = file.Exports[i];
                    if (IsMesh(export) == false) continue;
                    var piece = new W2RCPiece(export, file);
                    piece.Name = file.FileInfo?.Name;
                    if (pack.Piece == null) pack.Piece = piece;
                    pack.Pieces[(uint)i] = piece;
                }
            }

            pack.FileInfo = file.FileInfo;

            return pack;
        }

        private static bool IsMesh(DataBag2 bag)
        {
            if (bag == null) return false;
            if (bag.Class == null) return false;
            if (bag.Class.Name != 0x1BF8AEA3) return false; //"CMesh"
            return true;
        }

    }
}
