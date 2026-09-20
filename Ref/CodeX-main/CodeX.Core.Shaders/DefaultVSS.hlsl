#include "Default.hlsli"

VS_OUTPUT_SHADOW main(VS_INPUT_PCCT input, uint iid : SV_InstanceID)
{
    float4 spos = ScreenTransform(input.Position, input.Colour0, input.Colour1, iid);
    float2 texc = TexcoordTransform(input.Position.xyz, input.Texcoord0, iid);
    VS_OUTPUT_SHADOW output;
    output.Position = spos;
    output.Texcoord = texc;
    return output;
}
