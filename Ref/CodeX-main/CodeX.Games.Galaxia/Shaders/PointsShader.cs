using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System.Numerics;

namespace CodeX.Games.Galaxia.Shaders
{
    public class PointsShader : Shader
    {
        public ShaderCodeVS PointsVS = GalaxiaShaders.GetCode<ShaderCodeVS>("PointsVS");
        public ShaderCodePS PointsPS = GalaxiaShaders.GetCode<ShaderCodePS>("PointsPS");

        public ShaderTexture Instances = new ShaderTexture("Instances");
        public ShaderTexture RevealTexture = new ShaderTexture("RevealTexture");

        public PointsShaderInstVars InstVars = new PointsShaderInstVars();
        public PointsShaderSceneVars SceneVars = new PointsShaderSceneVars();

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");

        private GalaxyShader GalaxyShader = GalaxiaShaders.Get<GalaxyShader>();//used to get the reveal texture for the current galaxy


        public PointsShader()
        {
            Name = "PointsShader";
            Order = 1;

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[SceneVars.Name] = SceneVars;

            AllCode = new ShaderCode[]
            {
                PointsVS,
                PointsPS,
            };

            PointsVS.RequiredVertexLayout = new VertexLayout("PT");

            PointsVS.InitVars(InstVars, SceneVars);
            PointsPS.InitVars(InstVars, SceneVars);

            PointsVS.InitTextures(Instances);
            PointsPS.InitTextures(RevealTexture);

            MainTechnique.Init(new ShaderPass(PointsVS, PointsPS));

            Techniques[MainTechnique.Name] = MainTechnique;

        }


        public override Shader Create()
        {
            return new PointsShader();
        }

        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            return MainTechnique;
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            SceneVars.ViewProj.Set(ref proj.Params.ViewProjMatrix);
            SceneVars.ViewInv.Set(ref proj.Params.ViewInvMatrix);

            var revealtex = (GpuTexture)null;
            var revso = new Vector4(1, 1, 0, 0);
            if ((proj.InBackground == false) && (proj.Level is Galaxy galaxy))//TODO: make this work for lodnodes
            {
                var galaxyshader = Renderer.RenderableCache.GetRenderableShader(GalaxyShader)?.Shader as GalaxyShader;
                if (galaxyshader?.CurrentGalaxy == galaxy)
                {
                    revealtex = galaxyshader.Reveal;
                    revso = galaxyshader.RevealScaleOffset;
                }
            }
            InstVars.UseReveal.Set((revealtex != null) ? 1u : 0u);
            InstVars.RevealScaleOffset.Set(ref revso);
            RevealTexture.Update(revealtex?.SRV, Renderer.RenderStates.SSClampLinear);

            return base.Render(context, view, ref inst);
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            var ibuf = inst.GetInstanceBuffer();
            var isrv = ibuf?.Buffer?.SRV;
            if (isrv == null) return false;
            if (ibuf.StructLayout != 3) return false;

            InstVars.World.Set(ref inst.Inst.WorldMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.ShadingMode.Set(0u);//TODO: different shading modes
            InstVars.PushToBack.Set(1u);//TODO: different Z modes

            Instances.Update(isrv);

            return true;
        }


    }

    public class PointsShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar ShadingMode = new ShaderVar(ShaderVarType.UInt, "ShadingMode");
        public ShaderVar PushToBack = new ShaderVar(ShaderVarType.UInt, "PushToBack");
        public ShaderVar UseReveal = new ShaderVar(ShaderVarType.UInt, "UseReveal");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar RevealScaleOffset = new ShaderVar(ShaderVarType.Float4, "RevealScaleOffset");

        public PointsShaderInstVars()
        {
            Name = "PointsInstVars";
            Init(true,
                World,
                WorldView,
                WorldViewProj,
                ShadingMode,
                PushToBack,
                UseReveal,
                Unused1,
                RevealScaleOffset);
        }
    }
    public class PointsShaderSceneVars : ShaderVarBuffer
    {
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewInv = new ShaderVar(ShaderVarType.Float4x4, "ViewInv");

        public PointsShaderSceneVars()
        {
            Name = "PointsSceneVars";
            Init(true,
                ViewProj,
                ViewInv);
        }
    }
    public struct PointsShaderInstance
    {
        public Vector4 Position;
        public Vector4 Extents;//xy=size, zw=offset
        public Vector4 Colour;//rgb, a=point shine or alpha
        public Vector4 Fades;//xy=near fade begin/end, zw=far fade begin/end

        public Vector3 GetPosition()
        {
            return Position.XYZ();
        }
    }

}
