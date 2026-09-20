#include "Galaxia.hlsli"

cbuffer FlareVars : register(b0)
{
    float4 OutputScaleAndOffset;
    float4 OutputFadeRad;
    float4 FlareColour;
    float4 SceneBufScaleAndOffset; //viewport scale and offset values for sampling scene buffers
};

Texture2D<float> SceneDepth : register(t0);
SamplerState SceneDepthSS : register(s0);


struct VS_INPUT
{
    float4 Position : ATTRIBUTE0;
};
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float4 RawPos : TEXCOORD0;
    float4 TexCoord : TEXCOORD1;
    float4 CullVal : TEXCOORD2;
};

