#include "Galaxia.hlsli"


cbuffer ImpostorVars : register(b0)
{
    row_major float4x4 ViewProj;
    float4 OutputScaleAndOffset;
    uint UseRevealTexture;
    uint Unused1;
    uint Unused2;
    uint Unused3;
}

Texture2DArray ImpostorTexture : register(t0);
SamplerState ImpostorSampler : register(s0);

Texture2D<float> RevealTexture : register(t1);
SamplerState RevealSampler : register(s1);




struct VS_INPUT
{
    float4 Position : POSITION;
    float4 Texcoord : TEXCOORD0;
    float4 Data : TEXCOORD1;
    float4 ViewInv : TEXCOORD2;
};
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float4 Texcoord : TEXCOORD0;
    float4 Data : TEXCOORD1;
    float4 ViewInv : TEXCOORD2;
};
struct GS_OUTPUT
{
    float4 Position : SV_POSITION;
    float4 Texcoord : TEXCOORD0;
    float4 RawPosDist : TEXCOORD1;
};




