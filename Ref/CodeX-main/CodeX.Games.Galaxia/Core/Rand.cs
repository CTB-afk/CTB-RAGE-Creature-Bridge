using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Core
{
    //https://docs.oracle.com/javase/6/docs/api/java/util/Random.html

    public struct Rand
    {
        public long Seed;

        public Rand(long seed)
        {
            Seed = seed;
        }
        public Rand(in Seed seed)
        {
            Seed = seed.Hash64();
        }

        public uint Next(int bits)
        {
            Seed = (Seed * 0x5DEECE66D + 0xB) & ((1L << 48) - 1);
            return (uint)(Seed >> (48 - bits));
        }
        public uint NextUInt()
        {
            return Next(32);
        }
        public int NextInt()
        {
            return (int)Next(32);
        }
        public int NextInt(int n)//return a value from 0 to (n-1) 
        {
            if (n <= 0) return 0;

            if ((n & -n) == n) return (int)((n * (long)(int)Next(31)) >> 31);  // i.e., n is a power of 2

            int bits, val;
            do
            {
                bits = (int)Next(31);
                val = bits % n;
            } while (bits - val + (n - 1) < 0);
            return val;
        }
        public ulong NextULong()
        {
            return (((ulong)Next(32)) << 32) + Next(32);
        }
        public long NextLong()
        {
            return (long)NextULong();
        }
        public bool NextBool()
        {
            return Next(1) != 0;
        }
        public float NextFloat()//from 0.0f to 1.0f
        {
            return Next(24) / (float)(1 << 24);
        }
        public float NextSignedUnitFloat()
        {
            var b = Next(25);
            return (((b & 1) == 1) ? -1.0f : 1.0f) * ((b >> 1) / (float)(1 << 24));
        }
        public double NextDouble()//from 0.0 to 1.0
        {
            return (((long)Next(26) << 27) + Next(27)) / (double)(1 << 53);
        }

        public float NextFloat(float min, float max)
        {
            return min + NextFloat() * (max - min);
        }
        public float NextFloatExp(float minExp, float maxExp)//natural exponent: e^min - e^max
        {
            return MathF.Exp(NextFloat(minExp, maxExp));
        }
        public float NextFloatPow(float minExp, float maxExp)//power 10 exponent: 10^min - 10^max
        {
            return MathF.Pow(10, NextFloat(minExp, maxExp));
        }

        public Vector3L NextVector3L()
        {
            return new Vector3L(NextLong(), NextLong(), NextLong());
        }
        public Vector2 NextVector2()
        {
            return new Vector2(NextSignedUnitFloat(), NextSignedUnitFloat());
        }
        public Vector2 NextVector2(Vector2 min, Vector2 max)
        {
            return new Vector2(NextFloat(min.X, max.X), NextFloat(min.Y, max.Y));
        }
        public Vector3 NextVector3()
        {
            return new Vector3(NextSignedUnitFloat(), NextSignedUnitFloat(), NextSignedUnitFloat());
        }
        public Vector3 NextVector3(Vector3 min, Vector3 max)
        {
            return new Vector3(NextFloat(min.X, max.X), NextFloat(min.Y, max.Y), NextFloat(min.Z, max.Z));
        }
        public Vector4 NextVector4()
        {
            return new Vector4(NextSignedUnitFloat(), NextSignedUnitFloat(), NextSignedUnitFloat(), NextSignedUnitFloat());
        }
        public Vector4 NextVector4(Vector4 min, Vector4 max)
        {
            return new Vector4(NextFloat(min.X, max.X), NextFloat(min.Y, max.Y), NextFloat(min.Z, max.Z), NextFloat(min.W, max.W));
        }
        public ColourF NextColourF()
        {
            return new ColourF(NextFloat(), NextFloat(), NextFloat(), NextFloat());
        }
        public ColourF NextColourF(ColourF min, ColourF max)
        {
            return new ColourF(NextFloat(min.Red, max.Red), NextFloat(min.Green, max.Green), NextFloat(min.Blue, max.Blue), NextFloat(min.Alpha, max.Alpha));
        }

        public Quaternion NextQuaternion()
        {
            //stolen from http://mathproofs.blogspot.com.au/2005/05/uniformly-distributed-random-unit.html
            float t0 = 6.2831853f * NextFloat();
            float t1 = MathF.Acos(NextSignedUnitFloat());
            float t2 = 0.5f * (3.1415926f * NextFloat() + MathF.Asin(NextFloat()) + 1.570796326f);
            float s0 = MathF.Sin(t0);
            float s1 = MathF.Sin(t1);
            float s2 = MathF.Sin(t2);
            float c0 = MathF.Cos(t0);
            float c1 = MathF.Cos(t1);
            float c2 = MathF.Cos(t2);
            var q = new Quaternion(s0 * s1 * s2, c0 * s1 * s2, c1 * s2, c2);
            return Quaternion.Normalize(q);
        }

    }
}
