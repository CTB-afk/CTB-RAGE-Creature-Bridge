#include "Star.hlsli"

VS_OUTPUT main(VS_INPUT_PNT input)
{
    float3 fpos = input.Position.xyz * StarSizeAge.x;
    float3 cpos = mulvq(fpos, StarOrientation) + StarPosition.xyz; // : fpos + StarPosition.xyz;
    VS_OUTPUT output;
    output.Position = mul(float4(cpos, 1.0), ViewProj);
    output.Position.xy += (OutputScaleAndOffset.zw * output.Position.w);
    output.Position.xy *= OutputScaleAndOffset.xy;
    output.Position.z = 0; // 1.0 - (1.0 / output.Position.z);
    output.Texcoord0 = input.Texcoord0;
    output.Direction = mulvq(cpos, StarOrientationInv); // : cpos;
	output.RayEnd = fpos;
    output.RelPos = cpos;

    float2 fade = float2(1.0, 1.0);
    if (UseRevealTexture == 1)
    {
        float pdist = length(StarPosition.xyz) * 1e-13; //tuned for galaxy/stars...
        float distblend = saturate((pdist - 20.0) / 20.0);
        float distblendi = 1.0 - distblend;
        float4 sscenpos = mul(float4(StarPosition.xyz, 1.0), ViewProj);
        sscenpos.xy += (OutputScaleAndOffset.zw * sscenpos.w);
        sscenpos.xy *= OutputScaleAndOffset.xy;
        float2 vtpos = sscenpos.xy * (1.0 / sscenpos.w);
        float2 smppos = (vtpos.xy * float2(1, -1) * 0.5 + 0.5) * RevealScaleOffset.xy + RevealScaleOffset.zw;
        float reveal = RevealTexture.SampleLevel(RevealSampler, smppos, 0);
        float rblend = saturate(1.0 / max(reveal, 1e-5));
        fade.x = distblendi + (distblend * rblend);
    }

    output.Fade = fade;
    return output;
}

