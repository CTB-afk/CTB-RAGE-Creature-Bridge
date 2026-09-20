#include "Default.hlsli"

VS_OUTPUT_FORWARD_EX main(VS_INPUT_PNCCCTTTX input, uint iid : SV_InstanceID)
{
    float3 cpos = WorldTransform(input.Position, input.Colour0, input.Colour1, iid);
    float4 spos = ScreenTransform(input.Position, input.Colour0, input.Colour1, iid);
    float3 norm = NormalTransform(input.Normal.xyz, input.Colour0, input.Colour1, iid);
    float4 tang = TangentTransform(input.Tangent.xyzw, input.Colour0, input.Colour1, iid);
    float2 texc = TexcoordTransform(input.Position.xyz, input.Texcoord0, iid);

    VS_OUTPUT_FORWARD_EX output;
    output.Position = spos;
    output.Normal = norm;
    output.Colour0 = VertexColourTint(input.Colour0, iid);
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
