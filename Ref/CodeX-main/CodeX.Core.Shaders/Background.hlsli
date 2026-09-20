
cbuffer BackgroundVars : register(b0)
{
    row_major float4x4 ViewProj;
};

struct VS_INPUT
{
    float4 Position : POSITION;
};
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 Texcoord : TEXCOORD0;
};

