#include "Star.hlsli"

VS_OUTPUT main(VS_INPUT_PNT input)
{
    VS_OUTPUT output;
    float3 fpos = input.Position.xyz * min(StarStellarRadii.y * 8000, 1e16); // to make the edge not visible!
    float3 cpos = fpos + StarPosition.xyz;
    output.Position = mul(float4(cpos, 1.0), ViewProj);
    output.Position.xy += (OutputScaleAndOffset.zw * output.Position.w);
    output.Position.xy *= OutputScaleAndOffset.xy;
    output.Position.z = 0; //1.0 - (1.0 / output.Position.z);
    output.Texcoord0 = input.Texcoord0;
    output.Direction = cpos;
    output.RayEnd = fpos;
    output.RelPos = cpos;
    output.Fade = float2(1.0, 1.0);
    return output;
}