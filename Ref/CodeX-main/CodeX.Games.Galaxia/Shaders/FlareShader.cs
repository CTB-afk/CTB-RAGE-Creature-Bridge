using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia.Shaders
{
    public class FlareShader : Shader
    {
        private ShaderCodeVS FlareVS = GalaxiaShaders.GetCode<ShaderCodeVS>("FlareVS");
        private ShaderCodePS FlarePS = GalaxiaShaders.GetCode<ShaderCodePS>("FlarePS");
        private FlareShaderVars Vars = new FlareShaderVars();
        private ShaderPass FlarePass;
        private ShaderTechnique MainTechnique;
        private ShaderTexture SceneDepth = new ShaderTexture("SceneDepth");


        public FlareShader()
        {
            Name = "FlareShader";
            Order = 1000000;//try render this last

            FlareVS.InitTextures(SceneDepth);
            FlareVS.InitVars(Vars);
            FlarePS.InitVars(Vars);
            FlarePass = new ShaderPass(FlareVS, FlarePS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(FlarePass);
            Techniques[MainTechnique.Name] = MainTechnique;
            AllCode = new ShaderCode[]
            {
                FlareVS,
                FlarePS,
            };
            VarBuffers[Vars.Name] = Vars;
        }

        public override Shader Create()
        {
            return new FlareShader();
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Params.Type != SceneViewType.Screen) return true;//this is a hack

            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            var ent = inst.Inst.EntityRef;
            var camrel = inst.Inst.WorldMatrix.Translation;

            if (ent is StarSystem system)//rendered in the galaxy projection
            {
                ref var d = ref system.Data;
                var flareSize = d.StellarRadii.X * 0.0001f;
                var colour1 = system.FlareColour;
                var colour2 = system.FlareColourSub;

                RenderFlare(context, view, proj, camrel, flareSize, colour1, d.Type);


                if (d.SubType != StarType.None)
                {
                    var suboff = d.Orientation.Multiply(system.SubOffset);
                    flareSize = d.SubRadius * 0.0001f;

                    RenderFlare(context, view, proj, camrel + suboff, flareSize, colour2, d.SubType);

                }

                return true;
            }

            if (ent is Star star)//for individual stars in a star system
            {
                camrel = camrel * 0.0001f;//for some reason we're using galaxy units to render stars
                var flareSize = star.Radius * 0.0001f;
                var colour = star.FlareColour;

                RenderFlare(context, view, proj, camrel, flareSize, colour, star.Type);

                return true;
            }


            return true;
            //return base.Render(context, view, ref inst);
        }


        private void RenderFlare(DeviceContext context, RenderableSceneView view, RenderableSceneViewProjection proj, Vector3 cameraRel, float size, ColourF colour, StarType type)
        {
            if (colour.ToVector3() == default) return;

            var flareSizeX = 200000.0f;
            var flareSizeY = 10000.0f;
            var flareBright = 100000.0f;

            if (type == StarType.BlackHole)
            {
                size *= 10000.0f;
                colour *= 0.01f;
            }
            if (type == StarType.NeutronStar)
            {
                size *= 10.0f;
                flareSizeX *= 10000.0f;
                flareSizeY *= 10000.0f;
                flareBright *= 10000.0f;
            }

            var vdir = proj.Params.ViewMatrix.Column3().XYZ();
            var vdot = Vector3.Dot(vdir, Vector3.Normalize(cameraRel));
            if (vdot > 0.0f) return;

            var screenPos = proj.Params.ViewProjMatrix.MultiplyW(cameraRel);
            var screenh = view.Params.Height;
            var screenw = view.Params.Width;

            var dist = cameraRel.Length();

            var asize = size / Math.Max(dist, 1e-5f);
            //var psize = asize * screenh;


            //basic early culling
            //if (screenPos.Z < 0.0f) return;
            if ((screenPos.X - asize) > 1.0f) return;
            if ((screenPos.Y - asize) > 1.0f) return;
            if ((screenPos.X + asize) < -1.0f) return;
            if ((screenPos.Y + asize) < -1.0f) return;

            var minsize = 3.0f / screenh;
            var maxsize = 1.0f;//20.0f / screenh;
            var sizey = Math.Min(Math.Max(asize * 2.0f, minsize), maxsize);
            var sizex = Math.Min(Math.Max(asize * flareSizeX, 0.1f), 0.75f);
            var fade = FloatUtil.Saturate(flareBright * asize);
            var asizemin = 0.0001f;
            var asizemax = 0.05f;
            if (asize > asizemin) //fade out flare when apparent size is big..
            {
                var asizeblend = FloatUtil.Saturate(1.0f - ((asize - asizemin) / (asizemax - asizemin)));
	            fade *= (asizeblend * asizeblend);
            }
            var outputScaleAndOffset = new Vector4(sizex, sizey, screenPos.X, screenPos.Y);
            var outputFadeRad = new Vector4(fade, sizey, 0.0f, 0.0f);
            var sceneBufScaleOff = new Vector4(0.5f, -0.5f, 0.5f, 0.5f);

            var quadMesh = Renderer.RenderShapes.FullscreenQuad;
            var scenedepth = view.GetSceneDepthSRV();
            SceneDepth.Update(scenedepth, Renderer.RenderStates.SSClampLinear);

            Vars.OutputScaleAndOffset.Set(ref outputScaleAndOffset);
            Vars.OutputFadeRad.Set(ref outputFadeRad);
            Vars.FlareColour.Set(ref colour);
            Vars.SceneBufScaleAndOffset.Set(ref sceneBufScaleOff);


            SetCurrentPass(context, FlarePass);
            SetInputLayout(context, quadMesh.VertexLayout);
            context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSAdd;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableAll;
            quadMesh.Render(context);


            sizex = sizey * ((float)screenh / screenw);
            sizey = Math.Min(Math.Max(asize * flareSizeY, 0.07f), 0.3f);
            outputScaleAndOffset = new Vector4(sizex, sizey, screenPos.X, screenPos.Y);
            outputFadeRad = new Vector4(fade, sizex, 0.0f, 0.0f);
            Vars.OutputScaleAndOffset.Set(ref outputScaleAndOffset);
            Vars.OutputFadeRad.Set(ref outputFadeRad);
            Vars.Update(context);
            quadMesh.Render(context);

        }


    }
    public class FlareShaderVars : ShaderVarBuffer
    {
        /*
        float4 OutputScaleAndOffset;
        float4 OutputFadeRad;
        float4 FlareColour;
        float4 SceneBufScaleAndOffset;//viewport scale and offset values for sampling scene buffers
        */
        public ShaderVar OutputScaleAndOffset = new ShaderVar(ShaderVarType.Float4, "OutputScaleAndOffset");
        public ShaderVar OutputFadeRad = new ShaderVar(ShaderVarType.Float4, "OutputFadeRad");
        public ShaderVar FlareColour = new ShaderVar(ShaderVarType.Float4, "FlareColour");
        public ShaderVar SceneBufScaleAndOffset = new ShaderVar(ShaderVarType.Float4, "SceneBufScaleAndOffset");

        public FlareShaderVars()
        {
            Name = "FlareVars";
            Init(true,
                OutputScaleAndOffset,
                OutputFadeRad,
                FlareColour,
                SceneBufScaleAndOffset
                );
        }
    }

}
