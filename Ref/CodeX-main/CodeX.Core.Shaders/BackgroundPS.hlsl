#include "Background.hlsli"

TextureCube BackgroundMap : register(t0);
SamplerState BackgroundSmp : register(s0);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    float3 d = normalize(input.Texcoord);
    float4 c = BackgroundMap.SampleLevel(BackgroundSmp, d, 0);
	return c;
}
