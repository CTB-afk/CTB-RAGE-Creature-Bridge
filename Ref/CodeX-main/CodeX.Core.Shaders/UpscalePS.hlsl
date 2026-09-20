
struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD0;
};

Texture2D SourceTex : register(t0);
SamplerState SourceSS : register(s0);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    return SourceTex.SampleLevel(SourceSS, input.Texcoord, 0);
}
