#include "Galaxy.hlsli"


float3 GlowParticlePosition(uint pid)
{
    float4 rnd = Hash41(pid);
    float4 rnd2 = Hash41(pid * 3 + 1);

    float ecc = BarSpiral.y; //inverse ellipse eccentricity (circle scaling factor)
    float rot = SpiralData.x; //spiral rotation amount / "twistiness"
    float2 off = OffsetFactors.xy; //linear z offset for ellipses - asymmetry factor 
    float bar = BarSpiral.x; //bar size
    float2 warp1 = WarpFactors.xy; //pre-rotation warp vector
    float2 warp2 = WarpFactors.zw; //post-rotation warp vector

    float rz = rnd.z * 2 - 1;
    float erad = sqrt(GlowData.y * rnd.x); //GlowCurve// +GlowInnerRad;//size of the galactic ellipse
    float theta = rnd.y * 6.283185307f; //angle around the ellipse
    float height = rz * rz * rz * Dimensions.y * 0.1; //distance from the galactic plane

    float2 pxy = float2(cos(theta), sin(theta)) * Dimensions.x * erad;
    float3 pos = float3(pxy.x, height, pxy.y);
    float3 gax = float3(0, 1, 0);

    gax.xz += erad * warp1;

    float angl = max(erad - bar, 0) * rot; // +rnd2.x > 0.5 ? 2.5*erad : 0;


    float branchchance = SpiralData.y; // 0.3;
    float branchstart = SpiralData.z; // 0.1;
    float branchamt = SpiralData.w; // -3;
    angl += ((erad > branchstart) && (rnd2.x < branchchance)) ? branchamt * (erad - branchstart) : 0;



    gax.xz += erad * angl * warp2;

	//float4 q = qaxang(gax, angl);
    float4 qi = qaxang(gax, -angl);

	//pos = mulvq(pos, q);
    pos.x *= ecc;
    pos.xz += erad * Dimensions.x * off;
    pos = mulvq(pos, qi);

    return pos;
}


[numthreads(128, 1, 1)]
void main( uint3 dtid : SV_DispatchThreadID )
{
    uint pid = dtid.x; //gid.x * 128 + gtid.x;
    uint oid = CacheIndexGlow + pid;

    float rnd = Hash11(pid);
    float4 rnd2 = Hash41(pid * 9.823);
    float size = GlowData.x * (rnd * rnd + 0.35); //GlowParticleSize

    float3 pos = GlowParticlePosition(pid);


    float4 alpha = { 10, 10, 10, 0.01 }; //particle alpha

    float4 colour = GalaxyDiscColour(pos) * alpha;


    colour += (rnd2 - 0.5) * float4(3, 3, 3, 0.01);

	//float hIIstart = 0.15;
	//if ((erad>hIIstart)&&(rnd2.w > 0.99))
	//{
	//    colour = float4(1, 0.1, 0.3, 0.1) * 0.2;
	//    size *= 0.3;
	//}

    float efade = saturate(length(pos) / Dimensions.x);
    colour *= saturate(1 - efade * efade); //fade out near edges

    colour *= GlowData.z; //GlowDensity;

    Particle particle;
    particle.Orientation = float4(0, 0, 0, 1);
    particle.Position = pos;
    particle.Transform = 0;
    particle.Size = (float3)size;
    particle.Type = 1;
    particle.Colour = colour;

    ParticlesUAV[oid] = particle;
}