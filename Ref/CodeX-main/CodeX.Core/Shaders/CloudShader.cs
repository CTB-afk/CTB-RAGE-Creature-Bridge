using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Core.Shaders
{

    public class CloudShader : Shader
    {
        public ShaderCodeVS CloudVS = CoreShaders.GetCode<ShaderCodeVS>("CloudVS");
        public ShaderCodePS CloudPS = CoreShaders.GetCode<ShaderCodePS>("CloudPS");
        public ShaderCodeVS CloudWBVS = CoreShaders.GetCode<ShaderCodeVS>("CloudWBVS");
        public ShaderCodePS CloudWBPS = CoreShaders.GetCode<ShaderCodePS>("CloudWBPS");

        public CloudShaderInstVars InstVars = new CloudShaderInstVars();
        public CloudShaderBoneVars BoneVars = new CloudShaderBoneVars();
        public CloudShaderSceneVars SceneVars = new CloudShaderSceneVars();
        public CloudShaderShadowmapVars ShadowmapVars = new CloudShaderShadowmapVars();

        public ShaderTexture GBufferDepth = new ShaderTexture("GBufferDepth");
        public ShaderTexture EnvIrraMap = new ShaderTexture("EnvIrraMap");
        public ShaderTexture EnvSplitMap = new ShaderTexture("EnvSplitMap");
        public ShaderTexture EnvBRDFMap = new ShaderTexture("EnvBRDFMap");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");
        public ShaderTexture DiffuseMap = new ShaderTexture("DiffuseMap");
        public ShaderTexture NormalMap = new ShaderTexture("NormalMap");
        public ShaderTexture AlphaMap = new ShaderTexture("AlphaMap");

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");

        public BlendState BSMain;



        public CloudShader()
        {
            Name = "CloudShader";
            DrawBackToFront = true;

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[BoneVars.Name] = BoneVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[ShadowmapVars.Name] = ShadowmapVars;

            AllCode = new ShaderCode[]
            {
                CloudVS,
                CloudPS,
                CloudWBVS,
                CloudWBPS,
            };

            CloudVS.RequiredVertexLayout = new VertexLayout("PNCTX");
            CloudWBVS.RequiredVertexLayout = new VertexLayout("P");

            CloudVS.InitVars(InstVars, BoneVars, SceneVars, ShadowmapVars);
            CloudPS.InitVars(InstVars, BoneVars, SceneVars, ShadowmapVars);

            CloudPS.InitTextures(GBufferDepth, GBufferDepth, EnvIrraMap, EnvSplitMap, EnvBRDFMap, Shadowmap, DiffuseMap, NormalMap, AlphaMap);

            MainTechnique.Init(new ShaderPass(CloudVS, CloudPS));

            Techniques[MainTechnique.Name] = MainTechnique;

        }


        public override Shader Create()
        {
            return new CloudShader();
        }

        public override void Load(Device d)
        {
            base.Load(d);
            BlendStateDescription bsd = new BlendStateDescription()
            {
                AlphaToCoverageEnable = false,
                IndependentBlendEnable = false,
            };
            bsd.RenderTarget[0].AlphaBlendOperation = BlendOperation.Add;
            bsd.RenderTarget[0].BlendOperation = BlendOperation.Add;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.One;// BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[0].DestinationBlend = BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[0].IsBlendEnabled = true;
            bsd.RenderTarget[0].RenderTargetWriteMask = ColorWriteMaskFlags.All;
            bsd.RenderTarget[0].SourceAlphaBlend = BlendOption.One;
            bsd.RenderTarget[0].SourceBlend = BlendOption.One;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            //bsd.RenderTarget[1].DestinationAlphaBlend = BlendOption.One;
            //bsd.RenderTarget[1].DestinationBlend = BlendOption.One;
            BSMain = new BlendState(d, bsd);
        }
        public override void Unload()
        {
            base.Unload();
            if (BSMain != null)
            {
                BSMain.Dispose();
                BSMain = null;
            }
        }

        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            return MainTechnique;
        }
        public override bool BeginBucket(DeviceContext context, RenderableSceneView view)
        {
            base.BeginBucket(context, view);

            var postscene = view.PostScene;
            if (postscene == null) return false;

            postscene.SetSecondary(context);
            postscene.ClearSecondary(context);

            context.OutputMerger.BlendState = BSMain;


            return true;
        }
        public override bool EndBucket(DeviceContext context, RenderableSceneView view)
        {
            base.EndBucket(context, view);

            var postscene = view.PostScene;
            if (postscene == null) return false;

            postscene.SetPrimary(context);
            postscene.ClearPrimary(context);

            var scenecolour = postscene.GetSceneColour(view);
            if (scenecolour == null) return false;

            var fq = Renderer.RenderShapes.FullscreenQuad;
            Renderer.SetShaderState(context, ShaderState.SolidNoDepth, true);
            context.VertexShader.Set(CloudWBVS.Shader);
            context.PixelShader.Set(CloudWBPS.Shader);
            context.PixelShader.SetShaderResources(0, scenecolour);
            context.PixelShader.SetShaderResources(1, postscene.Secondary1.SRV);
            context.PixelShader.SetShaderResources(2, postscene.Secondary2.SRV);
            context.InputAssembler.InputLayout = CloudWBVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.InputAssembler.InputLayout = null;


            return postscene.RenderPrimaryToSceneColour(context, view);
        }
        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            return base.Render(context, view, ref inst);
        }

        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            var scene = view.Item.Scene;
            var csm = view.DefaultCSMShadowmap;
            var dir = scene.DefaultDirectionalLight;
            var amb = scene.DefaultAmbientLight;

            var postscene = view.PostScene;
            if (postscene == null) return false;
            var scenecolour = postscene.GetSceneColour(view);
            var scenedepth = postscene.GetSceneDepth(view);
            var samplecount = postscene.GetSceneDepthSampleCount(view);
            if (scenecolour == null) return false;


            var ambx = amb.Params.AmbientBasisX;
            SceneVars.ViewProjInv.Set(ref view.LocalProjection.Params.ViewProjInvMatrix);
            SceneVars.ProjInv.Set(ref view.LocalProjection.Params.ProjInvMatrix);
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
            SceneVars.SampleCount.Set((uint)samplecount);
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


            GBufferDepth.ShaderResourceView = scenedepth;

            return true;
        }
        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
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
                Array.Clear(InstVars.Data, 0, InstVars.Data.Length);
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

            return true;
        }
        public override DataBag2 CreateShaderInputs()
        {
            return InstVars.GetDataBag();
        }
    }



    public class CloudShaderInstVars : ShaderVarBuffer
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
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar Unused2 = new ShaderVar(ShaderVarType.UInt, "Unused2");


        public CloudShaderInstVars()
        {
            Name = "CloudInstVars";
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
                Unused1,
                Unused2
                );
        }
    }
    public class CloudShaderBoneVars : ShaderVarBuffer
    {
        public ShaderVar BoneMatrices = new ShaderVar(ShaderVarType.Float3x4, "BoneMatrices", 256);
        public CloudShaderBoneVars()
        {
            Name = "CloudBoneVars";
            IsCached = true; //bone matrices are stored in a cached buffer in RenderableEntity
            Init(true, BoneMatrices);
        }
    }
    public class CloudShaderSceneVars : ShaderVarBuffer
    {
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar ProjInv = new ShaderVar(ShaderVarType.Float4x4, "ProjInv");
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

        public CloudShaderSceneVars()
        {
            Name = "CloudSceneVars";
            Init(true,
                ViewProjInv,
                ProjInv,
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
                Unused1
                );
        }
    }
    public class CloudShaderShadowmapVars : CSMShaderShadowmapVars
    {
    }


}
