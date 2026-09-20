#include "Refract.hlsli"
#include "ScreenSpace.hlsli"

Texture2D DepthTex : register(t0);
Texture2D SceneTex : register(t1);
SamplerState SceneSmp : register(s1);
TextureCube EnvIrraMap : register(t2);
SamplerState EnvIrraSmp : register(s2);
TextureCube EnvSplitMap : register(t3);
SamplerState EnvSplitSmp : register(s3);
Texture2D EnvBRDFMap : register(t4);
SamplerState EnvBRDFSmp : register(s4);
Texture2D Shadowmap : register(t5);
SamplerComparisonState ShadowmapSampler : register(s5);
Texture2D DiffuseMap : register(t6);
SamplerState DiffuseSmp : register(s6);
Texture2D NormalMap : register(t7);
SamplerState NormalSmp : register(s7);
Texture2D AlphaMap : register(t8);
SamplerState AlphaSmp : register(s8);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    float smoothness = 1;
    float3 camrel = input.CamRelPosition.xyz;
    float3 norm = normalize(input.Normal);//TODO: normalmapping
    float alpha = 0.5;
    float3 transmit = 0;
    
    
    float maxthickness = 100;//ray length clamped to this length
    float3 absorption = float3(0.1, 0.02, 0.01);
    float3 scattering = float3(0.9, 0.98, 0.99);
    
    
    if (RefractMode != 0)
    {
        alpha = 1;
        float3 viewnorm = mul(norm, (float3x3) View);
        float3 viewpos = input.ViewPosition;//mul(camrel, (float3x3) View);// 
        float3 viewdir = normalize(viewpos);
        float3 raydir = refract(viewdir, viewnorm, RefractiveIndex);
        float3 raypos = viewpos;
        uint3 ssloc = uint3(input.Position.xy, 0);
        float2 ssize = float2(SceneWidth, SceneHeight);
        float2 ssizeinv = float2(SceneWidthInv, SceneHeightInv);

        float2 hitpx;
        float3 hitpt;
        ScreenSpaceRefract(raypos, raydir, hitpx, hitpt, DepthTex, ssize, Proj, ProjInv);
        float3 hitpd = hitpt - raypos;
        
        float2 ssuv = saturate(hitpx * ssizeinv);
        transmit = SceneTex.SampleLevel(SceneSmp, ssuv, 0).rgb;
        
        float raylen = min(length(hitpd), maxthickness); //Dl
        float3 absorbfac = exp(-raylen * absorption);
        transmit *= absorbfac;
        
        //ssloc = uint3(hitpx.x, hitpx.y, 0);
        //transmit = SceneTex.Load(ssloc).rgb;
        //transmit *= absorbinv;
    }
    
    
    
    
    float3 diff = float3(0, 0, 0);
    float3 parm = float3(smoothness, 0, 0);
    float3 irra = float3(0, 0, 0);
    float ao = 1;
    float3 amb = AmbientLight(diff, norm, parm, irra, camrel, GlobalLights.Amb, ao, EnableEnvMap, EnvIrraMap, EnvIrraSmp, EnvSplitMap, EnvSplitSmp, EnvBRDFMap, EnvBRDFSmp);
    float3 dir = DirectionalLight(diff, norm, parm, irra, camrel, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);
    float3 emit = transmit + amb + dir;
	
    float3 atmoatten;
    float4 atmo = AtmosphereFront(AtmoParams, AtmoRel, camrel, atmoatten);
    float3 atmocm = saturate(1-atmoatten);
    emit = max(emit.rgb * atmocm, 0) + min(max(atmo.rgb, 0), 1000);
    
	return float4(emit/alpha, alpha);//rgb will be multiplied by alpha during compositing
}

