using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Rendering
{
    public class Upscaler
    {
        public Renderer Renderer;
        public DXManager DXMan;
        public Device Device;
        public int WindowWidth;
        public int WindowHeight;
        public int RenderWidth;
        public int RenderHeight;
        public float ScalingFactor = 1.0f;
        //TODO: other types - DLSS?, FSR?

        public static Setting AutoSizeSetting = Settings.Register("Render.UpscaleAutoEnable", SettingType.Bool, true);
        public static Setting MaxWidthSetting = Settings.Register("Render.UpscaleAutoMaxWidth", SettingType.Int, 1920);
        public static Setting ScalingFactorSetting = Settings.Register("Render.UpscaleManualFactor", SettingType.Float, 1.0f);


        public long VramUsage = 0;
        public GpuTexture Primary;
        public Viewport PrimaryViewport;
        private UpscaleShader Shader = CoreShaders.Get<UpscaleShader>();


        public Upscaler(Renderer renderer, int windowWidth, int windowHeight)
        {
            Renderer = renderer;
            DXMan = renderer.DXMan;
            Device = renderer.Device;
            CreateBuffers(windowWidth, windowHeight);
        }
        public void Dispose()
        {
            DisposeBuffers();
        }

        private void CalcRenderSize(int w, int h)
        {

            if (AutoSizeSetting.GetBool())
            {
                var maxwidth = MaxWidthSetting.GetInt();
                if (w <= maxwidth)
                {
                    ScalingFactor = 1;
                }
                else
                {
                    ScalingFactor = (float)w / maxwidth;
                }
            }
            else
            {
                ScalingFactor = ScalingFactorSetting.GetFloat();
            }

            WindowWidth = w;
            WindowHeight = h;
            RenderWidth = (int)(WindowWidth / ScalingFactor);
            RenderHeight = (int)(WindowHeight / ScalingFactor);

        }


        public void CreateBuffers(int windowWidth, int windowHeight)
        {
            DisposeBuffers();
            CalcRenderSize(windowWidth, windowHeight);

            if (ScalingFactor == 1) return;//bypass all this if not actually scaling

            var fmt = SharpDX.DXGI.Format.R8G8B8A8_UNorm;
            Primary = new GpuTexture(Device, RenderWidth, RenderHeight, fmt);
            PrimaryViewport = new Viewport(0, 0, RenderWidth, RenderHeight, 0, 1);

            VramUsage += Primary.VramUsage;
        }
        public void DisposeBuffers()
        {
            if (Primary != null)
            {
                Primary.Dispose();
                Primary = null;
            }
            VramUsage = 0;
        }

        public void SetPrimaryRenderTarget(DeviceContext context)
        {
            if (ScalingFactor == 1)//bypass all this if not actually scaling
            {
                DXMan.SetDefaultRenderTarget(context);
            }
            else
            {
                //set the main (low res) scene render target
                Primary.SetRenderTarget(context);
                context.Rasterizer.SetViewport(PrimaryViewport);
            }
        }


        public void Process(DeviceContext context)
        {
            if (ScalingFactor == 1) return;//bypass all this if not actually scaling


            DXMan.SetDefaultRenderTarget(context);

            if (Primary == null) return;

            var rshader = Renderer.RenderableCache.GetRenderableShader(Shader);//need to use the renderer's copy of the shader
            if ((rshader == null) || (rshader.IsLoaded == false)) return;
            var shader = rshader.Shader as UpscaleShader;
            if (shader == null) return;

            var rs = Renderer.RenderStates;
            var fq = Renderer.RenderShapes.FullscreenQuad;
            
            context.OutputMerger.SetBlendState(rs.BSDisabled, null, 0xFFFFFFFF);
            context.OutputMerger.SetDepthStencilState(rs.DSDisableAll);

            context.VertexShader.Set(shader.UpscaleVS.Shader);
            context.PixelShader.Set(shader.UpscalePS.Shader);
            context.PixelShader.SetShaderResources(0, Primary.SRV);
            context.PixelShader.SetSamplers(0, rs.SSClampLinear);
            context.InputAssembler.InputLayout = shader.UpscaleVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, (ShaderResourceView)null);
            context.PixelShader.SetSamplers(0, (SamplerState)null);


        }


    }

    public class UpscaleShader : Shader
    {
        public ShaderCodeVS UpscaleVS = CoreShaders.GetCode<ShaderCodeVS>("UpscaleVS");
        public ShaderCodePS UpscalePS = CoreShaders.GetCode<ShaderCodePS>("UpscalePS");


        public UpscaleShader()
        {
            Name = "Upscale";

            AllCode = new ShaderCode[]
            {
                UpscaleVS,
                UpscalePS,
            };

        }
        public override Shader Create()
        {
            return new UpscaleShader();
        }
    }

}
