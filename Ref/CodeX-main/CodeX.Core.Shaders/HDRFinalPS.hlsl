
struct VS_Output
{
    float4 Pos : SV_POSITION;
    float2 Tex : TEXCOORD0;
};


Texture2D<float4> tex : register(t0);
StructuredBuffer<float> lum : register(t1);
Texture2D<float4> bloom : register(t2);

SamplerState PointSampler : register(s0);
SamplerState LinearSampler : register(s1);


static const float MIDDLE_GRAY = 0.72f;
static const float LUM_WHITE = 1.5f;

cbuffer cbPS : register(b0)
{
    float InvPixelCount;
    float LuminanceMin;//0.01
    float LuminanceMax;//1000
    float BloomAmount;//0.2
    float FlareAmount;//0.25
    float FlareThreshold;//5
    uint FlareCount;//6
    uint FlarePadding0;
    float4 FlareColours[8];
    float4 FlareParams[8];//x: texcoord scaling
};


float4 main(VS_Output input) : SV_TARGET
{
    float4 vColor = tex.Sample(PointSampler, input.Tex);
    float fLum = min(max(lum[0] * InvPixelCount, LuminanceMin), LuminanceMax); //limit amplification...
    float3 vBloom = bloom.Sample(LinearSampler, input.Tex).rgb;

    vColor.rgb += BloomAmount * vBloom;
    
    float2 tcen = input.Tex * 2 - 1;
    uint fcount = max(0, min(8, FlareCount));
    for (uint i = 0; i < fcount; i++)
    {
        float4 fcol = FlareColours[i];
        float2 fcen = tcen * FlareParams[i].x;
        float fval = saturate(1 - length(fcen));
        float flareamt = (fval * fval) * FlareAmount * fcol.a;
        float3 fsmp = bloom.Sample(LinearSampler, fcen * 0.5 + 0.5).rgb;
        float3 fbp = max(0, fsmp - FlareThreshold);
        float3 fc = fbp * fcol.rgb * flareamt;
        vColor.rgb += fc;
    }    

    // Tone mapping
    vColor.rgb *= MIDDLE_GRAY / fLum;
    vColor.rgb *= (1.0f + vColor.rgb / LUM_WHITE);
    vColor.rgb /= (1.0f + vColor.rgb);
    vColor.a = 1.0f;
    
    return saturate(vColor);
}