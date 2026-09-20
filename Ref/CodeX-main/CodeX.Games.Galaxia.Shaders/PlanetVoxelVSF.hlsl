#include "Planet.hlsli"

VS_OUTPUT_FORWARD main(VS_INPUT_PPNNCCX input)
{
    float4 vpos = VoxelParentBlend4(input.Position0, input.Position1, input.EdgeFlags);
    float3 vnrm = VoxelParentBlend3(input.Normal0, input.Normal1, input.EdgeFlags);
    float4 vcol = VoxelParentBlend4(input.Colour0, input.Colour1, input.EdgeFlags);

    float3 cpos = WorldTransform(vpos);
    float4 spos = ScreenTransform(vpos);
    float3 norm = NormalTransform(vnrm);
    float4 tang = float4(1, 0, 0, 1); //TangentTransform(vtan);

    VS_OUTPUT_FORWARD output;
    output.Position = spos;
    output.Normal = norm;
    output.Colour0 = vcol;
    output.Texcoord0 = vpos;
    output.CamRelPos = float4(cpos, 0);
    output.LightShadow = CSMVertexTransform(ShadowParams, cpos);
    return output;
}
