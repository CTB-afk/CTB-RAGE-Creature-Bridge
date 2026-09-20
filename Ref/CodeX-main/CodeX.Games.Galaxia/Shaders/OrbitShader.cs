using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Shaders;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Numerics;
using Buffer = SharpDX.Direct3D11.Buffer;

namespace CodeX.Games.Galaxia.Shaders
{
    public class OrbitShader : Shader
    {
        private ShaderCodeVS OrbitVS = GalaxiaShaders.GetCode<ShaderCodeVS>("OrbitVS");
        private ShaderCodePS OrbitPS = GalaxiaShaders.GetCode<ShaderCodePS>("OrbitPS");

        private OrbitShaderVars Vars = new OrbitShaderVars();

        private ShaderPass OrbitPass;
        private ShaderTechnique MainTechnique;

        private int LineCount = 127;
        private Buffer IndexBuffer;


        public OrbitShader()
        {
            Name = "OrbitShader";
            Order = 0;

            OrbitVS.InitVars(Vars);
            OrbitPS.InitVars(Vars);

            OrbitPass = new ShaderPass(OrbitVS, OrbitPS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(OrbitPass);
            Techniques[MainTechnique.Name] = MainTechnique;

            AllCode = new ShaderCode[]
            {
                OrbitVS,
                OrbitPS,
            };
            VarBuffers[Vars.Name] = Vars;

        }

        public override Shader Create()
        {
            return new OrbitShader();
        }


        public override void Load(Device d)
        {
            base.Load(d);

            var indCount = LineCount * 6;
            var indices = new ushort[indCount];
            for (var l = 0; l < LineCount; l++)
            {
                int ll = l * 2;
                int ii = l * 6;
                indices[ii] = (ushort)ll;
                indices[ii + 1] = (ushort)(ll + 1);
                indices[ii + 2] = (ushort)(ll + 2);
                indices[ii + 3] = (ushort)(ll + 2);
                indices[ii + 4] = (ushort)(ll + 1);
                indices[ii + 5] = (ushort)(ll + 3);
            }
            IndexBuffer = Buffer.Create(d, BindFlags.IndexBuffer, indices);

        }
        public override void Unload()
        {
            base.Unload();

            IndexBuffer?.Dispose();
            IndexBuffer = null;
        }


        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            if (view.Projections.Count <= inst.Inst.Projection) return false;
            var proj = view.Projections[inst.Inst.Projection];

            var orbit = inst.Inst.EntityRef as Orbit;
            if (orbit == null) return true;
            var parent = orbit.OrbitParent;
            if (parent == null) return true;

            var ppos = parent.Position64;//this is naughty! should be in RenderThreadSync
            var orientation = orbit.Orientation;//also naughty
            var t = orbit.CurrentT; //baaad

            var belt = orbit.IsBelt;
            var semiMajor = orbit.Data.SemiMajor;// * UnitsPerMeter;
            var e = orbit.Data.Eccentricity;
            var refpos = new Vector4(0, 0, 0, 1);
            var campos = proj.Params.Position64 - ppos;
            var colour = new ColourF(0.06f, 0.06f, 0.1f, 0.2f);
            var indCount = LineCount * 6;

            if (belt)
            {
                semiMajor = (orbit.BeltData.SemiMajorMin + orbit.BeltData.SemiMajorMax) * 0.5;
                e = 0.0f;
                colour = new ColourF(0.05f, 0.03f, 0.03f, 0.1f);
            }
            else
            {
                //TODO: any way to push more verts towards the camera..?
                var ct = Math.Cos(t);
                var st = Math.Sin(t);
                var r = semiMajor * (1.0 - e * e) / (1.0 + e * ct); //hi kepler
                var o = new Vector3D(ct * r, 0.0, st * r);
                var refPosD = orientation.Multiply(o);
                refpos = new Vector4(refPosD.ToVector3(), 0);
                campos = campos - new Vector3L(refPosD);
            }
            var camposf = new Vector4(campos.ToVector3(), 0);


            Vars.ViewProj.Set(ref proj.Params.ViewProjMatrix);
            Vars.CameraPosition.Set(ref camposf);
            Vars.ReferencePosition.Set(ref refpos);
            Vars.Orientation.Set(ref orientation);
            Vars.LineCount.Set((float)LineCount);
            Vars.CurrentT.Set((float)t);
            Vars.Eccentricity.Set((float)e);
            Vars.SemiMajor.Set((float)semiMajor);
            Vars.OrbitColour.Set(ref colour);

            SetCurrentPass(context, OrbitPass);
            context.InputAssembler.InputLayout = null;
            context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;
            context.InputAssembler.PrimitiveTopology = SharpDX.Direct3D.PrimitiveTopology.TriangleList;
            context.InputAssembler.SetVertexBuffers(0);
            context.InputAssembler.SetIndexBuffer(IndexBuffer, SharpDX.DXGI.Format.R16_UInt, 0);
            context.DrawIndexed(indCount, 0, 0);

            //return base.Render(context, view, ref inst);
            return true;
        }


    }
    public class OrbitShaderVars : ShaderVarBuffer
    {
        /*
        row_major float4x4 ViewProj;
        float4 CameraPosition;
        float4 ReferencePosition;
        float4 Orientation;
        float LineCount;
        float CurrentT;
        float Eccentricity;
        float SemiMajor;
        float4 OrbitColour;
        */
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar CameraPosition = new ShaderVar(ShaderVarType.Float4, "CameraPosition");
        public ShaderVar ReferencePosition = new ShaderVar(ShaderVarType.Float4, "ReferencePosition");
        public ShaderVar Orientation = new ShaderVar(ShaderVarType.Float4, "Orientation");
        public ShaderVar LineCount = new ShaderVar(ShaderVarType.Float, "LineCount");
        public ShaderVar CurrentT = new ShaderVar(ShaderVarType.Float, "CurrentT");
        public ShaderVar Eccentricity = new ShaderVar(ShaderVarType.Float, "Eccentricity");
        public ShaderVar SemiMajor = new ShaderVar(ShaderVarType.Float, "SemiMajor");
        public ShaderVar OrbitColour = new ShaderVar(ShaderVarType.Float4, "OrbitColour");

        public OrbitShaderVars()
        {
            Name = "OrbitVars";
            Init(true,
                ViewProj,
                CameraPosition,
                ReferencePosition,
                Orientation,
                LineCount,
                CurrentT,
                Eccentricity,
                SemiMajor,
                OrbitColour
                );
        }
    }




    public class OrbitPiece : Piece
    {

        public static Mesh QuadMesh;
        public static Piece Piece;

        static OrbitPiece()
        {
            QuadMesh = Shape.CreateQuad();//this is just a placeholder, OrbitShader renders its own meshes etc.
            QuadMesh.Shader = GalaxiaShaders.Get<OrbitShader>();
            QuadMesh.SetShaderBucket(ShaderBucket.Galactic3);


            Piece = new OrbitPiece();
        }

        public OrbitPiece() : base(QuadMesh, 1e30f)
        { }

    }

}
