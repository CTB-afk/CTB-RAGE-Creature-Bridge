using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Universe : Space
    {

        public Universe(GalaxiaGame game) : base(SpaceType.Universe, null, false, false)
        {
            Game = game;
            Seed = new Seed() { Type = (long)SpaceType.Universe };
            SetSize(4611686018427387904L);
        }

        public override void InitNode(SpaceNode node)
        {
            var pos = node.Seed.Position;
            var special = (pos == new Vector3L(MinNodeSize));
            var octants = new UniverseNodeOctants();
            var ohsize = MinNodeSize / 2;
            var ohsizen = -ohsize;
            var opos = new Vector3L();
            var itemcount = (special ? 3 : 0);
            for (int i = 0; i < 8; i++)
            {
                opos.X = pos.X + (((i & 1) == 0) ? ohsizen : ohsize);
                opos.Y = pos.Y + (((i & 2) == 0) ? ohsizen : ohsize);
                opos.Z = pos.Z + (((i & 4) == 0) ? ohsizen : ohsize);
                var oupos = opos.ToVector3() * 0.00000001f;
                var odensity = Density(ref oupos);
                var ocount = (int)(odensity * odensity * 512.0f);
                octants.SetCount(i, ocount);
                octants.SetPos(i, ref opos);
                itemcount += ocount;
            }

            if (itemcount <= 0) return;

            var rnd = new Rand(node.Seed);
            var sc = 0; //satellite count
            var fic = (float)itemcount;
            Vector3L np, pp = Vector3L.Zero; //new position, parent position
            float ns, ps = 0.0f; //new size, parent size
            float scs; //satellite count scaling
            float octsize = ohsize;
            float minGalaxySize = 10000.0f;
            float galaxySizeRange = 100000.0f;
            float minEllipticalSize = 100000.0f;
            float ellipticalSizeRange = 400000.0f;
            float ellipticalSatelliteChance = 0.01f;
            float satelliteCountSizeDivisor = 20000.0f;
            float maxSatellites = 8.0f;
            float maxSatelliteDist = 500000.0f;
            float minSatelliteSize = 1000.0f;
            float maxSatelliteSizeBase = 20000.0f;

            var o = 0;
            var ocnt = 0;
            var seeds = new Seed[itemcount];
            for (int i = 0; i < itemcount; i++)
            {
                if ((i == 0) && special)//create milky way
                {
                    seeds[i] = Galaxy.MilkyWaySeed;
                    sc = 2;
                    ps = seeds[i].Scale;
                    continue;
                }

                var p = rnd.NextVector3();
                if (sc == 0)
                {
                    np = octants.GetPos(o);// pos;
                    np.Add(p, octsize);
                    scs = 1.0f;
                    ns = rnd.NextFloat();
                    if (ns > 0.99f)//really big galaxy - elliptical
                    {
                        ns = (ns - 0.99f) * 100.0f;
                        ns = ns * ns * ns * ns;
                        ns = ns * ellipticalSizeRange + minEllipticalSize;
                        scs = ellipticalSatelliteChance; //less satellites for ellipticals
                    }
                    else//regular size
                    {
                        ns = ns * ns * ns;
                        ns = ns * galaxySizeRange + minGalaxySize;
                    }
                    pp = np;
                    ps = ns;
                    sc = (int)rnd.NextFloat(0.0f, Math.Min(fic, Math.Min(scs * ns / satelliteCountSizeDivisor, maxSatellites)));
                    seeds[i].Scale = (long)ns;
                }
                else
                {
                    np = pp;
                    np.Add(p, Math.Min(ps * 1.5f, maxSatelliteDist));
                    var pn = Vector3.Normalize(p);
                    np.Add(pn, ps * 1.75f); //don't go inside the parent! 
                    ns = rnd.NextFloat(minSatelliteSize, Math.Min(ps * 0.3f, maxSatelliteSizeBase)); //satellite galaxy size distribution
                    seeds[i].Scale = (long)ns;
                    sc--;
                }
                seeds[i].Type = (long)SpaceType.Galaxy;
                seeds[i].Position = np;
                seeds[i].Parent = 0L;

                ocnt++;
                if (ocnt >= octants.GetCount(o))
                {
                    ocnt = 0;
                    o++;
                    if (o > 7) o = 7;
                }
            }
            node.ItemSeeds = seeds;

            node.CreateItemsData();

        }


        public float Density(ref Vector3 pos)
        {
            var d = FloatUtil.Saturate(NoiseEx.IQNoise3DFBM(pos * 2.9f, 2, 2.16f, 1.0f) * 1.3f - 0.6f);
            d += FloatUtil.Saturate(NoiseEx.IQNoise3DFBM(pos * 1.337f, 2, 1.97f, 1.0f) * 0.9f - 0.5f);
            return d;
        }



        private struct UniverseNodeOctants
        {
            //purely to optimise performance so arrays don't need to be allocated
            public Vector3L P0;
            public Vector3L P1;
            public Vector3L P2;
            public Vector3L P3;
            public Vector3L P4;
            public Vector3L P5;
            public Vector3L P6;
            public Vector3L P7;
            public int C0;
            public int C1;
            public int C2;
            public int C3;
            public int C4;
            public int C5;
            public int C6;
            public int C7;
            public Vector3L GetPos(int i)
            {
                switch (i)
                {
                    default:
                    case 0: return P0;
                    case 1: return P1;
                    case 2: return P2;
                    case 3: return P3;
                    case 4: return P4;
                    case 5: return P5;
                    case 6: return P6;
                    case 7: return P7;
                }
            }
            public int GetCount(int i)
            {
                switch (i)
                {
                    default:
                    case 0: return C0;
                    case 1: return C1;
                    case 2: return C2;
                    case 3: return C3;
                    case 4: return C4;
                    case 5: return C5;
                    case 6: return C6;
                    case 7: return C7;
                }
            }
            public void SetPos(int i, ref Vector3L p)
            {
                switch (i)
                {
                    case 0: P0 = p; break;
                    case 1: P1 = p; break;
                    case 2: P2 = p; break;
                    case 3: P3 = p; break;
                    case 4: P4 = p; break;
                    case 5: P5 = p; break;
                    case 6: P6 = p; break;
                    case 7: P7 = p; break;
                }
            }
            public void SetCount(int i, int c)
            {
                switch (i)
                {
                    case 0: C0 = c; break;
                    case 1: C1 = c; break;
                    case 2: C2 = c; break;
                    case 3: C3 = c; break;
                    case 4: C4 = c; break;
                    case 5: C5 = c; break;
                    case 6: C6 = c; break;
                    case 7: C7 = c; break;
                }
            }
        }



        public override void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            base.GetPrimaryLightSources(pos, out l1, out l2);
            l1.Colour = new ColourF(0.1f, 0.1f, 0.1f, 1);
            l1.ColourFiltered = l1.Colour;
        }

    }
}
