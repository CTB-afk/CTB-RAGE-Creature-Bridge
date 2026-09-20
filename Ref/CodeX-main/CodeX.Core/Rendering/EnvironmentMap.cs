using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Device = SharpDX.Direct3D11.Device;

namespace CodeX.Core.Rendering
{
    public class EnvironmentMap : CubeMap
    {
        public static readonly int EnvMapSize = 256;
        public SamplerState IrradianceSampler;
        public GpuCubeTexture IrradianceCube;
        public Viewport IrradianceViewport;
        public static readonly int IrradianceSize = 32;
        public SamplerState SplitSumSampler;
        public GpuCubeTexture SplitSumCube;
        public Viewport SplitSumViewport;
        public static readonly int SplitSumSize = 128;
        public static readonly int SplitSumMips = 5;//smallest 8x8
        public SamplerState BRDFSampler;
        public GpuTexture BRDFMap;
        public Viewport BRDFViewport;
        public static readonly int BRDFMapSize = 512;
        public bool BRDFInitialised = false;

        private EnvironmentMapShader EnvMapShader = CoreShaders.Get<EnvironmentMapShader>();
        
        public static Setting AutoUpdateSetting = Settings.Register("Render.EnvMap.AutoUpdate", SettingType.Bool, false);


        public static long EstimateVramUsage()
        {
            long r = 0;
            r += EstimateVramUsage(EnvMapSize, Format.R32G32B32A32_Float);
            r += GpuCubeTexture.EstimateVramUsage(IrradianceSize, Format.R32G32B32A32_Float, 1);
            r += GpuCubeTexture.EstimateVramUsage(SplitSumSize, Format.R32G32B32A32_Float, SplitSumMips);
            r += GpuTexture.EstimateVramUsage(BRDFMapSize, BRDFMapSize, Format.R16G16_Float, 1, false, Format.Unknown);
            return r;
        }


        public EnvironmentMap(Device device) : base(device, EnvMapSize, Format.R32G32B32A32_Float)
        { }


        public override void CreateBuffers()
        {
            base.CreateBuffers();

            ColourF b = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Comparison c = Comparison.Always;

            IrradianceSampler = DXUtility.CreateSamplerState(Device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipLinear, 0, float.MaxValue, 0.0f, 0.0f);
            IrradianceViewport = new Viewport(0, 0, IrradianceSize, IrradianceSize, 0, 1);
            IrradianceCube = new GpuCubeTexture(Device, IrradianceSize, Format.R32G32B32A32_Float, 1);
            VramUsage += IrradianceCube.VramUsage;

            SplitSumSampler = DXUtility.CreateSamplerState(Device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipLinear, 0, SplitSumMips-1, 0.0f, 0.0f);
            SplitSumViewport = new Viewport(0, 0, SplitSumSize, SplitSumSize, 0, 1);//updated for each mip
            SplitSumCube = new GpuCubeTexture(Device, SplitSumSize, Format.R32G32B32A32_Float, SplitSumMips);
            VramUsage += SplitSumCube.VramUsage;

            BRDFSampler = DXUtility.CreateSamplerState(Device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipLinear, 0, float.MaxValue, 0.0f, 0.0f);
            BRDFViewport = new Viewport(0, 0, BRDFMapSize, BRDFMapSize, 0, 1);
            BRDFMap = new GpuTexture(Device, BRDFMapSize, BRDFMapSize, Format.R16G16_Float);
            BRDFInitialised = false;
            VramUsage += BRDFMap.VramUsage;

        }
        public override void DisposeBuffers()
        {
            base.DisposeBuffers();

            if (IrradianceSampler != null)
            {
                IrradianceSampler.Dispose();
                IrradianceSampler = null;
            }
            if (IrradianceCube != null)
            {
                IrradianceCube.Dispose();
                IrradianceCube = null;
            }
            if (SplitSumSampler != null)
            {
                SplitSumSampler.Dispose();
                SplitSumSampler = null;
            }
            if (SplitSumCube != null)
            {
                SplitSumCube.Dispose();
                SplitSumCube = null;
            }
            if (BRDFSampler != null)
            {
                BRDFSampler.Dispose();
                BRDFSampler = null;
            }
            if (BRDFMap != null)
            {
                BRDFMap.Dispose();
                BRDFMap = null;
                BRDFInitialised = false;
            }
            VramUsage = 0;
        }


        public EnvironmentMapShader EnsureShader(Renderer renderer)
        {
            var rshader = renderer.RenderableCache.GetRenderableShader(EnvMapShader);
            if ((rshader == null) || (rshader.IsLoaded == false)) return null;
            return rshader.Shader as EnvironmentMapShader;
        }


        public void Initialise(Renderer renderer, DeviceContext context)
        {

            ComputeBRDF(renderer, context);

        }




        public override void CubeMapFaceCompleted(Renderer renderer, DeviceContext context, RenderableSceneView face)
        {
            base.CubeMapFaceCompleted(renderer, context, face);

            if (AllFacesCompleted == false) return;
            //all faces completed rendering, do further processing here

            ComputeIrradiance(renderer, context);

            ComputeSplitSum(renderer, context);

            if (BRDFInitialised == false)
            {
                ComputeBRDF(renderer, context);
            }
        }



        private void ComputeIrradiance(Renderer renderer, DeviceContext context)
        {
            var shader = EnsureShader(renderer);
            if (shader == null)
            { return; }

            renderer.SetShaderState(context, ShaderState.SolidAddNoDepth, true);

            var fq = renderer.RenderShapes.FullscreenQuad;
            var flip = new Vector3(1.0f, 1.0f, -1.0f);//flip Z in environment map samples, because it gets rendered upside down...
            int sampleCount = 64;// 125;
            float sampleCountInv = 1.0f / sampleCount;
            var sc = new Vector4(sampleCount, sampleCountInv, 0, 0);
            
            IrradianceCube.Clear(context, new ColourF(0, 0, 0, 0));

            for (int i = 0; i < 6; i++)
            {
                IrradianceCube.SetRenderTarget(context, i);
                context.Rasterizer.SetViewport(IrradianceViewport);

                var zax = CubemapFwd[i];
                var yax = CubemapUp[i];
                var xax = Vector3.Cross(yax, zax);
                var m = new Matrix4x4();
                m.Row1(new Vector4(xax * flip, 0));
                m.Row2(new Vector4(yax * flip, 0));
                m.Row3(new Vector4(zax * flip, 0));
                m.Row4(Vector4.UnitW);

                var vars = shader.Vars;
                vars.View.Set(ref m);
                vars.SampleCountMult.Set(ref sc);
                vars.Update(context);

                context.VertexShader.Set(shader.IrradianceVS.Shader);
                context.VertexShader.SetConstantBuffer(0, vars.Buffer);
                context.PixelShader.Set(shader.IrradiancePS.Shader);
                context.PixelShader.SetConstantBuffer(0, vars.Buffer);
                context.PixelShader.SetShaderResource(0, PrimaryCube.SRV);
                context.PixelShader.SetSampler(0, PrimarySampler);
                context.InputAssembler.InputLayout = shader.IrradianceVS.GetInputLayout(Device, fq.VertexLayout);
                fq.RenderInstanced(context, sampleCount);
            }

            context.VertexShader.SetConstantBuffer(0, null);
            context.VertexShader.Set(null);
            context.PixelShader.SetConstantBuffer(0, null);
            context.PixelShader.SetShaderResource(0, null);
            context.PixelShader.SetSampler(0, null);
            context.PixelShader.Set(null);
            context.OutputMerger.SetRenderTargets((RenderTargetView)null);


        }


        private void ComputeSplitSum(Renderer renderer, DeviceContext context)
        {
            var shader = EnsureShader(renderer);
            if (shader == null)
            { return; }

            renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);

            var fq = renderer.RenderShapes.FullscreenQuad;
            var flip = new Vector3(1.0f, 1.0f, -1.0f);//flip Z in environment map samples, because it gets rendered upside down...

            SplitSumCube.Clear(context, new ColourF(0, 0, 0, 0));

            for (int mip = 0; mip < SplitSumMips; mip++)
            {
                int sampleCount = 1024;// 64;//
                if (mip == 0) sampleCount = 1;//no need for multiple samples in this first mip, it's a pure reflection
                else if (mip == 1) sampleCount = 512;//slightly reduced samples at higher res to improve performance
                float sampleCountInv = 1.0f / sampleCount;
                var sc = new Vector4(sampleCount, sampleCountInv, 0, 0);

                var mipsize = SplitSumSize >> mip;
                SplitSumViewport.Width = mipsize;
                SplitSumViewport.Height = mipsize;
                sc.Z = (float)mip / (SplitSumMips - 1);

                for (int i = 0; i < 6; i++)
                {
                    SplitSumCube.SetRenderTarget(context, i, mip);
                    context.Rasterizer.SetViewport(SplitSumViewport);

                    var zax = CubemapFwd[i];
                    var yax = CubemapUp[i];
                    var xax = Vector3.Cross(yax, zax);
                    var m = new Matrix4x4();
                    m.Row1(new Vector4(xax * flip, 0));
                    m.Row2(new Vector4(yax * flip, 0));
                    m.Row3(new Vector4(zax * flip, 0));
                    m.Row4(Vector4.UnitW);


                    var vars = shader.Vars;
                    vars.View.Set(ref m);
                    vars.SampleCountMult.Set(ref sc);
                    vars.Update(context);

                    context.VertexShader.Set(shader.SplitSumVS.Shader);
                    context.VertexShader.SetConstantBuffer(0, vars.Buffer);
                    context.PixelShader.Set(shader.SplitSumPS.Shader);
                    context.PixelShader.SetConstantBuffer(0, vars.Buffer);
                    context.PixelShader.SetShaderResource(0, PrimaryCube.SRV);
                    context.PixelShader.SetSampler(0, PrimarySampler);
                    context.InputAssembler.InputLayout = shader.SplitSumVS.GetInputLayout(Device, fq.VertexLayout);
                    fq.Render(context);
                }
            }

            context.VertexShader.SetConstantBuffer(0, null);
            context.VertexShader.Set(null);
            context.PixelShader.SetConstantBuffer(0, null);
            context.PixelShader.SetShaderResource(0, null);
            context.PixelShader.SetSampler(0, null);
            context.PixelShader.Set(null);
            context.OutputMerger.SetRenderTargets((RenderTargetView)null);

        }


        private void ComputeBRDF(Renderer renderer, DeviceContext context)
        {
            var shader = EnsureShader(renderer);
            if (shader == null)
            { return; }

            var fq = renderer.RenderShapes.FullscreenQuad;

            BRDFMap.SetRenderTarget(context);
            context.Rasterizer.SetViewport(BRDFViewport);

            renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);

            context.VertexShader.Set(shader.BRDFVS.Shader);
            context.PixelShader.Set(shader.BRDFPS.Shader);
            context.InputAssembler.InputLayout = shader.BRDFVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.OutputMerger.SetRenderTargets((RenderTargetView)null);

            BRDFInitialised = true;
        }

    }

    public class EnvironmentMapShader : Shader
    {
        public EnvironmentMapShaderVars Vars = new EnvironmentMapShaderVars();

        public ShaderCodeVS IrradianceVS = CoreShaders.GetCode<ShaderCodeVS>("EnvMapIrradianceVS");
        public ShaderCodePS IrradiancePS = CoreShaders.GetCode<ShaderCodePS>("EnvMapIrradiancePS");
        public ShaderCodeVS SplitSumVS = CoreShaders.GetCode<ShaderCodeVS>("EnvMapSplitSumVS");
        public ShaderCodePS SplitSumPS = CoreShaders.GetCode<ShaderCodePS>("EnvMapSplitSumPS");
        public ShaderCodeVS BRDFVS = CoreShaders.GetCode<ShaderCodeVS>("EnvMapBRDFVS");
        public ShaderCodePS BRDFPS = CoreShaders.GetCode<ShaderCodePS>("EnvMapBRDFPS");

        public ShaderTexture EnvMapPrimary = new ShaderTexture("EnvMapPrimary");


        public EnvironmentMapShader()
        {
            Name = "EnvironmentMap";

            VarBuffers[Vars.Name] = Vars;

            AllCode = new ShaderCode[]
            {
                IrradianceVS,
                IrradiancePS,
                SplitSumVS,
                SplitSumPS,
                BRDFVS,
                BRDFPS,
            };

            IrradianceVS.InitVars(Vars);
            IrradiancePS.InitVars(Vars);
            IrradiancePS.InitTextures(EnvMapPrimary);
        }

        public override Shader Create()
        {
            return new EnvironmentMapShader();
        }
    }
    public class EnvironmentMapShaderVars : ShaderVarBuffer
    {
        public ShaderVar View = new ShaderVar(ShaderVarType.Float4x4, "View");
        public ShaderVar SampleCountMult = new ShaderVar(ShaderVarType.Float4, "SampleCountMult");

        public EnvironmentMapShaderVars()
        {
            Name = "EnvMapVars";
            Init(true, View, SampleCountMult);
        }
    }

}
