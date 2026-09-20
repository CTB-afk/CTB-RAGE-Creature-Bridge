using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Shaders
{
    public class RefractShader : Shader
    {
        public ShaderCodeVS RefractVS = CoreShaders.GetCode<ShaderCodeVS>("RefractVS");
        public ShaderCodePS RefractPS = CoreShaders.GetCode<ShaderCodePS>("RefractPS");
        public ShaderCodeVS RefractVSS = CoreShaders.GetCode<ShaderCodeVS>("RefractVSS");
        public ShaderCodePS RefractPSS = CoreShaders.GetCode<ShaderCodePS>("RefractPSS");

        public RefractShaderInstVars InstVars = new RefractShaderInstVars();
        public RefractShaderBoneVars BoneVars = new RefractShaderBoneVars();
        public RefractShaderSceneVars SceneVars = new RefractShaderSceneVars();
        public RefractShaderShadowmapVars ShadowmapVars = new RefractShaderShadowmapVars();

        public ShaderTexture DepthTex = new ShaderTexture("DepthTex");
        public ShaderTexture SceneTex = new ShaderTexture("SceneTex");
        public ShaderTexture EnvIrraMap = new ShaderTexture("EnvIrraMap");
        public ShaderTexture EnvSplitMap = new ShaderTexture("EnvSplitMap");
        public ShaderTexture EnvBRDFMap = new ShaderTexture("EnvBRDFMap");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");
        public ShaderTexture DiffuseMap = new ShaderTexture("DiffuseMap");
        public ShaderTexture NormalMap = new ShaderTexture("NormalMap");
        public ShaderTexture AlphaMap = new ShaderTexture("AlphaMap");

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");
        public ShaderTechnique ShadowTechnique = new ShaderTechnique("ShadowTechnique");

        public DataBag2 MeshVarsDefault;

        private AtmosphereShader AtmoShader = CoreShaders.Get<AtmosphereShader>();//used to get the current atmosphere params


        public RefractShader()
        {
            Name = "RefractShader";
            DrawBackToFront = true;

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[BoneVars.Name] = BoneVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[ShadowmapVars.Name] = ShadowmapVars;

            AllCode = new ShaderCode[]
            {
                RefractVS,
                RefractPS,
                RefractVSS,
                RefractPSS,
            };

            RefractVS.RequiredVertexLayout = new VertexLayout("PNCTX");
            RefractVSS.RequiredVertexLayout = new VertexLayout("PCT");

            RefractVS.InitVars(InstVars, BoneVars, SceneVars, ShadowmapVars);
            RefractPS.InitVars(InstVars, BoneVars, SceneVars, ShadowmapVars);
            RefractVSS.InitVars(InstVars, BoneVars);

            RefractPS.InitTextures(DepthTex, SceneTex, EnvIrraMap, EnvSplitMap, EnvBRDFMap, Shadowmap, DiffuseMap, NormalMap, AlphaMap);

            MainTechnique.Init(new ShaderPass(RefractVS, RefractPS));
            ShadowTechnique.Init(new ShaderPass(RefractVSS, RefractPSS));

            Techniques[MainTechnique.Name] = MainTechnique;
            Techniques[ShadowTechnique.Name] = ShadowTechnique;

            MeshVarsDefault = CreateShaderInputs();
            MeshVarsDefault.SetUInt32(0x5598A4F3, 1);//RefractMode
            MeshVarsDefault.SetFloat(0x3B55F632, 0.9f);//RefractiveIndex

        }

        public override Shader Create()
        {
            return new RefractShader();
        }


        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            if (view.Shading == SceneViewShading.DepthOnly) return ShadowTechnique;
            return MainTechnique;
        }
        
        public override bool BeginBucket(DeviceContext context, RenderableSceneView view)
        {
            //render refraction geometry to PrimaryMS and scene depth

            base.BeginBucket(context, view);

            if (view.Shading == SceneViewShading.DepthOnly) return true;

            var postscene = view.PostScene;
            if (postscene == null) return false;

            postscene.SetPrimaryMSWithSceneDepthMS(context, view);
            postscene.ClearPrimaryMS(context);

            return true;
        }

        public override bool EndBucket(DeviceContext context, RenderableSceneView view)
        {
            //render the accumulated result to the scene colour buffer

            base.EndBucket(context, view);

            if (view.Shading == SceneViewShading.DepthOnly) return true;

            var postscene = view.PostScene;
            if (postscene == null) return false;

            return postscene.RenderPrimaryMSToSceneColour(context, view);

        }

        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            return base.Render(context, view, ref inst);
        }


        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            if (view.Shading == SceneViewShading.DepthOnly) return true;

            var scene = view.Item.Scene;
            var csm = view.DefaultCSMShadowmap;
            var dir = scene.DefaultDirectionalLight;
            var amb = scene.DefaultAmbientLight;

            var postscene = view.PostScene;
            if (postscene == null) return false;

            var defscene = view.DeferredScene;
            var scenecolour = defscene?.SSRBlur?.SRV ?? defscene?.SceneColour?.SRV;
            var scenedepth = defscene?.SceneDepth?.SRV;//this is a resolved/copied depth buffer so as not to conflict with the one being rendered to
            DepthTex.ShaderResourceView = scenedepth;
            SceneTex.ShaderResourceView = scenecolour;
            SceneTex.SamplerState = Renderer.RenderStates.SSClampLinear;


            var ambx = amb.Params.AmbientBasisX;
            SceneVars.View.Set(ref view.LocalProjection.Params.ViewMatrix);
            SceneVars.ViewProj.Set(ref view.LocalProjection.Params.ViewProjMatrix);
            SceneVars.ViewProjInv.Set(ref view.LocalProjection.Params.ViewProjInvMatrix);
            SceneVars.ProjInv.Set(ref view.LocalProjection.Params.ProjInvMatrix);
            SceneVars.Proj.Set(ref view.LocalProjection.Params.ProjMatrix);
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
            SceneVars.SampleCount.Set((uint)view.SampleCount);
            SceneVars.SceneWidth.Set((uint)view.Params.Width);
            SceneVars.SceneHeight.Set((uint)view.Params.Height);
            SceneVars.SceneWidthInv.Set(1.0f / view.Params.Width);
            SceneVars.SceneHeightInv.Set(1.0f / view.Params.Height);
            SceneVars.EnableShadows.Set((csm != null) ? 1u : 0u);
            if (csm != null)
            {
                Shadowmap.ShaderResourceView = csm.DepthTextureSRV;
                Shadowmap.SamplerState = csm.DepthTextureSS;
                csm.UpdateRenderVars(ShadowmapVars);
            }
            var envmap = view.EnvironmentMap;
            var envmapenable = (envmap != null) && (view.Type != SceneViewType.EnviroMap);
            if (envmapenable)
            {
                EnvIrraMap.ShaderResourceView = envmap.IrradianceCube.SRV;
                EnvIrraMap.SamplerState = envmap.IrradianceSampler;
                EnvSplitMap.ShaderResourceView = envmap.SplitSumCube.SRV;
                EnvSplitMap.SamplerState = envmap.SplitSumSampler;
                EnvBRDFMap.ShaderResourceView = envmap.BRDFMap.SRV;
                EnvBRDFMap.SamplerState = envmap.BRDFSampler;
                //envmap.UpdateRenderVars(EnvironmentMapVars);
            }
            SceneVars.EnableEnvMap.Set(envmapenable ? 1u : 0u);


            var atmoshader = Renderer.RenderableCache.GetRenderableShader(AtmoShader)?.Shader as AtmosphereShader;
            if (atmoshader != null)
            {
                SceneVars.AtmoParams.SetStruct(ref atmoshader.CurrentParams);
                SceneVars.AtmoRel.Set(ref atmoshader.CurrentViewRel);
            }
            else
            {
                var ap = new AtmosphereParams();
                var ar = Matrix4x4.Identity;
                SceneVars.AtmoParams.SetStruct(ref ap);
                SceneVars.AtmoRel.Set(ref ar);
            }

            return true;
        }
        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
            if (CurrentTechnique == ShadowTechnique) return true;

            var albo = DiffuseMap.Update(mesh.GetTexture(0));
            var norm = NormalMap.Update(mesh.GetTexture(1));
            var parm = AlphaMap.Update(mesh.GetTexture(2));

            if (albo == ShaderTextureStatus.NotLoaded) return false;
            if (norm == ShaderTextureStatus.NotLoaded) return false;
            if (parm == ShaderTextureStatus.NotLoaded) return false;


            if (mesh.ShaderInputs != null)
            {
                System.Buffer.BlockCopy(mesh.ShaderInputs.Data, 0, InstVars.Data, 0, InstVars.Data.Length);
            }
            else
            {
                System.Buffer.BlockCopy(MeshVarsDefault.Data, 0, InstVars.Data, 0, InstVars.Data.Length);
            }

            InstVars.UseDiffuseMap.Set((albo == ShaderTextureStatus.Loaded) ? 1u : 0u);
            InstVars.UseNormalMap.Set((norm == ShaderTextureStatus.Loaded) ? 1u : 0u);


            InstVars.RescaleNormals.Set(mesh.RescaleNormals ? 1u : 0u);

            return true;
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {

            InstVars.World.Set(ref inst.Inst.WorldMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);

            var skel = inst.GetSkeleton();
            BoneVars.Buffer = skel?.Buffer;
            InstVars.UseSkeleton.Set((BoneVars.Buffer != null) ? 1u : 0u);
            InstVars.UseBone.Set((uint)inst.Mesh.BoneIndex);

            if (DepthTex.ShaderResourceView == null)
            {
                InstVars.RefractMode.Set(0u);
            }

            return true;
        }
        public override DataBag2 CreateShaderInputs()
        {
            return InstVars.GetDataBag();
        }

    }



    public class RefractShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar RescaleNormals = new ShaderVar(ShaderVarType.UInt, "RescaleNormals");
        public ShaderVar DoubleSided = new ShaderVar(ShaderVarType.UInt, "DoubleSided");
        public ShaderVar UseDiffuseMap = new ShaderVar(ShaderVarType.UInt, "UseDiffuseMap");
        public ShaderVar UseNormalMap = new ShaderVar(ShaderVarType.UInt, "UseNormalMap");
        public ShaderVar UseSkeleton = new ShaderVar(ShaderVarType.UInt, "UseSkeleton");
        public ShaderVar UseBone = new ShaderVar(ShaderVarType.UInt, "UseBone");
        public ShaderVar RefractMode = new ShaderVar(ShaderVarType.UInt, "RefractMode");
        public ShaderVar RefractiveIndex = new ShaderVar(ShaderVarType.Float, "RefractiveIndex");


        public RefractShaderInstVars()
        {
            Name = "RefractInstVars";
            Init(true,
                World,
                WorldView,
                WorldViewProj,
                RescaleNormals,
                DoubleSided,
                UseDiffuseMap,
                UseNormalMap,
                UseSkeleton,
                UseBone,
                RefractMode,
                RefractiveIndex
                );
        }
    }
    public class RefractShaderBoneVars : ShaderVarBuffer
    {
        public ShaderVar BoneMatrices = new ShaderVar(ShaderVarType.Float3x4, "BoneMatrices", 256);
        public RefractShaderBoneVars()
        {
            Name = "RefractBoneVars";
            IsCached = true; //bone matrices are stored in a cached buffer in RenderableEntity
            Init(true, BoneMatrices);
        }
    }
    public class RefractShaderSceneVars : ShaderVarBuffer
    {
        public ShaderVar View = new ShaderVar(ShaderVarType.Float4x4, "View");
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar ProjInv = new ShaderVar(ShaderVarType.Float4x4, "ProjInv");
        public ShaderVar Proj = new ShaderVar(ShaderVarType.Float4x4, "Proj");
        public ShaderVar AtmoRel = new ShaderVar(ShaderVarType.Float4x4, "AtmoRel");
        public ShaderVar AtmoParams = new ShaderVar(typeof(AtmosphereShaderParams), "AtmoParams");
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
        public ShaderVar EnableEnvMap = new ShaderVar(ShaderVarType.UInt, "EnableEnvMap");
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SampleCount");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar SceneWidth = new ShaderVar(ShaderVarType.UInt, "SceneWidth");
        public ShaderVar SceneHeight = new ShaderVar(ShaderVarType.UInt, "SceneHeight");
        public ShaderVar SceneWidthInv = new ShaderVar(ShaderVarType.Float, "SceneWidthInv");
        public ShaderVar SceneHeightInv = new ShaderVar(ShaderVarType.Float, "SceneHeightInv");

        public RefractShaderSceneVars()
        {
            Name = "RefractSceneVars";
            Init(true,
                View,
                ViewProj,
                ViewProjInv,
                ProjInv,
                Proj,
                AtmoRel,
                AtmoParams,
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
                EnableEnvMap,
                SampleCount,
                Unused1,
                SceneWidth,
                SceneHeight,
                SceneWidthInv,
                SceneHeightInv
                );
        }
    }
    public class RefractShaderShadowmapVars : CSMShaderShadowmapVars
    {
    }



}
