#include "Light.hlsli"
#include "AtmosphereMath.hlsli"

cbuffer RefractInstVars : register(b0)
{
    row_major float4x4 World;
    row_major float4x4 WorldView;
    row_major float4x4 WorldViewProj;
    uint RescaleNormals;
    uint DoubleSided;
    uint UseDiffuseMap;
    uint UseNormalMap;
    uint UseSkeleton;
    uint UseBone;
    uint RefractMode;//0=none, 1=SSR
    float RefractiveIndex;
}
cbuffer RefractBoneVars : register(b1)
{
    row_major float3x4 BoneMatrices[256];
}
cbuffer RefractSceneVars : register(b2)
{
    row_major float4x4 View;
    row_major float4x4 ViewProj;
    row_major float4x4 ViewProjInv;
    row_major float4x4 ProjInv;
    row_major float4x4 Proj;
    row_major float4x4 AtmoRel;
    AtmosphereParams AtmoParams;
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint EnableEnvMap;
    uint SampleCount;
    uint SceneUnused1;
    uint SceneWidth;
    uint SceneHeight;
    float SceneWidthInv;
    float SceneHeightInv;
}
cbuffer RefractShadowmapVars : register(b3)
{
    CSMParams ShadowParams;
}


struct VS_INPUT
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TANGENT;
};
struct VS_INPUT_PCT
{
    float4 Position : POSITION;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
};

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
    float3 CamRelPosition : TEXCOORD2;
    float3 ViewPosition : TEXCOORD3;
};
struct VS_OUTPUT_SHADOW
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
};


float3 InstanceTransform(float3 pos, uint iid, float translation)
{
    if (UseSkeleton == 1)
    {
        float3x4 bm = BoneMatrices[UseBone % 255];
        pos = mul(bm, float4(pos, translation));
    }
    return pos;
}

float3 ViewTransform(float3 pos, uint iid)
{
    pos = InstanceTransform(pos, iid, 1);
    return mul(float4(pos, 1), (float4x3) WorldView);
}
float3 WorldTransform(float3 pos, uint iid)
{
    pos = InstanceTransform(pos, iid, 1);
    return mul(float4(pos, 1), (float4x3) World);
}
float4 ScreenTransform(float3 pos, uint iid)
{
    pos = InstanceTransform(pos, iid, 1);
    return mul(float4(pos, 1), WorldViewProj);
}
float3 NormalTransform(float3 inorm, uint iid)
{
    inorm = (RescaleNormals == 1) ? inorm * 2 - 1 : inorm;
    inorm = InstanceTransform(inorm, iid, 0);
    return mul(inorm, (float3x3) World);
}



