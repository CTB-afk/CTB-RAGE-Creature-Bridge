using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Shaders;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Planet : Space
    {
        public PlanetSeed PlanetSeed;
        public PlanetData Data;
        public Orbit Orbit;
        public StarSystem System;
        public Planet ParentPlanet;
        public Atmosphere Atmosphere;
        public PlanetTerrain Terrain;
        public List<Planet> Moons;
        public List<PlanetRing> Rings;
        public List<PlanetLightSource> LightSources;

        public Planet(Space parent, in Seed seed) : base(SpaceType.Planet, parent, true, true)
        {
            SetSeed(seed);
            Generate(seed, ref Data);
            SetSize((long)(Data.Base.SpaceSize * 10000.0f));
            PlanetSeed = new PlanetSeed(seed);
            Orientation = Data.Orientation;//this is just temporary, actual orientation will get updated
            OrientationInv = Data.OrientationInv;
            Movable = true;
            LodNodes = true;
            LodNodesDistMin = Data.AtmosphereInnerRad;
            LodNodesDistMax = Data.AtmosphereOuterRad * 200;
            LodNodesDepthMin = 2;
            UpdateBounds();
        }
        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var r = Data.AtmosphereOuterRad;//*star.UnitsPerMeter
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

        public static void Generate(in Seed seed, ref PlanetData d)
        {
            //generate the planet data.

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

            //orbit semi major axis, eccentricity
            //mercury:    57,909,050 km,  0.205630
            //earth:     149,598,261 km,  0.01671123
            //jupiter:   778,547,200 km,  0.048775
            //neptune: 4,498,542,600 km,  0.00867797

            var rnd = new Rand(seed);
            var planetSeed = new PlanetSeed(seed);

            var hasTerrain = planetSeed.HasTerrain();
            var isSatellite = planetSeed.IsSatellite();
            var isEmissive = planetSeed.IsEmissive();
            var isProto = planetSeed.IsProtoplanet();
            var hasTectonics = planetSeed.IsTectonic();
            var hasVolcanoes = planetSeed.IsVolcanic();
            var hasCraters = planetSeed.IsCratered();
            var hasOcean = planetSeed.HasOcean();

            var semiMajor = planetSeed.SemiMajor;
            var innerrad = planetSeed.Radius;// (atmosphere base)
            var type = 0;
            var variation = rnd.NextFloat(0.0f, 1.0f);
            var atmosmin = 1.01f;
            var atmosmax = 1.05f;


            if (innerrad > 100000000.0f) //for big planets, expand the atmosphere a bit
            {
                atmosmin = 1.07f;
                atmosmax = 1.2f;
            }
            else if (innerrad > 30000000.0f)
            {
                atmosmin = 1.05f;
                atmosmax = 1.1f;
            }



            d.Class = new Vector2((float)type, variation);
            d.Orientation = (rnd.NextQuaternion());// *0.1f);
            if (rnd.NextFloat() > 0.03f)//only moderately small chance of random axis orientation
            {
                d.Orientation.W = 5.0f; //most axis orientations will be sort of aligned with the parent...
            }
            d.Orientation = Quaternion.Normalize(d.Orientation);
            d.OrientationInv = Quaternion.Normalize(Quaternion.Inverse(d.Orientation));

            d.AtmosphereInnerRad = innerrad;
            d.AtmosphereOuterRad = rnd.NextFloat(d.AtmosphereInnerRad * atmosmin, d.AtmosphereInnerRad * atmosmax);
            d.AtmosphereBrightness = 1.0f;
            d.AtmosphereOpacity = rnd.NextFloat(0.98f, 1.02f);

            var ac = Vector3.Abs(Vector3.Normalize(rnd.NextVector3() * 0.5f + new Vector3(0.5f))) * 20.0f; //yay random atmosphere colourz
            d.AtmosphereColour = new ColourF(ac.X, ac.Y, ac.Z, 1.0f); //primary scattering colour
            //d.AtmosphereColour = rnd.NextColor4(new Color4(5.0f, 9.0f, 19.0f, 1.0f), new Color4(6.0f, 10.0f, 19.646f, 1.0f));
            //d.AtmosphereColour = new Color4(5.602f, 9.478f, 19.646f, 1.0f); //Earth atmosphere
            d.AtmosphereK.X = rnd.NextFloat(3.0f, 5.0f); //inverse rayleigh scattering depth constant
            d.AtmosphereK.Y = rnd.NextFloat(d.AtmosphereK.X, 15.0f);// (4.0f, 10.0f, 0.0f, 0.0f); //inverse mie scattering depth constant
            d.AtmosphereK.Z = rnd.NextFloat(3.0f, 5.0f); //scattering depth constants for futher atmosphere layers
            d.AtmosphereK.W = rnd.NextFloat(d.AtmosphereK.Z, 15.0f);
            d.AtmosphereG = new Vector4(rnd.NextFloat(-0.97f, -0.93f));// (0.0f, -0.95f, 0.0f, 0.0f); //mie scattering G value(s)
            d.AtmosphereKEStar = new Vector4(2.0f / d.AtmosphereK.X, 2.0f / d.AtmosphereK.Y, 0.0f, 0.0f); // star radius scattering amount
            //d.AtmosphereKEStar = new Vector4(0.375f, 0.225f, 0.0f, 0.0f); //Earth sun "radius" scattering amount - TODO: calc real value
            //d.AtmosphereKEStar = new Vector4(0.975f, 0.925f, 0.0f, 0.0f);

            var teratmoMin = d.AtmosphereInnerRad * 0.995f;
            var teratmoRng = (d.AtmosphereOuterRad - d.AtmosphereInnerRad);
            var terrMin = teratmoMin + teratmoRng * 0.1f;
            var terrMax = teratmoMin + teratmoRng * 0.2f;
            d.TerrainInnerRad = teratmoMin;
            d.TerrainOuterRad = rnd.NextFloat(terrMin, terrMax);
            var terrr = d.TerrainOuterRad - d.TerrainInnerRad;
            d.TerrainSeaLevel = rnd.NextFloat(0.0f, 1.0f);//d.TerrainInnerRad + rnd.NextFloat(0.0f, 0.6f)*terrr;
            d.TerrainVariation = rnd.NextSignedUnitFloat();

            d.TerrainTectonics1.X = rnd.NextFloat(3.0f, 30.0f); //tectonic plate count
            d.TerrainTectonics1.Y = rnd.NextFloat(0.15f, 0.4f);  //tectonics variation amount
            d.TerrainTectonics1.Z = rnd.NextFloat(0.0f, 65500.0f); //tectonic plate random position seed offset
            d.TerrainTectonics1.W = rnd.NextFloat(0.0f, 65500.0f); //tectonic plate random direction seed offset
            d.TerrainTectonics2.X = hasTectonics ? rnd.NextFloat(0.2f, 1.0f) : 0.0f; //tectonics amount
            d.TerrainTectonics2.Z = hasVolcanoes ? hasCraters ? rnd.NextFloat(1.0f, 9.0f) : 10.0f : 0.0f; //volcanoes amount
            d.TerrainTectonics2.W = 0.0f;

            var craters1amount = rnd.NextFloat(0.5f, 0.9f);// 0.8; //amount to scale first layer of craters
            var craters1noisescale = rnd.NextFloat(0.4f, 0.6f);// 0.5; //amount to scale noise in first layer of craters
            var craters1cells = (((int)rnd.NextFloat(1.5f, 4.5f))) * 2.0f;// 6; //number of cells for first layer of craters, must be multiple of 2
            var craters1mult = (((int)rnd.NextFloat(2.0f, 6.7f)));// 5; //number of craters per cell for first layer
            var craters2amount = Math.Min(rnd.NextFloat(0.05f, 0.3f), (1.0f - craters1amount));// 0.2; //amount to scale second layer of craters
            var craters2noisescale = rnd.NextFloat(0.15f, 0.25f);// 0.2; //amount to scale noise in second layer of craters
            var craters2cells = (((int)rnd.NextFloat(7.0f, 13.5f))) * 2.0f; //20; //number of cells for second layer of craters, must be multiple of 2
            var craters2mult = ((float)((int)rnd.NextFloat(4.0f, 12.0f))); //10; //number of craters per cell for second layer
            d.TerrainCratersSeed = rnd.NextVector4(new Vector4(0.0f), new Vector4(1000.0f)); //main seed for craters functions
            d.TerrainCraters1 = new Vector4(craters1amount, craters1noisescale, craters1cells, craters1mult);
            d.TerrainCraters2 = new Vector4(craters2amount, craters2noisescale, craters2cells, craters2mult);


            if (hasOcean == false) //no liquid surface
            {
                d.TerrainSeaLevel = 0.0f;
            }
            //d.AtmosphereInnerRad = d.TerrainInnerRad + terrr * d.TerrainSeaLevel; //force thickest atmosphere at sea level..
            //d.AtmosphereOuterRad += terrr * d.TerrainSeaLevel;
            d.TerrainTectonics2.Y = d.TerrainSeaLevel;




            var surfaceType = (int)rnd.NextFloat(0.0f, 2.999f);//TODO!!
            var terrainMinColour = new ColourF(0.2f, 0.2f, 0.2f, 1.0f);
            var terrainMaxColour = new ColourF(0.9f, 0.9f, 0.9f, 1.0f);

            d.TerrainPaletteTectonics = surfaceType;//virtual palette - index into array of brush indices
            d.TerrainPaletteFlats = surfaceType;
            d.TerrainPaletteCliffs = surfaceType;
            d.TerrainPaletteExtra = 0;//unused atm
            d.TerrainFlatsAmount = rnd.NextFloat(0.8f, 1.0f);
            d.TerrainCliffsAmount = rnd.NextFloat(0.8f, 1.0f);
            d.TerrainFlatsTiling = rnd.NextFloat(50.0f, 100.0f);
            d.TerrainCliffsTiling = rnd.NextFloat(100.0f, 150.0f);
            d.TerrainSnowBaseHeight = rnd.NextFloat(0.5f, 1.0f);
            d.TerrainSnowFadeScale = rnd.NextFloat(50.0f, 150.0f);
            d.TerrainLavaBaseHeight = -1.0f;
            d.TerrainLavaFadeScale = 100.0f;
            d.TerrainSnowColour1 = new ColourF(1.0f, 1.0f, 1.0f, 1.0f);
            d.TerrainSnowColour2 = rnd.NextColourF(new ColourF(0.9f), new ColourF(1.0f));
            d.TerrainFlatsColour1 = rnd.NextColourF(terrainMinColour, terrainMaxColour);
            d.TerrainFlatsColour2 = rnd.NextColourF(terrainMinColour, terrainMaxColour);
            d.TerrainCliffsColour1 = rnd.NextColourF(terrainMinColour, terrainMaxColour);
            d.TerrainCliffsColour2 = rnd.NextColourF(terrainMinColour, terrainMaxColour);
            d.OceanColour1 = rnd.NextColourF(terrainMinColour, terrainMaxColour);
            d.OceanColour2 = rnd.NextColourF(terrainMinColour, terrainMaxColour);

            if (surfaceType == 0)//rocky
            {
            }
            if (surfaceType == 1)//icy
            {
                d.TerrainFlatsAmount *= 0.15f;
                d.TerrainSnowBaseHeight -= 0.4f;
            }
            if (surfaceType == 2)//eroded
            {
                d.TerrainFlatsTiling *= 0.75f;
                d.TerrainCliffsTiling *= 0.75f;
            }
            if (isProto || isEmissive)
            {
                d.TerrainLavaBaseHeight = rnd.NextFloat(0.2f, 0.8f);
                d.TerrainLavaFadeScale = rnd.NextFloat(50.0f, 150.0f);
                d.TerrainSnowBaseHeight += d.TerrainLavaBaseHeight;
                d.TerrainSnowColour1 = rnd.NextColourF(new ColourF(0.1f), new ColourF(1.0f));
                d.TerrainSnowColour2 = rnd.NextColourF(new ColourF(0.1f), new ColourF(1.0f));
            }
            else if (hasVolcanoes)
            {
                d.TerrainLavaBaseHeight = rnd.NextFloat(0.0f, 0.1f);
                d.TerrainLavaFadeScale = rnd.NextFloat(50.0f, 150.0f);
                d.TerrainSnowBaseHeight += d.TerrainLavaBaseHeight;
                d.TerrainSnowColour1 = rnd.NextColourF(new ColourF(0.3f), new ColourF(1.0f));
                d.TerrainSnowColour2 = rnd.NextColourF(new ColourF(0.3f), new ColourF(1.0f));
            }






            var cloudMin = d.AtmosphereInnerRad;
            var cloudMax = d.AtmosphereInnerRad + teratmoRng * 0.15f;
            var cloudOff = teratmoRng * rnd.NextFloat(-0.03f, 0.35f);
            var c1 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c2 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(1.0f, 1.0f));
            var c3 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(4.0f, 4.0f));
            var c5 = rnd.NextVector2(new Vector2(0.0f, 0.0f), new Vector2(2.0f, 2.0f));
            d.CloudBaseInnerRad = cloudMin + cloudOff;
            d.CloudBaseOuterRad = rnd.NextFloat(cloudMin, cloudMax) + cloudOff;
            var cloudLayMin = Math.Max(d.TerrainOuterRad, d.CloudBaseOuterRad);// cloudMin;// d.AtmosphereInnerRad + atmoRng * 0.9f;
            var cloudLayMax = (cloudLayMin + (d.AtmosphereInnerRad + teratmoRng * 0.5f)) * 0.5f;
            d.CloudLayer1Rad = rnd.NextFloat(cloudLayMin, cloudLayMax);
            d.CloudLayer2Rad = rnd.NextFloat(cloudLayMin, cloudLayMax);
            d.CloudCoords1 = new Vector4(c1.X, c1.Y, c5.X, c5.Y);//primary density
            d.CloudCoords2 = new Vector4(c2.X, c2.Y, c3.X, c3.Y);//primary colour lookup

            var cloudMinColour = new ColourF(0.1f, 0.1f, 0.1f, 1.0f);
            var cloudMaxColour = new ColourF(0.8f, 0.8f, 0.8f, 1.0f);
            d.CloudColour1 = rnd.NextColourF(cloudMinColour, cloudMaxColour);
            d.CloudColour2 = rnd.NextColourF(cloudMinColour, cloudMaxColour);

            var cloudnoisescale = rnd.NextFloat(10.0f, 25.0f); //22.23;
            var cloudnoiseoffset = rnd.NextFloat(0.0f, 50.0f); //1.9;
            var cloudnoiselacun = rnd.NextFloat(2.0f, 3.0f); //2.88;
            var cloudnoisegain = rnd.NextFloat(0.4f, 0.5f); //0.43;
            var planetstorms = rnd.NextFloat(0.05f, 0.17f); //0.1;*0.0f
            d.CloudNoise = new Vector4(cloudnoisescale, cloudnoiseoffset, cloudnoiselacun, cloudnoisegain);
            d.CloudStorms = new Vector4(planetstorms, 0, 0, 0);

            var cloudglowintens = rnd.NextFloat(2.5f, 3.5f);// 3; //range 2-4+?
            var cloudglowmaxval = isEmissive ? rnd.NextFloat(0.3f, 1.0f) : 0.0f;// 1; //range 0-1+
            var cloudglowhrnginv = 1.0f / rnd.NextFloat(1.0f, 3.0f); // 1/0.5 -> range 1-1/3
            var cloudglowtemprng = rnd.NextFloat(1500.0f, 2000.0f);//1800;//(glowmaxtemp-glowmintemp); range 1500-2000+
            d.CloudGlow = new Vector4(cloudglowintens, cloudglowmaxval, cloudglowhrnginv, cloudglowtemprng);


            var volume = FloatUtil.FourThirdsPi * innerrad * innerrad * innerrad;
            d.Density = planetSeed.Mass / volume;
            d.Mass = planetSeed.Mass;


            d.RotationPeriod = rnd.NextFloatPow(4.0f, 6.0f);
            d.RotationPrecessionAngle = rnd.NextFloat(0.0f, 0.2f); //simulated precession axis (radians from primary axis)
            d.RotationPrecessionPeriod = rnd.NextFloat(10.0f, 1000000.0f) * d.RotationPeriod; //simulated precession period (seconds for one precession)
            d.RotationPrecessionOffset = rnd.NextFloat() * FloatUtil.TwoPi; //simulated precession offset at t=0, in radians
            d.RotationAxis = Vector3.Normalize(rnd.NextVector3());

            d.AverageTemperature = rnd.NextFloat(0.0f, 1.0f);// (parentMass / semiMajor) * 1e-20f * rnd.NextFloat(0.9f, 1.1f); //deg C
            d.MoistureAmount = rnd.NextFloat(0.0f, 1.0f); //0-1 range - atmosphere humidity level
            d.HadleyCellSize = rnd.NextFloat(0.1f, 1.0f); //0-1 range - equator to pole


            //d.RingsMin = rnd.NextFloat(d.AtmosphereOuterRad * 1.1f, d.AtmosphereOuterRad * 1.7f);
            //d.RingsMax = rnd.NextFloat(d.RingsMin, d.AtmosphereOuterRad * 10.0f);
            //d.RingsAmount = rnd.NextFloat(0.1f, 1.0f);
            //d.RingsVariation = rnd.NextFloat(0.2f, 2.0f);

            d.CloudLayer1Density = rnd.NextFloat(0.3f, 3.0f);
            d.CloudLayer2Density = rnd.NextFloat(0.3f, 3.0f);
            d.CloudLayer1Sparsity = rnd.NextFloat(0.0f, 0.8f);
            d.CloudLayer2Sparsity = rnd.NextFloat(0.0f, 0.8f);
            d.CloudLayer1UV0 = rnd.NextVector4(new Vector4(1.0f, 0.7f, 2000.0f, 5000.0f), new Vector4(1.0f, 1.7f, 100000.0f, 100000.0f));
            d.CloudLayer1UV1 = rnd.NextVector4(new Vector4(2.0f, 2.0f, 2000.0f, 5000.0f), new Vector4(5.0f, 5.0f, 100000.0f, 100000.0f));
            d.CloudLayer1UV2 = rnd.NextVector4(new Vector4(10.0f, 10.0f, 2000.0f, 5000.0f), new Vector4(20.0f, 20.0f, 100000.0f, 100000.0f));
            d.CloudLayer1UV1.X = MathF.Floor(d.CloudLayer1UV1.X);
            d.CloudLayer1UV2.X = MathF.Floor(d.CloudLayer1UV2.X);

            var width = d.AtmosphereOuterRad * 1.5f; //TODO: what size range does a planet space have?
            var height = width;
            d.Size = new Vector2(width, height);


            d.Base.PointColour = d.AtmosphereColour;
            d.Base.PointShine = 0.03f;
            d.Base.PointSize = d.Size.X * 2.0f;// 10.0f;
            d.Base.Radius = d.Size.X;
            d.Base.SpaceSize = d.AtmosphereOuterRad * 1.01f;
            d.Base.Orientation = d.Orientation;
            d.Base.Seed = seed;
        }
        public static void Generate(in Seed seed, byte[] data, int offset)
        {
            var d = new PlanetData();
            Generate(seed, ref d);
            BufferUtil.WriteStruct(data, offset, ref d);
        }


        public void AddMoon(Planet moon)
        {
            if (Moons == null) Moons = new();
            Moons.Add(moon);
        }
        public void AddRing(PlanetRing ring)
        {
            if (Rings == null) Rings = new();
            Rings.Add(ring);
        }


        public void UpdateOrientation(double currentT)
        {
            //spin the planet on its axis.
            //TODO: use precession vars!
            var speed = 1.0;//10000.0
            var p = (double)Data.RotationPeriod;
            var m = (speed * currentT / p);
            m -= Math.Floor(m); //wrap 0<m<1
            m *= Math.Tau;    //wrap 0<m<twopi
            var r = Quaternion.CreateFromAxisAngle(-Vector3.UnitY, (float)m);
            var o = Data.Orientation;
            var c = Quaternion.Normalize(o * r);
            SetOrientation(c);
        }


        public override void EnsurePiece()
        {
            if (Piece != null) return;

            var a = new Atmosphere();
            a.Params.AtmosphereInnerRad = Data.AtmosphereInnerRad;
            a.Params.AtmosphereOuterRad = Data.AtmosphereOuterRad;
            a.Params.AtmosphereBrightness = Data.AtmosphereBrightness;
            a.Params.AtmosphereOpacity = Data.AtmosphereOpacity;
            a.Params.AtmosphereColour = Data.AtmosphereColour;
            a.Params.AtmosphereK = Data.AtmosphereK;
            a.Params.AtmosphereG = Data.AtmosphereG;
            a.Params.AtmosphereKEStar = Data.AtmosphereKEStar;
            Atmosphere = a;

            var rad = Data.AtmosphereOuterRad;
            var box = new BoundingBox(new Vector3(-rad), new Vector3(rad));
            var sph = new BoundingSphere(Vector3.Zero, rad);
            var ld = rad * 1000.0f;
            var p = new Piece()
            {
                Lods = new[] { new PieceLod() { Models = new[] { a }, LodDist = ld } },
                Name = "Planet",
                BoundingBox = box,
                BoundingSphere = sph,
            };
            Piece = p;

            UpdateLightSources();

        }


        public override void UpdateLightSources()
        {
            //update light sources for the atmosphere based on the current star system configuration
            //(called from StarSystem.Update on main thread and EnsurePiece on streaming thread)
            if (System == null) return;

            var a = Atmosphere;
            if (LightSources == null)
            {
                //first pass, find potential light sources
                var list = new List<PlanetLightSource>();
                if (System.StarObject != null) list.Add(new PlanetLightSource(System.StarObject, list.Count));
                if (System.BinaryObject != null) list.Add(new PlanetLightSource(System.BinaryObject, list.Count));
                if (ParentPlanet != null)
                {
                    var prad = ParentPlanet.Data.AtmosphereOuterRad;
                    var dist = Orbit.Data.SemiMajor;
                    var arad = prad / Math.Max(dist, prad);
                    if (arad > 0.01f)
                    {
                        list.Add(new PlanetLightSource(ParentPlanet, list.Count));
                    }
                }
                if (Moons != null)
                {
                    foreach (var moon in Moons)
                    {
                        if (moon == null) continue;
                        if (moon.Orbit == null) continue;
                        var moonrad = moon.Data.AtmosphereOuterRad;
                        var moondist = moon.Orbit.Data.SemiMajor;
                        var arad = moonrad / Math.Max(moondist, moonrad);
                        if (arad > 0.01f)
                        {
                            list.Add(new PlanetLightSource(moon, list.Count));
                            if (list.Count >= 4) break;
                        }
                    }
                }
                LightSources = list;
                a.LightSources = new AtmosphereLightSource[list.Count];
                var rings = Rings ?? ParentPlanet?.Rings;
                if (rings != null)
                {
                    var pps = new AtmospherePostPass[rings.Count];
                    for (int i = 0; i < rings.Count; i++)
                    {
                        pps[i] = new RingAtmospherePostPass(rings[i]);
                    }
                    a.PostPasses = pps;
                }
            }
            foreach (var ls in LightSources)
            {
                if (ls.Star != null)
                {
                    var sls = System.GetLightSource(ls.Star, Position64, false);
                    ls.Colour = sls.Colour;
                    ls.DirectionSS = -sls.Direction;
                    ls.DirectionPS = OrientationInv.Multiply(ls.DirectionSS);
                }
                if (ls.Planet != null)
                {
                    //calculate phase and direction for parent planet or moon
                    var relpos = (ls.Planet.Position64 - Position64).ToVector3D();
                    var distsq = relpos.LengthSq();
                    var parad = ls.Planet.Data.AtmosphereOuterRad;
                    var pacol = ls.Planet.Data.AtmosphereColour;
                    var bright = (float)Math.Max(parad / Math.Max(distsq, 1), 0.0001);
                    ls.DirectionSS = relpos.ToVector3().GetSafeNormal();
                    ls.DirectionPS = OrientationInv.Multiply(ls.DirectionSS);
                    var sls1 = System.GetLightSource(0, ls.Planet.Position64, false);
                    var sls2 = System.GetLightSource(1, ls.Planet.Position64, false);//(for potential binaries)
                    var phase1 = FloatUtil.Saturate(Vector3.Dot(sls1.Direction, ls.DirectionSS));
                    var phase2 = FloatUtil.Saturate(Vector3.Dot(sls2.Direction, ls.DirectionSS));
                    var lit1 = phase1 * bright * 0.5f;
                    var lit2 = phase2 * bright * 0.5f;
                    var col1 = sls1.Colour * pacol * (lit1 * 0.05f);//(since atmo colour is in range 0-20)
                    var col2 = sls2.Colour * pacol * (lit2 * 0.05f);
                    ls.Colour = col1 + col2;
                }
                a.LightSources[ls.Index] = ls.GetAtmosphereLightSource();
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


        public ColourF GetAttenuatedLight(in ColourF c, in Vector3 ld, in Vector3L pos)
        {
            //attenuate a single light source by this planet's atmosphere
            if (Atmosphere == null) return c;
            var prel = pos.ToVector3() * MetersPerUnit;
            var pld = OrientationInv.Multiply(-ld);
            var att = Atmosphere.GetAttenuatedLight(prel, c.ToVector3(), pld);
            return new ColourF(att, c.Alpha);
        }



        protected override bool StreamingUpdate()
        {
            Terrain?.BeginFrame();
            return base.StreamingUpdate();
        }

        public override void InitNode(SpaceNode node)
        {
            //base.InitNode(node, parentNode);//does nothing anyway
            //NOTE: could be called from parent's stream update for LOD nodes
            if (PlanetSeed.HasTerrain())
            {
                if (Terrain == null)
                {
                    Terrain = new PlanetTerrain(this);
                }

                var pnode = Terrain.GetNode(node.Seed);

                node.Piece = pnode;
            }

        }



        public double GetTerrainHeight(in Vector3D pos)
        {
            //pos is in planet space units, result is in meters (as distance from the planet center)
            if (Terrain == null) return 0;
            if (pos == Vector3D.Zero) return 0;
            return Terrain.Eval(Vector3D.Normalize(pos));
        }

        public void ResolveCollisions(ref Vector3L pos, ref Vector3 vel, float rad)
        {
            if (Terrain == null) return;

            var posd = pos.ToVector3D();
            var posh = posd.Length() * MetersPerUnit;
            var terh = GetTerrainHeight(posd);
            var alt = posh - terh - rad;
            if (alt > 0) return;//no collision

            var scoord = (terh == 0) ? Vector3D.Zero : Vector3D.Normalize(posd);
            var newpos = scoord * (terh + rad);
            var newvel = scoord.ToVector3() * Math.Min(vel.Length() * 0.1f, 1000000.0f);

            if (Vector3.Dot(vel.GetSafeNormal(), scoord.ToVector3()) > 0)
            {
                newvel = vel;//original velocity was fine to move away with
            }

            pos = new Vector3L(newpos * UnitsPerMeter);
            vel = newvel;
        }
        public override void ResolveCollisions(Ship ship, in Vector3 disp, float elapsed)
        {
            if (Terrain == null) return;

            var spos = ship.Position64;
            var svel = ship.Velocity;
            var srad = ship.CollisionRadius;

            ResolveCollisions(ref spos, ref svel, srad);

            ship.Position64 = spos;
            ship.Velocity = svel;

        }


        public override Zone CreateZone(in Vector3L pos)
        {
            var gridsize = 10000000L;//1km zones grid
            var pgrid = (pos / gridsize) * gridsize;
            return new PlanetZone(this, pgrid);
        }

    }

    public class PlanetZone : Zone
    {
        public Planet Planet;
        public SpaceStreamingCache PlanetCache;
        public List<SpaceNode> StreamNodes = new();

        public PlanetZone(Planet planet, in Vector3L pos) : base(planet, pos)
        {
            Planet = planet;

            var dpos = pos.ToVector3D() * 0.0001;
            var g = 6.6743e-11;
            var m = Planet.PlanetSeed.Mass;
            var r = dpos.Length();
            var f = g * m / (r * r);
            var gravdir = (dpos == Vector3D.Zero) ? Vector3D.Zero : Vector3D.Normalize(dpos);
            var gravvec = new Vector3(0, 0, -(float)f);

            PhysicsSim.GravityVec = gravvec;

            if (gravdir != Vector3D.Zero)
            {
                var gravup = -gravdir.ToVector3();
                var gravxy = Vector3.Normalize(gravup.GetPerpVec());
                var gravori = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, gravup, gravxy));
                SetOrientation(gravori, false);
            }
        }

        protected override bool StreamingInit()
        {
            PlanetCache = new SpaceStreamingCache(Planet);
            return base.StreamingInit();
        }

        protected override bool StreamingUpdate()
        {
            PlanetCache.BeginFrame();

            var nodes = StreamNodes;
            var boxpos = TransformToParent(StreamPosition);
            var boxsize = 2000000L;//size of collisions box, planet units
            var boxmin = boxpos - boxsize;
            var boxmax = boxpos + boxsize;

            nodes.Clear();

            Planet.GetHDNodes(boxmin, boxmax, nodes, PlanetCache);

            foreach (var node in nodes)
            {
                if (node.Piece == null) continue;
                if (node.Piece.Collider == null) continue;
                var p = TransformFromParent(node.Position64);
                if (node.Position != p)
                {
                    var o = OrientationInv;
                    var s = new Vector3(node.Size * Planet.MetersPerUnit);
                    node.SetTransform(p, o, false);
                    node.UpdateWorldTransform();
                    node.BoundingBox = new BoundingBox(-s, s).Transform(p, o, Vector3.One);
                    node.BoundingSphere = new BoundingSphere(p, s.Length());
                }
                StreamCollisions.Add(node);
            }

            return base.StreamingUpdate();
        }

        public override void Update(float elapsed)
        {
            base.Update(elapsed);


            //update streaming position for collisions etc based on player position
            //TODO: handle multiple player/ship/entity locations
            var character = (Entity)null;
            var ship = (Entity)null;
            var temps = TempEntities;
            if (temps != null)
            {
                foreach (var ent in temps)
                {
                    if (ent is CodeX.Core.Physics.Characters.Character c)
                    {
                        character = c;
                        break;
                    }
                    else if (ent is Ship s)
                    {
                        ship = s;
                    }
                }
            }
            if (character != null)
            {
                UpdateStreamingPosition(character.Position);
            }
            else if (ship != null)
            {
                UpdateStreamingPosition(ship.Position);
            }

        }

        public override void ResolveCollisions(Ship ship, in Vector3 disp, float elapsed)
        {
            if (Planet?.Terrain == null) return;

            var spos = TransformToParent(ship.Position);
            var svel = ship.Velocity * Planet.UnitsPerMeter;
            var srad = ship.CollisionRadius;

            Planet.ResolveCollisions(ref spos, ref svel, srad);

            var pos = TransformFromParent(spos);
            var vel = svel * Planet.MetersPerUnit;

            ship.SetPosition(pos);
            ship.Velocity = vel;
        }

    }


    [Flags]
    public enum PlanetSeedFlags : uint
    {
        None = 0,

        // main rendering layers
        Atmosphere = 1,   //render atmosphere
        Terrain = 2,      //render terrain
        Ocean = 4,        //render ocean
        Cloud = 8,        //render clouds

        // terrain properties
        Mared = 16,       //ancient solidified molten areas
        Cratered = 32,    //overall cratering - old surface
        Volcanic = 64,    //overall volcanoes, calderas (depending on frozen) 
        Tectonic = 128,   //tectonics
        Cracked = 256,    //cracks/valleys (result depending on frozen)
        Molten = 512,     //glowing molten areas
        Frozen = 1024,    //ice effects (can freeze ocean)
        Rivers = 2048,    //river weathering effects
        Alive = 4096,     //has life forms
        Cities = 8192,    //has cities visible from orbit

        // orbital/general properties
        IsSatellite = 1048576,//it's a moon
        InRing = 2097152,     //in ring or asteroid belt (or adjacent)
        //HasRings = 4194304,	//planet has a ring system
        TidallyLocked = 8388608,  //always facing toward the parent..
        TidallyStressed = 16777216, //causing inner warming, and equatorial cracks/stripes
        Magnetic = 33554432,  //magnetic field + atmosphere could cause aurorae
        Emissive = 67108864,  //emissive base, eg brown dwarf
        Protoplanet = 134217728, //still forming...
        Irregular = 268435456, //not spherical..
    }
    public struct PlanetSeed
    {
        public Seed Seed;

        public float Mass               //(Scale.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Scale & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float Radius             //(Scale.1 x32)
        {
            get => BufferUtil.GetUintFloat((uint)((Seed.Scale >> 32) & 0xFFFFFFFF));
            set => Seed.Scale = (long)(((ulong)Seed.Scale & 0x00000000FFFFFFFF) + ((ulong)BufferUtil.GetFloatUint(value) << 32));
        }
        public float SemiMajor          //(Position.X.0 x32)
        {
            get => BufferUtil.GetUintFloat((uint)(Seed.Position.X & 0xFFFFFFFF));
            set => Seed.Position.X = (long)(((ulong)Seed.Position.X & 0xFFFFFFFF00000000) + BufferUtil.GetFloatUint(value));
        }
        public float StarDistance       //(Position.X.1 x32)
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
        public PlanetSeedFlags Flags    //(Position.Y.2 x32)
        {
            get => (PlanetSeedFlags)((Seed.Position.Y >> 32) & 0xFFFFFFFF);
            set => Seed.Position.Y = (long)(((ulong)Seed.Position.Y & 0x00000000FFFFFFFF) + ((ulong)value << 32));
        }
        public ulong CompositionData    //(Position.Z x64)    //bit flags
        {
            get => (ulong)Seed.Position.Z;
            set => Seed.Position.Z = (long)value;
        }

        public PlanetSeed(in Seed seed)
        {
            Seed = seed;
        }
        public bool Flag(PlanetSeedFlags f) { return (Flags & f) > 0; }
        public bool HasAtmosphere() { return Flag(PlanetSeedFlags.Atmosphere); }
        public bool HasTerrain() { return Flag(PlanetSeedFlags.Terrain); }
        public bool HasOcean() { return Flag(PlanetSeedFlags.Ocean); }
        public bool HasCloud() { return Flag(PlanetSeedFlags.Cloud); }
        public bool IsMared() { return Flag(PlanetSeedFlags.Mared); }
        public bool IsCratered() { return Flag(PlanetSeedFlags.Cratered); }
        public bool IsVolcanic() { return Flag(PlanetSeedFlags.Volcanic); }
        public bool IsTectonic() { return Flag(PlanetSeedFlags.Tectonic); }
        public bool IsCracked() { return Flag(PlanetSeedFlags.Cracked); }
        public bool IsMolten() { return Flag(PlanetSeedFlags.Molten); }
        public bool IsFrozen() { return Flag(PlanetSeedFlags.Frozen); }
        public bool IsRivers() { return Flag(PlanetSeedFlags.Rivers); }
        public bool IsAlive() { return Flag(PlanetSeedFlags.Alive); }
        public bool IsCities() { return Flag(PlanetSeedFlags.Cities); }
        public bool IsSatellite() { return Flag(PlanetSeedFlags.IsSatellite); }
        public bool IsInRing() { return Flag(PlanetSeedFlags.InRing); }
        public bool IsTidallyLocked() { return Flag(PlanetSeedFlags.TidallyLocked); }
        public bool IsTidallyStressed() { return Flag(PlanetSeedFlags.TidallyStressed); }
        public bool IsMagnetic() { return Flag(PlanetSeedFlags.Magnetic); }
        public bool IsEmissive() { return Flag(PlanetSeedFlags.Emissive); }
        public bool IsProtoplanet() { return Flag(PlanetSeedFlags.Protoplanet); }
        public bool IsIrregular() { return Flag(PlanetSeedFlags.Irregular); }
        public string GetPlanetTypeName()
        {
            var hasTerrain = HasTerrain();
            var hasOcean = HasOcean();
            var isMoon = IsSatellite();
            var isIrregular = IsIrregular();
            var isCratered = IsCratered();
            var isVolcanic = IsVolcanic();
            var isTectonic = IsTectonic();
            var isProto = IsProtoplanet();
            var tstr = isMoon ? "Moon" : "Planet";
            if (isProto)
            {
                tstr = isMoon ? "Protomoon" : "Protoplanet";
            }
            if (hasTerrain == false)
            {
                return "Gas Giant " + tstr;
            }
            if (hasOcean)
            {
                tstr = "Ocean " + tstr;
            }
            if (isTectonic)
            {
                tstr = "Tectonic " + tstr;
            }
            if (isVolcanic)
            {
                tstr = "Volcanic " + tstr;
            }
            if (isCratered)
            {
                tstr = "Cratered " + tstr;
            }
            if (isIrregular)
            {
                tstr = "Irregular " + tstr;
            }
            return tstr;
        }

    }

    public struct PlanetData
    {
        public SpaceItemBase Base;
        public Quaternion Orientation; //Orientation of rotational momentum axis
        public Quaternion OrientationInv; //Inverse of rotational momentum axis
        public Vector2 Size; //x: major radius
        public Vector2 Class; //TODO
        public float Mass; //in kg
        public float Density; //in kg/m^3
        public float RotationPeriod; //day length, in seconds
        public float RotationPrecessionAngle; //simulated precession axis (radians from primary axis) [NOT USED]
        public float RotationPrecessionPeriod; //simulated precession period (seconds for one precession) [NOT USED]
        public float RotationPrecessionOffset; //simulated precession offset at t=0, in radians [NOT USED]
        public float AverageTemperature; //
        public float MoistureAmount; //0-1 range - atmosphere humidity level
        public float HadleyCellSize; //0-1 range - equator to pole
        public Vector3 RotationAxis; //current value?
        public float AtmosphereOuterRad; //in meters
        public float AtmosphereInnerRad; //in meters
        public float AtmosphereBrightness; //atmosphere multiplier
        public float AtmosphereOpacity; //atmosphere blending
        public ColourF AtmosphereColour; //base scattering colour
        public Vector4 AtmosphereK;
        public Vector4 AtmosphereG;
        public Vector4 AtmosphereKEStar;
        public float TerrainInnerRad; //in meters
        public float TerrainOuterRad; //in meters
        public float TerrainSeaLevel; //in 0-1 range
        public float TerrainVariation;
        public Vector4 TerrainTectonics1; //x:point count, y:edge variation amount, z:pos seed offset, w:dir seed offset
        public Vector4 TerrainTectonics2; //x:tectonics amount, y:sea level, z:volcanoes amount
        public Vector4 TerrainCratersSeed;//offset seeds for craters noises
        public Vector4 TerrainCraters1;//x: amount, y: noisescale, z: cellcount, w: cellmult
        public Vector4 TerrainCraters2;//x: amount, y: noisescale, z: cellcount, w: cellmult
        public int TerrainPaletteTectonics;//virtual palette - index into array of brush indices
        public int TerrainPaletteFlats;
        public int TerrainPaletteCliffs;
        public int TerrainPaletteExtra;//unused atm
        public float TerrainFlatsAmount;
        public float TerrainCliffsAmount;
        public float TerrainFlatsTiling;
        public float TerrainCliffsTiling;
        public float TerrainSnowBaseHeight;
        public float TerrainSnowFadeScale;
        public float TerrainLavaBaseHeight;
        public float TerrainLavaFadeScale;
        public ColourF TerrainSnowColour1;
        public ColourF TerrainSnowColour2;
        public ColourF TerrainFlatsColour1;
        public ColourF TerrainFlatsColour2;
        public ColourF TerrainCliffsColour1;
        public ColourF TerrainCliffsColour2;
        public ColourF OceanColour1;
        public ColourF OceanColour2;
        public float CloudBaseInnerRad; //in meters
        public float CloudBaseOuterRad; //in meters
        public float CloudLayer1Rad; //in meters
        public float CloudLayer2Rad; //in meters
        public float CloudLayer1Density;
        public float CloudLayer2Density;
        public float CloudLayer1Sparsity;
        public float CloudLayer2Sparsity;
        public Vector4 CloudCoords1; //UVs for cloud base - XY north, ZW south
        public Vector4 CloudCoords2; //UVs for cloud base colour - XY north, ZW south
        public Vector4 CloudColour1; //colour 1 for base cloud layer
        public Vector4 CloudColour2; //colour 2 for base cloud layer
        public Vector4 CloudNoise; //noise params for base clouds - x scale, y offset, z lacunarity, w gain
        public Vector4 CloudStorms; //params for storms - x velocity
        public Vector4 CloudGlow; //params for hot interior - x intens, y maxval, z hrnginv, w temprng
        public Vector4 CloudLayer1UV0; //uv params: xy: uv mult, zw: anim uv period
        public Vector4 CloudLayer1UV1; //uv params: xy: uv mult, zw: anim uv period
        public Vector4 CloudLayer1UV2; //uv params: xy: uv mult, zw: anim uv period
    }


    public class PlanetLightSource
    {
        public Star Star;
        public Planet Planet;
        public int Index;
        public ColourF Colour;//current value (not filtered by other planets or rings!)
        public Vector3 DirectionSS;//current value, in star space
        public Vector3 DirectionPS;//current value, in planet space

        public PlanetLightSource(Star star, int index)
        {
            Star = star;
            Index = index;
        }
        public PlanetLightSource(Planet planet, int index)
        {
            Planet = planet;
            Index = index;
        }

        public AtmosphereLightSource GetAtmosphereLightSource()
        {
            return new AtmosphereLightSource()
            {
                Colour = Colour,
                Direction = new Vector4(DirectionPS, 0)
            };
        }

    }



    public class PlanetTerrain
    {
        public Planet Planet;
        public SimpleCache<Vector3L, PlanetTerrainNode> NodeCache = new();


        public const uint L1Border = 1;
        public const uint L1QuadStride = 1024;
        public const double L1QuadStrideInv = 1.0 / L1QuadStride;
        public const double L1QuadStrideInv2 = 2.0 * L1QuadStrideInv;
        public const uint L1PointStride = L1QuadStride + 1 + (L1Border * 2); //1027
        public const uint L1PointSlice = L1PointStride * L1PointStride; //1027*1027
        public const uint L1PointCount = L1PointSlice * 6; //6x1027x1027
        public const int L1PointStridei = (int)L1PointStride;
        public const int L1PointSlicei = (int)L1PointSlice;
        public const int L1QuadMax = (int)L1QuadStride - 1;
        public float[] L1Heights = new float[L1PointCount]; //6x1027x1027 (~24MB) cached L1 data
        public float[] L1Variant = new float[L1PointCount];
        public PlanetTerrainBrushConfig[] L1Brushes = new PlanetTerrainBrushConfig[4];
        public PlanetTerrainBrushConfig[] L2Brushes = new PlanetTerrainBrushConfig[4];
        public static Vector3D[] FaceXAxes = { Vector3D.UnitY, Vector3D.UnitY, -Vector3D.UnitZ, -Vector3D.UnitZ, Vector3D.UnitX, Vector3D.UnitX };
        public static Vector3D[] FaceYAxes = { Vector3D.UnitZ, -Vector3D.UnitZ, -Vector3D.UnitX, Vector3D.UnitX, Vector3D.UnitY, -Vector3D.UnitY };
        public static Vector3D[] FaceZAxes = { Vector3D.UnitX, -Vector3D.UnitX, Vector3D.UnitY, -Vector3D.UnitY, Vector3D.UnitZ, -Vector3D.UnitZ };
        public static Vector3D[] NodeCullCorners =
        {
            new Vector3D(-1,-1,-1), new Vector3D(-1,-1,1), new Vector3D(-1,1,-1), new Vector3D(-1,1,1),
            new Vector3D(1,-1,-1), new Vector3D(1,-1,1), new Vector3D(1,1,-1), new Vector3D(1,1,1),
        };
        public static int[][] NodeCullEdges =
        {
            new int[0], new[]{0}, new[]{0}, new[]{1,2},
            new[]{0}, new[]{1,4}, new[]{2,4}, new[]{3,5,6}
        };//for each cull corner, which other prev corners can be tested with for a crossing

        public static ParallelOptions ParallelOptions = new() { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount - 2) };//TODO: avoid saturating the CPU



        public PlanetTerrain(Planet planet)
        {
            Planet = planet;
            GenL1Data();
        }

        private void GenL1Data()
        {
            var rnd = new Rand(Planet.Seed);
            var bl = new List<PlanetTerrainBrush>();
            var ps = Planet.PlanetSeed;
            if (ps.IsMared()) bl.Add(PlanetTerrainBrush.Plains);
            if (ps.IsCratered()) bl.Add(PlanetTerrainBrush.Craters);
            if (ps.IsVolcanic()) bl.Add(PlanetTerrainBrush.Blades);
            if (ps.IsTectonic()) bl.Add(PlanetTerrainBrush.Continents);
            if (ps.IsCracked()) bl.Add(PlanetTerrainBrush.Cracks);
            if (ps.IsMolten()) bl.Add(PlanetTerrainBrush.Mountains);
            if (ps.IsFrozen()) bl.Add(PlanetTerrainBrush.Shards);
            var b10 = (bl.Count > 0) ? bl[rnd.NextInt(bl.Count)] : PlanetTerrainBrush.Foothills;
            var b20 = (bl.Count > 0) ? bl[rnd.NextInt(bl.Count)] : PlanetTerrainBrush.Craters;
            var b21 = (bl.Count > 0) ? bl[rnd.NextInt(bl.Count)] : PlanetTerrainBrush.Blades;
            var b22 = (bl.Count > 0) ? bl[rnd.NextInt(bl.Count)] : PlanetTerrainBrush.Mountains;
            if (b21 == b20) b21 = PlanetTerrainBrush.Craters;
            if (b21 == b20) b21 = PlanetTerrainBrush.Blades;
            if (b21 == b20) b21 = PlanetTerrainBrush.Mountains;

            var ml = new List<PlanetTerrainMask>
            {
                PlanetTerrainMask.Patches,
                PlanetTerrainMask.Ranges
            };
            var b11 = ml[rnd.NextInt(ml.Count)];
            var b11min = rnd.NextFloat(0.0f, 0.2f);
            var b11rngi = 1.0f / rnd.NextFloat(0.6f, 0.8f);
            var l10offs = rnd.NextVector2() * 0.5f;
            var l11offs = rnd.NextVector2() * 0.5f;
            var l10tile = (double)rnd.NextFloat(0.4f, 0.8f);
            var l11tile = (double)rnd.NextFloat(3.0f, 6.0f);
            var l10ori = rnd.NextQuaternion();
            var l11ori = rnd.NextQuaternion();
            var l10vs = (double)rnd.NextFloat(0.7f, 0.8f);
            var l2vs = 1.0 - l10vs;
            var l20tile = (double)rnd.NextFloat(15, 24);
            var l20ori = rnd.NextQuaternion();
            var l21tile = (double)rnd.NextFloat(15, 24);
            var l21ori = rnd.NextQuaternion();
            var l22tile = (double)rnd.NextFloat(15, 24);
            var l22ori = rnd.NextQuaternion();

            L1Brushes[0] = new PlanetTerrainBrushConfig(PlanetTerrainPalette.GetBrush(b10), l10offs, l10tile, l10vs, l10ori);
            L1Brushes[1] = new PlanetTerrainBrushConfig(PlanetTerrainPalette.GetMask(b11), l11offs, l11tile, 1.0, l11ori) { MaskMin = b11min, MaskInvRange = b11rngi };
            L2Brushes[0] = new PlanetTerrainBrushConfig(PlanetTerrainPalette.GetBrush(b20), Vector2.Zero, l20tile, l2vs, l20ori);
            L2Brushes[1] = new PlanetTerrainBrushConfig(PlanetTerrainPalette.GetBrush(b21), Vector2.Zero, l21tile, l2vs, l21ori);
            L2Brushes[2] = new PlanetTerrainBrushConfig(PlanetTerrainPalette.GetBrush(b22), Vector2.Zero, l22tile, l2vs, l22ori);


            //for (int ii = 0; ii < L1PointCount; ii++)
            Parallel.For(0, (int)L1PointCount, ParallelOptions, (ii) =>
            {
                var i = (uint)ii;
                var f = (i / L1PointSlice);
                var x = (i % L1PointStride);
                var y = (i / L1PointStride) % L1PointStride;
                var dpx = (x - 1.0) * L1QuadStrideInv2 - 1.0;
                var dpy = (y - 1.0) * L1QuadStrideInv2 - 1.0;
                var dpz = ((dpx < -1.0) || (dpx > 1.0) || (dpy < -1.0) || (dpy > 1.0)) ? 1.0 - L1QuadStrideInv2 : 1.0;
                dpx = Math.Max(Math.Min(dpx, 1.0), -1.0);
                dpy = Math.Max(Math.Min(dpy, 1.0), -1.0);
                var vd = Vector3D.Normalize((FaceXAxes[f] * dpx) + (FaceYAxes[f] * dpy) + (FaceZAxes[f] * dpz));
                var v = vd.ToVector3();
                L1Heights[i] = L1Brush(0, v);
                L1Variant[i] = L1Brush(1, v);// FloatUtil.SmoothStep(L1Brush(1, v));
            });//

        }

        public void BeginFrame()
        {
            NodeCache.BeginFrame();
            //TODO: keep modified nodes in the cache!
        }

        public PlanetTerrainNode GetNode(in Seed seed)
        {
            if (NodeCache.TryGet(seed.Position, out var n) == false)
            {
                n = CreateNode(seed);
                NodeCache.Create(seed.Position, n);
            }
            return n;
        }

        private PlanetTerrainNode CreateNode(in Seed seed)
        {
            if (IsNodeEmpty(seed)) return null;

            //var nodecol = new Colour(Noise.RandVec((uint)(seed.Scale / 10000)));
            var nodecol = Colour.Gray;

            var isleaf = seed.Scale < (Planet.MinNodeSize * 2);
            var voxres = 32;
            var voxresv = new Vector3I(voxres);
            var voxsize = seed.Scale * 2 / voxres;
            var voxds = voxres + 3;
            var voxss = voxds * voxds;
            var voxtc = voxds * voxds * voxds;
            var voxdata = new VoxelData[voxtc];
            var pmin = seed.Position - new Vector3L(seed.Scale);
            //for (var i = 0; i < voxtc; i++)
            Parallel.For(0, voxtc, ParallelOptions, (i) =>
            {
                var x = i % voxds;
                var y = (i / voxds) % voxds;
                var z = (i / voxss);
                var p = (pmin + new Vector3L(x * voxsize, y * voxsize, z * voxsize)).ToVector3D();
                var d = p.Length() * 0.0001;
                var c = Vector3D.Normalize(p);
                var h = (d == 0) ? 0 : Eval(c);
                ref var v = ref voxdata[i];
                v.Value = (float)(h - d);
                v.Colour = nodecol;
            });//
            var voxmesh = Voxels.CreateSurfaceNet(voxdata, voxresv, voxsize);
            if (voxmesh != null)
            {
                voxmesh.Shader = GalaxiaShaders.Get<PlanetShader>();
                voxmesh.SetShaderBucket(ShaderBucket.Solid);

                var n = new PlanetTerrainNode(voxmesh);

                if (isleaf)
                {
                    n.Collider = new Collider(ColliderType.Mesh) { PartMesh = voxmesh, Scale = new Vector3(0.0001f) };
                }

                return n;
            }
            return null;
        }

        public unsafe bool IsNodeEmpty(in Seed seed)
        {
            ref var data = ref Planet.Data;
            var terrainRadInner = data.TerrainInnerRad;
            var terrainRadOuter = data.TerrainOuterRad;
            var nodePos = seed.Position.ToVector3D() * 0.0001;
            var nodeSiz = seed.Scale * 0.0001;
            var nodeRad = nodeSiz * 1.732050807568877;//sqrt(3)
            var dist = nodePos.Length();
            var distMin = dist - nodeRad;
            var distMax = dist + nodeRad;
            var cullRadiusMin = distMin - nodeRad;//this is a fudge factor to allow for variations
            var cullRadiusMax = distMax + nodeRad;//also fudge factor
            if (cullRadiusMin > terrainRadOuter) return true;
            if (cullRadiusMax < terrainRadInner) return true;//is this necessary?

            var height = (dist == 0) ? 0 : Eval(Vector3D.Normalize(nodePos));
            var diff = Math.Abs(height - dist);
            if (diff < nodeRad) return false;//early check if very close to the surface
            if (diff > (nodeRad * 10.0)) return true;//early check if far away from the surface

            var cornervals = stackalloc bool[8];
            for (var i = 0; i < 8; i++)
            {
                var c = nodePos + (NodeCullCorners[i] * nodeSiz);
                var d = c.Length();
                var h = (d == 0) ? 0 : Eval(Vector3D.Normalize(c));
                var val = h - d;
                //if (Math.Abs(val) < nodeSiz) return false; //if this corner is within nodeRad dist of surface, assume it's not empty anyway
                var below = val > 0;
                cornervals[i] = below;
                var earr = NodeCullEdges[i];
                for (var j = 0; j < earr.Length; j++)
                {
                    if (cornervals[earr[j]] != below) return false;//surface crossing on this edge
                }
            }

            return true;
        }


        public double Eval(in Vector3D coord)
        {
            var l1 = L1Eval(coord);
            var h1 = l1.X;
            var v1 = l1.Y;
            var m0 = FloatUtil.Saturate(v1);
            var m1 = FloatUtil.Saturate(1.0 - m0);
            var m2 = FloatUtil.Saturate((h1 - 0.7) / 0.1);
            var m3 = FloatUtil.Saturate(1.0 - m2);
            var s2 = (1.0 - m2);
            var s1 = (1.0 - m1*m3);
            var s0 = (1.0 - m0*m3);
            var h20 = (s0 < 1.0) ? L2Brush(0, coord, s0*s0*s0) : 0.0;
            var h21 = (s1 < 1.0) ? L2Brush(1, coord, s1*s1*s1) : 0.0;
            var h22 = (s2 < 1.0) ? L2Brush(2, coord, s2*s2*s1) : 0.0;
            var h2 = Math.Max(Math.Max(h20, h21), h22);

            ref var d = ref Planet.Data;
            var tr = (d.TerrainOuterRad - d.TerrainInnerRad);
            var a = d.TerrainInnerRad + (((h1 * 0.8) + h2) * tr);

            return a;
        }

        [MI(MO.AggressiveInlining)] public Vector3D L1Eval(in Vector3D coord)
        {
            GetFaceCoord(coord, out var pfc);
            GetL1Coords(pfc, out var qfx, out var qfy, out var i0);
            GetL1Patch(i0, L1Heights, out var hpatch);
            GetL1Patch(i0, L1Variant, out var vpatch);
            Vector3D r;
            r.X = Matrix4x4Ext.BicubicInterpolate(hpatch, qfx, qfy);
            r.Y = Matrix4x4Ext.BicubicInterpolate(vpatch, qfx, qfy);
            r.Z = 0;
            return r;
        }

        [MI(MO.AggressiveInlining)] public float L1Brush(int b, in Vector3 coord)
        {
            ref var brush = ref L1Brushes[b];
            var c = (coord.X * brush.BasisXf) + (coord.Y * brush.BasisYf) + (coord.Z * brush.BasisZf);
            var h = TriplanarStereographicSample(c, brush.Texture, (float)brush.Tiling, brush.Offset);
            return (h - brush.MaskMin) * brush.MaskInvRange;
        }

        [MI(MO.AggressiveInlining)] public double L2Brush(int b, in Vector3D coord, double voffset)
        {
            ref var brush = ref L2Brushes[b];
            var tex = brush.Texture;
            var tpbrng = 0.1;//TODO: fix triplanar blending range
            var tpbstart = 0.4 - tpbrng;//TODO: fix min coord(^2) threshold for blending
            var tpbrnginv = 1.0 / tpbrng;
            var c = (coord.X * brush.BasisX) + (coord.Y * brush.BasisY) + (coord.Z * brush.BasisZ);
            var ca = Vector3D.Abs(c);
            var cs = brush.Tiling / (Vector3D.One + ca);//stereographic projection factor
            var bf = Vector3D.Clamp(((ca * ca) - tpbstart) * tpbrnginv, Vector3D.One, Vector3D.Zero);//triplanar blend factors (uses ca^2 to try improve shape of blending area)
            var bi = 1.0 - bf;
            var b2 = bi * bi;//smooth off the height blending factor to prevent lines forming at the edge
            var hx = (bf.X > 0) ? tex.SampleA8Bicubic(FloatUtil.Frac(c.Y * cs.X), FloatUtil.Frac(c.Z * cs.X)) - b2.X : 0;
            var hy = (bf.Y > 0) ? tex.SampleA8Bicubic(FloatUtil.Frac(c.Z * cs.Y), FloatUtil.Frac(c.X * cs.Y)) - b2.Y : 0;
            var hz = (bf.Z > 0) ? tex.SampleA8Bicubic(FloatUtil.Frac(c.X * cs.Z), FloatUtil.Frac(c.Y * cs.Z)) - b2.Z : 0;
            var h = Math.Max(Math.Max(hx, hy), hz);
            var v = (h - voffset) * brush.VScale;
            return v;
        }

        [MI(MO.AggressiveInlining)] public void GetL1Coords(in PlanetFaceCoord pfc, out double qfx, out double qfy, out int i0)
        {
            var qtx = pfc.X * L1QuadStride;
            var qty = pfc.Y * L1QuadStride;
            var qx = Math.Min((int)qtx, L1QuadMax);
            var qy = Math.Min((int)qty, L1QuadMax);
            qfx = qtx - qx;
            qfy = qty - qy;
            i0 = qx + (qy * L1PointStridei) + (pfc.Face * L1PointSlicei);
        }
        [MI(MO.AggressiveInlining)] public void GetL1Patch(int i0, float[] l1data, out Matrix4x4 patch)
        {
            var i1 = i0 + L1PointStridei;
            var i2 = i1 + L1PointStridei;
            var i3 = i2 + L1PointStridei;
            patch.M11 = l1data[i0];//might perform better to read in as Vector4's? who knows
            patch.M21 = l1data[i0 + 1];
            patch.M31 = l1data[i0 + 2];
            patch.M41 = l1data[i0 + 3];
            patch.M12 = l1data[i1];
            patch.M22 = l1data[i1 + 1];
            patch.M32 = l1data[i1 + 2];
            patch.M42 = l1data[i1 + 3];
            patch.M13 = l1data[i2];
            patch.M23 = l1data[i2 + 1];
            patch.M33 = l1data[i2 + 2];
            patch.M43 = l1data[i2 + 3];
            patch.M14 = l1data[i3];
            patch.M24 = l1data[i3 + 1];
            patch.M34 = l1data[i3 + 2];
            patch.M44 = l1data[i3 + 3];
            //patch = new Matrix4x4();
            //for (var y = 0; y < 4; y++)
            //{
            //    for (var x = 0; x < 4; x++)
            //    {
            //        patch[x, y] = l1data[i0 + x];
            //    }
            //    i0 += L1PointStridei;
            //}
        }

        [MI(MO.AggressiveInlining)] public static void GetFaceCoord(in Vector3D sc, out PlanetFaceCoord pfc)
        {
            var sca = Vector3D.Abs(sc);
            var maxsc = Math.Max(Math.Max(sca.X, sca.Y), sca.Z);
            var cubecoord = sc * (1.0 / maxsc);
            var maxax = (sca.Z > sca.X) ? ((sca.Z > sca.Y) ? 2 : 1) : ((sca.Y > sca.X) ? 1 : 0);
            pfc.Face = maxax * 2 + ((Math.Sign(sc.Component(maxax)) > 0.0f) ? 0 : 1);//+x,-x,+y,-y,+z,-z
            pfc.X = FloatUtil.Saturate(Vector3D.Dot(FaceXAxes[pfc.Face], cubecoord) * 0.5 + 0.5);
            pfc.Y = FloatUtil.Saturate(Vector3D.Dot(FaceYAxes[pfc.Face], cubecoord) * 0.5 + 0.5);
        }


        [MI(MO.AggressiveInlining)] public static float TriplanarStereographicSample(in Vector3 coord, Texture tex, float tiling, in Vector2 offset)
        {
            //height-blended triplanar stereographic projection covering the whole sphere with the given A8 texture
            var tpbrng = 0.1f;//triplanar blending range
            var tpbstart = 0.4f - tpbrng;//min coord(^2) threshold for blending
            var tpbrnginv = 1.0f / tpbrng;
            var ca = coord.Abs();
            var cs = new Vector3(tiling) / (Vector3.One + ca);//stereographic projection factor
            var bf = (((ca * ca) - new Vector3(tpbstart)) * tpbrnginv).Clamp(0, 1);//triplanar blend factors (uses ca^2 to try improve shape of blending area)
            var bi = Vector3.One - bf;
            var b2 = bi * bi;//smooth off the height blending factor to prevent lines forming at the edge
            var os = coord.Sign();
            var hx = (bf.X > 0) ? tex.SampleA8(new Vector2(coord.Y, coord.Z) * cs.X + (offset * os.X)) - b2.X : 0;
            var hy = (bf.Y > 0) ? tex.SampleA8(new Vector2(coord.Z, coord.X) * cs.Y + (offset * os.Y)) - b2.Y : 0;
            var hz = (bf.Z > 0) ? tex.SampleA8(new Vector2(coord.X, coord.Y) * cs.Z + (offset * os.Z)) - b2.Z : 0;
            return MathF.Max(MathF.Max(hx, hy), hz);
        }



    }

    public class PlanetTerrainNode : Piece
    {

        public PlanetTerrainNode(Mesh mesh)
        {
            ImmediateLoad = true;
            var m = new Model() { Meshes = new[] { mesh }, Name = mesh.Name };
            var l = new PieceLod() { Models = new[] { m }, LodDist = 1e30f };
            Lods = new[] { l };
            Name = mesh.Name;
            UpdateAllModels();
            UpdateBounds();
            //Collider = s.Collider;

        }

    }


    public enum PlanetTerrainClimate : byte
    {
        Frozen = 0,
        Liquid = 1,
        Barren = 2,
        Molten = 3,
    }
    public enum PlanetTerrainBrush : int
    {
        Plains = 0,
        Blades = 1,
        Shards = 2,
        Cracks = 3,
        Craters = 4,
        Continents = 5,
        Mountains = 6,
        Foothills = 7,
        Plateaus = 8,
        Canyons = 9,
        Mesas = 10,
        Dunes = 11,
        Lakes = 12,
        Karsts = 13,
        Glaciers = 14,
        Hummocky = 15,
        _Count = 16,
    }
    public enum PlanetTerrainMask : int
    {
        Patches = 0,
        Ranges = 1,
        _Count = 2,
    }
    public static class PlanetTerrainPalette
    {
        public static Texture[] Brushes = new Texture[(int)PlanetTerrainBrush._Count];
        public static Texture[] Masks = new Texture[(int)PlanetTerrainMask._Count];

        public static float GetBrushScale(PlanetTerrainBrush b)
        {
            switch (b)
            {
                case PlanetTerrainBrush.Plains: return 0.1f;
                case PlanetTerrainBrush.Blades: return 0.3f;
                case PlanetTerrainBrush.Shards: return 0.1f;
                case PlanetTerrainBrush.Cracks: return 0.2f;
                case PlanetTerrainBrush.Craters: return 0.5f;
                case PlanetTerrainBrush.Continents: return 0.2f;
                case PlanetTerrainBrush.Mountains: return 1.0f;
                case PlanetTerrainBrush.Foothills: return 0.3f;
                default: return 0.5f;
            }
        }
        public static Texture GetBrush(PlanetTerrainBrush b)
        {
            var r = Brushes[(int)b];
            if (r != null) return r;
            switch (b)
            {
                case PlanetTerrainBrush.Plains: r = GetPlainsBrush(); break;
                case PlanetTerrainBrush.Blades: r = GetBladesBrush(); break;
                case PlanetTerrainBrush.Shards: r = GetShardsBrush(); break;
                case PlanetTerrainBrush.Cracks: r = GetCracksBrush(); break;
                case PlanetTerrainBrush.Craters: r = GetCratersBrush(); break;
                case PlanetTerrainBrush.Continents: r = GetContinentsBrush(); break;
                case PlanetTerrainBrush.Mountains: r = GetMountainsBrush(); break;
                case PlanetTerrainBrush.Foothills: r = GetFoothillsBrush(); break;
                default: return null;
            }
            Brushes[(int)b] = r;
            return r;
        }
        public static Texture GetMask(PlanetTerrainMask m)
        {
            var r = Masks[(int)m];
            if (r != null) return r;
            switch (m)
            {
                case PlanetTerrainMask.Patches: r = GetPatchesMask(); break;
                case PlanetTerrainMask.Ranges: r = GetRangesMask(); break;
                default: return null;
            }
            Masks[(int)m] = r;
            return r;
        }
        
        public static Texture GetTestBrush()
        {
            var t = GetRangesMask();
            return Texture.CreateRGBFromA8(t);
            //return Texture.CreateRGNormalmap(t, false, false);
            //return t;
        }
        
        private static Texture GetPlainsBrush()
        {
            return Texture.Create("PlainsBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n00 = noise(uv, 5, new Vector2(083, 217));
                var n01 = noise(uv, 11, new Vector2(294, 193));
                var n1 = (noise(uv, 7, new Vector2(127, 497)) * 0.5f + 0.25f);
                var n2 = MathF.Abs(noise(uv + new Vector2(n00 * 0.07f, n01 * 0.07f), 13, new Vector2(234, 129))) * 0.5f;
                var n3 = MathF.Abs(noise(uv + new Vector2(n01 * -0.05f, n00 * -0.05f), 19, new Vector2(345, 142))) * 0.25f;
                var n4 = MathF.Abs(noise(uv, 37, new Vector2(067, 354))) * 0.125f;
                var n5 = (noise(uv, 53, new Vector2(289, 064)) * 0.5f + 0.25f) * 0.0625f;
                var n6 = MathF.Abs(noise(uv, 71, new Vector2(391, 230))) * 0.03125f;
                var n7 = MathF.Abs(noise(uv, 97, new Vector2(654, 390))) * 0.03125f;
                var v = n1 + n2 + n3 + n4 + n5 + n6 + n7;
                return Colour.ToByte(v);
            });
        }
        private static Texture GetBladesBrush()
        {
            return Texture.Create("BladesBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n1 = MathF.Abs(noise(uv, 5, new Vector2(093, 217)));
                var n2 = MathF.Abs(noise(uv, 11, new Vector2(294, 193)));
                var n3 = MathF.Abs(noise(uv, 19, new Vector2(162, 073)));
                var n4 = MathF.Abs(noise(uv + new Vector2(n1 * 0.15f, n2 * 0.15f), 7, new Vector2(012, 163)) * (0.9f * (0.75f + n3 * 0.25f)));
                var n5 = MathF.Abs(noise(uv - new Vector2(n2 * 0.09f, n1 * 0.09f), 13, new Vector2(143, 251)) * (0.7f * (0.75f + n1 * 0.25f)));
                var n6 = MathF.Abs(noise(uv + new Vector2(n3 * 0.07f, n4 * 0.07f), 23, new Vector2(072, 197)) * (0.6f * (0.75f + n2 * 0.25f)));
                var n7 = MathF.Abs(noise(uv - new Vector2(n4 * 0.09f, n3 * 0.09f), 41, new Vector2(312, 258)) * (0.7f * (0.25f + n5 * 0.95f)));
                var n8 = MathF.Abs(noise(uv + new Vector2(n5 * 0.04f, n4 * 0.04f), 73, new Vector2(623, 386)) * (1.0f * (0.11f + n7 * 0.90f)));
                var n9 = MathF.Abs(noise(uv - new Vector2(n8 * 0.04f, n7 * 0.04f), 97, new Vector2(213, 271)) * (0.5f * (0.11f + n2 * 0.80f)));
                var v = 1.0f - (n4 + n5 + n6 + n7 + n8 + n9);
                return Colour.ToByte(v);
            });
        }
        private static Texture GetShardsBrush()
        {
            return Texture.Create("ShardsBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var w0 = noise(uv, 11, new Vector2(172, 191)) * 0.02f;
                var w1 = MathF.Abs(noise(uv, 37, new Vector2(419, 102))) * 0.01f;
                var w2 = MathF.Abs(noise(uv, 67, new Vector2(219, 371))) * 0.02f;
                var w3 = MathF.Abs(noise(uv, 79, new Vector2(219, 371))) * 0.009f;
                var w4 = MathF.Abs(noise(uv, 89, new Vector2(163, 173))) * 0.007f;
                var w5 = MathF.Abs(noise(uv, 97, new Vector2(325, 231))) * 0.008f;
                var w6 = MathF.Abs(noise(uv, 132, new Vector2(125, 241))) * 0.004f;
                uv += new Vector2(w0 - w1 + w3 - w5, w1 * -0.5f + w2 + w4 + w6);
                var n00 = noise(uv, 5, new Vector2(183, 217));
                var n01 = noise(uv, 7, new Vector2(244, 133));
                var nw1 = new Vector2(n00 * 0.11f, n01 * 0.07f);
                var n2 = noise(uv + nw1, 23, new Vector2(194, 123));
                var ns2 = (n2 > 0) ? new Vector2(14, 73) : new Vector2(252, 186);
                var n3 = noise(uv, 19, ns2);
                var ns4 = (n3 > 0) ? new Vector2(91, 24) : new Vector2(223, 98);
                var n4 = MathF.Abs(noise(uv + nw1, 5, ns4)) * 2;
                var n5 = noise(uv, 4, new Vector2(72, 191)) + 0.3f;
                var b = FloatUtil.Saturate(MathF.Abs(n3 * 50)) * FloatUtil.Saturate(MathF.Abs(n2 * 50)) * n4;
                var bf = FloatUtil.Saturate(1 - b);
                var v = FloatUtil.Saturate(b + (bf*n5)) - w3 - w4 - w5 - w6;
                return Colour.ToByte(v);
            });
        }
        private static Texture GetCracksBrush()
        {
            var kernelseed = 123;
            var kernelsizemin = 0.05f;
            var kernelsizerng = 0.2f;
            var kernelcount = 1000;
            var kerneldata = new Vector4[kernelcount];//minx, miny, size*2, angle
            var maxpercell = 1000;
            var cellcounts = new int[1024];
            var cellitems = new int[1024 * maxpercell];
            for (int i = 0; i < kernelcount; i++)
            {
                var seed = (uint)(kernelseed + i * 13);
                var rnd = NoiseEx.RandVec(seed);
                var sif = (float)(kernelcount - i) / kernelcount;
                var sff = (sif * sif * sif * sif * sif * sif * sif);// * (0.9f + rnd.Z * 0.1f));
                var siz = kernelsizemin + (sff * kernelsizerng);
                var min = new Vector2(rnd.X - siz, rnd.Y - siz);
                var max = new Vector2(rnd.X + siz, rnd.Y + siz);
                kerneldata[i] = new Vector4(min.X, min.Y, siz*2, FloatUtil.SmoothStepInv(rnd.Z)*0.3f);
                var cminx = (int)MathF.Floor(min.X * 32);
                var cminy = (int)MathF.Floor(min.Y * 32);
                var cmaxx = (int)MathF.Floor(max.X * 32);
                var cmaxy = (int)MathF.Floor(max.Y * 32);
                for (int cy = cminy; cy <= cmaxy; cy++)
                {
                    for (int cx = cminx; cx <= cmaxx; cx++)
                    {
                        var cwx = (cx + 128) % 32;
                        var cwy = (cy + 128) % 32;
                        var ci = cwy * 32 + cwx;
                        ref var cc = ref cellcounts[ci];
                        if (cc >= maxpercell) continue;
                        var cii = ci * maxpercell + cc;
                        cellitems[cii] = i;
                        cc++;
                    }
                }
            }
            return Texture.Create("CracksBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var w0 = noise(uv, 19, new Vector2(123, 193)) * 0.04f;
                var w1 = noise(uv, 23, new Vector2(225, 271)) * 0.03f;
                var w2 = noise(uv, 71, new Vector2(125, 201)) * 0.007f;
                var w3 = MathF.Abs(noise(uv, 89, new Vector2(025, 152))) * 0.003f;
                var w4 = MathF.Abs(noise(uv, 97, new Vector2(025, 152))) * 0.007f;
                var uvw = (uv + new Vector2(w0 + w4, w1 + w2 - w3));
                var cwx = ((int)MathF.Floor(uvw.X * 32) + 32) % 32;
                var cwy = ((int)MathF.Floor(uvw.Y * 32) + 32) % 32;
                var ci = cwy * 32 + cwx;
                var cb = ci * maxpercell;
                var cc = cellcounts[ci];
                var v = 1f;
                for (int i = 0; i < cc; i++)
                {
                    var ii = cellitems[cb + i];
                    ref var c = ref kerneldata[ii];
                    var uvr = (uvw - new Vector2(c.X, c.Y)).Frac();
                    if ((uvr.X < 0) || (uvr.Y < 0) || (uvr.X > c.Z) || (uvr.Y > c.Z)) continue;
                    var pos = (uvr / c.Z) * 2 - Vector2.One;
                    var seed = (uint)(kernelseed + ii);

                    var dst = pos.Length();
                    var amt = (1 - dst*dst*dst)*(c.Z+0.01f)*2f;
                    var ang = c.W * MathF.PI;
                    var dir = new Vector2(MathF.Sin(ang), MathF.Cos(ang));
                    //var prj = MathF.Sin(Vector2.Dot(pos, dir) * 3);
                    var prj = Vector2.Dot(pos, dir);
                    var f = FloatUtil.Saturate(MathF.Pow(1 - MathF.Abs(prj), 20) * amt);
                    v = MathF.Min(v, 1-f);
                }
                var n1 = MathF.Abs(noise(uv, 67, new Vector2(162, 122))) * 0.125f;
                var n2 = MathF.Abs(noise(uv, 97, new Vector2(091, 197))) * 0.0625f;
                v = (v * 0.9f) + n1 + n2;
                return Colour.ToByte(v);
            });
        }
        private static Texture GetCratersBrush()
        {
            var cratersseed = 42;
            var cratersizemin = 0.03f;
            var cratersizerng = 0.2f;
            var cratercount = 1000;
            var craterdata = new Vector4[cratercount];//minx, miny, size*2, blend factor
            var maxpercell = 1000;
            var cellcounts = new int[1024];
            var cellitems = new int[1024 * maxpercell];
            for (int i = 0; i < cratercount; i++)
            {
                var seed = (uint)(cratersseed + i * 13);
                var rnd = NoiseEx.RandVec(seed);
                var sif = (float)(cratercount - i) / cratercount;
                var sff = (sif * sif * sif * sif * sif * (0.9f + rnd.Z * 0.1f));
                var siz = cratersizemin + (sff * cratersizerng);
                var min = new Vector2(rnd.X - siz, rnd.Y - siz);
                var max = new Vector2(rnd.X + siz, rnd.Y + siz);
                craterdata[i] = new Vector4(min.X, min.Y, siz*2, sif*sif*3);
                var cminx = (int)MathF.Floor(min.X * 32);
                var cminy = (int)MathF.Floor(min.Y * 32);
                var cmaxx = (int)MathF.Floor(max.X * 32);
                var cmaxy = (int)MathF.Floor(max.Y * 32);
                for (int cy = cminy; cy <= cmaxy; cy++)
                {
                    for (int cx = cminx; cx <= cmaxx; cx++)
                    {
                        var cwx = (cx + 128) % 32;
                        var cwy = (cy + 128) % 32;
                        var ci = cwy * 32 + cwx;
                        ref var cc = ref cellcounts[ci];
                        if (cc >= maxpercell) continue;
                        var cii = ci * maxpercell + cc;
                        cellitems[cii] = i;
                        cc++;
                    }
                }
            }
            return Texture.Create("CratersBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var w0 = MathF.Abs(noise(uv, 89, new Vector2(123, 193))) * 0.003f;
                var w1 = MathF.Abs(noise(uv, 97, new Vector2(225, 271))) * 0.003f;
                var w2 = MathF.Abs(noise(uv, 67, new Vector2(435, 071))) * 0.05f;
                var uvw = (uv + new Vector2(w0, w1));
                var cwx = ((int)MathF.Floor(uvw.X * 32) + 32) % 32;
                var cwy = ((int)MathF.Floor(uvw.Y * 32) + 32) % 32;
                var ci = cwy * 32 + cwx;
                var cb = ci * maxpercell;
                var cc = cellcounts[ci]; 
                var result = 0f;
                var basef = 0f;
                for (int i = 0; i < cc; i++)
                {
                    var ii = cellitems[cb + i];
                    ref var c = ref craterdata[ii];
                    var uvr = (uvw - new Vector2(c.X, c.Y)).Frac();
                    if ((uvr.X < 0) || (uvr.Y < 0) || (uvr.X > c.Z) || (uvr.Y > c.Z)) continue;
                    var pos = (uvr / c.Z) * 2 - Vector2.One;
                    var seed = (uint)(cratersseed + ii);
                    var crater = NoiseEx.Crater(seed, pos);
                    result = FloatUtil.Lerp(result, (crater.X-crater.W) * c.W, crater.Y);
                    basef += crater.W * c.W * crater.Y;
                }
                var v = 0.5f + result + basef - w2;
                return Colour.ToByte(v);
            });
        }
        private static Texture GetContinentsBrush()
        {
            return Texture.Create("ContinentsBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n1 = noise(uv, 5, new Vector2(191, 138));
                var n2 = noise(uv, 11, new Vector2(162, 092));
                var n3 = noise(uv, 19, new Vector2(091, 222)) * 0.5f;
                var n4 = noise(uv, 41, new Vector2(296, 175)) * 0.25f;
                var n5 = noise(uv, 61, new Vector2(139, 264)) * 0.125f;
                var n6 = noise(uv, 89, new Vector2(191, 030)) * 0.0625f;
                var n7 = MathF.Abs(noise(uv, 67, new Vector2(162, 192))) * 0.125f;
                var n8 = MathF.Abs(noise(uv, 97, new Vector2(291, 127))) * 0.0625f;
                var nv = n1 + n2 + n3 + n4 + n5 + n6;
                var nc = (nv - 0.1f) / 0.3f;
                var bv = FloatUtil.SmoothStep(MathF.Abs(nc)) * (nc > 0 ? 0.9f : -1.0f);
                var v = (bv * 0.5f + 0.5f) + (n7 + n8);
                return Colour.ToByte(v);
            });
        }
        private static Texture GetMountainsBrush()
        {
            return Texture.Create("MountainsBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n00 = noise(uv, 13, new Vector2(083, 227));
                var n01 = noise(uv, 19, new Vector2(294, 173));
                var n1 = MathF.Abs(noise(uv + new Vector2(n00 * 0.11f, n01 * 0.12f), 5, new Vector2(117, 223))) * (0.75f + (n01 * 0.5f));
                var n2 = MathF.Abs(noise(uv + new Vector2(n01 * -0.05f, n00 * -0.05f), 11, new Vector2(314, 419))) * (0.9f + (n00 * 0.2f));
                var n3 = MathF.Abs(noise(uv, 17, new Vector2(265, 392))) * 0.4f;
                var n4 = MathF.Abs(noise(uv, 37, new Vector2(067, 134))) * 0.2f;
                var n5 = MathF.Abs(noise(uv + new Vector2(n00 * -0.01f, n01 * -0.01f), 53, new Vector2(129, 274))) * 0.15f;
                var n6 = (0.5f - MathF.Abs(noise(uv + new Vector2(n00 * 0.01f, n01 * 0.01f), 71, new Vector2(441, 180)))) * 0.06f;
                var n7 = MathF.Abs(noise(uv + new Vector2(n01 * -0.01f, n00 * 0.01f), 89, new Vector2(314, 470))) * 0.03f;
                var v = 1.0f - (n1 + n2 + n3 + n4 + n5 + n6 + n7);
                return Colour.ToByte(v);
            });
        }
        private static Texture GetFoothillsBrush()
        {
            return Texture.Create("FoothillsBrush", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n00 = noise(uv, 5, new Vector2(083, 217));
                var n01 = noise(uv, 11, new Vector2(294, 093));
                var n1 = MathF.Abs(noise(uv, 7, new Vector2(137, 113)));
                var n2 = MathF.Abs(noise(uv + new Vector2(n00 * 0.04f, n01 * 0.04f), 13, new Vector2(214, 249))) * 0.7f;
                var n3 = MathF.Abs(noise(uv + new Vector2(n01 * -0.05f, n00 * -0.05f), 19, new Vector2(365, 112))) * 0.3f;
                var n4 = MathF.Abs(noise(uv + new Vector2(n00 * 0.01f, n01 * -0.01f), 37, new Vector2(167, 324))) * 0.2f;
                var n5 = MathF.Abs(noise(uv, 53, new Vector2(229, 094))) * 0.1f;
                var n6 = MathF.Abs(noise(uv, 71, new Vector2(341, 210))) * 0.06f;
                var n7 = MathF.Abs(noise(uv, 97, new Vector2(614, 380))) * 0.04f;
                var v = n1 + n2 + n3 + n4 + n5 + n6 + n7;
                return Colour.ToByte(v);
            });
        }

        private static Texture GetPatchesMask()
        {
            return Texture.Create("PatchesMask", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n1 = noise(uv, 7, new Vector2(091, 183));
                var n2 = noise(uv, 13, new Vector2(112, 029));
                var n3 = noise(uv, 23, new Vector2(071, 122)) * 0.5f;
                var n4 = noise(uv, 41, new Vector2(169, 157)) * 0.25f;
                var n5 = noise(uv, 61, new Vector2(029, 064)) * 0.125f;
                var n6 = noise(uv, 89, new Vector2(021, 130)) * 0.0625f;
                var v = 0.5f + n1 + n2 + n3 + n4 + n5 + n6;
                return Colour.ToByte(v);
            });
        }
        private static Texture GetRangesMask()
        {
            return Texture.Create("RangesMask", 1024, 1024, (uv) =>
            {
                var noise = NoiseEx.IQNoise2DALUTiled2;
                var n1 = noise(uv, 7, new Vector2(091, 189))*3;
                var n2 = noise(uv, 19, new Vector2(197, 213))*3;
                var n3 = noise(uv, 29, new Vector2(318, 023))*3;
                var n4 = noise(uv, 43, new Vector2(111, 099))*3;
                var v = 1.1f - (n1*n1) - (n2*n2)*0.5f - (n3*n3)*0.2f - (n4*n4)*0.1f;
                return Colour.ToByte(v);
            });
        }

    }

    public struct PlanetTerrainBrushConfig
    {
        public Texture Texture;
        public Vector2 Offset;
        public double Tiling;
        public double VScale;
        public Vector3D BasisX;
        public Vector3D BasisY;
        public Vector3D BasisZ;
        public Vector3 BasisXf;
        public Vector3 BasisYf;
        public Vector3 BasisZf;
        public float MaskMin;
        public float MaskInvRange;

        public PlanetTerrainBrushConfig(Texture texture, in Vector2 offset, double tiling, double vscale, in Quaternion ori)
        {
            Texture = texture;
            Offset = offset;
            Tiling = tiling;
            VScale = vscale;
            BasisX = Vector3D.Normalize(ori.Multiply(Vector3D.UnitX));
            BasisY = Vector3D.Normalize(ori.Multiply(Vector3D.UnitY));
            BasisZ = Vector3D.Normalize(ori.Multiply(Vector3D.UnitZ));
            BasisXf = BasisX.ToVector3();
            BasisYf = BasisY.ToVector3();
            BasisZf = BasisZ.ToVector3();
            MaskMin = 0;
            MaskInvRange = 1;
        }
    }

    public struct PlanetFaceCoord
    {
        public double X;
        public double Y;
        public int Face;
    }

}
