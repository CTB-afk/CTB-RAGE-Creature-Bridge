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
    public class DeferredScene
    {
        private Device Device;
        public int Width;
        public int Height;
        public int SSAASampleCount;
        public int MSAASampleCount;
        private Viewport Viewport;
        public static Format[] GBufferFormats = new[]
        {
            Format.R8G8B8A8_UNorm,//albedo
            Format.R16G16B16A16_UNorm,//normals
            Format.R8G8B8A8_UNorm,//params
            Format.R8G8B8A8_UNorm,//irradiance
        };
        public GpuMultiTexture GBuffers; // albedo, normals, params, irradiance
        public GpuTexture SceneColour; //final scene colour buffer, depth buffer here is used for lights culling
        public GpuTexture SceneDepth; //resolved/copied depth buffer for sampling in SSAO etc
        public GpuTexture SceneHiZ; //linear hierarchical depth buffer, with nearest values in mipmaps
        public GpuTexture SSRMain; //pre-pass generated screen UVs and blend factors for reflections
        public GpuTexture SSRBlur; //blurred mip chain copy of final scene colour, for reflection/refraction
        public GpuTexture SSRTemp; //temporary buffer for creating SSRBlur
        public GpuTexture SSAOMain; //ssao calc pass into here first
        public GpuTexture SSAOBlur; //ssao blurred result
        public SamplerState SSAOSampler;//shared from renderer, for convenience purposes
        public Vector2 SSAOOffset; //half-texel offset for sampling SSAO texture
        private Viewport SSAOViewport;
        private Vector4[] SSAOSamples;//generated SSAO sample points (max 64?)
        private Vector4[] SSAONoise;//4x4 SSAO noise grid
        public long VramUsage = 0;
        private DeferredShader DeferredShader = CoreShaders.Get<DeferredShader>();

        public static Setting SSREnable = Settings.Register("Render.SSREnable", SettingType.Bool, true);
        public static Setting SSAOEnable = Settings.Register("Render.SSAOEnable", SettingType.Bool, true);
        public static Setting SSAOStrength = Settings.Register("Render.SSAOStrength", SettingType.Float, 1.0f);
        public static Setting SSAODownscale = Settings.Register("Render.SSAODownscale", SettingType.Int, 1, true); //downscale factor
        public static Setting SSAOSampleCount = Settings.Register("Render.SSAOSampleCount", SettingType.Int, 32, true); //number of samples
        public static Setting SSAOSampleRadius = Settings.Register("Render.SSAOSampleRadius", SettingType.Float, 0.4f); //max distance for SSAO sampling
        public static Setting SSAODistanceBias = Settings.Register("Render.SSAODistanceBias", SettingType.Float, 1.0f); //higher value will reduce self-occluding but will reduce effectiveness at further distance
        public static Setting DebugOutput = Settings.Register("Render.DebugOutput", SettingType.String, "");
        public static readonly string[] DebugOutputOptions = { "None", "Albedo", "Normals", "Specular", "Irradiance", "Depth", "SSAO.main", "SSAO.blur", "SSR", "Albedo.a", "Normals.a", "Specular.a", "Irradiance.a" };


        public static long EstimateVramUsage(int width, int height, int ssaaSampleCount, int msaaSampleCount)
        {
            if (msaaSampleCount < 0)
            {
                msaaSampleCount = Renderer.MultiSampleCount.GetInt();
            }
            width *= ssaaSampleCount;
            height *= ssaaSampleCount;
            int ssaods = SSAODownscale.GetInt();
            int ssaow = width / ssaods;
            int ssaoh = height / ssaods;
            long r = GpuMultiTexture.EstimateVramUsage(width, height, GBufferFormats, true, Format.D32_Float, msaaSampleCount);//GBuffers
            r += GpuTexture.EstimateVramUsage(width, height, Format.R32G32B32A32_Float, 1, true, Format.D32_Float);//SceneColour
            r += GpuTexture.EstimateVramUsage(width, height, Format.R32_Float, 1, false, Format.Unknown);//SceneDepth
            r += GpuTexture.EstimateVramUsage(width, height, Format.R32_Float, 1, false, Format.Unknown, false, GpuTexture.GetMipChainSize(width, height, 4));//SceneHiZ
            r += GpuTexture.EstimateVramUsage(width, height, Format.R16G16B16A16_Float);//SSRMain
            r += GpuTexture.EstimateVramUsage(width, height, Format.R32G32B32A32_Float, 1, false, Format.Unknown, false, GpuTexture.GetMipChainSize(width, height));//SSRBlur
            r += GpuTexture.EstimateVramUsage(width / 2, height / 2, Format.R32G32B32A32_Float);//SSRTemp
            r += GpuTexture.EstimateVramUsage(ssaow, ssaoh, Format.R8_UNorm, 1, false, Format.Unknown) * 2;//SSAOMain,SSAOBlur
            return r;
        }


        public DeferredScene(Device device, int width, int height, int ssaaSampleCount, int msaaSampleCount)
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

            GBuffers = new GpuMultiTexture(Device, Width, Height, GBufferFormats, true, Format.D32_Float, MSAASampleCount);
            VramUsage += GBuffers.VramUsage;

            SceneColour = new GpuTexture(Device, Width, Height, Format.R32G32B32A32_Float, 1, 0, true, Format.D32_Float);
            VramUsage += SceneColour.VramUsage;

            SceneDepth = new GpuTexture(Device, Width, Height, Format.R32_Float);
            VramUsage += SceneDepth.VramUsage;

            SceneHiZ = new GpuTexture(Device, Width, Height, Format.R32_Float, 1, 0, false, Format.Unknown, false, GpuTexture.GetMipChainSize(Width, Height, 4));
            VramUsage += SceneHiZ.VramUsage;

            SSRMain = new GpuTexture(Device, Width, Height, Format.R16G16B16A16_Float);
            VramUsage += SSRMain.VramUsage;

            SSRBlur = new GpuTexture(Device, Width, Height, Format.R32G32B32A32_Float, 1, 0, false, Format.Unknown, false, GpuTexture.GetMipChainSize(width, height));
            VramUsage += SSRBlur.VramUsage;

            SSRTemp = new GpuTexture(Device, Width / 2, Height / 2, Format.R32G32B32A32_Float);
            VramUsage += SSRTemp.VramUsage;

            int ssaods = SSAODownscale.GetInt();
            int ssaow = Width / ssaods;
            int ssaoh = Height / ssaods;
            SSAOOffset = new Vector2(0.5f / ssaow, 0.5f / ssaoh);
            SSAOViewport = new Viewport(0, 0, ssaow, ssaoh, 0, 1);
            SSAOMain = new GpuTexture(Device, ssaow, ssaoh, Format.R8_UNorm);
            SSAOBlur = new GpuTexture(Device, ssaow, ssaoh, Format.R8_UNorm);
            VramUsage += SSAOMain.VramUsage + SSAOBlur.VramUsage;

        }
        public void DisposeBuffers()
        {
            if (GBuffers != null)
            {
                GBuffers.Dispose();
                GBuffers = null;
            }
            if (SceneColour != null)
            {
                SceneColour.Dispose();
                SceneColour = null;
            }
            if (SceneDepth != null)
            {
                SceneDepth.Dispose();
                SceneDepth = null;
            }
            if (SceneHiZ != null)
            {
                SceneHiZ.Dispose();
                SceneHiZ = null;
            }
            if (SSRMain != null)
            {
                SSRMain.Dispose();
                SSRMain = null;
            }
            if (SSRBlur != null)
            {
                SSRBlur.Dispose();
                SSRBlur = null;
            }
            if (SSRTemp != null)
            {
                SSRTemp.Dispose();
                SSRTemp = null;
            }
            if (SSAOMain != null)
            {
                SSAOMain.Dispose();
                SSAOMain = null;
            }
            if (SSAOBlur != null)
            {
                SSAOBlur.Dispose();
                SSAOBlur = null;
            }
            VramUsage = 0;
        }


        public void Clear(DeviceContext context)
        {
            GBuffers.Clear(context, new ColourF(0, 0, 0, 0));
            SceneColour.Clear(context, new ColourF(0, 0, 0, 0));
            SSAOBlur.Clear(context, new ColourF(0, 0, 0, 0));
        }
        public void ClearDepth(DeviceContext context)
        {
            GBuffers.ClearDepth(context);
            SceneColour.ClearDepth(context);
        }
        public void SetGBuffers(DeviceContext context)
        {
            GBuffers.SetRenderTargets(context);
            context.Rasterizer.SetViewport(Viewport);
        }
        public void SetSceneColour(DeviceContext context)
        {
            SceneColour.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);
        }



        public DeferredShader EnsureShader(Renderer renderer)
        {
            var rshader = renderer.RenderableCache.GetRenderableShader(DeferredShader);
            if ((rshader == null) || (rshader.IsLoaded == false)) return null;
            return rshader.Shader as DeferredShader;
        }



        public bool RenderDebugOutput(Renderer renderer, DeviceContext context)
        {
            var dbgstr = DebugOutput.GetString();
            if (string.IsNullOrEmpty(dbgstr)) return false;


            int gbufindex = 0;
            uint depth = 0;
            uint alpha = 0;
            bool ssaomain = false;
            bool ssaoblur = false;
            bool ssrmain = false;
            int samplecount = MSAASampleCount;
            switch (dbgstr)
            {
                default:
                case "off":
                case "Off":
                case "none":
                case "None": return false;
                case "0":
                case "albo":
                case "albedo":
                case "Albedo": break;
                case "Albedo.a":
                case "albo.a":
                case "albo a": alpha = 1; break;
                case "1":
                case "norm":
                case "normals":
                case "Normals": gbufindex = 1; break;
                case "Normals.a":
                case "norm.a":
                case "norm a": gbufindex = 1; alpha = 1; break;
                case "2":
                case "spec":
                case "specular":
                case "Specular": gbufindex = 2; break;
                case "Specular.a":
                case "spec.a":
                case "spec a": gbufindex = 2; alpha = 1; break;
                case "3":
                case "irra":
                case "irradiance":
                case "Irradiance": gbufindex = 3; break;
                case "Irradiance.a":
                case "irra.a":
                case "irra a": gbufindex = 3; alpha = 1; break;
                case "4":
                case "depth":
                case "Depth": depth = 1; break;
                case "5":
                case "ssao":
                case "ssao.main":
                case "SSAO":
                case "SSAO.main": ssaomain = true; samplecount = 1; depth = 2; alpha = (uint)SSAODownscale.GetInt(); break;
                case "6":
                case "ssao.blur":
                case "SSAO.blur": ssaoblur = true; samplecount = 1; depth = 2; alpha = (uint)SSAODownscale.GetInt(); break;
                case "7":
                case "ssr":
                case "ssr.main":
                case "SSR":
                case "SSR.main": ssrmain = true; samplecount = 1; break;
            }
            var srv = (depth==1) ? GBuffers.DepthSRV : GBuffers.SRVs[gbufindex];
            if (ssaomain) srv = SSAOMain.SRV;
            if (ssaoblur) srv = SSAOBlur.SRV;
            if (ssrmain) srv = SSRMain.SRV;

            SetSceneColour(context);
            SceneColour.ClearDepth(context);

            var cs = renderer.CommonShaders;
            var fq = renderer.RenderShapes.FullscreenQuad;
            var rs = renderer.RenderStates;
            var dvars = cs.CopyDebugVars;
            dvars.SampleCount.Set((uint)samplecount);
            dvars.SampleMult.Set(1.0f / (samplecount * samplecount));
            dvars.DepthDisplay.Set(depth);
            dvars.AlphaDisplay.Set(alpha);
            dvars.Update(context);
            context.OutputMerger.DepthStencilState = rs.DSEnabled;
            context.OutputMerger.BlendState = rs.BSDisabled;
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set((samplecount > 1) ? cs.CopyDebugPSMS.Shader : cs.CopyDebugPS.Shader);
            context.PixelShader.SetShaderResources(0, srv);
            context.PixelShader.SetConstantBuffer(0, dvars.Buffer);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.OutputMerger.BlendState = rs.BSDefault;
            return true;
        }



        public void LightingPrePass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //prepare SceneDepth and perform SSR pre-pass and SSAO pass.

            HiZPass(renderer, context, view);

            ResolveSceneDepth(renderer, context);

            //SSRMainPass(renderer, context, view);//WIP

            SSAOPass(renderer, context, view);
            
            SetSceneColour(context);//next, lights get rendered to scene colour

        }

        public void TranslucencyPrePass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //generate blurred mip chain of scene colour for screen space refractions and reflections
            //then perform screen space reflections pass

            BlurSceneColour(renderer, context, view);

            //SSRFinalPass(renderer, context, view);//WIP

            SetSceneColour(context);//not strictly necessary as translucency shader should control render targets
        }


        public void HiZPass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //generate the Hi-Z buffer from GBuffers.DepthSRV
            //first linearize device Z from gbuffer into HiZ mip 0
            //then generate mips using the nearest Z value in each 2x2 (note: linear Z values are negative!)

            var shader = EnsureShader(renderer);
            if (shader == null) return;

            var cs = renderer.CommonShaders;
            var fq = renderer.RenderShapes.FullscreenQuad;
            var il = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);

            SceneHiZ.SetMipRenderTarget(context, 0);

            var vars = shader.HiZVars;
            var proj = view.LocalProjection;// Projections[0];
            vars.ProjInv.Set(ref proj.Params.ProjInvMatrix);
            vars.SampleCount.Set(MSAASampleCount);
            vars.SceneWidthInv.Set(1.0f / view.Params.Width);
            vars.SceneHeightInv.Set(1.0f / view.Params.Height);
            vars.Update(context);

            renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            context.Rasterizer.SetViewport(Viewport);
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(shader.HiZLinPS.Shader);
            context.PixelShader.SetConstantBuffer(0, vars.Buffer);
            context.PixelShader.SetShaderResource(0, GBuffers.DepthSRV);
            context.InputAssembler.InputLayout = il;
            fq.Render(context);

            var vp = Viewport;
            for (int i = 1; i < SceneHiZ.Mips; i++)
            {
                vp.Width = ((int)vp.Width) / 2;
                vp.Height = ((int)vp.Height) / 2;
                SceneHiZ.SetMipRenderTarget(context, i);
                context.Rasterizer.SetViewport(vp);
                context.VertexShader.Set(cs.EmptyVS.Shader);
                context.PixelShader.Set(shader.HiZMipPS.Shader);
                context.PixelShader.SetShaderResource(0, SceneHiZ.MipSRVs[i - 1]);
                context.InputAssembler.InputLayout = il;
                fq.Render(context);
            }

        }

        public void ResolveSceneDepth(Renderer renderer, DeviceContext context)
        {
            //manually resolve/copy the scene depth for use with SSAO, SSR etc
            SceneDepth.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);
            renderer.CopyDirectMS(context, GBuffers.DepthSRV);

            //also copy the result of this into SceneColour depth buffer for use with lights culling
            context.OutputMerger.SetRenderTargets((RenderTargetView)null);
            context.CopyResource(SceneDepth.Texture, SceneColour.Depth);
        }

        public void BlurSceneColour(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //blur scene colour buffer to SSRBlur mipmaps, for use with screen space reflections/refractions

            var shader = EnsureShader(renderer);
            if (shader == null) return;

            if (SSRBlur == null) return;
            if (SSREnable.GetBool() == false) return;

            //first mip is a direct copy of the scene colour buffer...
            SSRBlur.SetMipRenderTarget(context, 0);
            context.Rasterizer.SetViewport(Viewport);
            renderer.CopyDirect(context, SceneColour.SRV);

            renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            var cs = renderer.CommonShaders;
            var fq = renderer.RenderShapes.FullscreenQuad;
            var vp = Viewport;
            var il = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            for (int i = 1; i < SSRBlur.Mips; i++)
            {
                //use the previous mip as source for the next mip.
                //perform horizontal blur into temp buffer first, then vertical blur into the current mip.

                vp.Width = ((int)vp.Width) / 2;
                vp.Height = ((int)vp.Height) / 2;
                
                SSRTemp.SetRenderTarget(context);
                context.Rasterizer.SetViewport(vp);
                context.VertexShader.Set(cs.EmptyVS.Shader);
                context.PixelShader.Set(shader.SSRBlurHPS.Shader);
                context.PixelShader.SetShaderResource(0, SSRBlur.MipSRVs[i - 1]);
                context.InputAssembler.InputLayout = il;
                fq.Render(context);

                SSRBlur.SetMipRenderTarget(context, i);
                context.Rasterizer.SetViewport(vp);
                context.VertexShader.Set(cs.EmptyVS.Shader);
                context.PixelShader.Set(shader.SSRBlurVPS.Shader);
                context.PixelShader.SetShaderResource(0, SSRTemp.SRV);
                context.InputAssembler.InputLayout = il;
                fq.Render(context);

            }

            context.OutputMerger.SetRenderTargets((RenderTargetView)null);

        }

        public void SSRMainPass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //build screen space reflection UV lookup buffer

            var shader = EnsureShader(renderer);
            if (shader == null) return;

            if (SSREnable.GetBool() == false) return;
            if (SSRMain == null) return;

            var fq = renderer.RenderShapes.FullscreenQuad;

            var vars = shader.SSRVars;
            var proj = view.LocalProjection;// Projections[0];
            vars.View.Set(ref proj.Params.ViewMatrix);
            vars.ViewProj.Set(ref proj.Params.ViewProjMatrix);
            vars.ViewProjInv.Set(ref proj.Params.ViewProjInvMatrix);
            vars.ProjInv.Set(ref proj.Params.ProjInvMatrix);
            vars.Proj.Set(ref proj.Params.ProjMatrix);
            vars.SampleCount.Set(MSAASampleCount);
            vars.SceneHiZMips.Set(SceneHiZ.Mips);
            vars.SceneWidth.Set(view.Params.Width);
            vars.SceneHeight.Set(view.Params.Height);
            vars.SceneWidthInv.Set(1.0f / view.Params.Width);
            vars.SceneHeightInv.Set(1.0f / view.Params.Height);
            vars.Update(context);

            SSRMain.SetRenderTarget(context);
            renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            context.Rasterizer.SetViewport(Viewport);
            context.VertexShader.Set(shader.SSRMainVS.Shader);
            context.PixelShader.Set(shader.SSRMainPS.Shader);
            context.PixelShader.SetConstantBuffer(0, vars.Buffer);
            context.PixelShader.SetShaderResource(0, GBuffers.DepthSRV);
            context.PixelShader.SetShaderResource(1, GBuffers.SRVs[1]);//gbuffer normals
            context.PixelShader.SetShaderResource(2, SceneHiZ.SRV);
            context.InputAssembler.InputLayout = shader.SSRMainVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

        }

        public void SSRFinalPass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            //perform final screen space reflections, using blurred mip chain

            var shader = EnsureShader(renderer);
            if (shader == null) return;

            if (SSREnable.GetBool() == false) return;
            if (SSRMain == null) return;
            if (SSRBlur == null) return;

            SetSceneColour(context);

            var cs = renderer.CommonShaders;
            var rs = renderer.RenderStates;
            var fq = renderer.RenderShapes.FullscreenQuad;
            context.Rasterizer.SetViewport(Viewport);
            renderer.SetShaderState(context, ShaderState.SolidNoDepth, true);
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(shader.SSRFinalPS.Shader);
            context.PixelShader.SetShaderResource(0, SSRMain.SRV);
            context.PixelShader.SetShaderResource(1, SSRBlur.SRV);
            context.PixelShader.SetSamplers(0, rs.SSClampLinear);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);

        }

        public void SSAOPass(Renderer renderer, DeviceContext context, RenderableSceneView view)
        {
            var shader = EnsureShader(renderer);
            if (shader == null) return;

            if (SSAOEnable.GetBool() == false) return;

            var rs = renderer.RenderStates;
            var fq = renderer.RenderShapes.FullscreenQuad;
            SSAOSampler = rs.SSClampLinear;

            //init SSAO data if necessary
            //set SSAO primary target
            //use gbuffer normals and depth to calculate noisy SSAO
            //blur

            var consts = shader.SSAOConsts;
            if (SSAOSamples == null)
            {
                var rnd = new Random(0x1234567);
                var sc = Math.Min(SSAOSampleCount.GetInt(), 64);
                SSAOSamples = new Vector4[sc];
                for (int i = 0; i < sc; i++)
                {
                    var v = Vector3.Normalize(new Vector3(rnd.NextFloat(-1, 1), rnd.NextFloat(-1, 1), rnd.NextFloat(0.8f, 1)));
                    var s = (float)i / sc;
                    SSAOSamples[i] = new Vector4(v * (0.1f + 0.9f * s), 0);
                }
                SSAONoise = new Vector4[16];
                for (int i = 0; i < 16; i++)
                {
                    var v = new Vector3(rnd.NextFloat(-1, 1), rnd.NextFloat(-1, 1), 0);
                    SSAONoise[i] = new Vector4(Vector3.Normalize(v), 0);
                }
                consts.Noise.SetArray(SSAONoise);
                consts.Samples.SetArray(SSAOSamples);
                consts.Update(context);
            }

            var txs = new Vector3(SSAOViewport.Width, SSAOViewport.Height, SSAODistanceBias.GetFloat() / Math.Min(SSAOViewport.Width, SSAOViewport.Height));

            var vars = shader.SSAOVars;
            vars.View.Set(ref view.LocalProjection.Params.ViewMatrix);
            vars.ViewProj.Set(ref view.LocalProjection.Params.ProjMatrix);
            vars.ViewProjInv.Set(ref view.LocalProjection.Params.ProjInvMatrix);
            vars.SampleRadius.Set(SSAOSampleRadius.GetFloat());
            vars.SampleCount.Set(SSAOSampleCount.GetInt());
            vars.SampleMult.Set(1.0f / SSAOSampleCount.GetInt());
            vars.Downscale.Set(SSAODownscale.GetInt());
            vars.TexelSize.Set(ref txs);
            vars.Strength.Set(SSAOStrength.GetFloat());
            vars.Update(context);


            renderer.SetShaderState(context, ShaderState.Solid, true);


            var vs = shader.SSAOVS;
            var psmain = (MSAASampleCount > 1) ? shader.SSAOPSMainMS : shader.SSAOPSMain;
            var psblur = shader.SSAOPSBlur;
            SSAOMain.SetRenderTarget(context);
            context.Rasterizer.SetViewport(SSAOViewport);
            context.VertexShader.Set(vs.Shader);
            context.PixelShader.Set(psmain.Shader);
            context.PixelShader.SetConstantBuffer(0, consts.Buffer);
            context.PixelShader.SetConstantBuffer(1, vars.Buffer);
            context.PixelShader.SetShaderResource(0, SceneDepth.SRV);
            context.PixelShader.SetShaderResource(1, GBuffers.SRVs[1]);//gbuffer normals
            context.PixelShader.SetShaderResource(2, SceneHiZ.SRV);
            context.PixelShader.SetSamplers(0, rs.SSClampLinear);
            context.InputAssembler.InputLayout = vs.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);


            SSAOBlur.SetRenderTarget(context);
            context.Rasterizer.SetViewport(SSAOViewport);
            context.VertexShader.Set(vs.Shader);
            context.PixelShader.Set(psblur.Shader);
            context.PixelShader.SetConstantBuffer(1, vars.Buffer);
            context.PixelShader.SetShaderResource(0, SceneDepth.SRV);
            context.PixelShader.SetShaderResource(1, SSAOMain.SRV);
            context.InputAssembler.InputLayout = vs.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);



            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetConstantBuffer(0, null);
            context.PixelShader.SetConstantBuffer(1, null);
            context.PixelShader.SetShaderResources(0, null, null, null);
        }


        public void SSAAPass(Renderer renderer, DeviceContext context)
        {
            var shader = EnsureShader(renderer);
            if (shader == null) return;

            //do supersample antialiasing from SceneColour
            //if SSAA sample count is 1, just copy SceneColour to the current target

            var rs = renderer.RenderStates;
            var fq = renderer.RenderShapes.FullscreenQuad;
            var svars = shader.SSAAVars;
            svars.SampleCount.Set((uint)SSAASampleCount);
            svars.SampleMult.Set(1.0f / (SSAASampleCount * SSAASampleCount));
            svars.TexelSizeX.Set(1.0f / Width);
            svars.TexelSizeY.Set(1.0f / Height);
            svars.Update(context);
            context.VertexShader.Set(shader.SSAAVS.Shader);
            context.PixelShader.Set(shader.SSAAPS.Shader);
            context.PixelShader.SetShaderResources(0, SceneColour.SRV);
            context.PixelShader.SetSamplers(0, rs.SSClampPoint);
            context.PixelShader.SetConstantBuffer(0, svars.Buffer);
            context.InputAssembler.InputLayout = shader.SSAAVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.PixelShader.SetSamplers(0, null, null);
        }



    }

    public class DeferredShader : Shader
    {
        public DeferredShaderSSAOConsts SSAOConsts = new DeferredShaderSSAOConsts();
        public DeferredShaderSSAOVars SSAOVars = new DeferredShaderSSAOVars();
        public DeferredShaderSSAAVars SSAAVars = new DeferredShaderSSAAVars();
        public DeferredShaderSSRVars SSRVars = new DeferredShaderSSRVars();
        public DeferredShaderHiZVars HiZVars = new DeferredShaderHiZVars();

        public ShaderCodePS HiZLinPS = CoreShaders.GetCode<ShaderCodePS>("DeferredHiZLinPS");
        public ShaderCodePS HiZMipPS = CoreShaders.GetCode<ShaderCodePS>("DeferredHiZMipPS");
        public ShaderCodeVS SSAOVS = CoreShaders.GetCode<ShaderCodeVS>("DeferredSSAOVS");
        public ShaderCodePS SSAOPSMain = CoreShaders.GetCode<ShaderCodePS>("DeferredSSAOPSMain");
        public ShaderCodePS SSAOPSMainMS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSAOPSMainMS");
        public ShaderCodePS SSAOPSBlur = CoreShaders.GetCode<ShaderCodePS>("DeferredSSAOPSBlur");
        public ShaderCodeVS SSAAVS = CoreShaders.GetCode<ShaderCodeVS>("DeferredSSAAVS");
        public ShaderCodePS SSAAPS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSAAPS");
        public ShaderCodePS SSRBlurHPS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSRBlurHPS");
        public ShaderCodePS SSRBlurVPS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSRBlurVPS");
        public ShaderCodeVS SSRMainVS = CoreShaders.GetCode<ShaderCodeVS>("DeferredSSRMainVS");
        public ShaderCodePS SSRMainPS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSRMainPS");
        public ShaderCodePS SSRFinalPS = CoreShaders.GetCode<ShaderCodePS>("DeferredSSRFinalPS");

        public DeferredShader()
        {
            Name = "DeferredScene";

            VarBuffers[SSAOConsts.Name] = SSAOConsts;
            VarBuffers[SSAOVars.Name] = SSAOVars;
            VarBuffers[SSAAVars.Name] = SSAAVars;
            VarBuffers[SSRVars.Name] = SSRVars;
            VarBuffers[HiZVars.Name] = HiZVars;

            AllCode = new ShaderCode[]
            {
                HiZLinPS,
                HiZMipPS,
                SSAOVS,
                SSAOPSMain,
                SSAOPSMainMS,
                SSAOPSBlur,
                SSAAVS,
                SSAAPS,
                SSRBlurHPS,
                SSRBlurVPS,
                SSRMainVS,
                SSRMainPS,
                SSRFinalPS,
            };

            SSAOPSMain.InitVars(SSAOConsts, SSAOVars);
            SSAOPSMainMS.InitVars(SSAOConsts, SSAOVars);
            SSAOPSBlur.InitVars(SSAOConsts, SSAOVars);
            SSAAPS.InitVars(SSAAVars);
            SSRMainPS.InitVars(SSRVars);
            HiZLinPS.InitVars(HiZVars);
        }

        public override Shader Create()
        {
            return new DeferredShader();
        }
    }

    public class DeferredShaderHiZVars : ShaderVarBuffer
    {
        public ShaderVar ProjInv = new ShaderVar(ShaderVarType.Float4x4, "ProjInv");
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SampleCount");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar SceneWidthInv = new ShaderVar(ShaderVarType.Float, "SceneWidthInv");
        public ShaderVar SceneHeightInv = new ShaderVar(ShaderVarType.Float, "SceneHeightInv");

        public DeferredShaderHiZVars()
        {
            Name = "DeferredHiZVars";
            Init(true, ProjInv, SampleCount, Unused1, SceneWidthInv, SceneHeightInv);
        }
    }
    public class DeferredShaderSSAOConsts : ShaderVarBuffer
    {
        public ShaderVar Noise = new ShaderVar(ShaderVarType.Float4, "SSAONoise", 16);
        public ShaderVar Samples = new ShaderVar(ShaderVarType.Float4, "SSAOSamples", 64);

        public DeferredShaderSSAOConsts()
        {
            Name = "DeferredSSAOConsts";
            Init(true, Noise, Samples);
        }
    }
    public class DeferredShaderSSAOVars : ShaderVarBuffer
    {
        public ShaderVar View = new ShaderVar(ShaderVarType.Float4x4, "View");
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar SampleRadius = new ShaderVar(ShaderVarType.Float, "SSAOSampleRadius");
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.Int, "SSAOSampleCount");
        public ShaderVar SampleMult = new ShaderVar(ShaderVarType.Float, "SSAOSampleMult");
        public ShaderVar Downscale = new ShaderVar(ShaderVarType.Int, "SSAODownscale");
        public ShaderVar TexelSize = new ShaderVar(ShaderVarType.Float3, "TexelSize");
        public ShaderVar Strength = new ShaderVar(ShaderVarType.Float, "Strength");

        public DeferredShaderSSAOVars()
        {
            Name = "DeferredSSAOVars";
            Init(true, View, ViewProj, ViewProjInv, SampleRadius, SampleCount, SampleMult, Downscale, TexelSize, Strength);
        }
    }
    public class DeferredShaderSSAAVars : ShaderVarBuffer
    {
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SSAASampleCount");
        public ShaderVar SampleMult = new ShaderVar(ShaderVarType.Float, "SSAASampleMult");
        public ShaderVar TexelSizeX = new ShaderVar(ShaderVarType.Float, "SSAATexelSizeX");
        public ShaderVar TexelSizeY = new ShaderVar(ShaderVarType.Float, "SSAATexelSizeY");

        public DeferredShaderSSAAVars()
        {
            Name = "DeferredSSAAVars";
            Init(true, SampleCount, SampleMult, TexelSizeX, TexelSizeY);
        }
    }
    public class DeferredShaderSSRVars : ShaderVarBuffer
    {
        public ShaderVar View = new ShaderVar(ShaderVarType.Float4x4, "View");
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar ProjInv = new ShaderVar(ShaderVarType.Float4x4, "ProjInv");
        public ShaderVar Proj = new ShaderVar(ShaderVarType.Float4x4, "Proj");
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SampleCount");
        public ShaderVar SceneHiZMips = new ShaderVar(ShaderVarType.UInt, "SceneHiZMips");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar Unused2 = new ShaderVar(ShaderVarType.UInt, "Unused2");
        public ShaderVar SceneWidth = new ShaderVar(ShaderVarType.UInt, "SceneWidth");
        public ShaderVar SceneHeight = new ShaderVar(ShaderVarType.UInt, "SceneHeight");
        public ShaderVar SceneWidthInv = new ShaderVar(ShaderVarType.Float, "SceneWidthInv");
        public ShaderVar SceneHeightInv = new ShaderVar(ShaderVarType.Float, "SceneHeightInv");

        public DeferredShaderSSRVars()
        {
            Name = "DeferredSSRVars";
            Init(true, View, ViewProj, ViewProjInv, ProjInv, Proj, SampleCount, SceneHiZMips, Unused1, Unused2, SceneWidth, SceneHeight, SceneWidthInv, SceneHeightInv);
        }
    }


}
