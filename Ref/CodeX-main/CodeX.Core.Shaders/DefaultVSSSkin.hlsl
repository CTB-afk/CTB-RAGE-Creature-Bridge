#include "Default.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PWWIIT input)
{
    float4 bw0 = input.BlendWeights0;
    float4 bw1 = input.BlendWeights1;
    float4 bi0 = input.BlendIndices0;
    float4 bi1 = input.BlendIndices1;
    float4 spos = SkinScreenTransform(bw0, bw1, bi0, bi1, input.Position);
    float2 texc = TexcoordTransform(input.Position.xyz, input.Texcoord0, 0);

    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = texc;
    return output;
}
