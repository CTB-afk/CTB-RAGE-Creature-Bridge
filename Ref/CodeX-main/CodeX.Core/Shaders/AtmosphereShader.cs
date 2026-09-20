using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Shaders
{


    public class AtmosphereShader : Shader
    {
        public ShaderCodeVS AtmosphereVS = CoreShaders.GetCode<ShaderCodeVS>("AtmosphereVS");
        public ShaderCodePS AtmospherePS = CoreShaders.GetCode<ShaderCodePS>("AtmospherePS");

        public AtmosphereShaderVars AtmosphereVars = new AtmosphereShaderVars();

        public AtmosphereShaderParams CurrentParams;
        public Matrix4x4 CurrentViewRel;

        public AtmosphereShader()
        {
            Name = "AtmosphereShader";

            VarBuffers[AtmosphereVars.Name] = AtmosphereVars;

            AllCode = new ShaderCode[]
            {
                AtmosphereVS,
                AtmospherePS,
            };

            AtmosphereVS.InitVars(AtmosphereVars);
            AtmospherePS.InitVars(AtmosphereVars);
        }


        public override Shader Create()
        {
            return new AtmosphereShader();
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            var postscene = view.PostScene;
            if (postscene == null) return false;
            if (Renderer == null) return false;
            var ic = Renderer.RenderShapes.InvertedCube;

            var scenecolour = postscene.GetSceneColour(view);
            var scenedepth = postscene.GetSceneDepth(view);
            var samplecount = postscene.GetSceneDepthSampleCount(view);
            if (scenecolour == null) return false;

            var atmo = inst.Mesh.Model?.Model as Atmosphere;//this is naughty
            if (atmo == null) return false;

            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];


            postscene.SetPrimary(context);
            postscene.ClearPrimary(context);

            var ent = inst.Inst.EntityRef;
            var p = atmo.Params;
            var lights = atmo.LightSources;
            var lightCount = lights.Length;
            var atmoPos = inst.Inst.WorldMatrix.Translation;
            var worldinv = Matrix4x4Ext.Invert(inst.Inst.WorldMatrix);
            CurrentViewRel = proj.Params.RelMatrix;
            CurrentParams.StepCount = new Vector4(15.0f, samplecount, 0, 0);
            CurrentParams.CameraPosition = new Vector4(worldinv.MultiplyRot(-atmoPos), 0);
            CurrentParams.RadBrightnessOpacity = new Vector4(p.AtmosphereInnerRad, p.AtmosphereOuterRad, p.AtmosphereBrightness, p.AtmosphereOpacity);
            CurrentParams.AtmosphereColour = p.AtmosphereColour;
            CurrentParams.AtmosphereK = p.AtmosphereK;
            CurrentParams.AtmosphereG = p.AtmosphereG;
            CurrentParams.AtmosphereKEStar = p.AtmosphereKEStar;
            CurrentParams.LightCount = (uint)lightCount;
            CurrentParams.LightDirections = Matrix4x4.Identity;
            CurrentParams.LightColours = Matrix4x4.Identity;
            for (var i = 0; i < lightCount; i++)
            {
                var light = lights[i];
                CurrentParams.LightDirections.Row(light.Direction, i);
                CurrentParams.LightColours.Row(light.Colour, i);
            }

            AtmosphereVars.World.Set(ref inst.Inst.WorldMatrix);
            AtmosphereVars.WorldInv.Set(ref worldinv);
            AtmosphereVars.WorldView.Set(ref inst.Inst.WorldViewMatrix);
            AtmosphereVars.WorldViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            AtmosphereVars.ViewProjInv.Set(ref proj.Params.ViewProjInvMatrix);
            AtmosphereVars.AtmoParams.SetStruct(ref CurrentParams);
            AtmosphereVars.Update(context);

            Renderer.SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);

            AtmosphereVS.Begin(context);
            AtmospherePS.Begin(context);
            context.PixelShader.SetShaderResources(0, scenecolour);
            context.PixelShader.SetShaderResources(1, scenedepth);
            context.PixelShader.SetShaderResources(2, scenedepth);
            context.InputAssembler.InputLayout = AtmosphereVS.GetInputLayout(Device, ic.VertexLayout);
            ic.Render(context);
            AtmosphereVS.End(context);
            AtmospherePS.End(context);
            context.PixelShader.SetShaderResources(0, null, null, null);
            context.InputAssembler.InputLayout = null;


            var ok = postscene.RenderPrimaryToSceneColour(context, view);

            var pps = atmo.PostPasses;
            if (ok && (pps != null))
            {
                for (int i = 0; i < pps.Length; i++)
                {
                    pps[i].Render(context, Renderer, view, proj, atmo, ent);
                }
            }

            return ok;
        }

    }
    public struct AtmosphereShaderParams
    {
        public Vector4 StepCount;//~15.0
        public Vector4 CameraPosition;
        public Vector4 RadBrightnessOpacity;
        public Vector4 AtmosphereColour;
        public Vector4 AtmosphereK;
        public Vector4 AtmosphereG;
        public Vector4 AtmosphereKEStar;
        public uint LightCount;
        public uint LightCountPad0;
        public uint LightCountPad1;
        public uint LightCountPad2;
        public Matrix4x4 LightDirections;
        public Matrix4x4 LightColours;
    }
    public class AtmosphereShaderVars : ShaderVarBuffer
    {
        public ShaderVar World = new ShaderVar(ShaderVarType.Float4x4, "World");
        public ShaderVar WorldInv = new ShaderVar(ShaderVarType.Float4x4, "WorldInv");
        public ShaderVar WorldView = new ShaderVar(ShaderVarType.Float4x4, "WorldView");
        public ShaderVar WorldViewProj = new ShaderVar(ShaderVarType.Float4x4, "WorldViewProj");
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar AtmoParams = new ShaderVar(typeof(AtmosphereShaderParams), "AtmoParams");

        public AtmosphereShaderVars()
        {
            Name = "AtmosphereVars";
            Init(true,
                World,
                WorldInv,
                WorldView,
                WorldViewProj,
                ViewProjInv,
                AtmoParams
                );
        }
    }

    public abstract class AtmospherePostPass //base class to handle eg rings passes immediately after the atmosphere
    {
        public abstract void Render(DeviceContext context, Renderer renderer, RenderableSceneView view, RenderableSceneViewProjection proj, Atmosphere atmo, Entity ent);
    }

}
