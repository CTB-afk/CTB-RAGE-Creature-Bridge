using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using SharpDX.Direct3D11;

namespace CodeX.Core.Shaders
{
    public class BackgroundShader : Shader
    {
        public ShaderCodeVS BackgroundVS = CoreShaders.GetCode<ShaderCodeVS>("BackgroundVS");
        public ShaderCodePS BackgroundPS = CoreShaders.GetCode<ShaderCodePS>("BackgroundPS");

        public BackgroundShaderVars BackgroundVars = new BackgroundShaderVars();

        public ShaderTexture BackgroundMap = new ShaderTexture("BackgroundMap");

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");



        public BackgroundShader()
        {
            Name = "BackgroundShader";
            Order = -1000000;//try to render this before anything else

            VarBuffers[BackgroundVars.Name] = BackgroundVars;

            AllCode = new ShaderCode[]
            {
                BackgroundVS,
                BackgroundPS,
            };

            BackgroundVS.RequiredVertexLayout = new VertexLayout("P");

            BackgroundVS.InitVars(BackgroundVars);
            BackgroundPS.InitVars(BackgroundVars);

            BackgroundPS.InitTextures(BackgroundMap);

            MainTechnique.Init(new ShaderPass(BackgroundVS, BackgroundPS));

            Techniques[MainTechnique.Name] = MainTechnique;
        }

        public override Shader Create()
        {
            return new BackgroundShader();
        }


        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            return MainTechnique;
        }

        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            var bg = inst.Inst.EntityRef as BackgroundBox;
            if (bg == null) return true;
            if (bg.ShouldRender == false) return true;

            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            BackgroundVars.ViewProj.Set(ref proj.Params.ViewProjMatrix);

            BackgroundMap.Update(inst.Mesh.GetTexture(0));

            return base.Render(context, view, ref inst);
        }

    }

    public class BackgroundShaderVars : ShaderVarBuffer
    {
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");

        public BackgroundShaderVars()
        {
            Name = "BackgroundVars";
            Init(true,
                ViewProj);
        }
    }


}
