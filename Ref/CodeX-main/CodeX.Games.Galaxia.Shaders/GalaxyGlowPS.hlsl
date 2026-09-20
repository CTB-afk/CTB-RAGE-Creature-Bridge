#include "Galaxy.hlsli"

PS_OUTPUT_MAIN main(VS_OUTPUT_MAIN input)
{
	float4 c = input.Colour0;
	float size = input.Data.x;

	float3 dir = normalize(input.Direction);
	float dist = length(input.Direction);
	float3 re = input.RayEnd;
	float3 rd = RayDiff(re, dir, dist, size);
	float3 rs = re - rd;

	float hts = 0;
	float hte = 0;
	bool hit = RaySphereIntersect(rs, dir, size, hts, hte);
	if (!hit) discard; //didn't hit the sphere!

	float rlen = hte - hts;
	float rlenn = 0.5 * rlen / size;

	//scale by the square of the relative ray length to approximate
	//the light density integral over the ray through the sphere
	c *= saturate(rlenn*rlenn*rlenn);

	c.a = saturate(c.a*0.3);// *rlenn);

	//c.rgb *= 10;
	c.rgb *= 0.1;
	c.rgb *= c.a;// *0.25;


	float3 ars = input.RelPos - rd; //first hit in galaxy coords
	float3 hpos = ars + dir * hts; //particle first ray hit in galaxy coords
	float3 hrel = hpos - CamPos.xyz;
	float hrlen = length(hrel);

	float llen = hrlen /*+ rlen * 1*/ -CamPos.w + Dimensions.x;
	//float llen = hrlen + rlen * 1 - max(CamPos.w + GalaxySize.x,0);
	float w = BlendWeight(c, 0.25*llen / Dimensions.x);



    PS_OUTPUT_MAIN output;
	output.Accum = float4(max(c.rgb*w, 0), c.a/* * w*/);
	output.Reveal = c.a * w;
	return output;
}

