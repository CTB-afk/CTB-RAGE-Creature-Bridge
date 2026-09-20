#include "Galaxy.hlsli"


float3 DustParticlePosition(uint pid, uint hiibranch, out float direction)
{
    float4 rnd = Hash41((pid * 10.1234));
    float rndsm = rnd.w / 16; // RandFloat((uint)(pid*7.892)) / 16.0;// rnd.w / 16;// 256;

	//float3 pos = (rnd.xyz*2-1) * float3(0.6,0.01,0.6) * Dimensions.xyx;

    float ecc = BarSpiral.y; //inverse ellipse eccentricity (circle scaling factor)
    float rot = SpiralData.x; //spiral rotation amount / "twistiness"
    float2 off = OffsetFactors.xy; //linear z offset for ellipses - asymmetry factor 
    float bar = BarSpiral.x; //bar size
    float2 warp1 = WarpFactors.xy; //pre-rotation warp vector
    float2 warp2 = WarpFactors.zw; //post-rotation warp vector

    float rz = (rnd.z + rndsm) * 2 - 1;
	//float erad = sqrt(rnd.x + rndsm)+DustData1.y;//.DustInnerRad; //size of the galactic ellipse
    float erad = sqrt(DustData1.z * (rnd.x + rndsm)) + DustData1.y; //DustCurve//DustInnerRad;//size of the galactic ellipse
	//float theta = ((rnd.y>0.5?1:0))*3.14159265358f - 1.0f/rot;
	//float theta = (rnd.y+rndsm) * 6.283185307f; //angle around the ellipse
    float ry = rnd.y + rndsm * 3;
    float toff = saturate(((ry > 0.5) ? ry - 0.5 : ry) * 2.0 + rndsm / erad);
    float theta = (((ry > 0.5) ? 1 : 0) - toff * toff * toff * toff) * 3.14159265358f + rz * 0.1;
    float height = rz * rz * rz * rz * Dimensions.y * 0.05; //distance from the galactic plane


    if (hiibranch == 7)//(pid==456)//
    {
		//theta = 0;
        theta = ((rnd.y > 0.5 ? 1 : 0)) * 3.14159265358f + rndsm; // -1.0f / rot;
		//erad += DustData1.y;//.DustInnerRad;
		//erad *= 1.2;
    }


    float2 pxy = float2(cos(theta), sin(theta)) * Dimensions.x * erad;
    float3 pos = float3(pxy.x, height, pxy.y);
    float3 gax = float3(0, 1, 0);

    gax.xz += erad * warp1;


	//float rotfac = pow(/*saturate*/(1 / erad), 4)*0.5+0.5;
    float angl = max(erad - bar, 0) * rot /**rotfac*/ + DustData2.x; //.DustOffset;// +rnd2.x > 0.5 ? 2.5*erad : 0;



    float branchchance = SpiralData.y; // 0.3;
    float branchstart = SpiralData.z; // 0.1;
    float branchamt = SpiralData.w; // -3;
    angl += ((erad > branchstart) && (rnd.w < branchchance)) ? branchamt * (erad - branchstart) : 0;



    gax.xz += erad * angl * warp2;

	//float4 q = qaxang(gax, angl);
    float4 qi = qaxang(normalize(gax), -angl);

	//pos = mulvq(pos, q);
    pos.x *= ecc;
    pos.xz += erad * Dimensions.x * off;
    pos = mulvq(pos, qi);

	//float barval = (erad / bar);// ? 0 : 1;// saturate(erad - bar);// length(pos) / bar;
	//float orifac = saturate(1 - barval*barval*barval);// *(1 - saturate(erad - bar));// *saturate(1 - angl * 6);
    float dirvar1 = -theta + 1.571; // 0.995;// -1.571;// angl;// +theta;// ;
    float dirvar2 = atan2(pos.x, pos.z) + 0.3; // +1.5*orifac;// *rot;// (angl - theta);// 
    direction = dirvar2;

    return pos;
}


[numthreads(128, 1, 1)]
void main( uint3 dtid : SV_DispatchThreadID )
{
    uint pid = dtid.x; //gid.x * 128 + gtid.x;
    uint oid = CacheIndexDust + pid;

    float rnd = Hash11(pid);
    float4 rnd2 = Hash41(pid + 5);
    float4 rnd3 = Hash41(pid * 137);
    float size = (rnd * 0.8 + 0.2); //*DustData1.x; //DustParticleSize
    float direction;


    uint hiimod = (uint) (saturate(1.2 - DustData1.w) * 200); //456//.DustDensity  
    uint hiibranch = (pid % hiimod);



    float3 pos = DustParticlePosition(pid, hiibranch, direction);

	//determine transformation to use: 0=1x scaling, 65535=3x scaling (stretch)
	//uint xfi = (pid % 255) + (((uint)(65535 * SpiralData.x*0.3)) & 65535);// +65000;
    uint xfi = (100 * (pid % 255) + ((uint) (65535 * SpiralData.x * 0.3))) & 65535; // +65000;


    float alpha = 0.1; // 0.02; //particle alpha
    float4 dc = DustColour * (rnd2 * 0.1 + 0.5); // *0.2;
	
    if (hiibranch == 7)//(pid==456)//
    {
        dc = float4(56, 3.6, 20, 0.01) * (rnd2 + 1.5); //H-II region...
		//alpha *= 1.75;
		//size *= 2;
        xfi = 10 * pid % 255; //use low stretching factor for H-II region
    }

    float darkness = (1 + rnd2.w * 4) * DustData1.w; //.DustDensity; // 1 (bright dust) -> 10+ (really dark)
    float4 crgb = 0.8 + rnd2 * 0.4; //randomize colours a bit
    crgb.rgb += GalaxyDiscColour(pos * 0.3).rgb * 0.25; //add temperature colour small amount

    float poslength = length(pos) / Dimensions.x;
    float cdist = 1.07 - saturate(poslength * 0.9); //brightness falloff from center
    crgb.rgb *= cdist * cdist;

    crgb.rgb *= 25; //get colour into the right range

    float4 colour = dc * float4(crgb.rgb, crgb.a * darkness) * alpha;
	//float4 colour = float4(-1,-1.3,-1.8,8)*alpha;

	//colour += float4(1, 1, 2, 1)*0.01;


    float efade = saturate(poslength);
    colour *= saturate(1 - efade * efade); //fade out near edges

    colour *= DustData1.w; //.DustDensity;

	//colour.rgb = -colour.rgb;


    float3 gax = float3(rnd3.x * 0.3 - 0.15, 1, rnd3.y * 0.3 - 0.15);
    float4 ori = qaxang(normalize(gax), direction); //float4(0, 0, 0, 1);// qrand(rnd3);



    size *= (poslength * 0.6) + 0.4;


    Particle particle;
    particle.Orientation = ori;
    particle.Position = pos;
    particle.Transform = xfi;
    particle.Size = (float3)size;
    particle.Type = 1;
    particle.Colour = colour;

    ParticlesUAV[oid] = particle;
}