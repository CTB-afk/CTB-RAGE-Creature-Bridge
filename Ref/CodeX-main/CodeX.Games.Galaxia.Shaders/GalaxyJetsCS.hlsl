#include "Galaxy.hlsli"


float3 JetParticlePosition(uint pid)
{
    float4 rnd = Hash41(pid);
    float4 rnd2 = Hash41(pid * 3 + 1);

    float2 warp1 = WarpFactors.xy; //pre-rotation warp vector
    float2 warp2 = WarpFactors.zw; //post-rotation warp vector
    float ecc = 0.7;
    float erad = sqrt(rnd.x + rnd.w / 16.0) + JetData1.x; //.JetInnerOffset; //jet inner offset
    float voff = erad * Dimensions.x * (((rnd.z + JetData2.x * 5) > 0.5) ? -1.0 : 1.0) * JetData1.y; //.JetLength; //jet length
    float theta = rnd.y * 6.283185307f; //angle around the loop
    float radsc = (erad + 0.2 * pow(erad, 6));
    float2 pxy = float2(cos(theta), sin(theta)) * radsc * Dimensions.x * JetData1.z; //.JetRadius; //jet radius
    float3 pos = float3(pxy.x, voff, pxy.y);

    float angl = saturate(erad) * JetData1.w; //.JetRotation;//jet rotation factor
    float3 gax = float3(0, 1, 0);
    gax.xz += erad * warp1;
    gax.xz += erad * angl * warp2;
	//float4 q = qaxang(gax, angl);
    float4 qi = qaxang(gax, -angl);
	//pos = mulvq(pos, q);
    pos.x *= ecc;

    pos = mulvq(pos, qi);

    pos += rnd2.xyz * voff * pow(erad, 5) * 0.04;

    return pos;
}


[numthreads(128, 1, 1)]
void main( uint3 dtid : SV_DispatchThreadID )
{
    uint pid = dtid.x; //gid.x * 128 + gtid.x;
    uint oid = CacheIndexJets + pid;

    float rnd = Hash11(pid);
    float4 rnd2 = Hash41(pid * 9.823);
    float size = GlowData.x * (rnd * rnd + 0.35) * 0.5; //GlowParticleSize

    float3 pos = JetParticlePosition(pid);


    float4 alpha = { 30, 30, 30, 0.01 }; //particle alpha

    float4 colour = float4(JetColour.rgb, 1) * alpha; // GalaxyDiscColour(pos)*alpha;


    colour += (rnd2 - 0.5) * float4(5, 5, 5, 0.02);

	//float hIIstart = 0.15;
	//if ((erad>hIIstart)&&(rnd2.w > 0.99))
	//{
	//    colour = float4(1, 0.1, 0.3, 0.1) * 0.2;
	//    size *= 0.3;
	//}

	//float efade = saturate(length(pos) / Dimensions.x);
	//colour *= saturate(1 - efade*efade); //fade out near edges

    float efade = saturate(0.5 * abs(pos.y) / Dimensions.x);
    colour *= saturate(1 - efade * efade * efade); //fade out near edges

    colour *= JetColour.a; // .JetDensity;

    Particle particle;
    particle.Orientation = float4(0, 0, 0, 1);
    particle.Position = pos;
    particle.Transform = 0;
    particle.Size = (float3) size;
    particle.Type = 1;
    particle.Colour = colour;

    ParticlesUAV[oid] = particle;
}