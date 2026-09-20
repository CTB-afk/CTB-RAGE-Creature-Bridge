using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Atmosphere : Model
    {
        public AtmosphereParams Params;
        public AtmosphereLightSource[] LightSources;
        public AtmosphereShadowSphere[] ShadowSpheres;
        public AtmosphereShadowRing[] ShadowRings;
        public AtmospherePostPass[] PostPasses;

        private Mesh QuadMesh = Shape.CreateQuad(true, true, 1);


        public Atmosphere()
        {
            var mesh = QuadMesh;
            mesh.SetCoreShader<AtmosphereShader>(ShaderBucket.Atmosphere);
            Meshes = new[] { mesh };
            Name = "Atmosphere";
        }


        public static Atmosphere CreateEarthLike(float innerRad, float outerRad)
        {
            var a = new Atmosphere();
            a.Params.AtmosphereInnerRad = innerRad;// 5000000.0f;
            a.Params.AtmosphereOuterRad = outerRad;// 5100000.0f;
            a.Params.AtmosphereBrightness = 4.0f;
            a.Params.AtmosphereOpacity = 1.0f;// rnd.NextFloat(0.98f, 1.02f);
            a.Params.AtmosphereColour = new Vector4(5.602f, 9.478f, 19.646f, 1.0f); //Earth atmosphere
            a.Params.AtmosphereK.X = 8.0f;// rnd.NextFloat(3.0f, 5.0f); //inverse rayleigh scattering depth constant
            a.Params.AtmosphereK.Y = 7.0f;// rnd.NextFloat(d.AtmosphereK.X, 15.0f);//inverse mie scattering depth constant
            a.Params.AtmosphereK.Z = 0.0f;// rnd.NextFloat(3.0f, 5.0f); //scattering depth constants for futher atmosphere layers
            a.Params.AtmosphereK.W = 0.0f;// rnd.NextFloat(d.AtmosphereK.Z, 15.0f);
            a.Params.AtmosphereG = new Vector4(-0.95f); //rnd.NextFloat(-0.97f, -0.93f)); //mie scattering G value(s)
            a.Params.AtmosphereKEStar = new Vector4(2.0f / a.Params.AtmosphereK.X, 2.0f / a.Params.AtmosphereK.Y, 0.0f, 0.0f); // star radius scattering amount

            var ldir = new Vector4(-Vector3.Normalize(new Vector3(0.9f, 0.7f, -1.0f)), 0.0f);
            a.LightSources = new[]
            {
                new AtmosphereLightSource()
                {
                    Direction = ldir,
                    Colour = new Vector4(3.0f, 3.0f, 3.0f, 1)
                },
                new AtmosphereLightSource()
                {
                    Direction = -ldir,
                    Colour = new Vector4(0.004f, 0.004f, 0.004f, 1)
                }
            };
            
            return a;
        }


        public Vector3 GetAttenuatedLight(in Vector3L pos64, in Vector3 lightcolour, in Vector3 lightdir)
        {
            var p = pos64.ToVector3() * 0.0001f;
            return GetAttenuatedLight(p, lightcolour, lightdir);
        }
        public Vector3 GetAttenuatedLight(in Vector3 pos, in Vector3 lightcolour, in Vector3 lightdir)
        {
            var irad = Params.AtmosphereInnerRad;
            var orad = Params.AtmosphereOuterRad;
            var lray = new Ray(pos, lightdir);
            var isph = new BoundingSphere(Vector3.Zero, irad * 0.98f);
            var osph = new BoundingSphere(Vector3.Zero, orad);
            if (lray.Intersects(ref isph))
            {
                return Vector3.Zero;
            }
            if (lray.Intersects(ref osph, out Vector3 p) == false)
            {
                return lightcolour;
            }
            var adepth = (orad - irad);
            var aradsq = orad * orad;
            var ascale = 2.0f / adepth;
            var lightRayLength = SphereFarIntersection(p, lightdir, Vector3.Dot(p, p), aradsq);
            var invWavelength = Params.AtmosphereColour.XYZ();// .rgb;// {5.602, 9.478, 19.646};
            var kr0 = Params.AtmosphereK.X; // 4.0;
            var km0 = Params.AtmosphereK.Y; // 10.0;
            var kr4PI = (1.0f / kr0) * 4.0f * 0.031415f;
            var km4PI = (1.0f / km0) * 4.0f * 0.031415f;// 0.0188;
            var rdepth = AtmosphereOpticalDepth(p, lightdir, lightRayLength, kr0, irad, orad) * ascale * kr4PI;
            var mdepth = AtmosphereOpticalDepth(p, lightdir, lightRayLength, km0, irad, orad) * ascale * km4PI;
            var attenuation = ((invWavelength * -rdepth) - new Vector3(mdepth)).Exp().Abs() * 1.0f;
            //var intensity = Params.AtmosphereBrightness / orad;
            return lightcolour * attenuation.Min(1.0f);
        }
        private float AtmosphereOpticalDepth(in Vector3 start, in Vector3 dir, float raylength, float k0, float r1, float r2)
        {
            //parabola approximation of optical depth :) use simpson's rule for more accuracy...
            //float r1 = Planet.AtmosphereInnerRad;
            //float r2 = Planet.AtmosphereOuterRad;
            Vector3 p0 = start;
            Vector3 p1 = start + dir * raylength*0.5f;
            Vector3 p2 = start + dir * raylength;
	        float y0 = AtmosphereDensityEval(p0, r1, r2, k0);
	        float y1 = AtmosphereDensityEval(p1, r1, r2, k0);
	        float y2 = AtmosphereDensityEval(p2, r1, r2, k0);
	        return (2.0f*raylength / 3.0f)*(y0 + 4.0f*y1 + y2);
        }
        private float AtmosphereDensityEval(in Vector3 p, float r1, float r2, float k0)
        {
	        float d = r2 - r1;
	        float rp = p.Length();
	        float h = FloatUtil.Saturate((rp - r1) / d);
	        return MathF.Exp(-k0 * h);
        }
        private float SphereFarIntersection(in Vector3 v3Pos, in Vector3 v3Ray, float fDistance2, float fRadius2)
	    {
		    // Returns the far intersection point of a line and a sphere
		    float B = 2.0f * Vector3.Dot(v3Pos, v3Ray);
		    float C = fDistance2 - fRadius2;
		    float fDet = Math.Max(0.0f, B*B - 4.0f * C);
		    return 0.5f * (-B + MathF.Sqrt(fDet));
	    }

    }

    public struct AtmosphereParams
    {
        public float AtmosphereInnerRad; //in meters
        public float AtmosphereOuterRad; //in meters
        public float AtmosphereBrightness; //atmosphere multiplier
        public float AtmosphereOpacity; //atmosphere blending
        public Vector4 AtmosphereColour; //base scattering colour
        public Vector4 AtmosphereK;
        public Vector4 AtmosphereG;
        public Vector4 AtmosphereKEStar;
    }

    public struct AtmosphereLightSource
    {
        public Vector4 Direction;//in planet space
        public Vector4 Colour;
    }
    public struct AtmosphereShadowSphere
    {
        public Vector3 CameraRel; //relative to the camera
        public float InnerRadius;
        public Vector3 Position; //relative to the planet
        public float OuterRadius;
        public Vector4 AtmosphereColour;
    }
    public struct AtmosphereShadowRing
    {
        public Vector3 CameraRel; //ring center relative to the camera
        public float InnerRad; // the actual ring inner rad
        public float OuterRad; //the actual ring outer rad
        public float CurrentT; //should wrap 0-2pi
        public float Thickness;
        public float Density; //0..1
        //public float NoiseRad; //radial noise density multiplier
        //public float NoiseRadScale; //scale of the radial noise
        //public float NoiseAmt; //add noise to the final result
        //public float NoiseScale; //mscale of fine detail noise
        public Vector4 NoiseCoord1; //primary ring noise coord, xy inner, zw outer
        public Vector3 Normal; //in star space
        public float Pad1;
    }

}
