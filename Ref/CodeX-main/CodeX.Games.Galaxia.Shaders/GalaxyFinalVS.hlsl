#include "Galaxy.hlsli"

VS_OUTPUT_FINAL main(VS_INPUT_PNT input)
{
    float4 pos = input.Position;
    VS_OUTPUT_FINAL output;
    output.Position = pos;
    output.Position.z = 0;
    output.TexCoord.xy = input.Texcoord0 * OutputScaleAndOffset.xy + OutputScaleAndOffset.zw;
    output.TexCoord.z = 0;
    output.TexCoord.w = OutputFade.x;
    return output;
}

