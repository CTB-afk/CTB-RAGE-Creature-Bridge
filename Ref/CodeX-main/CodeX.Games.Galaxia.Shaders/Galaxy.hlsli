#include "Galaxia.hlsli"


cbuffer GalaxyVars : register(b0)
{
    row_major float4x4 WorldViewProj;
    float4 Position; //camera relative in universe space
    float4 Orientation; //how this galaxy is oriented in the universe
    float4 OrientationInv; //inverse orientation...
    float4 Dimensions; //[xy]size of the galaxy aura //[zw]size of the bulge
    float4 JetColour; //colour of the jets
    float4 DustColour; //colour of the dust absorption
    float4 AuraColour; //colour of the aura emission
    float4 BulgeColour; //colour of the bulge emission
    float4 WarpFactors; //xy: pre rotational warp, zw: post rotational warp
    float4 OffsetFactors; //offset values for ellipses to induce asymmetry
    float4 TempsRads; //[glowCS, dustCS]//inner,outer temp, inner, outer rad
    float4 BarSpiral; //[glowCS, dustCS]//BarAmount,SpiralEllipse,unused,unused
    float4 SpiralData; //[glowCS, dustCS]//SpiralAngle,SpiralBranchAmt,SpiralBranchRad,SpiralBranchAngle
    float4 DustData1; //DustParticleSize,DustInnerRad,DustCurve,DustDensity
    float4 DustData2; //DustOffset,unused,unused,unused
    float4 GlowData; //[glowCS,jetCS]//GlowParticleSize,GlowCurve,GlowDensity,unused
    float4 JetData1; //JetInnerOffset,JetLength,JetRadius,JetRotation
    float4 JetData2; //Irregularity
    float4 CamPos; //in galactic coords, w=distance
    float4 OutputFade;//final alpha blend
    float4 OutputScaleAndOffset;//final positioning
    uint CacheIndex;//galaxy cache index
    uint CacheIndexDust;//first dust particle index
    uint CacheIndexGlow;//first glow particle index
    uint CacheIndexJets;//first jets particle index
};

struct Particle
{
    float4 Orientation;
    float3 Position;
    uint Transform;
    float3 Size;
    uint Type;
    float4 Colour;
};
StructuredBuffer<Particle> Particles : register(t0);
RWStructuredBuffer<Particle> ParticlesUAV : register(u0);

struct DustTransform
{
    float4 V0; //vertex transform matrix 
    float4 V1;
    float4 V2;
    float4 N0; //normal transform matrix (inverse transpose)
    float4 N1;
    float4 N2;
};
StructuredBuffer<DustTransform> DustTransforms : register(t1);

Texture2D<float4> DustTexture : register(t0);
SamplerState DustTextureSS : register(s0);

Texture2D<float4> FinalAccum : register(t0);
Texture2D<float> FinalReveal : register(t1);
SamplerState FinalAccumSS : register(s0);
SamplerState FinalRevealSS : register(s1);


struct VS_INPUT_PNT
{
    float4 Position : POSITION;
    float3 Normal : NORMAL;
    float2 Texcoord0 : TEXCOORD0;
    uint IID : SV_InstanceID;
};

struct VS_OUTPUT_MAIN
{
    float4 Position : SV_POSITION;
    float3 Normal : NORMAL;
    float4 Colour0 : COLOR0;
    float2 Texcoord0 : TEXCOORD0;
    float3 Direction : TEXCOORD1;
    float3 RayEnd : TEXCOORD2;
    float3 RelPos : TEXCOORD3;
    float4 Data : TEXCOORD4;
};

struct VS_OUTPUT_FINAL
{
    float4 Position : SV_POSITION;
    float4 TexCoord : TEXCOORD0;
};

struct PS_OUTPUT_MAIN
{
    float4 Accum : SV_Target0;
    float4 Reveal : SV_Target1;
};




float BlendWeight(float4 c, float depth)
{
    float z = saturate(0.25 + (0.5 * depth));
    float colourFac = max(min(1.0, max(max(c.r, c.g), c.b) * c.a), c.a);
    float depthFac = clamp(0.05 / (1e-5 + pow(z, 9.0)), 1e-3, 3e4);
    return colourFac * depthFac;
}

float4 FinalColour(float4 accum, float reveal, float fade)
{
	//float4 output = float4(accum.rgb / max(reveal, 1e-5), saturate(accum.a));
    float4 output = float4(accum.rgb / (max(reveal, 1e-5) * (1 + (accum.a + reveal * 10) * float3(0.3, 0.9, 1.5))), accum.a);
    float alpha = output.a * fade;
	//output = float4(max(output.rgb*alpha, 0), alpha);
    output = float4(max(output.rgb * alpha * 0.5, 0), saturate(alpha * (0.5 + reveal * 1000) /**5*/));
    return output;
}

float3 RayDiff(float3 re, float3 dir, float dist, float size)
{
    float tx = (dir.x > 0.0 ? size + re.x : size - re.x) / abs(dir.x);
    float ty = (dir.y > 0.0 ? size + re.y : size - re.y) / abs(dir.y);
    float tz = (dir.z > 0.0 ? size + re.z : size - re.z) / abs(dir.z);
    float t = min(min(tx, ty), tz);
    float dt = (dist < t ? dist : t);
    return (dir * dt);
}

float4 GalaxyDiscColour(float3 pos)//glowCS, dustCS
{
    float mintemp = TempsRads.x; // 3000; //temp at galaxy center
    float maxtemp = TempsRads.y; // 25000; //temp at edge 
    float mintemprad = TempsRads.z; // 0.1; //radius where temp is min
    float maxtemprad = TempsRads.w; // 0.8; //radius where temp is max
    float trad = length(pos) / Dimensions.x;//GalaxySize.x
    float temp = mintemp;
    if (trad > maxtemprad)
    {
        temp = maxtemp;
    }
    else if (trad > mintemprad)
    {
        float rtemp = maxtemp - mintemp;
        float value = (trad - mintemprad);
        float factor = value * value / (maxtemprad - mintemprad);
        temp = mintemp + rtemp * (factor);
    }
    return float4(BlackBodyColour(temp), 1);
}




