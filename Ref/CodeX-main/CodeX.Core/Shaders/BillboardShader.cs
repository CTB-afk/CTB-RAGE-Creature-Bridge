using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CodeX.Core.Shaders
{
    public class BillboardShader : Shader
    {
        public ShaderCodeVS BillboardVSD = CoreShaders.GetCode<ShaderCodeVS>("BillboardVSD");
        public ShaderCodeVS BillboardVSF = CoreShaders.GetCode<ShaderCodeVS>("BillboardVSF");
        public ShaderCodeVS BillboardVSS = CoreShaders.GetCode<ShaderCodeVS>("BillboardVSS");
        public ShaderCodePS BillboardPSD = CoreShaders.GetCode<ShaderCodePS>("BillboardPSD");
        public ShaderCodePS BillboardPSF = CoreShaders.GetCode<ShaderCodePS>("BillboardPSF");
        public ShaderCodePS BillboardPSS = CoreShaders.GetCode<ShaderCodePS>("BillboardPSS");

        public ShaderTexture AlbedoMap = new ShaderTexture("AlbedoMap");
        public ShaderTexture NormalMap = new ShaderTexture("NormalMap");
        public ShaderTexture ParamsMap = new ShaderTexture("ParamsMap");
        public ShaderTexture NoiseMap = new ShaderTexture("NoiseMap");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");
        public ShaderTexture AlbedoArray = new ShaderTexture("AlbedoArray");
        public ShaderTexture NormalArray = new ShaderTexture("NormalArray");
        public ShaderTexture Params1Array = new ShaderTexture("Params1Array");
        public ShaderTexture Params2Array = new ShaderTexture("Params2Array");
        public ShaderTexture Instances1 = new ShaderTexture("Instances1");
        public ShaderTexture Instances2 = new ShaderTexture("Instances2");
        public ShaderTexture Instances3 = new ShaderTexture("Instances3");

        public BillboardShaderInstVars InstVars = new BillboardShaderInstVars();
        public BillboardShaderMeshVars MeshVars = new BillboardShaderMeshVars();
        public BillboardShaderSceneVars SceneVars = new BillboardShaderSceneVars();
        public DefaultShaderShadowmapVars ShadowVars = new DefaultShaderShadowmapVars();

        public ShaderTechnique Deferred = new ShaderTechnique("Deferred");
        public ShaderTechnique Forward = new ShaderTechnique("Forward");
        public ShaderTechnique Shadow = new ShaderTechnique("Shadow");



        public BillboardShader()
        {
            Name = "BillboardShader";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[MeshVars.Name] = MeshVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[ShadowVars.Name] = ShadowVars;

            AllCode = new ShaderCode[]
            {
                BillboardVSD,
                BillboardVSF,
                BillboardVSS,
                BillboardPSD,
                BillboardPSF,
                BillboardPSS,
            };

            BillboardVSD.RequiredVertexLayout = new VertexLayout("PCT");
            BillboardVSF.RequiredVertexLayout = new VertexLayout("PCT");
            BillboardVSS.RequiredVertexLayout = new VertexLayout("PCT");

            BillboardVSD.InitVars(InstVars, MeshVars, SceneVars);
            BillboardVSF.InitVars(InstVars, MeshVars, SceneVars, ShadowVars);
            BillboardVSS.InitVars(InstVars, MeshVars, SceneVars);
            BillboardPSD.InitVars(InstVars, MeshVars, SceneVars);
            BillboardPSF.InitVars(InstVars, MeshVars, SceneVars, ShadowVars);
            BillboardPSS.InitVars(InstVars, MeshVars, SceneVars);

            BillboardVSD.InitTextures(Instances1, Instances2, Instances3);
            BillboardVSF.InitTextures(Instances1, Instances2, Instances3);
            BillboardVSS.InitTextures(Instances1, Instances2, Instances3);
            BillboardPSD.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, null, AlbedoArray, NormalArray, Params1Array, Params2Array);
            BillboardPSF.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, Shadowmap, AlbedoArray, NormalArray, Params1Array, Params2Array);
            BillboardPSS.InitTextures(AlbedoMap, NormalMap, ParamsMap, NoiseMap, null, AlbedoArray, NormalArray, Params1Array, Params2Array);

            Deferred.Init(new ShaderPass(BillboardVSD, BillboardPSD));
            Forward.Init(new ShaderPass(BillboardVSF, BillboardPSF));
            Shadow.Init(new ShaderPass(BillboardVSS, BillboardPSS));

            Techniques[Deferred.Name] = Deferred;
            Techniques[Forward.Name] = Forward;
            Techniques[Shadow.Name] = Shadow;

        }


        public override Shader Create()
        {
            return new BillboardShader();
        }

        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            switch (view.Shading)
            {
                case SceneViewShading.LDR:
                case SceneViewShading.Forward: return Forward;
                case SceneViewShading.Deferred: return Deferred;
                case SceneViewShading.DepthOnly: return Shadow;
                default: return null;
            }
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            InstVars.ViewProj.Set(ref proj.Params.ViewProjMatrix);
            InstVars.ViewInv.Set(ref proj.Params.ViewInvMatrix);

            return base.Render(context, view, ref inst);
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
                    csm.UpdateRenderVars(ShadowVars);
                }
            }
            SceneVars.RenderMode.Set(0u);//TODO
            SceneVars.RenderModeIndex.Set(0u);//TODO
            SceneVars.RenderTexCoord.Set(0u);//TODO
            return true;
        }
        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
            if (mesh.ShaderInputs != null)
            {
            }

            var texstatus = 0u;
            if (mesh.TextureCount > 0)
            {
                var tex0 = mesh.GetTexture(0);
                var tex1 = mesh.GetTexture(1);
                var tex2 = mesh.GetTexture(2);
                var tex3 = mesh.GetTexture(3);
                if (tex0?.Item?.Depth > 1)
                {
                    switch (AlbedoArray.Update(tex0))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 16; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                else
                {
                    switch (AlbedoMap.Update(tex0))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 1; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                if (tex1?.Item?.Depth > 1)
                {
                    switch (NormalArray.Update(tex1))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 32; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                else
                {
                    switch (NormalMap.Update(tex1))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 2; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                if (tex2?.Item?.Depth > 1)
                {
                    switch (Params1Array.Update(tex2))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 64; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                else
                {
                    switch (ParamsMap.Update(tex2))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 4; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                if (tex3?.Item?.Depth > 1)
                {
                    switch (Params2Array.Update(tex3))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 128; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }
                else
                {
                    switch (NoiseMap.Update(tex3))
                    {
                        case ShaderTextureStatus.Loaded: texstatus += 8; break;
                        case ShaderTextureStatus.NotLoaded: return false;
                    }
                }

            }

            if (mesh.ShaderInputs != null)
            {
                System.Buffer.BlockCopy(mesh.ShaderInputs.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
            }
            //else
            //{
            //    System.Buffer.BlockCopy(MeshVarsDefault.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
            //}
            //if (mesh.Mesh.MeshTransformMode != 0)
            //{
            //    MeshVars.MeshTransformMode.Set(mesh.Mesh.MeshTransformMode);
            //    MeshVars.MeshTransform.Set(ref mesh.Mesh.MeshTransform);
            //}

            MeshVars.TextureStatus.Set(texstatus);
            //MeshVars.RescaleNormals.Set(mesh.RescaleNormals ? 1u : 0u);

            return true;
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            var ibuf = inst.GetInstanceBuffer();
            var isrv = ibuf?.Buffer?.SRV;
            if (isrv == null) return true;
            var ebatch = ibuf.Batch;
            if (ebatch == null) return true;

            switch (ibuf.StructLayout)
            {
                case 1:
                    Instances1.Update(isrv);
                    break;
                case 2:
                    Instances2.Update(isrv);
                    break;
                case 3:
                    Instances3.Update(isrv);
                    break;
                default: 
                    return true;//shouldn't really go here...
            }

            InstVars.World.Set(ref inst.Inst.WorldMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.InstanceBatchMin.Set(ref ebatch.InstanceBatchMin);
            InstVars.InstanceBatchSize.Set(ref ebatch.InstanceBatchSize);
            InstVars.InstanceScaleParams.Set(ref ebatch.InstanceScaleParams);
            InstVars.InstanceMode.Set((uint)ibuf.StructLayout);

            return true;
        }

        public override DataBag2 CreateShaderInputs()
        {
            return MeshVars.GetDataBag();
        }
    }

    public class BillboardShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewInv = new ShaderVar(ShaderVarType.Float4x4, "ViewInv");
        public ShaderVar InstanceBatchMin = new ShaderVar(ShaderVarType.Float4, "InstanceBatchMin");
        public ShaderVar InstanceBatchSize = new ShaderVar(ShaderVarType.Float4, "InstanceBatchSize");
        public ShaderVar InstanceScaleParams = new ShaderVar(ShaderVarType.Float4, "InstanceScaleParams");
        public ShaderVar InstanceMode = new ShaderVar(ShaderVarType.UInt, "InstanceMode");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar Unused2 = new ShaderVar(ShaderVarType.UInt, "Unused2");
        public ShaderVar Unused3 = new ShaderVar(ShaderVarType.UInt, "Unused3");

        public BillboardShaderInstVars()
        {
            Name = "BillboardInstVars";
            Init(true,
                World,
                WorldView,
                WorldViewProj,
                ViewProj,
                ViewInv,
                InstanceBatchMin,
                InstanceBatchSize,
                InstanceScaleParams,
                InstanceMode,
                Unused1,
                Unused2,
                Unused3);
        }
    }
    public class BillboardShaderMeshVars : ShaderVarBuffer
    {
        public ShaderVar BillboardSize = new ShaderVar(ShaderVarType.Float2, "BillboardSize");
        public ShaderVar BillboardCenter = new ShaderVar(ShaderVarType.Float2, "BillboardCenter");
        public ShaderVar BillboardUVMin = new ShaderVar(ShaderVarType.Float2, "BillboardUVMin");
        public ShaderVar BillboardUVMax = new ShaderVar(ShaderVarType.Float2, "BillboardUVMax");
        public ShaderVar BillboardCount = new ShaderVar(ShaderVarType.Float, "BillboardCount");
        public ShaderVar BillboardSlice = new ShaderVar(ShaderVarType.Float, "BillboardSlice");
        public ShaderVar BillboardMode = new ShaderVar(ShaderVarType.UInt, "BillboardMode");
        public ShaderVar TextureStatus = new ShaderVar(ShaderVarType.UInt, "TextureStatus");
        public BillboardShaderMeshVars()
        {
            Name = "BillboardShaderMeshVars";
            Init(true,
                BillboardSize,
                BillboardCenter,
                BillboardUVMin,
                BillboardUVMax,
                BillboardCount,
                BillboardSlice,
                BillboardMode,
                TextureStatus);
        }
    }
    public class BillboardShaderSceneVars : ShaderVarBuffer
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

        public BillboardShaderSceneVars()
        {
            Name = "BillboardSceneVars";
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

}
