#include "Ring.hlsli"

float4 main(VS_OUTPUT input) : SV_TARGET
{
	float InnerRad = RingRadiiDensity.x;
	float OuterRad = RingRadiiDensity.y;

	float2 rp = input.RingPos.xz;
    float rad = length(rp);
    if ((rad < InnerRad) || (rad > OuterRad)) discard;
    
    float3 viewdir = normalize(input.CamRel);
    float viewdist = length(input.CamRel);
    
    uint imax = min(RingShadowCount, 32); //max number of local planets
    float pht;
    bool phit;
    if (RingRenderPass == 0)
    {
        //on the first pass, make sure not to render rings where the second pass will.
        //otherwise, artifacts at the edge of the atmosphere will be visible...
        for (uint i = 0; i < imax; i++)
        {
            RingShadowCaster planet = RingShadows[i]; //not actually shadows.. but same struct
            phit = RaySphereIntersect(planet.Position, viewdir, planet.OuterRadius, pht);
            if (phit && (pht > viewdist))
            {
                discard;
            }
        }
    }
    else
    {
        RingShadowCaster planet = RingShadows[RingPlanetID]; //not actually shadows.. but same struct
        phit = RaySphereIntersect(planet.Position, viewdir, planet.OuterRadius, pht);
        if (!phit || (pht < viewdist))
        {
            discard;
        }
    }


	//float cullSize = RingCamPosCullSize.w;
	//float2 acrp = abs(rp - RingCamPosCullSize.xz);
	//if ((acrp.x < cullSize) && (acrp.y < cullSize))
	//{
	//	discard; //cull areas that are within the interior render box
	//}

    
	float4 ringcoldens = RingColourDensity(rad, input.RingPos);
	float4 ringlight = RingLighting(input.CamRel, viewdir, ringcoldens, true);


	return ringlight;
}
