using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia.Shaders
{
    public class GalaxyShader : Shader
    {
        public GpuTexture Accum;
        public GpuTexture Reveal;
        public GpuTexture Final;
        private RenderableMesh CubeMesh;
        private RenderableMesh QuadMesh;
        private IndexCache Galaxies;
        private Viewport Viewport;

        private static Setting ResolutionSetting = Settings.Register("Galaxia.GalaxyResolution", SettingType.Int, 768, true);//size of the galaxy render targets
        private static Setting CacheSizeSetting = Settings.Register("Galaxia.GalaxyGpuCacheSize", SettingType.Int, 64, true);//max number of galaxies to cache particles for
        private int MaxDustParticles = 16384;
        private int MaxGlowParticles = 16384;
        private int MaxJetsParticles = 4096;

        private ShaderComputeBuffer DustBuffer;
        private ShaderComputeBuffer GlowBuffer;
        private ShaderComputeBuffer JetsBuffer;
        private ShaderTexture FinalAccum = new ShaderTexture("FinalAccum");
        private ShaderTexture FinalReveal = new ShaderTexture("FinalReveal");
        private ShaderTexture UpscaleFinal = new ShaderTexture("UpscaleFinal");

        private ShaderCodeCS DustCS = GalaxiaShaders.GetCode<ShaderCodeCS>("GalaxyDustCS");
        private ShaderCodeCS GlowCS = GalaxiaShaders.GetCode<ShaderCodeCS>("GalaxyGlowCS");
        private ShaderCodeCS JetsCS = GalaxiaShaders.GetCode<ShaderCodeCS>("GalaxyJetsCS");
        private ShaderCodeVS AuraVS = GalaxiaShaders.GetCode<ShaderCodeVS>("GalaxyAuraVS");
        private ShaderCodePS AuraPS = GalaxiaShaders.GetCode<ShaderCodePS>("GalaxyAuraPS");
        private ShaderCodeVS DustVS = GalaxiaShaders.GetCode<ShaderCodeVS>("GalaxyDustVS");
        private ShaderCodePS DustPS = GalaxiaShaders.GetCode<ShaderCodePS>("GalaxyDustPS");
        private ShaderCodeVS GlowVS = GalaxiaShaders.GetCode<ShaderCodeVS>("GalaxyGlowVS");
        private ShaderCodePS GlowPS = GalaxiaShaders.GetCode<ShaderCodePS>("GalaxyGlowPS");
        private ShaderCodeVS JetsVS = GalaxiaShaders.GetCode<ShaderCodeVS>("GalaxyJetsVS");
        private ShaderCodePS JetsPS = GalaxiaShaders.GetCode<ShaderCodePS>("GalaxyJetsPS");
        private ShaderCodeVS FinalVS = GalaxiaShaders.GetCode<ShaderCodeVS>("GalaxyFinalVS");
        private ShaderCodePS FinalPS = GalaxiaShaders.GetCode<ShaderCodePS>("GalaxyFinalPS");
        private ShaderCodeVS UpscaleVS = CoreShaders.GetCode<ShaderCodeVS>("UpscaleVS");
        private ShaderCodePS UpscalePS = CoreShaders.GetCode<ShaderCodePS>("UpscalePS");

        private GalaxyShaderVars Vars = new GalaxyShaderVars();

        private ShaderPass DustUpdatePass;
        private ShaderPass GlowUpdatePass;
        private ShaderPass JetsUpdatePass;
        private ShaderPass AuraPass;
        private ShaderPass DustPass;
        private ShaderPass GlowPass;
        private ShaderPass JetsPass;
        private ShaderPass FinalPass;
        private ShaderPass UpscalePass;
        private ShaderTechnique MainTechnique;

        private RenderableTexture DustTexture;
        private ShaderTexture DustTextureInput = new ShaderTexture("DustTexture");
        private GpuSBuffer<Vector4> DustTransformsBuffer;
        private ShaderTexture DustTransformsInput = new ShaderTexture("DustTransforms");

        public Galaxy CurrentGalaxy;//used to determine reveal texture for PointsShader
        public Vector4 RevealScaleOffset;//used to map screen space UV into reveal texture UV


        public GalaxyShader()
        {
            Name = "GalaxyShader";
            Order = 0;

            var res = ResolutionSetting.GetInt();
            var csize = CacheSizeSetting.GetInt();
            Galaxies = new IndexCache(csize);

            Viewport = new Viewport();
            Viewport.Width = (float)res;
            Viewport.Height = (float)res;
            Viewport.MinDepth = 0.0f;
            Viewport.MaxDepth = 1.0f;

            var psize = BufferUtil.GetStructSize<Particle>();//should be 64 (4x float4)
            DustBuffer = new ShaderComputeBuffer(psize, MaxDustParticles * csize);
            GlowBuffer = new ShaderComputeBuffer(psize, MaxGlowParticles * csize);
            JetsBuffer = new ShaderComputeBuffer(psize, MaxJetsParticles * csize);
            ComputeBuffers["DustBuffer"] = DustBuffer;
            ComputeBuffers["GlowBuffer"] = GlowBuffer;
            ComputeBuffers["JetsBuffer"] = JetsBuffer;

            DustCS.InitComputeOutputs(DustBuffer);
            GlowCS.InitComputeOutputs(GlowBuffer);
            JetsCS.InitComputeOutputs(JetsBuffer);
            DustVS.InitComputeInputs(DustBuffer);
            GlowVS.InitComputeInputs(GlowBuffer);
            JetsVS.InitComputeInputs(JetsBuffer);
            DustVS.InitTextures(null, DustTransformsInput);
            DustPS.InitTextures(DustTextureInput);
            FinalPS.InitTextures(FinalAccum, FinalReveal);
            UpscalePS.InitTextures(UpscaleFinal);

            DustCS.InitVars(Vars);
            GlowCS.InitVars(Vars);
            JetsCS.InitVars(Vars);
            AuraVS.InitVars(Vars);
            AuraPS.InitVars(Vars);
            DustVS.InitVars(Vars);
            DustPS.InitVars(Vars);
            GlowVS.InitVars(Vars);
            GlowPS.InitVars(Vars);
            JetsVS.InitVars(Vars);
            JetsPS.InitVars(Vars);
            FinalVS.InitVars(Vars);
            FinalPS.InitVars(Vars);

            DustUpdatePass = new ShaderPass(DustCS);
            GlowUpdatePass = new ShaderPass(GlowCS);
            JetsUpdatePass = new ShaderPass(JetsCS);
            AuraPass = new ShaderPass(AuraVS, AuraPS);
            DustPass = new ShaderPass(DustVS, DustPS);
            GlowPass = new ShaderPass(GlowVS, GlowPS);
            JetsPass = new ShaderPass(JetsVS, JetsPS);
            FinalPass = new ShaderPass(FinalVS, FinalPS);
            UpscalePass = new ShaderPass(UpscaleVS, UpscalePS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(DustUpdatePass, GlowUpdatePass, JetsUpdatePass, AuraPass, DustPass, GlowPass, JetsPass, FinalPass, UpscalePass);
            Techniques[MainTechnique.Name] = MainTechnique;
            
            AllCode = new ShaderCode[]
            {
                DustCS,
                GlowCS,
                JetsCS,
                AuraVS,
                AuraPS,
                DustVS,
                DustPS,
                GlowVS,
                GlowPS,
                JetsVS,
                JetsPS,
                FinalVS,
                FinalPS,
                UpscaleVS,
                UpscalePS,
            };
            VarBuffers[Vars.Name] = Vars;

        }

        public override Shader Create()
        {
            return new GalaxyShader();
        }


        public override void Init(Renderer renderer)
        {
            base.Init(renderer);
            var size = DataSize;

            var res = ResolutionSetting.GetInt();

            //include the size of the render buffers
            size += GpuTexture.EstimateVramUsage(res, res, SharpDX.DXGI.Format.R16G16B16A16_Float);
            size += GpuTexture.EstimateVramUsage(res, res, SharpDX.DXGI.Format.R16_Float);
            size += GpuTexture.EstimateVramUsage(res, res, SharpDX.DXGI.Format.R32G32B32A32_Float);

            CubeMesh = renderer.RenderShapes.InvertedCube;
            QuadMesh = renderer.RenderShapes.FullscreenQuad;
            FinalAccum.SamplerState = renderer.RenderStates.SSClampLinear;
            FinalReveal.SamplerState = renderer.RenderStates.SSClampLinear;

            DustTexture = new RenderableTexture();
            DustTexture.Init(GalaxyPiece.DustTexture);
            size += DustTexture.DataSize;

            size += GalaxyPiece.DustTransforms.Length * 16;

            DataSize = size;
        }
        public override void Load(Device d)
        {
            base.Load(d);

            var res = ResolutionSetting.GetInt();

            Accum = new GpuTexture(d, res, res, SharpDX.DXGI.Format.R16G16B16A16_Float);
            Reveal = new GpuTexture(d, res, res, SharpDX.DXGI.Format.R16_Float);
            Final = new GpuTexture(d, res, res, SharpDX.DXGI.Format.R32G32B32A32_Float);

            DustTexture.Load(d);
            DustTexture.Sampler = Renderer.RenderStates.SSClampAnisotropic;
            DustTexture.IsLoaded = true;

            DustTransformsBuffer = new GpuSBuffer<Vector4>(d, GalaxyPiece.DustTransforms, 16 * 6, 65536);

        }
        public override void Unload()
        {
            base.Unload();

            Accum?.Dispose();
            Reveal?.Dispose();
            Final?.Dispose();

            DustTexture?.Unload();

            DustTransformsBuffer?.Dispose();
        }



        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            //return base.Render(context, view, ref inst);
            var galaxy = inst.Inst.EntityRef as Galaxy;
            if (galaxy == null) return true;
            ref var d = ref galaxy.Data;
            var res = Viewport.Height;
            var hdrs = view.DeferredScene;
            var vpwh = (hdrs != null) ? new Vector2(hdrs.Width, hdrs.Height) : new Vector2(view.Width, view.Height);
            var vpfinal = new Viewport(0, 0, vpwh.X, vpwh.Y);
            var wvpmatrix = inst.Inst.WorldViewProjMatrix;
            var camrel = inst.Inst.WorldMatrix.Translation;
            var arad = d.Size.X / Math.Max(camrel.Length(), 1);
            if (arad < 10)
            {
                //try to adjust the rendering area to maximise pixels used by the galaxy.
                var spos = wvpmatrix.MultiplyW(Vector3.Zero).XY();
                var pspos = ((spos * new Vector2(0.5f, -0.5f) + new Vector2(0.5f)) * vpwh).Floor();//quantize this to try align everything to pixels
                var qspos = ((pspos / vpwh) - new Vector2(0.5f)) * new Vector2(2, -2);
                var prad = arad * vpwh.X;
                var psiz = prad * 1.3f;//this is a fudge factor to try account for perspective projection
                var vpsiz = Vector2.Min(new Vector2(Math.Max(res, psiz)), vpwh);
                var vpmin = pspos - (vpsiz * 0.5f);
                var vpmax = vpmin + vpsiz;
                var offs = Vector2.Zero;
                if (vpmin.X < 0) offs.X = -vpmin.X;
                if (vpmin.Y < 0) offs.Y = -vpmin.Y;
                if (vpmax.X > vpwh.X) offs.X = vpwh.X - vpmax.X;
                if (vpmax.Y > vpwh.Y) offs.Y = vpwh.Y - vpmax.Y;
                vpmin += offs;
                qspos += (offs / vpwh) * new Vector2(2, -2);
                var sfac = new Vector3(vpwh / vpsiz, 1);
                var trmat = Matrix4x4.CreateTranslation(new Vector3(-qspos, 0));
                var scmat = Matrix4x4.CreateScale(sfac);
                wvpmatrix = wvpmatrix * trmat * scmat;
                vpfinal = new Viewport(vpmin.X, vpmin.Y, vpsiz.X, vpsiz.Y);
            }
            var upscale = (vpfinal.Width != res) || (vpfinal.Height != res);
            RevealScaleOffset.X = vpwh.X / vpfinal.Width;
            RevealScaleOffset.Y = vpwh.Y / vpfinal.Height;
            RevealScaleOffset.Z = -vpfinal.X / vpfinal.Width;
            RevealScaleOffset.W = -vpfinal.Y / vpfinal.Height;

            void setFinalRenderTarget()
            {
                Renderer.SetSceneColourRenderTarget(context, view); //revert to the view's render target for the final pass
                context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
                context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
                context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
                context.Rasterizer.SetViewport(vpfinal);
            }

            var result = RenderGalaxy(context, galaxy.Seed, ref d, camrel, wvpmatrix, Viewport, setFinalRenderTarget, galaxy, upscale);

            Renderer.SetSceneColourRenderTarget(context, view);//make sure to reset final viewport

            return result;
        }

        public bool RenderGalaxy(DeviceContext context, Seed seed, ref GalaxyData d, Vector3 camrel, Matrix4x4 wvpmatrix, Viewport viewport, Action setFinalRenderTarget, Galaxy galaxy = null, bool upscale = false)
        {
            //get this galaxy's render id from the IndexCache
            //update particle caches if necessary (compute shader)
            //render particles and aura etc to Accum/Reveal buffers
            //blend Accum/Reveal into final render target

            CurrentGalaxy = galaxy;
            var id = Galaxies.Allocate(seed, out var wasCached);
            var dustCount = MaxDustParticles;//TODO: include dust particle count in galaxy definition!
            var glowCount = MaxGlowParticles;//TODO: include glow particle count in galaxy definition!
            var jetsCount = (d.CoreActivity > 0.0f) ? MaxJetsParticles : 0;//TODO: include jets particle count in galaxy definition!

            var dims = new Vector4(d.Size.X, d.Size.Y, d.BulgeSize.X, d.BulgeSize.Y);
            var tempsrads = new Vector4(d.InnerTemp, d.OuterTemp, d.InnerTempRad, d.OuterTempRad);
            var barspiral = new Vector4(d.BarAmount, d.SpiralEllipse, 0.0f, 0.0f);
            var spiraldat = new Vector4(d.SpiralAngle, d.SpiralBranchAmt, d.SpiralBranchRad, d.SpiralBranchAngle);
            var glowdata = new Vector4(d.GlowParticleSize, d.GlowCurve, d.GlowDensity, 0.0f);
            var dustdata1 = new Vector4(d.DustParticleSize, d.DustInnerRad, d.DustCurve, d.DustDensity);
            var dustdata2 = new Vector4(d.DustOffset, 0.0f, 0.0f, 0.0f);
            var jetdata1 = new Vector4(d.JetInnerOffset, d.JetLength, d.JetRadius, d.JetRotation);
            var jetdata2 = new Vector4(d.Irregularity, 0.0f, 0.0f, 0.0f);
            var campos = new Vector4(d.OrientationInv.Multiply(-camrel), camrel.Length());
            var pos = new Vector4(camrel, 1.0f);
            var outfade = new Vector4(1.0f, 0.0f, 0.0f, 0.0f);//item->FadeFullModel
            var outscaleoffs = new Vector4(viewport.Width / Viewport.Width, viewport.Height / Viewport.Height, 0.0f, 0.0f);


            //update vars
            Vars.WorldViewProj.Set(ref wvpmatrix);
            Vars.Position.Set(ref pos);
            Vars.Orientation.Set(ref d.Orientation);
            Vars.OrientationInv.Set(ref d.OrientationInv);
            Vars.Dimensions.Set(ref dims);
            Vars.JetColour.Set(ref d.JetColour);
            Vars.DustColour.Set(ref d.DustColour);
            Vars.AuraColour.Set(ref d.AuraColour);
            Vars.BulgeColour.Set(ref d.BulgeColour);
            Vars.WarpFactors.Set(ref d.WarpFactors);
            Vars.OffsetFactors.Set(ref d.OffsetFactors);
            Vars.TempsRads.Set(ref tempsrads);
            Vars.BarSpiral.Set(ref barspiral);
            Vars.SpiralData.Set(ref spiraldat);
            Vars.DustData1.Set(ref dustdata1);
            Vars.DustData2.Set(ref dustdata2);
            Vars.GlowData.Set(ref glowdata);
            Vars.JetData1.Set(ref jetdata1);
            Vars.JetData2.Set(ref jetdata2);
            Vars.CamPos.Set(ref campos);
            Vars.OutputFade.Set(ref outfade);
            Vars.OutputScaleAndOffset.Set(ref outscaleoffs);
            Vars.CacheIndex.Set((uint)id);
            Vars.CacheIndexDust.Set((uint)(id * MaxDustParticles));
            Vars.CacheIndexGlow.Set((uint)(id * MaxGlowParticles));
            Vars.CacheIndexJets.Set((uint)(id * MaxJetsParticles));




            if (wasCached == false)
            {
                //use compute shader to generate particles into the caches
                if (dustCount > 0)
                {
                    SetCurrentPass(context, DustUpdatePass);
                    context.Dispatch(dustCount / 128, 1, 1);
                }
                if (glowCount > 0)
                {
                    SetCurrentPass(context, GlowUpdatePass);
                    context.Dispatch(glowCount / 128, 1, 1);
                }
                if (jetsCount > 0)
                {
                    SetCurrentPass(context, JetsUpdatePass);
                    context.Dispatch(jetsCount / 128, 1, 1);
                }
            }


            //render into accum and reveal buffers
            context.OutputMerger.SetRenderTargets(null, Accum.RTV, Reveal.RTV);
            context.ClearRenderTargetView(Accum.RTV, Colour.Transparent);
            context.ClearRenderTargetView(Reveal.RTV, Colour.Transparent);
            context.Rasterizer.SetViewport(viewport);
            context.Rasterizer.State = Renderer.RenderStates.RSSolid;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSAdd;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableAll;
            DustTextureInput.Update(DustTexture);
            DustTransformsInput.Update(DustTransformsBuffer.SRV);
            SetCurrentPass(context, AuraPass);
            SetInputLayout(context, CubeMesh.VertexLayout);
            CubeMesh.Render(context);
            if (dustCount > 0)
            {
                SetCurrentPass(context, DustPass);
                SetInputLayout(context, CubeMesh.VertexLayout);
                CubeMesh.RenderInstanced(context, dustCount);
            }
            if (glowCount > 0)
            {
                SetCurrentPass(context, GlowPass);
                SetInputLayout(context, CubeMesh.VertexLayout);
                CubeMesh.RenderInstanced(context, glowCount);
            }
            if (jetsCount > 0)
            {
                SetCurrentPass(context, JetsPass);
                SetInputLayout(context, CubeMesh.VertexLayout);
                CubeMesh.RenderInstanced(context, jetsCount);
            }


            if (upscale)
            {
                Final.SetRenderTarget(context);
                context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
                context.OutputMerger.BlendState = Renderer.RenderStates.BSDisabled;
                context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
                context.Rasterizer.SetViewport(Viewport);
            }
            else
            {
                setFinalRenderTarget();
            }

            FinalAccum.Update(Accum.SRV, Renderer.RenderStates.SSClampLinear);
            FinalReveal.Update(Reveal.SRV, Renderer.RenderStates.SSClampLinear);
            SetCurrentPass(context, FinalPass);
            SetInputLayout(context, QuadMesh.VertexLayout);
            QuadMesh.Render(context);

            if (upscale)
            {
                setFinalRenderTarget();
                UpscaleFinal.Update(Final.SRV, Renderer.RenderStates.SSClampLinear);
                SetCurrentPass(context, UpscalePass);
                SetInputLayout(context, QuadMesh.VertexLayout);
                QuadMesh.Render(context);
            }

            UnbindResources(context);

            return true;
        }




        public struct Particle
        {
            public Quaternion Orientation;
            public Vector3 Position;
            public uint Transform;
            public Vector3 Size;
            public uint Type;
            public ColourF Colour;
        }


    }
    public class GalaxyShaderVars : ShaderVarBuffer
    {
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar Position = new ShaderVar(ShaderVarType.Float4, "Position");
        public ShaderVar Orientation = new ShaderVar(ShaderVarType.Float4, "Orientation");
        public ShaderVar OrientationInv = new ShaderVar(ShaderVarType.Float4, "OrientationInv");
        public ShaderVar Dimensions = new ShaderVar(ShaderVarType.Float4, "Dimensions");
        public ShaderVar JetColour = new ShaderVar(ShaderVarType.Float4, "JetColour");
        public ShaderVar DustColour = new ShaderVar(ShaderVarType.Float4, "DustColour");
        public ShaderVar AuraColour = new ShaderVar(ShaderVarType.Float4, "AuraColour");
        public ShaderVar BulgeColour = new ShaderVar(ShaderVarType.Float4, "BulgeColour");
        public ShaderVar WarpFactors = new ShaderVar(ShaderVarType.Float4, "WarpFactors");
        public ShaderVar OffsetFactors = new ShaderVar(ShaderVarType.Float4, "OffsetFactors");
        public ShaderVar TempsRads = new ShaderVar(ShaderVarType.Float4, "TempsRads");
        public ShaderVar BarSpiral = new ShaderVar(ShaderVarType.Float4, "BarSpiral");
        public ShaderVar SpiralData = new ShaderVar(ShaderVarType.Float4, "SpiralData");
        public ShaderVar DustData1 = new ShaderVar(ShaderVarType.Float4, "DustData1");
        public ShaderVar DustData2 = new ShaderVar(ShaderVarType.Float4, "DustData2");
        public ShaderVar GlowData = new ShaderVar(ShaderVarType.Float4, "GlowData");
        public ShaderVar JetData1 = new ShaderVar(ShaderVarType.Float4, "JetData1");
        public ShaderVar JetData2 = new ShaderVar(ShaderVarType.Float4, "JetData2");
        public ShaderVar CamPos = new ShaderVar(ShaderVarType.Float4, "CamPos");
        public ShaderVar OutputFade = new ShaderVar(ShaderVarType.Float4, "OutputFade");
        public ShaderVar OutputScaleAndOffset = new ShaderVar(ShaderVarType.Float4, "OutputScaleAndOffset");
        public ShaderVar CacheIndex = new ShaderVar(ShaderVarType.UInt, "CacheIndex");
        public ShaderVar CacheIndexDust = new ShaderVar(ShaderVarType.UInt, "CacheIndexDust");
        public ShaderVar CacheIndexGlow = new ShaderVar(ShaderVarType.UInt, "CacheIndexGlow");
        public ShaderVar CacheIndexJets = new ShaderVar(ShaderVarType.UInt, "CacheIndexJets");

        public GalaxyShaderVars()
        {
            Name = "GalaxyVars";
            Init(true, 
                WorldViewProj,
                Position,
                Orientation,
                OrientationInv,
                Dimensions,
                JetColour,
                DustColour,
                AuraColour,
                BulgeColour,
                WarpFactors,
                OffsetFactors,
                TempsRads,
                BarSpiral,
                SpiralData,
                DustData1,
                DustData2,
                GlowData,
                JetData1,
                JetData2,
                CamPos,
                OutputFade,
                OutputScaleAndOffset,
                CacheIndex,
                CacheIndexDust,
                CacheIndexGlow,
                CacheIndexJets
                );
        }
    }

    public class GalaxyPiece : Piece
    {
        public static Mesh QuadMesh;
        public static Texture DustTexture;
        public static Vector4[] DustTransforms;//6x vector4 for each transform, 65536 transforms
        public static Piece Piece;

        static GalaxyPiece()
        {
            QuadMesh = Shape.CreateQuad();//this is just a placeholder, GalaxyShader renders its own meshes etc.
            QuadMesh.Shader = GalaxiaShaders.Get<GalaxyShader>();
            QuadMesh.SetShaderBucket(ShaderBucket.Galactic2);

            DustTexture = Texture.Create("GalaxyDust", 1024, 1024, (uv) =>
            {
                var n1 = NoiseEx.IQNoise2DALU(uv * 3.1f + new Vector2(2.5f)) * 0.9f + 0.05f;
                var n2 = Math.Abs(NoiseEx.IQNoise2DALU(uv * 1.1f * new Vector2(13.0f + n1, 15.1f - n1 * 2.3f)));
                var n3 = Math.Abs(NoiseEx.IQNoise2DALU(uv * 2.0f * new Vector2(23.0f - n2, 25.1f + n2 * 1.3f))) * 0.5f;
                var v = (n1 - n2 - n3) + 0.35f;
                return new Colour(v, 0, 0, 1);
            });

            var dtc = 65536;
            float idtc = 1.0f / (dtc - 1);
            DustTransforms = new Vector4[dtc * 6];
            for (int i = 0; i < dtc; i++)
            {
                var i6 = i * 6;
                var sf = 1.75f + (i * idtc * 3.0f);
                var q = NoiseEx.RandQuat((uint)i);
                var m = Matrix4x4.CreateFromQuaternion(q);//base rotation
                var s = Matrix4x4.CreateScale(new Vector3(sf, 1.0f, 1.0f)); //scale along X axis
                var v = s * m; //vertex transformation
                var n = Matrix4x4Ext.Invert(v); //normals transformation (transpose)
                DustTransforms[i6 + 0] = new Vector4(v.Column1().XYZ(), 0.0f);//vertex transforms
                DustTransforms[i6 + 1] = new Vector4(v.Column2().XYZ(), 0.0f);
                DustTransforms[i6 + 2] = new Vector4(v.Column3().XYZ(), 0.0f);
                DustTransforms[i6 + 3] = new Vector4(n.Row1().XYZ(), 0.0f);//normals transforms
                DustTransforms[i6 + 4] = new Vector4(n.Row2().XYZ(), 0.0f);
                DustTransforms[i6 + 5] = new Vector4(n.Row3().XYZ(), 0.0f);
            }

            Piece = new GalaxyPiece();
        }

        public GalaxyPiece() : base(QuadMesh, 1e30f)
        { }
    }

}
