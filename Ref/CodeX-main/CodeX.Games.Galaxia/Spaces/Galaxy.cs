using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Shaders;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Galaxy : Space
    {
        public GalaxyData Data;

        public Galaxy(Space universe, in Seed seed) : base(SpaceType.Galaxy, universe, true, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 1000000000000.0f));
            Orientation = Data.Orientation;
            OrientationInv = Data.OrientationInv;
            Piece = GalaxyPiece.Piece;
            LodNodes = true;
            LodNodesDistMin = Data.Base.Radius;
            LodNodesDistMax = Data.Base.Radius * 50;
            UpdateBounds();
        }

        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Data.Base.Radius;
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

        public static void Generate(in Seed seed, ref GalaxyData d)
        {
            var rnd = new Rand(seed);
            var size = (float)seed.Scale;
            var barfactor = MathF.Pow(rnd.NextFloat(), 2.0f) * 0.7f;
            var warpfactor = 0.01f;
            var offsetfactor = 0.05f;
            var glowparticlesize = size * rnd.NextFloat(0.04f, 0.06f);// 0.05f;
            var dustparticlesize = size * rnd.NextFloat(0.01f, 0.025f);//  0.0175f;
            var dustinnerrad = rnd.NextFloat(0.005f, 0.01f);
            var coreactivity = FloatUtil.Saturate(MathF.Pow(rnd.NextFloat(), 15.0f) * 2.0f - 1.0f);
            var bulgecolour = rnd.NextColourF(new ColourF(0.26f, 0.20f, 0.12f, 1.0f), new ColourF(0.32f, 0.26f, 0.18f, 1.0f));
            var auracolour = rnd.NextColourF(new ColourF(0.1f, 0.15f, 0.22f, 0.08f), new ColourF(0.15f, 0.19f, 0.29f, 0.1f));
            var dustcolour = rnd.NextColourF(new ColourF(0.4f, 0.2f, 0.08f, 0.5f), new ColourF(0.5f, 0.45f, 0.17f, 0.9f));
            var jetcolour = rnd.NextColourF(new ColourF(0.4f, 0.5f, 1.0f, 0.4f), new ColourF(0.5f, 0.6f, 1.1f, 0.9f));

            GalaxyType type;
            float height;
            float irregularity;
            float glowdens;
            float dustdens;
            if (size < 20000.0f) //small irregular galaxy
            {
                type = GalaxyType.Irregular;
                height = rnd.NextFloat(size * 0.1f, size * 0.9f);
                glowdens = rnd.NextFloat(0.7f, 1.0f);
                dustdens = rnd.NextFloat(0.2f, 0.7f);
                barfactor *= 0.01f;
                irregularity = rnd.NextFloat(0.75f, 1.0f);
                warpfactor = rnd.NextFloat(1.5f, 10.0f) * irregularity;
                offsetfactor = rnd.NextFloat(0.2f, 0.8f) * irregularity;
                dustparticlesize *= 3.0f;
                auracolour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
                bulgecolour = bulgecolour * 0.75f;
                dustinnerrad += 0.01f;
            }
            else if (size < 120000.0f) //mid-sized spiral galaxy
            {
                if (barfactor < 0.05f) type = GalaxyType.UnbarredSpiral;
                else if (barfactor < 0.35f) type = GalaxyType.IntermediateSpiral;
                else type = GalaxyType.BarredSpiral;
                height = rnd.NextFloat(3000.0f, size * 0.35f);
                glowdens = rnd.NextFloat(0.7f, 1.0f);
                dustdens = rnd.NextFloat(0.7f, 1.0f);
                warpfactor *= MathF.Pow((40000.0f / size), 4) * rnd.NextFloat(0.05f, 0.15f);// 0.1f;
                offsetfactor += MathF.Pow((20000.0f / size), 4) * rnd.NextFloat(0.0f, 0.25f);
                irregularity = FloatUtil.Saturate(warpfactor + offsetfactor);
            }
            else //large elliptical galaxy
            {
                type = GalaxyType.Elliptical;
                height = rnd.NextFloat(size * 0.3f, size * 0.9f);
                glowdens = FloatUtil.Saturate(MathF.Pow(rnd.NextFloat(), 3) - 0.7f);
                dustdens = FloatUtil.Saturate(MathF.Pow(rnd.NextFloat(), 3) - 0.4f);
                auracolour = rnd.NextColourF(new ColourF(0.26f, 0.20f, 0.12f, 0.08f), new ColourF(0.32f, 0.26f, 0.18f, 0.1f)) * 0.7f;
                bulgecolour = bulgecolour * 0.7f;
                dustparticlesize *= 0.5f;
                warpfactor *= rnd.NextFloat(0.75f, 1.25f);
                offsetfactor *= rnd.NextFloat(0.75f, 1.25f);
                irregularity = rnd.NextFloat() * 0.1f;
                dustinnerrad *= 5.0f;
                coreactivity *= 2.0f;
            }

            float variation = rnd.NextFloat(1000.0f, 2000.0f);
            float maxWidth = size - variation;
            float maxHeight = height - variation;
            float bulgeWidth = rnd.NextFloat(maxHeight, Math.Max(maxHeight, maxWidth * 0.3f));
            float bulgeHeight = rnd.NextFloat(bulgeWidth * 0.25f, maxHeight);

            d.Type = type;
            d.CoreActivity = coreactivity;
            d.Orientation = rnd.NextQuaternion();
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(d.Orientation));
            d.Size = new Vector2(size, height);
            d.BulgeSize = new Vector2(bulgeWidth, bulgeHeight);
            d.BulgeColour = bulgecolour;
            d.JetColour = jetcolour;
            d.AuraColour = auracolour;
            d.DustColour = dustcolour;
            d.Collision = new Vector4(0.0f); //todo
            d.WarpFactors = rnd.NextVector4(new Vector4(0.0f), new Vector4(1.0f)) * warpfactor;
            d.OffsetFactors = rnd.NextVector4(new Vector4(0.0f), new Vector4(1.0f)) * offsetfactor;
            d.Age = rnd.NextFloat();
            d.BarAmount = barfactor;
            d.SpiralAmount = rnd.NextFloat();
            d.Irregularity = irregularity;
            d.InnerTemp = rnd.NextFloat(1500.0f, 4000.0f);
            d.OuterTemp = rnd.NextFloat(10000.0f, 50000.0f);
            d.InnerTempRad = rnd.NextFloat(0.0f, 0.2f);
            d.OuterTempRad = rnd.NextFloat(0.6f, 1.0f);
            d.SpiralEllipse = rnd.NextFloat(0.6f, 0.8f);
            d.SpiralAngle = rnd.NextFloatExp(0.6f, 3.3f); //todo. proper distribution
            d.SpiralBranchAmt = rnd.NextFloat(0.0f, 0.5f);
            d.SpiralBranchRad = rnd.NextFloat(0.05f, 0.5f); //todo..
            d.SpiralBranchAngle = rnd.NextFloat(-d.SpiralAngle, d.SpiralAngle);
            d.GlowParticleSize = glowparticlesize;
            d.GlowInnerRad = rnd.NextFloat(0.0f, 0.05f); //todo, higher chance
            d.GlowOuterRad = rnd.NextFloat(0.8f, 0.99f);
            d.GlowCurve = 0.5f + rnd.NextFloat();
            d.GlowDensity = glowdens;
            d.GlowSpiralAmt = 0.5f + rnd.NextFloat();
            d.DustParticleSize = dustparticlesize;
            d.DustInnerRad = dustinnerrad;
            d.DustOuterRad = rnd.NextFloat(0.8f, 0.99f);
            d.DustCurve = 0.5f + rnd.NextFloat();
            d.DustDensity = dustdens;
            d.DustSpiralAmt = 0.5f + rnd.NextFloat();
            d.DustOffset = rnd.NextFloat(0.05f, 0.2f);
            d.JetInnerOffset = rnd.NextFloat(0.01f, 0.4f);
            d.JetLength = rnd.NextFloat(0.6f, 1.2f);
            d.JetRadius = rnd.NextFloat(0.01f, 0.03f);
            d.JetRotation = rnd.NextFloat(7.0f, 27.0f);

            d.Base.PointColour = (d.BulgeColour) * 2;// 5.2631578f;
            d.Base.PointColour.Red += 0.1f;
            d.Base.PointShine = 0.05f;// *min(d.Size.X / 100000.0f, 2.0f);// (d.BulgeSize.x / d.Size.x);
            d.Base.PointSize = d.Size.X;// d.BulgeSize.x * 6.0f;
            d.Base.Radius = d.Size.X;// new Vector3(Math.Max(d.Size.X, d.Size.Y)).Length(); // d.Size.x;// //BUG? which scale to use??
            d.Base.SpaceSize = d.Size.X * 1.5f;
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new GalaxyData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }

        public override void InitNode(SpaceNode node)
        {
            var utgScale = 1e12f;// SpaceTypes.GetMetersPerUnit(SpaceType.Universe) / SpaceTypes.GetMetersPerUnit(SpaceType.Galaxy);
            var gtuScale = 0.000000000001f;
            var gpos = node.Seed.Position.ToVector3() * gtuScale; //gtuScale (for some reason this is in universe units)
            var root = (node.Seed.Position == Vector3L.Zero);
            var nss = node.Seed.Scale;

            if (gpos.Length() > (Data.Size.X * 1.05f)) return;//don't put things in nodes outside the galaxy..

            var ss = nss / SpaceTypes.GetMinNodeSize(SpaceType.Galaxy);
            var noisecoord = gpos * (1.0f / Data.Size.X);
            var noiseval = NoiseEx.IQNoise3DFBM(noisecoord, 2, 2.87f, 0.5f);
            var warpdir = gpos.GetSafeNormal();
            var warpamt = nss * gtuScale;
            var smpcoord = gpos - warpdir * (warpamt * noiseval);

            var density = GalaxyDensity(ref smpcoord, ref Data, out var bulgeFactor);
            if (root)
            {
                //itemcount needs adjustment for small galaxies.
                var s = nss * gtuScale;
                var factor = MathF.Pow(FloatUtil.Saturate(s / 35000.0f), 1);
                density *= factor;
            }
            else if (ss >= 64)
            {
                //avoid creating too much density in really large galaxies
                density *= 0.1f;
            }

            var itemCount = Math.Min(((int)(density * 128.0f)), 128);//TODO: increase this?
            if (root && itemCount == 0)
            {
                itemCount = 1; //need that black hole! :P
            }



            var ic = itemCount;
            if (ic <= 0) return;

            var rnd = new Rand(node.Seed);
            var parentHash = SeedHash;
            //var dustdens = Data.DustDensity;
            //var s = ss;//node.Seed.Scale / SpaceTypes.GetMinNodeSize(SpaceType.Galaxy);
            var sc = utgScale;
            var level1 = root;// node.Seed.Position == Vector3L.Zero;
            var lastp = Vector3.Zero;
            var n = 0;
            var sinfo = new StarSeedInfo();
            sinfo.NodeScale = (byte)BitUtil.FindHighestBit((uint)ss);
            var ninfo = new NebulaSeedInfo();
            ninfo.NodeScale = sinfo.NodeScale;
            var nebstar = false;


            var l = ic - 1;
            var seeds = new Seed[ic];
            for (var i = 0; i < ic; i++)
            {
                bool notlast = (i != l);
                var st = SpaceType.Star;
                var p = rnd.NextVector3();
                var pp = node.Seed.Position;
                var ssi = Math.Min(ss, 1024L);

                var typeval = rnd.NextFloat();
                var v1 = rnd.NextFloat();
                //var v2 = Rnd.NextFloat();
                //var v3 = Rnd.NextFloat();

                if (level1)//root node
                {
                    if (n == 0)
                    {
                        //SMBH - galaxy core
                        //build the star seed scale value for the black hole.

                        sinfo.StarType = StarType.BlackHole;

                        if (v1 > 0.9f) //active core with a companion
                        {
                            sinfo.StarSubType = (StarType)(int)rnd.NextFloat(1.0f, 8.9f);
                            sinfo.Temperature = (ushort)rnd.NextFloat(20.0f, 400.0f);
                        }
                        else //lone inactive SMBH
                        {
                            sinfo.StarSubType = StarType.None;
                            sinfo.Temperature = (ushort)rnd.NextFloat(5.0f, 20.0f);
                        }

                        sinfo.Age = (ushort)rnd.NextFloat(10000.0f, 13500.0f);
                        sinfo.Flags = StarSeedFlags.None;

                        ssi = sinfo.ScaleValue;


                        //(old version!)
                        //ssi = galaxy->Seed.Scale; //SMBH gets galaxy's scale for size calc purposes


                    }
                    else if (n == 1)
                    {
                        st = SpaceType.Cluster; //cluster around SMBH
                        ssi++;
                    }
                    else
                    {
                        if (typeval < 0.0f)//########### huge nebulae disabled
                        {
                            //biggest diffuse nebulae
                            st = SpaceType.Nebula;

                            //use H-II region positioning with offset
                            p = TopLevelPositioning(n, ref Data) + p * 0.005f * Data.Size.X;
                            pp.Add(p, sc);

                        }
                        else
                        {
                            //biggest clusters
                            st = SpaceType.Cluster;

                            if (typeval > 0.8f)
                            {
                                //big globular clusters
                                ssi++; //globular clusters get odd scale values..

                                //distribute through the sphere...
                                var theta = MathF.PI * (p.X + 1.0f);
                                var phi = MathF.Acos(p.Y);
                                var sp = new Vector3(MathF.Sin(phi) * MathF.Cos(theta), MathF.Sin(phi) * MathF.Sin(theta), p.Y) * (p.Z * 0.5f + 0.5f);
                                p = sp * 1.1f;

                                pp.Add(p, (float)node.Seed.Scale);
                            }
                            else
                            {
                                //H-II region positioning - big open clusters
                                p = TopLevelPositioning(n, ref Data) + p * 0.01f * Data.Size.X;
                                pp.Add(p, sc);
                            }
                        }
                    }
                }
                else
                {
                    if ((nebstar == false) && notlast && (typeval < 0.015f))//0.01
                    {
                        //small to medium nebulae - eg supernova remnants, planetary nebulae, small HII regions
                        st = SpaceType.Nebula;

                        var ntype = NebulaType.None;
                        var stype = StarType.None;
                        var v2 = rnd.NextFloat();
                        var v3 = rnd.NextFloat();
                        if (v2 < 0.2f)
                        {
                            ntype = NebulaType.StarBirth;
                            stype = (ss > 16) ? StarType.Giant : StarType.MainSequence;
                        }
                        else if (v2 < 0.6f)
                        {
                            ntype = NebulaType.Planetary;
                            stype = (ss > 16) ? StarType.Giant : StarType.MainSequence;
                        }
                        else
                        {
                            ntype = NebulaType.Supernova;
                            stype = (v3 < 0.3f) ? StarType.BlackHole : StarType.NeutronStar;
                        }


                        var dustfac = FloatUtil.Saturate(1.0f - (float)(pp.Y / (double)(Data.Size.Y * sc)));
                        v1 = FloatUtil.Saturate(0.4f * v1 + 0.8f * dustfac);


                        ninfo.NebulaType = ntype;
                        ninfo.NebulaStarType = stype;
                        ninfo.Flags = NebulaSeedFlags.None;
                        ninfo.Dust = (ushort)(v1 * 65000.0f);
                        ninfo.Age = (ushort)(v2 * 12000.0f);//Myr

                        ssi = ninfo.ScaleValue;

                        nebstar = true;
                    }
                    else if (((ssi > 64) || ((ssi > 16) && (typeval > 0.25f))) && (nebstar == false))
                    {
                        st = SpaceType.Cluster;

                        if ((Math.Abs((float)pp.Y) / (sc * Data.Size.X)) > (0.2f * typeval))
                        {
                            ssi++; //globular/intermediate cluster outside of disk
                        }
                        else { } //open cluster in the disk (ssi should be power of 2!)
                    }
                    else
                    {
                        //normal galaxy star. build the star seed scale data...

                        v1 = FloatUtil.Saturate(0.7f * v1 + 0.5f * bulgeFactor);

                        var v2 = rnd.NextFloat();
                        var v3 = rnd.NextFloat();
                        var v4 = rnd.NextFloat();

                        var temp = 0.0f;//deg K
                        var age = FloatUtil.Saturate(MathF.Pow(v1, 1.1f)) * 12000.0f;//Myr
                        var type = StarType.None;
                        var subtype = StarType.None;
                        var flags = StarSeedFlags.None;

                        if (nebstar)
                        {
                            p = lastp;
                            flags = StarSeedFlags.InNebula;
                            type = ninfo.NebulaStarType;
                            switch (type)
                            {
                                default:
                                case StarType.MainSequence:
                                case StarType.Giant:
                                    if (ninfo.NebulaType == NebulaType.StarBirth) temp = rnd.NextFloat(15000.0f, 50000.0f);
                                    else temp = rnd.NextFloat(1800.0f, 3000.0f);
                                    break;
                                case StarType.BlackHole: temp = rnd.NextFloat(100.0f, 500.0f); break;
                                case StarType.NeutronStar: temp = rnd.NextFloat(500000.0f, 1500000.0f); break;
                            }
                            nebstar = false;
                        }

                        //### populate main star type and temperature
                        //see https://en.wikipedia.org/wiki/Hertzsprung%E2%80%93Russell_diagram
                        else if (v4 < 0.001f)
                        {
                            //stellar remnant - neutron star / black hole
                            if (v1 < 0.5f) { temp = rnd.NextFloat(500000.0f, 1500000.0f); type = StarType.NeutronStar; } //neutron star
                            else { temp = rnd.NextFloat(100.0f, 500.0f); type = StarType.BlackHole; } //stellar mass black hole
                        }
                        else if (ss > 32)
                        {
                            if (v1 < 0.4f) { temp = rnd.NextFloat(10000.0f, 40000.0f); type = StarType.Supergiant; } //blue supergiant
                            else if (v1 < 0.7f) { temp = rnd.NextFloat(8500.0f, 15000.0f); type = StarType.Supergiant; } //blue giant
                            else { temp = rnd.NextFloat(2000.0f, 4000.0f); type = StarType.Supergiant; } //red supergiant
                        }
                        else if (ss > 16)
                        {
                            if (v1 < 0.5f) { temp = rnd.NextFloat(4000.0f, 30000.0f); type = StarType.BrightGiant; } //normal giant
                            else { temp = rnd.NextFloat(2000.0f, 4000.0f); type = StarType.BrightGiant; } //red giant
                        }
                        else if (ss > 8)
                        {
                            temp = rnd.NextFloat(3000.0f, 10000.0f); type = StarType.Giant; //normal giant
                        }
                        else if (ss > 4)
                        {
                            temp = rnd.NextFloat(4000.0f, 9000.0f); type = StarType.Subgiant; //normal subgiant
                        }
                        else if (ss > 2)
                        {
                            temp = rnd.NextFloat(2500.0f, 6000.0f); type = StarType.MainSequence; //main seq yellow dwarf
                        }
                        else //if (ss>0)
                        {
                            if (v1 < 0.1f) { temp = rnd.NextFloat(6000.0f, 30000.0f); type = StarType.WhiteDwarf; } //white dwarf
                            else { temp = rnd.NextFloat(2000.0f, 4000.0f); type = StarType.MainSequence; } //red dwarf
                            //TODO: brown dwarf systems?
                        }
                        //else
                        //{
                        //	type = GalaxiaStarType_BlackHole; //stellar mass black hole?
                        //	temp = Rnd.NextFloat(500.0f, 2000.0f);
                        //	//sf = Rnd.NextFloat(0.5f, 1.5f);
                        //}


                        //### populate star subtype for possible companions
                        if ((type == StarType.BlackHole) || (type == StarType.NeutronStar))
                        {
                            if (v2 > 0.7f) subtype = (StarType)(int)rnd.NextFloat(1.0f, 8.9f);//yay randomness
                        }
                        else if (ss > 8) //giants & supergiants 
                        {
                            if (v2 > 0.7f)
                            {
                                if (v3 > 0.9f) subtype = StarType.Giant;
                                else if (v3 > 0.8f) subtype = StarType.Subgiant;
                                else if (v3 > 0.5f) subtype = StarType.MainSequence;
                                else if (v3 > 0.2f) subtype = StarType.WhiteDwarf;
                                else subtype = StarType.BrownDwarf;
                            }
                        }
                        else if (ss > 4) //subgiants
                        {
                            if (v2 > 0.7f)
                            {
                                if (v3 > 0.9f) subtype = StarType.Subgiant;
                                else if (v3 > 0.6f) subtype = StarType.MainSequence;
                                else if (v3 > 0.3f) subtype = StarType.WhiteDwarf;
                                else subtype = StarType.BrownDwarf;
                            }
                        }
                        else //if (ss > 0) //dwarfs
                        {
                            if (v2 > 0.7f)
                            {
                                if (v3 > 0.9f) subtype = StarType.WhiteDwarf;
                                else if (v3 > 0.3f) subtype = StarType.MainSequence;
                                else subtype = StarType.BrownDwarf;
                            }
                        }


                        sinfo.StarType = type;
                        sinfo.StarSubType = subtype;
                        sinfo.Temperature = (ushort)(temp * 0.01f);
                        sinfo.Age = (ushort)age;
                        sinfo.Flags = flags;

                        ssi = sinfo.ScaleValue;
                    }

                    pp.Add(p, node.Seed.Scale);
                }
                /*if(n%3==1)
                {
                st = SpaceType.Nebula;
                p=lastp;
                }*/

                seeds[i].Type = (long)st;
                seeds[i].Position = pp;
                seeds[i].Parent = parentHash;
                seeds[i].Scale = ssi;

                n++;
                lastp = p;
            }



            node.ItemSeeds = seeds;

            node.CreateItemsData();


        }


        public static float GalaxyDensity(ref Vector3 p, ref GalaxyData gd, out float bulgeFactor)
        {
            //TODO: improve this, a LOT!

            var noisecoord = p * (50.0f / gd.Size.X);
            var noiseval = NoiseEx.IQNoise3DFBM(noisecoord, 3, 3.87f, 0.5f);// *0.5f + 0.5f;// *0.45f + 0.4f;

            var halo = FloatUtil.Saturate((p / new Vector3(gd.Size.X, gd.Size.X, gd.Size.X)).Length());
            float aura = FloatUtil.Saturate((p / new Vector3(gd.Size.X, gd.Size.Y, gd.Size.X)).Length());
            float bulg = FloatUtil.Saturate((p / new Vector3(gd.BulgeSize.X, gd.BulgeSize.Y, gd.BulgeSize.X)).Length());
            float haloamt = (1.0f - halo);
            float auraamt = (1.0f - aura);
            float bulgamt = (1.0f - bulg);

            bulgeFactor = bulgamt;

            //return ((haloamt * 0.1f * noiseval) + (auraamt*1.0f) + (bulgamt*0.6f) + amt)*0.5f;
            return FloatUtil.Saturate(((haloamt * 0.05f) + (auraamt * 2.0f) + (bulgamt * 1.8f)) * noiseval);


            ////(old version - perhaps this was better?)
            //   float rotang =  powf(saturate(V2FLength(V2F(p.x, p.z))/gd.Size.x), 0.5f) * gd.Rotation;
            //   V2F rotposxz = V2FRotate(V2F(p.x, p.z), rotang);
            //   V3F rp = V3F(rotposxz.x, p.y, rotposxz.y);

            //   V3F v = V3FF((scMan->UniverseNoise.Noise3D(rp*gd.VariationNoise, 1, 1.0f, 1.0f)) * gd.Variation);
            //   V3F posv = rp + v;
            //   V3F posdv = rp + (v*2.0);
            //   V3F posqv = rp + (v*0.25);
            //   float aura = saturate(V3FLength((rp/V3F(gd.Size.x, gd.Size.y, gd.Size.x))));
            //   float disk = saturate(V3FLength((posv/V3F(gd.DiskSize.x, gd.DiskSize.y, gd.DiskSize.x))));
            //   float bulg = saturate(V3FLength((posqv/V3F(gd.BulgeSize.x, gd.BulgeSize.y, gd.BulgeSize.x))));
            //   float barl = saturate(powf(V3FLength(posdv)/gd.BarLength,4.0f));
            //   float posdvxzlen = V2FLength(V2F(posdv.x, posdv.z));
            //   float ring1 = saturate(V2FLength(V2F(abs(posdvxzlen-gd.RingSize1.x), posdv.y))/gd.RingSize1.y);
            //   float ring2 = saturate(V2FLength(V2F(abs(posdvxzlen-gd.RingSize2.x), posdv.y))/gd.RingSize2.y);
            //   float auraamt = (1.0f-aura);
            //   float ring1amt = (1.0f-ring1) * powf(auraamt, 0.5f);
            //   float ring2amt = (1.0f-ring2) * powf(auraamt, 0.5f);
            //   float bulgamt = (1.0f-bulg);
            //   float diskamt = (1.0f-disk);
            //   float baramt = (1.0f-barl);
            //   float amt = diskamt+ring1amt+ring2amt;
            //   float ss = 1.0f;
            //   bool indisk = (diskamt>0.0f)||(ring1amt>0.0f)||(ring2amt>0.0f);
            //   if(indisk)
            //   {
            //       ss *= saturate(scMan->UniverseNoise.Noise3D(rp*gd.DiskNoise, 2, 1.73f, 0.3f)*0.5f);
            //       if(gd.SpiralCount>0.0f)
            //       {
            //           float s = GalaxySpiralDist(V2F(posdv.x, posdv.z), gd)/gd.SpiralWidth;
            //           ss *= saturate(s>0.0f?1.0f/s:1.0f);
            //       }
            //       if(barl<1.0f)
            //       {
            //           V3F barn = V3F(-gd.BarLength, 0.0f, 0.0f);
            //           V3F barp = V3F(gd.BarLength, 0.0f, 0.0f);
            //           float baramt = (1.0f-saturate(PointLineDist(p, barn, barp)/gd.BarWidth))*(1.0f-barl);
            //           ss *= barl;
            //           ss += baramt;
            //       }
            //   }
            //   ss*=4.0f;
            //   return ((auraamt*0.1f)+(amt*ss)+(bulgamt*0.5f))*0.5f;

        }
        public static Vector3 TopLevelPositioning(int i, ref GalaxyData gd)
        {
            var hiimod = (uint)(FloatUtil.Saturate(1.2f - gd.DustDensity) * 200.0f);//456//.DustDensity  
            //var hiibranch = (pid % hiimod);

            var pid = (uint)(i % 35 * hiimod/*456*/ + 7);

            var rnd = NoiseEx.RandVec4((uint)(pid * 10.1234f));
            var rndsm = rnd.W / 16.0f;// Noise.RandFloat((uint)(pid*7.892f)) / 16.0f;// rnd.w / 16;// 256;

            var ecc = gd.SpiralEllipse; //inverse ellipse eccentricity (circle scaling factor)
            var rot = gd.SpiralAngle; //spiral rotation amount / "twistiness"
            var off = new Vector2(gd.OffsetFactors.X, gd.OffsetFactors.Y); //linear z offset for ellipses - asymmetry factor 
            var bar = gd.BarAmount; //bar size
            var warp1 = new Vector2(gd.WarpFactors.X, gd.WarpFactors.Y); //pre-rotation warp vector
            var warp2 = new Vector2(gd.WarpFactors.Z, gd.WarpFactors.W); //post-rotation warp vector

            var rz = (rnd.Z + rndsm) * 2.0f - 1.0f;
            //var erad = sqrt(rnd.x + rndsm)+Galaxy.DustInnerRad; //size of the galactic ellipse
            var erad = MathF.Sqrt(gd.DustCurve * (rnd.X + rndsm)) + gd.DustInnerRad;//size of the galactic ellipse
            //var theta = ((rnd.y>0.5?1:0))*3.14159265358f - 1.0f/rot;

            //var theta = (rnd.y+rndsm) * 6.283185307f; //angle around the ellipse
            var height = rz * rz * rz * rz * gd.Size.Y * 0.05f; //distance from the galactic plane

            var theta = ((rnd.Y > 0.5f ? 1.0f : 0.0f)) * 3.14159265358f + rndsm;// -1.0f / rot;
            //erad += gd.DustInnerRad;

            var pxy = new Vector2(MathF.Cos(theta), MathF.Sin(theta)) * gd.Size.X * erad;
            var pos = new Vector3(pxy.X, height, pxy.Y);
            var gax = new Vector3(0.0f, 1.0f, 0.0f);

            gax.X += erad * warp1.X;
            gax.Z += erad * warp1.Y;

            //var rotfac = powf(/*saturate*/(1.0f / erad), 4.0f);
            var angl = Math.Max(erad - bar, 0.0f) * rot/**rotfac*/ + gd.DustOffset/**0.1*/;// +rnd2.x > 0.5 ? 2.5*erad : 0;

            var branchchance = gd.SpiralBranchAmt;// 0.3;
            var branchstart = gd.SpiralBranchRad;// 0.1;
            var branchamt = gd.SpiralBranchAngle;// -3;
            angl += ((erad > branchstart) && (rnd.W < branchchance)) ? branchamt * (erad - branchstart) : 0.0f;

            gax.X += erad * angl * warp2.X;
            gax.Z += erad * angl * warp2.Y;

            //var q = qaxang(gax, angl);
            var qi = Quaternion.CreateFromAxisAngle(Vector3.Normalize(gax), -angl);

            //pos = mulvq(pos, q);
            pos.X *= ecc;
            pos.X += erad * gd.Size.X * off.X;
            pos.Z += erad * gd.Size.X * off.Y;
            pos = qi.Multiply(pos);

            return pos;
        }


        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            //update light sources for other visible systems from the current point of view...
            //needed for star lens flares so they can be attenuated by planet atmospheres etc.
            var isscreen = (proj.View.Type == SceneViewType.Screen);
            if (isscreen)
            {
                var insystem = (StarSystem)null;
                var insystempos = Vector3L.Zero;
                var projs = proj.View.Projections;
                if (projs != null)
                {
                    foreach (var oproj in projs)
                    {
                        if (oproj.Level is StarSystem sys)
                        {
                            insystem = sys;
                            insystempos = oproj.Params.Position64;
                            break;
                        }
                    }
                }
                if (insystem != null)//only need to do this if we're currently in a star system.
                {
                    var ents = proj.Entities;
                    foreach (var ent in ents)
                    {
                        if (ent == insystem) continue;//is this needed?
                        if (ent is StarSystem system)
                        {
                            insystem.UpdateFlareLightSource(system, insystempos);
                        }
                    }
                }
            }
        }


        public override void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            base.GetPrimaryLightSources(pos, out l1, out l2);
            var gsiz = Size * 0.5f;
            var gdis = pos.ToVector3().Length();
            l1.Colour = Data.BulgeColour * 0.5f;
            l1.ColourFiltered = l1.Colour * FloatUtil.Saturate(1.1f - FloatUtil.Saturate(gdis / gsiz));
        }



        public override void EnsureBackgroundLocals(Level childLevel)
        {
            base.EnsureBackgroundLocals(childLevel);
            if (BackgroundLevel == childLevel) return;
            BackgroundLevel = childLevel;
            BackgroundLocals = new HashSet<Entity>();

            if (childLevel is StarSystem childStar)
            {
                var st = childStar.Data.Type;
                if ((st == StarType.BlackHole) || (st == StarType.NeutronStar)) return;
            }

            var ndist = 1.5f;//adjust this for more/less nodes in bglocals
            var nmin = 8.0f;//min mode size to consider as bglocal
            var mins = 1.0f / SpaceTypes.GetMinNodeSize(SpaceType.Galaxy);
            var pos = childLevel.Position64;
            var nodes = StreamNodes.ActiveList;
            foreach (var node in nodes)
            {
                var pd = Vector3.Abs(pos.RelativeTo(node.Position64, 1.0f));
                if ((node.Size * mins) > nmin) continue;
                var r = node.Size * ndist;
                if ((pd.X <= r) && (pd.Y <= r) && (pd.Z <= r))
                {
                    BackgroundLocals.Add(node);
                }
            }

            var ents = StreamEntities.ActiveSet;
            foreach (var ent in ents)
            {
                BackgroundLocals.Add(ent);
            }
        }


        public static Seed MilkyWaySeed
        {
            get
            {
                var s = new Seed();
                s.Type = (long)SpaceType.Galaxy;
                s.Position = Vector3L.Zero;
                s.Scale = 50000;
                s.Parent = 0;
                return s;
            }
        }
    }

    public struct GalaxyData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //how this galaxy is oriented in the universe
        public Quaternion OrientationInv; //inverse orientation...
        public Vector2 Size; //size of the galaxy aura (in universe scale)
        public Vector2 BulgeSize; //size of the bulge (in universe scale)
        public ColourF BulgeColour; //colour of the bulge emission
        public ColourF JetColour; //colour of the jets
        public ColourF AuraColour; //colour of the aura emission
        public ColourF DustColour; //colour of the dust absorption
        public Vector4 Collision; //position and strength of collision center
        public Vector4 WarpFactors; //xy: pre rotational warp, zw: post rotational warp
        public Vector4 OffsetFactors; //offset values for ellipses to induce asymmetry
        public GalaxyType Type;
        public float Age; //how far along in galactic evolution...
        public float BarAmount; //bar factor: 0 = no bar -> 1 = full bar (see hubble tuning fork) [bar "length"]
        public float SpiralAmount; //spiralyness: 0 = ellpitical -> 1 = spiral (see hubble tuning fork)
        public float Irregularity; //irregular factor: 0 = elliptical/spiral -> 1 = irregular (see hubble tuning fork)
        public float CoreActivity; //determines jet sizes, 0 = no jets -> 1 = full jets
        public float InnerTemp; //temperature at the center, K
        public float OuterTemp; //temperature at the edge, K
        public float InnerTempRad; //radius where the temperature gradient begins
        public float OuterTempRad; //radius where the temperature gradient ends
        public float SpiralEllipse; //ellipse eccentricity value (circle scale)
        public float SpiralAngle; //step angle for the spiral ellipses
        public float SpiralBranchAmt; //spiral branching factor
        public float SpiralBranchRad; //radius to branch spirals at
        public float SpiralBranchAngle; //spiral branch ellipse offset
        public float GlowParticleSize; //base size for glow particles
        public float GlowInnerRad; //radius to fade in disk glow noise
        public float GlowOuterRad; //radius to fade out disk glow noise
        public float GlowCurve; //distribution curve - >1: brighter at edge, <1: brighter at core
        public float GlowDensity; //overall amount of glow ~1: milky way
        public float GlowSpiralAmt; //distribution of glow around spiral arm exponent
        public float DustParticleSize; //base size for dust particles
        public float DustInnerRad; //radius to fade in dust
        public float DustOuterRad; //radius to fade out dust
        public float DustCurve; //distribution curve - >1: dustier at edge, <1: dustier at core
        public float DustDensity; //overall density of dust ~1: milky way
        public float DustSpiralAmt; //distribution of dust around spiral arm exponent
        public float DustOffset; //rotational offset for dust, usually slightly leads the glow in rotation
        public float JetInnerOffset; //how far out the jets start (<~0.3)
        public float JetLength; //length of the jets (<~1.5)
        public float JetRadius; //radius of the jet cone
        public float JetRotation; //rotation factor for jets
    }

    public enum GalaxyType : uint
    {
        Elliptical = 0,
        BarredSpiral = 1,
        IntermediateSpiral = 2,
        UnbarredSpiral = 3,
        Irregular = 4,
    }
    public class GalaxyTypes
    {
        public static string Format(GalaxyType type)
        {
            switch (type)
            {
                default: return "Unknown";
                case GalaxyType.Elliptical: return "Elliptical";
                case GalaxyType.BarredSpiral: return "Barred Spiral";
                case GalaxyType.IntermediateSpiral: return "Intermediate Spiral";
                case GalaxyType.UnbarredSpiral: return "Unbarred Spiral";
                case GalaxyType.Irregular: return "Irregular";
            }
        }

    }

}
