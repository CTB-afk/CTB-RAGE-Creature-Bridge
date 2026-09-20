#include "Atmosphere.hlsli"

VS_OUTPUT main(float4 pos : POSITION)
{
    VS_OUTPUT output;
    float3 fpos = pos.xyz * AtmoParams.RadBrightnessOpacity.y;
    float3 cpos = mul(float4(fpos, 1), World).xyz;
    float4 ppos = mul(float4(fpos, 1), WorldViewProj);
    output.Position = ppos;
    output.Direction = mul(cpos, (float3x3)WorldInv);
    output.RawPosition = ppos;
    output.Position.z = 0;
	return output;
}