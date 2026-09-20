

cbuffer UIVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    float4 ControlPosition;
    float4 ControlSize;
    float4 BackColour;
    float4 GradColourX;
    float4 GradColourY;
    float4 TextureUVOffsetScale;
    float2 TextureThreshMinMax;
    uint TextureMode; //0=none, 1=RGBA direct, 2=RGBA tint, 3=distance field using fore colour
    float FinalAlpha;
}

cbuffer UITextVars : register(b1)
{
    float4 TextColour;
    float2 TextOffset;
    float2 TextThreshMinMax;//min:normally 0.5-0.1  max:normally 0.5+0.1
}


Texture2D<float4> TextureMap : register(t0);
SamplerState TextureSS : register(s0);



struct VS_INPUT
{
    float4 Position : POSITION;
    float4 Colour : COLOR0;
    float2 Texcoord : TEXCOORD0;
};

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float4 Colour : COLOR0;
    float2 Texcoord : TEXCOORD0;
};

struct UIChar
{
    float2 PosXY : TEXCOORD0;
    float2 PosUV : TEXCOORD1;
    float2 SizeXY : TEXCOORD2;
    float2 SizeUV : TEXCOORD3;
};

struct TEXTGS_OUTPUT
{
    float4 Position : SV_POSITION;
    float2 Texcoord0 : TEXCOORD0;
    float2 Texcoord1 : TEXCOORD1;
};


