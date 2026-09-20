#include "Points.hlsli"

Texture2D<float> RevealTexture : register(t0);
SamplerState RevealSampler : register(s0);

float4 main(VS_OUTPUT input) : SV_TARGET
{
    float4 c = input.Colour;
    if (ShadingMode == 0)//emissive points shading
    {
        float shine = c.a;
        float fade = input.Params.x;
        if (fade <= 0) discard;

        if (UseReveal == 1)
        {
            float pdist = length(input.RelPos) * 1e-13; //tuned for galaxy/stars...
            float distblend = saturate((pdist - 20.0) / 20.0);
            float distblendi = 1.0 - distblend;
            float4 sspos = input.RawPos;
            float2 vtpos = sspos.xy * (1.0 / sspos.w);
            float2 smppos = (vtpos.xy * float2(1, -1) * 0.5 + 0.5) * RevealScaleOffset.xy + RevealScaleOffset.zw;
            float reveal = RevealTexture.SampleLevel(RevealSampler, smppos, 0);
            float rblend = saturate(1.0 / max(reveal, 1e-5));
            fade *= distblendi + (distblend * rblend);
            if (fade <= 0) discard;
        }

        float2 t = input.Texcoord * 2 - 1;
        float r = length(t);
        if (r > 1) discard;
        
        //base LDR value (used when HDR too sparkly)
        float vl = saturate(1 - pow(dot(t, t), shine * 0.5));
        float al = vl * fade;
        float4 cl = float4(c.rgb * al * 10, al);

		//HDR exponential (needs more work! - add "power", lum/dist in cpu?)
        float v = exp(-1000 * r * shine) * fade * shine;
        float a = saturate(pow(abs(1 - r), 10.0) * fade);
        float4 ch = float4((c.rgb /* *0.5+0.5*/) * (v + a), a);

		//if t is changing more than a threshold, avoid "sparkling" by fading to the LDR value
        float tdx = length(ddx(t));
        float lthresh = 0.3;
        float frange = 0.1;
        float b = 1 - saturate(saturate(tdx - lthresh) / frange);
        float exa = b * saturate(exp(al * 10) - 1);
        float4 colFinal = (cl + ch * exa) * al;
		
        c = float4(colFinal.rgb, 0);
    }
	
    return c;
}
