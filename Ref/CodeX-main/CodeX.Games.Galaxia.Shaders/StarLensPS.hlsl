#include "Star.hlsli"



float4 SampleBackground(float3 dir)
{
    return BGTexture.SampleLevel(BGSampler, dir * float3(1, 1, -1), 0);
}

float4 SampleAccretion(float2 dtcn)
{
    float4 res = 0;

    float anim1 = AnimationTime.x;//*ir * 0.001;
    float spiral = AccretionVars1.x; //0.15; //twist amount
    float spiralrange = AccretionVars1.y; //0.7; //twist radius multiplier
    float rmult = AccretionVars1.z; //0.6; //number of primary texture repeats per radius, V axis
    float alphamult = AccretionVars1.w; //20; //range 0 to 50? : output alpha multiplier
    float2 sv3 = AccretionVars2.xy; //float2(5, 5); //UV multiplier for noise layer 3
    float2 sv4 = AccretionVars2.zw; //float2(17, 50);//UV multiplier for noise layer 4
    float s1add = AccretionVars3.x; //0.1; // 0.2; // range -0.1 to 0.5+ : minimum density value, negative value makes holes in the disk
    float s1mult = AccretionVars3.y; //0.5; // range 0 to 1 : overall base density of accretion disk
    float s3mult = AccretionVars3.z; //0.5; // range 0 to 1 : amount of mid detail texture
    float s4mult = AccretionVars3.w; //0.25;// range 0 to 0.5 : amount of high detail texture

    float a1 = atan2(dtcn.y, dtcn.x) * -0.15915494309; // 1/tau -> range -0.5 to +0.5
    float a2 = atan2(dtcn.x, dtcn.y) * 0.15915494309 - 0.25;
    float r = length(dtcn);
    float r2 = r * r;
    float r3 = r * r2;

    float blend1 = saturate((abs(a1) -0.49) * 100);
    float blend2 = 1 - blend1;
    
    float ir = spiral / (r * spiralrange);
    float s1 = a1 + ir;
    float s2 = a2 + ir;

    float2 uv1 = float2(s1 + anim1, r3 * rmult + anim1);
    float2 uv2 = float2(s2 + anim1, r3 * rmult + anim1);


    float4 n1 = 0, n2 = 0, n3 = 0, n4 = 0;
    n1 += NoiseTex1.Sample(NoiseSmp1, uv1) * blend2;
    n1 += NoiseTex1.Sample(NoiseSmp1, uv2) * blend1;
    n2 += (NoiseTex2.Sample(NoiseSmp2, uv1) * 0.5 + 0.5) * blend2;
    n2 += (NoiseTex2.Sample(NoiseSmp2, uv2) * 0.5 + 0.5) * blend1;
    n3 += NoiseTex1.Sample(NoiseSmp1, uv1 * sv3) * blend2;
    n3 += NoiseTex1.Sample(NoiseSmp1, uv2 * sv3) * blend1;
    n4 += NoiseTex1.Sample(NoiseSmp1, uv1 * sv4) * blend2;
    n4 += NoiseTex1.Sample(NoiseSmp1, uv2 * sv4) * blend1;

    res = saturate(((n1 + s1add) * s1mult * n2) * (n3 * s3mult + (1-s3mult)) * (n4 * s4mult + (1-s4mult)));


    return float4(max(res.rgb, 0), res.a * alphamult);
}

float4 SampleAccretion(float3 pos, float3 dir, float accretionrad)
{
    float3 accrnorm = float3(0, 1, 0);
    float denom = dot(dir, accrnorm);
    float4 res = 0;
    if (abs(denom) > 1e-6)
    {
        float t = dot(-pos, accrnorm) / denom;
        if (t >= 0)
        {
            float2 dtc = (pos + dir * t).xz;
            float dtcr = length(dtc);
            if (dtcr < accretionrad)
            {
                float2 dtcn = dtc / accretionrad;

                res = SampleAccretion(dtcn);
            }
        }
    }
    return res;
}

float4 SampleAccretionFront(float3 pos, float3 dir, float accretionrad, float ehorizon)
{
    float3 accrnorm = float3(0, 1, 0);
    float denom = dot(dir, accrnorm);
    float4 res = 0;
    if (abs(denom) > 1e-6)
    {
        float t = dot(-pos, accrnorm) / denom;
        if (t >= 0)
        {
            float2 dtc = (pos + dir * t).xz;
            float dtcr = length(dtc);
            float ar2 = accretionrad;

            if (dtcr < ar2)
            {
                float2 dtcn = dtc / ar2;

                res = SampleAccretion(dtcn);

                float ehmin = ehorizon * 2.34;
                float ehmax = ehorizon * 2.48;

                if (dtcr < ehmax)
                {
                    float blend = ((dtcr - ehmin) / (ehmax - ehmin));

                    res *= saturate(blend);
                }
            }
        }
    }
    return res;
}

float4 LensFunc(float3 camrel, float3 dir, float4 glow)
{
    float3 camdir = normalize(camrel);


    //find the new ray direction based on the gravitational lens.
    //https://en.wikipedia.org/wiki/Gravitational_lensing_formalism
    //first find the impact parameter - perp dist from ray to sphere
    float impact = PointRayDist(camrel, 0, dir);
    float ehorizon = StarStellarRadii.y;
    float photonsphere = ehorizon * 1.5;

    float deflscale = 1.0; //allow scaling of the deflection for aesthetic purposes...
    float brightness = 1.0;
    float camdirdot = dot(camdir, dir);
    if (camdirdot < 0) //looking away, the impact parameter shouldn't be less than the distance...
    {
        impact = length(camrel);
        deflscale = pow(saturate((camdirdot + 1)), 0.25);
        brightness += max((1 - deflscale) * saturate(1 - (impact / photonsphere)), 0) * 10;
    }


    //if (impact < ehorizon) return float4(0, 0, 0, 1);
    float ehorizonblend = 1; // saturate((impact - ehorizon)*3e-12);
    //float mass = Star.Mass; //real mass is this * 1e20, it's been scaled down to fit in a float!
    ////real 2*G/(c*c) is 1.4851e-27, but is is shifted here to offset the mass 1e-20
    //const float twoGoc2 = 1.4851830972212667411608900705186e-7;// 2.0 * 6.67408e-11 / (299792458.0*299792458.0);
    //float deflection = 2.0 * (twoGoc2 * mass) / impact; //(from the lens equation)
    float deflection = 2.0 * StarStellarRadii.y / impact; //(from the lens equation)

    //reduce deflection slightly so that the edges blend better...
    deflection = max(deflection - 0.02, 0); //not ideal, better to reduce deflection only near the edges...

    deflection *= deflscale; //for aesthetic purposes

    float deflmax = 3.141592653589793 * 0.25;

    //trying to get the correct angle where the ray would enter the event horizon
    //deflmax -= min(asin(ehorizon / impact), deflmax);

    if (deflection > deflmax)
    {
        ehorizonblend = saturate(1 + (deflmax - deflection) * 20);
        //deflection = deflmax;
    }


    float3 axis = normalize(cross(dir, camdir));
    float4 qdef = qaxang(axis, deflection);
    float3 ddir = mulvq(dir, qdef);


    float4 result = SampleBackground(ddir);
    //result += glow;
    //result.rgb *= (1 - glow.a);
    result.rgb += glow.rgb;


    //blend contribution from accretion disc 

    float accretionrad = StarAccretionSize.x; // ehorizon * 100; //todo!

    //need to find the ray path to where y==0
    //this is just a wild approximation for the back half (i.e. behind the shadow)
    float3 impactdir = normalize(cross(dir, axis));
    float3 impactpos = impactdir * impact; //point closest to the center
    
    float3 impactreldir = (impactpos + camrel);
    float impactreldot = dot(impactreldir, dir);
    if (impactreldot < 0.0)
    {
        impactpos = -camrel; //don't let the impact pos go behind the camera...
    }

    impactpos = mulvq(impactpos, StarOrientationInv);
    float3 defldir = mulvq(ddir, StarOrientationInv);

    float4 accr = SampleAccretion(impactpos, defldir, accretionrad);

    result.rgb *= (1.0 - accr.a);
    result.rgb += accr.rgb;
    
    result.rgb *= ehorizonblend * brightness; //apply the shadow
    result.a = 1.0;


    float3 campos = mulvq(-camrel, StarOrientationInv);
    if ((campos.y > 0) != (impactpos.y > 0))
    {
        //intersects wit the plane before the impact point... 
        //result.rgb += 2;

        float impactdist = length(impactpos - campos);
        float defl2 = 0; //deflection * saturate(abs(impactpos.y)); //2.0 * StarStellarRadii.y / impactdist;

        //float deflblend = -0.25;// 1 - saturate(impactpos.y / ehorizon);// (impactpos.y - campos.y));

        float3 raydir = -dir;

        float4 rqdef = qaxang(axis, defl2); // ection*deflblend);
        float3 draydir = mulvq(raydir, rqdef);


        draydir = mulvq(draydir, StarOrientationInv);

        accr = SampleAccretionFront(impactpos, draydir, accretionrad, ehorizon);

        result.rgb *= (1.0 - accr.a);
        result.rgb += accr.rgb;

    }

    return result;
}



void DeflectionStep(float3 i0, float3 i1, float h2, out float3 o0, out float3 o1)
{
    o0 = i1;
    o1 = -1.5 * h2 * i0 / pow(dot(i0, i0), 2.5);
}


float4 LensFunc2(float3 camrel, float3 dir)//, float4 glow)
{

    //adapted from 
    //https://rantonels.github.io/starless/
    //https://github.com/rantonels/starless/blob/master/tracer.py
    //TODO: improve sampling location of accretion disk to reduce artifacts

    float accretionrad = StarAccretionSize.x / StarStellarRadii.y;
    float accretionrad2 = accretionrad * accretionrad;
    float accretioninnerrad = StarAccretionSize.y; //3.1; // 3+ : in schwarzchild radius units
    float4 accretionval = 0;
    float accretionbright = AccretionVars4.x; //10; // 0-10+ : main accretion intensity multiplier
    float accretioninnerblend = AccretionVars4.y; //5; //blend factor for inner radius blend
    float accretionouterblend = AccretionVars4.z; //4; //blend factor power for outer radius blend

    float3 start = -camrel / StarStellarRadii.y; //scale the ray starting point into schwarzchild radius units
    float startdist = length(start);
    float raylength = max(startdist * 2, max(accretionrad, 30) * 4); //should be long enough?
    float numsteps = 64;
    float stepsizeo1 = raylength / numsteps;
    float stepsizeo2 = stepsizeo1 * 0.5;
    float stepsizeo6 = stepsizeo1 / 6.0;
    float3 bhdir = normalize(camrel);

    float camdirdot = dot(bhdir, dir);
    float impact = (camdirdot < 0.5) ? 1000 : PointRayDist(0, start, dir); //looking away, the impact parameter shouldn't be less than the distance...

    float ehblend = 1; //(startdist > 10) ? saturate((impact - 2.5) * 10) : 1; //blending due to event horizon

    float3 hvec = cross(start, dir);
    float h2 = dot(hvec, hvec);
    float3 pos = start;
    float3 vel = dir;
    float rv = dot(pos, vel);
    float r2 = dot(pos, pos);

    uint accrcount = 0;
    float2 accruv1 = 0;
    float2 accruv2 = 0;
    float2 accruv3 = 0;
    float4 accrfac1 = 0;
    float4 accrfac2 = 0;
    float4 accrfac3 = 0;

    [loop]
    for (float i = 0; i < numsteps; i++)
    {
        float stepmult = min(sqrt(r2) * 0.05, 1);
        float sso1 = stepsizeo1 * stepmult;
        float sso2 = stepsizeo2 * stepmult;
        float sso6 = stepsizeo6 * stepmult;

        float3 k1p, k2p, k3p, k4p;
        float3 k1v, k2v, k3v, k4v;
        DeflectionStep(pos, vel, h2, k1p, k1v);
        DeflectionStep(pos + k1p*sso2, vel + k1v*sso2, h2, k2p, k2v);
        DeflectionStep(pos + k2p*sso2, vel + k2v*sso2, h2, k3p, k3v);
        DeflectionStep(pos + k3p*sso1, vel + k3v*sso1, h2, k4p, k4v);
        float3 dp = sso6 * (k1p + 2*k2p + 2*k3p + k4p);//change in position
        float3 dv = sso6 * (k1v + 2*k2v + 2*k3v + k4v);//change in velocity
        float3 pos0 = pos;
        float3 vel0 = vel;
        pos += dp;
        vel += dv;

        rv = dot(pos, vel);
        r2 = dot(pos, pos);
        ehblend = min(ehblend, (rv<0.0)? saturate((r2 - 1)*1):1);

        if (sign(pos.y) != sign(pos0.y)) //crossed 0 - intersected accretion disk...
        {
            float lambda = pos.y / dp.y;
            float3 colpoint = pos - lambda * dp;//TODO! improve accuracy of the collision point....
            float2 colpointn = colpoint.xz / accretionrad;

            float ro2 = dot(colpointn, colpointn);
            if(ro2<=1)
            {
                float ri2 = dot(colpoint.xz, colpoint.xz);
                float ri = sqrt(ri2);
                float3 colpointdir = normalize(colpoint);
                float3 stepdir = normalize(lerp(vel, vel0, lambda));

                float iblend = saturate((ri2 - accretioninnerrad) * accretioninnerblend);
                float oblend = saturate(pow(max(1 - ro2, 0), accretionouterblend));

                float avelsca = pow(max(ri - 1, 0.1), -0.5);
                float3 aveldir = cross(colpointdir, float3(0, 1, 0));
                float3 avel = aveldir * avelsca;
                float gamma = pow(max(1 - avelsca, 0.01), -0.5);
                float opzdopp = gamma * (1 + dot(avel, stepdir));
                float opzgrav = pow(1 - (1 / max(ri, 1)), -0.5);
                float opztot = 1 / max(opzdopp * opzgrav, 0.1);//colour temperature shift due to doppler effects

                float disktemp = exp(10.1 - (0.375 * log(ri2))); //10 ~= 9.2103 + 0.823959216501 # 3/4 log(3)
                float dopptemp = disktemp * opztot;
                float4 doppcol = float4(BlackBodyColour(dopptemp), 1);

                float intens = accretionbright / (exp(3000 / max(dopptemp, 1)) - 1); //was 30000
                float4 aintens = float4(intens, intens, intens, 1);
                float4 accrfac = doppcol*aintens*(ehblend*iblend*oblend);

                if (accrcount == 0)
                {
                    accruv1 = colpointn;
                    accrfac1 = accrfac;
                }
                else if (accrcount == 1)
                {
                    accruv2 = colpointn;
                    accrfac2 = accrfac;
                }
                else if (accrcount == 2)
                {
                    accruv3 = colpointn;
                    accrfac3 = accrfac;
                }
                accrcount++;
            }

        }
    }

    float4 accr;
    if (accrcount > 0)
    {
        accr = SampleAccretion(accruv1)*accrfac1;
        accretionval += accr * (saturate(1 - accretionval.a));
    }
    if (accrcount > 1)
    {
        accr = SampleAccretion(accruv2)*accrfac2;
        accretionval += accr * (saturate(1 - accretionval.a));
    }
    if (accrcount > 2)
    {
        accr = SampleAccretion(accruv3)*accrfac3;
        accretionval += accr * (saturate(1 - accretionval.a));
    }


    float3 ddir = normalize(vel);
    float4 result = SampleBackground(ddir);
    result.rgb *= ehblend;
    //result.rgb += glow.rgb;
    result.rgb *= saturate(1 - accretionval.a);
    result.rgb += accretionval.rgb; //*0.001;
    result.a = 1;

    return result;
}



float4 main(VS_OUTPUT input) : SV_TARGET
{
    float3 ss = (float3) min(StarStellarRadii.y * 8000, 1e16);
    float3 dir = normalize(input.Direction);
    float3 re = input.RayEnd;
    float3 rs;
    float tx = (dir.x > 0.0 ? ss.x + re.x : ss.x - re.x) / abs(dir.x);
    float ty = (dir.y > 0.0 ? ss.y + re.y : ss.y - re.y) / abs(dir.y);
    float tz = (dir.z > 0.0 ? ss.x + re.z : ss.x - re.z) / abs(dir.z);
    float t = min(min(tx, ty), tz);
    float dist = length(input.RelPos);
    t = (dist < t ? dist : t);
    rs = re - (dir * t);


    float shine = PointData.z;
    float fade = 1.0f;
    //float4 glow = StarGlow(input.RelPos, StarPosition.xyz * 0.0001, Fovf, shine, fade, PointColour, false);


    //float4 result = (float4)0;

    float start, finish;
    bool hit = RayEllipseIntersect(rs, re, ss, start, finish);
    if (!hit)
    {
        return (float4)0; // float4((float3) 0, 0); //discard;
    }

    dir = normalize(input.RelPos);

    float3 camrel = StarPosition.xyz;

    //float4 result = LensFunc(camrel, dir, 0);
    float4 result = LensFunc2(camrel, dir);
    //result = result * 0.0001 + LensFunc2(camrel, dir, glow);


    
    return result;
}