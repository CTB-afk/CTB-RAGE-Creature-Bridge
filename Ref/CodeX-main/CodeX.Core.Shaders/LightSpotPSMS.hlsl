#include "Light.hlsli"

Texture2DMS<float> DepthTex : register(t0);
Texture2DMS<float4> AlbedoTex : register(t1);
Texture2DMS<float4> NormalTex : register(t2);
Texture2DMS<float4> ParamsTex : register(t3);
Texture2DMS<float4> IrradianceTex : register(t4);
Texture2D Shadowmap : register(t5);
SamplerComparisonState ShadowmapSampler : register(s5);

cbuffer LightShaderSceneVars : register(b0)
{
    GeneralLightParams GeneralParams;
}
cbuffer LightShaderInstVars : register(b1)
{
    EntityLightParams Light;
}

float4 main(LIGHTVS_OUTPUT input) : SV_TARGET
{
    float4 pos = input.Pos;
    uint2 ssloc = uint2(pos.xy); //pixel location
    float3 c = 0;
    float d = 0;
    float a = 0;
    int sc = min(GeneralParams.SampleCount, 8);
    float2 sxy = input.Screen.xy / input.Screen.w;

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
        
        float3 colour = SpotLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, Light, Shadowmap, ShadowmapSampler);
        
        c += colour;
        d += depth;
        a += 1;
    }
    
    if (d <= 0) discard;

    return float4(c * GeneralParams.SampleMult, 1);
}