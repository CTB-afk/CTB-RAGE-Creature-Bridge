#include "Text3D.hlsli"

VS_OUTPUT_FORWARD main(VS_INPUT_PNCTT input)
{
    float3 cpos = WorldTransform(input.Position);
    float4 spos = ScreenTransform(input.Position);
    float3 norm = NormalTransform(input.Normal.xyz);

    VS_OUTPUT_FORWARD output;
    output.Position = spos;
    output.Normal = norm;
    output.Colour = input.Colour;
    output.Texcoord = input.Texcoord;
    output.TextThresh = input.TextThresh;
    output.CamRelPos = float4(cpos, 0);
    output.LightShadow = CSMVertexTransform(ShadowParams, cpos);
    return output;
}
