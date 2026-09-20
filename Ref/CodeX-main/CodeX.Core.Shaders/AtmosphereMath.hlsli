#include "Math.hlsli"

struct AtmosphereParams
{
    float4 StepCount;//~15.0
    float4 CameraPosition;
    float4 RadBrightnessOpacity;
    float4 AtmosphereColour;
    float4 AtmosphereK;
    float4 AtmosphereG;
    float4 AtmosphereKEStar;
    uint4 LightCount;
    float4 LightDirections[4];
    float4 LightColours[4];
};


float MiePhase(float fCos, float fCos2, float g, float g2)
{
	//(modified) Henyey-Greenstein Mie phase function
    float n = max(1.0 + g2 - 2.0 * g * fCos, 0);
    return 1.5 * ((1.0 - g2) / (2.0 + g2)) * (1.0 + fCos2) / pow(abs(n), 1.5);
}
float RayleighPhase(float fCos2)
{
	//Rayleigh phase function
    return 0.75 + 0.75 * fCos2;
}
float DensityEval(float3 p, float r1, float r2, float k0)
{
    float d = r2 - r1;
    float rp = length(p);
    float h = ((rp - r1) / d);
    return min(exp(-k0 * h), 1000);
}
float OpticalDepth(float3 start, float3 dir, float raylength, float k0, float r1, float r2)
{
	//parabola approximation of optical depth :) use simpson's rule for more accuracy...
    float3 p0 = start;
    float3 p1 = start + dir * raylength * 0.5;
    float3 p2 = start + dir * raylength;
    float y0 = DensityEval(p0, r1, r2, k0);
    float y1 = DensityEval(p1, r1, r2, k0);
    float y2 = DensityEval(p2, r1, r2, k0);
    return (2.0 * raylength / 3.0) * (y0 + 4.0 * y1 + y2);
}
float EclipseShadow(float3 camrelposPS, uint lightId)
{
    return 1; //#### TODO: REPLACE THIS WITH A SHADOWMAP! or something?
}

float4 Atmosphere(AtmosphereParams ap, float3 start, float3 dir, float raylength, out float3 atten)
{
	//this assumes that start is the first atmosphere hit along the ray
	//raylength is the last atmosphere hit (ie outer rad or terrain)

    if (raylength <= 0)
    {
        atten = 0;
        return (float4) 0;
    }
    else
    {
        float irad = ap.RadBrightnessOpacity.x;
        float orad = ap.RadBrightnessOpacity.y;
        float stepcount = min(ap.StepCount.x, 64); // 4; //don't burn the GPU in case of accidents
        float stepsize = raylength / stepcount;
        float adepth = (orad - irad);
        float aradsq = orad * orad;
        float ascale = 1.0 / adepth;
        float scaledLength = stepsize * ascale;

        float3 invWavelength = ap.AtmosphereColour.rgb; // {5.602, 9.478, 19.646};
        float kr0 = ap.AtmosphereK.x; // 4.0;
        float km0 = ap.AtmosphereK.y; // 10.0;
        float kr4PI = (1.0 / kr0) * 4.0f * 0.031415;
        float km4PI = (1.0 / km0) * 4.0f * 0.031415; // 0.0188;
        float krESun = ap.AtmosphereKEStar.x; // .0375;
        float kmESun = ap.AtmosphereKEStar.y; // .0225;
        float gm = ap.AtmosphereG.x; // -0.95;
        float gm2 = gm * gm;
        float intensity = ap.RadBrightnessOpacity.z / orad;

        uint lightCount = min(ap.LightCount.x, 4); //max 4 lights
        float4x3 rsums = 0;
        float4x3 msums = 0;
        float4 atmos = (float4) 0;

	    [loop]
        for (float i = 0.5; i < stepcount; i += 1)
        {
            float stepdist = i * stepsize;
            float3 p = start + dir * stepdist;
            float camRayLength = i * stepsize;
            float camrdepth = OpticalDepth(start, dir, camRayLength, kr0, irad, orad);
            float cammdepth = OpticalDepth(start, dir, camRayLength, km0, irad, orad);
            float rdensity = DensityEval(p, irad, orad, kr0) * stepsize;
            float mdensity = DensityEval(p, irad, orad, km0) * stepsize;

		    [unroll]
            for (uint l = 0; l < lightCount; l++)
            {
                float3 lightdir = ap.LightDirections[l].xyz;
                float lightRayLength = FarIntersection(p, lightdir, dot(p, p), aradsq);
                float rdepth = OpticalDepth(p, lightdir, lightRayLength, kr0, irad, orad);
                float mdepth = OpticalDepth(p, lightdir, lightRayLength, km0, irad, orad);
                float frdepth = (rdepth + camrdepth) * kr4PI * ascale;
                float fmdepth = (mdepth + cammdepth) * km4PI * ascale;
                float3 attenuation = exp((invWavelength * -frdepth) - fmdepth);
                attenuation *= (saturate(EclipseShadow(p, l))); // *0.01 + 0.99);
                rsums[l] += attenuation * rdensity;
                msums[l] += attenuation * mdensity;
            }
        }

	    [unroll]
        for (uint l = 0; l < lightCount; l++)
        {
            float3 c0 = rsums[l] * krESun * invWavelength * ap.LightColours[l].rgb;
            float3 c1 = msums[l] * kmESun * ap.LightColours[l].rgb;
            float fCos = dot(ap.LightDirections[l].xyz, -dir);
            float fCos2 = fCos * fCos;
            atmos.rgb += abs(RayleighPhase(fCos2) * c0 + MiePhase(fCos, fCos2, gm, gm2) * c1) * intensity;
        }


	    //use the atmosphere thickness along the camera ray for alpha
        float am = OpticalDepth(start, dir, raylength, km0, irad, orad);
        float ar = OpticalDepth(start, dir, raylength, kr0, irad, orad);
        atmos.a = saturate((1 - exp((-am - ar) * ascale))); //RadBrightnessOpacity.w**0.999;

        float fmd = am * km4PI * ascale;
        float frd = ar * kr4PI * ascale;
        atten = max(1 - exp((invWavelength * -frd) - fmd), 0);


        if (lightCount <= 0)
            atmos = 1; //DEBUG

	    //(ground blended version - result would be nonzero on ground hit)
	    //return float4(result.rgb*(1-atmos.a) + atmos.rgb, saturate(result.a+atmos.a));
        return atmos;
    }
}


float4 AtmosphereFront(AtmosphereParams ap, float4x4 atmorel, float3 camrel, out float3 atten)
{
    float3 dir = mul(normalize(camrel), (float3x3)atmorel);
    
    float irad = ap.RadBrightnessOpacity.x;
    float orad = ap.RadBrightnessOpacity.y;
    float3 campos = ap.CameraPosition.xyz;
    float ostart = 0, ofinish = 0, istart = 0, ifinish = 0;
    bool outerhit = RaySphereIntersect(campos, dir, orad, ostart, ofinish);
    if (outerhit == false)
    {
        atten = 0;
        return 0;
    }
    else
    {
        float3 start = campos + dir * ostart;
        float raylength = max(0, length(camrel) - ostart);
        return Atmosphere(ap, start, dir, raylength, atten);
    }
}

