#include "Default.hlsli"

PS_OUTPUT_FORWARD main(VS_OUTPUT_FORWARD_EX input)
{
    float4 albo = GetAlbedoEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2);
    float4 alph = GetAlphasEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, albo);
    float4 norm = GetNormalEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, input.Normal, input.Tangent.xyz, input.Bitangent.xyz, input.CamRelPos.xyz);
    float4 parm = GetParamsEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, norm);
    float4 irra = GetIrradianceEx(input.Texcoord0, input.Texcoord1, input.Texcoord2, input.Colour0, input.Colour1, input.Colour2, parm);
    float ao = parm.b;
    float3 camrel = input.CamRelPos.xyz;
    float4 lspos = input.LightShadow;
    
    float3 amb = AmbientLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, GlobalLights.Amb, ao);
    float3 dir = DirectionalLight(albo.rgb, norm.xyz, parm.rgb, irra.rgb, camrel, lspos, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    
    float3 c = amb + dir;
    
    PS_OUTPUT_FORWARD output;
    output.Colour = float4(c, alph.a); //only use albedo alpha in forward shading mode, not ideal for eg normal/spec only decals performance
    return output;
}

