using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using System;
using System.Numerics;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Core.Utilities
{
    public class Noise
    {
        public static NoisePermutation Perm = NoisePermutation.Create((int)JenkHash.GenHash("CodeX"));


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
    }




    public class NoisePermutation : Texture
    {
        public static NoisePermutation Create(int seed)
        {
            var pc = 256 * 256;
            var rc = 256 * 256 * 2;
            var bc = 256 * 256 * 4;
            var d = new byte[bc];
            var n = new byte[rc];
            var r = new Random(seed);
            r.NextBytes(n);
            for (int i = 0; i < pc; i++)
            {
                var i4 = i * 4;
                d[i4 + 0] = n[i * 2];
                d[i4 + 2] = n[i * 2 + 1];
            }
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    var x2 = (x - 37) & 255;
                    var y2 = (y - 17) & 255;
                    var i4 = (x + y * 256) * 4;
                    var n4 = (x2 + y2 * 256) * 4;
                    d[i4 + 1] = d[n4 + 0];
                    d[i4 + 3] = d[n4 + 2];
                }
            }
            var p = new NoisePermutation();
            p.Format = TextureFormat.A8B8G8R8;
            p.Sampler = TextureSampler.LinearWrap;
            p.Width = 256;
            p.Height = 256;
            p.Depth = 1;
            p.Stride = 4;
            p.MipLevels = 1;
            p.Data = d;
            p.Name = "CodeX Noise Permutation";
            return p;
        }

        [MI(MO.AggressiveInlining)] public Vector4 Sample(in Vector2 uv)
        {
            var d = Data;
            var iuv = uv.Floor();
            var fuv = uv - iuv;
            var buv = Vector2.One - fuv;
            var x0 = ((int)iuv.X) & 255;
            var y0 = ((int)iuv.Y) & 255;
            var x1 = (x0 + 1) & 255;
            var y1 = (y0 + 1) & 255;
            var i00 = (x0 + y0 * 256) * 4;
            var i01 = (x0 + y1 * 256) * 4;
            var i10 = (x1 + y0 * 256) * 4;
            var i11 = (x1 + y1 * 256) * 4;
            var f00 = new Vector4(d[i00], d[i00 + 1], d[i00 + 2], d[i00 + 3]) / 255.0f;
            var f01 = new Vector4(d[i01], d[i01 + 1], d[i01 + 2], d[i01 + 3]) / 255.0f;
            var f10 = new Vector4(d[i10], d[i10 + 1], d[i10 + 2], d[i10 + 3]) / 255.0f;
            var f11 = new Vector4(d[i11], d[i11 + 1], d[i11 + 2], d[i11 + 3]) / 255.0f;
            var bx0 = (f00 * buv.X) + (f10 * fuv.X);
            var bx1 = (f01 * buv.X) + (f11 * fuv.X);
            var by0 = (bx0 * buv.Y) + (bx1 * fuv.Y);
            return by0;
        }
        [MI(MO.AggressiveInlining)] public Vector2 SampleRG(in Vector2 uv)
        {
            var d = Data;
            var iuv = uv.Floor();
            var fuv = uv - iuv;
            var buv = Vector2.One - fuv;
            var x0 = ((int)iuv.X) & 255;
            var y0 = ((int)iuv.Y) & 255;
            var x1 = (x0 + 1) & 255;
            var y1 = (y0 + 1) & 255;
            var i00 = (x0 + y0 * 256) * 4;
            var i01 = (x0 + y1 * 256) * 4;
            var i10 = (x1 + y0 * 256) * 4;
            var i11 = (x1 + y1 * 256) * 4;
            var f00 = new Vector2(d[i00], d[i00 + 1]) / 255.0f;
            var f01 = new Vector2(d[i01], d[i01 + 1]) / 255.0f;
            var f10 = new Vector2(d[i10], d[i10 + 1]) / 255.0f;
            var f11 = new Vector2(d[i11], d[i11 + 1]) / 255.0f;
            var bx0 = (f00 * buv.X) + (f10 * fuv.X);
            var bx1 = (f01 * buv.X) + (f11 * fuv.X);
            var by0 = (bx0 * buv.Y) + (bx1 * fuv.Y);
            return by0;
        }
        [MI(MO.AggressiveInlining)] public Vector2 SampleRG(double u, double v)
        {
            var d = Data;
            var fu = Math.Floor(u);
            var fv = Math.Floor(v);
            var iuv = new Vector2((float)fu, (float)fv);
            var fuv = new Vector2((float)(u - fu), (float)(v - fv));
            var buv = Vector2.One - fuv;
            var x0 = ((int)iuv.X) & 255;
            var y0 = ((int)iuv.Y) & 255;
            var x1 = (x0 + 1) & 255;
            var y1 = (y0 + 1) & 255;
            var i00 = (x0 + y0 * 256) * 4;
            var i01 = (x0 + y1 * 256) * 4;
            var i10 = (x1 + y0 * 256) * 4;
            var i11 = (x1 + y1 * 256) * 4;
            var f00 = new Vector2(d[i00], d[i00 + 1]) / 255.0f;
            var f01 = new Vector2(d[i01], d[i01 + 1]) / 255.0f;
            var f10 = new Vector2(d[i10], d[i10 + 1]) / 255.0f;
            var f11 = new Vector2(d[i11], d[i11 + 1]) / 255.0f;
            var bx0 = (f00 * buv.X) + (f10 * fuv.X);
            var bx1 = (f01 * buv.X) + (f11 * fuv.X);
            var by0 = (bx0 * buv.Y) + (bx1 * fuv.Y);
            return by0;
        }

    }


}
