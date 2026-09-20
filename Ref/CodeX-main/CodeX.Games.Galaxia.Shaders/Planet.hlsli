#include "..\CodeX.Core.Shaders\Light.hlsli"

//Texture2D<float4> AlbedoMap : register(t0);
//Texture2D<float4> NormalMap : register(t1);
Texture2D Shadowmap : register(t0);

//SamplerState AlbedoSS : register(s0);
//SamplerState NormalSS : register(s1);
SamplerComparisonState ShadowmapSampler : register(s0);



cbuffer PlanetShaderInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float4x4 WorldView;
    row_major float4x4 World;
    row_major float4x4 Proj;
    row_major float4x4 RelInv;//to rotate normals into local space
    float3 EdgeFactorsP;
    float LodBlendFactor;
    float3 EdgeFactorsN;
    float DepthScale;//scaling to convert to local space depth
}
cbuffer PlanetShaderSceneVars : register(b1)
{
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint RenderMode;
    uint RenderModeIndex;
    uint RenderTexCoord;
}
cbuffer PlanetShaderShadowmapVars : register(b2)
{
    CSMParams ShadowParams;
}


struct VS_INPUT_PPNNCCX
{
    float4 Position0 : POSITION0;
    float4 Position1 : POSITION1;
    float3 Normal0 : NORMAL0;
    float3 Normal1 : NORMAL1;
    float4 Colour0 : COLOR0;
    float4 Colour1 : COLOR1;
    float3 EdgeFlags : TANGENT0;
};

struct VS_OUTPUT_FORWARD
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Texcoord0 : TEXCOORD0;
    float4 CamRelPos : TEXCOORD1;
    float4 LightShadow : TEXCOORD2;
};
struct VS_OUTPUT_DEFERRED
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float4 Texcoord0 : TEXCOORD0;
    float4 CamRelPos : TEXCOORD1;
};
struct VS_OUTPUT_SHADOW
{
    float4 Position : SV_POSITION;
};

struct PS_OUTPUT_FORWARD
{
    float4 Colour : SV_Target0;
};
struct PS_OUTPUT_DEFERRED
{
    float4 Albedo : SV_Target0;
    float4 Normal : SV_Target1;
    float4 Params : SV_Target2;
    float4 Irradiance : SV_Target3;
};
struct PS_OUTPUT_SHADOW
{
    float4 Colour : SV_Target0;
};


float3 VoxelParentBlend3(float3 v, float3 pv, float3 ef)
{
    float3 pf = max(EdgeFactorsP * ef, 0);
    float3 nf = max(EdgeFactorsN * -ef, 0);
    float bf = saturate(pf.x + pf.y + pf.z + nf.x + nf.y + nf.z + LodBlendFactor);
    return lerp(v, pv, bf);
}
float4 VoxelParentBlend4(float4 v, float4 pv, float3 ef)
{
    float3 pf = max(EdgeFactorsP * ef, 0);
    float3 nf = max(EdgeFactorsN * -ef, 0);
    float bf = saturate(pf.x + pf.y + pf.z + nf.x + nf.y + nf.z + LodBlendFactor);
    return lerp(v, pv, bf);
}

float3 InstanceTransform(float4 pos, float translation, float isnormal)
{
    return pos.xyz;
}
float3 WorldTransform(float4 pos)
{
    pos.xyz = InstanceTransform(pos, 1, 0);
    return mul(float4(pos.xyz, 1), (float4x3) World);
}
float4 ScreenTransform(float4 pos)
{
    pos.xyz = InstanceTransform(pos, 1, 0);
    float4 cpos = mul(float4(pos.xyz, 1), WorldView);
    cpos.xyz *= DepthScale;
    float4 spos = mul(cpos, Proj);    
    return spos;
}
float3 NormalTransform(float3 inorm)
{
    inorm = InstanceTransform(float4(inorm, 0), 0, 1);
    inorm = mul(inorm, (float3x3) World);
    inorm = mul(inorm, (float3x3) RelInv);
    return inorm;
}


float4 GetAlbedo(float4 tc, float4 vc)
{
    float4 c = vc;
    return c;
}
float4 GetNormal(float4 tc, float3 vnorm, float3 camrel)
{    
    float4 norm;
    norm.xyz = normalize(vnorm);
    norm.w = 0;
    return norm;
}
float4 GetParams(float4 tc, float4 vc, float4 norm)
{
    //output: smoothness, metallicity, ambientmult
    
    return float4(0.1, 0, 1/*0*/, 1);//ambient set to 0 here so local scene envmap doesn't affect it
}
float4 GetIrradiance(float4 tc, float4 vc, float4 spec)
{
    //ambient 1, ambient 2, emissive
    
    return float4(1, 1, 0, 1);
}
float4 GetAlphas(float4 tc, float4 vc, float4 diff)
{
    //albedo, normal, params, irradiance (multipliers/masks)
    float a;
    a = (diff.a * vc.a);
    if (a <= 0)
    {
        discard;
    }
    return a;
}
