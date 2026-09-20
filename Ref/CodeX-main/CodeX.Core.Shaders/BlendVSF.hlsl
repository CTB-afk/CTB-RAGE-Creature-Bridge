#include "Blend.hlsli"

VS_OUTPUT_FORWARD main(VS_INPUT_PNCCTTTTTTXX input)
{
    float3 cpos = WorldTransform(input.Position.xyz);
    float4 spos = ScreenTransform(input.Position.xyz);
    float3 norm = NormalTransform(input.Normal.xyz);
    float4 tan0 = Tangent0Transform(input.Tangent0.xyzw);
    float4 tan1 = Tangent1Transform(input.Tangent1.xyzw);
    
    VS_OUTPUT_FORWARD output;
    output.Position = spos;
    output.Normal = norm;
    output.Colour0 = input.Colour0;
    output.Colour1 = input.Colour1;
    output.Colour2 = ColourTint4(input.Colour0);
    output.Texcoord0 = input.Texcoord0;
    output.Texcoord1 = input.Texcoord1;
    output.Texcoord2 = input.Texcoord2;
    output.Tangent0 = tan0;
    output.Tangent1 = tan1;
    output.Bitangent0 = GetBitangent(norm, tan0, input.Texcoord3, input.Texcoord5.x);
    output.Bitangent1 = GetBitangent(norm, tan1, input.Texcoord4, input.Texcoord5.y);
    output.CamRelPos = float4(cpos, 0);
    output.LightShadow = CSMVertexTransform(ShadowParams, cpos);
    return output;
}
