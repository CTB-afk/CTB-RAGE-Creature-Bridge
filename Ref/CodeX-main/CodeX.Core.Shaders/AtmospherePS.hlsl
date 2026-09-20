#include "Atmosphere.hlsli"

Texture2D ColourTex : register(t0);
Texture2D DepthTex : register(t1);
Texture2DMS<float, 4> DepthMSTex : register(t2);


float4 main(VS_OUTPUT input) : SV_TARGET
{
    uint3 ssloc = uint3(input.Position.xy, 0);
    float4 colour = ColourTex.Load(ssloc);
    float dvmin;//inverse Z, so min is the farthest subsample
    float dvmax;//inverse Z, so max is the nearest subsample
    float blendfront = 0;//what fraction of the subsamples are at dvmax?
    if (AtmoParams.StepCount.y <= 1)
    {
        dvmin = DepthTex.Load(ssloc).r;
        dvmax = dvmin;
        blendfront = 1;
    }
    else
    {
        dvmin = 1e30;
        dvmax = 0;
        [unroll]
        for (int i = 0; i < 4;i++)
        {
            float dv = DepthMSTex.Load(ssloc.xy, i);
            dvmin = min(dvmin, dv);
            dvmax = max(dvmax, dv);
            blendfront += (dv == 0) ? 0 : 0.25;
        }
        
        //try to reconstruct the original front colour (assuming the rear subpixel is black, which isn't always right)
        colour.rgb = (blendfront == 0) ? colour.rgb : (colour.rgb / blendfront);
    }
    
    float2 screenpos = input.RawPosition.xy / input.RawPosition.w;
    float sceneDepthMin = DistanceFromSceneDepth(screenpos, dvmax, ViewProjInv);
    float sceneDepthMax = (dvmin == dvmax) ? sceneDepthMin : DistanceFromSceneDepth(screenpos, dvmin, ViewProjInv);

    float3 dir = normalize(input.Direction);
    float irad = AtmoParams.RadBrightnessOpacity.x;
    float orad = AtmoParams.RadBrightnessOpacity.y;
    float3 campos = AtmoParams.CameraPosition.xyz;
    float ostart = 0, ofinish = 0, istart = 0, ifinish = 0;
    bool outerhit = RaySphereIntersect(campos, dir, orad, ostart, ofinish);
    if (!outerhit) discard;
    if ((blendfront == 1) && (sceneDepthMax < ostart)) discard; //current scene depth is fully in front of the atmosphere
    bool innerhit = RaySphereIntersect(campos, dir, irad, istart, ifinish);
    
    float iorng = irad / orad;
    float chordmax = 2 * orad * iorng * tan(acos(iorng));
    float raylengthMax = min(ofinish - ostart, chordmax);
    raylengthMax = innerhit ? min(raylengthMax, (istart - ostart) + (ofinish - ifinish)) : raylengthMax;//cut the middle part out of the ray
    float raylengthMin = raylengthMax;
    raylengthMin = (dvmax > 0) ? min(raylengthMin, abs(sceneDepthMin - ostart)) : raylengthMin; //shorten the ray when surface is inside the atmosphere
    raylengthMax = (dvmin > 0) ? min(raylengthMax, abs(sceneDepthMax - ostart)) : raylengthMax;
    if (raylengthMax <= 0) discard;//nothing to see here?
    
    float3 start = campos + dir * ostart;
    float3 attenMax = 0;
    float4 atmoMax = Atmosphere(AtmoParams, start, dir, raylengthMax, attenMax);
    float4 atmoMin = atmoMax;
    float3 attenMin = attenMax;
    if (raylengthMin != raylengthMax)
    {
        atmoMin = Atmosphere(AtmoParams, start, dir, raylengthMin, attenMin);
    }
    
    float3 atmos = lerp(atmoMax.rgb * atmoMax.a, atmoMin.rgb * atmoMin.a, blendfront);
    float3 atten = lerp(attenMax, attenMin, blendfront);
    
    float camheight = length(campos);
    float asmax = irad * 0.995;
    float asmin = irad * 0.9;
    float blend = (camheight < asmax) ? saturate((camheight - asmin) / (asmax - asmin)) : 1.0f; //fade in blackness at inner rad..
    float3 result = min(max(atmos, 0), 1000) * blend;
    float3 cm = saturate(1 - atten);
    
    //if (depth > 0)
    //{
    //    //inscattering: really need to do this as part of the directional/point light function!
    //    float inscStart = 1000.0; //distance to start applying inscattering  TODO!!!! fix this to work properly! needs to account for camera pos relative to UE world center....
    //    float inscRange = 10000.0; //size of blend between no inscattering and max
    //    if ((sceneDepthW <= ofinish) && (sceneDepthW > inscStart)) //surface hit is within the atmosphere, do inscattering on the surface colour
    //    {
    //        float inscBlend = saturate((sceneDepthW - inscStart) / inscRange);
    //        float3 spos = campos + dir * sceneDepthW;
    //        float3 sposSS = mul(spos, (float3x3) World) + AtmospherePositionSS.xyz;
    //        float4 inscatter = AtmosphereSurfaceLight(spos, sposSS);
    //        colour.rgb *= saturate((inscatter.rgb * inscBlend + (1.0 - inscBlend)) + 0.025); //don't fully inscatter!
    //    }
    //}

    float3 c = max(colour.rgb * cm, 0) + result;
    return float4(c, 1);
}

