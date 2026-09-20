#include "Star.hlsli"


float4 StarGlow(float3 raydir, float3 camrel, float4 fovf, float shine, float fade, float4 colour, uniform bool candiscard)
{
    float3 dir = normalize(raydir);
    float3 cen = normalize(camrel);
    float dist = length(camrel);
    float arad = StarSizeAge.x /** fovf.x*/ / (dist * 2.0);//4.0

	//float d = 1.0 - dot(dir, cen);
	//float dr = d * 3.14159 * 2.0;//acos(d);// 
	//float test = min(arad, fovf.z); //needs to approach instead of hard limit
	//float rsq = dr / test;
	//float r = sqrt(rsq);
	//if(candiscard && (r>1.0)) discard;
	//r = saturate(r);
	////if(dr>Fovf.z) discard;

	float d = dot(dir, cen);
	if (candiscard && (d < -0.01)) discard;
	float ts, te;
	bool hit = RaySphereIntersect(-camrel, dir, StarSizeAge.x, ts, te);
	if (candiscard && !hit) discard;//return float4(1.0,0.1,0.1,1.0);
	float3 he = dir * te - camrel;
	float hr = PointRayDist(camrel, float3(0, 0, 0), dir);
	float sr = (d<0) ? dist : hr;
	float sb = saturate((d*0.5*dist / StarSizeAge.x));//blend out glow when nearby and looking away
	float r = sr / StarSizeAge.x;
	float rsq = r * r;
	if (candiscard && (r>1.0)) discard;
	r = saturate(r);



    float vl = saturate(1.0 - pow(saturate(rsq), shine*0.5));
	float al = vl * fade;
	float4 cl = float4(colour.rgb*al * 10, al);



    //HDR exponential (needs more work! - add "power", lum/dist in cpu?)
    float amp = min(arad / fovf.z, 100); //needs to approach instead of hard limit
    float v = exp(-1000.0*r*shine)*fade*shine * amp;
    float a = pow(1.0-r,10.0) * fade;
    float4 ch = float4(colour.rgb * (v + a), a);



	float exa = saturate(exp(al * 10) - 1);
	float4 colFinal = max((cl + ch * exa) *al * sb, 0);
	colFinal.a = saturate(colFinal.a);//al * exa);

	return colFinal;
}


float4 main(VS_OUTPUT input) : SV_TARGET
{
    float shine = PointData.z;
    float fade = input.Fade.x * FovFades.w;
    return StarGlow(input.RelPos, StarPosition.xyz, FovFades, shine, fade, StarColour, true);
    //return (float4)(fade * 0.01); //DEBUG
}

