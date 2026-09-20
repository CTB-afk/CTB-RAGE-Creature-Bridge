#include "Galaxia.hlsli"

cbuffer RingVars : register(b0)
{
    row_major float4x4 ViewProj;
    float4 RingPosition; //camera-relative
    float4 RingOrientation; //in the star space
    float4 RingVertRadSegCountT; //inner vert rad, outer vert rad, seg count, current T (0-2pi)
    float4 RingNormal;
    float4 RingColour; //primary scattering colour
    float4 RingRadiiDensity; //actual inner rad, actual outer rad, density, thickness
    float4 RingNoise; //radial density multiplier, radial noise scale, add noise amount, add noise scale
    float4 RingNoiseCoord1; //primary density coords
    float4 RingNoiseCoord2; //colour coords
    float4 RingNoiseCoord3; //secondary density coords
    float4 RingNoiseCoord4;//high detail density coords
    float4 RingCamPosCullSize; //camera position in ring space (if in the ring space!), and ring interior box size in w
    float4 RingInteriorBoxPos; //camera-relative, box size in W
    float4 RingInteriorBoxPosRS; //box center in ring space, in meters, box size in w
    float4 RingInteriorCamPosRS; //camera position in ring space, in meters (should be same as box pos RS except for Y)
    uint RingRenderPass; //0 for first pass, 1 for second (front) pass
    uint RingPlanetID; //the planet ID for the second pass.
    uint RingShadowCount;//number of RingShadowCasters
    uint LightCount;
    float4 LightDirections[4];
    float4 LightColours[4];
};

Texture2D<float> NoiseTex1 : register(t0);
Texture2D<float4> NoiseTex2 : register(t1);
Texture2D<float4> NoiseTex3 : register(t2);
SamplerState NoiseSmp1 : register(s0);
SamplerState NoiseSmp2 : register(s1);
SamplerState NoiseSmp3 : register(s2);

struct VS_OUTPUT
{
    float4 Position : SV_POSITION;
    float3 RingPos : TEXCOORD0;
    float3 CamRel : TEXCOORD1;
};

struct RingShadowCaster
{
    float3 Position;//camera relative
    float InnerRadius;
    float3 AtmosphereColour;
    float OuterRadius;
};

StructuredBuffer<RingShadowCaster> RingShadows : register(t3);


float4 GetPlanetShadows(float3 camrelss)
{
    float s[4] = { 1, 1, 1, 1 };
    uint imax = min(RingShadowCount, 32); //max number of local planets
    uint lightCount = min(LightCount, 4); //max 4 lights
    for (uint i = 0; i < imax; i++)
    {
        RingShadowCaster caster = RingShadows[i];
        float3 ccamrel = caster.Position;
        float3 crelpos = (ccamrel - camrelss);
        for (uint l = 0; l < lightCount; l++)
        {
            float3 lightDir = LightDirections[l].xyz;
            float hts, hte;
            bool hit = RaySphereIntersect(crelpos * 1e-5f, -lightDir, caster.OuterRadius * 1e-5f, hts, hte);
            if (hit)
            {
                float htavg = (hts + hte) * 0.5 * 1e5f;
                float3 hpos = camrelss + lightDir * htavg;
                float3 hposrel = hpos - ccamrel;
                float hposl = length(hposrel);
                float amax = caster.OuterRadius;
                float amin = caster.InnerRadius;
                float camt = saturate((hposl - amin) / (amax - amin));
                s[l] *= camt; //soft-edged shadow due to planet atmosphere
	            //TODO: penumbra due to star width, antialiasing
            }
        }
    }
    return float4(s[0], s[1], s[2], s[3]);
}

float MiePhase(float fCos, float fCos2, float g, float g2)
{
	// Calculates the Mie phase function
    float n = max(1.0 + g2 - 2.0 * g * fCos, 0);
	//if (n<0) n = 0;
    return 1.5 * ((1.0 - g2) / (2.0 + g2)) * (1.0 + fCos2) / pow(abs(n), 1.5);
}
float RayleighPhase(float fCos2)
{
	// Calculates the Rayleigh phase function
    return 0.75 + 0.75 * fCos2; //1.0;
}


float RingRadRel(float rad)
{
	//0-1 radius relative to inner/outer radii
	//float InnerRad = RingRadiiDensity.x;
	//float OuterRad = RingRadiiDensity.y;
    return saturate((rad - RingRadiiDensity.x) / (RingRadiiDensity.y - RingRadiiDensity.x));
}

float4 RingColourDensityPrimary(float radrel)
{
	//float Density = RingRadiiDensity.z;
    float radreli = 1 - radrel;
    float2 coord1 = RingNoiseCoord1.xy * radreli + RingNoiseCoord1.zw * radrel;
    float2 coord2 = RingNoiseCoord2.xy * radreli + RingNoiseCoord2.zw * radrel;
    float2 coord3 = RingNoiseCoord3.xy * radreli + RingNoiseCoord3.zw * radrel;
    float2 coord4 = RingNoiseCoord2.xy * radreli + float2(10000, 16180.3398875) * radrel;
	//float2 coord4 = RingNoiseCoord4.xy*radreli + RingNoiseCoord4.zw*radrel;
    float3 colourval = NoiseTex2.Sample(NoiseSmp2, coord2).rgb * 0.5 + 0.5;
    float raddens = NoiseTex1.Sample(NoiseSmp1, coord1); //primary density
    float raddens2 = (RingRadiiDensity.z > 0.015) ? NoiseTex1.Sample(NoiseSmp1, coord3) * 0.25 + 0.75 : 0.5; //secondary density
    float raddens3 = (RingRadiiDensity.z > 0.15) ? NoiseTex1.Sample(NoiseSmp1, coord4) * 0.25 + 0.75 : 0.5; //high detail density
    float efadespd = 2; //fade out the density near the edges.
    float efaderad = abs(radrel * 2 - 1);
    float efade = saturate((1 - efaderad * efaderad) * efadespd);
    float densmult = efade * raddens * raddens2 * raddens3 * 5;
    float3 dustcolour = RingColour.rgb * colourval;
    return float4(dustcolour, densmult);
}

float4 RingColourDensity(float rad, float3 ringpos)
{
    float radrel = RingRadRel(rad);

    float4 primary = RingColourDensityPrimary(radrel);

	//float OuterRad = RingRadiiDensity.y;
	//float Density = RingRadiiDensity.z;
    float noiseAmt = RingNoise.z;
    float noiseScale = RingNoise.w;
    float noiseval = (IQNoise3D(ringpos * noiseScale / RingRadiiDensity.y, NoiseTex3, NoiseSmp3) * 2 - 1) * noiseAmt;
    float density = max(RingRadiiDensity.z + noiseval, 0) * primary.w;
    return float4(primary.rgb, density);
}


float RingDensityEval(float h, float k0)
{
    return exp(-k0 * abs(h));
}
float RingOpticalDepth(float starth, float dirh, float raylength, float k0)
{
    float endh = starth + dirh * raylength;
    if (sign(endh) == sign(starth))
    {
	    //parabola approximation of optical depth :) use simpson's rule for more accuracy...
        float h0 = starth;
        float h1 = (starth + endh) * 0.5; // starth + dirh * raylength * 0.5;
        float h2 = endh;
        float y0 = RingDensityEval(h0, k0);
        float y1 = RingDensityEval(h1, k0);
        float y2 = RingDensityEval(h2, k0);
        return (2.0 * raylength / 3.0) * (y0 + 4.0 * y1 + y2);
    }
    else
    {
        //crosses the plane, use both sides for the approximation - 2x parabolas
        float startfrac = saturate(starth / (starth - endh));
        float endfrac = 1.0 - startfrac;
        float startraylen = raylength * startfrac;
        float endraylen = raylength * endfrac;
        float h0 = starth;
        float h1 = starth * 0.5;
        float h2 = 0;
        float h3 = endh * 0.5;
        float h4 = endh;
        float y0 = RingDensityEval(h0, k0);
        float y1 = RingDensityEval(h1, k0);
        float y2 = 1; //RingDensityEval(h2, k0);
        float y3 = RingDensityEval(h3, k0);
        float y4 = RingDensityEval(h4, k0);
        float p1 = (2.0 * startraylen / 3.0) * (y0 + 4.0 * y1 + y2);
        float p2 = (2.0 * endraylen / 3.0) * (y2 + 4.0 * y3 + y4);
        return p1 + p2;
    }
}

float4 RingLighting(float3 camrelss, float3 viewdir, float4 ringcoldens, bool edgeblend)
{
    float3 invWavelength = ringcoldens.rgb * 25; // {5.602, 9.478, 19.646};
    float kr0 = 4; //PlanetAtmosphereK.x; // 4.0;
    float km0 = 10; //PlanetAtmosphereK.y; // 10.0;
    float kr4PI = (1.0 / kr0) * 4.0f * 0.031415;
    float km4PI = (1.0 / km0) * 4.0f * 0.031415; // 0.0188;
    float krESun = 0.0375; //PlanetAtmosphereKEStar.x; // .0375;
    float kmESun = 0.0225; // PlanetAtmosphereKEStar.y; // .0225;
    float gm = -0.95; // PlanetAtmosphereG.x; // -0.95;
    float gm2 = gm * gm;
    float intensity = 1; // PlanetAtmosphereRadBrightnessOpacity.z / orad; //500
    float opacity = 1.0; //PlanetAtmosphereRadBrightnessOpacity.w
    float vdn = dot(RingNormal.xyz, viewdir);
    float raylength = ringcoldens.w * 2.0 / max(saturate(abs(vdn)), 1e-5f); //thickness of viewing ray
    float3 start = viewdir * raylength * -0.5; // float3(0, ringcoldens.w * -sign(viewdir.y), 0);
    float sdn = dot(start, RingNormal.xyz);
    float stepcount = 16;
    float stepsize = raylength / stepcount;
    float ascale = 1.0; // / 0.5; //ringcoldens.w;
    uint lightCount = min(LightCount.x, 4); //max 4 lights
    float3 rsums[4] = { (float3)0, (float3)0, (float3)0, (float3)0 };
    float3 msums[4] = { (float3)0, (float3)0, (float3)0, (float3)0 };
    float4 atmos = 0;
    float maxmdepth = 0;
    float4 litshadows = GetPlanetShadows(camrelss);

    for (float i = 0.5; i < stepcount; i += 1)
    {
        float stepdist = i * stepsize;
        float3 p = start + viewdir * stepdist;
        float pdn = dot(p, RingNormal.xyz);
        float h = pdn / max(ringcoldens.w, 1e-5f);
        float camRayLength = stepdist;
        float camrdepth = RingOpticalDepth(sdn, vdn, camRayLength, kr0);
        float cammdepth = RingOpticalDepth(sdn, vdn, camRayLength, km0);
        float rdensity = RingOpticalDepth(h, vdn, stepsize, kr0) * 0.25;
        float mdensity = RingOpticalDepth(h, vdn, stepsize, km0) * 0.25;
        //float rdensity = RingDensityEval(h, kr0) * stepsize;
        //float mdensity = RingDensityEval(h, km0) * stepsize;
        maxmdepth = max(maxmdepth, cammdepth);

        for (uint l = 0; l < lightCount; l++)
        {
            float3 lightdir = LightDirections[l].xyz;
            float ldn = dot(RingNormal.xyz, lightdir);
            float lightRayMult = 1.0 / max(saturate(abs(ldn)), 0.02); //optimise me
            float lightRayLength = saturate(1.0 - h) * ringcoldens.w * lightRayMult;
            float rdepth = RingOpticalDepth(h, ldn, lightRayLength, kr0);
            float mdepth = RingOpticalDepth(h, ldn, lightRayLength, km0);
            float frdepth = (rdepth + camrdepth) * kr4PI * ascale;
            float fmdepth = (mdepth + cammdepth) * km4PI * ascale;
            float3 attenuation = exp((invWavelength * -frdepth) - fmdepth);
            attenuation *= litshadows[l];
            rsums[l] += attenuation * rdensity;
            msums[l] += attenuation * mdensity;
        }
    }

    for (uint l = 0; l < lightCount; l++)
    {
        float3 c0 = rsums[l] * krESun * invWavelength * LightColours[l].rgb;
        float3 c1 = msums[l] * kmESun * LightColours[l].rgb;
        float fCos = dot(LightDirections[l].xyz, -viewdir);
        float fCos2 = fCos * fCos;
        atmos.rgb += abs(RayleighPhase(fCos2) * c0 + MiePhase(fCos, fCos2, gm, gm2) * c1) * intensity;
    }


    //use the atmosphere thickness along the camera ray for alpha
    float am = maxmdepth; //RingOpticalDepth(sdn, vdn, raylength, km0);
    atmos.a = saturate(opacity * (1 - exp((-am) * ascale))); // *0.999;
    atmos.a *= 0.9999999f;


    if (edgeblend)
    {
		//fade out when viewing very close to edge-on, to avoid aliasing.
        float anglmininv = 66; // 33; // 1 / 0.03;
        float angleblend = saturate(abs(vdn) * anglmininv);
        atmos.a *= angleblend;
    }



    return atmos; //float4(1, 1, 1, 1);
}


