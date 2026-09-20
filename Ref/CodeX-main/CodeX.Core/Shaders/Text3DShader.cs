using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Shaders
{
    public class Text3DShader : Shader
    {
        public ShaderCodeVS VSForward = CoreShaders.GetCode<ShaderCodeVS>("Text3DVSF");
        public ShaderCodeVS VSDeferred = CoreShaders.GetCode<ShaderCodeVS>("Text3DVSD");
        public ShaderCodeVS VSShadow = CoreShaders.GetCode<ShaderCodeVS>("Text3DVSS");
        public ShaderCodePS PSForward = CoreShaders.GetCode<ShaderCodePS>("Text3DPSF");
        public ShaderCodePS PSDeferred = CoreShaders.GetCode<ShaderCodePS>("Text3DPSD");
        public ShaderCodePS PSShadow = CoreShaders.GetCode<ShaderCodePS>("Text3DPSS");

        public ShaderTexture DistanceMap = new ShaderTexture("DistanceMap");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");

        public ShaderTechnique Forward = new ShaderTechnique("Forward");
        public ShaderTechnique Deferred = new ShaderTechnique("Deferred");
        public ShaderTechnique Shadow = new ShaderTechnique("Shadow");

        public Text3DShaderInstVars InstVars = new Text3DShaderInstVars();
        public Text3DShaderMeshVars MeshVars = new Text3DShaderMeshVars();
        public Text3DShaderSceneVars SceneVars = new Text3DShaderSceneVars();
        public Text3DShaderShadowmapVars ShadowmapVars = new Text3DShaderShadowmapVars();


        public Text3DShader()
        {
            Name = "Text3D";

            VarBuffers[InstVars.Name] = InstVars;
            VarBuffers[MeshVars.Name] = MeshVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[ShadowmapVars.Name] = ShadowmapVars;

            AllCode = new ShaderCode[]
            {
                VSForward,
                VSDeferred,
                VSShadow,
                PSForward,
                PSDeferred,
                PSShadow,
            };


            VSForward.RequiredVertexLayout = new VertexLayout("PNCTT");
            VSDeferred.RequiredVertexLayout = VSForward.RequiredVertexLayout;
            VSShadow.RequiredVertexLayout = VSForward.RequiredVertexLayout;

            VSForward.InitVars(InstVars, MeshVars, SceneVars, ShadowmapVars);
            VSDeferred.InitVars(InstVars, MeshVars, SceneVars);
            VSShadow.InitVars(InstVars, MeshVars, SceneVars);
            PSForward.InitVars(InstVars, MeshVars, SceneVars, ShadowmapVars);
            PSDeferred.InitVars(InstVars, MeshVars, SceneVars);
            PSShadow.InitVars(InstVars, MeshVars, SceneVars);

            PSForward.InitTextures(DistanceMap, Shadowmap);
            PSDeferred.InitTextures(DistanceMap);
            PSShadow.InitTextures(DistanceMap);


            Forward.Init(new ShaderPass(VSForward, PSForward));
            Deferred.Init(new ShaderPass(VSDeferred, PSDeferred));
            Shadow.Init(new ShaderPass(VSShadow, PSShadow));

            Techniques[Forward.Name] = Forward;
            Techniques[Deferred.Name] = Deferred;
            Techniques[Shadow.Name] = Shadow;

        }

        public override Shader Create()
        {
            return new Text3DShader();
        }
        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            switch (view.Shading)
            {
                case SceneViewShading.LDR:
                case SceneViewShading.Forward: return Forward;
                case SceneViewShading.Deferred: return Deferred;
                case SceneViewShading.DepthOnly: return Shadow;
                default: return null;
            }
        }
        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            if ((view.Shading == SceneViewShading.LDR) || (view.Shading == SceneViewShading.Forward))
            {
                //TODO: refactor this stuff with DefaultShader
                //update lighting info for forward shading, incl shadowmap/envmap
                var scene = view.Item.Scene;
                var csm = view.DefaultCSMShadowmap;
                var dir = scene.DefaultDirectionalLight;
                var amb = scene.DefaultAmbientLight;
                var ambx = amb.Params.AmbientBasisX;
                SceneVars.LightDir.Set(ref dir.Params.Direction);
                SceneVars.LightDirColour.Set(ref dir.Params.Colour1);
                SceneVars.LightDirAmbient.Set(ref dir.Params.Colour2);
                SceneVars.LightAmbColour1.Set(ref amb.Params.Colour1);
                SceneVars.LightAmbColour2.Set(ref amb.Params.Colour2);
                SceneVars.LightAmbColour3.Set(ref amb.Params.Colour3);
                SceneVars.LightAmbColour4.Set(ref amb.Params.Colour4);
                SceneVars.LightAmbBasisX.Set(ref ambx);
                SceneVars.LightAmbBasisY.Set(ref amb.Params.TangentY);
                SceneVars.LightAmbBasisZ.Set(ref amb.Params.Direction);
                SceneVars.EnableShadows.Set((csm != null) ? 1u : 0u);
                if (csm != null)
                {
                    Shadowmap.ShaderResourceView = csm.DepthTextureSRV;
                    Shadowmap.SamplerState = csm.DepthTextureSS;
                    csm.UpdateRenderVars(ShadowmapVars);
                }
            }
            return true;
        }
        public override bool UpdateMeshVars(RenderableMesh mesh)
        {
            var dist = DistanceMap.Update(mesh.GetTexture(0));
            if (dist == ShaderTextureStatus.NotLoaded) return false;

            if (mesh.ShaderInputs != null)
            {
                Buffer.BlockCopy(mesh.ShaderInputs.Data, 0, MeshVars.Data, 0, MeshVars.Data.Length);
                MeshVars.IsDirty = true;
            }
            else
            {
                //TODO: optimise this - store a cached copy of defaults!
                var ct = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);
                var sp = new Vector4(0.0f, 0.0f, 1.0f, 1.0f);//smoothness, metallicity, AO
                var ir = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);//ambient 1, ambient 2, emissive
                MeshVars.TextColourTint.Set(ref ct);
                MeshVars.TextSurfaceParams.Set(ref sp);
                MeshVars.TextSurfaceIrradiance.Set(ref ir);
            }

            return true;
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {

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


    public class Text3DShaderInstVars : ShaderVarBuffer
    {
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");

        public Text3DShaderInstVars()
        {
            Name = "Text3DShaderInstVars";
            Init(true,
                WorldViewProj,
                WorldView,
                World
                );
        }
    }
    public class Text3DShaderMeshVars : ShaderVarBuffer
    {
        public ShaderVar TextColourTint = new ShaderVar(ShaderVarType.Float4, "TextColourTint");
        public ShaderVar TextSurfaceParams = new ShaderVar(ShaderVarType.Float4, "TextSurfaceParams");
        public ShaderVar TextSurfaceIrradiance = new ShaderVar(ShaderVarType.Float4, "TextSurfaceIrradiance");

        public Text3DShaderMeshVars()
        {
            Name = "Text3DShaderMeshVars";
            Init(true,
                TextColourTint,
                TextSurfaceParams,
                TextSurfaceIrradiance
                );
        }
    }
    public class Text3DShaderSceneVars : ShaderVarBuffer
    {
        public ShaderVar LightDir = new ShaderVar(ShaderVarType.Float4, "LightDir");
        public ShaderVar LightDirColour = new ShaderVar(ShaderVarType.Float4, "LightDirColour");
        public ShaderVar LightDirAmbient = new ShaderVar(ShaderVarType.Float4, "LightDirAmbient");
        public ShaderVar LightAmbColour1 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour1");
        public ShaderVar LightAmbColour2 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour2");
        public ShaderVar LightAmbColour3 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour3");
        public ShaderVar LightAmbColour4 = new ShaderVar(ShaderVarType.Float4, "LightAmbColour4");
        public ShaderVar LightAmbBasisX = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisX");
        public ShaderVar LightAmbBasisY = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisY");
        public ShaderVar LightAmbBasisZ = new ShaderVar(ShaderVarType.Float4, "LightAmbBasisZ");
        public ShaderVar EnableShadows = new ShaderVar(ShaderVarType.UInt, "EnableShadows");
        public ShaderVar SceneUnused1 = new ShaderVar(ShaderVarType.UInt, "SceneUnused1");
        public ShaderVar SceneUnused2 = new ShaderVar(ShaderVarType.UInt, "SceneUnused2");
        public ShaderVar SceneUnused3 = new ShaderVar(ShaderVarType.UInt, "SceneUnused3");
        public Text3DShaderSceneVars()
        {
            Name = "Text3DShaderSceneVars";
            Init(true,
                LightDir,
                LightDirColour,
                LightDirAmbient,
                LightAmbColour1,
                LightAmbColour2,
                LightAmbColour3,
                LightAmbColour4,
                LightAmbBasisX,
                LightAmbBasisY,
                LightAmbBasisZ,
                EnableShadows,
                SceneUnused1,
                SceneUnused2,
                SceneUnused3
                );
        }
    }
    public class Text3DShaderShadowmapVars : CSMShaderShadowmapVars
    {
    }



    [StructLayout(LayoutKind.Sequential)]
    public struct Text3DVertex //vertex struct for meshes using the Text3DShader
    {
        public Vector4 Position;
        public Vector3 Normal;
        public Colour Colour;
        public Vector2 Texcoord;
        public Vector2 TextThresh;//min,max

        public Text3DVertex(Vector4 position, Vector3 normal, Colour colour, Vector2 texcoord, Vector2 thresh)
        {
            Position = position;
            Normal = normal;
            Colour = colour;
            Texcoord = texcoord;
            TextThresh = thresh;
        }
    }

}
