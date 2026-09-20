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
    public class StarSystem : Space
    {
        public StarData Data;
        private Rand Rnd;
        private List<Orbit> Orbits = new();
        public double OrbitCurrentTime;
        public string StarName;
        public Orbit StarOrbit;
        public Orbit BinaryOrbit;
        public Orbit BarycenterOrbit;
        public Star StarObject;
        public Star BinaryObject;
        public ColourF FlareColour;
        public ColourF FlareColourSub;
        public Vector3 SubOffset;//in galaxy units
        public Vector3D SubPosition;//in this space units

        public static Setting ShowOrbitsSetting = Settings.Register("Galaxia.ShowOrbits", SettingType.Bool, true);
        public static Setting OrbitSpeedSetting = Settings.Register("Galaxia.OrbitSpeed", SettingType.Float, 1.0f);
        public static Setting OrbitDrawDistSetting = Settings.Register("Galaxia.OrbitDrawDist", SettingType.Float, 1000.0f);


        public StarSystem(Space parent, in Seed seed) : base(SpaceType.Star, parent, true, false)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));
            Orientation = Data.Orientation;
            OrientationInv = Data.OrientationInv;
            FlareColour = Data.Colour;
            FlareColourSub = Data.SubColour;
            SubOffset = new Vector3(Data.SubOffset.X, 0.0f, Data.SubOffset.Y);
            SubPosition = new Vector3D(SubOffset) * 10000.0;
            Piece = StarPiece.Piece;
            StarName = SpaceTypes.GetItemName(seed);
            CreateStars();
            UpdateBounds();
        }

        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Data.Base.Radius;
            if (Data.SubType != StarType.None)
            {
                r += SubOffset.Length() + Data.SubSizeAge.X;
            }
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }


        public static void Generate(in Seed seed, ref StarData d)
        {
            //generate the star data.


            //star seed scale value:
            //0x00000000000000FF - node scale, power of 2
            //0x000000000000FF00 - star type
            //0x0000000000FF0000 - secondary star type (subtype)
            //0x00000000FF000000 - flags
            //0x0000FFFF00000000 - temperature, deg K / 100
            //0xFFFF000000000000 - age range, Myr



            var rnd = new Rand(seed);
            //var ph = seed.Parent;
            //var sh = seed.Scale;
            var sinfo = new StarSeedInfo(seed.Scale);
            var ss = (1L << (sinfo.NodeScale));
            var sh = (sinfo.NodeScale > 0u) ? Math.Max(Math.Min(ss, 1024L), 1L) : 1L;
            var sf = (float)sh;
            //var mnsi = SpaceTypes.GetMinNodeSize(SpaceType.Galaxy);
            var mns = 1e14f; //mnsi;
            var isgalaxycore = (seed.Position == Vector3L.Zero);
            var scale = (isgalaxycore ? 10.0f : sf) * 0.01f * mns;

            if ((sinfo.Flags & StarSeedFlags.InNebula) > 0)
            {
                scale *= 0.2f;
                ss -= 8;
                ss = (ss < 1) ? 1 : ss;
            }

            //TODO: decouple child space size from item radius (ie exit/enter radii) - for bright stars
            var systsize = 0.012f * mns;

            //what size range does a star system have?
            var size = rnd.NextFloat(0.625f, 1.25f) * scale;
            var age = (float)sinfo.Age;

            var lum = size;
            var temp = sinfo.Temperature * 100.0f + rnd.NextFloat(-50.0f, 50.0f);
            var type = sinfo.StarType;
            var subtype = sinfo.StarSubType;

            var orientation = rnd.NextQuaternion();

            //Sun's radius: 696000000 meters
            //assume s==4 to 
            var rad = 500000000.0f * ss;

            //for calculating schwarzchild radius
            var twoGoc2 = 2.0 * 6.67408e-11 / (299792458.0 * 299792458.0);

            var density = rnd.NextFloat(1350.0f, 1450.0f);

            if (isgalaxycore)
	        {
		        orientation = Quaternion.Identity; //align SMBH with galaxy
		        //this is my own 5-minute model for SMBH mass given galaxy radius.
		        //a better approach is based on bulge size since there seems to be a correlation:
		        //http://beyondearthlyskies.blogspot.com.au/2015/12/five-billion-solar-mass-supermassive.html
		        //but here I use 5e-26*radius^3
		        var ds = 1e18 * ss;// sh; //TODO: use correct size!
		        var modelmass = (ds*ds*ds)*5e-26;
		        var modelschwarzch = modelmass * twoGoc2;
		        var modelvolume = modelmass / 1400.0f;
                var modelrad = Math.Pow(modelvolume / FloatUtil.FourThirdsPi, 1.0 / 3.0);
		        var radd = Math.Min(modelrad, modelschwarzch);
		        var modelvol2 = FloatUtil.FourThirdsPi * radd*radd*radd;
		        var modeldens = 1.5 * modelmass / modelvol2; //scale it up a bit to make sure the shadow radius ends up smaller
		        rad = (float)radd;
		        density = (float)modeldens; //could be slightly incorrect-ish, probably too large in general.
	        }
	        else if (type == StarType.BlackHole)
	        {
		        density *= 2.8e15f;//super dense stellar black holes..
		        rad *= 1e-5f;
		        lum *= 1e-5f;
	        }
	        if (type == StarType.NeutronStar)
	        {
		        density *= 0.8e15f;//super dense neutron stars..
		        rad *= 1e-5f;
		        lum *= 1e-2f;
	        }


	        var radvar = rad * 0.2f;
	        var stellarrad = rnd.NextFloat(rad - radvar, rad + radvar);
	        var stellarradd = (double)stellarrad;


	        var volume = FloatUtil.FourThirdsPi * stellarradd*stellarradd*stellarradd;
	        //var solarMass = 1.9855e30f; //kg (for sun):
	        var mass = (double)density*volume;
	        var schwarzch = (float)(mass * twoGoc2);

	        //number could be too huge to go in float, so scale it down. remember to account for this later!
	        mass *= 1e-20;


	        var pointshine = rnd.NextFloat(0.013f, 0.021f);
	        //if (sh > 512) pointshine *= 0.00001f;
	        //pointshine *= max(s*0.1f, 1.0f);


	        //colour temperature curve...
	        var colourmult = 4.0f + rnd.NextFloat(0.0f, 2.0f);
	        var colour = SpaceUtils.TemperatureColour(temp, colourmult);
	        if (type == StarType.BlackHole)
	        {
		        //colour = new Color4(5.0f, 0.0f, 0.0f, 1.0f);
	        }
	        if (type == StarType.NeutronStar)
	        {
		        colour = new ColourF(0.0f, 0.0f, 5.0f, 1.0f);
	        }




            var compact = (type == StarType.NeutronStar) || (type == StarType.BlackHole);
            var compactsub = (subtype == StarType.NeutronStar) || (subtype == StarType.BlackHole);

            d.Type = type;
            d.SubType = subtype;
            d.SizeAge = new Vector2(size, age);
            d.Colour = colour;
            d.SystemSize = systsize;
            d.LumTemp = new Vector2(lum, temp);
            d.Orientation = orientation;
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(orientation));
            d.StellarRadii.X = stellarrad;
            d.StellarRadii.Y = schwarzch;
            d.Density = density;
            d.Mass = (float)mass;

            d.RotationPeriod = rnd.NextFloatPow(2.0f, 4.0f);// 1000.0f; //seconds per full rotation
            d.PrecessionAngle = rnd.NextFloat(0.0f, 1.0f); //angle offset of star axis precession, for eg jets
            d.PrecessionPeriod = rnd.NextFloatPow(-1.0f, 2.0f); //time for one revolution of precession, for eg jets
            d.JetsSize = rnd.NextFloat(0.0f, 1.0f); //length and intensity of any astrophysical jets

            if (compact)
            {
                //fill out accretion disk properties for compact objects
                var accrSpiral = rnd.NextFloat(0.1f, 0.2f);   //AccretionVars1.x; //0.15; //twist amount
                var accrSpiralRange = rnd.NextFloat(0.5f, 1.0f); //AccretionVars1.y; //0.7; //twist radius multiplier
                var accrRmult = rnd.NextFloat(0.5f, 1.0f); //AccretionVars1.z; //0.6; //number of primary texture repeats per radius, V axis
                var accrAlpha = rnd.NextFloatPow(0.0f, 2.0f); //AccretionVars1.w; //20; //range 0 to 50? : output alpha multiplier
                var accrS3U = MathF.Floor(rnd.NextFloat(4.0f, 7.0f)); //AccretionVars2.xy; //float2(5, 5); //UV multiplier for noise layer 3
                var accrS3V = MathF.Floor(rnd.NextFloat(4.0f, 7.0f));
                var accrS4U = MathF.Floor(rnd.NextFloat(15.0f, 26.0f)); //AccretionVars2.zw; //float2(17, 50);//UV multiplier for noise layer 4
                var accrS4V = MathF.Floor(rnd.NextFloat(40.0f, 61.0f));
                var accrS1Add = rnd.NextFloat(-0.1f, 0.5f); //AccretionVars3.x; // 0.2; // range -0.1 to 0.5+ : minimum density value, negative value makes holes in the disk
                var accrS1Mult = rnd.NextFloat(0.01f, 0.99f); //AccretionVars3.y; //0.5; // range 0 to 1 : overall base density of accretion disk
                var accrS3Mult = rnd.NextFloat(0.1f, 0.9f); //AccretionVars3.z; //0.5; // range 0 to 1 : amount of mid detail texture
                var accrS4Mult = rnd.NextFloat(0.01f, 0.5f); //AccretionVars3.w; //0.25;// range 0 to 0.5 : amount of high detail texture
                var accrBright = rnd.NextFloat(0.1f, 20.0f); //AccretionVars4.x; //10; // 0-10+ : main accretion intensity multiplier
                var accrBlendI = rnd.NextFloat(4.0f, 6.0f); //AccretionVars4.y; //5; //blend factor for inner radius blend
                var accrBlendO = rnd.NextFloat(3.5f, 4.5f); //AccretionVars4.z; //4; //blend factor power for outer radius blend

                d.AccretionSize = d.StellarRadii.Y * 50.0f * rnd.NextFloatPow(-1.0f, 0.2f); //outer radius of accretion disc
                d.AccretionTemp = temp; //temperature of accretion disc
                d.AccretionPeriod = rnd.NextFloat(1000.0f, 2000.0f) / schwarzch;// 0.01f; //inverse seconds per full accretion rotation (inner...)
                d.AccretionInner = rnd.NextFloat(3.0f, 4.0f); //accretion disk inner rad, in schwarzschild radius units
                d.AccretionVars1 = new Vector4(accrSpiral, accrSpiralRange, accrRmult, accrAlpha); //shader accretion disk vars: x: spiral, y: spiralrange, z: rmult, w: alphamult
                d.AccretionVars2 = new Vector4(accrS3U, accrS3V, accrS4U, accrS4V); //shader accretion disk vars: xy: s3 UV mult, zw: s4 UV mult
                d.AccretionVars3 = new Vector4(accrS1Add, accrS1Mult, accrS3Mult, accrS4Mult); //shader accretion disk vars: x: s1add, y: s1mult, z: s3mult, w: s4mult
                d.AccretionVars4 = new Vector4(accrBright, accrBlendI, accrBlendO, 0.0f); //shader accretion disk vars: x: brightness, y: inner rad blend factor, z: outer rad blend factor
            }
            else
            {
                d.AccretionSize = 0.0f;
                d.AccretionTemp = temp;
                d.AccretionPeriod = 0.0f;
                d.AccretionInner = 0.0f;
                d.AccretionVars1 = new Vector4(0.0f);
                d.AccretionVars2 = new Vector4(0.0f);
                d.AccretionVars3 = new Vector4(0.0f);
                d.AccretionVars4 = new Vector4(0.0f);
            }


            if (subtype == StarType.None)
            {
                d.SubSizeAge = new Vector2(0.0f, 0.0f); //secondary size and age
                d.SubLumTemp = new Vector2(0.0f, 0.0f); //secondary luminance and temp
                d.SubColour = new ColourF(0.0f, 0.0f, 0.0f, 0.0f); //secondary colour
                d.SubOffset = new Vector2(0.0f, 0.0f); //secondary X/Y offset in galaxy units
                d.SubRadius = 0.0f; //secondary corona radius
                d.SubShine = 0.0f; //secondary point shine value
                d.SubDensity = 0.0f;
                d.SubMass = 0.0f;
            }
            else
            {
                if (compact && !compactsub)
                {
                    rad *= 1e5f;//make sure non-neutron secondary is correct radius!
                }
                if (!compact && compactsub)
                {
                    rad *= 1e-5f;//make sure neutron secondary for non-neutron primary is correct radius!
                }
                var subsize = rnd.NextFloat(0.1f, 1.0f) * size;
                var sublum = subsize;
                var subtemp = 0.0f;// rnd.NextFloatPow(3.0f, 5.0f);
                var subcolourmult = 2.0f + rnd.NextFloat(0.0f, 4.0f);
                var subrad = rnd.NextFloat(0.1f, 1.0f) * rad;// *rnd.NextFloatPow(-2.0f, 0.0f);
                var suboffx = systsize * rnd.NextFloatPow(-5.0f, 0.0f);
                var suboffy = systsize * rnd.NextFloatPow(-5.0f, -3.0f);
                switch (subtype)
                {
                    default:
                    case StarType.NeutronStar:
                        subtemp = rnd.NextFloat(500000.0f, 1500000.0f); sublum *= 1e-2f;
                        break;
                    case StarType.BlackHole:
                        subtemp = rnd.NextFloat(100.0f, 500.0f); sublum *= 1e-5f;
                        break;
                    case StarType.Supergiant:
                        subtemp = rnd.NextFloat(2000.0f, 40000.0f);
                        break;
                    case StarType.BrightGiant:
                        subtemp = rnd.NextFloat(2000.0f, 30000.0f);
                        break;
                    case StarType.Giant:
                        subtemp = rnd.NextFloat(3000.0f, 10000.0f);
                        break;
                    case StarType.Subgiant:
                        subtemp = rnd.NextFloat(4000.0f, 9000.0f);
                        break;
                    case StarType.MainSequence:
                        subtemp = rnd.NextFloat(2000.0f, 6000.0f);
                        break;
                    case StarType.WhiteDwarf:
                        subtemp = rnd.NextFloat(6000.0f, 30000.0f);
                        break;
                    case StarType.BrownDwarf: //hot brown dwarf companions..
                        subtemp = rnd.NextFloat(100, 1000); subcolourmult *= 0.1f; subsize *= 0.2f; sublum *= 0.2f;
                        break;
                }
                var subdens = (double)density; //sub density not available.. TODO: fix? below: calculate from neutron stars
                if ((type == StarType.NeutronStar) && (subtype != StarType.NeutronStar))
                {
                    subdens *= 0.8e-15; //subrad *= 1e5f;
                }
                if ((type != StarType.NeutronStar) && (subtype == StarType.NeutronStar))
                {
                    subdens *= 0.8e15;  //subrad *= 1e-5f;
                }
                if ((type == StarType.BlackHole) && (subtype != StarType.BlackHole))
                {
                    subdens *= 2.8e-15; //subrad *= 1e5f;
                }
                if ((type != StarType.BlackHole) && (subtype == StarType.BlackHole))
                {
                    subdens *= 2.8e15;  //subrad *= 1e-5f;
                }
                var subcolour = SpaceUtils.TemperatureColour(subtemp, subcolourmult);
                if (subtype == StarType.BlackHole) { /*subcolour = new ColourF(5.0f, 0.0f, 0.0f, 1.0f);*/ }
                if (subtype == StarType.NeutronStar) { subcolour = new ColourF(0.0f, 0.0f, 5.0f, 1.0f); }
                d.SubSizeAge = new Vector2(subsize, age);
                d.SubLumTemp = new Vector2(sublum, subtemp);
                d.SubColour = subcolour;
                d.SubOffset = new Vector2(suboffx, suboffy);
                d.SubRadius = subrad;
                d.SubShine = rnd.NextFloat(0.023f, 0.031f);
                d.SubDensity = (float)subdens;
                d.SubMass = (float)(FloatUtil.FourThirdsPi * Math.Pow(subrad, 3) * subdens);

            }



            d.Base.PointColour = d.Colour;
            d.Base.PointShine = pointshine;
            d.Base.PointSize = d.SizeAge.X;
            d.Base.Radius = d.SizeAge.X;
            d.Base.SpaceSize = d.SystemSize;
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;


        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new StarData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }




        private void CreateStars()
        {
            //create top level stars, and recurse from there
            Rnd = new Rand(Seed);


            var neutronStar = (Data.Type == StarType.NeutronStar);
            var neutronStarSub = (Data.SubType == StarType.NeutronStar);
            var blackHole = (Data.Type == StarType.BlackHole);
            var blackHoleSub = (Data.SubType == StarType.BlackHole);
            var compact = neutronStar || blackHole;
            var compactSub = neutronStarSub || blackHoleSub;
            //var galaxyCore = Seed.Position == Vector3L.Zero;

            var starMass = Data.Mass * 1e20; //star mass was reduced to fit in float..
            var starHash = Seed.Hash64();
            var starRad = (double)Data.StellarRadii.X;
            var semiRad = starRad + (compact ? (double)Rnd.NextFloatPow(8.0f, 9.0f) : 0.0);//don't orbit too close to neutron stars!
            var semiMax = Math.Exp((double)Rnd.NextFloat(35.0f, 37.5f)); //1-31 trillion km (~ 0.1 - 2 ly)
            var semiMin = semiRad * ((double)Rnd.NextFloat(1.1f, 200.0f)) + (((double)FloatUtil.Saturate(Rnd.NextFloat() - 0.8f)) * semiRad * 1000.0);
            var semiSecMax = semiMax;
            var semiSecMin = semiMin;
            var semiOuterMax = semiMax;
            var semiOuterMin = semiMin;

            StarOrbit = new Orbit();
            BinaryOrbit = null;
            BarycenterOrbit = null;

            StarOrbit.Seed = Seed;
            StarOrbit.Mass = starMass;
            StarOrbit.SphereOfInfluence = semiMax;
            StarOrbit.SeedHash = starHash;
            StarOrbit.Data.Orientation = Quaternion.Identity;
            StarOrbit.OrbitOrientation = Quaternion.Identity;
            StarOrbit.Index = Orbits.Count;
            Orbits.Add(StarOrbit);

            if (Data.SubType != StarType.None)
            {
                var bm1 = starMass;
                var bm2 = Data.SubMass;
                var bratio = bm2 / (bm1 + bm2);//compute barycenter: see https://en.wikipedia.org/wiki/Barycenter
                var bpos = SubPosition;
                var bdist = bpos.Length();
                var subRad = Data.SubRadius + (compactSub ? (double)Rnd.NextFloatPow(8.0f, 9.0f) : 0.0);//don't orbit too close to neutron stars!;
                var sratio = (double)(Data.SubSizeAge.X / (Data.SizeAge.X + Data.SubSizeAge.X));

                BinaryOrbit = new Orbit();
                BinaryOrbit.Seed = Seed;
                BinaryOrbit.OrbitSibling = StarOrbit;
                BinaryOrbit.Position64 = new Vector3L(bpos);
                BinaryOrbit.OrbitOrientation = Rnd.NextQuaternion();//maybe shouldn't be completely random!
                BinaryOrbit.Mass = bm2;
                BinaryOrbit.SeedHash = starHash;// +1;
                BinaryOrbit.Data.Orientation = BinaryOrbit.OrbitOrientation;
                BinaryOrbit.Index = Orbits.Count;
                Orbits.Add(BinaryOrbit);

                BarycenterOrbit = new Orbit();
                BarycenterOrbit.Seed.Type = (long)SpaceType.Orbit;
                BarycenterOrbit.Position64 = new Vector3L(bpos * bratio);
                BarycenterOrbit.OrbitOrientation = Rnd.NextQuaternion();//maybe shouldn't be completely random!
                BarycenterOrbit.Mass = bm1 + bm2;
                BarycenterOrbit.SeedHash = starHash;// +2;
                BarycenterOrbit.Data.Orientation = BarycenterOrbit.OrbitOrientation;
                BarycenterOrbit.Index = Orbits.Count;
                Orbits.Add(BarycenterOrbit);

                semiMax = bdist * (1.0 - sratio) * 0.5 * ((double)Rnd.NextFloat(0.5f, 1.0f));//inverse ratio, because higher mass object should get bigger orbits possible.. this probably isn't correct
                semiMin = Math.Min(semiMin, semiMax);
                semiSecMax = bdist * sratio * 0.5 * ((double)Rnd.NextFloat(0.5f, 1.0f));
                semiSecMin = subRad * ((double)Rnd.NextFloat(1.1f, 200.0f)) + (((double)FloatUtil.Saturate(Rnd.NextFloat() - 0.8f)) * subRad * 1000.0);
                semiOuterMin = bdist * 2.0 * ((double)Rnd.NextFloat(1.0f, 4.0f));

                if (semiOuterMax < bdist) semiOuterMax = bdist;
                //if (semiSecMax > (semiOuterMax - bdist)) semiSecMax = (semiOuterMax - bdist);

                StarOrbit.SphereOfInfluence = semiMax; //close enough for a star
                BinaryOrbit.SphereOfInfluence = semiSecMax;
                BarycenterOrbit.SphereOfInfluence = semiOuterMax;
            }





            CreateStarSystem(StarOrbit, semiMin, semiMax);

            if (Data.SubType != StarType.None)
            {
                CreateStarSystem(BinaryOrbit, semiSecMin, semiSecMax);
                CreateStarSystem(BarycenterOrbit, semiOuterMin, semiOuterMax);
            }

            StarObject = StarOrbit?.OrbitObject as Star;
            BinaryObject = BinaryOrbit?.OrbitObject as Star;
        }
        private void CreateStarSystem(Orbit parent, double semiMajorMin, double semiMajorMax)
        {
            //parent should be the star for non-cicumbinary system (inner S-type), 
            //or the shared barycenter for circumbinary system (outer P-type)


            //create the Star entity if this orbit is for a star
            if (parent.Seed.SpaceType == SpaceType.Star)
            {
                Add(new Star(this, parent));
            }


            var maxItems = 50.0f;
            if (Data.SubType != StarType.None)
            {
                maxItems = 25.0f;//don't go too crazy in binary systems..
            }
            switch (Data.Type)  //based on the type, adjust the number of items
            {
                case StarType.BlackHole: maxItems = 8.0f; break;
                case StarType.NeutronStar: maxItems = 7.0f; break;
            }


            var itemCount = (uint)Rnd.NextFloat(0.0f, maxItems); //top-level item limit
            var semiCur = semiMajorMin;

            for (var i = 0; i < itemCount; i++)
            {
                var semiNextVar = Rnd.NextFloat();
                var semiNextMin = (semiNextVar < 0.03f) ? 1.1f : 1.5f; //occasionally very close spacing (10%)
                var semiNextMax = (semiNextVar > 0.98f) ? Rnd.NextFloatPow(0.5f, 5.0f) : 3.0f; //occasionally very far spacing (3-100000 times)
                var semiNext = semiCur * ((double)Rnd.NextFloat(semiNextMin, semiNextMax));
                //var itemFrac = (itemCount > 1) ? i / ((double)(itemCount - 1)) : 0.0;

                if (Rnd.NextFloat() > 0.8f) //spawn an asteroid belt.
                {
                    if (semiNext > semiMajorMax) break;//don't go too far..
                    var smrng = semiNext - semiCur;
                    var width = smrng * ((double)Rnd.NextFloat(0.1f, 0.9f));
                    var smmin = semiCur + ((smrng - width) * 0.5);
                    var smmax = smmin + width;
                    semiNext += width;

                    CreateAsteroidBelt(parent, smmin, smmax);

                }
                else //spawn a planet.
                {

                    var planetMass = 1.5 * Rnd.NextFloatPow(21.0f, 29.0f); //TODO: mass distribution curve?

                    CreatePlanetSystem(parent, semiCur, planetMass, false, null);

                }

                semiCur = semiNext;
                if (semiCur > semiMajorMax) break;
            }

        }
        private void CreateAsteroidBelt(Orbit parent, double semiMajorMin, double semiMajorMax)
        {
            //create an asteroid belt within the given distances from a parent star

            var width = semiMajorMax - semiMajorMin;
            var thickness = width * ((double)Rnd.NextFloat(0.01f, 0.1f));//todo: change this based on area's density..
            var beltSeed = new AsteroidBeltSeed();
            beltSeed.Seed.Type = (long)SpaceType.AsteroidBelt;
            beltSeed.Seed.Parent = parent.SeedHash;
            beltSeed.SemiMajorMin = (float)semiMajorMin;
            beltSeed.SemiMajorMax = (float)semiMajorMax;
            beltSeed.Thickness = (float)thickness;
            beltSeed.Density = Rnd.NextFloatPow(-3.0f, -1.0f);
            beltSeed.Index = (ushort)parent.BeltCount;
            beltSeed.ParentIndex = (ushort)parent.Index;
            beltSeed.Flags = Rnd.NextUInt(); //TODO: asteroid belt flags..
            beltSeed.CompositionData = Rnd.NextUInt(); //TODO: asteroid belt composition...

            var beltOrbit = new Orbit();
            beltOrbit.OrbitParent = parent;
            beltOrbit.IsBelt = true;
            beltOrbit.Seed = beltSeed.Seed;
            beltOrbit.BeltData.Random(ref Rnd, (float)semiMajorMin, (float)semiMajorMax);
            beltOrbit.BeltData.ComputeOrientation();
            beltOrbit.BeltData.ComputePeriod(parent.Mass);
            beltOrbit.OrbitOrientation = Quaternion.Identity;
            beltOrbit.Index = Orbits.Count;
            beltOrbit.UpdateBounds();
            Orbits.Add(beltOrbit);

            var belt = new AsteroidBelt(this, beltSeed.Seed);
            belt.Orbit = beltOrbit;
            belt.System = this;
            beltOrbit.OrbitObject = belt;
            Objects.Add(belt);

        }
        private Orbit CreatePlanetSystem(Orbit parent, double semiMajor, double totalMass, bool inRing, Orbit optOrbit)
        {
            //create a planet (or maybe binary) at the given distance from a parent (star or planet)

            //calculate sphere of influence for total mass - total potential system size
            //divide total mass among bodies
            //small chance to create a binary system
            //optionally use the specified orbital parameters for the created planet/binary


            //Charon  radius:    606 km    mass: 1.55 e21 kg    density: 1710 kg/m3
            //Pluto   radius:   1188 km    mass: 1.31 e22 kg    density: 1880 kg/m3   semiMajor: 5906 Gm
            //Moon    radius:   1737 km    mass: 7.35 e22 kg    density: 3340 kg/m3
            //Mercury radius:   2440 km    mass: 3.29 e23 kg    density: 5430 kg/m3   semiMajor:   58 Gm
            //Mars    radius:   3390 km    mass: 6.39 e23 kg    density: 3930 kg/m3   semiMajor:  228 Gm
            //Venus   radius:   6052 km    mass: 4.87 e24 kg    density: 5240 kg/m3   semiMajor:  108 Gm
            //Earth   radius:   6371 km    mass: 5.97 e24 kg    density: 5510 kg/m3   semiMajor:  150 Gm   (1AU = 1.496 e8 km)
            //Neptune radius:  24622 km    mass: 1.02 e26 kg    density: 1640 kg/m3   semiMajor: 4500 Gm
            //Uranus  radius:  25362 km    mass: 8.68 e25 kg    density: 1270 kg/m3   semiMajor: 2875 Gm
            //Saturn  radius:  58232 km    mass: 5.68 e26 kg    density:  687 kg/m3   semiMajor: 1433 Gm
            //Jupiter radius:  69911 km    mass: 1.89 e27 kg    density: 1330 kg/m3   semiMajor:  778 Gm
            //Sun     radius: 696000 km    mass: 1.99 e30 kg    density: 1410 kg/m3


            var planet = (Planet)null;
            var parentPlanet = (Planet)null;//if parent is a planet
            var planetOrbit = (Orbit)null;//for created planet
            var barycenterOrbit = (Orbit)null;//for created barycenter
            var satelliteParent = (Orbit)null;//for child satellites

            var crazyOrbit = (Rnd.NextFloat() < (0.02f));//small chance of creating a crazy orbit for this thing

            var starDist = semiMajor;
            var parentType = parent.Seed.SpaceType;
            var hasSibling = (parentType == SpaceType.Orbit);//parent is a barycenter, this is already a binary..
            var isMoon = (parentType == SpaceType.Planet) || (parentType == SpaceType.Orbit);
            var depth = 0;
            if (isMoon)
            {
                depth++;
                var prnt = parent;
                while ((prnt != null) && (prnt.OrbitParent != null))
                {
                    starDist += prnt.OrbitParent.Data.SemiMajor;
                    prnt = prnt.OrbitParent;
                    depth++;
                }
            }
            if (parentType == SpaceType.Planet)
            {
                parentPlanet = parent.OrbitObject as Planet;
            }

            var sinfo = new StarSeedInfo(Seed.Scale);//current star system info

            //basic classification and density: http://beyondearthlyskies.blogspot.com/2015/07/classifying-planets-brown-dwarfs-stars.html
            var inner = (starDist < 3e11); //~2AU
            var gasGiant = (totalMass > (inner ? 5.67e26 : 5.67e25)); //gas giant (0.3 Jupiter mass), outer giants can be smaller
            var brownDwarf = (totalMass > 1.134e29); //brown dwarf (60 Jupiter mass)
            var protosystem = (sinfo.Age < 100);//proto if age<100Myrs
            var density = Rnd.NextFloat(800.0f, 1200.0f);
            if (gasGiant)
            {
                density *= (float)(0.1 + (totalMass * 6.666e-28)); //density increasing with mass for giant planets
            }
            else //low mass, terrestrial
            {
                density *= Rnd.NextFloat(0.8f, 9.0f);
            }

            var radius = Math.Cbrt(totalMass / (double)(density * FloatUtil.FourThirdsPi)); //inverse volume


            var soi = semiMajor * Math.Pow(totalMass / parent.Mass, 0.4); //https://en.wikipedia.org/wiki/Sphere_of_influence_(astrodynamics)
            var semiMajorMax = soi * (double)Rnd.NextFloat(0.05f, 0.2f); //maximum for satellites/rings in this system
            var semiMajorMin = radius * (double)Rnd.NextFloatPow(0.45f, 2.3f); //minimum for satellites/rings in this system

            var binaryChance = 0.2f * FloatUtil.Saturate((float)(1e-12 * (semiMajor - 1e11))); //don't make inner planets binaries..
            var binary = (Rnd.NextFloat() < binaryChance);
            if (gasGiant) binary = false;
            //if (hasSibling || isMoon) binary = false;//force no binary recursion
            if (depth > 5) binary = false;//don't go forever....


            if (binary) //for binary system, generate 2 separate planet systems by recursion
            {
                //generate mass split factor, orbit distance, and barycenter
                //https://en.wikipedia.org/wiki/Barycenter
                //the minimum distance is the roche limit: https://en.wikipedia.org/wiki/Roche_limit
                //which is ~1.26 * radius for 2 equal bodies.


                var massSplit = Rnd.NextFloat(0.05f, 0.5f); //makes 5% - 50% (of barycenter dist)
                var distSplit = Rnd.NextFloatPow(-5.0f, -0.5f); //makes 0.00001 - 0.3 (of semiMajorMax)
                var mass1 = totalMass * (1.0 - massSplit);
                var mass2 = totalMass * massSplit;
                var bdist = semiMajorMax * distSplit;
                if (bdist < (radius * 5.0)) //make sure bdist is bigger than the radii! //todo: improve this..
                {
                    bdist += (radius * 6.0);
                }

                var bratio = mass2 / (mass1 + mass2);//compute barycenter..
                var semiMajor1 = bdist * bratio;
                var semiMajor2 = bdist * (1.0 - bratio);

                semiMajorMin += (bdist * 2.5); //make sure circumbinary satellites aren't too close..



                barycenterOrbit = new Orbit();
                barycenterOrbit.OrbitParent = parent;
                barycenterOrbit.Seed.Type = (long)SpaceType.Orbit;
                barycenterOrbit.Mass = totalMass;
                barycenterOrbit.SphereOfInfluence = soi;
                barycenterOrbit.SeedHash = parent.SeedHash;
                barycenterOrbit.Radius = (long)(bdist * 2.0); //radius can be used by some things, eg rings calculation below
                if (optOrbit != null)
                {
                    barycenterOrbit.Data = optOrbit.Data;
                }
                else
                {
                    barycenterOrbit.Data.Random(ref Rnd, semiMajor, crazyOrbit, false);
                    barycenterOrbit.Data.ComputeOrientation();
                    barycenterOrbit.Data.ComputePeriod(parent.Mass);
                }
                if (Rnd.NextFloat() < 0.15f)//moderately small chance of random axis orientation
                {
                    barycenterOrbit.Orientation = Rnd.NextQuaternion();
                }
                barycenterOrbit.OrbitOrientation = barycenterOrbit.Orientation;
                barycenterOrbit.Index = Orbits.Count;//parent.PlanetCount
                barycenterOrbit.UpdateBounds();
                Orbits.Add(barycenterOrbit);

                satelliteParent = barycenterOrbit;

                parent.PlanetCount++;


                //adjust created orbits to use the barycenter...
                //period, eccentricity, ascending node, periapsis offset, inclination all need to be the same for both,
                //but periapsis arg needs to be +/-pi
                var orbit1 = new Orbit();
                var orbit2 = new Orbit();
                orbit2.Data.Random(ref Rnd, semiMajor2, (Rnd.NextFloat() < 0.2f));//fairly high chance of crazy binary orbit
                orbit2.Data.ComputePeriod(mass1);
                orbit2.Data.ComputeOrientation();
                orbit2.OrbitOrientation = barycenterOrbit.OrbitOrientation;
                orbit2.UpdateBounds();
                orbit1.Data = orbit2.Data;
                orbit1.Data.SemiMajor = semiMajor1;
                orbit1.Data.PeriapsisArg += Math.PI; if (orbit1.Data.PeriapsisArg > FloatUtil.TwoPi) orbit1.Data.PeriapsisArg -= FloatUtil.TwoPi; //opposite orbits
                orbit1.Data.ComputeOrientation();
                orbit1.OrbitOrientation = barycenterOrbit.OrbitOrientation;
                orbit1.UpdateBounds();

                CreatePlanetSystem(barycenterOrbit, semiMajor1, mass1, false, orbit1);
                CreatePlanetSystem(barycenterOrbit, semiMajor2, mass2, false, orbit2);

            }
            else //it's not a binary, so make a planet body.
            {
                var atmo = totalMass > 1e22;
                var ocean = Rnd.NextFloat() >= 0.1f;
                var cloud = Rnd.NextFloat() >= 0.9f;

                var flags = PlanetSeedFlags.None;
                if (atmo) flags |= PlanetSeedFlags.Atmosphere;
                if (!gasGiant) flags |= PlanetSeedFlags.Terrain;
                if ((atmo && ocean) || gasGiant) flags |= PlanetSeedFlags.Ocean;
                if ((atmo && cloud) || gasGiant) flags |= PlanetSeedFlags.Cloud;

                if (!gasGiant)
                {
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Mared;   //todo: surface flags...
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Cratered;
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Volcanic;
                    if (Rnd.NextFloat() > 0.1f) flags |= PlanetSeedFlags.Tectonic;
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Cracked;
                    if (Rnd.NextFloat() > 0.9f) flags |= PlanetSeedFlags.Molten;
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Frozen;
                    if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.Rivers;
                }

                if (isMoon) flags |= PlanetSeedFlags.IsSatellite;
                if (inRing) flags |= PlanetSeedFlags.InRing;
                //if () flags |= PlanetSeedFlags.HasRings;//todo: how to tell?
                if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.TidallyLocked;//todo: how to tell?
                if (Rnd.NextFloat() > 0.5f) flags |= PlanetSeedFlags.TidallyStressed;//todo: how to tell?
                if (Rnd.NextFloat() > (gasGiant ? 0.1f : 0.5f)) flags |= PlanetSeedFlags.Magnetic;
                if (brownDwarf || protosystem) flags |= PlanetSeedFlags.Emissive;
                if ((Rnd.NextFloat() < 0.001f) || protosystem) flags |= PlanetSeedFlags.Protoplanet;//todo: check is random chance ok?
                if (totalMass < 1e20) flags |= PlanetSeedFlags.Irregular;

                var composition = 0ul;

                var planetSeed = new PlanetSeed();
                planetSeed.Seed.Type = (long)SpaceType.Planet;
                planetSeed.Seed.Parent = parent.SeedHash;
                planetSeed.Mass = (float)totalMass;
                planetSeed.Radius = (float)radius;
                planetSeed.SemiMajor = (float)semiMajor;
                planetSeed.StarDistance = (float)starDist;
                planetSeed.Index = (ushort)parent.PlanetCount;
                planetSeed.ParentIndex = (ushort)parent.Index;
                planetSeed.Flags = flags;
                planetSeed.CompositionData = composition;

                planetOrbit = new Orbit();
                planetOrbit.Seed = planetSeed.Seed;
                planetOrbit.OrbitParent = parent;
                planetOrbit.Mass = totalMass;
                planetOrbit.SphereOfInfluence = soi;
                planetOrbit.SeedHash = parent.SeedHash;// planetSeed.SeedValue.Hash64();//cache the hash for children's use
                if (optOrbit != null)
                {
                    planetOrbit.Data = optOrbit.Data;
                }
                else
                {
                    planetOrbit.Data.Random(ref Rnd, semiMajor, crazyOrbit, false);
                    planetOrbit.Data.ComputeOrientation();
                    planetOrbit.Data.ComputePeriod(parent.Mass);
                }
                planetOrbit.Index = Orbits.Count;//parent.PlanetCount;
                planetOrbit.UpdateBounds();
                Orbits.Add(planetOrbit);

                satelliteParent = planetOrbit;

                planet = new Planet(this, planetSeed.Seed);
                planet.Orbit = planetOrbit;
                planet.System = this;
                planet.ParentPlanet = parentPlanet;
                planetOrbit.OrbitObject = planet;
                planetOrbit.OrbitOrientation = planet.Data.Orientation;
                Objects.Add(planet);

                parent.PlanetCount++;

                if (parentPlanet != null)
                {
                    parentPlanet.AddMoon(planet);
                }

            }





            //spawn the satellites.. for a binary system this will produce the circumbinary satellites for the barycenter only.
            //any inner satellites will be created by recursion.

            var satelliteCount = (uint)(Math.Log(((float)totalMass * 2e-24f * Rnd.NextFloat(0.5f, 3.0f)) + 1.0f) * Rnd.NextFloat(0.4f, 4.0f));
            if (semiMajor < 1e11) satelliteCount = (uint)(satelliteCount * 0.2f);//less satellites for inner planets..
            if (semiMajorMax <= semiMajorMin) satelliteCount = 0; //this could happen for binary planets..
            if (totalMass < 1e22) satelliteCount = 0; //shouldn't be possible anyway..
            if (depth > 5) satelliteCount = 0; //just to make sure not to recurse forever!
            if (satelliteCount > 25) satelliteCount = 20 + (uint)Rnd.NextFloat(0.0f, 10.0f); //try to have a limit..

            var semiPrev = radius * Rnd.NextFloat(1.2f, 1.5f); //if the first satellite is a ring, go deep
            var semiCur = semiMajorMin;
            var ringPrev = false;
            var ringNext = false;

            for (var s = 0u; s < satelliteCount; s++)
            {

                var semiNextVar = Rnd.NextFloat();
                var semiNextMin = (semiNextVar < 0.03f) ? 1.1f : 1.5f; //occasionally very close spacing (10%)
                var semiNextMax = (semiNextVar > 0.98f) ? Rnd.NextFloatPow(0.5f, 5.0f) : 3.0f; //occasionally very far spacing (3-100000 times)
                var semiNext = semiCur * ((double)Rnd.NextFloat(semiNextMin, semiNextMax));
                var satelliteMass = Math.Min(totalMass, 2e27f) * (double)Rnd.NextFloatPow(-7.0f, gasGiant ? -3.5f : -1.2f);
                //TODO: Roche limit!! need to reduce the max mass for close satellites...


                var ringChance = 0.5f;
                if (binary) ringChance = 0.0f;
                ringNext = (planetOrbit != null) && (Rnd.NextFloat() < ringChance);
                var satinring = ringPrev || ringNext; //so we can know if the current planet/moon is in a ring...


                //spawn a moon system (recurse)
                var satelliteThing = CreatePlanetSystem(satelliteParent, semiCur, satelliteMass, satinring, null);


                var satrad = (float)satelliteThing.Radius; // * meters per unit (1.0 for star space)
                var sminrad = (float)satelliteThing.Data.GetMinRadius();
                var smaxrad = (float)satelliteThing.Data.GetMaxRadius();
                var ringmax = sminrad - satrad * 1.5f;
                var ringmin = (float)semiPrev;
                ringPrev = false;
                if (ringmax <= ringmin) ringNext = false;
                if (ringNext) //spawn a ring.. (but not for binary barycenters, only due to current rendering limitation)
                {
                    var ringthick = (float)semiCur * 0.001f;//dense rings only 1/100 of this
                    var ringDens = FloatUtil.Saturate((1.0f - (s / ((float)satelliteCount))) * Rnd.NextFloat(0.02f, 0.3f));//decreasing density with radius
                    var ringSeed = new PlanetRingSeed();
                    ringSeed.Seed.Type = (long)SpaceType.PlanetRing;
                    ringSeed.Seed.Parent = planetOrbit.SeedHash;
                    ringSeed.SemiMajorMax = ringmax;
                    ringSeed.SemiMajorMin = ringmin;
                    ringSeed.Thickness = ringthick;
                    ringSeed.Density = ringDens;
                    ringSeed.Index = (ushort)planetOrbit.BeltCount;//.Rings.size();
                    ringSeed.ParentIndex = (ushort)planetOrbit.Index;
                    ringSeed.Flags = 0; //todo: rings flags
                    ringSeed.CompositionData = 0; //todo: rings composition data
                    var ringOrbit = new Orbit();
                    ringOrbit.OrbitParent = planetOrbit;
                    ringOrbit.Seed = ringSeed.Seed;
                    ringOrbit.IsBelt = true;
                    ringOrbit.BeltData.Random(ref Rnd, ringmin, ringmax);
                    ringOrbit.BeltData.ComputeOrientation();
                    ringOrbit.BeltData.ComputePeriod(totalMass);
                    ringOrbit.OrbitOrientation = Quaternion.Identity;
                    ringOrbit.Radius = (long)semiNext;//is this correct..?
                    ringOrbit.Index = Orbits.Count;
                    ringOrbit.UpdateBounds();
                    Orbits.Add(ringOrbit);

                    planetOrbit.BeltCount++;

                    var ring = new PlanetRing(this, ringSeed.Seed);
                    ring.Orbit = ringOrbit;
                    ring.System = this;
                    ring.Planet = planet;
                    ringOrbit.OrbitObject = ring;
                    Objects.Add(ring);

                    planet.AddRing(ring);

                    ringPrev = true;
                }

                semiPrev = (double)(smaxrad + satrad * 2.0f);//use the outer limit of the current orbit for the next rings minimum..
                semiCur = semiNext;
                if (semiCur > ((double)semiMajorMax)) break;
            }

            return satelliteParent;
        }



        public override void Update(float elapsed)
        {
            if ((Background == null) && (ParentSpace != null) && (Cache != null))
            {
                //make sure the parent space's streaming thread is all caught up before initialising background
                var psd = (ParentSpace.StreamPosition64Prev - Position64).ToVector3().Length();
                var sud = ParentSpace.StreamingUpdateDistance + BoundingSphere.Radius;
                if (psd <= sud)
                {
                    InitBackground(Size * 0.98f);
                }
            }

            base.Update(elapsed);

            //compute orbits and reposition body entities
            OrbitCurrentTime += (double)elapsed * OrbitSpeedSetting.GetFloat();
            for (int i = 0; i < Orbits.Count; i++)
            {
                Orbits[i].Update(elapsed, OrbitCurrentTime, UnitsPerMeter);
            }

            var ents = StreamEntities.ActiveSet;
            foreach (var ent in ents)
            {
                if (ent is Space space)
                {
                    space.UpdateLightSources();
                }
            }
        }

        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);
            var isbackgr = (proj.View.Type == SceneViewType.CubeMap);
            if (isbackgr) return;//don't render any of this into the background view

            var bg = proj.Level?.Background;
            if ((bg != null) && bg.IsActive)//only render entities if the background is currently showing.
            {
                var minsize = 0.0f;
                for (int i = 0; i < Entities.Count; i++)
                {
                    var entity = Entities[i];
                    CullOrAddEntity(proj, entity, minsize, isshadow, isscreen);
                }
            }

            //add orbit entities if orbits are enabled
            if ((proj.View.Params.Type == SceneViewType.Screen) && (ShowOrbitsSetting.GetBool() == true))
            {
                var drawdist = OrbitDrawDistSetting.GetFloat();
                var ppos = proj.Params.Position64;
                for (int i = 0; i < Orbits.Count; i++)
                {
                    var o = Orbits[i];
                    if (o == null) continue;
                    if (o.OrbitParent == null) continue;
                    if (o.Seed.SpaceType == SpaceType.PlanetRing) continue;
                    var c = o.OrbitParent.Position64.RelativeTo(ppos, 1.0f);
                    var d = c.Length();
                    var r = o.BoundingSphere.Radius;
                    if ((d / r) > drawdist) continue;
                    if (proj.Frustum.ContainsSphereNoOpt(ref c, o.BoundingSphere.Radius))
                    {
                        proj.Entities.Add(o);
                    }
                }
            }

            if (isscreen)
            {
                var pos = proj.Params.Position64;
                if (StarObject != null)
                {
                    StarObject.FlareColour = FilterLightSource(StarObject.Colour, StarObject.Position64, pos);
                }
                if (BinaryObject != null)
                {
                    BinaryObject.FlareColour = FilterLightSource(BinaryObject.Colour, BinaryObject.Position64, pos);
                }
            }

        }


        public override void GetPrimaryLightSources(in Vector3L pos, out SpaceLightSource l1, out SpaceLightSource l2)
        {
            var ls1 = GetLightSource(0, pos);
            var ls2 = GetLightSource(1, pos);
            var l1pri = ls1.ColourFiltered.ToVector3().Length() > ls2.ColourFiltered.ToVector3().Length();
            l1 = l1pri ? ls1 : ls2;//put the brightest one first
            l2 = l1pri ? ls2 : ls1;
        }


        public SpaceLightSource GetLightSource(int index, in Vector3L pos, bool filter = true)
        {
            var star = (index == 0) ? StarObject : BinaryObject;
            return GetLightSource(star, pos, filter);
        }
        public SpaceLightSource GetLightSource(Star star, in Vector3L pos, bool filter = true)
        {
            var s = new SpaceLightSource();
            if (star != null)
            {
                var lum = star.LumTemp.X;
                var rad = star.Radius;
                var col = star.Colour;
                var relPos = pos - star.Position64;
                var relPosD = relPos.ToVector3D();
                var lumfac = 1e11;//distsq where luminance multiplier would be 1.0 
                var minsq = 1e14;//equates to min 10Mm^2
                var minbright = 0.01f;// (star == StarObject) ? 0.01f : 0.001f;
                var maxbright = 500.0f;
                var stardistsq = Math.Max(Vector3D.LengthSq(relPosD), minsq);
                var starbright = Math.Max(Math.Min((float)(lum * lumfac / stardistsq), maxbright), minbright);//it's the inverse square law
                col *= starbright;
                s.Direction = relPos.ToVector3().GetSafeNormal();
                s.Colour = col;
                s.ColourFiltered = filter ? FilterLightSource(col, star.Position64, pos) : col;
                s.ApparentSize = rad / ((float)Vector3D.Length(relPosD));
            }
            return s;
        }

        public ColourF FilterLightSource(in ColourF lightCol, in Vector3L lightPos, in Vector3L pos)
        {
            var ld = (pos - lightPos).ToVector3().GetSafeNormal();
            return FilterLightSource(lightCol, ld, pos);
        }
        public ColourF FilterLightSource(in ColourF lightCol, in Vector3 lightDir, in Vector3L pos)
        {
            //account for planet atmospheres etc that might be between pos and lightPos
            if (lightCol == default) return lightCol;//can't attenuate nothing
            var c = lightCol;
            var ents = StreamEntities.ActiveSet;
            foreach (var ent in ents)//TODO: really should order this from farthest to nearest!
            {
                if (ent is Planet planet)
                {
                    var prel = TransformToChild(pos, planet);
                    c = planet.GetAttenuatedLight(c, lightDir, prel);
                }
                if (ent is PlanetRing ring)
                {
                    var rrel = TransformToChild(pos, ring);
                    c = ring.GetAttenuatedLight(c, lightDir, rrel);
                }
            }

            return c;
        }


        public void UpdateFlareLightSource(StarSystem forsystem, in Vector3L pos)
        {
            //update the flare source for the given system, filtered by this system's planets
            //(from the given view position in this system)
            //assumes that these both have the same parent space (galaxy)...
            if (forsystem == null) return;

            var ucon = ParentSpace.MetersPerUnit * UnitsPerMeter;
            var lpos = pos.ToVector3D();
            var gpos1 = (forsystem.Position64 - Position64).ToVector3D();
            var gpos2 = gpos1 + forsystem.Orientation.Multiply(new Vector3D(forsystem.SubOffset));
            var spos1 = lpos - (OrientationInv.Multiply(gpos1) * ucon);
            var spos2 = lpos - (OrientationInv.Multiply(gpos2) * ucon);
            var sdir1 = Vector3D.Normalize(spos1).ToVector3();
            var sdir2 = Vector3D.Normalize(spos2).ToVector3();
            var scol1 = forsystem.Data.Colour;
            var scol2 = forsystem.Data.SubColour;
            var fcol1 = FilterLightSource(scol1, sdir1, pos);
            var fcol2 = FilterLightSource(scol2, sdir2, pos);
            forsystem.FlareColour = fcol1;
            forsystem.FlareColourSub = fcol2;
        }


    }


    public class Star : Entity //entity in the StarSystem to represent an actual star body
    {
        public Orbit Orbit;
        public StarSystem System;
        public StarType Type; //see StarType
        public Vector2 SizeAge; //x: size, y: age
        public Vector2 LumTemp; //x: lum, y: temp
        public ColourF Colour;
        public float PointSize;
        public float Shine; //point shine value
        public float Radius; //photosphere radius
        public float Density; //in kg/m^3
        public float Mass; //in 1e20*kg
        public bool IsSecondary;
        public ColourF FlareColour;//including attenuation from atmospheres etc

        public Star(StarSystem system, Orbit orbit)
        {
            Level = system;
            System = system;
            Orbit = orbit;
            Orbit.OrbitObject = this;
            IsSecondary = orbit.OrbitSibling != null;

            ref var d = ref system.Data;
            Name = system.StarName + (IsSecondary ? " B" : ((d.SubType != StarType.None) ? " A" : ""));

            if (IsSecondary)
            {
                Type = d.SubType;
                SizeAge = d.SubSizeAge;
                LumTemp = d.SubLumTemp;
                Colour = d.SubColour;
                PointSize = d.SubSizeAge.X;
                Shine = d.SubShine;
                Radius = d.SubRadius;
                Density = d.SubDensity;
                Mass = d.SubMass;
                Position64 = orbit.Position64;
            }
            else
            {
                Type = d.Type;
                SizeAge = d.SizeAge;
                LumTemp = d.LumTemp;
                Colour = d.Colour;
                PointSize = d.Base.PointSize;
                Shine = d.Base.PointShine;
                Radius = d.StellarRadii.X;
                Density = d.Density;
                Mass = d.Mass;
            }

            Piece = StarPiece.Piece;
            UpdateBounds();
        }

        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Radius * 2.0f;
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

    }


    public struct StarData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //how this star is oriented in the parent
        public Quaternion OrientationInv; //inverse orientation...
        public Vector2 SizeAge; //x: size, y: age
        public Vector2 LumTemp; //x: lum, y: temp
        public Vector4 StellarRadii; //in meters, x: photosphere; y: schwarzschild
        public float Mass; //in 1e20*kg
        public float Density; //in kg/m^3
        public StarType Type; //see StarType
        public StarType SubType; //for secondary - see StarType
        public ColourF Colour;
        public float SystemSize;
        public float RotationPeriod; //seconds per full rotation
        public float PrecessionAngle; //angle offset of star axis precession, for eg jets
        public float PrecessionPeriod; //time for one revolution of precession, for eg jets
        public float JetsSize; //length and intensity of any astrophysical jets
        public float AccretionSize; //outer radius of accretion disk
        public float AccretionTemp; //temperature of accretion disk
        public float AccretionPeriod; //inverse seconds per full accretion rotation
        public float AccretionInner; //accretion disk inner rad, in schwarzschild radius units
        public Vector4 AccretionVars1; //shader accretion disk vars: x: spiral, y: spiralrange, z: rmult, w: alphamult
        public Vector4 AccretionVars2; //shader accretion disk vars: xy: s3 UV mult, zw: s4 UV mult
        public Vector4 AccretionVars3; //shader accretion disk vars: x: s1add, y: s1mult, z: s3mult, w: s4mult
        public Vector4 AccretionVars4; //shader accretion disk vars: x: brightness, y: inner rad blend factor, z: outer rad blend factor
        public Vector2 SubSizeAge; //secondary size and age
        public Vector2 SubLumTemp; //secondary luminance and temp
        public ColourF SubColour; //secondary colour
        public Vector2 SubOffset; //secondary X/Y offset in galaxy units
        public float SubShine; //secondary point shine value
        public float SubRadius; //secondary photosphere radius
        public float SubDensity; //secondary density
        public float SubMass; //secondary mass


    }

    public enum StarType : byte
    {
        BlackHole = 0,
        MainSequence = 1,
        Subgiant = 2,
        Giant = 3,
        BrightGiant = 4,
        Supergiant = 5,
        WhiteDwarf = 6,
        BrownDwarf = 7,
        NeutronStar = 8,
        None = 255,
    }
    public class StarTypes
    {
        public static string Format(StarType type, in Seed seed)
        {
            switch (type)
            {
                default:
                case StarType.None: return "Unknown";
                case StarType.BlackHole:
                    if (seed.Position == Vector3L.Zero) return "Supermassive Black Hole";
                    else return "Black Hole";
                case StarType.MainSequence: return "Main Sequence";
                case StarType.Subgiant: return "Subgiant";
                case StarType.Giant: return "Giant";
                case StarType.BrightGiant: return "Bright Giant";
                case StarType.Supergiant: return "Supergiant";
                case StarType.WhiteDwarf: return "White Dwarf";
                case StarType.BrownDwarf: return "Brown Dwarf";
                case StarType.NeutronStar: return "Neutron Star";
            }
        }
    }
    public enum StarSeedFlags : byte
    {
        None = 0,
        InCluster = 1,
        InNebula = 2,
    }
    public struct StarSeedInfo
    {
        public ulong Value;
        public long ScaleValue
        {
            get => (long)Value;
            set => Value = (ulong)value;
        }
        public byte NodeScale           //0x00000000000000FF - node scale, power of 2
        {
            get => GetByte(0);
            set => SetByte(0, value);
        }
        public StarType StarType        //0x000000000000FF00 - star type
        {
            get => (StarType)GetByte(8);
            set => SetByte(8, (byte)value);
        }
        public StarType StarSubType     //0x0000000000FF0000 - secondary star type (subtype)
        {
            get => (StarType)GetByte(16);
            set => SetByte(16, (byte)value);
        }
        public StarSeedFlags Flags      //0x00000000FF000000 - flags
        {
            get => (StarSeedFlags)GetByte(24);
            set => SetByte(24, (byte)value);
        }
        public ushort Temperature       //0x0000FFFF00000000 - temperature, deg K / 100
        {
            get => GetUShort(32);
            set => SetUShort(32, value);
        }
        public ushort Age               //0xFFFF000000000000 - age range, Myr
        {
            get => GetUShort(48);
            set => SetUShort(48, value);
        }


        public StarSeedInfo(ulong value)
        {
            Value = value;
        }
        public StarSeedInfo(long value)
        {
            Value = (ulong)value;
        }

        private byte GetByte(int offset)
        {
            return (byte)((Value >> offset) & 0xFF);
        }
        private void SetByte(int offset, byte value)
        {
            var mask = ~(0xFFul << offset);
            Value = (Value & mask) + (((ulong)value) << offset);
        }
        private ushort GetUShort(int offset)
        {
            return (ushort)((Value >> offset) & 0xFFFF);
        }
        private void SetUShort(int offset, ushort value)
        {
            var mask = ~(0xFFFFul << offset);
            Value = (Value & mask) + (((ulong)value) << offset);
        }
    }


}
