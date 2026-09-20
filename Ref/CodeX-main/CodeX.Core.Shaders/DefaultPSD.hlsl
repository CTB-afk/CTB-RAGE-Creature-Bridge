#include "Default.hlsli"

PS_OUTPUT_DEFERRED main(VS_OUTPUT_DEFERRED input)
{
    float4 albo = GetAlbedo(input.Texcoord0, input.Colour0);
    float4 alph = GetAlphas(input.Texcoord0, input.Colour0, albo);
    float4 norm = GetNormal(input.Texcoord0, input.Normal, input.Tangent.xyz, input.Bitangent.xyz, input.CamRelPos.xyz);
    float4 parm = GetParams(input.Texcoord0, input.Colour0, norm);
    float4 irra = GetIrradiance(input.Texcoord0, input.Colour0, parm);
    
    PS_OUTPUT_DEFERRED output;
    output.Albedo = float4(albo.rgb, alph.x);
    output.Normal = float4(saturate(norm.xyz * 0.5 + 0.5), alph.y);
    output.Params = float4(parm.rgb, alph.z);
    output.Irradiance = float4(irra.rgb, alph.w);
    return output;
}

