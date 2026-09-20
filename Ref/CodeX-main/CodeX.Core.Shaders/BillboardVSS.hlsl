#include "Billboard.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PCT input, uint iid : SV_InstanceID)
{
    float4 spos = ScreenTransform(input.Position, input.Colour0, iid);
    float4 prm1 = InstanceParams1(input.Position, input.Colour0, iid);
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = input.Texcoord0;
    output.InstParams1 = prm1;
    return output;
}
