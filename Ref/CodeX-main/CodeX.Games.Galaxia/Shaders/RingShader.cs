using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Games.Galaxia.Shaders
{
    public class RingShader : Shader
    {
        private ShaderCodeVS PassVS = GalaxiaShaders.GetCode<ShaderCodeVS>("RingPassVS");
        private ShaderCodePS PassPS = GalaxiaShaders.GetCode<ShaderCodePS>("RingPassPS");

        private RingShaderVars Vars = new RingShaderVars();

        private ShaderPass MainPass;
        private ShaderTechnique MainTechnique;

        private ShaderTexture NoiseTexture1 = new ShaderTexture("NoiseTexture1");
        private ShaderTexture NoiseTexture2 = new ShaderTexture("NoiseTexture2");
        private ShaderTexture NoiseTexture3 = new ShaderTexture("NoiseTexture3");
        public ShaderTexture RingShadows = new ShaderTexture("RingShadows");

        public GpuCBuffer<RingShadowCaster> RingShadowsBuf;
        public int RingShadowsCountMax = 32;

        public RingShader()
        {
            Name = "RingShader";
            Order = 1;

            PassPS.InitTextures(NoiseTexture1, NoiseTexture2, NoiseTexture3, RingShadows);

            PassVS.InitVars(Vars);
            PassPS.InitVars(Vars);

            MainPass = new ShaderPass(PassVS, PassPS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(MainPass);
            Techniques[MainTechnique.Name] = MainTechnique;

            AllCode = new ShaderCode[]
            {
                PassVS,
                PassPS,
            };
            VarBuffers[Vars.Name] = Vars;
        }

        public override Shader Create()
        {
            return new RingShader();
        }

        public override void Init(Renderer renderer)
        {
            base.Init(renderer);
            DataSize += RingShadowsCountMax * System.Runtime.InteropServices.Marshal.SizeOf<RingShadowCaster>();
        }
        public override void Load(Device d)
        {
            base.Load(d);
            RingShadowsBuf?.Dispose();
            RingShadowsBuf = new GpuCBuffer<RingShadowCaster>(d, RingShadowsCountMax);
        }
        public override void Unload()
        {
            base.Unload();
            RingShadowsBuf?.Dispose();
            RingShadowsBuf = null;
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            var ent = inst.Inst.EntityRef;
            var camrel = inst.Inst.WorldMatrix.Translation;

            var ntex1 = inst.Mesh.GetTexture(0);
            if (NoiseTexture1.Update(ntex1) == ShaderTextureStatus.NotLoaded) return false;//is this ok?
            var ntex2 = inst.Mesh.GetTexture(1);
            if (NoiseTexture2.Update(ntex2) == ShaderTextureStatus.NotLoaded) return false;
            var ntex3 = inst.Mesh.GetTexture(2);
            if (NoiseTexture3.Update(ntex3) == ShaderTextureStatus.NotLoaded) return false;

            if (ent is PlanetRing ring)
            {

                RenderRingPass(context, camrel, proj, ring, 0, 0);

            }


            return true;
        }


        public void RenderRingPass(DeviceContext context, Vector3 camrel, RenderableSceneViewProjection proj, PlanetRing ring, uint pass, uint planetid)
        {
            if (ring == null) return;
            var orbit = ring.Orbit;
            if (orbit == null) return;
            var od = orbit.BeltData;
            var rd = ring.Data;
            if (ring.LightSources == null) return;
            if (ring.ShadowCasters == null) return;


            var segmentCount = 50u;
            var vertexCount = segmentCount * 2 + 2;
            var triCount = vertexCount - 2;
            var innerRad = (float)od.SemiMajorMin;
            var outerRad = (float)od.SemiMajorMax;
            var outerVertRad = outerRad / MathF.Cos(MathF.PI / segmentCount);
            var vertRadSegCountT = new Vector4(innerRad, outerVertRad, segmentCount, 0.0f);//todo: rings timing
            var ringNormal = new Vector4(ring.Orientation.Multiply(Vector3.UnitY), 0.0f);
            var ringRadDens = new Vector4(innerRad, outerRad, rd.Density, rd.Thickness);
            var ringNoise = new Vector4(1.0f, 1.0f, rd.NoiseAmt, rd.NoiseScale);//radial density multiplier, radial noise scale, add noise amount, add noise scale
            //var ringNoise = new Vector4(rd.NoiseRad, rd.NoiseRadScale, rd.NoiseAmt, rd.NoiseScale);//radial density multiplier, radial noise scale, add noise amount, add noise scale
            var camPosCullSize = Vector4.Zero;
            var ringPos = new Vector4(camrel, 1.0f);
            var ringOri = ring.Orientation.ToVector4();

            var lights = ring.LightSources;
            var lightCount = (uint)lights.Length;
            var lightDirsSS = Matrix4x4.Identity;
            var lightColours = Matrix4x4.Identity;
            for (var i = 0; i < lightCount; i++)
            {
                var light = lights[i];
                switch (i)
                {
                    case 0:
                        lightDirsSS.Row1(new Vector4(light.DirectionSS, 0));
                        lightColours.Row1(light.Colour);
                        break;
                    case 1:
                        lightDirsSS.Row2(new Vector4(light.DirectionSS, 0));
                        lightColours.Row2(light.Colour);
                        break;
                    case 2:
                        lightDirsSS.Row3(new Vector4(light.DirectionSS, 0));
                        lightColours.Row3(light.Colour);
                        break;
                    case 3:
                        lightDirsSS.Row4(new Vector4(light.DirectionSS, 0));
                        lightColours.Row4(light.Colour);
                        break;
                }
            }

            var shadows = ring.ShadowCasters;
            var shadowCount = (uint)Math.Min(shadows.Length, RingShadowsCountMax);
            RingShadowsBuf.Clear();
            for (var i = 0; i < shadowCount; i++)
            {
                var shadow = shadows[i];
                var caster = shadow.Caster;
                caster.Position = (shadow.Planet.Position64 - proj.Params.Position64).ToVector3();
                RingShadowsBuf.Add(caster);
            }
            RingShadowsBuf.Update(context);
            RingShadows.Update(RingShadowsBuf.SRV);

            ////for ring interior
            //var boxPos = new Vector3L(camPos.x, 0, camPos.z);
            //var boxRel = boxPos.RelativeTo(camPos, 1.0f);
            var boxPosSize = Vector4.Zero;// new Vector4(boxRel, boxSize);
            var boxPosRS = Vector4.Zero;// new Vector4(boxPos.RelativeTo(V3H(), mpu), boxSizeM);
            var camPosRS = Vector4.Zero;// new Vector4(camPos.RelativeTo(V3H(), mpu), 0.0f);


            Vars.ViewProj.Set(ref proj.Params.ViewProjMatrix);
            Vars.RingPosition.Set(ref ringPos);
            Vars.RingOrientation.Set(ref ringOri);
            Vars.RingVertRadSegCountT.Set(ref vertRadSegCountT);
            Vars.RingNormal.Set(ref ringNormal);
            Vars.RingColour.Set(ref rd.DustColour);
            Vars.RingRadiiDensity.Set(ref ringRadDens);
            Vars.RingNoise.Set(ref ringNoise);
            Vars.RingNoiseCoord1.Set(ref rd.NoiseCoord1);
            Vars.RingNoiseCoord2.Set(ref rd.NoiseCoord2);
            Vars.RingNoiseCoord3.Set(ref rd.NoiseCoord3);
            Vars.RingNoiseCoord4.Set(ref rd.NoiseCoord4);
            Vars.RingCamPosCullSize.Set(ref camPosCullSize);
            Vars.RingInteriorBoxPos.Set(ref boxPosSize);
            Vars.RingInteriorBoxPosRS.Set(ref boxPosRS);
            Vars.RingInteriorCamPosRS.Set(ref camPosRS);
            Vars.RingRenderPass.Set(pass);
            Vars.RingPlanetID.Set(planetid);
            Vars.RingShadowCount.Set(shadowCount);
            Vars.LightCount.Set(lightCount);
            Vars.LightDirections.Set(ref lightDirsSS);
            Vars.LightColours.Set(ref lightColours);


            SetCurrentPass(context, MainPass);
            context.InputAssembler.InputLayout = null;
            context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
            context.InputAssembler.PrimitiveTopology = SharpDX.Direct3D.PrimitiveTopology.TriangleStrip;
            context.InputAssembler.SetVertexBuffers(0);
            context.InputAssembler.SetIndexBuffer(null, SharpDX.DXGI.Format.R16_UInt, 0);
            context.Draw((int)vertexCount, 0);


        }



    }
    public class RingShaderVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 ViewProj;
        float4 RingPosition; //camera-relative
        float4 RingOrientation; //in the star space
        float4 RingVertRadSegCountT; //inner vert rad, outer vert rad, seg count, current T (0-2pi)
        float4 RingNormal;
        float4 RingColour; //primary scattering colour
        float4 RingRadiiDensity; //actual inner rad, actual outer rad, density, thickness
        float4 RingNoise; //radial density multiplier, radial noise scale, add noise amount, add noise scale
        float4 RingNoiseCoord1; //primary density coords
        float4 RingNoiseCoord2; //colour coords
        float4 RingNoiseCoord3; //secondary density coords
        float4 RingNoiseCoord4;//high detail density coords
        float4 RingCamPosCullSize; //camera position in ring space (if in the ring space!), and ring interior box size in w
        float4 RingInteriorBoxPos; //camera-relative, box size in W
        float4 RingInteriorBoxPosRS; //box center in ring space, in meters, box size in w
        float4 RingInteriorCamPosRS; //camera position in ring space, in meters (should be same as box pos RS except for Y)
        uint RingRenderPass; //0 for first pass, 1 for second (front) pass
        uint RingPlanetID; //the planet ID for the second pass.
        uint RingShadowCount;
        uint LightCount;
        float4 LightDirections[4];
        float4 LightColours[4];
        */
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar RingPosition = new ShaderVar(ShaderVarType.Float4, "RingPosition");
        public ShaderVar RingOrientation = new ShaderVar(ShaderVarType.Float4, "RingOrientation");
        public ShaderVar RingVertRadSegCountT = new ShaderVar(ShaderVarType.Float4, "RingVertRadSegCountT");
        public ShaderVar RingNormal = new ShaderVar(ShaderVarType.Float4, "RingNormal");
        public ShaderVar RingColour = new ShaderVar(ShaderVarType.Float4, "RingColour");
        public ShaderVar RingRadiiDensity = new ShaderVar(ShaderVarType.Float4, "RingRadiiDensity");
        public ShaderVar RingNoise = new ShaderVar(ShaderVarType.Float4, "RingNoise");
        public ShaderVar RingNoiseCoord1 = new ShaderVar(ShaderVarType.Float4, "RingNoiseCoord1");
        public ShaderVar RingNoiseCoord2 = new ShaderVar(ShaderVarType.Float4, "RingNoiseCoord2");
        public ShaderVar RingNoiseCoord3 = new ShaderVar(ShaderVarType.Float4, "RingNoiseCoord3");
        public ShaderVar RingNoiseCoord4 = new ShaderVar(ShaderVarType.Float4, "RingNoiseCoord4");
        public ShaderVar RingCamPosCullSize = new ShaderVar(ShaderVarType.Float4, "RingCamPosCullSize");
        public ShaderVar RingInteriorBoxPos = new ShaderVar(ShaderVarType.Float4, "RingInteriorBoxPos");
        public ShaderVar RingInteriorBoxPosRS = new ShaderVar(ShaderVarType.Float4, "RingInteriorBoxPosRS");
        public ShaderVar RingInteriorCamPosRS = new ShaderVar(ShaderVarType.Float4, "RingInteriorCamPosRS");
        public ShaderVar RingRenderPass = new ShaderVar(ShaderVarType.UInt, "RingRenderPass");
        public ShaderVar RingPlanetID = new ShaderVar(ShaderVarType.UInt, "RingPlanetID");
        public ShaderVar RingShadowCount = new ShaderVar(ShaderVarType.UInt, "RingShadowCount");
        public ShaderVar LightCount = new ShaderVar(ShaderVarType.UInt, "LightCount");
        public ShaderVar LightDirections = new ShaderVar(ShaderVarType.Float4, "LightDirections", 4);
        public ShaderVar LightColours = new ShaderVar(ShaderVarType.Float4, "LightColours", 4);

        public RingShaderVars()
        {
            Name = "RingVars";
            Init(true,
                ViewProj,
                RingPosition,
                RingOrientation,
                RingVertRadSegCountT,
                RingNormal,
                RingColour,
                RingRadiiDensity,
                RingNoise,
                RingNoiseCoord1,
                RingNoiseCoord2,
                RingNoiseCoord3,
                RingNoiseCoord4,
                RingCamPosCullSize,
                RingInteriorBoxPos,
                RingInteriorBoxPosRS,
                RingInteriorCamPosRS,
                RingRenderPass,
                RingPlanetID,
                RingShadowCount,
                LightCount,
                LightDirections,
                LightColours
                );
        }
    }

    public struct RingShadowCaster
    {
        public Vector3 Position;//camera relative
        public float InnerRadius;
        public Vector3 AtmosphereColour;
        public float OuterRadius;
    }


    public class RingAtmospherePostPass : AtmospherePostPass
    {
        public PlanetRing Ring;
        public Shader Shader;

        public RingAtmospherePostPass(PlanetRing ring)
        {
            Ring = ring;
            Shader = GalaxiaShaders.Get<RingShader>();
        }

        public override void Render(DeviceContext context, Renderer renderer, RenderableSceneView view, RenderableSceneViewProjection proj, Atmosphere atmo, Entity ent)
        {
            //render a second pass of this ring after the given atmosphere.
            //TODO: check if this ring is actually in front of the atmosphere, second pass only needed when it is
            //TODO: use a scissor rect for this, focused on the current planet!

            var planet = ent as Planet;
            if (planet == null) return;

            var cache = renderer.RenderableCache;
            var rshader = cache.GetRenderableShader(Shader)?.Shader as RingShader;
            if (rshader == null) return;
            //var rpiece = cache.GetRenderablePiece(Ring.Piece);

            var ringpos = Ring.Position64;//really need to synchronise this to avoid artifacts
            var camrel = (ringpos - proj.Params.Position64).ToVector3();

            var planetid = 0u;
            if (Ring.ShadowCasters != null)
            {
                for (var i = 0; i < Ring.ShadowCasters.Length; i++)
                {
                    if (Ring.ShadowCasters[i].Planet == planet)
                    {
                        planetid = (uint)i;
                        break;
                    }
                }
            }

            rshader.RenderRingPass(context, camrel, proj, Ring, 1, planetid);

        }
    }


    public class RingPiece : Piece
    {
        public static RingPiece Piece;
        public static Texture NoiseTexture1;//one channel, high frequency tiled noise
        public static Texture NoiseTexture2;//rgba, medium frequency tiled noise
        public static Mesh RingMesh;//this is just a placeholder

        static RingPiece()
        {
            NoiseTexture1 = StarPiece.NoiseTexture1;
            NoiseTexture2 = StarPiece.NoiseTexture2;

            RingMesh = Shape.CreateQuad();//this is just a placeholder, StarShader renders its own meshes etc.
            RingMesh.Shader = GalaxiaShaders.Get<RingShader>();
            RingMesh.SetShaderBucket(ShaderBucket.Galactic3);
            RingMesh.Textures = new[] { NoiseTexture1, NoiseTexture2, NoiseEx.Perm };

            Piece = new RingPiece();
        }

        public RingPiece() : base(1e30f, RingMesh)
        { }

    }

}
