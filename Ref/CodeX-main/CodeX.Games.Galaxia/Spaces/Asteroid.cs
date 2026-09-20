using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Asteroid : Space
    {
        public AsteroidData Data;

        public Asteroid(Space parent, in Seed seed) : base(SpaceType.Asteroid, parent, false, true)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));
        }

        public static void Generate(in Seed seed, ref AsteroidData d)
        {
            //generate the asteroid data.


            var rnd = new Rand(seed);
            //var ph = seed.Parent;
            var s = (float)seed.Scale;
            var scale = s * 0.01f;// *(float)AsteroidBelt::GetMinNodeSize();


            //what size range does an asteroid have?
            var sizex = rnd.NextFloat(scale * 1.0f, scale * 2.0f);
            var sizey = rnd.NextFloat(scale * 1.0f, scale * 2.0f);
            var size = Math.Max(sizex, sizey);
            var nseed = rnd.NextFloat(0.0f, 10.0f);
            var systsize = size;
            var pointshine = rnd.NextFloat(0.02f, 0.025f) * 1.4f;
            var colour = new ColourF(2.0f, 2.0f, 2.0f, 1.0f);


            d.Size = new Vector2(sizex, sizey);
            d.Class = new Vector2(0.0f, 0.0f);
            d.Colour = colour;
            d.Orientation = rnd.NextQuaternion();
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(d.Orientation));
            d.Mass = d.Size.Length(); //...not really right
            d.SystemSize = systsize;
            d.PointShine = pointshine;


            d.Base.PointColour = d.Colour;
            d.Base.PointShine = d.PointShine;
            d.Base.PointSize = d.SystemSize * 9.0f;
            d.Base.Radius = d.SystemSize * 5.0f;
            d.Base.SpaceSize = d.SystemSize;
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new AsteroidData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }

    }

    public struct AsteroidData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //Orientation of rotational momentum axis
        public Quaternion OrientationInv; //Inverse of rotational momentum axis
        public Vector2 Size; //x: major radius
        public Vector2 Class; //TODO
        public ColourF Colour;
        public float Mass; //in kg
        public float NoiseSeed; //0-10
        public float SystemSize;
        public float PointShine;
    }

}
