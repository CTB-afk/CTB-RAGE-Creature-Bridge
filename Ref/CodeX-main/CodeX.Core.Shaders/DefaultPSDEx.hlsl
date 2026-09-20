#include "Default.hlsli"

PS_OUTPUT_DEFERRED main(VS_OUTPUT_DEFERRED_EX input)
{
    float4 albo = GetAlbedoEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2);
    float4 alph = GetAlphasEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, albo);
    float4 norm = GetNormalEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, input.Normal, input.Tangent.xyz, input.Bitangent.xyz, input.CamRelPos.xyz);
    float4 parm = GetParamsEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, norm);
    float4 irra = GetIrradianceEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, parm);
    
    PS_OUTPUT_DEFERRED output;
    output.Albedo = float4(albo.rgb, alph.x);
    output.Normal = float4(saturate(norm.xyz * 0.5 + 0.5), alph.y);
    output.Params = float4(parm.rgb, alph.z);
    output.Irradiance = float4(irra.rgb, alph.w);
    return output;
}

