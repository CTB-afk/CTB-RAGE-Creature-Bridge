#include "Billboard.hlsli"

VS_OUTPUT_FORWARD main(VS_INPUT_PCT input, uint iid : SV_InstanceID)
{
    float3 cpos = WorldTransform(input.Position, input.Colour0, iid);
    float4 spos = ScreenTransform(input.Position, input.Colour0, iid);
    float4 prm1 = InstanceParams1(input.Position, input.Colour0, iid);
    float4 prm2 = InstanceParams2(input.Position, input.Colour0, iid);

    VS_OUTPUT_FORWARD output;
    output.Position = spos;
    output.Colour0 = input.Colour0;
    output.Texcoord0 = input.Texcoord0;
    output.CamRelPos = float4(cpos, 0);
    output.LightShadow = CSMVertexTransform(ShadowParams, cpos);
    output.InstParams1 = prm1;
    output.InstParams2 = prm2;
    return output;
}
