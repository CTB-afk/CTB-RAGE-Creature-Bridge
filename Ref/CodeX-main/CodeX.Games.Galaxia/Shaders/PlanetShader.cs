using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.Galaxia.Shaders
{
    public class PlanetShader : Shader
    {
        private ShaderCodeVS VoxelVSD = GalaxiaShaders.GetCode<ShaderCodeVS>("PlanetVoxelVSD");
        private ShaderCodeVS VoxelVSF = GalaxiaShaders.GetCode<ShaderCodeVS>("PlanetVoxelVSF");
        private ShaderCodeVS VoxelVSS = GalaxiaShaders.GetCode<ShaderCodeVS>("PlanetVoxelVSS");
        private ShaderCodePS VoxelPSD = GalaxiaShaders.GetCode<ShaderCodePS>("PlanetVoxelPSD");
        private ShaderCodePS VoxelPSF = GalaxiaShaders.GetCode<ShaderCodePS>("PlanetVoxelPSF");
        private ShaderCodePS VoxelPSS = GalaxiaShaders.GetCode<ShaderCodePS>("PlanetVoxelPSS");

        public ShaderTechnique VoxelForward = new ShaderTechnique("VoxelForward");
        public ShaderTechnique VoxelDeferred = new ShaderTechnique("VoxelDeferred");
        public ShaderTechnique VoxelShadow = new ShaderTechnique("VoxelShadow");

        public PlanetShaderInstVars InstVars = new PlanetShaderInstVars();
        public PlanetShaderSceneVars SceneVars = new PlanetShaderSceneVars();
        public PlanetShaderShadowmapVars ShadowmapVars = new PlanetShaderShadowmapVars();

        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");


        public PlanetShader()
        {
            Name = "Planet";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[ShadowmapVars.Name] = ShadowmapVars;

            AllCode = new ShaderCode[]
            {
                VoxelVSD,
                VoxelVSF,
                VoxelVSS,
                VoxelPSD,
                VoxelPSF,
                VoxelPSS,
            };

            VoxelVSD.RequiredVertexLayout = new VertexLayout("PPNNCC");
            VoxelVSF.RequiredVertexLayout = new VertexLayout("PPNNCC");
            VoxelVSS.RequiredVertexLayout = new VertexLayout("PPNNCC");

            VoxelVSD.InitVars(InstVars, SceneVars, ShadowmapVars);
            VoxelVSF.InitVars(InstVars, SceneVars, ShadowmapVars);
            VoxelVSS.InitVars(InstVars, SceneVars, ShadowmapVars);
            VoxelPSD.InitVars(InstVars, SceneVars, ShadowmapVars);
            VoxelPSF.InitVars(InstVars, SceneVars, ShadowmapVars);
            VoxelPSS.InitVars(InstVars, SceneVars, ShadowmapVars);

            //VoxelVSD.InitTextures();
            //VoxelVSF.InitTextures();
            //VoxelVSS.InitTextures();
            //VoxelPSD.InitTextures();
            VoxelPSF.InitTextures(Shadowmap);
            //VoxelPSS.InitTextures();

            VoxelForward.Init(new ShaderPass(VoxelVSF, VoxelPSF));
            VoxelDeferred.Init(new ShaderPass(VoxelVSD, VoxelPSD));
            VoxelShadow.Init(new ShaderPass(VoxelVSS, VoxelPSS));

            Techniques[VoxelForward.Name] = VoxelForward;
            Techniques[VoxelDeferred.Name] = VoxelDeferred;
            Techniques[VoxelShadow.Name] = VoxelShadow;


        }
        public override Shader Create()
        {
            return new PlanetShader();
        }
        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            switch (view.Shading)
            {
                case SceneViewShading.LDR:
                case SceneViewShading.Forward: return VoxelForward;
                case SceneViewShading.Deferred: return VoxelDeferred;
                case SceneViewShading.DepthOnly: return VoxelShadow;
                default: return null;
            }
        }
        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            var pnode = inst.Inst.EntityRef as SpaceNode;
            var lod = (pnode != null) ? pnode.IsLod : false;
            var ds = lod ? 1.0f : 0.0001f;

            InstVars.Proj.Set(ref proj.Params.ProjMatrix);
            InstVars.DepthScale.Set(ds);

            return base.Render(context, view, ref inst);
        }
        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            if ((view.Shading == SceneViewShading.LDR) || (view.Shading == SceneViewShading.Forward))
            {
                //update lighting info for forward shading, incl shadowmap/envmap
                var scene = view.Item.Scene;
                var csm = view.DefaultCSMShadowmap;
                var dir = scene.DefaultDirectionalLight;
                var amb = scene.DefaultAmbientLight;
                var ambx = amb.Params.AmbientBasisX;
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
            //InstVars.ViewInv.Set(ref view.LocalProjection.Params.ViewInvMatrix);
            return true;
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.World.Set(ref inst.Inst.WorldMatrix);
            InstVars.RelInv.Set(ref inst.Inst.RelInvMatrix);

            var node = inst.Inst.EntityRef as SpaceNode;
            if (node != null)
            {
                InstVars.EdgeFactorsP.Set(ref node.EdgeFactorsPRender);
                InstVars.EdgeFactorsN.Set(ref node.EdgeFactorsNRender);
                InstVars.LodBlendFactor.Set(0.0f);//TODO!
            }

            return true;
        }


    }



    public class PlanetShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar Proj = new ShaderVar(ShaderVarType.Float4x4, "Proj");
        public ShaderVar RelInv = new ShaderVar(ShaderVarType.Float4x4, "RelInv");
        public ShaderVar EdgeFactorsP = new ShaderVar(ShaderVarType.Float3, "EdgeFactorsP");
        public ShaderVar LodBlendFactor = new ShaderVar(ShaderVarType.Float, "LodBlendFactor");
        public ShaderVar EdgeFactorsN = new ShaderVar(ShaderVarType.Float3, "EdgeFactorsN");
        public ShaderVar DepthScale = new ShaderVar(ShaderVarType.Float, "DepthScale");

        public PlanetShaderInstVars()
        {
            Name = "PlanetShaderInstVars";
            Init(true,
                WorldViewProj,
                WorldView,
                World,
                Proj,
                RelInv,
                EdgeFactorsP,
                LodBlendFactor,
                EdgeFactorsN,
                DepthScale
                );
        }
    }
    public class PlanetShaderSceneVars : ShaderVarBuffer
    {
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
        public PlanetShaderSceneVars()
        {
            Name = "PlanetShaderSceneVars";
            Init(true,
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
    public class PlanetShaderShadowmapVars : CSMShaderShadowmapVars
    {
    }

}
