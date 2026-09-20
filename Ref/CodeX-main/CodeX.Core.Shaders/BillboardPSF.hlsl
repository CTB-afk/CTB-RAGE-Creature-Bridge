#include "Billboard.hlsli"

PS_OUTPUT_FORWARD main(VS_OUTPUT_FORWARD input)
{
    float4 albo = GetAlbedo(input.Texcoord0, input.Colour0, input.InstParams1, input.InstParams2, 0);
    float4 norm = GetNormal(input.Texcoord0, input.Colour0, input.InstParams1, input.InstParams2, input.CamRelPos.xyz);
    float4 parm = GetParams(input.Texcoord0, input.Colour0, norm);
    float4 irra = GetIrradiance(input.Texcoord0, input.Colour0, parm);
    float ao = parm.b;
    float3 camrel = input.CamRelPos.xyz;
    float4 lspos = input.LightShadow;
    
    float3 amb = AmbientLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, GlobalLights.Amb, ao);
    float3 dir = DirectionalLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, lspos, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    
    float3 c = amb + dir;
    
    PS_OUTPUT_FORWARD output;
    output.Colour = float4(c, albo.a); //only use albedo alpha in forward shading mode
    return output;
}
