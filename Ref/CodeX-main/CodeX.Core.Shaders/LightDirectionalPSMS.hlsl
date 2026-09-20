#include "Light.hlsli"

Texture2DMS<float> DepthTex : register(t0);
Texture2DMS<float4> AlbedoTex : register(t1);
Texture2DMS<float4> NormalTex : register(t2);
Texture2DMS<float4> ParamsTex : register(t3);
Texture2DMS<float4> IrradianceTex : register(t4);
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


float4 main(LIGHTVS_OUTPUT input) : SV_TARGET //, in uint coverage : SV_Coverage
{
    float4 pos = input.Pos;
    uint2 ssloc = uint2(pos.xy); //pixel location
    float3 c = 0;
    float d = 0;
    float a = 0;
    int sc = min(GeneralParams.SampleCount, 8);
    float2 sxy = input.Screen.xy / input.Screen.w;
    //float ssao = SSAOTex.Sample(SSAOSmp, sxy * float2(0.5, -0.5) + 0.5 + GeneralParams.SSAOOffset).r;

    [unroll]
    for (int i = 0; i < sc; i++)
    {
        //if ((coverage & (1 << i))==0) continue;
        
        float depth = DepthTex.Load(ssloc, i).r;
        if (depth == 0) continue; //no existing pixel rendered here

        float4 albo = AlbedoTex.Load(ssloc, i);
        float4 norm = NormalTex.Load(ssloc, i) * 2 - 1;
        float4 parm = ParamsTex.Load(ssloc, i);
        float4 irra = IrradianceTex.Load(ssloc, i);

        float4 spos = float4(sxy, depth, 1);
        float4 cpos = mul(spos, GeneralParams.ViewProjInv);
        float3 camrel = cpos.xyz * (1 / cpos.w);
        
        float3 colour = DirectionalLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, Light, GeneralParams.EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
        
        c += colour;
        d += depth;
        a += 1;
    }
    
    if (d <= 0) discard;
    
    return float4(c * GeneralParams.SampleMult, 1);
}
