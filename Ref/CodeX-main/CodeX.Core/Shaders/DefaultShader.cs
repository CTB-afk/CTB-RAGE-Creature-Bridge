using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Shaders
{
    public class DefaultShader : Shader
    {
        public ShaderCodeVS VSForward = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSF");
        public ShaderCodeVS VSForwardEx = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSFEx");
        public ShaderCodeVS VSForwardSkin = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSFSkin");
        public ShaderCodeVS VSForwardExSkin = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSFExSkin");
        public ShaderCodeVS VSDeferred = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSD");
        public ShaderCodeVS VSDeferredEx = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSDEx");
        public ShaderCodeVS VSDeferredSkin = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSDSkin");
        public ShaderCodeVS VSDeferredExSkin = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSDExSkin");
        public ShaderCodeVS VSShadow = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSS");
        public ShaderCodeVS VSShadowSkin = CoreShaders.GetCode<ShaderCodeVS>("DefaultVSSSkin");
        public ShaderCodePS PSForward = CoreShaders.GetCode<ShaderCodePS>("DefaultPSF");
        public ShaderCodePS PSForwardEx = CoreShaders.GetCode<ShaderCodePS>("DefaultPSFEx");
        public ShaderCodePS PSDeferred = CoreShaders.GetCode<ShaderCodePS>("DefaultPSD");
        public ShaderCodePS PSDeferredEx = CoreShaders.GetCode<ShaderCodePS>("DefaultPSDEx");
        public ShaderCodePS PSShadow = CoreShaders.GetCode<ShaderCodePS>("DefaultPSS");

        public ShaderTexture AlbedoMap = new ShaderTexture("AlbedoMap");
        public ShaderTexture NormalMap = new ShaderTexture("NormalMap");
        public ShaderTexture ParamsMap = new ShaderTexture("ParamsMap");
        public ShaderTexture NoiseMap = new ShaderTexture("NoiseMap");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");
        public ShaderTexture TintMap = new ShaderTexture("TintMap");
        public ShaderTexture ExtraMap1 = new ShaderTexture("ExtraMap1");
        public ShaderTexture ExtraMap2 = new ShaderTexture("ExtraMap2");
        public ShaderTexture ExtraMap3 = new ShaderTexture("ExtraMap3");
        public ShaderTexture ExtraMap4 = new ShaderTexture("ExtraMap4");
        public ShaderTexture ExtraMap5 = new ShaderTexture("ExtraMap5");
        public ShaderTexture ExtraMap6 = new ShaderTexture("ExtraMap6");
        public ShaderTexture ExtraMap7 = new ShaderTexture("ExtraMap7");
        public ShaderTexture ExtraMap8 = new ShaderTexture("ExtraMap8");
        public ShaderTexture Instances1 = new ShaderTexture("Instances1");
        public ShaderTexture Instances2 = new ShaderTexture("Instances2");
        public ShaderTexture InstanceRotations = new ShaderTexture("InstanceRotations");

        public ShaderTechnique Forward = new ShaderTechnique("Forward");
        public ShaderTechnique ForwardEx = new ShaderTechnique("ForwardEx");
        public ShaderTechnique ForwardSkin = new ShaderTechnique("ForwardSkin");
        public ShaderTechnique ForwardExSkin = new ShaderTechnique("ForwardExSkin");
        public ShaderTechnique Deferred = new ShaderTechnique("Deferred");
        public ShaderTechnique DeferredEx = new ShaderTechnique("DeferredEx");
        public ShaderTechnique DeferredSkin = new ShaderTechnique("DeferredSkin");
        public ShaderTechnique DeferredExSkin = new ShaderTechnique("DeferredExSkin");
        public ShaderTechnique Shadow = new ShaderTechnique("Shadow");
        public ShaderTechnique ShadowSkin = new ShaderTechnique("ShadowSkin");

        public DefaultShaderInstVars InstVars = new DefaultShaderInstVars();
        public DefaultShaderBoneVars BoneVars = new DefaultShaderBoneVars();
        public DefaultShaderClothVars ClothVars = new DefaultShaderClothVars();
        public DefaultShaderSceneVars SceneVars = new DefaultShaderSceneVars();
        public DefaultShaderMeshVars MeshVars = new DefaultShaderMeshVars();
        public DefaultShaderShadowmapVars ShadowmapVars = new DefaultShaderShadowmapVars();

        public GpuSBuffer<Matrix3x4> InstanceRotationMatrices;

        public DataBag2 MeshVarsDefault;


        public DefaultShader()
        {
            Name = "Default";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[BoneVars.Name] = BoneVars;
            VarBuffers[ClothVars.Name] = ClothVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[MeshVars.Name] = MeshVars;
            VarBuffers[ShadowmapVars.Name] = ShadowmapVars;

            AllCode = new ShaderCode[]
            {
                VSForward,
                VSForwardEx,
                VSForwardSkin,
                VSForwardExSkin,
                VSDeferred,
                VSDeferredEx,
                VSDeferredSkin,
                VSDeferredExSkin,
                VSShadow,
                VSShadowSkin,
                PSForward,
                PSForwardEx,
                PSDeferred,
                PSDeferredEx,
                PSShadow,
            };

            VSForward.RequiredVertexLayout = new VertexLayout("PNCTX");
            VSForwardEx.RequiredVertexLayout = new VertexLayout("PNCCCTTTX");
            VSForwardSkin.RequiredVertexLayout = new VertexLayout("PWWIINCTX");
            VSForwardExSkin.RequiredVertexLayout = new VertexLayout("PWWIINCCCTTTX");
            VSDeferred.RequiredVertexLayout = VSForward.RequiredVertexLayout;
            VSDeferredEx.RequiredVertexLayout = VSForwardEx.RequiredVertexLayout;
            VSDeferredSkin.RequiredVertexLayout = VSForwardSkin.RequiredVertexLayout;
            VSDeferredExSkin.RequiredVertexLayout = VSForwardExSkin.RequiredVertexLayout;
            VSShadow.RequiredVertexLayout = new VertexLayout("PCCT");
            VSShadowSkin.RequiredVertexLayout = new VertexLayout("PWWIIT");
            
            VSForward.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars, ShadowmapVars);
            VSForwardEx.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars, ShadowmapVars);
            VSForwardSkin.InitVars(InstVars, BoneVars, ClothVars, SceneVars, MeshVars, ShadowmapVars);
            VSForwardExSkin.InitVars(InstVars, BoneVars, ClothVars, SceneVars, MeshVars, ShadowmapVars);
            VSDeferred.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);
            VSDeferredEx.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);
            VSDeferredSkin.InitVars(InstVars, BoneVars, ClothVars, SceneVars, MeshVars);
            VSDeferredExSkin.InitVars(InstVars, BoneVars, ClothVars, SceneVars, MeshVars);
            VSShadow.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);
            VSShadowSkin.InitVars(InstVars, BoneVars, ClothVars, SceneVars, MeshVars);
            PSForward.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars, ShadowmapVars);
            PSForwardEx.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars, ShadowmapVars);
            PSDeferred.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);
            PSDeferredEx.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);
            PSShadow.InitVars(InstVars, BoneVars, null, SceneVars, MeshVars);

            VSForward.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSForwardEx.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSForwardSkin.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSForwardExSkin.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSDeferred.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSDeferredEx.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSDeferredSkin.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSDeferredExSkin.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap, null, TintMap);
            VSShadow.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap);
            VSShadowSkin.InitTextures(Instances1, Instances2, InstanceRotations, NoiseMap);
            PSForward.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, Shadowmap, TintMap);
            PSForwardEx.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, Shadowmap, TintMap, ExtraMap1, ExtraMap2, ExtraMap3, ExtraMap4, ExtraMap5, ExtraMap6, ExtraMap7, ExtraMap8);
            PSDeferred.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, null, TintMap);
            PSDeferredEx.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, null, TintMap, ExtraMap1, ExtraMap2, ExtraMap3, ExtraMap4, ExtraMap5, ExtraMap6, ExtraMap7, ExtraMap8);
            PSShadow.InitTextures(AlbedoMap);


            Forward.Init(new ShaderPass(VSForward, PSForward));
            ForwardEx.Init(new ShaderPass(VSForwardEx, PSForwardEx));
            ForwardSkin.Init(new ShaderPass(VSForwardSkin, PSForward));
            ForwardExSkin.Init(new ShaderPass(VSForwardExSkin, PSForwardEx));
            Deferred.Init(new ShaderPass(VSDeferred, PSDeferred));
            DeferredEx.Init(new ShaderPass(VSDeferredEx, PSDeferredEx));
            DeferredSkin.Init(new ShaderPass(VSDeferredSkin, PSDeferred));
            DeferredExSkin.Init(new ShaderPass(VSDeferredExSkin, PSDeferredEx));
            Shadow.Init(new ShaderPass(VSShadow, PSShadow));
            ShadowSkin.Init(new ShaderPass(VSShadowSkin, PSShadow));

            Techniques[Forward.Name] = Forward;
            Techniques[ForwardEx.Name] = ForwardEx;
            Techniques[ForwardSkin.Name] = ForwardSkin;
            Techniques[ForwardExSkin.Name] = ForwardExSkin;
            Techniques[Deferred.Name] = Deferred;
            Techniques[DeferredEx.Name] = DeferredEx;
            Techniques[DeferredSkin.Name] = DeferredSkin;
            Techniques[DeferredExSkin.Name] = DeferredExSkin;
            Techniques[Shadow.Name] = Shadow;
            Techniques[ShadowSkin.Name] = ShadowSkin;

            MeshVarsDefault = CreateShaderInputs();
            MeshVarsDefault.SetUInt32(0x188ECE8, 0);//DecalMode
            MeshVarsDefault.SetFloat(0xDF918855, 1);//BumpScale
            MeshVarsDefault.SetFloat(0x4D52C5FF, 1);//AlphaScale
            MeshVarsDefault.SetFloat(0x83DDF493, 0);//EmissiveMult
            MeshVarsDefault.SetFloat4(0x1C2824ED, Vector4.One);//NoiseSettings
            MeshVarsDefault.SetUInt32(0x249983FD, 0);//ParamsMapConfig
            MeshVarsDefault.SetUInt32(0xE0D5A584, 0);//NormalMapConfig
            MeshVarsDefault.SetUInt32(0x26E8F6BB, 0);//NormalDoubleSided
            MeshVarsDefault.SetUInt32(0x2905BED7, 0);//ColourTintMode
            MeshVarsDefault.SetFloat(0x83DDF493, 0);//EmissiveMult
            MeshVarsDefault.SetFloat(0x92176B1A, 0);//MeshSmoothness
            MeshVarsDefault.SetFloat(0xDA9702A9, 0);//MeshMetallicity
            MeshVarsDefault.SetFloat(0x57C22E45, 0);//MeshParamsMult
            MeshVarsDefault.SetFloat4(0x5C3AB6E9, Vector4.One);//DecalMasks
            MeshVarsDefault.SetFloat4(0xB98C0F8D, Vector4.One);//ParamsMasks
            MeshVarsDefault.SetUInt32(0x01C01210, 0);//MeshUVMode
            MeshVarsDefault.SetUInt32(0x14AB52EB, 0);//MeshTransformMode
            MeshVarsDefault.SetUInt32(0xD46CA1D9, 0);//MeshSkinMode
        }

        public override void Load(Device d)
        {
            base.Load(d);

            var rm = new Matrix3x4[72];
            for (int i = 0; i < 72; i++)
            {
                float r = i / 36.0f;
                var m = Matrix3x3.RotationZ(r * MathF.PI);
                rm[i] = new Matrix3x4(new Vector4(m.Row1, 0), new Vector4(m.Row2, 0), new Vector4(m.Row3, 0));
            }
            InstanceRotationMatrices = new GpuSBuffer<Matrix3x4>(d, rm);
        }
        public override void Unload()
        {
            base.Unload();

            if (InstanceRotationMatrices != null)
            {
                InstanceRotationMatrices.Dispose();
                InstanceRotationMatrices = null;
            }
        }

        public override Shader Create()
        {
            return new DefaultShader();
        }
        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            var skin = inst.Mesh.IsSkin;
            var ex = (inst.Mesh.TextureCount > 5);
            switch (view.Shading)
            {
                case SceneViewShading.LDR:
                case SceneViewShading.Forward: return ex ? (skin ? ForwardExSkin : ForwardEx) : (skin ? ForwardSkin : Forward);
                case SceneViewShading.Deferred: return ex ? (skin ? DeferredExSkin : DeferredEx) : (skin ? DeferredSkin : Deferred);
                case SceneViewShading.DepthOnly: return (skin ? ShadowSkin : Shadow);
                default: return null;
            }
        }
        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            var scene = view.Item.Scene;
            var wth = scene.Weather;
            if (wth != null)
            {
                SceneVars.WindTime.Set(wth.WindTime);
                SceneVars.WindAnimX.Set(wth.WindAnimX);
                SceneVars.WindAnimY.Set(wth.WindAnimY);
                SceneVars.WindAngle.Set(wth.WindAngle);
                SceneVars.WindStrength.Set(wth.WindStrength);
                SceneVars.WindEnabled.Set(wth.WindEnabled ? 1u : 0u);
            }
            if ((view.Shading == SceneViewShading.LDR) || (view.Shading == SceneViewShading.Forward))
            {
                //update lighting info for forward shading, incl shadowmap/envmap
                var dir = scene.DefaultDirectionalLight;
                var amb = scene.DefaultAmbientLight;
                var ambx = amb.Params.AmbientBasisX;
                var csm = view.DefaultCSMShadowmap;
                SceneVars.LightDir.Set(ref dir.Params.Direction);
                SceneVars.LightDirColour.Set(ref dir.Params.Colour1);
                SceneVars.LightDirAmbient.Set(ref dir.Params.Colour2);
                SceneVars.LightAmbColour1.Set(ref amb.Params.Colour1);
                SceneVars.LightAmbColour2.Set(ref amb.Params.Colour2);
                SceneVars.LightAmbColour3.Set(ref amb.Params.Colour3);
                SceneVars.LightAmbColour4.Set(ref amb.Params.Colour4);
                SceneVars.LightAmbBasisX.Set(ref ambx);
                SceneVars.LightAmbBasisY.Set(ref amb.Params.TangentY);
                SceneVars.LightAmbBasisZ.Set(ref amb.Params.Direction);
                SceneVars.EnableShadows.Set((csm != null) ? 1u : 0u);
                if (csm != null)
                {
                    Shadowmap.ShaderResourceView = csm.DepthTextureSRV;
                    Shadowmap.SamplerState = csm.DepthTextureSS;
                    csm.UpdateRenderVars(ShadowmapVars);
                }
            }
            SceneVars.RenderMode.Set(0u);//TODO
            SceneVars.RenderModeIndex.Set(0u);//TODO
            SceneVars.RenderTexCoord.Set(0u);//TODO
            return true;
        }
        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
            var texstatus = 0u;
            if (mesh.TextureCount > 0)
            {
                switch (AlbedoMap.Update(mesh.GetTexture(0)))
                {
                    case ShaderTextureStatus.Loaded: texstatus += 1; break;
                    case ShaderTextureStatus.NotLoaded: return false;
                }
                switch (NormalMap.Update(mesh.GetTexture(1)))
                {
                    case ShaderTextureStatus.Loaded: texstatus += 2; break;
                    case ShaderTextureStatus.NotLoaded: return false;
                }
                switch (ParamsMap.Update(mesh.GetTexture(2)))
                {
                    case ShaderTextureStatus.Loaded: texstatus += 4; break;
                    case ShaderTextureStatus.NotLoaded: return false;
                }
                if (mesh.TextureCount > 3)
                {
                    switch (NoiseMap.Update(mesh.GetTexture(3)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 8; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (TintMap.Update(mesh.GetTexture(4)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 16; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                if (mesh.TextureCount > 5)
                {
                    switch (ExtraMap1.Update(mesh.GetTexture(5)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 32; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap2.Update(mesh.GetTexture(6)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 64; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap3.Update(mesh.GetTexture(7)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 128; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap4.Update(mesh.GetTexture(8)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 256; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap5.Update(mesh.GetTexture(9)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 512; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap6.Update(mesh.GetTexture(10)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 1024; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap7.Update(mesh.GetTexture(11)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 2048; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                    switch (ExtraMap8.Update(mesh.GetTexture(12)))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 4096; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
            }

            if (mesh.ShaderInputs != null)
            {
                System.Buffer.BlockCopy(mesh.ShaderInputs.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
            }
            else
            {
                System.Buffer.BlockCopy(MeshVarsDefault.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
            }
            if (mesh.Mesh.MeshTransformMode != 0)
            {
                MeshVars.MeshTransformMode.Set(mesh.Mesh.MeshTransformMode);
                MeshVars.MeshTransform.Set(ref mesh.Mesh.MeshTransform);
            }

            MeshVars.TextureStatus.Set(texstatus);
            MeshVars.RescaleNormals.Set(mesh.RescaleNormals ? 1u : 0u);
            
            return true;
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {

            var uvw = Matrix3x4.Identity;
            var skel = inst.GetSkeleton();
            BoneVars.Buffer = skel?.Buffer;
            ClothVars.Buffer = skel?.ClothBuffer;

            var ibuf = inst.GetInstanceBuffer();
            if (ibuf != null)
            {
                var layout = ibuf.StructLayout;
                var l1 = (layout == 1) || (layout == 101);
                var l2 = (layout == 2);
                Instances1.Update(l1 ? ibuf.Buffer?.SRV : null);
                Instances2.Update(l2 ? ibuf.Buffer?.SRV : null);
                InstanceRotations.Update(InstanceRotationMatrices?.SRV);
                InstVars.UseInstanceBuffer.Set((uint)layout);
                if (l2)
                {
                    var ebatch = ibuf.Batch;
                    InstVars.InstanceBatchMin.Set(ref ebatch.InstanceBatchMin);
                    InstVars.InstanceBatchSize.Set(ref ebatch.InstanceBatchSize);
                    InstVars.InstanceScaleParams.Set(ref ebatch.InstanceScaleParams);
                }
            }
            else
            {
                Instances1.ShaderResourceView = null;
                Instances2.ShaderResourceView = null;
                InstanceRotations.ShaderResourceView = null;
                InstVars.UseInstanceBuffer.Set(0);
            }

            InstVars.InstColourTint.Set(inst.Inst.EntityRef.ColourTintValue);//this isn't ideal, but it's flexible
            InstVars.UseSkeleton.Set((BoneVars.Buffer != null) ? 1u : 0u);
            InstVars.UseBone.Set((uint)inst.Mesh.BoneIndex);
            InstVars.UVWTransform.Set(ref uvw);
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.World.Set(ref inst.Inst.WorldMatrix);
            InstVars.RelInv.Set(ref inst.Inst.RelInvMatrix);

            return true;
        }
        public override DataBag2 CreateShaderInputs()
        {
            return MeshVars.GetDataBag();
        }
    }


    public class DefaultShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar RelInv = new ShaderVar(ShaderVarType.Float4x4, "RelInv");
        public ShaderVar UVWTransform = new ShaderVar(ShaderVarType.Float3x4, "UVWTransform");
        public ShaderVar UseSkeleton = new ShaderVar(ShaderVarType.UInt, "UseSkeleton");
        public ShaderVar UseBone = new ShaderVar(ShaderVarType.UInt, "UseBone");
        public ShaderVar UseInstanceBuffer = new ShaderVar(ShaderVarType.UInt, "UseInstanceBuffer");
        public ShaderVar InstColourTint = new ShaderVar(ShaderVarType.Float, "InstColourTint");
        public ShaderVar InstanceBatchMin = new ShaderVar(ShaderVarType.Float4, "InstanceBatchMin");
        public ShaderVar InstanceBatchSize = new ShaderVar(ShaderVarType.Float4, "InstanceBatchSize");
        public ShaderVar InstanceScaleParams = new ShaderVar(ShaderVarType.Float4, "InstanceScaleParams");

        public DefaultShaderInstVars()
        {
            Name = "DefaultShaderInstVars";
            Init(true, 
                WorldViewProj, 
                WorldView, 
                World,
                RelInv,
                UVWTransform, 
                UseSkeleton,
                UseBone,
                UseInstanceBuffer,
                InstColourTint,
                InstanceBatchMin,
                InstanceBatchSize,
                InstanceScaleParams
                );
        }
    }
    public class DefaultShaderBoneVars : ShaderVarBuffer
    {
        public ShaderVar BoneMatrices = new ShaderVar(ShaderVarType.Float3x4, "BoneMatrices", 256);
        public DefaultShaderBoneVars()
        {
            Name = "DefaultShaderBoneVars";
            IsCached = true; //bone matrices are stored in a cached buffer in RenderableEntity
            Init(true, BoneMatrices);
        }
    }
    public class DefaultShaderClothVars : ShaderVarBuffer
    {
        public ShaderVar ClothVertices = new ShaderVar(ShaderVarType.Float4, "ClothVertices", 1024);
        public DefaultShaderClothVars()
        {
            Name = "DefaultShaderClothVars";
            IsCached = true; //cloth vertices are stored in a cached buffer in RenderableEntity
            Init(true, ClothVertices);
        }
    }
    public class DefaultShaderSceneVars : ShaderVarBuffer
    {
        public ShaderVar WindTime = new ShaderVar(ShaderVarType.Float, "WindTime");
        public ShaderVar WindAnimX = new ShaderVar(ShaderVarType.Float, "WindAnimX");
        public ShaderVar WindAnimY = new ShaderVar(ShaderVarType.Float, "WindAnimY");
        public ShaderVar WindAngle = new ShaderVar(ShaderVarType.Float, "WindAngle");
        public ShaderVar WindStrength = new ShaderVar(ShaderVarType.Float, "WindStrength");
        public ShaderVar WindEnabled = new ShaderVar(ShaderVarType.UInt, "WindEnabled");
        public ShaderVar WindPad1 = new ShaderVar(ShaderVarType.UInt, "WindPad1");
        public ShaderVar WindPad2 = new ShaderVar(ShaderVarType.UInt, "WindPad2");
        public ShaderVar LightDir = new ShaderVar(ShaderVarType.Float4, "LightDir");
        public ShaderVar LightDirColour = new ShaderVar(ShaderVarType.Float4, "LightDirColour");
        public ShaderVar LightDirAmbient = new ShaderVar(ShaderVarType.Float4, "LightDirAmbient");
        public ShaderVar LightAmbColour1 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour1");
        public ShaderVar LightAmbColour2 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour2");
        public ShaderVar LightAmbColour3 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour3");
        public ShaderVar LightAmbColour4 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour4");
        public ShaderVar LightAmbBasisX = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisX");
        public ShaderVar LightAmbBasisY = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisY");
        public ShaderVar LightAmbBasisZ = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisZ");
        public ShaderVar EnableShadows = new ShaderVar(ShaderVarType.UInt, "EnableShadows");
        public ShaderVar RenderMode = new ShaderVar(ShaderVarType.UInt, "RenderMode");
        public ShaderVar RenderModeIndex = new ShaderVar(ShaderVarType.UInt, "RenderModeIndex");
        public ShaderVar RenderTexCoord = new ShaderVar(ShaderVarType.UInt, "RenderTexCoord");
        public DefaultShaderSceneVars()
        {
            Name = "DefaultShaderSceneVars";
            Init(true, 
                WindTime,
                WindAnimX,
                WindAnimY,
                WindAngle,
                WindStrength,
                WindEnabled,
                WindPad1,
                WindPad2,
                LightDir, 
                LightDirColour, 
                LightDirAmbient, 
                LightAmbColour1, 
                LightAmbColour2, 
                LightAmbColour3, 
                LightAmbColour4,
                LightAmbBasisX,
                LightAmbBasisY,
                LightAmbBasisZ,
                EnableShadows,
                RenderMode,
                RenderModeIndex,
                RenderTexCoord);
        }
    }
    public class DefaultShaderMeshVars : ShaderVarBuffer
    {
        public ShaderVar TextureStatus = new ShaderVar(ShaderVarType.UInt, "TextureStatus");
        public ShaderVar TextureMode = new ShaderVar(ShaderVarType.UInt, "TextureMode");
        public ShaderVar MeshUVMode = new ShaderVar(ShaderVarType.UInt, "MeshUVMode");
        public ShaderVar MeshSkinMode = new ShaderVar(ShaderVarType.UInt, "MeshSkinMode");
        public ShaderVar RescaleNormals = new ShaderVar(ShaderVarType.UInt, "RescaleNormals");
        public ShaderVar ParamsMapConfig = new ShaderVar(ShaderVarType.UInt, "ParamsMapConfig");
        public ShaderVar NormalMapConfig = new ShaderVar(ShaderVarType.UInt, "NormalMapConfig");
        public ShaderVar NormalDoubleSided = new ShaderVar(ShaderVarType.UInt, "NormalDoubleSided");
        public ShaderVar DecalMode = new ShaderVar(ShaderVarType.UInt, "DecalMode");
        public ShaderVar ColourTintMode = new ShaderVar(ShaderVarType.UInt, "ColourTintMode");
        public ShaderVar EmissiveMult = new ShaderVar(ShaderVarType.Float, "EmissiveMult");
        public ShaderVar BumpScale = new ShaderVar(ShaderVarType.Float, "BumpScale");
        public ShaderVar AlphaScale = new ShaderVar(ShaderVarType.Float, "AlphaScale");
        public ShaderVar MeshSmoothness = new ShaderVar(ShaderVarType.Float, "MeshSmoothness");
        public ShaderVar MeshMetallicity = new ShaderVar(ShaderVarType.Float, "MeshMetallicity");
        public ShaderVar MeshParamsMult = new ShaderVar(ShaderVarType.Float, "MeshParamsMult");
        public ShaderVar NoiseSettings = new ShaderVar(ShaderVarType.Float4, "NoiseSettings");
        public ShaderVar TintSettings = new ShaderVar(ShaderVarType.Float4, "TintSettings");
        public ShaderVar DecalMasks = new ShaderVar(ShaderVarType.Float4, "DecalMasks");
        public ShaderVar ParamsMasks = new ShaderVar(ShaderVarType.Float4, "ParamsMasks");
        public ShaderVar MeshUVScaleOffset = new ShaderVar(ShaderVarType.Float4, "MeshUVScaleOffset");
        public ShaderVar MeshTransform = new ShaderVar(ShaderVarType.Float3x4, "MeshTransform");
        public ShaderVar MeshTransformMode = new ShaderVar(ShaderVarType.UInt, "MeshTransformMode");
        public ShaderVar MeshWindMode = new ShaderVar(ShaderVarType.UInt, "MeshWindMode");
        public ShaderVar MeshWindHeight = new ShaderVar(ShaderVarType.Float, "MeshWindHeight");
        public ShaderVar MeshWindAmount = new ShaderVar(ShaderVarType.Float, "MeshWindAmount");
        public ShaderVar MeshFoliageMode = new ShaderVar(ShaderVarType.UInt, "MeshFoliageMode");
        public ShaderVar MeshPadding1 = new ShaderVar(ShaderVarType.UInt, "MeshPadding1");
        public ShaderVar MeshPadding2 = new ShaderVar(ShaderVarType.UInt, "MeshPadding2");
        public ShaderVar MeshPadding3 = new ShaderVar(ShaderVarType.UInt, "MeshPadding3");
        public DefaultShaderMeshVars()
        {
            Name = "DefaultShaderMeshVars";
            Init(true,
                TextureStatus,
                TextureMode,
                MeshUVMode,
                MeshSkinMode,
                RescaleNormals,
                ParamsMapConfig,
                NormalMapConfig,
                NormalDoubleSided,
                DecalMode,
                ColourTintMode,
                EmissiveMult,
                BumpScale,
                AlphaScale,
                MeshSmoothness,
                MeshMetallicity,
                MeshParamsMult,
                NoiseSettings,
                TintSettings,
                DecalMasks,
                ParamsMasks,
                MeshUVScaleOffset,
                MeshTransform,
                MeshTransformMode,
                MeshWindMode,
                MeshWindHeight,
                MeshWindAmount,
                MeshFoliageMode,
                MeshPadding1,
                MeshPadding2,
                MeshPadding3);
        }
    }
    public class DefaultShaderShadowmapVars : CSMShaderShadowmapVars
    {
    }




}
