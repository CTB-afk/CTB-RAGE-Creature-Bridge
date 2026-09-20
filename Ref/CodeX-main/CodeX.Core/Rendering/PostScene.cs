using CodeX.Core.Numerics;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using System;
using System.Collections.Generic;
using System.Text;
using Device = SharpDX.Direct3D11.Device;

namespace CodeX.Core.Rendering
{
    public class PostScene
    {
        public Renderer Renderer;
        public GpuTexture Primary;//intermediate, used for atmosphere, clouds etc.
        public GpuTexture PrimaryMS;//intermediate, used for translucency rendering in MSAA situation
        public GpuTexture Secondary1;//intermediate, used by clouds for emission buffer
        public GpuTexture Secondary2;//intermediate, used by clouds for absorbtion buffer
        private Device Device;
        private int Width;
        private int Height;
        private int SSAASampleCount;
        private int MSAASampleCount;
        private Viewport Viewport;
        public long VramUsage = 0;
        private PostShader PostShader = CoreShaders.Get<PostShader>();

        public static long EstimateVramUsage(int width, int height, int ssaaSampleCount, int msaaSampleCount)
        {
            width *= ssaaSampleCount;
            height *= ssaaSampleCount;
            Format f = Format.R32G32B32A32_Float;
            Format f2 = Format.R8G8B8A8_UNorm;
            Format df = Format.D32_Float;
            long r = 0;
            r += GpuTexture.EstimateVramUsage(width, height, f, 1, false, df);
            r += GpuTexture.EstimateVramUsage(width, height, f, 1, false, df);
            r += GpuTexture.EstimateVramUsage(width, height, f2, 1, false, df);
            if (msaaSampleCount < 0)
            {
                msaaSampleCount = Renderer.MultiSampleCount.GetInt();
            }
            if (msaaSampleCount > 1)
            {
                r += GpuTexture.EstimateVramUsage(width, height, f, msaaSampleCount, false, Format.Unknown, true);
            }
            return r;
        }


        public PostScene(Device device, int width, int height, int ssaaSampleCount, int msaaSampleCount)
        {
            if (msaaSampleCount < 0)
            {
                msaaSampleCount = Renderer.MultiSampleCount.GetInt();
            }

            Device = device;
            SSAASampleCount = ssaaSampleCount;
            MSAASampleCount = msaaSampleCount;

            CreateBuffers(width, height);
        }
        public void Dispose()
        {
            DisposeBuffers();
        }


        public void CreateBuffers(int width, int height)
        {
            DisposeBuffers();

            Width = width * SSAASampleCount;
            Height = height * SSAASampleCount;
            Viewport = new Viewport(0, 0, Width, Height, 0, 1);


            Format f = Format.R32G32B32A32_Float;
            Format f2 = Format.R8G8B8A8_UNorm;
            Format df = Format.D32_Float;


            Primary = new GpuTexture(Device, Width, Height, f, 1, 0, false, df);
            Secondary1 = new GpuTexture(Device, Width, Height, f, 1, 0, false, df);
            Secondary2 = new GpuTexture(Device, Width, Height, f2, 1, 0, false, df);
            VramUsage += Primary.VramUsage;
            VramUsage += Secondary1.VramUsage;
            VramUsage += Secondary2.VramUsage;

            if (MSAASampleCount > 1)
            {
                PrimaryMS = new GpuTexture(Device, Width, Height, f, MSAASampleCount, 0, false, df, true);
                VramUsage += PrimaryMS.VramUsage;
            }
        }
        public void DisposeBuffers()
        {
            if (Primary != null)
            {
                Primary.Dispose();
                Primary = null;
            }
            if (PrimaryMS != null)
            {
                PrimaryMS.Dispose();
                PrimaryMS = null;
            }
            if (Secondary1 != null)
            {
                Secondary1.Dispose();
                Secondary1 = null;
            }
            if (Secondary2 != null)
            {
                Secondary2.Dispose();
                Secondary2 = null;
            }
            VramUsage = 0;
        }


        public void ClearPrimary(DeviceContext context)
        {
            ColourF clearColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Primary.Clear(context, clearColour);
        }
        public void ClearPrimaryMS(DeviceContext context)
        {
            ColourF clearColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            (PrimaryMS ?? Primary)?.Clear(context, clearColour);
        }
        public void ClearSecondary(DeviceContext context)
        {
            ColourF clearColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Secondary1.Clear(context, clearColour);
            Secondary2.Clear(context, clearColour);
        }
        public void ClearSecondary1(DeviceContext context)
        {
            ColourF clearColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Secondary1.Clear(context, clearColour);
        }
        public void SetPrimary(DeviceContext context)
        {
            Primary.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);
        }
        public void SetPrimaryMSWithSceneDepthMS(DeviceContext context, RenderableSceneView view)
        {
            var rtv = PrimaryMS?.MSRTV ?? Primary?.RTV;//fallback to Primary when no MSAA
            var dsv = view.DeferredScene?.GBuffers?.DSV ?? view.HDRScene?.Primary?.MSDSV ?? view.HDRScene?.Primary?.DSV;
            context.OutputMerger.SetRenderTargets(dsv, rtv);
            context.Rasterizer.SetViewport(Viewport);
        }
        public void SetSecondary(DeviceContext context)
        {
            context.OutputMerger.SetRenderTargets(null, Secondary1.RTV, Secondary2.RTV);
            context.Rasterizer.SetViewport(Viewport);
        }
        public void SetSecondary1(DeviceContext context)
        {
            context.OutputMerger.SetRenderTargets(null, Secondary1.RTV);
            context.Rasterizer.SetViewport(Viewport);
        }

        public ShaderResourceView GetSceneColour(RenderableSceneView view)
        {
            if (view.DeferredScene != null)
            {
                return view.DeferredScene.SceneColour.SRV;
            }
            if (view.HDRScene != null)
            {
                return view.HDRScene.Primary.SRV;
            }
            return null;
        }
        public ShaderResourceView GetSceneDepth(RenderableSceneView view)
        {
            if (view.DeferredScene != null)
            {
                return view.DeferredScene.GBuffers.DepthSRV;
            }
            if (view.HDRScene != null)
            {
                return view.HDRScene.Primary.DepthSRV;
            }
            return null;
        }
        public int GetSceneDepthSampleCount(RenderableSceneView view)
        {
            if (view.DeferredScene != null)
            {
                return view.DeferredScene.MSAASampleCount;
            }
            if (view.HDRScene != null)
            {
                return view.HDRScene.SampleCount;
            }
            return 1;
        }
        public void SetSceneColour(DeviceContext context, RenderableSceneView view)
        {
            if (view.DeferredScene != null)
            {
                view.DeferredScene.SetSceneColour(context);
            }
            else if (view.HDRScene != null)
            {
                view.HDRScene.SetPrimary(context);
            }
            else
            { }//shouldn't get here...
        }
        public bool RenderPrimaryToSceneColour(DeviceContext context, RenderableSceneView view)
        {
            //alpha blend primary onto scene colour

            SetSceneColour(context, view);

            if (Renderer == null) return false;

            var shader = EnsureShader(Renderer);
            if (shader == null) return false;

            Renderer.SetShaderState(context, ShaderState.SolidNoDepth, true);

            var cs = Renderer.CommonShaders;
            var fq = Renderer.RenderShapes.FullscreenQuad;
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(shader.BlendPS.Shader);
            context.PixelShader.SetShaderResources(0, Primary.SRV);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.InputAssembler.InputLayout = null;

            return true;
        }
        public bool RenderPrimaryMSToSceneColour(DeviceContext context, RenderableSceneView view)
        {
            if (PrimaryMS == null) return RenderPrimaryToSceneColour(context, view);//fallback if not multisampled

            PrimaryMS.ResolveMS(context);

            //alpha blend multisampled primary onto scene colour

            SetSceneColour(context, view);

            if (Renderer == null) return false;

            var shader = EnsureShader(Renderer);
            if (shader == null) return false;

            //need to use premult alpha blending here since pixel colours get modulated by samplemult in the shader
            Renderer.SetShaderState(context, ShaderState.SolidPremultAlphaNoDepth, true);

            var vars = shader.MSVars;
            vars.SampleCount.Set((uint)MSAASampleCount);
            vars.SampleMult.Set(1.0f / MSAASampleCount);
            vars.Update(context);

            var cs = Renderer.CommonShaders;
            var fq = Renderer.RenderShapes.FullscreenQuad;
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(shader.BlendPSMS.Shader);
            context.PixelShader.SetConstantBuffer(0, vars.Buffer);
            context.PixelShader.SetShaderResources(0, PrimaryMS.MSSRV);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.InputAssembler.InputLayout = null;

            return true;
        }


        public PostShader EnsureShader(Renderer renderer)
        {
            var rshader = renderer.RenderableCache.GetRenderableShader(PostShader);
            if ((rshader == null) || (rshader.IsLoaded == false)) return null;
            return rshader.Shader as PostShader;
        }

    }


    public class PostShader : Shader
    {
        public PostShaderMSVars MSVars = new PostShaderMSVars();

        public ShaderCodePS BlendPS = CoreShaders.GetCode<ShaderCodePS>("PostBlendPS");
        public ShaderCodePS BlendPSMS = CoreShaders.GetCode<ShaderCodePS>("PostBlendPSMS");

        public PostShader()
        {
            Name = "PostScene";

            VarBuffers[MSVars.Name] = MSVars;

            AllCode = new ShaderCode[]
            {
                BlendPS,
                BlendPSMS,
            };

            BlendPSMS.InitVars(MSVars);

        }

        public override Shader Create()
        {
            return new PostShader();
        }
    }

    public class PostShaderMSVars : ShaderVarBuffer
    {
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SampleCount");
        public ShaderVar SampleMult = new ShaderVar(ShaderVarType.Float, "SampleMult");
        public ShaderVar Padding1 = new ShaderVar(ShaderVarType.Float, "Padding1");
        public ShaderVar Padding2 = new ShaderVar(ShaderVarType.Float, "Padding2");

        public PostShaderMSVars()
        {
            Name = "PostShaderMSVars";
            Init(true, SampleCount, SampleMult, Padding1, Padding2);
        }
    }

}
