#include "Text3D.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PNCTT input)
{
    float4 spos = ScreenTransform(input.Position);
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = input.Texcoord;
    output.TextThresh = input.TextThresh;
    return output;
}
