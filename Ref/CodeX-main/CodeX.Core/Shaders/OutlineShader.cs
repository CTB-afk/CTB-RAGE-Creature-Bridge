using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Shaders
{
    public class OutlineShader : Shader
    {
        public ShaderCodeVS MaskVS = CoreShaders.GetCode<ShaderCodeVS>("OutlineMaskVS");
        public ShaderCodePS MaskPS = CoreShaders.GetCode<ShaderCodePS>("OutlineMaskPS");
        public ShaderCodeVS BlurVS = CoreShaders.GetCode<ShaderCodeVS>("OutlineBlurVS");
        public ShaderCodePS BlurPS = CoreShaders.GetCode<ShaderCodePS>("OutlineBlurPS");

        public OutlineShaderInstVars InstVars = new OutlineShaderInstVars();
        public OutlineShaderBoneVars BoneVars = new OutlineShaderBoneVars();
        public OutlineShaderBlurVars BlurVars = new OutlineShaderBlurVars();

        public ShaderTexture Instances1 = new ShaderTexture("Instances1");

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");

        public GpuTexture MaskTex;
        public GpuTexture BlurTex;
        public Viewport Viewport;

        public OutlineShader()
        {
            Name = "OutlineShader";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[BoneVars.Name] = BoneVars;
            VarBuffers[BlurVars.Name] = BlurVars;

            AllCode = new ShaderCode[]
            {
                MaskVS,
                MaskPS,
                BlurVS,
                BlurPS,
            };

            MaskVS.RequiredVertexLayout = new VertexLayout("P");
            BlurVS.RequiredVertexLayout = new VertexLayout("P");

            MaskVS.InitVars(InstVars, BoneVars);
            MaskPS.InitVars(InstVars, BoneVars);
            BlurPS.InitVars(BlurVars);

            MaskVS.InitTextures(Instances1);

            MainTechnique.Init(new ShaderPass(MaskVS, MaskPS));

            Techniques[MainTechnique.Name] = MainTechnique;

        }


        public override Shader Create()
        {
            return new OutlineShader();
        }

        public override void Init(Renderer renderer)
        {
            base.Init(renderer);
            var size = DataSize;
            var w = renderer.WindowWidth;
            var h = renderer.WindowHeight;
            var f = SharpDX.DXGI.Format.R32_Float;
            size += GpuTexture.EstimateVramUsage(w, h, f) * 2;
            DataSize = size;
        }
        public override void Load(Device d)
        {
            base.Load(d);
        }
        public override void Unload()
        {
            base.Unload();
            DisposeBuffers();
        }

        private void EnsureBuffers()
        {
            //2x R32F buffers to match final window res

            var w = Renderer.WindowWidth;
            var h = Renderer.WindowHeight;
            var f = SharpDX.DXGI.Format.R32_Float;

            if (MaskTex != null)
            {
                if ((MaskTex.Width == w) && (MaskTex.Height == h))
                {
                    return;
                }
            }

            DisposeBuffers();

            MaskTex = new GpuTexture(Device, w, h, f);
            BlurTex = new GpuTexture(Device, w, h, f);
            Viewport = new Viewport(0, 0, w, h, 0, 1);

        }
        private void DisposeBuffers()
        {
            if (MaskTex != null)
            {
                MaskTex.Dispose();
                MaskTex = null;
            }
            if (BlurTex != null)
            {
                BlurTex.Dispose();
                BlurTex = null;
            }
        }

        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            return MainTechnique;
        }
        public override bool BeginBucket(DeviceContext context, RenderableSceneView view)
        {
            base.BeginBucket(context, view);

            EnsureBuffers();

            if (Renderer == null) return false;

            //render entities as a mask
            MaskTex.Clear(context, new ColourF(0.0f, 0.0f, 0.0f, 0.0f));
            MaskTex.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);

            Renderer.SetShaderState(context, ShaderState.SolidDSNoBlend, true);

            return true;
        }
        public override bool EndBucket(DeviceContext context, RenderableSceneView view)
        {
            base.EndBucket(context, view);

            if (Renderer == null) return false;
            var fq = Renderer.RenderShapes.FullscreenQuad;

            //blur pass 1 - horizontal - find edges in MaskTex and output to BlurTex
            BlurTex.Clear(context, new ColourF(0.0f, 0.0f, 0.0f, 0.0f));
            BlurTex.SetRenderTarget(context);
            context.Rasterizer.SetViewport(Viewport);


            BlurVars.Width.Set(3);
            BlurVars.StepDirectionX.Set(1);
            BlurVars.StepDirectionY.Set(0);
            BlurVars.Stage.Set(0);
            BlurVars.Update(context);

            Renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            context.VertexShader.Set(BlurVS.Shader);
            context.PixelShader.Set(BlurPS.Shader);
            context.PixelShader.SetShaderResources(0, MaskTex.SRV);
            context.PixelShader.SetConstantBuffer(0, BlurVars.Buffer);
            context.InputAssembler.InputLayout = BlurVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);



            //blur pass 2 - vertical - alpha blend output to view render target
            Renderer.SetViewRenderTarget(context, view, false);

            BlurVars.StepDirectionX.Set(0);
            BlurVars.StepDirectionY.Set(1);
            BlurVars.Stage.Set(1);
            BlurVars.Update(context);

            Renderer.SetShaderState(context, ShaderState.SolidNoDepth, true);
            context.VertexShader.Set(BlurVS.Shader);
            context.PixelShader.Set(BlurPS.Shader);
            context.PixelShader.SetShaderResources(0, MaskTex.SRV);
            context.PixelShader.SetShaderResources(1, BlurTex.SRV);
            context.PixelShader.SetConstantBuffer(0, BlurVars.Buffer);
            context.InputAssembler.InputLayout = BlurVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);


            context.VertexShader.Set(null);
            context.PixelShader.Set(null);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.InputAssembler.InputLayout = null;

            return true;
        }

        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            var ent = inst.Inst.Entity;
            var sov = ent?.ShaderOverride;
            var skel = inst.GetSkeleton();
            var bone = sov?.Bone;
            var light = sov?.Light;
            BoneVars.Buffer = skel?.Buffer;
            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.UseSkeleton.Set((BoneVars.Buffer != null) ? 1u : 0u);
            InstVars.UseBone.Set((uint)inst.Mesh.BoneIndex);
            InstVars.MeshTransformMode.Set(0u);
            if (sov != null)
            {
                BlurVars.OutlineColour.Set(ref sov.ColourValue);
            }
            else
            {
                var colour = Vector4.One;
                BlurVars.OutlineColour.Set(ref colour);
            }
            if (light != null)
            {
                Vector3 lpos, ldir, ltanx, ltany;
                if (bone != null)
                {
                    lpos = bone.AnimTransform.MultiplyW(light.Params.Position);
                    ldir = bone.AnimTransform.MultiplyRot(light.Params.Direction);
                    ltanx = bone.AnimTransform.MultiplyRot(light.Params.TangentX);
                }
                else
                {
                    lpos = light.Params.Position;
                    ldir = light.Params.Direction;
                    ltanx = light.Params.TangentX;
                }
                ltany = Vector3.Normalize(Vector3.Cross(ldir, ltanx));

                InstVars.UseLightType.Set((uint)light.Params.Type);
                InstVars.LightPosition.Set(ref lpos);
                InstVars.LightRange.Set(light.Params.Range);
                InstVars.LightDirection.Set(ref ldir);
                InstVars.LightExtent.Set(light.Params.Extents.Y);
                InstVars.LightTangentX.Set(ref ltanx);
                InstVars.LightAngle1.Set(light.Params.Angle1);
                InstVars.LightTangentY.Set(ref ltany);
                InstVars.LightAngle2.Set(light.Params.Angle2);
            }
            else
            {
                InstVars.UseLightType.Set(0u);

                var mesh = inst.Mesh.Mesh;
                InstVars.MeshTransformMode.Set(mesh.MeshTransformMode);
                if (mesh.MeshTransformMode != 0)
                {
                    InstVars.MeshTransform.Set(ref mesh.MeshTransform);
                }
            }

            var ibuf = inst.GetInstanceBuffer();
            if (ibuf != null)
            {
                var layout = ibuf.StructLayout;
                var l1 = /*(layout == 1) ||*/ (layout == 101);//currently just support the ModelBatchInstance
                //var l2 = (layout == 2);
                Instances1.Update(l1 ? ibuf.Buffer?.SRV : null);
                InstVars.UseInstanceBuffer.Set((uint)layout);
            }
            else
            {
                Instances1.ShaderResourceView = null;
                InstVars.UseInstanceBuffer.Set(0);
            }


            return true;
        }

    }


    public class OutlineShaderInstVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 WorldViewProj;
        row_major float3x4 MeshTransform;
        float4 OutlineColour;
        uint UseSkeleton;
        uint UseBone;
        uint UseLightType;
        uint UseInstanceBuffer;
        uint MeshTransformMode;
        uint InstUnused1;
        uint InstUnused2;
        uint InstUnused3;
        float3 LightPosition;
        float LightRange;
        float3 LightDirection;
        float LightExtent;
        float3 LightTangentX;
        float LightAngle1;
        float3 LightTangentY;
        float LightAngle2;
         */
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar MeshTransform = new ShaderVar(ShaderVarType.Float3x4, "MeshTransform");
        public ShaderVar OutlineColour = new ShaderVar(ShaderVarType.Float4, "OutlineColour");
        public ShaderVar UseSkeleton = new ShaderVar(ShaderVarType.UInt, "UseSkeleton");
        public ShaderVar UseBone = new ShaderVar(ShaderVarType.UInt, "UseBone");
        public ShaderVar UseLightType = new ShaderVar(ShaderVarType.UInt, "UseLightType");
        public ShaderVar UseInstanceBuffer = new ShaderVar(ShaderVarType.UInt, "UseInstanceBuffer");
        public ShaderVar MeshTransformMode = new ShaderVar(ShaderVarType.UInt, "MeshTransformMode");
        public ShaderVar InstUnused1 = new ShaderVar(ShaderVarType.UInt, "InstUnused1");
        public ShaderVar InstUnused2 = new ShaderVar(ShaderVarType.UInt, "InstUnused2");
        public ShaderVar InstUnused3 = new ShaderVar(ShaderVarType.UInt, "InstUnused3");
        public ShaderVar LightPosition = new ShaderVar(ShaderVarType.Float3, "LightPosition");
        public ShaderVar LightRange = new ShaderVar(ShaderVarType.Float, "LightRange");
        public ShaderVar LightDirection = new ShaderVar(ShaderVarType.Float3, "LightDirection");
        public ShaderVar LightExtent = new ShaderVar(ShaderVarType.Float, "LightExtent");
        public ShaderVar LightTangentX = new ShaderVar(ShaderVarType.Float3, "LightTangentX");
        public ShaderVar LightAngle1 = new ShaderVar(ShaderVarType.Float, "LightAngle1");
        public ShaderVar LightTangentY = new ShaderVar(ShaderVarType.Float3, "LightTangentY");
        public ShaderVar LightAngle2 = new ShaderVar(ShaderVarType.Float, "LightAngle2");

        public OutlineShaderInstVars()
        {
            Name = "OutlineInstVars";
            Init(true,
                WorldViewProj,
                MeshTransform,
                OutlineColour,
                UseSkeleton,
                UseBone,
                UseLightType,
                UseInstanceBuffer,
                MeshTransformMode,
                InstUnused1,
                InstUnused2,
                InstUnused3,
                LightPosition,
                LightRange,
                LightDirection,
                LightExtent,
                LightTangentX,
                LightAngle1,
                LightTangentY,
                LightAngle2
                );
        }
    }
    public class OutlineShaderBoneVars : ShaderVarBuffer
    {
        public ShaderVar BoneMatrices = new ShaderVar(ShaderVarType.Float3x4, "BoneMatrices", 256);
        public OutlineShaderBoneVars()
        {
            Name = "OutlineBoneVars";
            IsCached = true; //bone matrices are stored in a cached buffer in RenderableEntity
            Init(true, BoneMatrices);
        }
    }
    public class OutlineShaderBlurVars : ShaderVarBuffer
    {
        public ShaderVar OutlineColour = new ShaderVar(ShaderVarType.Float4, "OutlineColour");
        public ShaderVar StepDirectionX = new ShaderVar(ShaderVarType.Int, "StepDirectionX");
        public ShaderVar StepDirectionY = new ShaderVar(ShaderVarType.Int, "StepDirectionY");
        public ShaderVar Stage = new ShaderVar(ShaderVarType.Int, "Stage");
        public ShaderVar Width = new ShaderVar(ShaderVarType.Int, "Width");

        public OutlineShaderBlurVars()
        {
            Name = "OutlineBlurVars";
            Init(true,
                OutlineColour,
                StepDirectionX,
                StepDirectionY,
                Stage,
                Width
                );
        }
    }



}
