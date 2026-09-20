#include "Light.hlsli"
#include "Math.hlsli"

cbuffer CloudInstVars : register(b0)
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
    uint InstUnused1;
    uint InstUnused2;
}
cbuffer CloudBoneVars : register(b1)
{
    row_major float3x4 BoneMatrices[256];
}
cbuffer CloudSceneVars : register(b2)
{
    row_major float4x4 ViewProjInv;
    row_major float4x4 ProjInv;
    GlobalLightParams GlobalLights;
    uint EnableShadows;
    uint EnableEnvMap;
    uint SampleCount;
    uint SceneUnused1;
}
cbuffer CloudShadowmapVars : register(b3)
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

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 CamRelPosition : TEXCOORD2;
    float4 RawPosition : TEXCOORD3;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float4 Tangent : TEXCOORD1;
};

struct PS_OUTPUT
{
    float4 Emission : SV_Target0;
    float4 Absorbtion : SV_Target1;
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




