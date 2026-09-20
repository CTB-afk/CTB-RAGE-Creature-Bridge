#include "Galaxy.hlsli"

PS_OUTPUT_MAIN main(VS_OUTPUT_MAIN input)
{
    float4 c = input.Colour0;
    float size = input.Data.x;

    float3 dir = normalize(input.Direction);
    float dist = length(input.Direction);

    float3 norm = normalize(input.Normal);
    float normdp = dot(norm, dir);
    float normblend = saturate(pow(abs(normdp * 1.5), 2) * 1.05 - 0.05);
    if (normblend<=0) discard;

    float3 hpos = input.RayEnd;
    float3 hrel = hpos - CamPos.xyz;
    float hrlen = length(hrel);
    float distblend = saturate(hrlen / (size * 0.25));
    if (distblend<=0) discard;

    float2 edgefacs = pow(input.Texcoord0.xy * 2 - 1, 2);
    float edgeblend = pow(edgefacs.x + edgefacs.y, 2);

    float4 rnd = float4(input.Data.yzw, 1);
    float txs = (0.1 + rnd.y * 0.3);
    float2 txc = input.Texcoord0.xy * txs + (1 - txs) * rnd.z;
    float tx1 = DustTexture.Sample(DustTextureSS, txc).r;
    //float4 tx2 = NoiseTexture1.Sample(NoiseSampler, txc * (2.1 * (rnd.x + 0.01)) + rnd.y);
    //float tx3 = tx2[((uint) (rnd.z * 123)) % 4];
    
    float densfac = 0.2 + rnd.x * 0.5; //0.7;//master density control
    //float density = ((tx1 * 2.0 - 1.5) + (tx3 * 1.5)) * (rnd.w * 0.5 + 0.5) * 0.25;
    float density = tx1 * (rnd.w * 0.5 + 0.5) * densfac - edgeblend;
    if (density<=0) discard;
    
    c.a *= density * normblend * distblend;
    c.a = saturate(c.a);
    c.rgb *= c.a;

    float llen = hrlen - CamPos.w + Dimensions.x;
    float w = BlendWeight(c, 0.25 * llen / Dimensions.x);

    PS_OUTPUT_MAIN output;
    output.Accum = float4(max(c.rgb * w, 0), c.a);
    output.Reveal = c.a * w;
    return output;
}

