#include "Planet.hlsli"

PS_OUTPUT_SHADOW main(VS_OUTPUT_SHADOW input)
{
    PS_OUTPUT_SHADOW output;
    output.Colour = float4(1.0f, 1.0f, 1.0f, 1.0f);
    return output;
}
