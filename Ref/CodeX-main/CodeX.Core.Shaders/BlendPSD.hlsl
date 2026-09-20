#include "Blend.hlsli"

PS_OUTPUT_DEFERRED main(VS_OUTPUT_DEFERRED input)
{
    MaterialParams m = GetMaterial(input);
    
    float4 alph = GetAlphas(input.Texcoord1, m.Albedo);
    
    PS_OUTPUT_DEFERRED output;
    output.Albedo = float4(m.Albedo.rgb, alph.x);
    output.Normal = float4(saturate(m.Normal * 0.5 + 0.5), alph.y);
    output.Params = float4(m.Smoothness, m.Metallicity, m.AmbientOcclusion, alph.z);
    output.Irradiance = float4(m.Ambient2, m.Ambient2, m.Emissive, alph.w);
    return output;
}

