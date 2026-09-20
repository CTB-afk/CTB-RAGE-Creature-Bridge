using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Shaders;
using System;
using System.Numerics;

namespace CodeX.Games.Galaxia.Spaces
{
    public class Orbit : Entity
    {
        public OrbitData Data;
        public OrbitBeltData BeltData;
        public Entity OrbitObject;//object that this orbit is for, null if this is a barycenter
        public Orbit OrbitParent;//primary mass body, orbit is calculated relative to this
        public Orbit OrbitSibling;//if this object is one of a binary pair, this is the other (is this useful here?)
        public Seed Seed;
        public long SeedHash;
        public long Radius;
        public double Mass;
        public double SphereOfInfluence;
        public bool IsBelt;
        public int BeltCount;
        public int PlanetCount;
        public double CurrentT;
        public Quaternion OrbitOrientation;//root orientation of child orbits


        public Orbit()
        {
            Piece = OrbitPiece.Piece;
        }

        public override void UpdateBounds()
        {
            //base.UpdateBounds();
            UpdateWorldTransform();
            var rad = (float)(IsBelt ? BeltData.SemiMajorMax : Data.GetMaxRadius());
            BoundingSphere = new BoundingSphere(Vector3.Zero, rad);
            BoundingBox = new BoundingBox(new Vector3(-rad), new Vector3(rad));
        }

        public void Update(float elapsed, double currentTime, float unitsPerMeter)
        {
            if (OrbitParent == null) return;

            var ori = OrbitParent.OrbitOrientation * (IsBelt ? BeltData.Orientation : Data.Orientation);
            var cpos = IsBelt ? Vector3D.Zero : Data.Evaluate(currentTime, out CurrentT);
            var opos = OrbitParent.Position64 + new Vector3L(ori.Multiply(cpos) * unitsPerMeter);
            var disp = (opos - Position64).ToVector3D();
            Velocity = (disp / elapsed).ToVector3();
            Position64 = opos;
            Orientation = ori;

            if (OrbitObject != null)
            {
                OrbitObject.Velocity = Velocity;
                OrbitObject.Position64 = Position64;
                if (IsBelt)
                {
                    OrbitObject.SetOrientation(Orientation);
                }
                else
                {
                    if (OrbitObject is Planet planet)
                    {
                        planet.UpdateOrientation(currentTime);
                    }
                }
            }

        }


        public override string ToString()
        {
            return "Orbit: " + Seed.ToString();
        }
    }


    public struct OrbitData
    {
        public double SemiMajor; //in meters
        public double Eccentricity; //>0, <1 for orbits
        public double AscendingNode; //longitude of ascending node, in radians
        public double Inclination; //in radians
        public double PeriapsisArg; //argument of periapsis, in radians
        public double PeriapsisOffset; //orbital offset from periapsis at t=0, in radians
        public double Period; //time to complete an orbit, in seconds, computed from parameters
        public Quaternion Orientation; //computed from above orbital parameters


        public void Random(ref Rand rnd)
        {
            //orbit semi major axis, eccentricity
            //mercury:    57,909,050 km,  0.205630
            //earth:     149,598,261 km,  0.01671123
            //jupiter:   778,547,200 km,  0.048775
            //neptune: 4,498,542,600 km,  0.00867797
            SemiMajor = Math.Exp(rnd.NextFloat(21.0f, 35.0f));
            Eccentricity = rnd.NextFloat(0.001f, 0.3f);
            AscendingNode = rnd.NextFloat() * FloatUtil.TwoPi; //orbits in all directions xD
            Inclination = rnd.NextSignedUnitFloat() * 0.1f;//FloatUtil.TwoPi;
            PeriapsisArg = rnd.NextFloat() * FloatUtil.TwoPi;
            PeriapsisOffset = rnd.NextFloat() * FloatUtil.TwoPi;
            //ComputeOrientation();
            //ComputePeriod(solarMass);
        }
        public void Random(ref Rand rnd, double semiMajor, bool forceCrazy = false, bool autoCrazy = true)
        {
            SemiMajor = semiMajor;
            AscendingNode = rnd.NextFloat() * FloatUtil.TwoPi; //orbits in all directions xD
            PeriapsisArg = rnd.NextFloat() * FloatUtil.TwoPi;
            PeriapsisOffset = rnd.NextFloat() * FloatUtil.TwoPi;

            if (forceCrazy || (autoCrazy && (semiMajor > 1e11) && (rnd.NextFloat() < 0.01f))) //small chance of crazy (captured?) orbit
            {
                Eccentricity = rnd.NextFloat(0.1f, 0.8f);
                Inclination = rnd.NextFloat() * FloatUtil.TwoPi;
            }
            else
            {
                Eccentricity = rnd.NextFloatExp(-7.0f, -1.5f);
                Inclination = rnd.NextFloatExp(-7.0f, -1.5f);//FloatUtil.TwoPi;
            }
        }

        public void ComputeOrientation()
        {
            var ascendingNode = new Vector3((float)Math.Cos(AscendingNode), 0.0f, (float)Math.Sin(AscendingNode));
            var inclinedOrientation = Quaternion.CreateFromAxisAngle(ascendingNode, (float)Inclination);
            var rotatedOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)PeriapsisArg);
            Orientation = Quaternion.Multiply(inclinedOrientation, rotatedOrientation);
        }
        public void ComputePeriod(double parentMass)
        {
            //solarMass = 1.9855e30; //kg (for sun)
            var G = 6.67384e-11; //m^3.kg^-1.s^-2
            var semiMajor = SemiMajor;
            var semiMajor3 = semiMajor * semiMajor * semiMajor;
            Period = 2.0 * Math.PI * Math.Sqrt(semiMajor3 / (parentMass * G));
        }

        public double GetMinRadius()
        {
            var ssmj = SemiMajor;
            var ssmj2 = ssmj * ssmj;
            var sse = Eccentricity;
            var ssmn2 = ssmj2 * (1.0 - sse * sse); //semi minor...
            var ssc = Math.Sqrt(ssmj2 - ssmn2); //linear eccentricity
            return ssmj - ssc;
        }
        public double GetMaxRadius()
        {
            var ssmj = SemiMajor;
            var ssmj2 = ssmj * ssmj;
            var sse = Eccentricity;
            var ssmn2 = ssmj2 * (1.0 - sse * sse); //semi minor...
            var ssc = Math.Sqrt(ssmj2 - ssmn2); //linear eccentricity
            return ssmj + ssc;
        }

        public Vector3D Evaluate(double time, out double outT)
        {
            var speed = 1.0;
            var sm = SemiMajor;
            var e = Eccentricity;
            var p = Period;
            var m = speed * time / p;
            var twopi = Math.PI * 2.0;
            m -= Math.Floor(m); //wrap 0<m<1
            m *= twopi;    //wrap 0<m<twopi
            m += PeriapsisOffset;
            if (m >= twopi) m -= twopi;
            //equation of centre 5th order expansion method, seems OK when e<0.5
            //see http://www.stargazing.net/kepler/kepler.html
            var e2 = e * e;
            var e3 = e2 * e;
            var e4 = e3 * e;
            var e5 = e4 * e;
            var t = m + ((2.0 * e - 0.25 * e3 + 5.0 / 96.0 * e5) * Math.Sin(m)
                + (5.0 / 4.0 * e2 - 11.0 / 24.0 * e4) * Math.Sin(2.0 * m)
                + (13.0 / 12.0 * e3 - 43.0 / 64.0 * e5) * Math.Sin(3.0 * m)
                + (103.0 / 96.0 * e4) * Math.Sin(4.0 * m)
                + (1097.0 / 960.0 * e5) * Math.Sin(5.0 * m));
            outT = t;
            //TODO: need to implement an iterative method for e>0.5
            var cv = Math.Cos(t);
            var sv = Math.Sin(t);
            var r = sm * (1.0 - e * e) / (1.0 + e * cv); //kepler#1
            return new Vector3D(cv * r, 0.0, sv * r);
        }

    }

    public struct OrbitBeltData
    {
        public double SemiMajorMin; //in meters, ring inner radius
        public double SemiMajorMax; //in meters, ring outer radius
        public double Thickness; //in meters, at the center
        public double AscendingNode; //longitude of ascending node, in radians
        public double Inclination; //in radians
        public double PeriapsisArg; //argument of periapsis, in radians
        public double PeriapsisOffset; //orbital offset from periapsis at t=0, in radians
        public double Period; //time to complete an orbit, in seconds, computed from parameters
        public Quaternion Orientation; //computed from above orbital parameters

        public void Random(ref Rand rnd, float semiMajorMin, float semiMajorMax)
        {
            //orbit semi major axis, eccentricity
            //mercury:    57,909,050 km,  0.205630
            //earth:     149,598,261 km,  0.01671123
            //jupiter:   778,547,200 km,  0.048775
            //neptune: 4,498,542,600 km,  0.00867797
            SemiMajorMin = semiMajorMin;
            SemiMajorMax = semiMajorMax;
            Thickness = rnd.NextFloat(0.01f, 0.7f) * (semiMajorMax - semiMajorMin);
            AscendingNode = rnd.NextFloat() * FloatUtil.TwoPi; //orbits in all directions xD
            Inclination = rnd.NextSignedUnitFloat() * 0.1f;//FloatUtil.TwoPi;
            PeriapsisArg = rnd.NextFloat() * FloatUtil.TwoPi;
            PeriapsisOffset = rnd.NextFloat() * FloatUtil.TwoPi;
        }
        public void ComputeOrientation()
        {
            var ascendingNode = new Vector3((float)Math.Cos(AscendingNode), 0.0f, (float)Math.Sin(AscendingNode));
            var inclinedOrientation = Quaternion.CreateFromAxisAngle(ascendingNode, (float)Inclination);
            var rotatedOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)PeriapsisArg);
            Orientation = Quaternion.Multiply(inclinedOrientation, rotatedOrientation);
        }
        public void ComputePeriod(double parentMass)
        {
            //float solarMass = 1.9855e30f; //kg (for sun)
            var G = 6.67384e-11; //m^3.kg^-1.s^-2
            var semiMajor = ((double)(SemiMajorMin + SemiMajorMax)) * 0.5;
            var semiMajor3 = semiMajor * semiMajor * semiMajor;
            Period = (float)(2.0 * Math.PI * Math.Sqrt(semiMajor3 / (parentMass * G)));
        }

    }

}
