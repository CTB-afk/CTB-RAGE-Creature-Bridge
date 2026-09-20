#include "Galaxy.hlsli"

float4 main(VS_OUTPUT_FINAL input) : SV_TARGET
{
    float4 accum = FinalAccum.SampleLevel(FinalAccumSS, input.TexCoord.xy, 0);
    float reveal = FinalReveal.SampleLevel(FinalRevealSS, input.TexCoord.xy, 0);
    float4 output = FinalColour(accum, reveal, input.TexCoord.w);
    return output;
}

