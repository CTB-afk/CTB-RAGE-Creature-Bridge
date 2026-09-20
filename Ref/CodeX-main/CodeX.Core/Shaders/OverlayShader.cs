using CodeX.Core.Engine;
using CodeX.Core.Rendering;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Shaders
{
    public class OverlayShader : Shader
    {
        public ShaderCodeVS OverlayVS = CoreShaders.GetCode<ShaderCodeVS>("OverlayVS");
        public ShaderCodePS OverlayPS = CoreShaders.GetCode<ShaderCodePS>("OverlayPS");

        public OverlayShaderInstVars InstVars = new OverlayShaderInstVars();
        public OverlayShaderMeshVars MeshVars = new OverlayShaderMeshVars();

        public ShaderTexture Instances1 = new ShaderTexture("Instances1");
        public ShaderTexture Texture = new ShaderTexture("Texture");

        public ShaderTechnique MainTechnique = new ShaderTechnique("MainTechnique");




        public OverlayShader()
        {
            Name = "OverlayShader";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[MeshVars.Name] = MeshVars;

            AllCode = new ShaderCode[]
            {
                OverlayVS,
                OverlayPS,
            };

            OverlayVS.RequiredVertexLayout = new VertexLayout("PNCTX");

            OverlayVS.InitVars(InstVars, MeshVars);
            OverlayPS.InitVars(InstVars, MeshVars);

            OverlayVS.InitTextures(Instances1);
            OverlayPS.InitTextures(Texture);

            MainTechnique.Init(new ShaderPass(OverlayVS, OverlayPS));

            Techniques[MainTechnique.Name] = MainTechnique;
        }


        public override Shader Create()
        {
            return new OverlayShader();
        }

        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            return MainTechnique;
        }

        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            var scene = view.Item.Scene;
            var lightdir = new Vector4(0, 0, -1, 1);
            var lightd = scene?.DefaultDirectionalLight;
            if (lightd != null)
            {
                lightdir = new Vector4(lightd.Params.Direction, 1.0f);
            }
            var lightamb = new Vector4(0.1f, 0.1f, 0.1f, 0.1f);
            InstVars.LightDir.Set(ref lightdir);
            InstVars.LightAmb.Set(ref lightamb);

            return true;
        }

        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
            if (mesh.ShaderInputs != null)
            {
                System.Buffer.BlockCopy(mesh.ShaderInputs.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
                MeshVars.IsDirty = true;
            }
            else
            {
                var pbr = new Vector3(0.5f, 0.0f, 0.0f);
                MeshVars.ShadingMode.Set(2u);
                MeshVars.ShadingMult.Set(1.5f);
                MeshVars.ShadingAdd.Set(5.0f);
                MeshVars.AlphaMult.Set(1.0f);
                MeshVars.PBRParams.Set(ref pbr);
                MeshVars.TransformMode.Set(0u);
            }
            return true;
        }

        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            var ibuf = inst.GetInstanceBuffer();
            if ((ibuf != null) && (ibuf.StructLayout == 1))
            {
                Instances1.Update(ibuf.Buffer?.SRV);
                InstVars.InstanceMode.Set(1u);
            }
            else
            {
                Instances1.ShaderResourceView = null;
                InstVars.InstanceMode.Set(0u);
            }

            var tex = Texture.Update(inst.Mesh?.GetTexture(0));
            if (tex == ShaderTextureStatus.NotLoaded) return false;
            InstVars.TextureMode.Set((tex == ShaderTextureStatus.Loaded) ? 1u : 0u);

            InstVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            InstVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            InstVars.World.Set(ref inst.Inst.WorldMatrix);

            return true;
        }

        public override DataBag2 CreateShaderInputs()
        {
            return MeshVars.GetDataBag();
        }
    }

    public class OverlayShaderInstVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 WorldViewProj;
        row_major float4x4 WorldView;
        row_major float4x4 World;
        float4 LightDir;
        uint InstanceMode;//0=none, 1=use instance buffer
        uint TextureMode;//0=none, 1=use texture
        float InstPad1;
        float InstPad2;
         */
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar LightDir = new ShaderVar(ShaderVarType.Float4, "LightDir");
        public ShaderVar LightAmb = new ShaderVar(ShaderVarType.Float4, "LightAmb");
        public ShaderVar InstanceMode = new ShaderVar(ShaderVarType.UInt, "InstanceMode");
        public ShaderVar TextureMode = new ShaderVar(ShaderVarType.UInt, "TextureMode");
        public ShaderVar InstPad1 = new ShaderVar(ShaderVarType.Float, "InstPad1");
        public ShaderVar InstPad2 = new ShaderVar(ShaderVarType.Float, "InstPad2");


        public OverlayShaderInstVars()
        {
            Name = "OutlineInstVars";
            Init(true,
                WorldViewProj,
                WorldView,
                World,
                LightDir,
                LightAmb,
                InstanceMode,
                TextureMode,
                InstPad1,
                InstPad2
                );
        }
    }

    public class OverlayShaderMeshVars : ShaderVarBuffer
    {
        /*
        uint ShadingMode;//0=none, 1=phongish, 2=pbrish
        float ShadingMult;
        float ShadingAdd;
        float AlphaMult;
        float3 PBRParams;
        uint TransformMode;//0=default, 1=screen space
         */
        public ShaderVar ShadingMode = new ShaderVar(ShaderVarType.UInt, "ShadingMode");
        public ShaderVar ShadingMult = new ShaderVar(ShaderVarType.Float, "ShadingMult");
        public ShaderVar ShadingAdd = new ShaderVar(ShaderVarType.Float, "ShadingAdd");
        public ShaderVar AlphaMult = new ShaderVar(ShaderVarType.Float, "AlphaMult");
        public ShaderVar PBRParams = new ShaderVar(ShaderVarType.Float3, "PBRParams");
        public ShaderVar TransformMode = new ShaderVar(ShaderVarType.UInt, "TransformMode");


        public OverlayShaderMeshVars()
        {
            Name = "OutlineMeshVars";
            Init(true,
                ShadingMode,
                ShadingMult,
                ShadingAdd,
                AlphaMult,
                PBRParams,
                TransformMode
                );
        }
    }

}
