#include "Text3D.hlsli"

PS_OUTPUT_SHADOW main(VS_OUTPUT_SHADOW input)
{
    float4 albo = GetAlbedo(input.Texcoord, float4(1, 1, 1, 1), input.TextThresh);
    if (albo.a < 0.25) discard;
    
    PS_OUTPUT_SHADOW output;
    output.Colour = float4(1.0f, 1.0f, 1.0f, 1.0f);
    return output;
}
