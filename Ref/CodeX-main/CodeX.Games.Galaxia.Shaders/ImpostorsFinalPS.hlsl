#include "Impostors.hlsli"

float4 main(GS_OUTPUT input) : SV_TARGET
{
    float4 output = ImpostorTexture.Sample(ImpostorSampler, input.Texcoord.xyz);
    float alpha = output.a * input.Texcoord.w;

    if (UseRevealTexture == 1)
    {
        float pdist = input.RawPosDist.w * 1e-14; //tuned for galaxy/stars...
        float distblend = saturate((pdist - 20.0) / 20.0);
        float distblendi = 1.0 - distblend;
        float3 sspos = input.RawPosDist.xyz;
        float2 vtpos = sspos.xy * (1.0 / sspos.z);
        float2 smppos = vtpos.xy * float2(1, -1) * 0.5 + 0.5;
        float rreveal = RevealTexture.SampleLevel(RevealSampler, smppos, 0);
        float rblend = saturate(1.0 / max(rreveal, 1e-5));
        alpha *= distblendi + (distblend * rblend);
    }

    return float4(max(output.rgb, 0), saturate(alpha));
    //return (float4)1;
}
