#include "Galaxia.hlsli"

cbuffer StarVars : register(b0)
{
    row_major float4x4 ViewProj;
    float4 StarOrientation;
    float4 StarOrientationInv;
    float4 OutputScaleAndOffset;
    float4 PointData;
    float4 FovFades;
    float4 StarColour;
    float4 StarSizeAge;
    float4 StarPosition;
    float4 StarStellarRadii;
    float4 StarAccretionSize; //x: outer rad (m), y: inner rad (schwarzschild units)
    float4 AccretionVars1; //x: spiral, y: spiralrange, z: rmult, w: alphamult
    float4 AccretionVars2; //xy: s3 UV mult, zw: s4 UV mult
    float4 AccretionVars3; //x: s1add, y: s1mult, z: s3mult, w: s4mult
    float4 AccretionVars4; //x: brightness, y: inner rad blend factor, z: outer rad blend factor
    float4 AnimationTime;
    float4 RevealScaleOffset;
    uint UseRevealTexture;
    uint StarUnused1;
    uint StarUnused2;
    uint StarUnused3;
};

Texture2D<float> RevealTexture : register(t0);
SamplerState RevealSampler : register(s0);

TextureCube BGTexture : register(t1); //background texture for lens PS
SamplerState BGSampler : register(s1);

Texture2D<float> NoiseTex1 : register(t2); //for accretion disk
Texture2D<float4> NoiseTex2 : register(t3);
SamplerState NoiseSmp1 : register(s2);
SamplerState NoiseSmp2 : register(s3);



struct VS_INPUT_PNT
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float2 Texcoord0 : TEXCOORD0;
};

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float2 Texcoord0 : TEXCOORD0;
    float3 Direction : TEXCOORD1;
    float3 RayEnd : TEXCOORD2;
    float3 RelPos : TEXCOORD3;
    float2 Fade : TEXCOORD4;
};



