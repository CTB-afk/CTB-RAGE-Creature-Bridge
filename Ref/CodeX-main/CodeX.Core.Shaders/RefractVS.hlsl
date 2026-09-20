#include "Refract.hlsli"

VS_OUTPUT main(VS_INPUT input)
{
    float4 pos = input.Position;
    VS_OUTPUT output;
    float3 fpos = pos.xyz;
    float3 vpos = ViewTransform(fpos, 0);
    float3 cpos = WorldTransform(fpos, 0); // mul(float4(fpos, 1), World).xyz;
    float4 ppos = ScreenTransform(fpos, 0); // mul(float4(fpos, 1), WorldViewProj);
    output.Position = ppos;
    output.CamRelPosition = cpos;
    output.ViewPosition = vpos;
    output.Normal = NormalTransform(input.Normal, 0);
    output.Colour0 = input.Colour0;
    output.Texcoord0 = input.Texcoord0;
    output.Tangent = float4(NormalTransform(input.Tangent.xyz, 0), input.Tangent.w);
    return output;
}
