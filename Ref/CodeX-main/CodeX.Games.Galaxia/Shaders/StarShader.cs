using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia.Shaders
{
    public class StarShader : Shader
    {

        private ShaderCodeVS GlowVS = GalaxiaShaders.GetCode<ShaderCodeVS>("StarGlowVS");
        private ShaderCodePS GlowPS = GalaxiaShaders.GetCode<ShaderCodePS>("StarGlowPS");
        private ShaderCodeVS LensVS = GalaxiaShaders.GetCode<ShaderCodeVS>("StarLensVS");
        private ShaderCodePS LensPS = GalaxiaShaders.GetCode<ShaderCodePS>("StarLensPS");
        private ShaderCodeVS SphereVS = GalaxiaShaders.GetCode<ShaderCodeVS>("StarSphereVS");
        private ShaderCodePS SpherePS = GalaxiaShaders.GetCode<ShaderCodePS>("StarSpherePS");

        private StarShaderVars Vars = new StarShaderVars();

        private ShaderPass GlowPass;
        private ShaderPass SpherePass;
        private ShaderPass LensPass;
        private ShaderTechnique MainTechnique;

        private ShaderTexture RevealTexture = new ShaderTexture("RevealTexture");
        private ShaderTexture BackgroundTexture = new ShaderTexture("BackgroundTexture");
        private ShaderTexture NoiseTexture1 = new ShaderTexture("NoiseTexture1");
        private ShaderTexture NoiseTexture2 = new ShaderTexture("NoiseTexture2");

        private GalaxyShader GalaxyShader = GalaxiaShaders.Get<GalaxyShader>();//used to get the reveal texture for the current galaxy
        


        public StarShader()
        {
            Name = "StarShader";
            Order = -1;//render before orbits, rings etc in Galactic3 bucket

            GlowVS.InitTextures(RevealTexture);
            GlowPS.InitTextures(RevealTexture);
            LensPS.InitTextures(RevealTexture, BackgroundTexture, NoiseTexture1, NoiseTexture2);
            SpherePS.InitTextures(null, null, null, NoiseTexture2);

            GlowVS.InitVars(Vars);
            GlowPS.InitVars(Vars);
            LensVS.InitVars(Vars);
            LensPS.InitVars(Vars);
            SphereVS.InitVars(Vars);
            SpherePS.InitVars(Vars);

            GlowPass = new ShaderPass(GlowVS, GlowPS);
            LensPass = new ShaderPass(LensVS, LensPS);
            SpherePass = new ShaderPass(SphereVS, SpherePS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(GlowPass, LensPass, SpherePass);
            Techniques[MainTechnique.Name] = MainTechnique;

            AllCode = new ShaderCode[]
            {
                GlowVS,
                GlowPS,
                LensVS,
                LensPS,
                SphereVS,
                SpherePS,
            };
            VarBuffers[Vars.Name] = Vars;

        }

        public override Shader Create()
        {
            return new StarShader();
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            //glow: big volume glowing of entire system area
            //sphere: star surface and corona etc
            //lens: gravitational lens

            var ent = inst.Inst.EntityRef;
            var camrel = inst.Inst.WorldMatrix.Translation;
            Vars.ViewProj.Set(ref proj.Params.ViewProjMatrix);

            var revealtex = (GpuTexture)null;
            var revso = new Vector4(1, 1, 0, 0);
            if (proj.Level is Galaxy galaxy)
            {
                var galaxyshader = Renderer.RenderableCache.GetRenderableShader(GalaxyShader)?.Shader as GalaxyShader;
                if (galaxyshader?.CurrentGalaxy == galaxy)
                {
                    revealtex = galaxyshader.Reveal;//this will be problematic when background is active!
                    revso = galaxyshader.RevealScaleOffset;
                }
            }
            RevealTexture.Update(revealtex?.SRV, Renderer.RenderStates.SSClampLinear);
            Vars.UseRevealTexture.Set(0u);// (revealtex != null) ? 1u : 0u);
            Vars.RevealScaleOffset.Set(ref revso);

            if (ent is StarSystem system)//rendered in the galaxy projection
            {
                ref var d = ref system.Data;
                var curTime = system.OrbitCurrentTime;//naughty

                UpdateStarVars(ref d, curTime);

                RenderGlow(context, camrel, ref d.Colour, d.Base.PointSize, d.Base.PointShine, ref d.SizeAge);

                if (d.SubType != StarType.None)
                {
                    var suboff = d.Orientation.Multiply(system.SubOffset);

                    RenderGlow(context, camrel + suboff, ref d.SubColour, d.SubSizeAge.X, d.SubShine, ref d.SubSizeAge);
                }

                return true;
            }

            if (ent is Star star)//for individual stars in a star system
            {
                ref var d = ref star.System.Data;
                var curTime = star.System.OrbitCurrentTime;//naughty
                var camrelg = camrel * 0.0001f;//for some reason we're using galaxy units to render stars

                UpdateStarVars(ref d, curTime);

                var notenv = view.Params.Type != SceneViewType.EnviroMap;
                var bh = (star.Type == StarType.BlackHole);
                var ns = (star.Type == StarType.NeutronStar);

                if (bh || ns)
                {
                    RenderLens(context, camrel, ref star.Colour, ref d.StellarRadii, proj, ref inst);
                }

                RenderGlow(context, camrelg, ref star.Colour, star.PointSize, star.Shine, ref star.SizeAge);

                if (notenv && !bh)
                {
                    RenderSphere(context, camrel, ref star.Colour, star.Radius, ref inst);
                }

            }

            return true;

            //return base.Render(context, view, ref inst);
        }


        private void UpdateStarVars(ref StarData d, double curTime)
        {
            var osao = new Vector4(1, 1, 0, 0);
            var accrSize = new Vector4(d.AccretionSize, d.AccretionInner, 0, 0);
            var animTime1 = FloatUtil.Frac(curTime * d.AccretionPeriod);
            var animTime = new Vector4(animTime1, 0, 0, 0);

            Vars.StarOrientation.Set(ref d.Orientation);
            Vars.StarOrientationInv.Set(ref d.OrientationInv);
            Vars.OutputScaleAndOffset.Set(ref osao);
            Vars.StarAccretionSize.Set(ref accrSize);
            Vars.AccretionVars1.Set(ref d.AccretionVars1);
            Vars.AccretionVars2.Set(ref d.AccretionVars2);
            Vars.AccretionVars3.Set(ref d.AccretionVars3);
            Vars.AccretionVars4.Set(ref d.AccretionVars4);
            Vars.AnimationTime.Set(ref animTime);

        }

        private void RenderGlow(DeviceContext context, Vector3 camrel, ref ColourF col, float ptsize, float ptshine, ref Vector2 sizeAge)
        {

            var cubeMesh = Renderer.RenderShapes.InvertedCube;
            var fades = SpaceTypes.GetPointFades(SpaceType.Star);

            var adst = camrel.Length() / sizeAge.X;
            var fade = FloatUtil.Saturate((adst - fades.Y) / (fades.X - fades.Y));
            var starPos = new Vector4(camrel, 1.0f);
            var starSizeAge = new Vector4(sizeAge.X, sizeAge.Y, 1.0f, 0.0f);
            var pointData = new Vector4(ptsize, 1.0f, ptshine, 1.0f);
            var fovf = new Vector4(1, 1, 1.0f, fade);//z: fov+0.1
            var rads = Vector4.Zero;

            Vars.PointData.Set(ref pointData);
            Vars.FovFades.Set(ref fovf);
            Vars.StarColour.Set(ref col);
            Vars.StarSizeAge.Set(ref starSizeAge);
            Vars.StarPosition.Set(ref starPos);
            Vars.StarStellarRadii.Set(ref rads);

            SetCurrentPass(context, GlowPass);
            SetInputLayout(context, cubeMesh.VertexLayout);
            context.Rasterizer.State = Renderer.RenderStates.RSSolid;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
            cubeMesh.Render(context);

        }

        private void RenderLens(DeviceContext context, Vector3 camrel, ref ColourF col, ref Vector4 rads, RenderableSceneViewProjection proj, ref RenderableMeshInst inst)
        {
            var bgtex = (RenderableTexture)null;
            if (proj.Level is StarSystem projsystem)
            {
                bgtex = Renderer.RenderableCache.GetRenderableTexture(projsystem.Background?.Texture);
            }
            BackgroundTexture.Update(bgtex);

            var cubeMesh = Renderer.RenderShapes.InvertedCube;
            var starPos = new Vector4(camrel, 1.0f);
            var fade = 1.0f;// FloatUtil.Saturate((adst - fmid) / (fmin - fmid));
            var fovf = new Vector4(1, 1, 1, fade);

            Vars.FovFades.Set(ref fovf);
            Vars.StarColour.Set(ref col);
            Vars.StarPosition.Set(ref starPos);
            Vars.StarStellarRadii.Set(ref rads);

            var ntex1 = inst.Mesh.GetTexture(0);
            if (NoiseTexture1.Update(ntex1) == ShaderTextureStatus.NotLoaded) return;
            var ntex2 = inst.Mesh.GetTexture(1);
            if (NoiseTexture2.Update(ntex2) == ShaderTextureStatus.NotLoaded) return;

            SetCurrentPass(context, LensPass);
            SetInputLayout(context, cubeMesh.VertexLayout);
            context.Rasterizer.State = Renderer.RenderStates.RSSolid;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
            cubeMesh.Render(context);

        }

        private void RenderSphere(DeviceContext context, Vector3 camrel, ref ColourF col, float rad, ref RenderableMeshInst inst)
        {
            var adst = camrel.Length() / rad;
            var fmin = 100.0f;//will be max brightness closer than this
            var fmid = 200.0f;//brightness will only be 1.0 beyond this
            var fmax = 1000.0f;//don't bother rendering at all past this
            if (adst > fmax) return;

            var cubeMesh = Renderer.RenderShapes.InvertedCube;
            var starPos = new Vector4(camrel, 1.0f);
            var rads = new Vector4(rad, 0, 0, 0);
            var fade = FloatUtil.Saturate((adst - fmid) / (fmin - fmid));
            var fovf = new Vector4(1, 1, 1, fade);

            Vars.FovFades.Set(ref fovf);
            Vars.StarColour.Set(ref col);
            Vars.StarPosition.Set(ref starPos);
            Vars.StarStellarRadii.Set(ref rads);

            var ntex = inst.Mesh.GetTexture(2);
            if (NoiseTexture2.Update(ntex) == ShaderTextureStatus.NotLoaded) return;

            SetCurrentPass(context, SpherePass);
            SetInputLayout(context, cubeMesh.VertexLayout);
            context.Rasterizer.State = Renderer.RenderStates.RSSolid;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
            cubeMesh.Render(context);

        }

    }
    public class StarShaderVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 ViewProj;
        float4 StarOrientation;
        float4 StarOrientationInv;
        float4 OutputScaleAndOffset;
        float4 PointData;
        float4 Fovf;
        float4 StarColour;
        float4 StarSizeAge;
        float4 StarPosition;
        float4 StarStellarRadii;
        float4 StarAccretionSize; //x: outer rad (m), y: inner rad (schwarzschild units)
        float4 AccretionVars1; //x: spiral, y: spiralrange, z: rmult, w: alphamult
        float4 AccretionVars2; //xy: s3 UV mult, zw: s4 UV mult
        float4 AccretionVars3; //x: s1add, y: s1mult, z: s3mult, w: s4mult
        float4 AccretionVars4; //x: brightness, y: inner rad blend factor, z: outer rad blend factor
        float4 AnimationTime;
        uint UseRevealTexture;
        uint StarUnused1;
        uint StarUnused2;
        uint StarUnused3;
        */
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar StarOrientation = new ShaderVar(ShaderVarType.Float4, "StarOrientation");
        public ShaderVar StarOrientationInv = new ShaderVar(ShaderVarType.Float4, "StarOrientationInv");
        public ShaderVar OutputScaleAndOffset = new ShaderVar(ShaderVarType.Float4, "OutputScaleAndOffset");
        public ShaderVar PointData = new ShaderVar(ShaderVarType.Float4, "PointData");
        public ShaderVar FovFades = new ShaderVar(ShaderVarType.Float4, "FovFades");
        public ShaderVar StarColour = new ShaderVar(ShaderVarType.Float4, "StarColour");
        public ShaderVar StarSizeAge = new ShaderVar(ShaderVarType.Float4, "StarSizeAge");
        public ShaderVar StarPosition = new ShaderVar(ShaderVarType.Float4, "StarPosition");
        public ShaderVar StarStellarRadii = new ShaderVar(ShaderVarType.Float4, "StarStellarRadii");
        public ShaderVar StarAccretionSize = new ShaderVar(ShaderVarType.Float4, "StarAccretionSize");
        public ShaderVar AccretionVars1 = new ShaderVar(ShaderVarType.Float4, "AccretionVars1");
        public ShaderVar AccretionVars2 = new ShaderVar(ShaderVarType.Float4, "AccretionVars2");
        public ShaderVar AccretionVars3 = new ShaderVar(ShaderVarType.Float4, "AccretionVars3");
        public ShaderVar AccretionVars4 = new ShaderVar(ShaderVarType.Float4, "AccretionVars4");
        public ShaderVar AnimationTime = new ShaderVar(ShaderVarType.Float4, "AnimationTime");
        public ShaderVar RevealScaleOffset = new ShaderVar(ShaderVarType.Float4, "RevealScaleOffset");
        public ShaderVar UseRevealTexture = new ShaderVar(ShaderVarType.UInt, "UseRevealTexture");
        public ShaderVar StarUnused1 = new ShaderVar(ShaderVarType.UInt, "StarUnused1");
        public ShaderVar StarUnused2 = new ShaderVar(ShaderVarType.UInt, "StarUnused2");
        public ShaderVar StarUnused3 = new ShaderVar(ShaderVarType.UInt, "StarUnused3");

        public StarShaderVars()
        {
            Name = "StarVars";
            Init(true,
                ViewProj,
                StarOrientation,
                StarOrientationInv,
                OutputScaleAndOffset,
                PointData,
                FovFades,
                StarColour,
                StarSizeAge,
                StarPosition,
                StarStellarRadii,
                StarAccretionSize,
                AccretionVars1,
                AccretionVars2,
                AccretionVars3,
                AccretionVars4,
                AnimationTime,
                RevealScaleOffset,
                UseRevealTexture,
                StarUnused1,
                StarUnused2,
                StarUnused3
                );
        }
    }



    public class StarPiece : Piece
    {

        public static Mesh StarMesh;
        public static Mesh FlareMesh;
        public static Piece Piece;
        public static Texture NoiseTexture1;//one channel, high frequency tiled noise
        public static Texture NoiseTexture2;//rgba, medium frequency tiled noise



        static StarPiece()
        {

            var noise = NoiseEx.IQNoise2DALUTiled2;
            NoiseTexture1 = Texture.Create("StarNoise1", 1024, 1024, (uv) => 
            { 
                var n1 = noise(uv, 1);
                var n2 = noise(uv, 5);
                var n3 = noise(uv, 9);
                var n4 = noise(uv + new Vector2(n1 * 0.15f, n2 * 0.15f), 31) * (0.5f * (0.75f + n3 * 0.25f));
                var n5 = noise(uv + new Vector2(n2 * 0.09f, n1 * 0.09f), 57) * (0.3f * (0.75f + n1 * 0.25f));
                var n6 = noise(uv + new Vector2(n3 * 0.05f, n4 * 0.05f), 96) * (0.6f * (0.75f + n2 * 0.25f));
                var n7 = noise(uv + new Vector2(n4 * 0.07f, n3 * 0.07f), 212) * (0.7f * (0.25f + n5 * 0.95f));
                var n8 = noise(uv + new Vector2(n5 * 0.02f, n4 * 0.02f), 420) * (1.0f * (0.01f + n7 * 1.00f));
                n1 = MathF.Abs(n1 - 0.1f) * 1.0f - 0.1f;
                n2 = MathF.Abs(n2 + 0.1f) * 1.0f;
                n3 = MathF.Abs(n3 - 0.1f) * 1.0f;
                var v = n1 + n2 + n3 + n4 + n5 + n6 + n7 + n8;
                return new Colour(v, v, v, 1);
            });
            NoiseTexture2 = Texture.Create("StarNoise2", 1024, 1024, (uv) =>
            {
                var n1 = noise(uv, 3);
                var n2 = noise(uv + new Vector2(0.3f, 0.1f), 5) * 0.9f;
                var n3 = noise(uv + new Vector2(0.7f, 0.4f), 7) * 0.8f;
                var n4 = noise(uv + new Vector2(0.15f, 0.21f), 23) * 0.7f;
                var n5 = noise(uv + new Vector2(0.19f, 0.09f), 37) * 0.6f;
                var n6 = noise(uv + new Vector2(0.45f, 0.05f), 76) * 0.5f;
                var n7 = noise(uv + new Vector2(0.55f, 0.12f), 116) * 0.4f;
                var n8 = noise(uv + new Vector2(0.23f, 0.42f), 195) * 0.3f;
                var n9 = noise(uv + new Vector2(0.83f, 0.38f), 301) * 0.2f;
                var v1 = n1 + n2 + n4 + n6 + n7 + n9 + 0.5f;
                var v2 = n2 + n3 + n4 + n5 + n7 + n8 + 0.5f;
                var v3 = n1 + n3 + n5 + n6 + n8 + n9 + 0.5f;
                return new Colour(v1, v2, v3, 1);
            });

            StarMesh = Shape.CreateQuad();//this is just a placeholder, StarShader renders its own meshes etc.
            StarMesh.Shader = GalaxiaShaders.Get<StarShader>();
            StarMesh.SetShaderBucket(ShaderBucket.Galactic3);
            StarMesh.Textures = new[] { NoiseTexture1, NoiseTexture2, NoiseEx.Perm };

            FlareMesh = Shape.CreateQuad();//this is just a placeholder, FlareShader renders its own meshes etc.
            FlareMesh.Shader = GalaxiaShaders.Get<FlareShader>();
            FlareMesh.SetShaderBucket(ShaderBucket.LensFlares);

            Piece = new StarPiece();
        }

        public StarPiece() : base(1e30f, StarMesh, FlareMesh)
        { }

    }


}
