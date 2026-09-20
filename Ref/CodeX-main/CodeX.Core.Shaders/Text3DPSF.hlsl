#include "Text3D.hlsli"

PS_OUTPUT_FORWARD main(VS_OUTPUT_FORWARD input)
{
    float4 albo = GetAlbedo(input.Texcoord, input.Colour, input.TextThresh);
    float4 norm = GetNormal(input.Texcoord, input.Normal);
    float4 parm = GetParams();
    float4 irra = GetIrradiance(albo);
    float3 camrel = input.CamRelPos.xyz;
    float4 lspos = input.LightShadow;
        
    if (albo.a <= 0) discard;

    float3 amb = AmbientLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, GlobalLights.Amb, parm.b);
    float3 dir = DirectionalLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, lspos, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    
    float3 c = amb + dir;
    
    PS_OUTPUT_FORWARD output;
    output.Colour = float4(c, albo.a);
    return output;
}
