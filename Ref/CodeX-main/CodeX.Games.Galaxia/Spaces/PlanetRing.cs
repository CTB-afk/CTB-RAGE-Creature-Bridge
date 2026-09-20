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
    public class PlanetRing : Space
    {
        public PlanetRingData Data;
        public Orbit Orbit;
        public StarSystem System;
        public Planet Planet;
        public PlanetLightSource[] LightSources;
        public PlanetRingShadowCaster[] ShadowCasters;

        public PlanetRing(Space parent, in Seed seed) : base(SpaceType.PlanetRing, parent, false, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));

            var shapevec = new Vector3(Data.Size.X, Data.Size.Y, Data.Thickness) * UnitsPerMeter;
            Shape = SpaceShape.Belt;
            ShapeVar = new Vector3L(shapevec);
            ExitShapeVar.X = (long)((double)ShapeVar.X * ExitDistScale); //outer exit rad
            ExitShapeVar.Y = (long)((double)ShapeVar.Y * EntryDistScale); //inner exit rad
            ExitShapeVar.Z = (long)((double)ShapeVar.Z * ExitDistScale); //thickness exit rad
        }
        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Data.Size.X;//*star.UnitsPerMeter
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

        public static void Generate(in Seed seed, ref PlanetRingData d)
        {
            var rnd = new Rand(seed);
            var ringSeed = new PlanetRingSeed(seed);

            var orad = ringSeed.SemiMajorMax;// (float)seed.Position.x; //outer rad
            var irad = ringSeed.SemiMajorMin;// (float)seed.Position.y; //inner rad
            //var thick = (float)seed.Position.z; //thickness var

            d.Size.X = orad;
            d.Size.Y = irad;
            d.Class.X = 0.0f;
            d.Class.Y = 0.0f;
            d.DustColour = rnd.NextColourF(new ColourF(0.5f, 0.5f, 0.5f, 1.0f), new ColourF(1.0f, 1.0f, 1.0f, 1.0f));
            d.Thickness = ringSeed.Thickness;
            d.Density = ringSeed.Density;// rnd.NextFloatPow(-1.5f, -1.0f);
            //d.NoiseRad = rnd.NextFloat(0.8f, 1.2f); //radial noise density multiplier
            //d.NoiseRadScale = (orad / irad)*rnd.NextFloat(0.8f, 1.8f); //scale of the radial noise
            d.NoiseAmt = rnd.NextFloat(0.00075f, 0.0028f); //add noise to the final result
            d.NoiseScale = rnd.NextFloat(5.0f, 50.0f); //scale of added noise

            var c1 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c2 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c3 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c4 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c5 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(3.0f, 3.0f));
            var c6 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(3.0f, 3.0f));
            var c7 = rnd.NextVector2(new Vector2(1.0f, 1.0f), new Vector2(300.0f, 300.0f));
            var c8 = rnd.NextVector2(new Vector2(1.0f, 1.0f), new Vector2(5000.0f, 5000.0f));
            //var a1 = rnd.NextFloat(3.0f, 20.0f);
            //var a2 = rnd.NextFloat(3.0f, 20.0f);
            //var a3 = rnd.NextFloat(3.0f, 20.0f);
            //var d1 = rnd.NextFloat(0.1f, 1.0f);
            //var d2 = rnd.NextFloat(0.1f, 1.0f);
            //var d3 = rnd.NextFloat(50.0f, 500.0f);
            //var s1 = (rnd.NextSignedUnitFloat() > 0.0f) ? new Vector2(1.0f, a1) : new Vector2(a1, 1.0f);
            //var s2 = (rnd.NextSignedUnitFloat() > 0.0f) ? new Vector2(1.0f, a2) : new Vector2(a2, 1.0f);
            //var s3 = (rnd.NextSignedUnitFloat() > 0.0f) ? new Vector2(1.0f, a3) : new Vector2(a3, 1.0f);
            //d.NoiseCoord1 = new Vector4(c1, c1 + V2FNormal(s1)*d1);
            //d.NoiseCoord2 = new Vector4(c2, c2 + V2FNormal(s2)*d2);
            //d.NoiseCoord3 = new Vector4(c3, c3 + V2FNormal(s3)*d3);
            d.NoiseCoord1 = new Vector4(c1.X, c1.Y, c5.X, c5.Y);//primary density
            d.NoiseCoord2 = new Vector4(c2.X, c2.Y, c6.X, c6.Y);//colour noise
            d.NoiseCoord3 = new Vector4(c3.X, c3.Y, c7.X, c7.Y);//secondary density
            d.NoiseCoord4 = new Vector4(c4.X, c4.Y, c8.X, c8.Y);//hd density


            d.Base.PointColour = new ColourF(1.0f);
            d.Base.PointShine = 1.0f;
            d.Base.PointSize = d.Size.X;
            d.Base.Radius = d.Size.X;// V3FLength(V3FF(MMax(width, height)));
            d.Base.SpaceSize = d.Size.X;
            d.Base.Orientation = Quaternion.Identity;// d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new PlanetRingData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }


        public override void EnsurePiece()
        {
            if (Piece != null) return;

            Piece = RingPiece.Piece;

        }


        public override void UpdateLightSources()
        {
            //update light sources for the ring based on the current star system configuration
            if (System == null) return;

            if (LightSources == null)
            {
                //first pass, find potential light sources
                var list = new List<PlanetLightSource>();
                if (System.StarObject != null) list.Add(new PlanetLightSource(System.StarObject, list.Count));
                if (System.BinaryObject != null) list.Add(new PlanetLightSource(System.BinaryObject, list.Count));
                LightSources = list.ToArray();

                var casters = new List<PlanetRingShadowCaster>();
                casters.Add(new PlanetRingShadowCaster(Planet, casters.Count));
                if (Planet.Moons != null)
                {
                    foreach (var moon in Planet.Moons)
                    {
                        casters.Add(new PlanetRingShadowCaster(moon, casters.Count));
                    }
                }
                ShadowCasters = casters.ToArray();
            }
            for (int i = 0; i < LightSources.Length; i++)
            {
                var ls = LightSources[i];
                if (ls.Star != null)
                {
                    var sls = System.GetLightSource(ls.Star, Position64, false);
                    ls.Colour = sls.Colour;
                    ls.DirectionSS = -sls.Direction;
                    ls.DirectionPS = OrientationInv.Multiply(ls.DirectionSS);
                }
            }
            for (int i = 0; i < ShadowCasters.Length; i++)
            {
                var sc = ShadowCasters[i];
                sc.Update(Position64);
            }

        }


        public override void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            //for the local scene's lighting
            if (ParentSpace != null)
            {
                var ppos = TransformToParent(pos);
                ParentSpace.GetPrimaryLightSources(ppos, out l1, out l2);
                l1.Direction = OrientationInv.Multiply(l1.Direction);
                l2.Direction = OrientationInv.Multiply(l2.Direction);
            }
            else
            {
                base.GetPrimaryLightSources(pos, out l1, out l2);
            }
        }


        public ColourF GetAttenuatedLight(in ColourF c, in Vector3 lightdir, in Vector3L pos)
        {
            //attenuate a single light source by this ring
            var ld = OrientationInv.Multiply(-lightdir);
            var ringnorm = Vector3.UnitY;// Orientation.Multiply(Vector3.UnitY);
            float rdenom = Vector3.Dot(ringnorm, ld);
            float andl = Math.Abs(rdenom);
            if (andl > 1e-6)
            {
                var rrpos = pos.ToVector3() * MetersPerUnit;
                var t = Vector3.Dot(-rrpos, ringnorm) / rdenom;
                if (t >= 0)
                {
                    var hpos = rrpos + (ld * t);
                    var rad = hpos.Length();
                    var ro = (float)Orbit.BeltData.SemiMajorMax;// Ring.Size.x;
                    var ri = (float)Orbit.BeltData.SemiMajorMin;// Ring.Size.y;
                    var radrel = FloatUtil.Saturate((rad - ri) / (ro - ri));
                    var efadespd = 2.0f; //fade out the density near the edges.
                    var efaderad = Math.Abs(radrel * 2.0f - 1.0f);
                    var efade = FloatUtil.Saturate((1 - efaderad * efaderad) * efadespd);
                    var coord1i = new Vector2(Data.NoiseCoord1.X, Data.NoiseCoord1.Y);
                    var coord1o = new Vector2(Data.NoiseCoord1.Z, Data.NoiseCoord1.W);
                    var coord1 = coord1i * (1 - radrel) + coord1o * radrel;
                    var raddens = RingPiece.NoiseTexture1.SampleABGR8(coord1).Red;
                    var noiseval = 0;// SimplexNoise3D(input.RingPos*NoiseScale / OuterRad) *NoiseAmt;
                    var density = (Data.Density + noiseval) * efade * raddens * 3;
                    var lthick = density / Math.Max(FloatUtil.Saturate(andl), 1e-5f); //thickness of incident light ray
                    var lighdens = density * lthick;
                    return c * FloatUtil.Saturate(1 - lighdens);
                }
            }
            return c;
        }
    }

    public struct PlanetRingSeed
    {
        public Seed Seed;

        public float SemiMajorMin       //(Scale.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Scale & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float SemiMajorMax       //(Scale.1 x32)
        {
            get => BufferUtil.GetUintFloat((uint)((Seed.Scale >> 32) & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0x00000000FFFFFFFF) + ((ulong)BufferUtil.GetFloatUint(value) << 32));
        }
        public float Thickness          //(Position.X.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Position.X & 0xFFFFFFFF));
            set => Seed.Position.X = (long)(((ulong)Seed.Position.X & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float Density            //(Position.X.1 x32)
        {
            get => BufferUtil.GetUintFloat((uint)((Seed.Position.X >> 32) & 0xFFFFFFFF));
            set => Seed.Position.X = (long)(((ulong)Seed.Position.X & 0x00000000FFFFFFFF) + ((ulong)BufferUtil.GetFloatUint(value) << 32));
        }
        public ushort Index             //(Position.Y.0 x16)
        {
            get => (ushort)(Seed.Position.Y & 0xFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0xFFFFFFFFFFFF0000) + value);
        }
        public ushort ParentIndex       //(Position.Y.1 x16)
        {
            get => (ushort)((Seed.Position.Y >> 16) & 0xFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0xFFFFFFFF0000FFFF) + ((ulong)value << 16));
        }
        public uint Flags               //(Position.Y.2 x32)
        {
            get => (uint)((Seed.Position.Y >> 32) & 0xFFFFFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0x00000000FFFFFFFF) + ((ulong)value << 32));
        }
        public ulong CompositionData    //(Position.Z x64)    //bit flags
        {
            get => (ulong)Seed.Position.Z;
            set => Seed.Position.Z = (long)value;
        }

        public PlanetRingSeed(in Seed seed)
        {
            Seed = seed;
        }
    }

    public struct PlanetRingData
    {
        public SpaceItemBase Base;
        public Vector2 Size; //x: outer radius; y: inner radius
        public Vector2 Class;
        public ColourF DustColour; //primary scattering colour
        public Vector4 NoiseCoord1; //primary ring noise coord, xy inner, zw outer
        public Vector4 NoiseCoord2; //secondary ring noise coord, xy inner, zw outer
        public Vector4 NoiseCoord3; //high detail noise coord, xy inner, zw outer
        public Vector4 NoiseCoord4; //colour noise coord, xy inner, zw outer
        public float Thickness;
        public float Density; //0..1
        public float NoiseAmt; //add noise to the final result
        public float NoiseScale; //scale of added noise
    }



    public class PlanetRingShadowCaster
    {
        public Planet Planet;
        public int Index;
        public RingShadowCaster Caster;

        public PlanetRingShadowCaster(Planet planet, int index)
        {
            Planet = planet;
            Index = index;
            Caster.InnerRadius = planet.Data.AtmosphereInnerRad;
            Caster.OuterRadius = planet.Data.AtmosphereOuterRad;
            Caster.AtmosphereColour = planet.Data.AtmosphereColour.ToVector3();
        }

        public void Update(in Vector3L ringPos)
        {
            Caster.Position = Planet.Position64.RelativeTo(ringPos, 1.0f);
        }

    }

}
