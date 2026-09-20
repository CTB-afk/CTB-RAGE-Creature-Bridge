#include "Overlay.hlsli"
#include "Light.hlsli"

Texture2D<float4> Texture : register(t0);
SamplerState TextureSS : register(s0);


float4 main(VS_OUTPUT input) : SV_TARGET
{
    float4 c = input.Colour0;
    if (TextureMode == 1)
    {
        c = Texture.Sample(TextureSS, input.Texcoord0);
    }
    
    float3 rgb = c.rgb;
    float alph = saturate(c.a * AlphaMult);
    if (ShadingMode == 1)//phongish
    {
        float3 n = normalize(input.Normal);
        float ndl = -dot(n, LightDir.xyz);
        float lfac = max(ndl, 0) * ShadingMult + ShadingAdd;
        rgb = saturate(rgb * lfac);
    }
    else if (ShadingMode == 2)//pbrish
    {
        float3 n = normalize(input.Normal);
        float3 acol = LightAmb.rgb * ShadingAdd;
        float3 dcol = (float3)ShadingMult;
        float3 irra = (float3)1.0;
        float3 amb = AmbientLight(rgb, n, input.Params, input.CamRel, acol, 1.0);
        float3 dir = DirectionalLight(rgb, n, input.Params, irra, input.CamRel, -LightDir.xyz, dcol);
        rgb = saturate(amb + dir);
    }
    return float4(rgb * alph, alph);
}