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

    public class LightShader : Shader
    {
        public ShaderCodeVS VSAmbient = CoreShaders.GetCode<ShaderCodeVS>("LightAmbientVS");
        public ShaderCodePS PSAmbient = CoreShaders.GetCode<ShaderCodePS>("LightAmbientPS");
        public ShaderCodePS PSAmbientMS = CoreShaders.GetCode<ShaderCodePS>("LightAmbientPSMS");
        public ShaderCodeVS VSDirectional = CoreShaders.GetCode<ShaderCodeVS>("LightDirectionalVS");
        public ShaderCodePS PSDirectional = CoreShaders.GetCode<ShaderCodePS>("LightDirectionalPS");
        public ShaderCodePS PSDirectionalMS = CoreShaders.GetCode<ShaderCodePS>("LightDirectionalPSMS");
        public ShaderCodeVS VSSpot = CoreShaders.GetCode<ShaderCodeVS>("LightSpotVS");
        public ShaderCodePS PSSpot = CoreShaders.GetCode<ShaderCodePS>("LightSpotPS");
        public ShaderCodePS PSSpotMS = CoreShaders.GetCode<ShaderCodePS>("LightSpotPSMS");
        public ShaderCodeVS VSPoint = CoreShaders.GetCode<ShaderCodeVS>("LightPointVS");
        public ShaderCodePS PSPoint = CoreShaders.GetCode<ShaderCodePS>("LightPointPS");
        public ShaderCodePS PSPointMS = CoreShaders.GetCode<ShaderCodePS>("LightPointPSMS");
        public ShaderCodeVS VSCapsule = CoreShaders.GetCode<ShaderCodeVS>("LightCapsuleVS");
        public ShaderCodePS PSCapsule = CoreShaders.GetCode<ShaderCodePS>("LightCapsulePS");
        public ShaderCodePS PSCapsuleMS = CoreShaders.GetCode<ShaderCodePS>("LightCapsulePSMS");

        public ShaderTechnique Deferred = new ShaderTechnique("Deferred");
        public ShaderTechnique DeferredMS = new ShaderTechnique("DeferredMS");

        public LightShaderAmbientVars AmbientVars = new LightShaderAmbientVars();
        public LightShaderDirectionalVars DirectionalVars = new LightShaderDirectionalVars();
        public LightShaderCSMShadowmapVars CSMShadowmapVars = new LightShaderCSMShadowmapVars();
        public LightShaderSceneVars SceneVars = new LightShaderSceneVars();
        public LightShaderInstVars InstVars = new LightShaderInstVars();

        public ShaderTexture GBufferDepth = new ShaderTexture("GBufferDepth");
        public ShaderTexture GBufferAlbedo = new ShaderTexture("GBufferAlbedo");
        public ShaderTexture GBufferNormal = new ShaderTexture("GBufferNormal");
        public ShaderTexture GBufferParams = new ShaderTexture("GBufferParams");
        public ShaderTexture GBufferIrradiance = new ShaderTexture("GBufferIrradiance");
        public ShaderTexture SSAOTexture = new ShaderTexture("SSAOTexture");
        public ShaderTexture Shadowmap = new ShaderTexture("Shadowmap");
        public ShaderTexture EnvIrraMap = new ShaderTexture("EnvIrraMap");
        public ShaderTexture EnvSplitMap = new ShaderTexture("EnvSplitMap");
        public ShaderTexture EnvBRDFMap = new ShaderTexture("EnvBRDFMap");


        public LightShader()
        {
            Name = "Light";

            AllCode = new ShaderCode[]
            {
                VSAmbient,
                PSAmbient,
                PSAmbientMS,
                VSDirectional,
                PSDirectional,
                PSDirectionalMS,
                VSSpot,
                PSSpot,
                PSSpotMS,
                VSPoint,
                PSPoint,
                PSPointMS,
                VSCapsule,
                PSCapsule,
                PSCapsuleMS,
            };

            PSAmbient.InitVars(AmbientVars);
            PSAmbientMS.InitVars(AmbientVars);
            PSDirectional.InitVars(DirectionalVars, CSMShadowmapVars);
            PSDirectionalMS.InitVars(DirectionalVars, CSMShadowmapVars);
            VSSpot.InitVars(SceneVars, InstVars);
            PSSpot.InitVars(SceneVars, InstVars);
            PSSpotMS.InitVars(SceneVars, InstVars);
            VSPoint.InitVars(SceneVars, InstVars);
            PSPoint.InitVars(SceneVars, InstVars);
            PSPointMS.InitVars(SceneVars, InstVars);
            VSCapsule.InitVars(SceneVars, InstVars);
            PSCapsule.InitVars(SceneVars, InstVars);
            PSCapsuleMS.InitVars(SceneVars, InstVars);

            PSAmbient.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, SSAOTexture, EnvIrraMap, EnvSplitMap, EnvBRDFMap);
            PSAmbientMS.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, SSAOTexture, EnvIrraMap, EnvSplitMap, EnvBRDFMap);
            PSDirectional.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, SSAOTexture, Shadowmap);
            PSDirectionalMS.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, SSAOTexture, Shadowmap);
            PSSpot.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, Shadowmap);
            PSSpotMS.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance, Shadowmap);
            PSPoint.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance);
            PSPointMS.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance);
            PSCapsule.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance);
            PSCapsuleMS.InitTextures(GBufferDepth, GBufferAlbedo, GBufferNormal, GBufferParams, GBufferIrradiance);


            Deferred.Init(
                new ShaderPass(VSAmbient, PSAmbient),
                new ShaderPass(VSDirectional, PSDirectional),
                new ShaderPass(VSSpot, PSSpot),
                new ShaderPass(VSPoint, PSPoint),
                new ShaderPass(VSCapsule, PSCapsule)
            );
            DeferredMS.Init(
                new ShaderPass(VSAmbient, PSAmbientMS),
                new ShaderPass(VSDirectional, PSDirectionalMS),
                new ShaderPass(VSSpot, PSSpotMS),
                new ShaderPass(VSPoint, PSPointMS),
                new ShaderPass(VSCapsule, PSCapsuleMS)
            );

            Techniques[Deferred.Name] = Deferred;
            Techniques[DeferredMS.Name] = DeferredMS;

            VarBuffers[AmbientVars.Name] = AmbientVars;
            VarBuffers[DirectionalVars.Name] = DirectionalVars;
            VarBuffers[CSMShadowmapVars.Name] = CSMShadowmapVars;
            VarBuffers[SceneVars.Name] = SceneVars;
            VarBuffers[InstVars.Name] = InstVars;


        }

        public override Shader Create()
        {
            return new LightShader();
        }
        public override ShaderTechnique GetTechnique(RenderableSceneView view, ref RenderableMeshInst inst, out int pass)
        {
            pass = 0;
            if (inst.Light != null)
            {
                pass = (int)inst.Light.Params.Type;
            }

            var sc = 1;
            if (view.DeferredScene != null)
            {
                sc = view.DeferredScene.MSAASampleCount;
            }
            switch (view.Shading)
            {
                case SceneViewShading.Deferred:
                    return (sc > 1) ? DeferredMS : Deferred;
                case SceneViewShading.LDR:
                case SceneViewShading.Forward:
                case SceneViewShading.DepthOnly:
                default: return null;
            }
        }
        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (inst.Light == null) return false;
            if (Renderer == null) return false;
            var rs = Renderer.RenderStates;

            DepthStencilState dsnew;
            switch (inst.Light.Params.Type) //TODO: optimise this?
            {
                case LightType.Ambient:
                case LightType.Directional:
                    dsnew = rs.DSDisableAll;//these lights don't use depth culling
                    break;
                default:
                    dsnew = rs.DSDisableWriteRev;//only render parts behind or at surface
                    break;
            }
            context.OutputMerger.DepthStencilState = dsnew;

            return base.Render(context, view, ref inst);
        }
        public override bool UpdateInstVars(ref RenderableMeshInst inst)
        {
            var skel = inst.GetSkeleton(true);//can't use mesh skeleton here, it's the shared light mesh
            var bones = skel?.Skeleton?.BoneTransforms;

            var l = inst.Light;
            if (l == null) return false;

            var sm = l.SceneView?.Shadowmap;
            var smenable = l.Params.CastShadows && (sm != null) && Renderer.EnableShadows.GetBool();

            switch (l.Params.Type)
            {
                case LightType.Ambient:
                    AmbientVars.Colour1.Set(ref l.Params.Colour1);
                    AmbientVars.Colour2.Set(ref l.Params.Colour2);
                    AmbientVars.Colour3.Set(ref l.Params.Colour3);
                    AmbientVars.Colour4.Set(ref l.Params.Colour4);
                    var bx = l.Params.AmbientBasisX;
                    AmbientVars.BasisX.Set(ref bx);
                    AmbientVars.BasisY.Set(ref l.Params.TangentY);
                    AmbientVars.BasisZ.Set(ref l.Params.Direction);
                    break;
                case LightType.Directional:
                    DirectionalVars.Direction.Set(ref l.Params.Direction);
                    DirectionalVars.Colour.Set(ref l.Params.Colour1);
                    DirectionalVars.Ambient.Set(ref l.Params.Colour2);
                    DirectionalVars.EnableShadows.Set(smenable ? 1u : 0u);
                    if (smenable && (sm is CSMShadowmap))
                    {
                        sm.UpdateRenderVars(CSMShadowmapVars);
                    }
                    break;
                case LightType.Spot:
                case LightType.Point:
                case LightType.Capsule:
                    Vector3 lpos, ldir, ltanx, ltany;
                    if (l.Params.UseBone && (bones != null) && (l.Params.BoneIndex >= 0) && (l.Params.BoneIndex < bones.Length))
                    {
                        var bone = bones[l.Params.BoneIndex];
                        lpos = inst.Inst.WorldMatrix.MultiplyW(bone.Transform(l.Params.Position));
                        ldir = inst.Inst.WorldMatrix.MultiplyRot(bone.Rotate(l.Params.Direction));
                        ltanx = inst.Inst.WorldMatrix.MultiplyRot(bone.Rotate(l.Params.TangentX));
                    }
                    else
                    {
                        lpos = inst.Inst.WorldMatrix.MultiplyW(l.Params.Position);
                        ldir = inst.Inst.WorldMatrix.MultiplyRot(l.Params.Direction);
                        ltanx = inst.Inst.WorldMatrix.MultiplyRot(l.Params.TangentX);
                    }
                    //ldir.Normalize();
                    ltany = Vector3.Normalize(Vector3.Cross(ldir, ltanx));
                    //ltanx = Vector3.Normalize(Vector3.Cross(ltany, ldir));
                    InstVars.Position.Set(ref lpos);
                    InstVars.Intensity.Set(l.Params.Intensity);
                    InstVars.Colour.Set(ref l.Params.Colour1);
                    InstVars.Range.Set(l.Params.Range);
                    InstVars.Direction.Set(ref ldir);
                    InstVars.Power.Set(l.Params.Power);
                    InstVars.TangentX.Set(ref ltanx);
                    InstVars.Angle1.Set(l.Params.Angle1);
                    InstVars.TangentY.Set(ref ltany);
                    InstVars.Angle2.Set(l.Params.Angle2);
                    InstVars.Extent.Set(ref l.Params.Extents);
                    InstVars.Type.Set((uint)l.Params.Type);
                    InstVars.CullingPlane.Set(ref l.Params.CullPlane);
                        
                    smenable = smenable && l.SceneView.RenderCompleted;
                    if (smenable && (sm is SpotShadowmap ssm))
                    {
                        InstVars.ShadowSampleCount.Set(ssm.SampleCount);
                        InstVars.ShadowSampleOffset.Set(ssm.SampleOffset);
                        InstVars.ShadowSampleBias.Set(ssm.Bias);
                        InstVars.ShadowNearClip.Set(l.Params.ShadowNearClip);
                    }
                    else
                    {
                        InstVars.ShadowSampleCount.Set(0u);
                        InstVars.ShadowSampleOffset.Set(0.0f);
                        InstVars.ShadowSampleBias.Set(0.0f);
                        InstVars.ShadowNearClip.Set(0.0f);
                    }
                    break;
            }

            if (smenable)
            {
                Shadowmap.ShaderResourceView = sm.DepthTextureSRV;
                Shadowmap.SamplerState = sm.DepthTextureSS;
            }
            else
            {
                Shadowmap.ShaderResourceView = null;
                Shadowmap.SamplerState = null;
            }

            return true;
        }
        public override bool UpdateSceneVars(RenderableSceneView view)
        {
            var sc = 1;
            var ds = view.DeferredScene;
            if (ds != null)
            {
                sc = view.DeferredScene.MSAASampleCount;
                var gb = ds.GBuffers;
                if (gb != null)
                {
                    GBufferDepth.ShaderResourceView = gb.DepthSRV;
                    GBufferAlbedo.ShaderResourceView = gb.SRVs[0];
                    GBufferNormal.ShaderResourceView = gb.SRVs[1];
                    GBufferParams.ShaderResourceView = gb.SRVs[2];
                    GBufferIrradiance.ShaderResourceView = gb.SRVs[3];
                }
                SSAOTexture.ShaderResourceView = ds.SSAOBlur.SRV;
                SSAOTexture.SamplerState = ds.SSAOSampler;
                AmbientVars.SSAOOffset.Set(ref ds.SSAOOffset);
                DirectionalVars.SSAOOffset.Set(ref ds.SSAOOffset);
                SceneVars.SSAOOffset.Set(ref ds.SSAOOffset);
            }
            var csm = view.Shadowmap;
            var csmenable = (csm != null);
            var envmap = view.EnvironmentMap;
            var envmapenable = (envmap != null) && (view.Type != SceneViewType.EnviroMap);
            if (envmapenable)
            {
                EnvIrraMap.ShaderResourceView = envmap.IrradianceCube.SRV;
                EnvIrraMap.SamplerState = envmap.IrradianceSampler;
                EnvSplitMap.ShaderResourceView = envmap.SplitSumCube.SRV;
                EnvSplitMap.SamplerState = envmap.SplitSumSampler;
                EnvBRDFMap.ShaderResourceView = envmap.BRDFMap.SRV;
                EnvBRDFMap.SamplerState = envmap.BRDFSampler;
                //envmap.UpdateRenderVars(EnvironmentMapVars);
            }

            AmbientVars.ViewProj.Set(ref view.LocalProjection.Params.ViewProjMatrix);
            AmbientVars.ViewProjInv.Set(ref view.LocalProjection.Params.ViewProjInvMatrix);
            AmbientVars.CameraPos.Set(ref view.LocalProjection.Params.Position);
            AmbientVars.EnableShadows.Set(csmenable ? 1u : 0u);
            AmbientVars.EnableEnvMap.Set(envmapenable ? 1u : 0u);
            AmbientVars.SampleCount.Set(sc);
            AmbientVars.SampleMult.Set(1.0f / sc);

            DirectionalVars.ViewProj.Set(ref view.LocalProjection.Params.ViewProjMatrix);
            DirectionalVars.ViewProjInv.Set(ref view.LocalProjection.Params.ViewProjInvMatrix);
            DirectionalVars.CameraPos.Set(ref view.LocalProjection.Params.Position);
            DirectionalVars.EnableShadows.Set(csmenable ? 1u : 0u);
            DirectionalVars.EnableEnvMap.Set(envmapenable ? 1u : 0u);
            DirectionalVars.SampleCount.Set(sc);
            DirectionalVars.SampleMult.Set(1.0f / sc);

            SceneVars.ViewProj.Set(ref view.LocalProjection.Params.ViewProjMatrix);
            SceneVars.ViewProjInv.Set(ref view.LocalProjection.Params.ViewProjInvMatrix);
            SceneVars.CameraPos.Set(ref view.LocalProjection.Params.Position);
            SceneVars.EnableShadows.Set(csmenable ? 1u : 0u);
            SceneVars.EnableEnvMap.Set(envmapenable ? 1u : 0u);
            SceneVars.SampleCount.Set(sc);
            SceneVars.SampleMult.Set(1.0f / sc);

            return true;
        }
    }

    public class LightShaderSceneVars : ShaderVarBuffer
    {
        /*
        GeneralLightParams:
            float4x4 ViewProj;
            float4x4 ViewProjInv;
            float4 CameraPos;
            uint EnableShadows;
            uint EnableEnvMap;
            uint EnablePad0;
            uint EnablePad1;
            float2 SSAOOffset; //half-texel offset for sampling SSAO texture
            uint SampleCount; //for MSAA
            float SampleMult; //for MSAA
         */
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar ViewProjInv = new ShaderVar(ShaderVarType.Float4x4, "ViewProjInv");
        public ShaderVar CameraPos = new ShaderVar(ShaderVarType.Float4, "CameraPos");
        public ShaderVar EnableShadows = new ShaderVar(ShaderVarType.UInt, "EnableShadows");
        public ShaderVar EnableEnvMap = new ShaderVar(ShaderVarType.UInt, "EnableEnvMap");
        public ShaderVar EnablePad0 = new ShaderVar(ShaderVarType.UInt, "EnablePad0");
        public ShaderVar EnablePad1 = new ShaderVar(ShaderVarType.UInt, "EnablePad1");
        public ShaderVar SSAOOffset = new ShaderVar(ShaderVarType.Float2, "SSAOOffset");
        public ShaderVar SampleCount = new ShaderVar(ShaderVarType.UInt, "SampleCount");
        public ShaderVar SampleMult = new ShaderVar(ShaderVarType.Float, "SampleMult");

        public LightShaderSceneVars()
        {
            Name = "LightShaderSceneVars";
            Init(true, ViewProj, ViewProjInv, CameraPos, EnableShadows, EnableEnvMap, EnablePad0, EnablePad1, SSAOOffset, SampleCount, SampleMult);
        }
    }
    public class LightShaderAmbientVars : LightShaderSceneVars
    {
        /*
        GeneralLightParams: (inherited)
        AmbientLightParams:
            float4 Colour1;
            float4 Colour2;
            float4 Colour3;
            float4 Colour4;
            float4 BasisX;//w:enable basis
            float4 BasisY;
            float4 BasisZ;
         */
        public ShaderVar Colour1 = new ShaderVar(ShaderVarType.Float4, "Colour1");
        public ShaderVar Colour2 = new ShaderVar(ShaderVarType.Float4, "Colour2");
        public ShaderVar Colour3 = new ShaderVar(ShaderVarType.Float4, "Colour3");
        public ShaderVar Colour4 = new ShaderVar(ShaderVarType.Float4, "Colour4");
        public ShaderVar BasisX = new ShaderVar(ShaderVarType.Float4, "BasisX");
        public ShaderVar BasisY = new ShaderVar(ShaderVarType.Float4, "BasisY");
        public ShaderVar BasisZ = new ShaderVar(ShaderVarType.Float4, "BasisZ");


        public LightShaderAmbientVars()
        {
            Name = "LightShaderAmbientVars";
            Init(true, ViewProj, ViewProjInv, CameraPos, EnableShadows, EnableEnvMap, EnablePad0, EnablePad1, SSAOOffset, SampleCount, SampleMult, Colour1, Colour2, Colour3, Colour4, BasisX, BasisY, BasisZ);
        }
    }
    public class LightShaderDirectionalVars : LightShaderSceneVars
    {
        /*
        GeneralLightParams: (inherited)
        DirectionalLightParams:
            float4 Direction;
            float4 Colour;
            float4 Ambient;
         */
        public ShaderVar Direction = new ShaderVar(ShaderVarType.Float4, "Direction");
        public ShaderVar Colour = new ShaderVar(ShaderVarType.Float4, "Colour");
        public ShaderVar Ambient = new ShaderVar(ShaderVarType.Float4, "Ambient");


        public LightShaderDirectionalVars()
        {
            Name = "LightShaderDirectionalVars";
            Init(true, ViewProj, ViewProjInv, CameraPos, EnableShadows, EnableEnvMap, EnablePad0, EnablePad1, SSAOOffset, SampleCount, SampleMult, Direction, Colour, Ambient);
        }
    }
    public class LightShaderCSMShadowmapVars : CSMShaderShadowmapVars
    {
    }
    public class LightShaderInstVars : ShaderVarBuffer
    {
        /*
        float3 Position;
        float Intensity;
        float3 Colour;
        float Range;
        float3 Direction;
        float Power;
        float3 TangentX;
        float Angle1;
        float3 TangentY;
        float Angle2;
        float3 Extent;
        uint Type;
        float4 CullingPlane;
        uint ShadowSampleCount;
        float ShadowSampleOffset;
        float ShadowSampleBias;
        uint ShadowPad0;
         */
        public ShaderVar Position = new ShaderVar(ShaderVarType.Float3, "Position");
        public ShaderVar Intensity = new ShaderVar(ShaderVarType.Float, "Intensity");
        public ShaderVar Colour = new ShaderVar(ShaderVarType.Float3, "Colour");
        public ShaderVar Range = new ShaderVar(ShaderVarType.Float, "Range");
        public ShaderVar Direction = new ShaderVar(ShaderVarType.Float3, "Direction");
        public ShaderVar Power = new ShaderVar(ShaderVarType.Float, "Power");
        public ShaderVar TangentX = new ShaderVar(ShaderVarType.Float3, "TangentX");
        public ShaderVar Angle1 = new ShaderVar(ShaderVarType.Float, "Angle1");
        public ShaderVar TangentY = new ShaderVar(ShaderVarType.Float3, "TangentY");
        public ShaderVar Angle2 = new ShaderVar(ShaderVarType.Float, "Angle2");
        public ShaderVar Extent = new ShaderVar(ShaderVarType.Float3, "Extent");
        public ShaderVar Type = new ShaderVar(ShaderVarType.UInt, "Type");
        public ShaderVar CullingPlane = new ShaderVar(ShaderVarType.Float4, "CullingPlane");
        public ShaderVar ShadowSampleCount = new ShaderVar(ShaderVarType.UInt, "ShadowSampleCount");
        public ShaderVar ShadowSampleOffset = new ShaderVar(ShaderVarType.Float, "ShadowSampleOffset");
        public ShaderVar ShadowSampleBias = new ShaderVar(ShaderVarType.Float, "ShadowSampleBias");
        public ShaderVar ShadowNearClip = new ShaderVar(ShaderVarType.Float, "ShadowNearClip");

        public LightShaderInstVars()
        {
            Name = "LightShaderInstVars";
            Init(true,
                Position,
                Intensity,
                Colour,
                Range,
                Direction,
                Power,
                TangentX,
                Angle1,
                TangentY,
                Angle2,
                Extent,
                Type,
                CullingPlane,
                ShadowSampleCount,
                ShadowSampleOffset,
                ShadowSampleBias,
                ShadowNearClip
                );
        }
    }

}
