#include "Galaxy.hlsli"

PS_OUTPUT_MAIN main(VS_OUTPUT_MAIN input)
{
	//return (float4)1;
	//find ray start relative to galactic center (ray end is already in input)
    float3 dir = normalize(input.Direction);
    float dist = length(input.Direction);
    float3 re = input.RayEnd;
    float3 rd = RayDiff(re, dir, dist, Dimensions.x);
    float3 rs = re - rd;


	//find ray intersection points of aura ellipse
    float start, finish;
    bool aurahit = RayEllipseIntersect(rs, re, Dimensions.xyx, start, finish);
    if (!aurahit) discard; //no point going further if this ray doesn't hit

    float len = saturate(0.5 * (finish - start) / Dimensions.x);

    float4 c = AuraColour * len * len * 2; //square it to smooth the edges up

    bool bulgehit = RayEllipseIntersect(rs, re, Dimensions.zwz, start, finish);
    if (bulgehit)
    {
        float3 midp = rs + dir * (start + (finish - start) * 0.5); //midpoint of segment that intersects bulge
        float3 midi = midp / Dimensions.zwz; //make it proportional to the bulge
        float midl = length(midi); //bulge amount from midpoint to the center
        float ba = saturate(1.0 - midl); //we want 1 at galaxy center, 0 at bulge edge
        float4 bc = BulgeColour * ba * ba; // pow(ba, 2); //pow it to be brighter at center, dimmer at edge
        bc.rgb *= 5; //make it brighter
        bc.a *= 0.1;
        c += bc;
    }

    c.a = saturate(c.a * 2);
    c.rgb *= c.a;

    float w = BlendWeight(c, 1);

    PS_OUTPUT_MAIN o;
    o.Accum = float4(max(c.rgb * w, 0), c.a * c.a);
    o.Reveal = c.a * w;
    return o;
}

