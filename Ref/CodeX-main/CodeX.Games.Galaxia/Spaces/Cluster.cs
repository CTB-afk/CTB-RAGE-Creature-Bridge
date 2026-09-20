using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Cluster : Space
    {
        public ClusterData Data;

        public Cluster(Space parent, in Seed seed) : base(SpaceType.Cluster, parent, true, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));
        }


        public static void Generate(in Seed seed, ref ClusterData d)
        {
            //generate the cluster data.

            //cluster types:
            //Open - usually in galaxy spiral arms, usually up to a few thousand stars, often up to 30ly across, young (usually <1Gyr old), 1k-10k in milky way 
            //Globular - spherical, in galaxy halo (sphere), 10k to millions of stars, usually very old yellow/red smaller stars, 160+ in milky way

            //Super (open) - bright star birth regions, huge open clusters, often in HII regions, globular cluster precursors (10^17m / 100ly)
            //Embedded (open) - in a nebula. usually young stars formed from the surrounding nebula. 

            //(huge globular clusters could get to ~300lyr across. but usually they are less than ~120lyr across. orbit near galaxy edge) 
            //(open clusters corona is usually ~40lyr across. about 10x more common than globulars!)

            var rnd = new Rand(seed);
            //var ph = seed.Parent;
            var s = (float)seed.Scale;
            var scale = s * 0.02f * 1e14f;// (float)SpaceTypes.GetMinNodeSize(SpaceType.Galaxy);
            var globular = ((seed.Scale & 1) == 1);

            //what size range does a cluster have? assume parent is a galaxy...
            var width = rnd.NextFloat(scale * 0.2f, scale * 1.0f);
            var height = rnd.NextFloat(width * 0.9f, width);
            var tempval = rnd.NextFloat();//temperature randomizer
            var multval = rnd.NextFloat();//colour mult randmoizer
            var shineval = rnd.NextFloat();

            var tempmin = 2000.0f;
            var temprng = 1000.0f;
            var multmin = 4.0f;
            var multrng = 2.0f;

            //var colour = new Colour4(1.0f, 0.1f, 0.1f, 1.0f);
            if (globular)
            {
                //globular cluster
                //temp = 1000.0f + (d.Class.X * 2000.0f);
                //cmult = 4.0f + (d.Class.Y * 2.0f);
                //shine *= 1.2f;
                //cmult *= 0.75f;
            }
            else
            {
                //open cluster 
                //colour = C4F(0.1f, 0.1f, 1.0f, 1.0f);
                //temp = 30000.0f + (d.Class.X * 100000.0f);
                //cmult = 5.0f + (d.Class.Y * 5.0f);
                tempmin = 30000.0f;
                temprng = 200000.0f;
                multmin = 3.0f;
                multrng = 6.0f;
            }

            var temp = tempmin + FloatUtil.Saturate(tempval) * temprng;
            var cmult = multmin + FloatUtil.Saturate(multval) * multrng;


            d.Size = new Vector2(width, height);
            d.TemperatureData = new Vector2(temp, cmult);
            d.Orientation = rnd.NextQuaternion();
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(d.Orientation));

            d.ClusterType = globular ? rnd.NextFloat(0.95f, 1.0f) : rnd.NextFloat(0.0f, 0.1f);
            d.AuraDensity = globular ? rnd.NextFloat(0.5f, 1.5f) : rnd.NextFloat(0.05f, 0.3f);
            d.PrimaryDensity = globular ? rnd.NextFloat(0.1f, 0.5f) : rnd.NextFloat(0.01f, 1.0f);
            d.PrimarySpread = globular ? rnd.NextFloat(0.3f, 0.75f) : rnd.NextFloat(0.5f, 1.0f);

            d.Base.PointColour = SpaceUtils.TemperatureColour(temp, cmult);
            d.Base.PointColour.Red += 0.1f;
            d.Base.PointShine = 0.005f + 0.005f * shineval;
            d.Base.PointSize = d.Size.X;
            d.Base.Radius = new Vector3(Math.Max(d.Size.X, d.Size.Y)).Length(); // d.Size.x;// //BUG? which scale to use??
            d.Base.SpaceSize = d.Size.X;
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new ClusterData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }

    }


    public struct ClusterData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //how this cluster is oriented in the galaxy
        public Quaternion OrientationInv; //inverse orientation...
        public Vector2 Size;
        public Vector2 TemperatureData;
        public float ClusterType;//0=open, 1=globular
        public float AuraDensity;//density of small stars
        public float PrimaryDensity;//density of big stars
        public float PrimarySpread;//distance of big stars from cluster center
    }

    public enum ClusterType : byte
    {
        Open = 0,
        Globular = 1,
    }
    public static class ClusterTypes
    {
        public static string Format(ClusterType type, in Seed seed)
        {
            switch (type)
            {
                default: return "Unknown";
                case ClusterType.Open: return "Open";
                case ClusterType.Globular: return "Globular";
            }
        }
    }

}
