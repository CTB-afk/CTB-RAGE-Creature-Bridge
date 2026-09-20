#include "Galaxia.hlsli"


cbuffer OrbitVars : register(b0)
{
    row_major float4x4 ViewProj;
    float4 CameraPosition;
    float4 ReferencePosition;
    float4 Orientation;
    float LineCount;
    float CurrentT;
    float Eccentricity;
    float SemiMajor;
    float4 OrbitColour;
};


struct VS_INPUT
{
    uint vertexIdx : SV_VertexID;
};
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float4 Data : TEXCOORD0;
};
