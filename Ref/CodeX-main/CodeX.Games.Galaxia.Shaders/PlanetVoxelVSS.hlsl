#include "Planet.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PPNNCCX input)
{
    float4 vpos = VoxelParentBlend4(input.Position0, input.Position1, input.EdgeFlags);
    float4 spos = ScreenTransform(vpos);
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    return output;
}
