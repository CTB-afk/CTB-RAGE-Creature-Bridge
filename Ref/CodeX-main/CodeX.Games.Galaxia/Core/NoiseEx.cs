using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Games.Galaxia.Core
{
    //renamed NoiseEx to avoid naming conflict with CodeX.Core.Utilities.Noise
    //TODO: think of a way to inherit from that but preserve custom Galaxia Permutation?
    public class NoiseEx
    {
        public static NoisePermutation Perm = NoisePermutation.Create((int)JenkHash.GenHash("Galaxia Procedural Universe"));


        [MI(MO.AggressiveInlining)] public static float IQNoise3D(in Vector3 p)
        {
            var ip = p.Floor();
            var fp = p - ip;
            fp *= fp * (new Vector3(3.0f) - (2.0f * fp));
            var uv = (ip.XY() + new Vector2(37.0f, 17.0f) * ip.Z) + fp.XY();
            var vv = Perm.SampleRG(uv + new Vector2(0.5f));
            return vv.Y * (1.0f - fp.Z) + vv.X * fp.Z;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise3D(in Vector3D p)
        {
            var ip = Vector3D.Floor(p);
            var fp = p - ip;
            fp = fp * fp * (3.0 - (fp * 2.0));
            var u = (ip.X + 37.0 * ip.Z) + fp.X + 0.5;
            var v = (ip.Y + 17.0 * ip.Z) + fp.Y + 0.5;
            var vv = Perm.SampleRG(u, v);
            return vv.Y * (1.0f - (float)fp.Z) + vv.X + (float)fp.Z;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise3DFBM(in Vector3 inputCoords, uint numOctaves, float lacunarity, float gain)
        {
            float noiseSum = 0;
            float amplitude = 1;
            float amplitudeSum = 0;
            var sampleCoords = inputCoords;
            for (uint i = 0; i < numOctaves; i++)
            {
                noiseSum += amplitude * IQNoise3D(sampleCoords);
                amplitudeSum += amplitude;
                amplitude *= gain;
                sampleCoords *= lacunarity;
            }
            noiseSum /= amplitudeSum;
            return noiseSum;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise3DFBMRidged(in Vector3 position, int octaves, float frequency, float persistence)
        {
            float total = 0;
            float maxAmplitude = 0;
            float amplitude = 1;
            for (int i = 0; i < octaves; i++)
            {
                total += ((1.0f - Math.Abs(IQNoise3D(position * frequency))) * 2.0f - 1.0f) * amplitude;
                frequency *= 2.0f;
                maxAmplitude += amplitude;
                amplitude *= persistence;
            }
            return total / maxAmplitude;
        }

        /* From https://www.shadertoy.com/view/4djSRW 
        // Hash without Sine
        // Creative Commons Attribution-ShareAlike 4.0 International Public License
        // Created by David Hoskins. */
        [MI(MO.AggressiveInlining)] public static float RandFloat(uint i)
        {
            var p = i * 0.1031f;
            p = p - MathF.Floor(p);
            p *= p + 33.33f;
            p = (p + p) * p;
            return p - MathF.Floor(p);
        }
        [MI(MO.AggressiveInlining)] public static Vector3 RandVec(uint i)
        {
            var p3 = (new Vector3(0.1031f, 0.1030f, 0.0973f) * i).Frac();
            p3 = p3 + new Vector3(Vector3.Dot(p3, new Vector3(p3.Y, p3.Z, p3.X) + new Vector3(33.33f)));
            p3 = new Vector3((p3.X + p3.Y) * p3.Z, (p3.X + p3.Z) * p3.Y, (p3.Y + p3.Z) * p3.X);
            return p3.Frac();
        }
        [MI(MO.AggressiveInlining)] public static Vector4 RandVec4(uint i)
        {
            var p4 = (new Vector4(0.1031f, 0.1030f, 0.0973f, 0.1099f) * i).Frac();
            p4 = p4 + new Vector4(Vector4.Dot(p4, new Vector4(p4.W, p4.Z, p4.X, p4.Y) + new Vector4(33.33f)));
            p4 = new Vector4((p4.X + p4.Y) * p4.Z, (p4.X + p4.Z) * p4.Y, (p4.Y + p4.Z) * p4.W, (p4.Z + p4.W) * p4.X);
            return p4.Frac();
        }
        [MI(MO.AggressiveInlining)] public static Quaternion RandQuat(uint i)
        {
            var rnd = RandVec4(i);
            //stolen from http://mathproofs.blogspot.com.au/2005/05/uniformly-distributed-random-unit.html
            float t0 = 6.2831853f * rnd.X;
            float t1 = MathF.Acos(1.0f - 2.0f * rnd.Y);
            float t2 = 0.5f * (3.1415926f * rnd.Z + MathF.Asin(rnd.W) + 1.570796326f);
            float s0 = MathF.Sin(t0);
            float s1 = MathF.Sin(t1);
            float s2 = MathF.Sin(t2);
            float c0 = MathF.Cos(t0);
            float c1 = MathF.Cos(t1);
            float c2 = MathF.Cos(t2);
            var q = new Quaternion(s0 * s1 * s2, c0 * s1 * s2, c1 * s2, c2);
            return Quaternion.Normalize(q);
        }

        [MI(MO.AggressiveInlining)] public static Vector2 Hash22(Vector2 p2)
        {
            var p3 = (new Vector3(p2.X, p2.Y, p2.X) * new Vector3(0.1031f, 0.1030f, 0.0973f)).Frac();
            p3 = p3 + new Vector3(Vector3.Dot(p3, new Vector3(p3.Y, p3.Z, p3.X) + new Vector3(33.33f)));
            p2 = (new Vector2(p3.X, p3.X) + new Vector2(p3.Y, p3.Z)) * new Vector2(p3.Z, p3.Y);
            return p2.Frac();
        }
        [MI(MO.AggressiveInlining)] public static Vector3 Hash33(Vector3 p3)
        {
            p3 = (p3 * new Vector3(0.1031f, 0.1030f, 0.0973f)).Frac();
            p3 = p3 + new Vector3(Vector3.Dot(p3, new Vector3(p3.Y, p3.X, p3.Z) + new Vector3(33.33f)));//19.19
            p3 = new Vector3(p3.X + p3.Y, p3.X + p3.X, p3.Y + p3.X) * new Vector3(p3.Z, p3.Y, p3.X);
            return p3.Frac();
        }
        [MI(MO.AggressiveInlining)] public static Vector4 Hash43(Vector3 p)
        {
            var p4 = (new Vector4(p.X, p.Y, p.Z, p.X) * new Vector4(0.1031f, 0.1030f, 0.0973f, 0.1099f)).Frac();
            p4 = p4 + new Vector4(Vector4.Dot(p4, new Vector4(p4.W, p4.Z, p4.X, p4.Y) + new Vector4(33.33f)));
            p4 = (new Vector4(p4.X + p4.Y, p4.X + p4.Z, p4.Y + p4.Z, p4.Z + p4.W)) * new Vector4(p4.Z, p4.Y, p4.W, p4.X);
            return p4.Frac();
        }


        //from http://iquilezles.org/www/articles/gradientnoise/gradientnoise.htm
        [MI(MO.AggressiveInlining)] private static Vector2 IQNoise2DALUHash(in Vector2 x)  // replace this by something better
        {
            var k = new Vector2(0.3183099f, 0.3678794f);
            var y = x * k + new Vector2(k.Y, k.X);
            var t = y.X * y.Y * (y.X + y.Y);
            return (16.0f * k * new Vector2(t - MathF.Floor(t))).Frac() * 2.0f - new Vector2(1.0f);
        }
        [MI(MO.AggressiveInlining)] private static Vector2 IQNoise2DALUHash2(in Vector2 x)  // this is slightly better for big input numbers -dexy
        {
            var k = new Vector2(0.3183099f, 0.3678794f);
            var y = x * k + new Vector2(k.Y, k.X);
            var t = FloatUtil.Frac(y.X) * y.Y * (y.X + y.Y);
            return (16.0f * k * new Vector2(t - MathF.Floor(t))).Frac() * 2.0f - new Vector2(1.0f);
        }
        [MI(MO.AggressiveInlining)] private static Vector3 IQNoise3DALUHash(Vector3 p3) // replace this by something better. really. do
        {
            //same as Hash33()*2-1
            p3 = (p3 * new Vector3(0.1031f, 0.1030f, 0.0973f)).Frac();
            p3 = p3 + new Vector3(Vector3.Dot(p3, new Vector3(p3.Y, p3.X, p3.Z) + new Vector3(33.33f)));//19.19
            p3 = new Vector3(p3.X + p3.Y, p3.X + p3.X, p3.Y + p3.X) * new Vector3(p3.Z, p3.Y, p3.X);
            return p3.Frac() * 2.0f - new Vector3(1.0f);
            //V3F q = V3F(V3FDot(p, V3F(127.1f, 311.7f, 74.7f)),
            //			V3FDot(p, V3F(269.5f, 183.3f, 246.1f)),
            //			V3FDot(p, V3F(113.5f, 271.9f, 124.6f)));
            //return (2.0f * V3FFrac(V3F(sin(q.X),sin(q.Y),sin(q.Z)) * 43758.5453123f)) - 1.0f;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise3DALU(in Vector3 x)
        {
            // grid
            var p = x.Floor();
            var w = x - p;

            // quintic interpolant
            var u = w * w * w * (w * (w * 6.0f - new Vector3(15.0f)) + new Vector3(10.0f));

            // gradients
            var ga = IQNoise3DALUHash(p + new Vector3(0.0f, 0.0f, 0.0f));
            var gb = IQNoise3DALUHash(p + new Vector3(1.0f, 0.0f, 0.0f));
            var gc = IQNoise3DALUHash(p + new Vector3(0.0f, 1.0f, 0.0f));
            var gd = IQNoise3DALUHash(p + new Vector3(1.0f, 1.0f, 0.0f));
            var ge = IQNoise3DALUHash(p + new Vector3(0.0f, 0.0f, 1.0f));
            var gf = IQNoise3DALUHash(p + new Vector3(1.0f, 0.0f, 1.0f));
            var gg = IQNoise3DALUHash(p + new Vector3(0.0f, 1.0f, 1.0f));
            var gh = IQNoise3DALUHash(p + new Vector3(1.0f, 1.0f, 1.0f));

            // projections
            var va = Vector3.Dot(ga, w - new Vector3(0.0f, 0.0f, 0.0f));
            var vb = Vector3.Dot(gb, w - new Vector3(1.0f, 0.0f, 0.0f));
            var vc = Vector3.Dot(gc, w - new Vector3(0.0f, 1.0f, 0.0f));
            var vd = Vector3.Dot(gd, w - new Vector3(1.0f, 1.0f, 0.0f));
            var ve = Vector3.Dot(ge, w - new Vector3(0.0f, 0.0f, 1.0f));
            var vf = Vector3.Dot(gf, w - new Vector3(1.0f, 0.0f, 1.0f));
            var vg = Vector3.Dot(gg, w - new Vector3(0.0f, 1.0f, 1.0f));
            var vh = Vector3.Dot(gh, w - new Vector3(1.0f, 1.0f, 1.0f));

            // interpolation
            return va +
                u.X * (vb - va) +
                u.Y * (vc - va) +
                u.Z * (ve - va) +
                u.X * u.Y * (va - vb - vc + vd) +
                u.Y * u.Z * (va - vc - ve + vg) +
                u.Z * u.X * (va - vb - ve + vf) +
                u.X * u.Y * u.Z * (-va + vb + vc - vd + ve - vf - vg + vh);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 IQNoise3DALUDeriv(in Vector3 x)
        {
            // grid
            var p = x.Floor();
            var w = x - p;

            // quintic interpolant
            var w2 = w * w;
            var u = (w * w2) * (w * (w * 6.0f - new Vector3(15.0f)) + new Vector3(10.0f));
            var du = (30.0f * w2) * (w * (w - new Vector3(2.0f)) + new Vector3(1.0f));

            // gradients
            var ga = IQNoise3DALUHash(p + new Vector3(0.0f, 0.0f, 0.0f));
            var gb = IQNoise3DALUHash(p + new Vector3(1.0f, 0.0f, 0.0f));
            var gc = IQNoise3DALUHash(p + new Vector3(0.0f, 1.0f, 0.0f));
            var gd = IQNoise3DALUHash(p + new Vector3(1.0f, 1.0f, 0.0f));
            var ge = IQNoise3DALUHash(p + new Vector3(0.0f, 0.0f, 1.0f));
            var gf = IQNoise3DALUHash(p + new Vector3(1.0f, 0.0f, 1.0f));
            var gg = IQNoise3DALUHash(p + new Vector3(0.0f, 1.0f, 1.0f));
            var gh = IQNoise3DALUHash(p + new Vector3(1.0f, 1.0f, 1.0f));

            // projections
            var va = Vector3.Dot(ga, w - new Vector3(0.0f, 0.0f, 0.0f));
            var vb = Vector3.Dot(gb, w - new Vector3(1.0f, 0.0f, 0.0f));
            var vc = Vector3.Dot(gc, w - new Vector3(0.0f, 1.0f, 0.0f));
            var vd = Vector3.Dot(gd, w - new Vector3(1.0f, 1.0f, 0.0f));
            var ve = Vector3.Dot(ge, w - new Vector3(0.0f, 0.0f, 1.0f));
            var vf = Vector3.Dot(gf, w - new Vector3(1.0f, 0.0f, 1.0f));
            var vg = Vector3.Dot(gg, w - new Vector3(0.0f, 1.0f, 1.0f));
            var vh = Vector3.Dot(gh, w - new Vector3(1.0f, 1.0f, 1.0f));

            // interpolation
            //float v = va +
            //	u.X * (vb - va) +
            //	u.Y * (vc - va) +
            //	u.Z * (ve - va) +
            //	u.X * u.Y * (va - vb - vc + vd) +
            //	u.Y * u.Z * (va - vc - ve + vg) +
            //	u.Z * u.X * (va - vb - ve + vf) +
            //	u.X * u.Y * u.Z * (-va + vb + vc - vd + ve - vf - vg + vh);

            //V3F d = ga +
            //	u.X * (gb - ga) +
            //	u.Y * (gc - ga) +
            //	u.Z * (ge - ga) +
            //	u.X * u.Y * (ga - gb - gc + gd) +
            //	u.Y * u.Z * (ga - gc - ge + gg) +
            //	u.Z * u.X * (ga - gb - ge + gf) +
            //	u.X * u.Y * u.Z * (-ga + gb + gc - gd + ge - gf - gg + gh) +
            //	du * (V3F(vb - va, vc - va, ve - va) +
            //		V3F(u.Y, u.Z, u.X) * V3F(va - vb - vc + vd, va - vc - ve + vg, va - vb - ve + vf) +
            //		V3F(u.Z, u.X, u.Y) * V3F(va - vb - ve + vf, va - vb - vc + vd, va - vc - ve + vg) +
            //		V3F(u.Y, u.Z, u.X) * V3F(u.Z, u.X, u.Y) * (-va + vb + vc - vd + ve - vf - vg + vh));


            var uxyz = (u.X * u.Y) * u.Z;
            var uuyzx = u * new Vector3(u.Y, u.Z, u.X);
            var vbcema = new Vector3(vb - va, vc - va, ve - va);
            var vamb = va - vb;
            var vambc = vamb - vc;
            var vambe = vamb - ve;
            var vamce = (va - vc) - ve;
            var vamt = new Vector3(vambc + vd, vamce + vg, vambe + vf);
            var vamu = new Vector3(vambe + vf, vambc + vd, vamce + vg);
            var vv = ((((((vb - va) + vc) - vd) + ve) - vf) - vg) + vh;
            var uvbcema = u * vbcema;
            var uuxvamt = uuyzx * vamt;
            var gv = ((((((gb - ga) + gc) - gd) + ge) - gf) - gg) + gh;

            var v = ((((((va + uvbcema.X) + uvbcema.Y) + uvbcema.Z) + uuxvamt.X) + uuxvamt.Y) + uuxvamt.Z) + (uxyz * vv);
            var d = (((((((ga +
                (u.X * (gb - ga))) +
                (u.Y * (gc - ga))) +
                (u.Z * (ge - ga))) +
                (uuyzx.X * (((ga - gb) - gc) + gd))) +
                (uuyzx.Y * (((ga - gc) - ge) + gg))) +
                (uuyzx.Z * (((ga - gb) - ge) + gf))) +
                (uxyz * gv)) +
                (du * (((vbcema + (new Vector3(u.Y, u.Z, u.X) * vamt)) + (new Vector3(u.Z, u.X, u.Y) * vamu)) + ((new Vector3(u.Y, u.Z, u.X) * new Vector3(u.Z, u.X, u.Y)) * vv)));

            return new Vector4(v, d.X, d.Y, d.Z);
        }
        [MI(MO.AggressiveInlining)] public static Vector4 IQNoise3DALUDerivFBM(in Vector3 inputCoords, uint numOctaves, float lacunarity, float gain)
        {
            var noiseSum = Vector4.Zero;
            var amplitude = 1.0f;
            var amplitudeSum = 0.0f;
            var sampleCoords = inputCoords;
            for (uint i = 0; i < numOctaves; i++)
            {
                noiseSum += amplitude * IQNoise3DALUDeriv(sampleCoords);
                amplitudeSum += amplitude;
                amplitude *= gain;
                sampleCoords *= lacunarity;
            }
            //noiseSum /= amplitudeSum;
            return noiseSum;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise2DALU(in Vector2 p)
        {
            var i = p.Floor();
            var f = p - i;

            var u = f * f * f * (f * (f * 6.0f - new Vector2(15.0f)) + new Vector2(10.0f));

            var ga = IQNoise2DALUHash2(i + new Vector2(0.0f, 0.0f));
            var gb = IQNoise2DALUHash2(i + new Vector2(1.0f, 0.0f));
            var gc = IQNoise2DALUHash2(i + new Vector2(0.0f, 1.0f));
            var gd = IQNoise2DALUHash2(i + new Vector2(1.0f, 1.0f));

            var va = Vector2.Dot(ga, f - new Vector2(0.0f, 0.0f));
            var vb = Vector2.Dot(gb, f - new Vector2(1.0f, 0.0f));
            var vc = Vector2.Dot(gc, f - new Vector2(0.0f, 1.0f));
            var vd = Vector2.Dot(gd, f - new Vector2(1.0f, 1.0f));

            var v = va + u.X * (vb - va) + u.Y * (vc - va) + u.X * u.Y * (va - vb - vc + vd); // value

            return v;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise2DALUTiled(in Vector2 p, int period, in Vector2 seed = default)
        {
            var i = p.Floor();
            var f = p - i;

            var u = f * f * f * (f * (f * 6.0f - new Vector2(15.0f)) + new Vector2(10.0f));

            var pvec = new Vector2(period);
            var cmin = i.Mod(pvec) + seed;//(seed value added by dexy for more options)
            var cmax = (i + Vector2.One).Mod(pvec) + seed;
            //var cmin = new Vector2(((int)p.X) % period, ((int)p.Y) % period);
            //var cmax = new Vector2(((int)p.X + 1) % period, ((int)p.Y + 1) % period);

            var ga = IQNoise2DALUHash2(new Vector2(cmin.X, cmin.Y));
            var gb = IQNoise2DALUHash2(new Vector2(cmax.X, cmin.Y));
            var gc = IQNoise2DALUHash2(new Vector2(cmin.X, cmax.Y));
            var gd = IQNoise2DALUHash2(new Vector2(cmax.X, cmax.Y));

            var va = Vector2.Dot(ga, f - new Vector2(0.0f, 0.0f));
            var vb = Vector2.Dot(gb, f - new Vector2(1.0f, 0.0f));
            var vc = Vector2.Dot(gc, f - new Vector2(0.0f, 1.0f));
            var vd = Vector2.Dot(gd, f - new Vector2(1.0f, 1.0f));

            var v = va + u.X * (vb - va) + u.Y * (vc - va) + u.X * u.Y * (va - vb - vc + vd); // value

            return v;
        }
        [MI(MO.AggressiveInlining)] public static float IQNoise2DALUTiled2(in Vector2 uv, int p, in Vector2 seed = default)
        {
            //helper wrapper that can better support domain warping
            return IQNoise2DALUTiled(uv * p + new Vector2(p), p, seed);
        }
        [MI(MO.AggressiveInlining)] public static Vector3 IQNoise2DALUDeriv(in Vector2 p)
	    {
		    var i = p.Floor();
            var f = p - i;

            var u = f * f * f * (f * (f * 6.0f - new Vector2(15.0f)) + new Vector2(10.0f));
            var du = 30.0f * f * f * (f * (f - new Vector2(2.0f)) + new Vector2(1.0f));

            var ga = IQNoise2DALUHash(i + new Vector2(0.0f, 0.0f));
            var gb = IQNoise2DALUHash(i + new Vector2(1.0f, 0.0f));
            var gc = IQNoise2DALUHash(i + new Vector2(0.0f, 1.0f));
            var gd = IQNoise2DALUHash(i + new Vector2(1.0f, 1.0f));

            var va = Vector2.Dot(ga, f - new Vector2(0.0f, 0.0f));
            var vb = Vector2.Dot(gb, f - new Vector2(1.0f, 0.0f));
            var vc = Vector2.Dot(gc, f - new Vector2(0.0f, 1.0f));
            var vd = Vector2.Dot(gd, f - new Vector2(1.0f, 1.0f));

            var v = va + u.X * (vb - va) + u.Y * (vc - va) + u.X * u.Y * (va - vb - vc + vd); // value
            var d = ga + u.X * (gb - ga) + u.Y * (gc - ga) + u.X * u.Y * (ga - gb - gc + gd) + // derivatives
			    du * (new Vector2(u.Y, u.X) * new Vector2(va - vb - vc + vd) + new Vector2(vb, vc) - new Vector2(va));

		    return new Vector3(v, d.X, d.Y);
	    }





        //Spherical Cell noise kernel, adapted from https://www.shadertoy.com/view/MtBGRD
        private const float sc_warp_theta = 0.868734829276f; // radians /* Magic angle that equalizes projected area of squares on sphere. */
        private const float sc_tan_warp_theta = 1.18228668554674f; //tan(sc_warp_theta);
        [MI(MO.AggressiveInlining)] public static Matrix3x3 SC_GetPT(in Vector3 p)
	    {
            //Return a permutation matrix whose first two columns are u and v basis
            //vectors for a cube face, and whose third column indicates which axis
            //(x,y,z) is maximal.
		    var a = Vector3.Abs(p); ;
            var c = MathF.Max(MathF.Max(a.X, a.Y), a.Z);
            var s = (c == a.X) ? new Vector3(1, 0, 0) : (c == a.Y) ? new Vector3(0, 1, 0) : new Vector3(0, 0, 1);
            s *= MathF.Sign(Vector3.Dot(p, s));
            var q = new Vector3(s.Y, s.Z, s.X);
            return new Matrix3x3(Vector3.Cross(q, s), q, s);
	    }
	    [MI(MO.AggressiveInlining)] public static Vector2 SC_Warp(in Vector2 x)
	    {
            //Warp to go cube -> sphere
            return new Vector2(MathF.Tan(sc_warp_theta * x.X), MathF.Tan(sc_warp_theta * x.Y)) / sc_tan_warp_theta;
	    }
	    [MI(MO.AggressiveInlining)] public static Vector2 SC_Unwarp(in Vector2 x)
	    {
            //Unwarp to go sphere -> cube
            return new Vector2(MathF.Atan(x.X * sc_tan_warp_theta), MathF.Atan(x.Y * sc_tan_warp_theta)) / sc_warp_theta;
	    }
        [MI(MO.AggressiveInlining)] public static bool SC_WrapCube(in Matrix3x3 PT, ref Vector2 uvn, ref Matrix3x3 PTn)
        {
            // new uv location might have gone off edge of cube face
            // ...see if it has by comparing to clamped version
            var uvn_clamp = new Vector2(FloatUtil.Clamp(uvn.X, -1.0f, 1.0f), FloatUtil.Clamp(uvn.Y, -1.0f, 1.0f));
            var extra = new Vector2(MathF.Abs(uvn_clamp.X - uvn.X), MathF.Abs(uvn_clamp.Y - uvn.Y));

            // it doesn't make sense to go over both corners so only allow
            // overflow/underflow in u or v but not both
            if (MathF.Min(extra.X, extra.Y) > 0.0f)
            {
                return false;
            }
            else
            {
                // check if we have gone off starting face
                var esum = extra.X + extra.Y;
                if (esum > 0.0f)
                {
                    // need to re-establish what face we are on
                    var p = PT.Transform(new Vector3(uvn_clamp, 1.0f - esum)); //PT * float3(uvn_clamp, 1.0 - esum);
                    PTn = SC_GetPT(p);
                    uvn = PTn.TransformTransposed(p).XY(); //(p * PTn).xy;
                }
                else
                {
                    // same as starting face
                    PTn = PT;
                }
                return true;
            }
        }
	    [MI(MO.AggressiveInlining)] public static float SC_AxisToIdx(in Vector3 axis)
	    {
            // Get index (0-5) for axis.
            var idx = Vector3.Dot(Vector3.Abs(axis), new Vector3(0.0f, 2.0f, 4.0f));
            if (Vector3.Dot(axis, Vector3.One) < 0.0f)
            {
                idx += 1.0f;
            }
		    return idx;
	    }
	    [MI(MO.AggressiveInlining)] public static float SC_SphereDist2(in Vector3 a, in Vector3 b)
	    {
            // Return squared great circle distance of two points projected onto sphere.
            // Fast-ish approximation for acos(dot(normalize(a), normalize(b)))^2
            return 2.0f - 2.0f * Vector3.Dot(a, b);
	    }
        [MI(MO.AggressiveInlining)] public static void SC_Step1(in Vector3 coord, in float N, out Vector3 pos, out Matrix3x3 PT, out Vector2 uv_ctr)
        {
            pos = Vector3.Normalize(coord);
            PT = SC_GetPT(pos); // get permutation matrix 
            var cf = PT.TransformTransposed(pos); // pos * PT; // project to cube face
            var uv = SC_Unwarp(new Vector2(cf.X, cf.Y) / cf.Z); // UV is in [-1, 1] range // unwarp from sphere -> cube (approximtion of atan) 
            uv_ctr = ((0.5f * N * uv + new Vector2(0.5f)).Floor() + new Vector2(0.5f)) * 2.0f / N; // quantize uv of nearest cell 
        }
        [MI(MO.AggressiveInlining)] public static void SC_Step2(in Vector2 uv_ctr, in int du, in int dv, in float N, in float M, in Matrix3x3 PT, in Vector3 seed, out Matrix3x3 PTn, out Vector2 uvn, out Vector3 idn, out int count)
        {
            PTn = new Matrix3x3();
            uvn = uv_ctr + new Vector2(du, dv) * 2.0f / N;  // any time you see 2.0/N it maps from [-1, 1] to [0, N] 
            if (SC_WrapCube(PT, ref uvn, ref PTn))
            {
                var ssn = ((uvn * 0.5f + new Vector2(0.5f)) * N).Floor();   // now generate a unique id for the cell 
                var faceid = SC_AxisToIdx(PTn.Row3);
                idn = new Vector3(ssn, faceid) * M + seed;
                var nr = Hash33(idn);
                count = 1 + (int)(nr.X * M);
            }
            else
            {
                idn = Vector3.Zero;
                count = 0;
            }
        }
        [MI(MO.AggressiveInlining)] public static void SC_Step3(in Vector3 idn, in int ip, in Vector2 uvn, in float N, in Matrix3x3 PTn, in Vector3 pos, in float sc_rand, out Vector3 id, out Vector3 r, out Vector3 pnn, out float dn)
        {
            id = idn + new Vector3(ip);
		    r = Hash33(id); // generate 3 random #'s from id 
            var uvnm = SC_Warp(uvn + (r.XY() - new Vector2(0.5f)) * 2.0f * sc_rand / N);	// randomize dot position within cell 	// warp cube -> sphere 
		    var pn = PTn.Row1 * uvnm.X + PTn.Row2 * uvnm.Y + PTn.Row3;	// can save 1 multiplication over general matrix mult.	// because we know last coord is 1 
		    pnn = Vector3.Normalize(pn);
		    dn = SC_SphereDist2(pnn, pos);	// update distances if closer 
		    //mn = lerp((faceid + 0.5 + 0.5*r.Z - 0.25) / 6.0, r.Z, color_scheme);	// random material		 
        }
        public delegate void SphericalCellNoiseFunc(Vector3 pos, Vector3 pnn, Vector3 id, Vector3 r, float dn);
        public static void SphericalCellNoiseKernel(Vector3 seed, Vector3 coord, float N, float M, SphericalCellNoiseFunc func, float sc_randomize = 1.0f)
        {
            //Spherical cell noise function base.
            //avoid using this directly due to the delegate!
            //should be used as a template for cell noise functions in the spherical domain.
            //input params:
            // seed seeds the algorithm
            // coord is the sample coordinate
            // N is number of subdivisions per cubeface
            // M is possible number of points per cell
            // func will be called for each random point within range of coord
            // sc_randomize is optional to control randomization of points within cells
            //SphericalCellNoiseFunc params:
            // pnn is cell point pos (normalized)
            // pos is current sample pos (normalized coord)
            // id is id of current cell point
            // r is a random number for this cell point
            // dn is the sphere distance to this cell point
            SC_Step1(coord, N, out var pos, out var PT, out var uv_ctr);
	        for (var du = -2; du < 2; du++) for (var dv = -2; dv < 2; dv++) // for neighbors in 4x4 neighborhood 
            {
                SC_Step2(uv_ctr, du, dv, N, M, PT, seed, out var PTn, out var uvn, out var idn, out var count);
				for (var ip = 0; ip < count; ip++)
                {
                    SC_Step3(idn, ip, uvn, N, PTn, pos, sc_randomize, out var id, out var r, out var pnn, out var dn);
					func(pos, pnn, id, r, dn);
				}
		    }

        }




        public static unsafe Vector4 Craters(in Vector3 seed, in Vector3 coord, float N, float M, float volcanoes)
        {
            //N must be an even number for this to work....
            // N is number of subdivisions per cubeface
            // M is possible number of points per cell

            var maxRad = 1.7f / N;
            var minRad = 1.0f / N;
            var cratersmax = 6;
            var craterlast = cratersmax - 1;
            var craters = stackalloc Vector4[6];


            //see SphericalCellNoiseKernel
            SC_Step1(coord, N, out var pos, out var PT, out var uv_ctr);
            for (var du = -2; du < 2; du++) for (var dv = -2; dv < 2; dv++) // for neighbors in 4x4 neighborhood 
            {
                SC_Step2(uv_ctr, du, dv, N, M, PT, seed, out var PTn, out var uvn, out var idn, out var count);
                for (var ip = 0; ip < count; ip++)
                {
                    SC_Step3(idn, ip, uvn, N, PTn, pos, 1, out var id, out var r, out var pnn, out var dn);
                    var rad = r.Z * (maxRad - minRad) + minRad; //random point radius
                    var rad2 = rad * rad;
                    if (dn <= rad2)
                    {
                        var a = MathF.Sqrt(dn) / rad;
                        var relpos = pos - pnn;
                        var idi = ((int)id.X * 3) + ((int)id.Y * 7) + ((int)id.Z * 17);
                        Vector4 crater;
                        if ((idi % 10) < volcanoes)
                        {
                            crater = Volcano(a, id, relpos);
                        }
                        else
                        {
                            crater = Crater(a, id, relpos);
                        }
                        if (crater.Z > craters[0].Z)
                        {
                            craters[5] = craters[4];
                            craters[4] = craters[3];
                            craters[3] = craters[2];
                            craters[2] = craters[1];
                            craters[1] = craters[0];
                            craters[0] = crater;
                        }
                        else if (crater.Z > craters[1].Z)
                        {
                            craters[5] = craters[4];
                            craters[4] = craters[3];
                            craters[3] = craters[2];
                            craters[2] = craters[1];
                            craters[1] = crater;
                        }
                        else if (crater.Z > craters[2].Z)
                        {
                            craters[5] = craters[4];
                            craters[4] = craters[3];
                            craters[3] = craters[2];
                            craters[2] = crater;
                        }
                        else if (crater.Z > craters[3].Z)
                        {
                            craters[5] = craters[4];
                            craters[4] = craters[3];
                            craters[3] = crater;
                        }
                        else if (crater.Z > craters[4].Z)
                        {
                            craters[5] = craters[4];
                            craters[4] = crater;
                        }
                        else if (crater.Z > craters[5].Z)
                        {
                            craters[5] = crater;
                        }
                    }
                }
            }

            var result = 0f;
            var bvtot = 0f;
            var basef = 0f;
            for (int i = craterlast; i >= 0; i--)
            {
                ref var crater = ref craters[i];
                var craterb = 1.0f - crater.Y;
                result = result * craterb + (basef + crater.X) * crater.Y;
                basef = basef/**craterb*/ + crater.W * crater.Y;
                bvtot += crater.Y;
            }

            return new Vector4(result, FloatUtil.Saturate(bvtot), basef, 0.0f);
        }

        public static Vector4 Crater(float a, in Vector3 id, in Vector3 rp)
        {
            //crater height function by dexyfex
            //a in range 0-1, is the current dist from center, rp is current position relative to center
            //returns: x:height, y:blend factor, z: surface age, w: base height

            var id3 = id * 3.0f;
            var r1 = Hash33(id3);
            var r2 = Hash33(id3 + new Vector3(1.0f));
            var r3 = Hash33(id3 + new Vector3(2.0f));

            var age = r1.X;
            var shape = r1.Y * 0.8f;
            var rima = 0.75f + 0.1f * r1.Z;  //0.8f; //how far out the top of the rim is
            var rimh = 0.0f + 0.3f * r2.X;   //3.9f; //rim height
            var rimw = 0.0f + 0.01f * r2.Y;  //0.02f; //rim top width
            var rimaw = rima - rimw; //rim top beginning
            var rimb = 0.2f + 0.1f * r2.Z;  //0.3f; //how far out the bottom of the rim is.
            var bottom = -0.2f - 0.3f * r3.X; //-4.0f; //height of crater bottom
            var peaka = 0.05f + 0.1f * r3.Y; //0.1f; //how far out the central peak goes
            var peakh = 0.1f + 0.4f * r3.Z; //7.0f; //max height of central peak

            var ejecta = 0.2f + r3.X * 6.0f; //amount of radius used by ejecta
            var ejectamax = (ejecta + 1);
            a *= ejectamax;

            var basec = FloatUtil.Saturate(a / rima);
            var basef = bottom * (MathF.Cos(basec * MathF.PI) * 0.5f + 0.5f);

            var enpos = id + rp * (100.0f + 50.0f * r2.Z);// *N;
            var rnpos = id + Vector3.Normalize(rp) * (5.0f + 20.0f * r1.Z); //sample position for radial noise
            var extranoise = IQNoise3DALU(enpos) * 0.4f + 0.6f;
            var radialnoise = IQNoise3DALU(rnpos) * 0.5f + 0.5f;
            var ejh = radialnoise * extranoise;// *0.5;
            var eju = 1.0f - FloatUtil.Saturate(a / ejectamax);
            var eju2 = eju * eju;
            var ejv = eju2 * ejh;
            var ejb = FloatUtil.Saturate(eju2 * extranoise);
            //var eja = FloatUtil.Saturate(eju*extranoise);

            if (a > 1)
            {
                return new Vector4(ejv, ejb, age * ejb, basef);//1-ejb+ejb*age
            }
            else if (a > rima)
            {
                var rimu = FloatUtil.Saturate((1.0f - a) / (1.0f - rima));
                var rimu2 = rimu * rimu;
                var rimu2i = 1.0f - rimu2;
                var rimv = FloatUtil.Saturate(rimu2 * rimh + ejv * rimu2i); //max(rimu2 * (rimh), ejv*rimu2i);
                var rimf = FloatUtil.Saturate(rimu2 + ejb * rimu2i); // max(rimu2, ejb*rimu2i);
                return new Vector4(rimv, rimf, age/*+(1-age)*(1-rimb)*/, basef);
            }
            else if (a > rimaw)
            {
                return new Vector4(rimh, 1.0f, age, basef);
            }
            else if (a > rimb)
            {
                var hrange = rimh - bottom; //height range
                var rimi = FloatUtil.Saturate((a - rimb) / (rimaw - rimb));
                var rimu = rimi * rimi * rimi;
                var rimj = rimu * hrange;
                return new Vector4(bottom + rimj, 1.0f, age, basef);
            }
            else if (a <= peaka && shape < 0.4f)
            {
                var ss = shape * 2.5f;
                var peaki = FloatUtil.Saturate((peaka - a) / (peaka));
                var peakj = peaki * peakh * ss;
                return new Vector4(bottom + peakj, 1.0f, age, basef);
            }
            else return new Vector4(bottom, 1.0f, age, basef);
        }

        public static Vector4 Crater(uint id, in Vector2 pos)
        {
            //crater height function by dexyfex (2D version)
            //pos is current position relative to center
            //returns: x:height, y:blend factor, z: surface age, w: base height

            var id3 = id * 3;
            var r1 = RandVec(id3);
            var r2 = RandVec(id3 + 1);
            var r3 = RandVec(id3 + 2);

            var age = r1.X;
            var shape = r1.Y * 0.8f;
            var rima = 0.75f + 0.1f * r1.Z;  //0.8f; //how far out the top of the rim is
            var rimh = 0.05f + 0.2f * r2.X;   //3.9f; //rim height
            var rimw = 0.001f + 0.01f * r2.Y;  //0.02f; //rim top width
            var rimaw = rima - rimw; //rim top beginning
            var rimb = 0.2f + 0.1f * r2.Z;  //0.3f; //how far out the bottom of the rim is.
            var bottom = -0.01f - 0.05f * r3.X; //-4.0f; //height of crater bottom
            var peaka = 0.05f + 0.1f * r3.Y; //0.1f; //how far out the central peak goes
            var peakh = 0.01f + 0.1f * r3.Z; //7.0f; //max height of central peak

            var a = pos.Length();
            var ejecta = 1.0f + r3.X * 2.0f; //amount of radius used by ejecta
            var ejectamax = (ejecta + 1);
            a *= ejectamax;

            var basec = FloatUtil.Saturate(a / rima);
            var basef = bottom * (MathF.Cos(basec * MathF.PI) * 0.5f + 0.5f);

            var idv = new Vector2(id);
            var enpos = idv + pos * (20.0f + 50.0f * r2.Z);// *N;
            var rnpos = idv + Vector2.Normalize(pos) * (5.0f + 10.0f * r1.Z); //sample position for radial noise
            var extranoise = IQNoise2DALU(enpos) * 0.4f + 0.6f;
            var radialnoise = IQNoise2DALU(rnpos) * 0.5f + 0.5f;
            var ejh = radialnoise * extranoise;// *0.5;
            var eju = 1.0f - FloatUtil.Saturate(a / ejectamax);
            var eju2 = eju * eju;
            var ejv = eju2 * ejh;
            var ejb = FloatUtil.Saturate(eju2 * extranoise);
            //var eja = FloatUtil.Saturate(eju*extranoise);

            if (a > 1)
            {
                return new Vector4(ejv, ejb, age * ejb, basef);//1-ejb+ejb*age
            }
            else if (a > rima)
            {
                var rimu = FloatUtil.Saturate((1.0f - a) / (1.0f - rima));
                var rimu2 = rimu * rimu;
                var rimu2i = 1.0f - rimu2;
                var rimv = FloatUtil.Saturate(rimu2 * rimh + ejv * rimu2i); //max(rimu2 * (rimh), ejv*rimu2i);
                var rimf = FloatUtil.Saturate(rimu2 + ejb * rimu2i); // max(rimu2, ejb*rimu2i);
                return new Vector4(rimv, rimf, age/*+(1-age)*(1-rimb)*/, basef);
            }
            else if (a > rimaw)
            {
                return new Vector4(rimh, 1.0f, age, basef);
            }
            else if (a > rimb)
            {
                var hrange = rimh - bottom; //height range
                var rimi = FloatUtil.Saturate((a - rimb) / (rimaw - rimb));
                var rimu = rimi * rimi * rimi;
                var rimj = rimu * hrange;
                return new Vector4(bottom + rimj, 1.0f, age, basef);
            }
            else if (a <= peaka && shape < 0.7f)
            {
                var ss = shape * 2.5f;
                var peaki = FloatUtil.Saturate((peaka - a) / (peaka));
                var peakj = peaki * peakh * ss;
                return new Vector4(bottom + peakj, 1.0f, age, basef);
            }
            else return new Vector4(bottom, 1.0f, age, basef);
        }

        public static Vector4 Volcano(float a, in Vector3 id, in Vector3 rp)
        {
            //volcano height function by dexyfex
            //a in range 0-1, is the current dist from center, rp is current position relative to center
            //returns: x:height, y:blend factor, z: surface age, w: base height

            var id3 = id * 3.0f;
            var r1 = Hash33(id3);
            var r2 = Hash33(id3 + new Vector3(1.0f));
            var r3 = Hash33(id3 + new Vector3(2.0f));

            var age = r1.X;
            var shape = r1.Y * 1.6f + 0.3f;
            var rima = 0.05f + 0.15f * r1.Z;  //0.1f; //how far out the top of the rim is
            var rimh = 0.4f + 0.5f * r2.X;   //0.7f; //rim height
            var rimw = 0.0f + 0.02f * r2.Y;  //0.02f; //rim top width
            var rimaw = rima - rimw; //rim top beginning
            var rimb = 0.0f + 0.045f * r2.Z;  //0.3f; //how far out the bottom of the rim is.
            var bottom = 0.2f + 0.2f * r3.X; //-4.0f; //height of crater bottom
            var ejecta = 0.2f + r3.X * 5.9f; //amount of radius used by ejecta
            var ejectamax = (ejecta + 1.0f);
            a *= ejectamax;

            var basec = 1.0f - FloatUtil.Saturate(a / (ejectamax * 0.5f));
            var basef = (bottom - 2.0f) * basec * 0.2f;

            var enpos = id + rp * (100.0f + 50.0f * r2.Z);// *N;
            var rnpos = id + Vector3.Normalize(rp) * (5.0f + 20.0f * r1.Z); //sample position for radial noise
            var extranoise = IQNoise3DALU(enpos) * 0.4f + 0.6f;
            var radialnoise = IQNoise3DALU(rnpos) * 0.5f + 0.5f;
            var ejh = radialnoise * extranoise * 1.0f;
            var eju = basec * 0.75f;
            var eju2 = MathF.Pow(eju, shape);
            var ejv = eju2 * ejh;
            var ejb = FloatUtil.Saturate(eju2 * extranoise);
            //var eja = FloatUtil.Saturate(eju * extranoise);

            if (a > 1)
            {
                return new Vector4(ejv, ejb, age * ejb, basef);//1-ejb+ejb*age
            }
            else if (a > rima)
            {
                var rimu = FloatUtil.Saturate((1.0f - a) / (1.0f - rima));
                var rimu2 = MathF.Pow(rimu, shape);
                var rimu2i = 1.0f - rimu2;
                var rimv = FloatUtil.Saturate(rimu2 * rimh + ejv * rimu2i); //max(rimu2 * (rimh), ejv*rimu2i);
                var rimf = FloatUtil.Saturate(rimu2 + ejb * rimu2i); // max(rimu2, ejb*rimu2i);
                return new Vector4(rimv, rimf, age/*+(1-age)*(1-rimb)*/, basef);
            }
            else if (a > rimaw)
            {
                return new Vector4(rimh, 1.0f, age, basef);
            }
            else if (a > rimb)
            {
                var hrange = rimh - bottom; //height range
                var rimi = FloatUtil.Saturate((a - rimb) / (rimaw - rimb));
                var rimu = rimi * rimi * rimi;
                var rimj = rimu * hrange;
                return new Vector4(bottom + rimj, 1.0f, age, basef);
            }
            else return new Vector4(bottom, 1.0f, age, basef);
        }




    }



}
