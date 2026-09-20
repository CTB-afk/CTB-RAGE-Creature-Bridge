#include "Star.hlsli"

float4 main(VS_OUTPUT input) : SV_TARGET
{
	float3 ss = (float3)StarStellarRadii.x;
	float3 dir = normalize(input.Direction);
	float3 re = input.RayEnd;
	float3 rs;
	float tx = (dir.x>0.0 ? ss.x + re.x : ss.x - re.x) / abs(dir.x);
	float ty = (dir.y>0.0 ? ss.y + re.y : ss.y - re.y) / abs(dir.y);
	float tz = (dir.z>0.0 ? ss.x + re.z : ss.x - re.z) / abs(dir.z);
	float t = min(min(tx, ty), tz);
	float dist = length(input.RelPos);
	t = (dist<t ? dist : t);
	rs = re - (dir * t);

	float start, finish;
	bool aurahit = RayEllipseIntersect(rs, re, ss, start, finish);
	if (!aurahit) discard;// return float4((float3)0, 0); //discard;

	float3 coord = normalize((rs + (dir * start)) / ss.x);
	////return float4(saturate(coord*10000), 1);

    float noise = saturate(IQNoise3DFBM(coord*4, 5, 2.23468, 0.53, NoiseTex2, NoiseSmp2) * 1.67 - 0.3);

    float fval = noise * (1.0 + 200 * FovFades.w);
	
	return float4(StarColour.rgb * fval, 1.0);
}