using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Rendering.DirectX;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using SharpDX.Direct3D11;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace CodeX.Core.Rendering
{
    public class Renderer
    {
        public CodeXCore Core;
        public bool InitedOk = false;
        public object RenderSyncRoot = new object();
        private Thread ContentThread;
        private volatile bool ContentThreadRunning = false;

        public DXManager DXMan = new DXManager();
        public Device Device;
        public DeviceContext DeviceContext;
        public int WindowWidth;//final output size
        public int WindowHeight;
        public int RenderWidth;//render output size, gets upscaled to the window (not used by direct output shading!)
        public int RenderHeight;


        private Stopwatch FrameTimer = new Stopwatch();
        private int FrameCount = 0;
        private float FrameCountElapsed = 0.0f;
        private float CurrentElapsedTime;
        public long CurrentFrame = 0;

        public ShaderState CurrentShaderState = ShaderState.Solid;
        
        public RenderableCache RenderableCache;
        public RenderStates RenderStates;
        public RenderShapes RenderShapes;
        public List<RenderBucket> RenderBuckets = new List<RenderBucket>();
        public List<RenderableSceneView> RenderViews = new List<RenderableSceneView>();
        public List<RenderableSceneView> OverlayViews = new List<RenderableSceneView>();

        public CommonShaders CommonShaders = new CommonShaders();

        private EnvironmentMap EnvironmentMap; //main environment map
        private DeferredScene DeferredScene;//main shared scene for the screen render
        private PostScene PostScene;//main post processing scene
        private HDRScene HDRScene;//main HDR scene for the final screen render
        private Upscaler Upscaler;//allows upscaling operations to be performed on scene output


        public static Setting EnableShadows = Settings.Register("Render.EnableShadows", SettingType.Bool, true);
        public static Setting EnableDeferredShading = Settings.Register("Render.EnableDeferredShading", SettingType.Bool, true);
        public static Setting EnablePostProcessing = Settings.Register("Render.EnablePostProcessing", SettingType.Bool, true);
        public static Setting EnableEnvironmentMap = Settings.Register("Render.EnableEnvironmentMap", SettingType.Bool, true);
        public static Setting EnableHDRRendering = Settings.Register("Render.EnableHDRRendering", SettingType.Bool, true);
        public static Setting SuperSampleCount = Settings.Register("Render.SuperSampleCount", SettingType.Int, 1, true);
        public static Setting MultiSampleCount = Settings.Register("Render.MultiSampleCount", SettingType.Int, 4, true);
        public static Setting MultiSampleQuality = Settings.Register("Render.MultiSampleQuality", SettingType.Int, 0, true);

        public Statistic GraphicsMemoryUseStat = Statistics.Register("Renderer.GraphicsMemoryUse", StatisticType.Memory);
        public Statistic RenderedEntitiesStat = Statistics.Register("Renderer.RenderedEntities", StatisticType.Counter);
        public Statistic RenderedMeshesStat = Statistics.Register("Renderer.RenderedMeshes", StatisticType.Counter);
        public Statistic RenderedLightsStat = Statistics.Register("Renderer.RenderedLights", StatisticType.Counter);
        public Statistic RenderedViewsStat = Statistics.Register("Renderer.RenderedViews", StatisticType.Counter);
        public Statistic RenderTimeStat = Statistics.Register("Renderer.RenderTime", StatisticType.Timer);
        public Statistic SyncTimeStat = Statistics.Register("Renderer.SyncTime", StatisticType.Timer);
        public Statistic FpsStat = Statistics.Register("Renderer.FPS", StatisticType.Counter);




        public Renderer()
        {
            RenderableCache = new RenderableCache(this);
        }


        public bool Init(CodeXCore core)
        {
            Core = core;
            InitedOk = DXMan.Init(core, false);
            return InitedOk;
        }

        public void Start()
        {
            DXMan.Start();
        }

        public void DeviceCreated(Device device, int width, int height)
        {
            Device = device;

            InitBuckets();
            InitDeviceObjects();
            InitScreenBuffers(width, height);

            RenderableCache.OnDeviceCreated(device);

            FrameTimer.Start();

            StartContentThread();
        }

        public void DeviceDestroyed()
        {
            WaitForContentThreadToStop();

            lock (RenderSyncRoot)
            {
                RenderableCache.OnDeviceDestroyed();

                DisposeScreenBuffers();
                DestroyDeviceObjects();

                DeviceContext = null;
                Device = null;
            }
        }

        public void BuffersResized(int width, int height)
        {
            lock (RenderSyncRoot)
            {
                InitScreenBuffers(width, height);
            }
        }

        public bool ContentThreadProc()
        {
            bool itemsPending = RenderableCache.ContentThreadProc();

            long esr = (EnvironmentMap != null) ? EnvironmentMap.VramUsage : 0;
            long dsr = (DeferredScene != null) ? DeferredScene.VramUsage : 0;
            long psr = (PostScene != null) ? PostScene.VramUsage : 0;
            long hsr = (HDRScene != null) ? HDRScene.VramUsage : 0;
            long usr = (Upscaler != null) ? Upscaler.VramUsage : 0;
            long vr = RenderableCache.GraphicsMemoryUseStat.TotalBytes + esr + dsr + psr + hsr + usr;
            GraphicsMemoryUseStat.SetBytes(vr);

            return itemsPending;
        }

        public void Render(DeviceContext ctx)
        {
            DeviceContext = ctx;

            RenderTimeStat.StartTimer();

            float elapsed = (float)FrameTimer.Elapsed.TotalSeconds;
            FrameTimer.Restart();
            FrameCount++;
            FrameCountElapsed += elapsed;
            if (FrameCountElapsed >= 0.5f)
            {
                FpsStat.SetCounter(FrameCount * 2);
                FrameCount = 0;
                FrameCountElapsed -= 0.5f;
            }
            if (elapsed > 0.2f) elapsed = 0.2f;
            CurrentElapsedTime = elapsed;
            CurrentFrame++;


            DXMan.ClearRenderTarget(ctx);


            if (Device == null)
            {
                return;//device could still be disposed at any point during rendering, but at least try not to make exceptions
            }


            BeginFrame(ctx);

            for (int i = 0; i < RenderViews.Count; i++)
            {
                RenderSceneView(RenderViews[i], ctx);
            }

            RenderFinalPass(ctx);

            for (int i = 0; i < OverlayViews.Count; i++)
            {
                RenderSceneView(OverlayViews[i], ctx);
            }


            RenderTimeStat.StopTimer();

            RenderableCache.RenderThreadSync(elapsed);
        }




        private void StartContentThread()
        {
            if (ContentThread != null) return;
            ContentThread = new Thread(new ThreadStart(() =>
            {
                ContentThreadRunning = true;
                while (DXMan.IsFormOpen()) //renderer content loop
                {
                    bool itemsPending = ContentThreadProc();
                    if (!itemsPending)
                    {
                        Thread.Sleep(1); //sleep if there's nothing to do
                    }
                }
                ContentThreadRunning = false;
            }));
            ContentThread.Priority = ThreadPriority.AboveNormal;
            ContentThread.Start();
        }

        private void WaitForContentThreadToStop()
        {
            int count = 0;
            while (ContentThreadRunning && (count < 5000))
            {
                Thread.Sleep(1);
                count++;
            }
        }








        private void InitScreenBuffers(int w, int h)
        {
            WindowWidth = w;
            WindowHeight = h;
            RenderWidth = w;
            RenderHeight = h;
            if (Upscaler != null)
            {
                Upscaler.CreateBuffers(WindowWidth, WindowHeight);
                RenderWidth = Upscaler.RenderWidth;
                RenderHeight = Upscaler.RenderHeight;
            }
            if (DeferredScene != null)//this will only be used when resizing, as it will be null on initial device creation
            {
                DeferredScene.CreateBuffers(RenderWidth, RenderHeight);
            }
            if (PostScene != null)
            {
                PostScene.CreateBuffers(RenderWidth, RenderHeight);
            }
            if (HDRScene != null)//also only when resizing
            {
                HDRScene.CreateBuffers(RenderWidth, RenderHeight);
            }
        }
        private void DisposeScreenBuffers()
        {
            if (DeferredScene != null)
            {
                DeferredScene.Dispose();
                DeferredScene = null;
            }
            if (PostScene != null)
            {
                PostScene.Dispose();
                PostScene = null;
            }
            if (HDRScene != null)
            {
                HDRScene.Dispose();
                HDRScene = null;
            }
            if (Upscaler != null)
            {
                Upscaler.Dispose();
                Upscaler = null;
            }
        }

        private void InitDeviceObjects()
        {
            RenderStates = new RenderStates(Device);
            RenderShapes = new RenderShapes(Device);
            CommonShaders.Load(Device);
        }
        private void DestroyDeviceObjects()
        {
            RenderStates.Dispose();
            RenderStates = null;
            RenderShapes.Dispose();
            RenderShapes = null;
            CommonShaders.Unload();

            if (EnvironmentMap != null)
            {
                EnvironmentMap.Dispose();
                EnvironmentMap = null;
            }
        }


        private void InitBuckets()
        {
            var c = (int)ShaderBucket._Count;
            RenderBuckets.Clear();
            for (int i = 0; i < c; i++)
            {
                RenderBuckets.Add(new RenderBucket((ShaderBucket)i));
            }
        }


        public void SceneThreadSync(List<Scene> scenes)
        {
            //create instance list for each of the views

            SyncTimeStat.StartTimer();

            var inst = new RenderableInst();

            RenderViews.Clear();
            OverlayViews.Clear();

            for (int s = 0; s < scenes.Count; s++)
            {
                var scene = scenes[s];
                if (scene.DontRender) continue;
                RenderableSceneView sceneAmb = null;
                RenderableSceneView sceneDir = null;
                RenderableSceneView screenView = null;
                for (int v = 0; v < scene.SceneViews.Count; v++)
                {
                    var view = scene.SceneViews[v];
                    if (view == null) continue;

                    if (view.RenderThreadSync() == false) continue;

                    RenderableSceneView root = null;
                    while (view != null)
                    {
                        var rview = RenderableCache.GetRenderableSceneView(view);
                        if (rview == null) break;
                        if (root == null) root = rview;

                        rview.Update(this, root);
                        
                        if (view.Light != null)
                        {
                            if ((sceneAmb == null) && (view.Light == scene.DefaultAmbientLight)) sceneAmb = rview;
                            if ((sceneDir == null) && (view.Light == scene.DefaultDirectionalLight)) sceneDir = rview;
                        }
                        if ((view.Type == SceneViewType.Screen) && (screenView == null)) screenView = rview;
                        var shadowView = (view.Type == SceneViewType.ShadowMap);

                        var lproji = rview.Projections.Count - 1;
                        for (int p = 0; p <= lproji; p++)
                        {
                            inst.Projection = p;
                            var rproj = rview.Projections[p];
                            var vproj = rproj.SceneProj;
                            var nproj = vproj.ChildProjection;
                            var nprojl = nproj?.Level;
                            var bgproj = vproj.Level.InBackground && (view.Type != SceneViewType.CubeMap);
                            var bglocs = vproj.Level.BackgroundLocals;
                            var bgcheck = bglocs != null;
                            var hidecheck = (nprojl != null) && (nprojl.HideWhenInside == true);
                            rproj.InBackground = bgproj;
                            for (int e = 0; e < vproj.Entities.Count; e++)
                            {
                                var ent = vproj.Entities[e];
                                var piece = ent.Piece;
                                if (piece == null) continue;
                                if (piece.Enabled == false) continue;
                                inst.EntityRef = ent;
                                inst.Piece = RenderableCache.GetRenderablePiece(piece);
                                if (inst.Piece == null) continue;
                                if (inst.Piece.RefreshReferences)
                                {
                                    //TODO: streamline this!
                                    var meshes = inst.Piece.AllMeshes;
                                    if (meshes != null)
                                    {
                                        for (int k = 0; k < meshes.Length; k++)
                                        {
                                            var rmesh = meshes[k];
                                            var mesh = rmesh.Mesh;
                                            if (mesh.Textures == null) continue;
                                            for (int i = 0; i < mesh.Textures.Length; i++)
                                            {
                                                var tex = mesh.Textures[i];
                                                if (tex == null) continue;
                                                if ((tex.Data == null) && (tex.SourceView == null)) continue;
                                                rmesh.Textures[i] = RenderableCache.GetRenderableTexture(tex);
                                            }
                                        }
                                    }
                                    if (inst.Piece.IsLoaded)
                                    {
                                        if (inst.Piece.AllRigs != null)
                                        {
                                            for (int r = 0; r < inst.Piece.AllRigs.Length; r++)
                                            {
                                                inst.Piece.AllRigs[r].Update(DeviceContext);
                                            }
                                        }
                                    }
                                }
                                inst.UpdateWorldMatrix(ent, vproj);
                                if (ent.NeedsRenderable)
                                {
                                    inst.Entity = RenderableCache.GetRenderableEntity(ent);
                                    if ((inst.Entity != null) && inst.Entity.RefreshReferences)
                                    {
                                        if (inst.Entity.Update(DeviceContext) == false) continue;
                                    }
                                }
                                else
                                {
                                    inst.Entity = null;
                                }
                                var lods = piece.Lods;
                                if (lods != null)
                                {
                                    if (ent.PieceLodOverride >= 0)
                                    {
                                        var lod = lods[ent.PieceLodOverride];
                                        if (lod == null) continue;
                                        inst.LodLevel = (uint)ent.PieceLodOverride;
                                    }
                                    else
                                    {
                                        for (uint l = 0; l < lods.Length; l++)
                                        {
                                            var lod = lods[l];
                                            if (lod == null) continue;
                                            inst.LodLevel = l;
                                            if (ent.CurrentDistance <= lod.LodDist) break;
                                        }
                                    }
                                    if (shadowView)
                                    {
                                        if ((piece.MinShadowLod >= 0) && (inst.LodLevel < piece.MinShadowLod))
                                        {
                                            inst.LodLevel = (uint)piece.MinShadowLod;
                                        }
                                        else if ((piece.MaxShadowLod >= 0) && (inst.LodLevel > piece.MaxShadowLod))
                                        {
                                            inst.LodLevel = (uint)piece.MaxShadowLod;
                                        }
                                    }
                                }
                                if (ent.RequireRenderThreadSync)
                                {
                                    ent.RenderThreadSync();
                                    ent.RequireRenderThreadSync = false;
                                }
                                if (bgproj)
                                {
                                    if ((bgcheck == false) || (bglocs.Contains(ent) == false) || (ent == nprojl)) continue;//skip rendering entities unless they are bglocals
                                }
                                if (hidecheck && (ent == nprojl)) continue;//skip rendering this entity if inside the level
                                rproj.Renderables.Add(inst);
                            }
                            for (int l = 0; l < vproj.Lights.Count; l++)
                            {
                                var ent = vproj.Lights[l];
                                if (ent == null) continue;
                                if (ent.Lights == null) continue;
                                inst.Piece = RenderableCache.GetRenderablePiece(ent.Piece);
                                if (inst.Piece == null) continue;
                                inst.WorldMatrix = ent.WorldTransform;
                                inst.WorldMatrix.Translation -= view.LocalProjection.Params.Position; //make it camera relative
                                inst.EntityRef = ent;
                                inst.Entity = RenderableCache.GetRenderableEntity(ent);
                                inst.Entity?.UpdateLights(RenderableCache);
                                rproj.Lights.Add(inst);
                            }
                            if (bgproj)
                            {
                                rproj.Lights.Clear();
                            }
                        }

                        if (view.Type == SceneViewType.Overlay)
                        {
                            OverlayViews.Add(rview);
                        }
                        else
                        {
                            RenderViews.Add(rview);
                        }

                        view = view.Cascade;
                    }
                }

                if (screenView != null)
                {
                    screenView.DefaultCSMShadowmap = EnableShadows.GetBool() ? sceneDir?.Shadowmap : null;
                    screenView.EnvironmentMap = EnvironmentMap;
                    screenView.Params.Width = RenderWidth;//these need to be manually refreshed here,
                    screenView.Params.Height = RenderHeight;//in case of upscaling
                }
                if (sceneAmb != null)
                {
                    sceneAmb.EnvironmentMap = EnvironmentMap;
                }

            }

            RenderViews.Sort((a, b) => a.Params.Order.CompareTo(b.Params.Order));
            OverlayViews.Sort((a, b) => a.Params.Order.CompareTo(b.Params.Order));


            SyncTimeStat.StopTimer();
        }


        private void BeginFrame(DeviceContext context)
        {
            RenderedEntitiesStat.NewFrame();
            RenderedMeshesStat.NewFrame();
            RenderedLightsStat.NewFrame();
            RenderedViewsStat.NewFrame();

            if (Upscaler == null)
            {
                Upscaler = new Upscaler(this, WindowWidth, WindowHeight);
                RenderWidth = Upscaler.RenderWidth;
                RenderHeight = Upscaler.RenderHeight;
            }

            if (EnableHDRRendering.GetBool() && (HDRScene == null))
            {
                HDRScene = new HDRScene(Device, RenderWidth, RenderHeight, MultiSampleCount.GetInt(), MultiSampleQuality.GetInt());
            }
            if (!EnableHDRRendering.GetBool() && (HDRScene != null))
            {
                HDRScene.Dispose();
                HDRScene = null;
            }
            if (HDRScene != null)
            {
                HDRScene.Clear(context);
                HDRScene.ClearDepth(context);
                HDRScene.EnsureShader(this);
            }

            if (EnableDeferredShading.GetBool() && (DeferredScene == null))
            {
                DeferredScene = new DeferredScene(Device, RenderWidth, RenderHeight, SuperSampleCount.GetInt(), MultiSampleCount.GetInt());
            }
            if (!EnableDeferredShading.GetBool() && (DeferredScene != null))
            {
                DeferredScene.Dispose();
                DeferredScene = null;
            }
            if (DeferredScene != null)
            {
                DeferredScene.Clear(context);
                DeferredScene.ClearDepth(context);
                DeferredScene.EnsureShader(this);
            }

            if (EnablePostProcessing.GetBool() && (PostScene == null))
            {
                PostScene = new PostScene(Device, RenderWidth, RenderHeight, SuperSampleCount.GetInt(), MultiSampleCount.GetInt());
                PostScene.Renderer = this;
            }
            if (!EnablePostProcessing.GetBool() && (PostScene != null))
            {
                PostScene.Dispose();
                PostScene = null;
            }
            if (PostScene != null)
            {
                PostScene.ClearPrimary(context);
                PostScene.EnsureShader(this);
            }

            if (EnableEnvironmentMap.GetBool() && (EnvironmentMap == null))
            {
                EnvironmentMap = new EnvironmentMap(Device);
                EnvironmentMap.Initialise(this, context);
            }
            if (!EnableEnvironmentMap.GetBool() && (EnvironmentMap != null))
            {
                EnvironmentMap.Dispose();
                EnvironmentMap = null;
            }
            if (EnvironmentMap != null)
            {
                EnvironmentMap.EnsureShader(this);
            }

        }

        private void RenderSceneView(RenderableSceneView view, DeviceContext context)
        {
            var viewType = view.Type;
            bool isscreen = (viewType == SceneViewType.Screen);
            bool isoverlay = (viewType == SceneViewType.Overlay);
            bool isshadowmap = (viewType == SceneViewType.ShadowMap);
            bool renderlights = (viewType != SceneViewType.ShadowMap) && (view.Shading == SceneViewShading.Deferred);
            var buckets = ShaderBuckets.GetBuckets(viewType);
            var bucketFlags = ShaderBuckets.GetFlags(viewType);
            var lightbucket = RenderBuckets[(int)ShaderBucket.Lighting];
            var ok = true;

            RenderedViewsStat.IncrementCounter();

            for (int i = 0; i < RenderBuckets.Count; i++)
            {
                RenderBuckets[i].Clear();
            }

            if (isscreen)
            {
                view.HDRScene = HDRScene;
                view.PostScene = PostScene;
                view.DeferredScene = DeferredScene;
                view.Params.Shading = (DeferredScene != null) ? SceneViewShading.Deferred : SceneViewShading.Forward;
            }
            if (isoverlay)
            {
                view.PostScene = PostScene;
                view.DeferredScene = DeferredScene;
            }

            var meshinst = new RenderableMeshInst();
            for (int p = 0; p < view.Projections.Count; p++)
            {
                var proj = view.Projections[p];
                RenderedEntitiesStat.AddCounter(proj.Renderables.Count);
                for (int i = 0; i < proj.Renderables.Count; i++)
                {
                    meshinst.Inst = proj.Renderables[i];
                    var shadero = meshinst.Inst.Entity?.ShaderOverride;
                    var piece = meshinst.Inst.Piece;
                    if ((piece == null) || (piece.IsLoaded == false))
                    {
                        ok = false;
                        continue;
                    }
                    if (piece.Models == null) continue;

                    var lod = meshinst.Inst.LodLevel;
                    if (lod >= piece.Models.Length) continue;

                    var models = piece.Models[lod];
                    if (models == null) continue;

                    meshinst.Inst.UpdateViewProjMatrices(proj);//doing these matrix multiplications here because it's better than doing it in SceneThreadSync

                    for (int j = 0; j < models.Length; j++)
                    {
                        var model = models[j];
                        if (model == null) continue;
                        if (model.Meshes == null) continue;
                        if (model.Model == null) continue;
                        if (model.Model.RenderInView(viewType) == false) continue;

                        for (int k = 0; k < model.Meshes.Length; k++)
                        {
                            var mesh = model.Meshes[k];
                            if (mesh == null) continue;
                            if (mesh.Mesh == null) continue;
                            if (mesh.Mesh.Enabled == false) continue;
                            if (isshadowmap && mesh.Mesh.DontCastShadows) continue;

                            var shader = mesh.Shader;
                            var b = (int)mesh.ShaderBucket;
                            if (shadero != null)
                            {
                                shader = shadero.Shader;
                                b = (int)shadero.ShaderBucket;
                            }
                            if (shader == null) continue;
                            if (bucketFlags[b] == false) continue;//filter out meshes that won't be rendered anyway

                            var batch = RenderBuckets[b].EnsureBatch(shader);
                            meshinst.Mesh = mesh;
                            batch.Meshes.Add(meshinst);
                        }
                    }
                }
                if (renderlights)
                {
                    for (int i = 0; i < proj.Lights.Count; i++)
                    {
                        meshinst.Inst = proj.Lights[i];
                        var ent = meshinst.Inst.Entity;
                        if (ent == null) continue;
                        var lights = ent.Lights;
                        if (lights == null) continue;
                        for (int j = 0; j < lights.Length; j++)
                        {
                            var light = lights[j];
                            if (light.Params.Disabled) continue;
                            var shader = light.Shader;
                            if (shader == null) continue;
                            RenderedLightsStat.IncrementCounter();
                            var batch = lightbucket.EnsureBatch(shader);
                            meshinst.Light = light;
                            meshinst.Mesh = RenderShapes.GetLightMesh(light.Params.Type);
                            batch.Meshes.Add(meshinst);
                        }
                    }
                    meshinst.Light = null;
                }
            }


            if (view.IsLoaded == false) return;

            SetViewRenderTarget(context, view);


            for (int i = 0; i < buckets.Length; i++)
            {
                var b = buckets[i];
                var bucket = RenderBuckets[(int)b];
                var setStates = false;

                if (isshadowmap)
                {
                    if ((view.CascadeRoot != null) && (view.CascadeRoot.Shadowmap != null))
                    {
                        context.Rasterizer.State = view.CascadeRoot.Shadowmap.DepthRenderRS;
                        context.OutputMerger.BlendState = RenderStates.BSDefault;
                        context.OutputMerger.DepthStencilState = view.CascadeRoot.Shadowmap.DepthRenderDS;
                    }
                    else
                    { break; }
                }
                else if (isoverlay)
                {
                    SetShaderState(context, ShaderState.FromOverlayShaderBucket(b), true);
                    DXMan.ClearDepth(context);
                }
                else
                {
                    setStates = true;
                    if (b == ShaderBucket.Lighting)
                    {
                        if (view.DeferredScene != null)
                        {
                            view.DeferredScene.LightingPrePass(this, context, view);//also sets scene colour render target for lights
                        }
                        setStates = false;//note: depth state can get changed on a per-light basis
                    }
                    else if ((b == ShaderBucket.Atmosphere) || (b == ShaderBucket.CloudAndFog2))
                    {
                        if ((view.DeferredScene == null) && (view.HDRScene != null))
                        {
                            view.HDRScene.ResolvePrimaryMS(context, null);//resolve the HDRScene multisampled primary buffer to the main one for the atmosphere, otherwise it's done later before tone mapping
                        }
                    }
                    else if (b == ShaderBucket.Translucency)
                    {
                        if (view.DeferredScene != null)
                        {
                            view.DeferredScene.TranslucencyPrePass(this, context, view);
                        }
                    }

                    SetShaderState(context, ShaderState.FromShaderBucket(b), true);
                }


                ok = RenderBucketMeshes(context, bucket, view, setStates) && ok;
            }

            if (isscreen)
            {
                DeferredScene?.RenderDebugOutput(this, context);
            }

            view.RenderComplete(this, context, ok);
        }

        private bool RenderBucketMeshes(DeviceContext context, RenderBucket bucket, RenderableSceneView view, bool setStates)
        {
            var batches = bucket.Batches;
            if (batches.Count == 0) return true;

            var ok = true;
            for (int b = 0; b < batches.Count; b++)
            {
                var batch = batches[b];
                var meshes = batch.Meshes;
                if (meshes.Count == 0) continue;

                var rs = RenderableCache.GetRenderableShader(batch.Shader);
                if ((rs == null) || (rs.IsLoaded == false))
                {
                    ok = false;
                    continue;
                }

                batch.RenderableShader = rs;

                var s = rs.Shader;

                if (s.BeginBucket(context, view) == false)
                {
                    ok = false;
                    continue;
                }

                RenderableMesh mesh = null;
                var li = meshes.Count - 1;
                var rev = s.DrawBackToFront;
                for (int i = 0; i <= li; i++)
                {
                    var ii = rev ? (li - i) : i;
                    ref var inst = ref meshes[ii];
                    if (mesh != inst.Mesh)
                    {
                        mesh = inst.Mesh;
                        if (s.UpdateMeshVars(mesh) == false)
                        {
                            ok = false;
                            continue;
                        }
                        if (setStates)
                        {
                            SetShaderState(context, mesh.ShaderState);
                        }
                    }
                    if (s.Render(context, view, ref inst))
                    {
                        RenderedMeshesStat.IncrementCounter();
                    }
                    else
                    {
                        ok = false;
                    }
                }

                if (s.EndBucket(context, view) == false)
                {
                    ok = false;
                }

            }

            return ok;
        }

        private void RenderFinalPass(DeviceContext context)
        {
            SetShaderState(context, ShaderState.SolidNoDepth, true);

            if (HDRScene != null)
            {
                if ((DeferredScene?.SSAASampleCount ?? 1) > 1)
                {
                    HDRScene.SetPrimary(context);
                    DeferredScene.SSAAPass(this, context);
                }

                HDRScene.Render(this, CurrentElapsedTime, DeferredScene);
            }
            else if (DeferredScene != null)
            {
                SetSceneOutputRenderTarget(context);
                DeferredScene.SSAAPass(this, context);
            }

            if (Upscaler != null)
            {
                Upscaler.Process(context);
            }

        }



        public void SetViewRenderTarget(DeviceContext context, RenderableSceneView view, bool clear = true)
        {
            bool isscreen = (view.Type == SceneViewType.Screen);
            bool isoverlay = (view.Type == SceneViewType.Overlay);
            if (isoverlay || (isscreen && (view.HDRScene == null) && (view.DeferredScene == null)))
            {
                DXMan.SetDefaultRenderTarget(context); //HDR+deferred disabled, rendering direct to screen buffer
            }
            else
            {
                if (clear && !isscreen)
                {
                    view.ClearRenderTargets(context);
                }
                view.SetPrimaryRenderTarget(context);
            }
        }
        public void SetSceneColourRenderTarget(DeviceContext context, RenderableSceneView view)
        {
            if (view.DeferredScene != null)
            {
                view.DeferredScene?.SetSceneColour(context);
            }
            else
            {
                SetViewRenderTarget(context, view, false);
            }
        }
        public void SetSceneOutputRenderTarget(DeviceContext context)
        {
            //this sets the final output render target for the main scene, before upscaling
            if (Upscaler != null)
            {
                Upscaler.SetPrimaryRenderTarget(context);
            }
            else
            {
                DXMan.SetDefaultRenderTarget(context);
            }
        }

        public void CopyDirect(DeviceContext context, ShaderResourceView from)
        {
            var cs = CommonShaders;
            var fq = RenderShapes.FullscreenQuad;
            SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(cs.CopyDirectPS.Shader);
            context.PixelShader.SetShaderResource(0, from);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
        }
        public void CopyDirectMS(DeviceContext context, ShaderResourceView from)
        {
            var cs = CommonShaders;
            var fq = RenderShapes.FullscreenQuad;
            SetShaderState(context, ShaderState.SolidNoBlendNoDepth, true);
            context.VertexShader.Set(cs.EmptyVS.Shader);
            context.PixelShader.Set(cs.CopyDirectPSMS.Shader);
            context.PixelShader.SetShaderResource(0, from);
            context.InputAssembler.InputLayout = cs.EmptyVS.GetInputLayout(Device, fq.VertexLayout);
            fq.Render(context);
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetShaderState(DeviceContext context, in ShaderState state)
        {
            if (state.PackedVal == CurrentShaderState.PackedVal) return;
            if (state.RasterState != CurrentShaderState.RasterState)
            {
                context.Rasterizer.State = RenderStates.GetRS(state.RasterState);
                CurrentShaderState.RasterState = state.RasterState;
                CurrentShaderState.UpdatePackedVal();
            }
            if (state.BlendState != CurrentShaderState.BlendState)
            {
                context.OutputMerger.BlendState = RenderStates.GetBS(state.BlendState);
                CurrentShaderState.BlendState = state.BlendState;
                CurrentShaderState.UpdatePackedVal();
            }
            if (state.DepthState != CurrentShaderState.DepthState)
            {
                context.OutputMerger.DepthStencilState = RenderStates.GetDS(state.DepthState);
                CurrentShaderState.DepthState = state.DepthState;
                CurrentShaderState.UpdatePackedVal();
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetShaderState(DeviceContext context, in ShaderState state, bool force)
        {
            if (force == false)
            {
                SetShaderState(context, state);
                return;
            }
            context.Rasterizer.State = RenderStates.GetRS(state.RasterState);
            context.OutputMerger.BlendState = RenderStates.GetBS(state.BlendState);
            context.OutputMerger.DepthStencilState = RenderStates.GetDS(state.DepthState);
            CurrentShaderState = state;
        }


    }



    public class RenderBucket
    {
        public ShaderBucket ID;
        public Dictionary<Shader, RenderBatch> BatchDict = new();
        public List<RenderBatch> Batches = new();
        public bool SortBatches;

        public RenderBucket(ShaderBucket id)
        {
            ID = id;
        }
        public void Clear()
        {
            for (int i = 0; i < Batches.Count; i++)
            {
                Batches[i].Clear();
            }
        }

        public RenderBatch EnsureBatch(Shader shader)
        {
            RenderBatch batch;
            if (!BatchDict.TryGetValue(shader, out batch))
            {
                batch = new RenderBatch(shader);
                BatchDict.Add(shader, batch);
                Batches.Add(batch);
                if (batch.Order != 0) SortBatches = true;
                if (SortBatches)
                {
                    Batches.Sort((a, b) => a.Order.CompareTo(b.Order));
                }
            }
            return batch;
        }

        public override string ToString()
        {
            return ID.ToString() + " (Count: " + Batches.Count.ToString() + ")";
        }
    }

    public class RenderBatch
    {
        public int Order;
        public Shader Shader;
        public RenderableShader RenderableShader;
        public RenderList<RenderableMeshInst> Meshes = new();

        public RenderBatch(Shader shader)
        {
            Shader = shader;
            Order = shader.Order;
        }

        public void Clear()
        {
            Meshes.Clear();
        }

    }

    public class RenderList<T> where T : struct
    {
        //this maybe improves performance and GC pressure for high-frequency lists, compared to List<T>
        public T[] Items;
        public int Count;
        public int Capacity;

        public RenderList()
        {
            Capacity = 50;
            Items = new T[Capacity];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            if (Count >= Capacity)
            {
                Capacity *= 2;
                Array.Resize(ref Items, Capacity);
            }
            Items[Count] = item;
            Count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            //make sure all old items are actually cleared, so GC can free them if needed!
            for (int i = 0; i < Count; i++)
            {
                Items[i] = default;
            }
            Count = 0;
        }

        public ref T this[int i]
        {
            get
            {
                return ref Items[i];
            }
        }
    }


    public class RenderStates
    {
        //commonly used render state objects for the renderer to use
        public RasterizerState RSSolid;
        public RasterizerState RSWireframe;
        public RasterizerState RSSolidScissor;
        public RasterizerState RSSolidDblSided;
        public RasterizerState RSSolidClockwise;
        public RasterizerState RSWireframeDblSided;
        public BlendState BSPremultAlpha;
        public BlendState BSPremultAlphaBlend;
        public BlendState BSDisabled;
        public BlendState BSDefault;
        public BlendState BSAlpha;
        public BlendState BSAdd;
        public DepthStencilState DSEnabled;
        public DepthStencilState DSDisableAll;
        public DepthStencilState DSDisableComp;
        public DepthStencilState DSDisableWrite;
        public DepthStencilState DSDisableWriteRev;
        public SamplerState SSClampPoint;
        public SamplerState SSClampLinear;
        public SamplerState SSClampAnisotropic;
        public SamplerState SSWrapPoint;
        public SamplerState SSWrapLinear;
        public SamplerState SSWrapAnisotropic;


        public RenderStates(Device device)
        {
            RasterizerStateDescription rsd = new RasterizerStateDescription()
            {
                CullMode = CullMode.Back,
                DepthBias = 0,
                DepthBiasClamp = 0.0f,
                FillMode = FillMode.Solid,
                IsAntialiasedLineEnabled = true,
                IsDepthClipEnabled = true,
                IsFrontCounterClockwise = true,
                IsMultisampleEnabled = true,
                IsScissorEnabled = false,
                SlopeScaledDepthBias = 0.0f
            };
            RSSolid = new RasterizerState(device, rsd);
            rsd.IsScissorEnabled = true;
            RSSolidScissor = new RasterizerState(device, rsd);
            rsd.IsScissorEnabled = false;
            rsd.FillMode = FillMode.Wireframe;
            RSWireframe = new RasterizerState(device, rsd);
            rsd.CullMode = CullMode.None;
            RSWireframeDblSided = new RasterizerState(device, rsd);
            rsd.FillMode = FillMode.Solid;
            RSSolidDblSided = new RasterizerState(device, rsd);
            rsd.CullMode = CullMode.Back;
            rsd.IsFrontCounterClockwise = false;
            RSSolidClockwise = new RasterizerState(device, rsd);



            BlendStateDescription bsd = new BlendStateDescription()
            {
                AlphaToCoverageEnable = false,//true,
                IndependentBlendEnable = false,
            };
            bsd.RenderTarget[0].AlphaBlendOperation = BlendOperation.Add;
            bsd.RenderTarget[0].BlendOperation = BlendOperation.Add;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[0].DestinationBlend = BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[0].IsBlendEnabled = true;
            bsd.RenderTarget[0].RenderTargetWriteMask = ColorWriteMaskFlags.All;
            bsd.RenderTarget[0].SourceAlphaBlend = BlendOption.One;
            bsd.RenderTarget[0].SourceBlend = BlendOption.SourceAlpha;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            BSDefault = new BlendState(device, bsd);

            bsd.AlphaToCoverageEnable = true;
            BSAlpha = new BlendState(device, bsd);

            bsd.AlphaToCoverageEnable = false;
            bsd.RenderTarget[0].DestinationBlend = BlendOption.One;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.One;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            BSAdd = new BlendState(device, bsd);

            bsd.RenderTarget[0].SourceBlend = BlendOption.One;
            bsd.RenderTarget[0].DestinationBlend = BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[0].SourceAlphaBlend = BlendOption.Zero;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.One;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            BSPremultAlpha = new BlendState(device, bsd);

            bsd.RenderTarget[0].SourceAlphaBlend = BlendOption.One;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.InverseSourceAlpha;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            BSPremultAlphaBlend = new BlendState(device, bsd);

            bsd.RenderTarget[0].SourceBlend = BlendOption.One;
            bsd.RenderTarget[0].DestinationBlend = BlendOption.Zero;
            bsd.RenderTarget[0].SourceAlphaBlend = BlendOption.One;
            bsd.RenderTarget[0].DestinationAlphaBlend = BlendOption.Zero;
            bsd.RenderTarget[0].IsBlendEnabled = false;
            bsd.RenderTarget[1] = bsd.RenderTarget[0];
            bsd.RenderTarget[2] = bsd.RenderTarget[0];
            bsd.RenderTarget[3] = bsd.RenderTarget[0];
            BSDisabled = new BlendState(device, bsd);


            DepthStencilStateDescription dsd = new DepthStencilStateDescription()
            {
                BackFace = new DepthStencilOperationDescription()
                {
                    Comparison = Comparison.GreaterEqual,
                    DepthFailOperation = StencilOperation.Zero,
                    FailOperation = StencilOperation.Zero,
                    PassOperation = StencilOperation.Zero,
                },
                DepthComparison = Comparison.GreaterEqual,
                DepthWriteMask = DepthWriteMask.All,
                FrontFace = new DepthStencilOperationDescription()
                {
                    Comparison = Comparison.GreaterEqual,
                    DepthFailOperation = StencilOperation.Zero,
                    FailOperation = StencilOperation.Zero,
                    PassOperation = StencilOperation.Zero
                },
                IsDepthEnabled = true,
                IsStencilEnabled = false,
                StencilReadMask = 0,
                StencilWriteMask = 0
            };
            DSEnabled = new DepthStencilState(device, dsd);
            dsd.DepthWriteMask = DepthWriteMask.Zero;
            DSDisableWrite = new DepthStencilState(device, dsd);
            dsd.DepthComparison = Comparison.LessEqual;
            DSDisableWriteRev = new DepthStencilState(device, dsd);
            dsd.DepthComparison = Comparison.Always;
            dsd.DepthWriteMask = DepthWriteMask.All;
            DSDisableComp = new DepthStencilState(device, dsd);
            dsd.DepthWriteMask = DepthWriteMask.Zero;
            dsd.IsDepthEnabled = false;
            DSDisableAll = new DepthStencilState(device, dsd);


            ColourF b = new ColourF(0.0f, 0.0f, 0.0f, 0.0f);
            Comparison c = Comparison.Always;
            SSWrapPoint = DXUtility.CreateSamplerState(device, TextureAddressMode.Wrap, b, c, Filter.MinMagMipPoint, 0, 1.0f, 1.0f, 0.0f);
            SSClampPoint = DXUtility.CreateSamplerState(device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipPoint, 0, 1.0f, 1.0f, 0.0f);
            SSWrapLinear = DXUtility.CreateSamplerState(device, TextureAddressMode.Wrap, b, c, Filter.MinMagMipLinear, 0, float.MaxValue, 0.0f, 0.0f);
            SSClampLinear = DXUtility.CreateSamplerState(device, TextureAddressMode.Clamp, b, c, Filter.MinMagMipLinear, 0, float.MaxValue, 0.0f, 0.0f);
            SSWrapAnisotropic = DXUtility.CreateSamplerState(device, TextureAddressMode.Wrap, b, c, Filter.Anisotropic, 8, float.MaxValue, 0.0f, 0.0f);
            SSClampAnisotropic = DXUtility.CreateSamplerState(device, TextureAddressMode.Clamp, b, c, Filter.Anisotropic, 8, float.MaxValue, 0.0f, 0.0f);
        }
        public void Dispose()
        {
            SSWrapPoint.Dispose();
            SSClampPoint.Dispose();
            SSWrapLinear.Dispose();
            SSClampLinear.Dispose();
            SSWrapAnisotropic.Dispose();
            SSClampAnisotropic.Dispose();
            DSDisableWriteRev.Dispose();
            DSDisableWrite.Dispose();
            DSDisableComp.Dispose();
            DSDisableAll.Dispose();
            DSEnabled.Dispose();
            BSPremultAlpha.Dispose();
            BSPremultAlphaBlend.Dispose();
            BSDisabled.Dispose();
            BSDefault.Dispose();
            BSAlpha.Dispose();
            BSAdd.Dispose();
            RSSolid.Dispose();
            RSWireframe.Dispose();
            RSSolidScissor.Dispose();
            RSSolidDblSided.Dispose();
            RSSolidClockwise.Dispose();
            RSWireframeDblSided.Dispose();
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RasterizerState GetRS(ShaderState.Raster rs)
        {
            switch (rs)
            {
                default:
                case ShaderState.Raster.Solid: return RSSolid;
                case ShaderState.Raster.SolidCW: return RSSolidClockwise;
                case ShaderState.Raster.SolidDS: return RSSolidDblSided;
                case ShaderState.Raster.SolidScissor: return RSSolidScissor;
                case ShaderState.Raster.Wireframe: return RSWireframe;
                case ShaderState.Raster.WireframeDS: return RSWireframeDblSided;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public BlendState GetBS(ShaderState.Blend bs)
        {
            switch (bs)
            {
                default:
                case ShaderState.Blend.Default: return BSDefault;
                case ShaderState.Blend.Alpha: return BSAlpha;
                case ShaderState.Blend.Add: return BSAdd;
                case ShaderState.Blend.PremultAlpha: return BSPremultAlpha;
                case ShaderState.Blend.PremultAlphaBlend: return BSPremultAlphaBlend;
                case ShaderState.Blend.Disabled: return BSDisabled;
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DepthStencilState GetDS(ShaderState.Depth ds)
        {
            switch (ds)
            {
                default:
                case ShaderState.Depth.Enabled: return DSEnabled;
                case ShaderState.Depth.DisableAll: return DSDisableAll;
                case ShaderState.Depth.DisableComp: return DSDisableComp;
                case ShaderState.Depth.DisableWrite: return DSDisableWrite;
                case ShaderState.Depth.DisableWriteRev: return DSDisableWriteRev;
            }
        }

    }

    public class RenderShapes
    {
        //commonly used primitive shape meshes for the renderer to use
        public RenderableMesh FullscreenQuad;
        public RenderableMesh UnsignedQuad;
        public RenderableMesh LightCone;
        public RenderableMesh LightSphere;
        public RenderableMesh LightCapsule;
        public RenderableMesh InvertedCube;


        public RenderShapes(Device device)
        {
            FullscreenQuad = CreateRenderable(device, Shape.CreateQuad(true, true, 1.0f));
            UnsignedQuad = CreateRenderable(device, Shape.CreateQuad(false, false, 1.0f));
            LightCone = CreateRenderable(device, Light.GetSpotMesh());
            LightSphere = CreateRenderable(device, Light.GetPointMesh());
            LightCapsule = CreateRenderable(device, Light.GetCapsuleMesh());
            InvertedCube = CreateRenderable(device, Shape.CreateCube(true, true, 1.0f));
        }
        public void Dispose()
        {
            FullscreenQuad.Unload(); FullscreenQuad = null;
            UnsignedQuad.Unload(); UnsignedQuad = null;
            LightCone.Unload(); LightCone = null;
            LightSphere.Unload(); LightSphere = null;
            LightCapsule.Unload(); LightCapsule = null;
            InvertedCube.Unload(); InvertedCube = null;
        }



        public RenderableMesh GetLightMesh(LightType type)
        {
            switch (type)
            {
                default: 
                case LightType.Ambient:
                case LightType.Directional:
                    return FullscreenQuad;
                case LightType.Spot:
                    return LightCone;
                case LightType.Point:
                    return LightSphere;
                case LightType.Capsule:
                    return LightCapsule;
            }
        }



        private RenderableMesh CreateRenderable(Device d, Mesh m)
        {
            var r = new RenderableMesh();
            r.Init(null, m);
            r.Load(d);
            return r;
        }
    }


}
