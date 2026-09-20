#include "Cloud.hlsli"

Texture2D DepthTex : register(t0);
Texture2DMS<float, 4> DepthMSTex : register(t1);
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


PS_OUTPUT main(VS_OUTPUT input)
{
    uint3 ssloc = uint3(input.Position.xy, 0);
    float depth;
    if (SampleCount.x <= 1)
    {
        depth = DepthTex.Load(ssloc).r;
    }
    else
    {
        depth = 1e30;
        [unroll]
        for (int i = 0; i < 4; i++)
        {
            float dv = DepthMSTex.Load(ssloc.xy, i);
            depth = min(depth, dv);
        }
    }

    float3 scenecamrel = CamRelFromSceneDepth(input.RawPosition.xy/input.RawPosition.w, depth, ViewProjInv);
    float3 scenedir = normalize(scenecamrel);
    float scenedist = length(scenecamrel);
    float clouddist = length(input.CamRelPosition.xyz);
    if (scenedist < clouddist) discard;
    
    float4 diffval = (UseDiffuseMap == 1) ? DiffuseMap.Sample(DiffuseSmp, input.Texcoord0) : float4(0.9, 0.92, 0.94, 1);
    float3 scatter = diffval.rgb * input.Colour0.rgb;
    float opacity = saturate(diffval.a * input.Colour0.a * 2.0);
    float distblendstart = 0.3;
    float distblendinvrange = 2.0;
    float depthblendinvrange = 5.0;
    float normblendscale = 2.0;
    
    float distfac = saturate((clouddist - distblendstart) * distblendinvrange);
    float depthfac = saturate((scenedist - clouddist) * depthblendinvrange);
    
    float3 vnorm = normalize(input.Normal);
    
    float normfac = dot(vnorm, scenedir) * -normblendscale;
    normfac = saturate((DoubleSided == 1) ? abs(normfac) : normfac);
    
    float blendfac = saturate(opacity * distfac * depthfac * normfac*normfac);
    
    //if (DoubleSided == 1)
    //{
    //    if (dot(vnorm, scenedir) > 0)
    //    {
    //        //vnorm = -vnorm;
    //        //vnorm.xy = -vnorm.xy;
    //    }
    //}
    
    float3 diff = scatter;
    float3 norm = vnorm;
    float3 parm = float3(0, 0, 0);
    float3 irra = float3(0, 0, 0);
    float3 camrel = input.CamRelPosition.xyz;
    float ao = 1;
    float3 amb = AmbientLight(diff, norm, parm, irra, camrel, GlobalLights.Amb, ao, EnableEnvMap, EnvIrraMap, EnvIrraSmp, EnvSplitMap, EnvSplitSmp, EnvBRDFMap, EnvBRDFSmp);
    float3 dir = DirectionalLight(diff, norm, parm, irra, camrel, GlobalLights.Dir, EnableShadows, ShadowParams, Shadowmap, ShadowmapSampler);

    
    
    float3 emit = amb + dir;
    float3 absorb = scatter;
    
    
    
    PS_OUTPUT output;
	output.Emission = float4(emit*blendfac, blendfac);
    output.Absorbtion = float4(absorb*blendfac, blendfac);
    return output;
}

