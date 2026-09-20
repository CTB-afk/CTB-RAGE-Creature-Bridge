#include "Blend.hlsli"


PS_OUTPUT_FORWARD main(VS_OUTPUT_FORWARD input)
{
    VS_OUTPUT_DEFERRED inputd;
    inputd.Position = input.Position;
    inputd.Normal = input.Normal;
    inputd.Colour0 = input.Colour0;
    inputd.Colour1 = input.Colour1;
    inputd.Colour2 = input.Colour2;
    inputd.Texcoord0 = input.Texcoord0;
    inputd.Texcoord1 = input.Texcoord1;
    inputd.Texcoord2 = input.Texcoord2;
    inputd.Tangent0 = input.Tangent0;
    inputd.Tangent1 = input.Tangent1;
    inputd.Bitangent0 = input.Bitangent0;
    inputd.Bitangent1 = input.Bitangent1;
    MaterialParams m = GetMaterial(inputd);
    
    float4 albo = m.Albedo;
    float3 norm = m.Normal;
    float4 parm = float4(m.Smoothness, m.Metallicity, m.AmbientOcclusion, 1.0);
    float4 irra = float4(m.Ambient2, m.Ambient2, m.Emissive, 1.0);
    float4 alph = GetAlphas(input.Texcoord1, m.Albedo);
    float ao = parm.b;
    float3 camrel = input.CamRelPos.xyz;
    float4 lspos = input.LightShadow;
    
    float3 amb = AmbientLight(albo.rgb, norm, parm.rgb, irra.rgb, camrel, GlobalLights.Amb, ao);
    float3 dir = DirectionalLight(albo.rgb, norm, parm.rgb, irra.rgb, camrel, lspos, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    
    float3 c = amb + dir;
    
    PS_OUTPUT_FORWARD output;
    output.Colour = float4(c, 1.0f);
    return output;
}