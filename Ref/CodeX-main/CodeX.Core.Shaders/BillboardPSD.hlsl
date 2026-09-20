#include "Billboard.hlsli"

PS_OUTPUT_DEFERRED main(VS_OUTPUT_DEFERRED input)
{
    float4 albo = GetAlbedo(input.Texcoord0, input.Colour0, input.InstParams1, input.InstParams2, 0);
    float4 norm = GetNormal(input.Texcoord0, input.Colour0, input.InstParams1, input.InstParams2, input.CamRelPos.xyz);
    float4 parm = GetParams(input.Texcoord0, input.Colour0, norm);
    float4 irra = GetIrradiance(input.Texcoord0, input.Colour0, parm);
    
    PS_OUTPUT_DEFERRED output;
    output.Albedo = float4(albo.rgb, albo.a);
    output.Normal = float4(saturate(norm.xyz * 0.5 + 0.5), albo.a);
    output.Params = float4(parm.rgb, albo.a);
    output.Irradiance = float4(irra.rgb, albo.a);
    return output;
}