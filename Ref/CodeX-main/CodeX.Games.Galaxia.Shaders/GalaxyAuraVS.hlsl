#include "Galaxy.hlsli"

VS_OUTPUT_MAIN main(VS_INPUT_PNT input)
{
    float3 fpos = input.Position.xyz * Dimensions.xyx;
    float3 cpos = mulvq(fpos, Orientation) + Position.xyz;
    VS_OUTPUT_MAIN output;
    output.Position = mul(float4(fpos, 1.0), WorldViewProj);
    output.Position.z = 0; // 1.0 - (1.0 / output.Position.z);
    output.Normal = input.Normal;
    output.Colour0 = float4(1, 1, 1, 1);
    output.Texcoord0 = input.Texcoord0;
    output.Direction = mulvq(cpos, OrientationInv);
    output.RayEnd = fpos;
    output.RelPos = cpos;
    output.Data = float4(0, 0, 0, 0);
    return output;
}

