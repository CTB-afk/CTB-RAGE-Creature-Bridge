

cbuffer SSAOConsts : register(b0)
{
    float4 Noise[16];
    float4 Samples[64];
}
cbuffer SSAOVars : register(b1)
{
    row_major float4x4 View;
    row_major float4x4 ViewProj;
    row_major float4x4 ViewProjInv;
    float SampleRadius;
    int SampleCount;
    float SampleMult;
    int Downscale;
    float3 TexelSize;
    float Strength;
}


struct VS_OUTPUT
{
    float4 Pos : SV_POSITION;
    float4 Screen : TEXCOORD0;
};




