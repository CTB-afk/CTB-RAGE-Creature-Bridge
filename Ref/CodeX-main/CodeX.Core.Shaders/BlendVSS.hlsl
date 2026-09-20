#include "Blend.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PT input)
{
    float4 spos = ScreenTransform(input.Position.xyz);
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = input.Texcoord0;
    return output;
}
