#include "AtmosphereMath.hlsli"

cbuffer AtmosphereVars : register(b0)
{
    row_major float4x4 World;
    row_major float4x4 WorldInv;
    row_major float4x4 WorldView;
    row_major float4x4 WorldViewProj;
    row_major float4x4 ViewProjInv;
    AtmosphereParams AtmoParams;
}

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 Direction : TEXCOORD0;
    float4 RawPosition : TEXCOORD1;
};


