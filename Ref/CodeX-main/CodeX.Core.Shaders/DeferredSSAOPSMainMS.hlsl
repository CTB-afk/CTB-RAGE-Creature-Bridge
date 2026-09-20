#include "DeferredSSAO.hlsli"

Texture2D<float> DepthTex : register(t0);
Texture2DMS<float4> NormalTex : register(t1);
Texture2D<float> HiZTex : register(t2);
SamplerState SSLinear : register(s0);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    uint3 ssloc = uint3(input.Pos.xy, 0) * Downscale;
    float depth = DepthTex.Load(ssloc).r;
    float3 normal = mul(normalize(NormalTex.Load(ssloc.xy, 0).xyz * 2 - 1), (float3x3) View);
    float4 spos = float4(input.Screen.xy, depth, 1);
    float4 cpos = mul(spos, ViewProjInv);
    float3 camrel = cpos.xyz / cpos.w;
    uint2 noipos = ssloc.xy % 3;
    uint noiloc = noipos.y * 3 + noipos.x;
    float3 noival = Noise[noiloc].xyz;
    float3 tangent = normalize(noival - normal * dot(noival, normal)); //gram-schmidt
    float3 bitangent = cross(normal, tangent);
    float3x3 basis = float3x3(tangent, bitangent, normal);
    float occl = 0;
    for (int i = 0; i < SampleCount; i++)
    {
        float3 sv = Samples[i].xyz * SampleRadius;
        float3 smp = mul(sv, basis) + camrel;
        float4 ssp = mul(float4(smp, 1), ViewProj);
        float3 ssx = (ssp.xyz / ssp.w);
        float sz = HiZTex.SampleLevel(SSLinear, ssx.xy * float2(0.5, -0.5) + 0.5, 0);
        float distcheck = abs(length(sv) / sz) > TexelSize.z ? 1.0 : 0.0;
        float rangecheck = abs(camrel.z - sz) < SampleRadius * 2 ? 1.0 : 0.0;
        occl += ((sz >= smp.z) ? 1.0 : 0.0) * rangecheck * distcheck;
    }
    occl *= SampleMult;
    
    return float4(saturate(occl * Strength), 1.0f, 1.0f, 1.0f);
}

