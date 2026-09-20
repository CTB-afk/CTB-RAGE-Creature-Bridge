#include "Text3D.hlsli"

PS_OUTPUT_DEFERRED main(VS_OUTPUT_DEFERRED input)
{
    float4 albo = GetAlbedo(input.Texcoord, input.Colour, input.TextThresh);
    float4 norm = GetNormal(input.Texcoord, input.Normal);
    float4 parm = GetParams();
    float4 irra = GetIrradiance(albo);
    
    if (albo.a <= 0) discard;
    
    PS_OUTPUT_DEFERRED output;
    output.Albedo = albo;
    output.Normal = float4(saturate(norm.xyz * 0.5 + 0.5), albo.a);
    output.Params = float4(parm.rgb, albo.a);
    output.Irradiance = float4(irra.rgb, albo.a);
    return output;
}
