using System;
using System.Collections.Generic;
using System.Text;
using Device = SharpDX.Direct3D11.Device;
using Buffer = SharpDX.Direct3D11.Buffer;
using SharpDX.Direct3D11;
using CodeX.Core.Engine;
using SharpDX;
using SharpDX.Direct3D;
using SharpDX.DXGI;
using CodeX.Core.Utilities;
using CodeX.Core.Shaders;
using CodeX.Core.Rendering.DirectX;
using System.Threading;
using MI = System.Runtime.CompilerServices.MethodImplAttribute;
using MO = System.Runtime.CompilerServices.MethodImplOptions;
using CodeX.Core.Numerics;
using System.Numerics;

namespace CodeX.Core.Rendering
{
    public abstract class Renderable<T>
    {
        public T Item;
        public volatile bool IsLoaded = false;
        public volatile bool LoadQueued = false;
        public double LastUseTime = 0;
        public bool RefreshReferences = false;
        public long DataSize;
        public Renderer Renderer;

        public abstract void Init(T i);
        public abstract void Load(Device d);
        public abstract void Unload();
    }

    public class RenderableSceneView : Renderable<SceneView>
    {
        public RenderableSceneView CascadeRoot;
        public Shadowmap Shadowmap;
        public Shadowmap DefaultCSMShadowmap;
        public EnvironmentMap EnvironmentMap;
        public DeferredScene DeferredScene;
        public PostScene PostScene;
        public HDRScene HDRScene;
        public CubeMap CubeMap;
        public SceneViewParams Params;
        public List<RenderableSceneViewProjection> Projections = new List<RenderableSceneViewProjection>();
        public RenderableSceneViewProjection LocalProjection = new RenderableSceneViewProjection();
        public bool RenderCompleted;

        public SceneViewType Type { get => Params.Type; }
        public SceneViewShading Shading { get => Params.Shading; }
        public int Width { get => Params.Width; }
        public int Height { get => Params.Height; }
        public int SampleCount { get => Params.SampleCount; }
        public int SampleQuality { get => Params.SampleQuality; }
        public bool PostProcessing { get => Params.PostProcessing; }


        public override void Init(SceneView v)
        {
            Item = v;
            Params = v.Params;
            LocalProjection.Params = v.LocalProjection.Params;

            long size = 0;
            switch (Type)
            {
                case SceneViewType.None:
                case SceneViewType.Screen://renderer uses shared buffers for screen views
                case SceneViewType.Overlay://this also uses final screen buffer
                    break;
                case SceneViewType.ShadowMap:
                    if (Item.ShadowView != null)
                    {
                        size += Item.ShadowView.EstimateVramUsage();
                    }
                    break;
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (Params.Cascade == 0)
                    {
                        if (Shading == SceneViewShading.Deferred)
                        {
                            size += DeferredScene.EstimateVramUsage(Width, Height, 1, SampleCount);
                        }
                        if (Shading != SceneViewShading.LDR)
                        {
                            size += HDRScene.EstimateVramUsage(Width, Height, SampleCount, false);
                            if (PostProcessing)
                            {
                                size += PostScene.EstimateVramUsage(Width, Height, 1, SampleCount);
                            }
                        }
                        if (Type == SceneViewType.CubeMap)
                        {
                            size += CubeMap.EstimateVramUsage(Width, Format.R32G32B32A32_Float);
                        }
                    }
                    break;
            }

            DataSize = size;

        }
        public override void Load(Device d)
        {
            switch (Type)
            {
                case SceneViewType.None:
                case SceneViewType.Screen://renderer uses shared buffers for screen views
                case SceneViewType.Overlay://this also uses final screen buffer
                    break;
                case SceneViewType.ShadowMap:
                    if (Item.ShadowView != null)
                    {
                        Shadowmap = Item.ShadowView.CreateShadowmap(d);
                    }
                    break;
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (Params.Cascade == 0)
                    {
                        if (Shading == SceneViewShading.Deferred)
                        {
                            DeferredScene = new DeferredScene(d, Width, Height, 1, SampleCount);
                        }
                        if (Shading != SceneViewShading.LDR)
                        {
                            HDRScene = new HDRScene(d, Width, Height, SampleCount, SampleQuality, false);
                            if (PostProcessing)
                            {
                                PostScene = new PostScene(d, Width, Height, 1, SampleCount);
                            }
                        }
                        if (Type == SceneViewType.CubeMap)
                        {
                            CubeMap = new CubeMap(d, Width, Format.R32G32B32A32_Float);
                        }
                    }
                    break;
            }

        }
        public override void Unload()
        {

            switch (Type)
            {
                case SceneViewType.None:
                case SceneViewType.Screen://these objects are shared for screen views, so don't dispose them here
                case SceneViewType.Overlay://this also uses final screen buffer
                    break;
                case SceneViewType.ShadowMap:
                    Shadowmap?.Dispose();
                    break;
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (Params.Cascade == 0)
                    {
                        DeferredScene?.Dispose();
                        if (Shading != SceneViewShading.LDR)
                        {
                            HDRScene?.Dispose();
                            if (PostProcessing)
                            {
                                PostScene?.Dispose();
                            }
                        }
                        if (Type == SceneViewType.CubeMap)
                        {
                            CubeMap?.Dispose();
                        }
                    }
                    break;
            }
            DeferredScene = null;
            PostScene = null;
            HDRScene = null;
            Shadowmap = null;
            CubeMap = null;
        }

        public void Update(Renderer renderer, RenderableSceneView cascadeRoot)
        {
            CascadeRoot = cascadeRoot;
            switch (Type)
            {
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (Params.Cascade != 0)
                    {
                        DeferredScene = CascadeRoot.DeferredScene;
                        HDRScene = CascadeRoot.HDRScene;
                        PostScene = CascadeRoot.PostScene;
                        CubeMap = CascadeRoot.CubeMap;
                    }
                    break;
            }

            if ((Type == SceneViewType.Texture) && ((Width != Item.Params.Width) || (Height != Item.Params.Height)))
            {
                renderer.RenderableCache.InvalidateImmediate(Item);
            }

            Params = Item.Params;
            LocalProjection.Params = Item.LocalProjection.Params;
            LocalProjection.Clear();

            while (Projections.Count > Item.Projections.Count)
            {
                Projections.RemoveAt(Projections.Count - 1);
            }
            while (Projections.Count < Item.Projections.Count)
            {
                Projections.Add(new RenderableSceneViewProjection());
            }
            int c = Projections.Count;
            int l = c - 1;
            for (int i = 0; i < c; i++)
            {
                var rp = Projections[i];
                var vp = Item.Projections[l - i];//render projections from outer to inner
                rp.SceneProj = vp;
                rp.Params = vp.Params;
                rp.Level = vp.Level;
                rp.Clear();
            }

            if (PostScene != null)
            {
                PostScene.Renderer = renderer;
            }
            if (Params.Cascade == 0)
            {
                if (Type == SceneViewType.EnviroMap)
                {
                    EnvironmentMap?.BeginFrame();
                }
                else if (Type == SceneViewType.CubeMap)
                {
                    CubeMap?.BeginFrame();
                }
            }
        }

        public ShaderResourceView GetTextureSRV()
        {
            if (Type == SceneViewType.CubeMap)
            {
                return CubeMap?.PrimaryCube?.SRV;
            }
            return GetSceneColourSRV();
        }
        public ShaderResourceView GetSceneColourSRV()
        {
            switch (Type)
            {
                default:
                case SceneViewType.None:
                case SceneViewType.Overlay:
                case SceneViewType.ShadowMap:
                    return null;
                case SceneViewType.Screen:
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (DeferredScene != null)
                    {
                        return DeferredScene.SceneColour.SRV;
                    }
                    else if (HDRScene != null)
                    {
                        return HDRScene.Primary.SRV;
                    }
                    return null;
            }
        }
        public ShaderResourceView GetSceneDepthSRV()
        {
            switch (Type)
            {
                default:
                case SceneViewType.None:
                case SceneViewType.Overlay:
                case SceneViewType.ShadowMap:
                    return null;
                case SceneViewType.Screen:
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (DeferredScene != null)
                    {
                        return DeferredScene.SceneDepth.SRV;//.SceneColour.DepthSRV;
                    }
                    else if (HDRScene != null)
                    {
                        return HDRScene.Primary.DepthSRV;
                    }
                    return null;
            }
        }
        public void SetPrimaryRenderTarget(DeviceContext context)
        {
            switch (Type)
            {
                case SceneViewType.None:
                case SceneViewType.Overlay://uses final screen buffer
                    break;
                case SceneViewType.ShadowMap:
                    if (CascadeRoot?.Shadowmap != null)
                    {
                        CascadeRoot.Shadowmap.BeginDepthRender(context, Params.Cascade);
                    }
                    break;
                case SceneViewType.Screen:
                case SceneViewType.EnviroMap:
                case SceneViewType.CubeMap:
                case SceneViewType.Texture:
                    if (DeferredScene != null)
                    {
                        DeferredScene.SetGBuffers(context);
                    }
                    else if (HDRScene != null)
                    {
                        HDRScene.SetPrimary(context);
                    }
                    break;
            }

        }

        public void ClearRenderTargets(DeviceContext context)
        {
            if (Type == SceneViewType.ShadowMap)
            {
                if (Shadowmap != null)
                {
                    Shadowmap.Clear(context);
                }
            }
            else
            {
                if (HDRScene != null)
                {
                    HDRScene.Clear(context);
                    HDRScene.ClearDepth(context);
                }
                if (PostScene != null)
                {
                    PostScene.ClearPrimary(context);
                }
                if (DeferredScene != null)
                {
                    DeferredScene.Clear(context);
                    DeferredScene.ClearDepth(context);
                }
            }
        }

        public void RenderComplete(Renderer renderer, DeviceContext context, bool ok)
        {

            //if (ok)
            {
                if (Type == SceneViewType.EnviroMap)
                {
                    CascadeRoot?.EnvironmentMap?.CubeMapFaceCompleted(renderer, context, this);
                }
                else if (Type == SceneViewType.CubeMap)
                {
                    CascadeRoot?.CubeMap?.CubeMapFaceCompleted(renderer, context, this);
                }
            }

            RenderCompleted |= ok;
            Item.RenderCompleted |= ok;
        }

        public override string ToString()
        {
            return Params.Order.ToString() + ": " + Type.ToString();
        }
    }

    public class RenderableSceneViewProjection
    {
        public SceneViewProjection SceneProj;
        public SceneViewProjectionParams Params;
        public Level Level;
        public bool InBackground;
        public RenderList<RenderableInst> Renderables = new();
        public RenderList<RenderableInst> Lights = new();

        public void Clear()
        {
            Renderables.Clear();
            Lights.Clear();
        }
    }

    public class RenderableShader : Renderable<Shader>
    {
        public Shader Shader;

        public override void Init(Shader s)
        {
            Item = s;
            Shader = s.Create();
            Shader.Init(Renderer);
            DataSize = Shader.DataSize;

        }
        public override void Load(Device d)
        {
            Shader.Load(d);
        }
        public override void Unload()
        {
            Shader.Unload();
        }

    }

    public class RenderableTexture : Renderable<Texture>
    {
        public Texture2D Texture2D;
        public ShaderResourceView ShaderResourceView;
        public SamplerState Sampler; //shared - updated by the RenderableCache in GetRenderableTexture()
        public RenderableSceneView SourceView; //used when this texture is a render target

        public override void Init(Texture t)
        {
            Item = t;

            if (t?.Data != null)
            {
                DataSize = t.Data.Length;
            }
        }
        public override void Load(Device d)
        {
            if (Item?.Data == null) return;

            var format = TextureFormats.GetDXGIFormat(Item.Format);
            var width = Item.Width;
            var height = Item.Height;
            int mips = Item.MipLevels;
            var arrsiz = Item.IsCube ? 6 : Item.Depth;
            int rowpitch, slicepitch;
            var totlength = Item.Data.Length;
            //int pxsize = TextureFormats.ByteSize(Item.Format);
            var bindflags = BindFlags.ShaderResource;
            var optflags = Item.IsCube ? ResourceOptionFlags.TextureCube : ResourceOptionFlags.None;
            if (Item.AutoGenMips)
            {
                bindflags = bindflags | BindFlags.RenderTarget;
                optflags = optflags | ResourceOptionFlags.GenerateMipMaps;
            }

            unsafe
            {
                int offset = 0;
                var boxes = new DataBox[arrsiz * mips];
                var curbox = 0;
                fixed (byte* ptr = Item?.Data)
                {
                    //get databoxes for mips
                    var sptr = (nint)ptr;
                    for (int a = 0; a < arrsiz; a++)
                    {
                        int level = 1;
                        for (int i = 0; i < mips; i++)
                        {
                            var mipw = width / level;
                            var miph = height / level;

                            TextureFormats.ComputePitch(format, mipw, miph, out rowpitch, out slicepitch, 0);
                        
                            if (offset + slicepitch > totlength)
                            { break; } //only load as many mips as there are..

                            boxes[curbox] = new DataBox(sptr + offset, rowpitch, slicepitch);
                            curbox++;

                            offset += slicepitch;
                            level *= 2;
                        }
                    }
                    mips = Math.Min(mips, curbox);//be sure it's not trying to overflow
                    if (curbox < boxes.Length)
                    {
                        Array.Resize(ref boxes, curbox);
                    }


                    //single mip..
                    //TextureFormats.ComputePitch(format, width, height, out rowpitch, out slicepitch, 0);
                    //var box = new DataBox(sptr, rowpitch, slicepitch);


                    var desc = new Texture2DDescription()
                    {
                        ArraySize = arrsiz,
                        BindFlags = bindflags,
                        CpuAccessFlags = CpuAccessFlags.None,
                        Format = format,
                        Height = height,
                        MipLevels = mips,
                        OptionFlags = optflags,
                        SampleDescription = new SampleDescription(1, 0),
                        Usage = ResourceUsage.Default,
                        Width = width
                    };


                    try
                    {
                        //Texture2D = new Texture2D(device, desc, new[] { box }); //single mip
                        Texture2D = new Texture2D(d, desc, boxes); //multiple mips
                        ShaderResourceView = new ShaderResourceView(d, Texture2D);
                    }
                    catch //(Exception ex)
                    {
                        //string str = ex.ToString(); //todo: don't fail silently..?
                    }
                }
            }

        }
        public override void Unload()
        {
            if (SourceView != null) return;//don't dispose the SRV for a render target - it's owned by the view
            if (ShaderResourceView != null)
            {
                ShaderResourceView.Dispose();
                ShaderResourceView = null;
            }
            if (Texture2D != null)
            {
                Texture2D.Dispose();
                Texture2D = null;
            }
        }

    }

    public class RenderablePiece : Renderable<Piece>
    {
        public RenderableMesh[] AllMeshes;
        public RenderableModel[][] Models; //[lod][n]
        public RenderableSkeleton Skeleton;
        public RenderableSkeleton[] AllRigs;

        public override void Init(Piece p)
        {
            Item = p;
            var size = 0u;
            var meshcount = 0;
            var rigcount = 0;
            if (p.Lods != null)
            {
                var lc = p.Lods.Length;
                for (int i = 0; i < lc; i++)
                {
                    var lod = p.Lods[i];
                    if (lod == null) continue;
                    if (lod.Models == null) continue;
                    var mc = lod.Models.Length;
                    for (int j = 0; j < mc; j++)
                    {
                        var model = lod.Models[j];
                        if (model == null) continue;
                        if (model.Rig != null)
                        {
                            rigcount++;
                        }
                        var ma = model.Meshes;
                        if (ma == null) continue;
                        var c = ma.Length;
                        for (int k = 0; k < c; k++)
                        {
                            var mesh = ma[k];
                            if (mesh == null) continue;
                            meshcount++;
                            if (mesh.Rig != null)
                            {
                                rigcount++;
                            }
                        }
                    }
                }
                var meshes = (meshcount > 0) ? new RenderableMesh[meshcount] : null;
                var rigs = (rigcount > 0) ? new RenderableSkeleton[rigcount] : null;
                meshcount = 0;
                rigcount = 0;
                Models = new RenderableModel[lc][];
                for (int i = 0; i < lc; i++)
                {
                    var lod = p.Lods[i];
                    if (lod == null) continue;
                    if (lod.Models == null) continue;
                    var mc = lod.Models.Length;
                    var models = new RenderableModel[mc];
                    for (int j = 0; j < mc; j++)
                    {
                        var model = lod.Models[j];
                        if (model == null) continue;
                        var m = new RenderableModel();
                        m.Init(this, model);
                        models[j] = m;
                        size += m.DataSize;
                        if (model.Rig != null)
                        {
                            rigs[rigcount] = m.Rig;
                            rigcount++;
                        }
                        var ma = model.Meshes;
                        if (ma == null) continue;
                        var c = ma.Length;
                        for (int k = 0; k < c; k++)
                        {
                            var mesh = m.Meshes[k];
                            if (mesh == null) continue;
                            meshes[meshcount] = mesh;
                            meshcount++;
                            if (mesh.Rig != null)
                            {
                                rigs[rigcount] = mesh.Rig;
                                rigcount++;
                            }
                        }
                    }
                    Models[i] = models;
                }
                AllMeshes = meshes;
                AllRigs = rigs;
            }
            if (p.Skeleton != null)
            {
                Skeleton = new RenderableSkeleton();
                Skeleton.Init(p.Skeleton);
                size += Skeleton.TotalDataSize;
            }
            DataSize = size;
        }
        public override void Load(Device d)
        {
            if (Models != null)
            {
                for (int i = 0; i < Models.Length; i++)
                {
                    var lod = Models[i];
                    if (lod != null)
                    {
                        for (int j = 0; j < lod.Length; j++)
                        {
                            var model = lod[j];
                            if (model != null)
                            {
                                model.Load(d);
                            }
                        }
                    }
                }
            }
            if (Skeleton != null)
            {
                Skeleton.Load(d);
            }
        }
        public override void Unload()
        {
            if (Models != null)
            {
                for (int i = 0; i < Models.Length; i++)
                {
                    var lod = Models[i];
                    if (lod != null)
                    {
                        for (int j = 0; j < lod.Length; j++)
                        {
                            var model = lod[j];
                            if (model != null)
                            {
                                model.Unload();
                            }
                        }
                    }
                }
            }
            if (Skeleton != null)
            {
                Skeleton.Unload();
            }
        }

        public override string ToString()
        {
            return $"{AllMeshes?.Length ?? 0} renderable meshes";
        }
    }

    public class RenderableModel
    {
        public Model Model;
        public RenderablePiece Piece;
        public RenderableMesh[] Meshes;
        public RenderableBatch Batch;
        public RenderableSkeleton Rig;
        public uint DataSize;

        public void Init(RenderablePiece p, Model m)
        {
            Model = m;
            Piece = p;
            uint size = 0;
            if (m.Meshes != null)
            {
                var c = m.Meshes.Length;
                Meshes = new RenderableMesh[c];
                for (int i = 0; i < c; i++)
                {
                    var mesh = new RenderableMesh();
                    mesh.Init(this, m.Meshes[i]);
                    Meshes[i] = mesh;
                    size += mesh.TotalDataSize;
                }
            }
            if (m.Batch != null)
            {
                Batch = new RenderableBatch();
                Batch.Init(m.Batch);
                size += (uint)(m.Batch.Data?.Length ?? 0);
            }
            if (m.Rig != null)
            {
                Rig = new RenderableSkeleton();
                Rig.Init(m.Rig);
                size += Rig.TotalDataSize;
            }
            DataSize = size;
        }
        public void Load(Device d)
        {
            if (Meshes != null)
            {
                for (int i = 0; i < Meshes.Length; i++)
                {
                    Meshes[i].Load(d);
                }
            }
            if (Batch != null)
            {
                Batch.Load(d);
            }
            if (Rig != null)
            {
                Rig.Load(d);
            }
        }
        public void Unload()
        {
            if (Meshes != null)
            {
                for (int i = 0; i < Meshes.Length; i++)
                {
                    Meshes[i].Unload();
                }
            }
            if (Batch != null)
            {
                Batch.Unload();
            }
            if (Rig != null)
            {
                Rig.Unload();
            }
        }
    }

    public class RenderableMesh
    {
        public RenderableModel Model;
        public Mesh Mesh;
        public VertexLayout VertexLayout;
        public Buffer VertexBuffer;
        public Buffer IndexBuffer;
        public VertexBufferBinding[] VertexBindings;
        public PrimitiveTopology Topology;
        public Shader Shader;
        public ShaderState ShaderState;
        public ShaderBucket ShaderBucket;
        public DataBag2 ShaderInputs;
        public int ShaderTechnique;
        public RenderableTexture[] Textures;
        public int TextureCount;
        public int VertexStride;
        public int VertexCount;
        public int IndexCount;
        public uint VertexDataSize;
        public uint IndexDataSize;
        public uint TotalDataSize;
        public bool RescaleNormals; //true when using eg Dec3N format normals (convert unsigned -> signed in VS)
        public bool IsSkin;
        public int BoneIndex;
        public MeshRigMode RigMode;
        public RenderableSkeleton Rig;


        public void Init(RenderableModel model, Mesh m)
        {
            Model = model;
            Mesh = m;
            VertexLayout = m.VertexLayout;
            VertexStride = m.VertexStride;
            VertexCount = m.VertexCount;
            IndexCount = m.Indices.Length;
            VertexDataSize = (uint)(VertexCount * VertexStride);
            IndexDataSize = (uint)(IndexCount * 2); //ushort indices...
            TotalDataSize = VertexDataSize + IndexDataSize;
            Topology = PrimitiveTopology.TriangleList;
            Shader = m.Shader;
            ShaderState = m.ShaderState;
            ShaderBucket = m.ShaderBucket;
            ShaderInputs = m.ShaderInputs;
            ShaderTechnique = m.ShaderTechnique;
            Textures = (m.Textures != null) ? new RenderableTexture[m.Textures.Length] : null;
            TextureCount = (m.Textures != null) ? m.Textures.Length : 0;
            IsSkin = m.IsSkin;
            BoneIndex = m.BoneIndex;
            RigMode = m.RigMode;

            if (m.Rig != null)
            {
                Rig = new RenderableSkeleton();
                Rig.Init(m.Rig);
                TotalDataSize += Rig.TotalDataSize;
            }
        }
        public void Load(Device d)
        {
            if (Mesh.VertexData != null)
            {
                VertexBuffer = Buffer.Create(d, BindFlags.VertexBuffer, Mesh.VertexData);
                if ((VertexBuffer != null) && (VertexLayout != null))
                {
                    if (VertexLayout.NonInterleaved)
                    {
                        var elems = VertexLayout.Elements;
                        var elemcount = elems.Length;// VertexLayout.ElementCount;
                        var elemoffset = 0;
                        VertexBindings = new VertexBufferBinding[elemcount];
                        for (int i = 0; i < elemcount; i++)
                        {
                            var elem = elems[i];
                            var elemsize = VertexElementFormats.GetSizeInBytes(elem.Format);
                            VertexBindings[i] = new VertexBufferBinding(VertexBuffer, elemsize, elemoffset);
                            elemoffset += elemsize * VertexCount;
                            if (elem.Format == VertexElementFormat.Dec3N)
                            {
                                RescaleNormals = true;
                            }
                        }
                    }
                    else
                    {
                        var vb = new VertexBufferBinding(VertexBuffer, VertexStride, 0);
                        VertexBindings = new[] { vb };
                        var elems = VertexLayout.Elements;
                        var elemcount = elems.Length;// VertexLayout.ElementCount;
                        for (int i = 0; i < elemcount; i++)
                        {
                            var elem = elems[i];
                            if (elem.SemanticName == "NORMAL")
                            {
                                if (elem.Format == VertexElementFormat.Colour)
                                {
                                    RescaleNormals = true;
                                }
                            }
                        }
                    }
                }
            }
            if (Mesh.Indices != null)
            {
                IndexBuffer = Buffer.Create(d, BindFlags.IndexBuffer, Mesh.Indices);
            }
            if (Rig != null)
            {
                Rig.Load(d);
            }
        }
        public void Unload()
        {
            if (VertexBuffer != null)
            {
                if (VertexBindings != null)
                {
                    for (int i = 0; i < VertexBindings.Length; i++)
                    {
                        VertexBindings[i].Buffer = null;
                    }
                    VertexBindings = null;
                }
                VertexBuffer.Dispose();
                VertexBuffer = null;
            }
            if (IndexBuffer != null)
            {
                IndexBuffer.Dispose();
                IndexBuffer = null;
            }
            if (Rig != null)
            {
                Rig.Unload();
            }
        }


        [MI(MO.AggressiveInlining)]
        public void Render(DeviceContext context)
        {
            if ((VertexBuffer == null) || (IndexBuffer == null) || (VertexLayout == null))
            {
                return;
            }

            context.InputAssembler.PrimitiveTopology = Topology;
            context.InputAssembler.SetVertexBuffers(0, VertexBindings);
            context.InputAssembler.SetIndexBuffer(IndexBuffer, Format.R16_UInt, 0);

            context.DrawIndexed(IndexCount, 0, 0);
        }

        [MI(MO.AggressiveInlining)]
        public void RenderInstanced(DeviceContext context, int instCount)
        {
            if ((VertexBuffer == null) || (IndexBuffer == null) || (VertexLayout == null))
            {
                return;
            }

            context.InputAssembler.PrimitiveTopology = Topology;
            context.InputAssembler.SetVertexBuffers(0, VertexBindings);
            context.InputAssembler.SetIndexBuffer(IndexBuffer, Format.R16_UInt, 0);

            context.DrawIndexedInstanced(IndexCount, instCount, 0, 0, 0);
        }


        [MI(MO.AggressiveInlining)]
        public RenderableTexture GetTexture(int index)
        {
            if (index < 0) return null;
            if (Textures == null) return null;
            if (Textures.Length <= index) return null;
            return Textures[index];
        }
    }

    public class RenderableLight
    {
        public Light Light;
        public Shader Shader;
        public LightParams Params;
        public RenderableSceneView SceneView;

        public void Init(Light l)
        {
            Light = l;
            Shader = l.Shader;
            Params = Light.Params;
        }

        public void Update(RenderableCache cache)
        {
            Params = Light.Params;

            if ((Params.Disabled == false) && Params.CastShadows && (Light.SceneView != null))
            {
                SceneView = cache.GetRenderableSceneView(Light.SceneView);
            }
            else
            {
                SceneView = null;
            }
        }
    }

    public class RenderableBuffer
    {
        public GpuBuffer Buffer;
        public int StructSize;
        public int StructLayout;//structure identifier
        public int Capacity;
        public int Count;
        public byte[] Data;

        public void Load(Device d)
        {
            if ((StructSize != 0) && (Capacity != 0))
            {
                if (Data != null)
                {
                    Buffer = new GpuSBuffer<byte>(d, Data, StructSize, Capacity);
                }
                else
                {
                    Buffer = new GpuCBuffer<byte>(d, StructSize, Capacity);
                }
            }
        }
        public void Unload()
        {
            if (Buffer != null)
            {
                Buffer.Dispose();
                Buffer = null;
            }
        }
        public void Update(DeviceContext c, byte[] data, int count)
        {
            if (Buffer != null)
            {
                Buffer.Update(c, data, count);
                Count = count;
            }
        }
    }

    public class RenderableBatch : RenderableBuffer
    {
        public ModelBatch ModelBatch;
        public EntityBatch Batch;
        public EntityBatchLod Lod;

        public void Init(ModelBatch batch)
        {
            ModelBatch = batch;
            if (batch?.Data != null)
            {
                StructSize = batch.StructureSize;
                StructLayout = batch.InstanceLayout;
                Capacity = batch.InstanceCount;
                Count = batch.InstanceCount;
                Data = batch.Data;
            }
        }
        public void Init(EntityBatch batch)
        {
            Batch = batch;
            if (batch?.Data != null)
            {
                StructSize = batch.StructureSize;
                StructLayout = batch.InstanceLayout;
                Capacity = batch.InstanceCount;
                Count = batch.InstanceCount;
                Data = batch.Data;
            }
        }
        public void Init(EntityBatchLod lod)
        {
            Lod = lod;
            Batch = Lod?.Batch;
            if (Batch != null)
            {
                StructSize = Batch.StructureSize;
                StructLayout = Batch.InstanceLayout;
                Capacity = Batch.InstanceCount;
                Count = 0;
                Data = null;
            }
        }
        public void Update(DeviceContext c)
        {
            if (Lod != null)
            {
                Update(c, Lod.Data, Lod.InstanceCount);
            }
            else if (Batch != null)
            {
                Update(c, Batch.Data, Batch.InstanceCount);
            }
            else if (ModelBatch != null)
            {
                Update(c, ModelBatch.Data, ModelBatch.InstanceCount);
            }
        }
    }

    public class RenderableSkeleton
    {
        public Skeleton Skeleton;
        public SkeletonRig Rig;
        public Matrix3x4[] RigData;
        public Buffer Buffer;//cbuffer <=256xMatrix3x4 bone transforms
        public Buffer ClothBuffer;//cbuffer <=1024xVector4 cloth vertices
        public uint BoneDataSize;
        public uint ClothDataSize;
        public uint TotalDataSize;

        public void Init(Skeleton skeleton)
        {
            Skeleton = skeleton;
            BoneDataSize = (uint)(Skeleton.BoneTransforms?.Length ?? 256) * 48u;
            TotalDataSize = BoneDataSize;
        }
        public void Init(SkeletonRig rig)
        {
            Rig = rig;
            BoneDataSize = (uint)(Rig.BoneIndexes?.Length ?? Rig.Skeleton?.SkinTransforms?.Length ?? 256) * 48u;
            if (Rig.ClothVertices != null)
            {
                ClothDataSize = (uint)Rig.ClothVertices.Length * 16u;
            }
            TotalDataSize = BoneDataSize + ClothDataSize;
        }
        public void Load(Device d)
        {
            if (Skeleton != null)
            {
                var bt = Skeleton.BoneTransforms;
                if ((bt != null) && (bt.Length > 0))
                {
                    Buffer = Buffer.Create(d, BindFlags.ConstantBuffer, bt, (int)BoneDataSize, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.None);
                }
            }
            else if (Rig != null)
            {
                if (Rig.BoneIndexes == null)
                {
                    var bt = Rig.IsSkin ? Rig.Skeleton?.SkinTransforms : Rig.Skeleton?.BoneTransforms;
                    if ((bt != null) && (bt.Length > 0))
                    {
                        Buffer = Buffer.Create(d, BindFlags.ConstantBuffer, bt, (int)BoneDataSize, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.None);
                    }
                }
                else
                {
                    var ta = Rig.IsSkin ? Rig.Skeleton?.SkinTransforms : Rig.Skeleton?.BoneTransforms;
                    var bc = Rig.BoneIndexes.Length;
                    var bt = (bc > 0) ? new Matrix3x4[bc] : null;
                    if (ta != null)
                    {
                        for (int i = 0; i < bc; i++)
                        {
                            var bi = Rig.BoneIndexes[i];
                            bt[i] = ((bi >= 0) && (bi < ta.Length)) ? ta[bi] : Matrix3x4.Identity;
                        }
                    }
                    if (bt != null)
                    {
                        Buffer = Buffer.Create(d, BindFlags.ConstantBuffer, bt, (int)BoneDataSize, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.None);
                        RigData = bt;
                    }
                }
                if (Rig.ClothVertices != null)
                {
                    ClothBuffer = Buffer.Create(d, BindFlags.ConstantBuffer, Rig.ClothVertices, (int)ClothDataSize, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.None);
                }
            }
        }
        public void Unload()
        {
            if (Buffer != null)
            {
                Buffer.Dispose();
                Buffer = null;
            }
            if (ClothBuffer != null)
            {
                ClothBuffer.Dispose();
                ClothBuffer = null;
            }
        }
        public void Update(DeviceContext c)
        {
            if (Buffer == null) return;
            if (Skeleton != null)
            {
                if (Skeleton.AnimateRenderables == false) return;
                var bt = Skeleton.BoneTransforms;
                if ((bt != null) && (bt.Length > 0))
                {
                    var dataBox = c.MapSubresource(Buffer, 0, MapMode.WriteDiscard, SharpDX.Direct3D11.MapFlags.None);
                    SharpDX.Utilities.Write(dataBox.DataPointer, bt, 0, bt.Length);
                    c.UnmapSubresource(Buffer, 0);
                }
            }
            else if (Rig != null)
            {
                if (Rig.UpdateThisFrame == false) return;
                Rig.UpdateThisFrame = false;
                if ((Rig.Skeleton != null) && (RigData != null))
                {
                    if (Rig.BoneIndexes == null)
                    {
                        var bt = Rig.IsSkin ? Rig.Skeleton.SkinTransforms : Rig.Skeleton.BoneTransforms;
                        if ((bt != null) && (bt.Length > 0))
                        {
                            var dataBox = c.MapSubresource(Buffer, 0, MapMode.WriteDiscard, SharpDX.Direct3D11.MapFlags.None);
                            SharpDX.Utilities.Write(dataBox.DataPointer, bt, 0, bt.Length);
                            c.UnmapSubresource(Buffer, 0);
                        }
                    }
                    else
                    {
                        var ta = Rig.IsSkin ? Rig.Skeleton.SkinTransforms : Rig.Skeleton.BoneTransforms;
                        var bc = Rig.BoneIndexes.Length;
                        var db = Rig.DisableBoneIndexes;
                        var bt = RigData;
                        if ((ta != null) && (ta.Length > 0))
                        {
                            for (int i = 0; i < bc; i++)
                            {
                                var bi = Rig.BoneIndexes[i];
                                if ((db != null) && db.Contains(bi))
                                {
                                    bt[i] = new Matrix3x4();
                                }
                                else
                                {
                                    bt[i] = ((bi >= 0) && (bi < ta.Length)) ? ta[bi] : Matrix3x4.Identity;
                                }
                            }
                            var dataBox = c.MapSubresource(Buffer, 0, MapMode.WriteDiscard, SharpDX.Direct3D11.MapFlags.None);
                            SharpDX.Utilities.Write(dataBox.DataPointer, bt, 0, bt.Length);
                            c.UnmapSubresource(Buffer, 0);
                        }
                    }
                }
                if (Rig.ClothVertices != null)
                {
                    var cv = Rig.ClothVertices;
                    if (cv.Length > 0)
                    {
                        var dataBox = c.MapSubresource(ClothBuffer, 0, MapMode.WriteDiscard, SharpDX.Direct3D11.MapFlags.None);
                        SharpDX.Utilities.Write(dataBox.DataPointer, cv, 0, cv.Length);
                        c.UnmapSubresource(ClothBuffer, 0);
                    }
                }
            }
        }
    }

    public class RenderableEntity : Renderable<Entity>
    {
        public RenderableBatch Batch;
        public RenderableBatch BatchLod;
        public RenderableSkeleton Skeleton;
        public RenderableLight[] Lights;
        public ShaderConfig ShaderOverride;

        public override void Init(Entity e)
        {
            Item = e;
            uint size = 0;
            if (e.Batch != null)
            {
                Batch = new RenderableBatch();
                Batch.Init(e.Batch);
                size += (uint)(e.Batch.Data?.Length ?? 0);
            }
            if (e.BatchLod != null)
            {
                BatchLod = new RenderableBatch();
                BatchLod.Init(e.BatchLod);
                size += (uint)(e.BatchLod.Data?.Length ?? 0);
            }
            if (e.Skeleton != null)
            {
                Skeleton = new RenderableSkeleton();
                Skeleton.Init(e.Skeleton);
                size += Skeleton.TotalDataSize;
            }
            if (e.Lights != null)
            {
                var lc = e.Lights.Length;
                Lights = new RenderableLight[lc];
                for (int i = 0; i < lc; i++)
                {
                    var l = new RenderableLight();
                    l.Init(e.Lights[i]);
                    Lights[i] = l;
                }
            }
            if (e.ShaderOverride != null)
            {
                ShaderOverride = e.ShaderOverride;
            }
            DataSize = size;
        }
        public override void Load(Device d)
        {
            Batch?.Load(d);
            BatchLod?.Load(d);
            Skeleton?.Load(d);
        }
        public override void Unload()
        {
            Batch?.Unload();
            BatchLod?.Unload();
            Skeleton?.Unload();
        }

        public bool Update(DeviceContext c)
        {
            //return false to skip rendering this entity
            if (BatchLod != null)
            {
                var ibl = Item.BatchLod;
                var iblb = ibl?.Batch;
                if (iblb == null) return false;
                if (ibl.UpdateRequired)
                {
                    if (Monitor.TryEnter(iblb.SyncRoot))
                    {
                        BatchLod.Update(c);
                        ibl.UpdateRequired = false;
                        Monitor.Exit(iblb.SyncRoot);
                    }
                }
                if (BatchLod.Count == 0) return false;//don't draw empty batch lods, but need to at least ensure the instance buffer is ready
            }
            else if (Batch != null)
            {
                var ib = Item.Batch;
                if ((ib != null) && (ib.UpdateRequired))
                {
                    if (Monitor.TryEnter(ib.SyncRoot))
                    {
                        Batch.Update(c);
                        ib.UpdateRequired = false;
                        Monitor.Exit(ib.SyncRoot);
                    }
                }
            }

            if (Skeleton != null)
            {
                Skeleton.Update(c);
            }

            ShaderOverride = Item.ShaderOverride;

            return true;
        }
        public void UpdateLights(RenderableCache cache)
        {
            if (Lights != null)
            {
                var lc = Lights.Length;
                for (int i = 0; i < lc; i++)
                {
                    Lights[i].Update(cache);
                }
            }
        }
    }


    public struct RenderableInst
    {
        public Entity EntityRef;
        public RenderablePiece Piece;
        public RenderableEntity Entity;
        public Matrix4x4 RelInvMatrix;//entity absolute position in translation component
        public Matrix4x4 WorldMatrix;
        public Matrix4x4 WorldViewMatrix;
        public Matrix4x4 WorldViewProjMatrix;
        public uint LodLevel;
        public int Projection;



        [MI(MO.AggressiveInlining)]
        public void UpdateWorldMatrix(Entity ent, SceneViewProjection vproj)
        {
            WorldMatrix = ent.WorldTransform;
            if (vproj.Level.Use64bitCoords)
            {
                var nproj = vproj.ChildProjection;
                if ((nproj != null) && (ent == nproj.Level))
                {
                    //calculate the camera-relative position more accurately if we're actually inside this entity
                    var cpos = ent.Orientation.Multiply(nproj.Params.Position64.ToVector3D());
                    var scal = -nproj.Level.MetersPerUnit * vproj.Level.UnitsPerMeter;
                    WorldMatrix.Translation = (cpos * scal).ToVector3();
                }
                else
                {
                    WorldMatrix.Translation = (ent.Position64 - vproj.Params.Position64).ToVector3(); //make it camera relative
                }
            }
            else if ((ent.Batch != null) || (ent.BatchLod != null))
            {
                WorldMatrix.Translation = -vproj.Params.Position;
            }
            else
            {
                WorldMatrix.Translation -= vproj.Params.Position; //make it camera relative
            }
            RelInvMatrix = vproj.Params.RelInvMatrix;
            RelInvMatrix.Translation = ent.Position;
        }

        [MI(MO.AggressiveInlining)]
        public void UpdateViewProjMatrices(RenderableSceneViewProjection proj)
        {
            WorldViewMatrix = Matrix4x4.Multiply(WorldMatrix, proj.Params.ViewMatrix);
            WorldViewProjMatrix = Matrix4x4.Multiply(WorldMatrix, proj.Params.ViewProjMatrix);
        }


        public override string ToString()
        {
            return $"Piece: {Piece?.ToString() ?? "(none)"}";
        }
    }
    public struct RenderableMeshInst
    {
        public RenderableInst Inst;
        public RenderableMesh Mesh;
        public RenderableLight Light;

        [MI(MO.AggressiveInlining)]
        public RenderableBatch GetInstanceBuffer()
        {
            //maybe turn this into a field instead... don't know if it would help performance though
            var e = Inst.Entity;
            if (e != null)
            {
                if (e.BatchLod != null) return e.BatchLod;
                if (e.Batch != null) return e.Batch;
            }
            if (Mesh.Model != null)
            {
                return Mesh.Model.Batch;
            }
            return null;
        }

        [MI(MO.AggressiveInlining)]
        public RenderableSkeleton GetSkeleton(bool pieceOnly = false)
        {
            if (pieceOnly) return Inst.Entity?.Skeleton ?? Inst.Piece.Skeleton;
            switch (Mesh.RigMode)
            {
                default:
                case MeshRigMode.Default: return Inst.Entity?.Skeleton ?? Inst.Piece.Skeleton;
                case MeshRigMode.ModelRig: return Mesh.Model?.Rig;
                case MeshRigMode.MeshRig: return Mesh.Rig;
            }
        }
    }


}
