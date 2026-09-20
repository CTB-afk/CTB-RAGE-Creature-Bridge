#include "Light.hlsli"

Texture2D DepthTex : register(t0);
Texture2D AlbedoTex : register(t1);
Texture2D NormalTex : register(t2);
Texture2D ParamsTex : register(t3);
Texture2D IrradianceTex : register(t4);
Texture2D SSAOTex : register(t5);
SamplerState SSAOSmp : register(s5);
TextureCube EnvIrraMap : register(t6);
SamplerState EnvIrraSmp : register(s6);
TextureCube EnvSplitMap : register(t7);
SamplerState EnvSplitSmp : register(s7);
Texture2D EnvBRDFMap : register(t8);
SamplerState EnvBRDFSmp : register(s8);

cbuffer AmbientLightVars : register(b0)
{
    GeneralLightParams GeneralParams;
    AmbientLightParams Light;
}


float4 main(LIGHTVS_OUTPUT input) : SV_TARGET
{
    uint3 ssloc = uint3(input.Pos.xy, 0); //pixel location
    float depth = DepthTex.Load(ssloc).r;
    if (depth == 0) discard; //no existing pixel rendered here
    
    float2 sxy = input.Screen.xy / input.Screen.w;
    
    float4 albo = AlbedoTex.Load(ssloc);
    float4 norm = NormalTex.Load(ssloc) * 2 - 1;
    float4 parm = ParamsTex.Load(ssloc);
    float4 irra = IrradianceTex.Load(ssloc);
    float ssao = SSAOTex.Sample(SSAOSmp, sxy * float2(0.5, -0.5) + 0.5 + GeneralParams.SSAOOffset).r;
    float ao = (1.0 - ssao) * parm.b;
    
    float4 spos = float4(sxy, depth, 1);
    float4 cpos = mul(spos, GeneralParams.ViewProjInv);
    float3 camrel = cpos.xyz * (1 / cpos.w);
    
    float3 colour = AmbientLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, Light, ao, GeneralParams.EnableEnvMap, EnvIrraMap, EnvIrraSmp, EnvSplitMap, EnvSplitSmp, EnvBRDFMap, EnvBRDFSmp);

    return float4(colour, 1);
}
