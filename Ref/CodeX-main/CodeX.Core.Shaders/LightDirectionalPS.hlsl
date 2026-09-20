#include "Light.hlsli"

Texture2D DepthTex : register(t0);
Texture2D AlbedoTex : register(t1);
Texture2D NormalTex : register(t2);
Texture2D ParamsTex : register(t3);
Texture2D IrradianceTex : register(t4);
Texture2D SSAOTex : register(t5);
SamplerState SSAOSmp : register(s5);
Texture2D Shadowmap : register(t6);
SamplerComparisonState ShadowmapSampler : register(s6);

cbuffer DirectionalLightVars : register(b0)
{
    GeneralLightParams GeneralParams;
    DirectionalLightParams Light;
}

cbuffer ShadowmapVars : register(b1)
{
    CSMParams ShadowParams;
}


float4 main(LIGHTVS_OUTPUT input) : SV_TARGET
{
    float4 pos = input.Pos;
    uint3 ssloc = uint3(pos.xy, 0); //pixel location
    float depth = DepthTex.Load(ssloc).r;
    if (depth == 0) discard; //no existing pixel rendered here
    
    float4 albo = AlbedoTex.Load(ssloc);
    float4 norm = NormalTex.Load(ssloc) * 2 - 1;
    float4 parm = ParamsTex.Load(ssloc);
    float4 irra = IrradianceTex.Load(ssloc);
    
    float2 sxy = input.Screen.xy / input.Screen.w;
    float4 spos = float4(sxy, depth, 1);
    float4 cpos = mul(spos, GeneralParams.ViewProjInv);
    float3 camrel = cpos.xyz * (1 / cpos.w);
    //float ssao = SSAOTex.Sample(SSAOSmp, sxy * float2(0.5, -0.5) + 0.5 + GeneralParams.SSAOOffset).r;
    //float ao = (1.0 - ssao) * parm.b;

    
    float3 c = DirectionalLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, Light, GeneralParams.EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    
    return float4(c, 1);
}
