#include "Default.hlsli"

VS_OUTPUT_FORWARD_EX main(VS_INPUT_PWWIINCCCTTTX input)
{
    float4 bw0 = input.BlendWeights0;
    float4 bw1 = input.BlendWeights1;
    float4 bi0 = input.BlendIndices0;
    float4 bi1 = input.BlendIndices1;
    float3 cpos = SkinWorldTransform(bw0, bw1, bi0, bi1, input.Position);
    float4 spos = SkinScreenTransform(bw0, bw1, bi0, bi1, input.Position);
    float3 norm = SkinNormalTransform(bw0, bw1, bi0, bi1, input.Normal.xyz);
    float4 tang = SkinTangentTransform(bw0, bw1, bi0, bi1, input.Tangent.xyzw);
    float2 texc = TexcoordTransform(input.Position.xyz, input.Texcoord0, 0);

    VS_OUTPUT_FORWARD_EX output;
    output.Position = spos;
    output.Normal = norm;
    output.Colour0 = VertexColourTint(input.Colour0, 0);
    output.Colour1 = input.Colour1;
    output.Colour2 = input.Colour2;
    output.Texcoord0 = texc;
    output.Texcoord1 = input.Texcoord1;
    output.Texcoord2 = input.Texcoord2;
    output.Tangent = tang;
    output.Bitangent = GetBitangent(norm, tang);
    output.CamRelPos = float4(cpos, 0);
    output.LightShadow = CSMVertexTransform(ShadowParams, cpos);
    return output;
}
