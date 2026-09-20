






/* From https://www.shadertoy.com/view/4djSRW */
// Hash without Sine
// Creative Commons Attribution-ShareAlike 4.0 International Public License
// Created by David Hoskins.
float Hash11(float p)//  1 out, 1 in...
{
    p = frac(p * .1031);
    p *= p + 33.33;
    return frac((p + p) * p);
}
float Hash12(float2 p)//  1 out, 2 in...
{
    float3 p3 = frac(float3(p.xyx) * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float Hash13(float3 p3)//  1 out, 3 in...
{
    p3 = frac(p3 * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float2 Hash21(float p)//  2 out, 1 in...
{
    float3 p3 = frac(float3(p, p, p) * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}
float2 Hash22(float2 p)//  2 out, 2 in...
{
    float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}
float2 Hash23(float3 p3)//  2 out, 3 in...
{
    p3 = frac(p3 * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}
float3 Hash31(float p)//  3 out, 1 in...
{
    float3 p3 = frac(float3(p, p, p) * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xxy + p3.yzz) * p3.zyx);
}
float3 Hash32(float2 p)///  3 out, 2 in...
{
    float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yzz) * p3.zyx);
}
float3 Hash33(float3 p3)///  3 out, 3 in...
{
    p3 = frac(p3 * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yxz + 33.33); //19.19
    return frac((p3.xxy + p3.yxx) * p3.zyx);
}
float4 Hash41(float p)// 4 out, 1 in...
{
    float4 p4 = frac(float4(p, p, p, p) * float4(.1031, .1030, .0973, .1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return frac((p4.xxyz + p4.yzzw) * p4.zywx);
}
float4 Hash42(float2 p)// 4 out, 2 in...
{
    float4 p4 = frac(float4(p.xyxy) * float4(.1031, .1030, .0973, .1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return frac((p4.xxyz + p4.yzzw) * p4.zywx);
}
float4 Hash43(float3 p)// 4 out, 3 in...
{
    float4 p4 = frac(float4(p.xyzx) * float4(.1031, .1030, .0973, .1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return frac((p4.xxyz + p4.yzzw) * p4.zywx);
}
float4 Hash44(float4 p4)// 4 out, 4 in...
{
    p4 = frac(p4 * float4(.1031, .1030, .0973, .1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return frac((p4.xxyz + p4.yzzw) * p4.zywx);
}












//from http://iquilezles.org and shadertoy ... thanks inigo <3
float IQNoise3D(float3 p, Texture2D<float4> tex, SamplerState sam)
{
    float3 ip = floor(p);
    p = frac(p);
    p *= p * (3.0 - 2.0 * p);
    float2 uv = (ip.xy + float2(37.0, 17.0) * ip.z) + p.xy;
    uv = tex.SampleLevel(sam, (uv + 0.5) / 256.0, 0.0).yx;
    return lerp(uv.x, uv.y, p.z);
}
float IQNoise3DFBM(float3 vInputCoords, uniform uint nNumOctaves, uniform float fLacunarity, uniform float fGain, Texture2D<float4> tex, SamplerState sam)
{
    float fNoiseSum = 0;
    float fAmplitude = 1;
    float fAmplitudeSum = 0;

    float3 vSampleCoords = vInputCoords;

	[unroll]
    for (uint i = 0; i < nNumOctaves; i++)
    {
        fNoiseSum += fAmplitude * IQNoise3D(vSampleCoords, tex, sam);
        fAmplitudeSum += fAmplitude;
        fAmplitude *= fGain;
        vSampleCoords *= fLacunarity;
    }

    fNoiseSum /= fAmplitudeSum;
    return fNoiseSum;
}





//from http://iquilezles.org/www/articles/gradientnoise/gradientnoise.htm
float2 IQNoise2DALUHash(in float2 x)  // replace this by something better
{
    const float2 k = float2(0.3183099, 0.3678794);
    x = x * k + k.yx;
    return -1.0 + 2.0 * frac(16.0 * k * frac(x.x * x.y * (x.x + x.y)));
}
float3 IQNoise3DALUHash(float3 p) // replace this by something better. really. do
{
    return Hash33(p) * 2.0f - 1.0f;
    //p = float3(dot(p, float3(127.1, 311.7, 74.7)),
			 // dot(p, float3(269.5, 183.3, 246.1)),
			 // dot(p, float3(113.5, 271.9, 124.6)));
    //return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
}
float IQNoise3DALU(float3 x)
{
    // grid
    float3 p = floor(x);
    float3 w = frac(x);
    
    // quintic interpolant
    float3 u = w * w * w * (w * (w * 6.0 - 15.0) + 10.0);

    // gradients
    float3 ga = IQNoise3DALUHash(p + float3(0.0, 0.0, 0.0));
    float3 gb = IQNoise3DALUHash(p + float3(1.0, 0.0, 0.0));
    float3 gc = IQNoise3DALUHash(p + float3(0.0, 1.0, 0.0));
    float3 gd = IQNoise3DALUHash(p + float3(1.0, 1.0, 0.0));
    float3 ge = IQNoise3DALUHash(p + float3(0.0, 0.0, 1.0));
    float3 gf = IQNoise3DALUHash(p + float3(1.0, 0.0, 1.0));
    float3 gg = IQNoise3DALUHash(p + float3(0.0, 1.0, 1.0));
    float3 gh = IQNoise3DALUHash(p + float3(1.0, 1.0, 1.0));
    
    // projections
    float va = dot(ga, w - float3(0.0, 0.0, 0.0));
    float vb = dot(gb, w - float3(1.0, 0.0, 0.0));
    float vc = dot(gc, w - float3(0.0, 1.0, 0.0));
    float vd = dot(gd, w - float3(1.0, 1.0, 0.0));
    float ve = dot(ge, w - float3(0.0, 0.0, 1.0));
    float vf = dot(gf, w - float3(1.0, 0.0, 1.0));
    float vg = dot(gg, w - float3(0.0, 1.0, 1.0));
    float vh = dot(gh, w - float3(1.0, 1.0, 1.0));
	
    // interpolation
    return va +
           u.x * (vb - va) +
           u.y * (vc - va) +
           u.z * (ve - va) +
           u.x * u.y * (va - vb - vc + vd) +
           u.y * u.z * (va - vc - ve + vg) +
           u.z * u.x * (va - vb - ve + vf) +
           u.x * u.y * u.z * (-va + vb + vc - vd + ve - vf - vg + vh);
}
float4 IQNoise3DALUDeriv(float3 x)
{
    // grid
    float3 p = floor(x);
    float3 w = frac(x);
    
    // quintic interpolant
    float3 w2 = w * w;
    float3 u = (w * w2) * (w * (w * 6.0 - 15.0) + 10.0);
    float3 du = (30.0 * w2) * (w * (w - 2.0) + 1.0);
    
    // gradients
    float3 ga = IQNoise3DALUHash(p + float3(0.0, 0.0, 0.0));
    float3 gb = IQNoise3DALUHash(p + float3(1.0, 0.0, 0.0));
    float3 gc = IQNoise3DALUHash(p + float3(0.0, 1.0, 0.0));
    float3 gd = IQNoise3DALUHash(p + float3(1.0, 1.0, 0.0));
    float3 ge = IQNoise3DALUHash(p + float3(0.0, 0.0, 1.0));
    float3 gf = IQNoise3DALUHash(p + float3(1.0, 0.0, 1.0));
    float3 gg = IQNoise3DALUHash(p + float3(0.0, 1.0, 1.0));
    float3 gh = IQNoise3DALUHash(p + float3(1.0, 1.0, 1.0));
    
    // projections
    float va = dot(ga, w - float3(0.0, 0.0, 0.0));
    float vb = dot(gb, w - float3(1.0, 0.0, 0.0));
    float vc = dot(gc, w - float3(0.0, 1.0, 0.0));
    float vd = dot(gd, w - float3(1.0, 1.0, 0.0));
    float ve = dot(ge, w - float3(0.0, 0.0, 1.0));
    float vf = dot(gf, w - float3(1.0, 0.0, 1.0));
    float vg = dot(gg, w - float3(0.0, 1.0, 1.0));
    float vh = dot(gh, w - float3(1.0, 1.0, 1.0));
	
    // interpolation
    float uxyz = (u.x * u.y) * u.z;
    float3 uuyzx = u * u.yzx;
    float3 vbcema = float3(vb - va, vc - va, ve - va);
    float vamb = va - vb;
    float vambc = vamb - vc;
    float vambe = vamb - ve;
    float vamce = (va - vc) - ve;
    float3 vamt = float3(vambc + vd, vamce + vg, vambe + vf);
    float3 vamu = float3(vambe + vf, vambc + vd, vamce + vg);
    float vv = ((((((vb - va) + vc) - vd) + ve) - vf) - vg) + vh;
    float3 uvbcema = u * vbcema;
    float3 uuxvamt = uuyzx * vamt;
    float3 gv = ((((((gb - ga) + gc) - gd) + ge) - gf) - gg) + gh;

    float v = ((((((va + uvbcema.x) + uvbcema.y) + uvbcema.z) + uuxvamt.x) + uuxvamt.y) + uuxvamt.z) + (uxyz * vv);
    float3 d = (((((((ga +
             (u.x * (gb - ga))) +
             (u.y * (gc - ga))) +
             (u.z * (ge - ga))) +
             (uuyzx.x * (((ga - gb) - gc) + gd))) +
             (uuyzx.y * (((ga - gc) - ge) + gg))) +
             (uuyzx.z * (((ga - gb) - ge) + gf))) +
             (uxyz * gv)) +
             (du * (((vbcema + (u.yzx * vamt)) + (u.zxy * vamu)) + ((u.yzx * u.zxy) * vv)));
    
    return float4(v, d);
}
float4 IQNoise3DALUDerivFBM(float3 vInputCoords, uniform uint nNumOctaves, uniform float fLacunarity, uniform float fGain)
{
    float4 fNoiseSum = 0;
    float fAmplitude = 1;
    float fAmplitudeSum = 0;

    float3 vSampleCoords = vInputCoords;

	[unroll]
    for (uint i = 0; i < nNumOctaves; i++)
    {
        fNoiseSum += fAmplitude * IQNoise3DALUDeriv(vSampleCoords);
        fAmplitudeSum += fAmplitude;
        fAmplitude *= fGain;
        vSampleCoords *= fLacunarity;
    }

    //fNoiseSum /= fAmplitudeSum;
    return fNoiseSum;
}
float3 IQNoise2DALUDeriv(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);

    float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    float2 du = 30.0 * f * f * (f * (f - 2.0) + 1.0);
    
    float2 ga = IQNoise2DALUHash(i + float2(0.0, 0.0));
    float2 gb = IQNoise2DALUHash(i + float2(1.0, 0.0));
    float2 gc = IQNoise2DALUHash(i + float2(0.0, 1.0));
    float2 gd = IQNoise2DALUHash(i + float2(1.0, 1.0));
    
    float va = dot(ga, f - float2(0.0, 0.0));
    float vb = dot(gb, f - float2(1.0, 0.0));
    float vc = dot(gc, f - float2(0.0, 1.0));
    float vd = dot(gd, f - float2(1.0, 1.0));

    return float3(va + u.x * (vb - va) + u.y * (vc - va) + u.x * u.y * (va - vb - vc + vd), // value
                 ga + u.x * (gb - ga) + u.y * (gc - ga) + u.x * u.y * (ga - gb - gc + gd) + // derivatives
                 du * (u.yx * (va - vb - vc + vd) + float2(vb, vc) - va));
}








