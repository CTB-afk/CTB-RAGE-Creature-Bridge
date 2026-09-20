using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.Galaxia.Core;
using CodeX.Games.Galaxia.Spaces;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Numerics;
using Buffer = SharpDX.Direct3D11.Buffer;

namespace CodeX.Games.Galaxia.Shaders
{
    public class ImpostorShader : Shader
    {
        public int TextureSize = 1024;//size of each impostor texture array slice
        public int TextureArraySize = 16;//allows for extra textures to be allocated as needed, only 6 should be used at startup
        public int ImpostorMinSize = 8;//smallest impostor size
        public int ImpostorMaxSize = 256;//biggest impostor size
        public int ImpostorCacheSize = 262144;//max number of impostors that it's possible to have cached
        public int MaxVertices = 10000;//max number of impostors to render at once
        public float DistanceThreshold = 0.1f;//relative to current distance
        public float DirectionThreshold = 0.02f;//max dot product between cached direction and current direction
        public float RotationThreshold = 0.1f;//max dot product between cached orientation and current orientation (in case object is rotating)

        public List<List<ImpostorTexture>> ImpostorTextures;//allow for multiple textures per impostor size
        public List<ImpostorTexture> AllImpostorTextures;//flattened list of above
        public RenderableMesh ClearQuad;//quad used to clear regions of the impostor texture
        public GpuTextureArray Texture;//main impostors texture array
        public ImpostorVertex[] Vertices;//one vertex per impostor, sent to GPU
        public VertexLayout VertexLayout;//vertex layout of ImpostorVertex
        public Buffer VertexBuffer;//device vertex buffer, updated each frame
        private int VertexCount = 0;

        private ImpostorTexture CurrentTexture;//temporary to avoid setting render targets multiple times
        private bool DebugClear = false;//puts random colours into each impostor background, for debug purposes

        private ShaderCodeVS ClearVS = GalaxiaShaders.GetCode<ShaderCodeVS>("ImpostorsClearVS");
        private ShaderCodePS ClearPS = GalaxiaShaders.GetCode<ShaderCodePS>("ImpostorsClearPS");
        private ShaderCodeVS FinalVS = GalaxiaShaders.GetCode<ShaderCodeVS>("ImpostorsFinalVS");
        private ShaderCodeGS FinalGS = GalaxiaShaders.GetCode<ShaderCodeGS>("ImpostorsFinalGS");
        private ShaderCodePS FinalPS = GalaxiaShaders.GetCode<ShaderCodePS>("ImpostorsFinalPS");
        private ShaderPass ClearPass;
        private ShaderPass FinalPass;
        private ShaderTechnique MainTechnique;
        private ShaderTexture ImpostorTextureInput = new ShaderTexture("ImpostorTexture");
        private ShaderTexture RevealTextureInput = new ShaderTexture("RevealTexture");
        private ImpostorShaderClearVars ClearVars = new ImpostorShaderClearVars();
        private ImpostorShaderFinalVars FinalVars = new ImpostorShaderFinalVars();

        private GalaxyShader GalaxyShader = GalaxiaShaders.Get<GalaxyShader>();




        public ImpostorShader()
        {
            Name = "ImpostorShader";
            Order = 0;

            ClearPS.InitVars(ClearVars);
            FinalGS.InitVars(FinalVars);
            FinalPS.InitVars(FinalVars);
            FinalPS.InitTextures(ImpostorTextureInput, RevealTextureInput);

            ClearPass = new ShaderPass(ClearVS, ClearPS);
            FinalPass = new ShaderPass(FinalVS, FinalGS, FinalPS);
            MainTechnique = new ShaderTechnique("MainTechnique");
            MainTechnique.Init(ClearPass, FinalPass);
            Techniques[MainTechnique.Name] = MainTechnique;

            AllCode = new ShaderCode[]
            {
                ClearVS,
                ClearPS,
                FinalVS,
                FinalGS,
                FinalPS,
            };
            VarBuffers[ClearVars.Name] = ClearVars;
            VarBuffers[FinalVars.Name] = FinalVars;

        }

        public override Shader Create()
        {
            return new ImpostorShader();
        }


        public override void Init(Renderer renderer)
        {
            base.Init(renderer);
            var size = DataSize;

            size += GpuTextureArray.EstimateVramUsage(TextureSize, TextureSize, TextureArraySize, SharpDX.DXGI.Format.R16G16B16A16_Float);

            ImpostorTextures = new List<List<ImpostorTexture>>();
            AllImpostorTextures = new List<ImpostorTexture>();
            Vertices = new ImpostorVertex[MaxVertices];
            VertexLayout = new VertexLayout(0x4444, 0x5550);//PTTT, all float4, to match ImpostorVertex
            ClearQuad = renderer.RenderShapes.FullscreenQuad;

            var isize = ImpostorMinSize;
            while (isize <= ImpostorMaxSize)
            {
                AddTexture(isize);
                isize *= 2;
            }

            DataSize = size;
        }
        public override void Load(Device d)
        {
            base.Load(d);

            Texture = new GpuTextureArray(d, TextureSize, TextureSize, TextureArraySize, SharpDX.DXGI.Format.R16G16B16A16_Float);

            VertexBuffer = new Buffer(d, MaxVertices * 64, ResourceUsage.Dynamic, BindFlags.VertexBuffer, CpuAccessFlags.Write, ResourceOptionFlags.None, 0);
            
        }
        public override void Unload()
        {
            base.Unload();

            Texture?.Dispose();

            VertexBuffer?.Dispose();

        }



        public override bool Render(DeviceContext context, RenderableSceneView view, ref RenderableMeshInst inst)
        {
            Renderer.RenderableCache.GetRenderablePiece(GalaxyPiece.Piece);//don't let this fall out of the cache!

            //return base.Render(context, view, ref inst);
            var currentFrame = Renderer.CurrentFrame;
            var prevFrame = currentFrame - 1;
            var impe = inst.Inst.EntityRef as ImpostorEntity;
            var imps = impe?.RenderImpostors;
            if (imps == null) return true;

            VertexCount = 0;
            CurrentTexture = null;

            for (int i = 0; i < imps.Count; i++)
            {
                var impr = imps[i];
                var iref = impr.ItemRef;
                var seed = iref.Node.ItemSeeds[iref.Index];
                var size = impr.PixelSize;

                //find a space in a texture for this item, or use its existing slot
                var numBits = BitUtil.FindHighestBit((uint)size);
                var impostorSize = 2 << numBits;
                if (impostorSize < ImpostorMinSize) impostorSize = ImpostorMinSize;
                if (impostorSize > ImpostorMaxSize) impostorSize = ImpostorMaxSize;
                var textureIndex = BitUtil.FindHighestBit((uint)(impostorSize / ImpostorMinSize));
                var textureList = ImpostorTextures[textureIndex];
                var texture = (ImpostorTexture)null;
                var id = 0;
                var needsUpdate = true;;
                for (int t = 0; t < textureList.Count; t++)
                {
                    var tex = textureList[t];
                    if (tex.Impostors.TryGet(seed, out id))
                    {
                        texture = tex; //existing impostor found in this texture, use that
                        needsUpdate = false;
                        break;
                    }
                    else if (tex.Impostors.Count < tex.Impostors.Capacity)
                    {
                        texture = tex; //this texture isn't full yet, just add to it
                        id = tex.Impostors.Add(seed);
                        break;
                    }
                    else //take the last item in this texture, if it hasn't been used lately
                    {
                        ref var last = ref tex.ImpostorItems[tex.Impostors.Last];
                        if (last.LastUpdated < prevFrame)
                        {
                            texture = tex;
                            id = tex.Impostors.TakeOldest(seed);
                            break;
                        }
                    }
                }
                if (texture == null)
                {
                    texture = AddTexture(impostorSize);
                    if (texture != null)
                    {
                        id = texture.Impostors.Add(seed);
                    }
                }
                if (texture == null) continue;//out of textures! can only wait for something to become free..
                ref var item = ref texture.ImpostorItems[id];
                item.LastUpdated = currentFrame;
                item.Seed = seed;

                //find if an update is required and re-render the impostor contents if necessary
                if (needsUpdate == false)
                {
                    needsUpdate = (Math.Abs(1.0f - (impr.Distance / item.CachedDistance)) > DistanceThreshold) //distDelta
                        || (Math.Acos(Vector3.Dot(impr.Direction, item.CachedDirection)) > DirectionThreshold) //dirDelta 
                        || (Math.Acos(Quaternion.Dot(impr.Orientation, item.CachedOrientation)) > RotationThreshold); //rotDelta
                }
                item.Orientation = impr.Orientation;
                item.Direction = impr.Direction;
                item.Position = impr.Position;
                item.Distance = impr.Distance;
                item.Size = impr.Size;
                item.Fade = impr.Fade;
                if (needsUpdate)
                {
                    SetRenderTarget(context, texture, item.ViewportMinX, item.ViewportMinY, item.ViewportSize);
                    ClearArea(context);
                    UpdateArea(context, item, impr, texture);

                    //update item's cache fields
                    item.CachedOrientation = item.Orientation;
                    item.CachedDirection = item.Direction;
                    item.CachedDistance = item.Distance;
                    item.CachedPosition = item.Position;
                    item.CachedViewInv = Quaternion.Inverse(QuaternionExt.LookAtRH(Vector3.Zero, item.Position, impr.UpDirection));
                }


                //add this impostor to the final vertex list for rendering
                if (VertexCount >= MaxVertices) break;//just give up if hit max vertices
                ref var v = ref Vertices[VertexCount];
                var invTexSize = 1.0f / TextureSize;
                v.Position = new Vector4(item.Position, 0.0f);
                v.Texcoord.X = item.ViewportMinX * invTexSize;
                v.Texcoord.Y = item.ViewportMinY * invTexSize;
                v.Texcoord.Z = item.ViewportSize * invTexSize;
                v.Texcoord.W = item.ViewportSize * invTexSize;
                v.Data.X = item.Size;
                v.Data.Y = item.Fade;
                v.Data.Z = texture.TextureIndex;
                v.Data.W = item.Index;
                v.ViewInv = item.CachedViewInv;
                VertexCount++;
            }


            if (VertexCount == 0) return true;

            //update impostors vertex buffer
            var dataBox = context.MapSubresource(VertexBuffer, 0, MapMode.WriteDiscard, MapFlags.None);
            SharpDX.Utilities.Write(dataBox.DataPointer, Vertices, 0, VertexCount);
            context.UnmapSubresource(VertexBuffer, 0);



            //render final impostors using the vertex list
            //TODO: handle RevealTexture - how to get a reference to it here?
            Renderer.SetSceneColourRenderTarget(context, view); //revert to the view's render target for the final pass
            context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSPremultAlpha;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableWrite;

            var outScaOff = new Vector4(1, 1, 0, 0); 
            FinalVars.ViewProj.Set(ref inst.Inst.WorldViewProjMatrix);
            FinalVars.OutputScaleAndOffset.Set(ref outScaOff);
            FinalVars.UseRevealTexture.Set(0u);//TODO

            ImpostorTextureInput.Update(Texture.SRV, Renderer.RenderStates.SSClampLinear);

            SetCurrentPass(context, FinalPass);
            SetInputLayout(context, VertexLayout);
            context.InputAssembler.PrimitiveTopology = SharpDX.Direct3D.PrimitiveTopology.PointList;
            context.InputAssembler.SetVertexBuffers(0, new VertexBufferBinding(VertexBuffer, 64, 0));
            context.InputAssembler.SetIndexBuffer(null, SharpDX.DXGI.Format.R16_UInt, 0);
            context.Draw(VertexCount, 0);


            return true;
        }






        private ImpostorTexture AddTexture(int size)
        {
            if (AllImpostorTextures.Count >= TextureArraySize) return null;
            //throw runtime_error("ImpostorShader: Not enough textures in array!");
            var stride = TextureSize / size;
            var count = stride * stride;
            var textureIndex = BitUtil.FindHighestBit((uint)(size / ImpostorMinSize));
            if (textureIndex >= ImpostorTextures.Count)
            {
                ImpostorTextures.Add(new List<ImpostorTexture>());
                textureIndex = ImpostorTextures.Count - 1;
            }
            var textures = ImpostorTextures[textureIndex];
            var t = new ImpostorTexture(this, textures.Count, AllImpostorTextures.Count, TextureSize, size, count, stride);
            textures.Add(t);
            AllImpostorTextures.Add(t);
            return t;
        }

        private void SetRenderTarget(DeviceContext context, ImpostorTexture t, int x, int y, int size)
        {
            if (CurrentTexture != t)
            {
                var i = t.TextureIndex;
                CurrentTexture = t;

                context.OutputMerger.SetRenderTargets(null, Texture.RTVs[i]);
            }

            var viewport = new Viewport(x, y, size, size, 0.0f, 1.0f);

            context.Rasterizer.SetViewport(viewport);

        }

        private void ClearArea(DeviceContext context)
        {
            context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
            context.OutputMerger.BlendState = Renderer.RenderStates.BSDisabled;
            context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableAll;
            
            var colour = Vector4.Zero;
            if (DebugClear)
            {
                var rnd = new Rand(Renderer.CurrentFrame);
                var max = 0.01f;
                colour = rnd.NextColourF(new ColourF(0, 0, 0, 1), new ColourF(max, max, max, 1)).ToVector4();
            }

            ClearVars.ClearColour.Set(ref colour);

            SetCurrentPass(context, ClearPass);
            SetInputLayout(context, ClearQuad.VertexLayout);
            ClearQuad.Render(context);

        }

        private void UpdateArea(DeviceContext context, in ImpostorItem item, in ImpostorItemRef iref, ImpostorTexture t)
        {
            //update the contents of this impostor
            switch (item.Seed.SpaceType)
            {
                case SpaceType.Galaxy:
                    RenderGalaxyImpostor(context, item, iref, t);
                    break;;
            }
        }

        private void RenderGalaxyImpostor(DeviceContext context, in ImpostorItem item, in ImpostorItemRef iref, ImpostorTexture t)
        {
            var shader = Renderer.RenderableCache.GetRenderableShader(GalaxyShader)?.Shader as GalaxyShader;
            if (shader == null) return;

            var data = iref.ItemRef.Node?.ItemsData;
            if (data == null) return;

            var fov = MathF.Atan(iref.ApparentSize) * 1.02f;//TODO: why is this 1.02??? seems needed for impostors' sizes to be correct
            var s = item.ViewportSize;
            var d = BufferUtil.ReadStruct<GalaxyData>(data, iref.ItemRef.Offset);
            var wmatrix = Matrix4x4Ext.Transformation(Vector3.One, iref.Orientation, iref.Position);
            var vmatrix = Matrix4x4.CreateLookAt(Vector3.Zero, iref.Position, iref.UpDirection);
            var pmatrix = Matrix4x4Ext.PerspectiveFovRH(fov, 1.0f, 1e10f, 0.01f);
            var wvpmatrix = wmatrix * vmatrix * pmatrix;
            var viewport = new Viewport(0, 0, s, s, 0, 1);//viewport to use when rendering to accum/reveal buffers
            var rtminx = item.ViewportMinX;
            var rtminy = item.ViewportMinY;
            void setFinalRenderTarget()
            {
                CurrentTexture = null;
                SetRenderTarget(context, t, rtminx, rtminy, s);
                context.Rasterizer.State = Renderer.RenderStates.RSSolidDblSided;
                context.OutputMerger.BlendState = DebugClear ? Renderer.RenderStates.BSPremultAlpha : Renderer.RenderStates.BSDisabled;
                context.OutputMerger.DepthStencilState = Renderer.RenderStates.DSDisableAll;
            }

            shader.RenderGalaxy(context, item.Seed, ref d, iref.Position, wvpmatrix, viewport, setFinalRenderTarget);

        }

    }
    public class ImpostorShaderClearVars : ShaderVarBuffer
    {
        public ShaderVar ClearColour = new ShaderVar(ShaderVarType.Float4, "ClearColour");

        public ImpostorShaderClearVars()
        {
            Name = "ImpostorClearVars";
            Init(true, ClearColour);
        }
    }
    public class ImpostorShaderFinalVars : ShaderVarBuffer
    {
        public ShaderVar ViewProj = new ShaderVar(ShaderVarType.Float4x4, "ViewProj");
        public ShaderVar OutputScaleAndOffset = new ShaderVar(ShaderVarType.Float4, "OutputScaleAndOffset");
        public ShaderVar UseRevealTexture = new ShaderVar(ShaderVarType.UInt, "UseRevealTexture");
        public ShaderVar Unused1 = new ShaderVar(ShaderVarType.UInt, "Unused1");
        public ShaderVar Unused2 = new ShaderVar(ShaderVarType.UInt, "Unused2");
        public ShaderVar Unused3 = new ShaderVar(ShaderVarType.UInt, "Unused3");

        public ImpostorShaderFinalVars()
        {
            Name = "ImpostorFinalVars";
            Init(true,
                ViewProj,
                OutputScaleAndOffset,
                UseRevealTexture,
                Unused1,
                Unused2,
                Unused3
                );
        }
    }

    public class ImpostorTexture
    {
        public ImpostorShader Owner;
        public int Index;//index of this texture in the current TextureSize's texture list
        public int TextureIndex;//index of this texture in the Owner's AllImpostorTextures array
        public int TextureSize;//same as Owner.TextureSize 
        public int ImpostorSize;//size of impostors in this texture
        public int ImpostorCount;//(TextureSize/ImpostorSize)^2
        public int ImpostorStride;//number of impostors per row of this texture
        public ImpostorItem[] ImpostorItems;//currrent impostors in this texture
        public IndexCache Impostors;//lookup of seed to items in this texture

        public ImpostorTexture(ImpostorShader owner, int index, int textureIndex, int textureSize, int impostorSize, int impostorCount, int impostorStride)
        {
            Owner = owner;
            Index = index;
            TextureIndex = textureIndex;
            TextureSize = textureSize;
            ImpostorSize = impostorSize;
            ImpostorCount = impostorCount;
            ImpostorStride = impostorStride;
            ImpostorItems = new ImpostorItem[impostorCount];
            Impostors = new IndexCache(impostorCount);

            var impSize = ImpostorSize;
            for (var n = 0; n < impostorCount; n++)
            {
                ref var i = ref ImpostorItems[n];
                i.Index = n;
                i.ViewportSize = impSize;
                i.ViewportMinX = impSize * (i.Index % ImpostorStride);
                i.ViewportMinY = impSize * (i.Index / ImpostorStride);
            }
        }

    }

    public struct ImpostorItem
    {
        public Seed Seed;
        public int Index;
        public int ViewportSize;//same as impostor size
        public int ViewportMinX;
        public int ViewportMinY;
        public Quaternion Orientation;
        public Vector3 Direction;
        public Vector3 Position;
        public Quaternion CachedViewInv;
        public Vector3 CachedPosition;
        public Vector3 CachedDirection;
        public Quaternion CachedOrientation;
        public float CachedDistance;
        public float Size;
        public float Distance;
        public float Fade;
        public long LastUpdated;
        //public SpaceItemRef Item;
    }

    public struct ImpostorVertex
    {
        public Vector4 Position;
        public Vector4 Texcoord;
        public Vector4 Data;
        public Quaternion ViewInv;
    }

    public struct ImpostorItemRef
    {
        public SpaceItemRef ItemRef;
        public Quaternion Orientation;
        public Vector3 Position;
        public Vector3 Direction;
        public Vector3 UpDirection;
        public float Size;
        public float Distance;
        public float ApparentSize;
        public float PixelSize;
        public float Fade;
    }

    public class ImpostorPiece : Piece
    {
        public ImpostorPiece(ShaderBucket b) : base(CreateQuadMesh(b), 1e30f)
        {
            var r = 1e20f;
            BoundingSphere = new BoundingSphere(Vector3.Zero, r);
            BoundingBox = new BoundingBox(new Vector3(-r), new Vector3(r));
        }

        private static Mesh CreateQuadMesh(ShaderBucket b)
        {
            var mesh = Shape.CreateQuad();//this is just a placeholder, ImpostorShader renders its own meshes etc.
            mesh.Shader = GalaxiaShaders.Get<ImpostorShader>();
            mesh.SetShaderBucket(b);
            return mesh;
        }
    }

    public class ImpostorEntity : Entity
    {

        public List<ImpostorItemRef> Impostors = new List<ImpostorItemRef>();
        public List<ImpostorItemRef> RenderImpostors = new List<ImpostorItemRef>();


        public ImpostorEntity(Piece impostorPiece)
        {
            Piece = impostorPiece;
            UpdateWorldTransform();
            UpdateBounds();
        }

        public override void RenderThreadSync()
        {
            //base.RenderThreadSync();
            RenderImpostors.Clear();
            RenderImpostors.AddRange(Impostors);
        }

    }

}
