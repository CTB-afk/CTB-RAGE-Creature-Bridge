#include "Refract.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PCT input, uint iid : SV_InstanceID)
{
    float4 spos = ScreenTransform(input.Position.xyz, iid);
    float2 texc = input.Texcoord0;
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = texc;
    return output;
}
