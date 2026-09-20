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
using Buffer = SharpDX.Direct3D11.Buffer;
using Device = SharpDX.Direct3D11.Device;

namespace CodeX.Core.Rendering
{
    public class HDRScene
    {
        public static Setting LumBlendSpeed = Settings.Register("Render.HDR.LumBlendSpeed", SettingType.Float, 2.0f);
        public static Setting EnableBloom = Settings.Register("Render.HDR.EnableBloom", SettingType.Bool, true);
        public static Setting EnableFlares = Settings.Register("Render.HDR.EnableFlares", SettingType.Bool, true);
        private static bool FullPixelReduction = false; //this needs to be set in both compute shader and here

        public GpuTexture Primary;
        private GpuDBuffer<float> Reduction0;
        private GpuDBuffer<float> Reduction1;
        private GpuDBuffer<float> LumBlendResult;
        private GpuDBuffer<Vector4> Bloom0;
        private GpuDBuffer<Vector4> Bloom1;
        private GpuTexture Bloom;

        private Renderer Renderer;
        private Device Device;
        private int Width;
        private int Height;
        public int SampleCount;
        public int SampleQuality;
        private bool Multisampled = false;
        public long VramUsage = 0;
        private Viewport Viewport;
        private float ElapsedTime = 0.0f;
        private DeferredScene DeferredScene;
        private bool UsePrimary = true;
        private bool ToneMappingEnable = true;
        public float StartupLuminance = 7000.0f;//avoid flashing on startup
        public float MinLuminance = 0.01f;
        public float MaxLuminance = 1000.0f;
        public float BloomAmount = 0.2f;
        public float BrightThreshold = 0.8f;
        public float FlareThreshold = 5.0f;
        public float FlareAmount = 0.25f;
        public uint FlareCount = 7;
        public ColourF[] FlareColours;
        public Vector4[] FlareParams;//x: texcoord scaling

        private HDRShader HDRShader = CoreShaders.Get<HDRShader>();



        public static long EstimateVramUsage(int width, int height, int sampleCount = -1, bool toneMappingEnable = true)
        {
            if (sampleCount < 0)
            {
                sampleCount = Renderer.MultiSampleCount.GetInt();
            }
            Format f = Format.R32G32B32A32_Float;
            Format df = Format.D32_Float;
            var r = GpuTexture.EstimateVramUsage(width, height, f, sampleCount, true, df);
            if (toneMappingEnable)
            {
                int rc = (int)(Math.Ceiling(width / 8.0f) * Math.Ceiling(height / 8.0f));
                r += sizeof(float) * rc * 2;
                r += sizeof(float); //because 4 bytes matter
                int tw = width / 8;
                int th = height / 8;
                rc = tw * th;
                f = Format.R8G8B8A8_UNorm;
                r += /*sizeof(V4F)*/ 16 * rc * 2;
                r += GpuTexture.EstimateVramUsage(tw, th, f, 1, false, df);
            }
            return r;
        }


        ShaderResourceView SceneColourSRV
        {
            get
            {
                var srv = DeferredScene?.SceneColour?.SRV;
                if (UsePrimary || (srv == null))
                {
                    srv = Primary.SRV;
                }
                return srv;
            }
        }



        public HDRScene(Device device, int width, int height, int sampleCount = -1, int sampleQuality = -1, bool toneMappingEnable = true)
        {
            if (sampleCount < 0)
            {
                sampleCount = Renderer.MultiSampleCount.GetInt();
            }
            if (sampleQuality < 0)
            {
                sampleQuality = Renderer.MultiSampleQuality.GetInt();
            }
            Device = device;
            Width = width;
            Height = height;
            SampleCount = sampleCount;
            SampleQuality = sampleQuality;
            ToneMappingEnable = toneMappingEnable;

            CreateBuffers(Width, Height);


            FlareColours = new[]
            {
                ColourF.FromHSB(0, 0.9f, 1.0f),
                ColourF.FromHSB(40, 0.85f, 1.0f),
                ColourF.FromHSB(100, 0.8f, 1.0f),
                ColourF.FromHSB(200, 0.75f, 1.0f),
                ColourF.FromHSB(220, 0.5f, 1.0f),
                ColourF.FromHSB(160, 0.4f, 1.0f),
                ColourF.FromHSB(70, 0.3f, 1.0f),
                ColourF.FromHSB(0, 0.2f, 1.0f),
            };
            FlareParams = new[]
            {
                new Vector4(-0.3f, 0,0,0),
                new Vector4(-0.6f, 0,0,0),
                new Vector4(-1.5f, 0,0,0),
                new Vector4(-3.5f, 0,0,0),
                new Vector4(5.5f, 0,0,0),
                new Vector4(2.6f, 0,0,0),
                new Vector4(1.5f, 0,0,0),
                new Vector4(1.2f, 0,0,0),
            };

        }
        public void Dispose()
        {
            DisposeBuffers();
        }


        public void CreateBuffers(int width, int height)
        {
            DisposeBuffers(true);

            Multisampled = (SampleCount > 1);

            Width = width;
            Height = height;
            Viewport = new Viewport(0, 0, width, height, 0, 1);

            Format f = Format.R32G32B32A32_Float;
            Format df = Format.D32_Float;

            Primary = new GpuTexture(Device, Width, Height, f, SampleCount, SampleQuality, true, df);
            VramUsage += Primary.VramUsage;

            if (ToneMappingEnable)
            {
                int rc = (int)(Math.Ceiling(Width / 8.0f) * Math.Ceiling(Height / 8.0f));

                Reduction0 = new GpuDBuffer<float>(Device, rc);
                Reduction1 = new GpuDBuffer<float>(Device, rc);
                VramUsage += sizeof(float) * rc * 2;

                if (LumBlendResult == null)
                {
                    LumBlendResult = new GpuDBuffer<float>(Device, 1, new float[] { StartupLuminance });
                }
                VramUsage += sizeof(float); //because 4 bytes matter

                int tw = Width / 8;
                int th = Height / 8;
                rc = tw * th;
                f = Format.R16G16B16A16_Float;// Format.R8G8B8A8_UNorm;

                Bloom0 = new GpuDBuffer<Vector4>(Device, rc);
                Bloom1 = new GpuDBuffer<Vector4>(Device, rc);
                VramUsage += /*sizeof(V4F)*/ 16 * rc * 2;

                Bloom = new GpuTexture(Device, tw, th, f, 1, 0, false, df);
                VramUsage += Bloom.VramUsage;
            }


        }
        public void DisposeBuffers(bool resizing = false)
        {
            if (Bloom != null)
            {
                Bloom.Dispose();
                Bloom = null;
            }
            if (Bloom0 != null)
            {
                Bloom0.Dispose();
                Bloom0 = null;
            }
            if (Bloom1 != null)
            {
                Bloom1.Dispose();
                Bloom1 = null;
            }
            if ((resizing == false) && (LumBlendResult != null))
            {
                LumBlendResult.Dispose();
                LumBlendResult = null;
            }
            if (Reduction0 != null)
            {
                Reduction0.Dispose();
                Reduction0 = null;
            }
            if (Reduction1 != null)
            {
                Reduction1.Dispose();
                Reduction1 = null;
            }
            if (Primary != null)
            {
                Primary.Dispose();
                Primary = null;
            }
            VramUsage = 0;
        }


        public void Clear(DeviceContext context)
        {
            //Color4 clearColour = new Color4(0.2f, 0.4f, 0.6f, 0.0f);
            ColourF clearColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Primary.Clear(context, clearColour);
        }
        public void ClearDepth(DeviceContext context)
        {
            Primary.ClearDepth(context);
        }
        public void SetPrimary(DeviceContext context)
        {
            Primary.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);
        }


        public HDRShader EnsureShader(Renderer renderer)
        {
            var rshader = renderer.RenderableCache.GetRenderableShader(HDRShader);
            if ((rshader == null) || (rshader.IsLoaded == false)) return null;
            return rshader.Shader as HDRShader;
        }

        public void ResolvePrimaryMS(DeviceContext context, DeferredScene defScene)
        {
            UsePrimary = ((defScene?.SSAASampleCount ?? 2) > 1) || (defScene?.SceneColour == null);

            if (Multisampled && UsePrimary)
            {
                Primary.ResolveMS(context);
            }
        }

        public void Render(Renderer renderer, float elapsed, DeferredScene defScene)
        {
            var context = renderer.DeviceContext;
            var shader = EnsureShader(renderer);
            if (shader == null) return;

            Renderer = renderer;
            ElapsedTime = elapsed;
            DeferredScene = defScene;

            ResolvePrimaryMS(context, defScene);

            context.OutputMerger.SetRenderTargets((RenderTargetView)null);
            ProcessLuminance(context, shader);
            ProcessBloom(context, shader);

            renderer.SetSceneOutputRenderTarget(context);
            context.OutputMerger.SetBlendState(renderer.RenderStates.BSDisabled, null, 0xFFFFFFFF);
            FinalPass(context, shader);
        }


        private void ProcessLuminance(DeviceContext context, HDRShader shader)
        {
            var cvars = shader.CommonVars;
            var bvars = shader.BlendVars;
            var srv = SceneColourSRV;

            uint dimx, dimy;
            if (FullPixelReduction)
            {
                dimx = (uint)(Math.Ceiling(Width / 8.0f));
                dimx = (uint)(Math.Ceiling(dimx / 2.0f));
                dimy = (uint)(Math.Ceiling(Height / 8.0f));
                dimy = (uint)(Math.Ceiling(dimy / 2.0f));
            }
            else
            {
                dimx = (uint)(Math.Ceiling(81.0f / 8.0f)); //ToneMappingTexSize = (int)pow(3.0f, NUM_TONEMAP_TEXTURES-1);
                dimy = dimx;
            }


            cvars.DimX.Set(dimx);
            cvars.DimY.Set(dimy);
            cvars.Width.Set((uint)Width);
            cvars.Height.Set((uint)Height);
            Compute(context, shader.LumReduce1DCS, cvars, Reduction0.UAV, (int)dimx, (int)dimy, 1, srv);

            uint dim = dimx * dimy;
            uint nNumToReduce = dim;
            dim = (uint)(Math.Ceiling(dim / 128.0f));
            if (nNumToReduce > 1)
            {
                for (; ; )
                {
                    cvars.DimX.Set(nNumToReduce);
                    cvars.DimY.Set(dim);
                    cvars.Width.Set(0);
                    cvars.Height.Set(0);
                    Compute(context, shader.LumReduce0DCS, cvars, Reduction1.UAV, (int)dim, 1, 1, Reduction0.SRV);

                    nNumToReduce = dim;
                    dim = (uint)(Math.Ceiling(dim / 128.0f));

                    if (nNumToReduce == 1) break;

                    var r0 = Reduction0;
                    Reduction0 = Reduction1;
                    Reduction1 = r0;
                }
            }
            else
            {
                var r0 = Reduction0;
                Reduction0 = Reduction1;
                Reduction1 = r0;
            }

            var blend = new Vector4(Math.Min(ElapsedTime * LumBlendSpeed.GetFloat(), 1.0f));
            bvars.Blend.Set(ref blend);
            Compute(context, shader.LumBlendCS, bvars, LumBlendResult.UAV, 1, 1, 1, Reduction1.SRV);


        }
        private void ProcessBloom(DeviceContext context, HDRShader shader)
        {
            var ow = (Width / 8);
            var oh = (Height / 8);

            if (EnableBloom.GetBool())
            {
                var srv = SceneColourSRV;
                int x = (int)(Math.Ceiling((float)ow / (128 - 7 * 2))); //horizontal X thread count
                int y = (int)(Math.Ceiling((float)oh / (128 - 7 * 2))); //vertical Y thread count

                var bvars = shader.BloomVars;
                bvars.BrightThreshold.Set(BrightThreshold);
                bvars.HOutputWidth.Set((uint)ow);
                bvars.HInputSizeX.Set(Width);
                bvars.HInputSizeY.Set(Height);
                bvars.VOutputSizeX.Set(ow);
                bvars.VOutputSizeY.Set(oh);
                bvars.VInputSizeX.Set(ow);
                bvars.VInputSizeY.Set(oh);

                Compute(context, shader.BloomHCS, bvars, Bloom1.UAV, x, oh, 1, srv, LumBlendResult.SRV);         //Bright pass and horizontal blur
                Compute(context, shader.BloomVCS, bvars, Bloom0.UAV, ow, y, 1, Bloom1.SRV, LumBlendResult.SRV);  //Vertical blur
            }

            CopyPixels(context, shader, ow, oh, Bloom0.SRV, Bloom.RTV);

        }
        private void FinalPass(DeviceContext context, HDRShader shader)
        {

            context.Rasterizer.SetViewport(Viewport);
            context.VertexShader.Set(shader.FinalVS.Shader);
            context.PixelShader.Set(shader.FinalPS.Shader);

            var srv = SceneColourSRV;
            var fvars = shader.FinalVars;
            var rs = Renderer.RenderStates;
            var fq = Renderer.RenderShapes.FullscreenQuad;

            context.PixelShader.SetShaderResources(0, srv, LumBlendResult.SRV, EnableBloom.GetBool() ? Bloom.SRV : null);

            var ipc = FullPixelReduction ? (1.0f / (Width * Height)) : (1.0f / (81 * 81));
            fvars.InvPixelCount.Set(ipc);
            fvars.LuminanceMin.Set(MinLuminance);
            fvars.LuminanceMax.Set(MaxLuminance);
            fvars.BloomAmount.Set(BloomAmount);
            fvars.FlareAmount.Set(FlareAmount);
            fvars.FlareThreshold.Set(FlareThreshold);
            fvars.FlareCount.Set(EnableFlares.GetBool() ? FlareCount : 0);
            fvars.FlareColours.SetArray(FlareColours);
            fvars.FlareParams.SetArray(FlareParams);
            fvars.Update(context);
            context.PixelShader.SetConstantBuffer(0, fvars.Buffer);

            context.PixelShader.SetSamplers(0, rs.SSClampPoint, rs.SSClampLinear);

            context.InputAssembler.InputLayout = shader.FinalVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.PixelShader.SetSamplers(0, null, null);

        }




        private void Compute(DeviceContext context, ShaderCodeCS cs, ShaderVarBuffer constantBuffer, UnorderedAccessView unorderedAccessView, int X, int Y, int Z, params ShaderResourceView[] resourceViews)
        {
            //cs.Begin(context);
            context.ComputeShader.Set(cs.Shader);
            context.ComputeShader.SetShaderResources(0, resourceViews);
            context.ComputeShader.SetUnorderedAccessView(0, unorderedAccessView);

            if (constantBuffer != null)
            {
                if (constantBuffer.IsDirty)
                {
                    constantBuffer.Update(context);
                }
                context.ComputeShader.SetConstantBuffer(0, constantBuffer.Buffer);
            }

            context.Dispatch(X, Y, Z);

            context.ComputeShader.SetUnorderedAccessView(0, null);
            context.ComputeShader.SetShaderResources(0, 3, null, null, null);
            context.ComputeShader.SetConstantBuffer(0, null);
            //cs.End(context);
        }

        private void CopyPixels(DeviceContext context, HDRShader shader, int w, int h, ShaderResourceView fromSRV, RenderTargetView toRTV)
        {
            var cvars = shader.CommonVars;
            var fq = Renderer.RenderShapes.FullscreenQuad;

            context.VertexShader.Set(shader.CopyVS.Shader);
            context.PixelShader.Set(shader.CopyPS.Shader);

            context.PixelShader.SetShaderResource(0, fromSRV);
            context.OutputMerger.SetRenderTargets(toRTV);

            cvars.DimX.Set((uint)w);
            cvars.DimY.Set((uint)h);
            cvars.Update(context);
            context.PixelShader.SetConstantBuffer(0, cvars.Buffer);

            var vp = new Viewport(0, 0, Width, Height, 0, 1);// Setup the viewport to match the backbuffer
            context.Rasterizer.SetViewport(vp);

            context.InputAssembler.InputLayout = shader.FinalVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

        }



    }




    public class HDRShader : Shader
    {
        public HDRShaderCommonVars CommonVars = new HDRShaderCommonVars();
        public HDRShaderBlendVars BlendVars = new HDRShaderBlendVars();
        public HDRShaderBloomVars BloomVars = new HDRShaderBloomVars();
        public HDRShaderFinalVars FinalVars = new HDRShaderFinalVars();

        public ShaderCodeCS LumReduce1DCS = CoreShaders.GetCode<ShaderCodeCS>("HDRLumReduce1DCS");
        public ShaderCodeCS LumReduce0DCS = CoreShaders.GetCode<ShaderCodeCS>("HDRLumReduce0DCS");
        public ShaderCodeCS LumBlendCS = CoreShaders.GetCode<ShaderCodeCS>("HDRLumBlendCS");
        public ShaderCodeCS BloomHCS = CoreShaders.GetCode<ShaderCodeCS>("HDRBloomHCS");
        public ShaderCodeCS BloomVCS = CoreShaders.GetCode<ShaderCodeCS>("HDRBloomVCS");
        public ShaderCodeVS CopyVS = CoreShaders.GetCode<ShaderCodeVS>("HDRCopyVS");
        public ShaderCodePS CopyPS = CoreShaders.GetCode<ShaderCodePS>("HDRCopyPS");
        public ShaderCodeVS FinalVS = CoreShaders.GetCode<ShaderCodeVS>("HDRFinalVS");
        public ShaderCodePS FinalPS = CoreShaders.GetCode<ShaderCodePS>("HDRFinalPS");


        public HDRShader()
        {
            Name = "HDRScene";

            VarBuffers[CommonVars.Name] = CommonVars;
            VarBuffers[BlendVars.Name] = BlendVars;
            VarBuffers[BloomVars.Name] = BloomVars;
            VarBuffers[FinalVars.Name] = FinalVars;

            AllCode = new ShaderCode[]
            {
                LumReduce1DCS,
                LumReduce0DCS,
                LumBlendCS,
                BloomHCS,
                BloomVCS,
                CopyVS,
                CopyPS,
                FinalVS,
                FinalPS,
            };

            LumReduce1DCS.InitVars(CommonVars);
            LumReduce0DCS.InitVars(CommonVars);
            LumBlendCS.InitVars(BlendVars);
            BloomHCS.InitVars(BloomVars);
            BloomVCS.InitVars(BloomVars);
            CopyPS.InitVars(CommonVars);
            FinalPS.InitVars(FinalVars);

        }

        public override Shader Create()
        {
            return new HDRShader();
        }
    }
    public class HDRShaderCommonVars : ShaderVarBuffer
    {
        public ShaderVar DimX = new ShaderVar(ShaderVarType.UInt, "dimx");
        public ShaderVar DimY = new ShaderVar(ShaderVarType.UInt, "dimy");
        public ShaderVar Width = new ShaderVar(ShaderVarType.UInt, "Width");
        public ShaderVar Height = new ShaderVar(ShaderVarType.UInt, "Height");

        public HDRShaderCommonVars()
        {
            Name = "HDRCommonVars";
            Init(true, DimX, DimY, Width, Height);
        }
    }
    public class HDRShaderBlendVars : ShaderVarBuffer
    {
        public ShaderVar Blend = new ShaderVar(ShaderVarType.Float4, "blend");

        public HDRShaderBlendVars()
        {
            Name = "HDRLumBlendVars";
            Init(true, Blend);
        }
    }
    public class HDRShaderBloomVars : ShaderVarBuffer
    {
        public ShaderVar SampleWeights = new ShaderVar(ShaderVarType.Float4, "SampleWeights", 15);
        public ShaderVar BrightThreshold = new ShaderVar(ShaderVarType.UInt, "BrightThreshold");
        public ShaderVar HOutputWidth = new ShaderVar(ShaderVarType.UInt, "HOutputWidth");
        public ShaderVar HInputSizeX = new ShaderVar(ShaderVarType.Int, "HInputSizeX");
        public ShaderVar HInputSizeY = new ShaderVar(ShaderVarType.Int, "HInputSizeY");
        public ShaderVar VOutputSizeX = new ShaderVar(ShaderVarType.Int, "VOutputSizeX");
        public ShaderVar VOutputSizeY = new ShaderVar(ShaderVarType.Int, "VOutputSizeY");
        public ShaderVar VInputSizeX = new ShaderVar(ShaderVarType.Int, "VInputSizeX");
        public ShaderVar VInputSizeY = new ShaderVar(ShaderVarType.Int, "VInputSizeY");


        public HDRShaderBloomVars()
        {
            Name = "HDRBloomVars";
            Init(true, 
                SampleWeights,
                BrightThreshold,
                HOutputWidth, 
                HInputSizeX, 
                HInputSizeY,
                VOutputSizeX,
                VOutputSizeY,
                VInputSizeX,
                VInputSizeY);
            UpdateSampleWeights(3.0f, 1.0f);
        }
        public void UpdateSampleWeights(float fDeviation, float fMultiplier)
        {
            var w = new Vector4[15];

            // Fill the center texel
            float weight = fMultiplier * GaussianDistribution(0, 0, fDeviation);
            w[7] = new Vector4(weight, weight, weight, 1.0f);

            // Fill the right side
            for (int i = 1; i < 8; i++)
            {
                weight = fMultiplier * GaussianDistribution((float)i, 0, fDeviation);
                w[7 - i] = new Vector4(weight, weight, weight, 1.0f);
            }

            // Copy to the left side
            for (int i = 8; i < 15; i++)
            {
                w[i] = w[14 - i];
            }

            // Debug convolution kernel which doesn't transform input data
            /*ZeroMemory( avColorWeight, sizeof(D3DXVECTOR4)*15 );
            w[7] = new Vector4( 1, 1, 1, 1 );*/


            SampleWeights.SetArray(w);
        }
        private float GaussianDistribution(float x, float y, float rho)
        {
            float g = 1.0f / MathF.Sqrt(2.0f * 3.14159265f * rho * rho);
            g *= MathF.Exp(-(x * x + y * y) / (2 * rho * rho));
            return g;
        }
    }
    public class HDRShaderFinalVars : ShaderVarBuffer
    {
        public ShaderVar InvPixelCount = new ShaderVar(ShaderVarType.Float, "InvPixelCount");
        public ShaderVar LuminanceMin = new ShaderVar(ShaderVarType.Float, "LuminanceMin");
        public ShaderVar LuminanceMax = new ShaderVar(ShaderVarType.Float, "LuminanceMax");
        public ShaderVar BloomAmount = new ShaderVar(ShaderVarType.Float, "BloomAmount");
        public ShaderVar FlareAmount = new ShaderVar(ShaderVarType.Float, "FlareAmount");
        public ShaderVar FlareThreshold = new ShaderVar(ShaderVarType.Float, "FlareThreshold");
        public ShaderVar FlareCount = new ShaderVar(ShaderVarType.UInt, "FlareCount");
        public ShaderVar FlarePadding0 = new ShaderVar(ShaderVarType.UInt, "FlarePadding0");
        public ShaderVar FlareColours = new ShaderVar(ShaderVarType.Float4, "FlareColours", 8);
        public ShaderVar FlareParams = new ShaderVar(ShaderVarType.Float4, "FlareParams", 8);

        public HDRShaderFinalVars()
        {
            Name = "HDRFinalVars";
            Init(true, 
                InvPixelCount, 
                LuminanceMin, 
                LuminanceMax, 
                BloomAmount, 
                FlareAmount, 
                FlareThreshold, 
                FlareCount,
                FlarePadding0,
                FlareColours,
                FlareParams);
        }
    }

}
