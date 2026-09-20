#include "Light.hlsli"

Texture2D<float4> DistanceMap : register(t0);
SamplerState DistanceSS : register(s0);

Texture2D Shadowmap : register(t1);
SamplerComparisonState ShadowmapSampler : register(s1);


cbuffer Text3DInstVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    row_major float4x4 WorldView;
    row_major float4x4 World;
}
cbuffer Text3DMeshVars : register(b1)
{
    float4 TextColourTint;
    float4 TextSurfaceParams; //smoothness, metallicity, AO
    float4 TextSurfaceIrradiance; //ambient 1, ambient 2, emissive
}
cbuffer Text3DSceneVars : register(b2)
{
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint SceneUnused1;
    uint SceneUnused2;
    uint SceneUnused3;
}
cbuffer Text3DShadowmapVars : register(b3)
{
    CSMParams ShadowParams;
}

struct VS_INPUT_PNCTT
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour : COLOR0;
    float2 Texcoord : TEXCOORD0;
    float2 TextThresh : TEXCOORD1;//min,max
};
struct VS_OUTPUT_FORWARD
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour : COLOR0;
    float2 Texcoord : TEXCOORD0;
    float2 TextThresh : TEXCOORD1;
    float4 CamRelPos : TEXCOORD2;
    float4 LightShadow : TEXCOORD3;
};
struct VS_OUTPUT_DEFERRED
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour : COLOR0;
    float2 Texcoord : TEXCOORD0;
    float2 TextThresh : TEXCOORD1;
    float4 CamRelPos : TEXCOORD2;
};
struct VS_OUTPUT_SHADOW
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
    float2 TextThresh : TEXCOORD1;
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



float3 WorldTransform(float4 pos)
{
    return mul(float4(pos.xyz, 1), (float4x3) World);
}
float4 ScreenTransform(float4 pos)
{
    return mul(float4(pos.xyz, 1), WorldViewProj);
}
float3 NormalTransform(float3 inorm)
{
    return mul(inorm, (float3x3) World);
}

float4 GetAlbedo(float2 tc, float4 vc, float2 thresh)
{
    float ddf = length(ddx(tc) + ddy(tc)) * 100.0f;//try to reduce aliasing depending on size/angle
    float tmin = max(0, thresh.x - ddf);
    float tmax = min(1, thresh.y + ddf);
    float4 c = vc * TextColourTint;
    float4 t = DistanceMap.SampleLevel(DistanceSS, tc, 0);
    c.a = saturate(c.a * smoothstep(tmin, tmax, t.a));
    return c;
}
float4 GetNormal(float2 tc, float3 vnorm)
{    
    float4 norm;
    norm.xyz = normalize(vnorm);
    norm.w = 0;
    return norm;
}
float4 GetParams()
{
    return TextSurfaceParams;
}
float4 GetIrradiance(float4 albo)
{
    float4 irra = TextSurfaceIrradiance;
    irra.b *= max(albo.r, max(albo.g, albo.b)) * albo.a;
    return irra;
}
