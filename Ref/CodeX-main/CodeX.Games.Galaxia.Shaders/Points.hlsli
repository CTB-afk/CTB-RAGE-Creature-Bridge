
cbuffer InstVars : register(b0)
{
    row_major float4x4 World;
    row_major float4x4 WorldView;
    row_major float4x4 WorldViewProj;
    uint ShadingMode; //0=point, 1=texture
    uint PushToBack; //output at Z=0 if enabled
    uint UseReveal;
    uint Unused1;
    float4 RevealScaleOffset;
};
cbuffer SceneVars : register(b1)
{
    row_major float4x4 ViewProj;
    row_major float4x4 ViewInv;
};


struct VS_INPUT
{
    float4 Position : POSITION;
    float2 Texcoord : TEXCOORD0;
};
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
    float2 Params : TEXCOORD1;
    float3 RelPos : TEXCOORD2;
    float4 RawPos : TEXCOORD3;
    float4 Colour : COLOR0;
};

struct PointsInstance //aka EntityBatchInstance3
{
    float4 Position;
    float4 Extents; //xy=size, zw=offset
    float4 Colour; //rgb, a=point shine or alpha
    float4 Fades; //xy=near fade begin/end, zw=far fade begin/end
};
