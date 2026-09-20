using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using SharpDX.Direct3D11;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace CodeX.Core.Rendering
{
    public class RenderableCache
    {
        public Renderer Renderer;
        public double CurrentTime = 0; //total elapsed frame time, only counts when app is rendering 
        public DateTime LastUpdate = DateTime.UtcNow;
        public DateTime LastUnload = DateTime.UtcNow;
        public int MaxItemsPerLoop = 1; //to keep things flowing

        private RenderableCacheLookup[] AllLookups;
        private RenderableCacheLookup<SceneView, RenderableSceneView> SceneViews;
        private RenderableCacheLookup<Shader, RenderableShader> Shaders;
        private RenderableCacheLookup<Piece, RenderablePiece> Pieces;
        private RenderableCacheLookup<Entity, RenderableEntity> Entities;
        private RenderableCacheLookup<Texture, RenderableTexture> Textures;
        private Dictionary<TextureSampler, SamplerState> Samplers;

        private static Setting CacheTime = Settings.Register("Render.CacheTime", SettingType.Float, 1.0f, true); //seconds to keep something that's not used
        private static Setting CacheUnloadTime = Settings.Register("Render.CacheUnloadTime", SettingType.Float, 0.1f); //seconds between running unload cycles
        private static Setting SceneViewCacheSize = Settings.Register("Render.SceneViewCacheSize", SettingType.Long, 2147483648L, true); //2GB
        private static Setting ShaderCacheSize = Settings.Register("Render.ShaderCacheSize", SettingType.Long, 104857600L, true); //100MB
        private static Setting PieceCacheSize = Settings.Register("Render.PieceCacheSize", SettingType.Long, 1073741824L, true); //1GB
        private static Setting EntityCacheSize = Settings.Register("Render.EntityCacheSize", SettingType.Long, 104857600L, true); //100MB
        private static Setting TextureCacheSize = Settings.Register("Render.TextureCacheSize", SettingType.Long, 2147483648L, true); //2GB

        public Statistic GraphicsMemoryUseStat = Statistics.Register("RenderableCache.GraphicsMemoryUse", StatisticType.Memory);
        public Statistic ItemCountStat = Statistics.Register("RenderableCache.ItemCount", StatisticType.Counter);
        public Statistic QueueLengthStat = Statistics.Register("RenderableCache.QueueLength", StatisticType.Counter);
        public Statistic SceneViewCountStat = Statistics.Register("RenderableCache.SceneViewCount", StatisticType.Counter);
        public Statistic ShaderCountStat = Statistics.Register("RenderableCache.ShaderCount", StatisticType.Counter);
        public Statistic PieceCountStat = Statistics.Register("RenderableCache.PieceCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("RenderableCache.EntityCount", StatisticType.Counter);
        public Statistic TextureCountStat = Statistics.Register("RenderableCache.TextureCount", StatisticType.Counter);


        public RenderableCache(Renderer renderer)
        {
            Renderer = renderer;
            double ct = CacheTime.GetFloat();
            SceneViews = new RenderableCacheLookup<SceneView, RenderableSceneView>(SceneViewCacheSize.GetLong(), ct, renderer);
            Shaders = new RenderableCacheLookup<Shader, RenderableShader>(ShaderCacheSize.GetLong(), ct, renderer);
            Pieces = new RenderableCacheLookup<Piece, RenderablePiece>(PieceCacheSize.GetLong(), ct, renderer);
            Entities = new RenderableCacheLookup<Entity, RenderableEntity>(EntityCacheSize.GetLong(), ct, renderer);
            Textures = new RenderableCacheLookup<Texture, RenderableTexture>(TextureCacheSize.GetLong(), ct, renderer);
            Samplers = new Dictionary<TextureSampler, SamplerState>();
            AllLookups = new RenderableCacheLookup[] 
            {
                SceneViews,
                Shaders,
                Pieces,
                Entities,
                Textures,
            };
        }

        private object UpdateSyncRoot = new object();

        private Device CurrentDevice;


        public void OnDeviceCreated(Device device)
        {
            CurrentDevice = device;
        }
        public void OnDeviceDestroyed()
        {
            CurrentDevice = null;

            for (int i = 0; i < AllLookups.Length; i++)
            {
                AllLookups[i].Clear();
            }

            foreach (var kvp in Samplers)
            {
                kvp.Value.Dispose();
            }
            Samplers.Clear();

        }

        public bool ContentThreadProc()
        {
            if (CurrentDevice == null) return false; //can't do anything with no device

            Monitor.Enter(UpdateSyncRoot);

            var now = DateTime.UtcNow;
            var deltat = (now - LastUpdate).TotalSeconds;
            var unloadt = (now - LastUnload).TotalSeconds;
            bool doUnload = (unloadt > CacheUnloadTime.GetFloat()) && (deltat < 0.25);
            bool itemsStillPending = false;
            long gmemory = 0;
            int itemcount = 0;
            int qlength = 0;


            for (int i = 0; i < AllLookups.Length; i++)
            {
                var l = AllLookups[i];

                //load the queued items if possible
                int c = l.LoadProc(CurrentDevice, MaxItemsPerLoop);

                itemsStillPending = itemsStillPending || (c >= MaxItemsPerLoop);

                if (doUnload) //don't try the unload on every loop... or when really busy
                {
                    //unload items that haven't been used in longer than the cache period.
                    l.UnloadProc();
                }

                gmemory += l.CacheUse;
                itemcount += l.CurrentLoadedCount;
                qlength += l.QueueLength;
            }

            GraphicsMemoryUseStat.SetBytes(gmemory);
            ItemCountStat.SetCounter(itemcount);
            QueueLengthStat.SetCounter(qlength);
            SceneViewCountStat.SetCounter(SceneViews.CurrentLoadedCount);
            ShaderCountStat.SetCounter(Shaders.CurrentLoadedCount);
            PieceCountStat.SetCounter(Pieces.CurrentLoadedCount);
            EntityCountStat.SetCounter(Entities.CurrentLoadedCount);
            TextureCountStat.SetCounter(Textures.CurrentLoadedCount);


            if (doUnload)
            {
                LastUnload = DateTime.UtcNow;
            }

            LastUpdate = DateTime.UtcNow;

            Monitor.Exit(UpdateSyncRoot);

            return itemsStillPending;
        }

        public void RenderThreadSync(float elapsed)
        {
            CurrentTime += elapsed;
            for (int i = 0; i < AllLookups.Length; i++)
            {
                AllLookups[i].RenderThreadSync(CurrentDevice, CurrentTime);
            }
        }

        public RenderableSceneView GetRenderableSceneView(SceneView view)
        {
            return SceneViews.GetImmediate(view, CurrentDevice);
        }
        public RenderableShader GetRenderableShader(Shader shader)
        {
            return Shaders.GetImmediate(shader, CurrentDevice);
        }
        public RenderablePiece GetRenderablePiece(Piece piece)
        {
            if (piece == null) return null;
            var p = piece.ImmediateLoad ? Pieces.GetImmediate(piece, CurrentDevice) : Pieces.Get(piece);
            return p;
        }
        public RenderableEntity GetRenderableEntity(Entity entity)
        {
            return Entities.GetImmediate(entity, CurrentDevice);
        }
        public RenderableTexture GetRenderableTexture(Texture texture)
        {
            var tex = texture.ImmediateLoad ? Textures.GetImmediate(texture, CurrentDevice) : Textures.Get(texture);
            tex.Sampler = GetSamplerState(texture.Sampler);
            if (texture.SourceView != null)
            {
                tex.SourceView = GetRenderableSceneView(texture.SourceView);
                tex.ShaderResourceView = tex.SourceView?.GetTextureSRV();
            }
            return tex;
        }
        public SamplerState GetSamplerState(TextureSampler sampler)
        {
            SamplerState state;
            if (Samplers.TryGetValue(sampler, out state))
            {
                return state;
            }

            var f = Filter.MinMagMipPoint;
            int maxanis = 1;
            switch (sampler.Filter)
            {
                default:
                case TextureSamplerFilter.Point: f = Filter.MinMagMipPoint; break;
                case TextureSamplerFilter.Linear: f = Filter.MinMagMipLinear; break;
                case TextureSamplerFilter.Anisotropic: f = Filter.Anisotropic; maxanis = 8; break;
            }

            var d = CurrentDevice;
            if ((d == null) || (d.IsDisposed)) return null;

            state = new SamplerState(d, new SamplerStateDescription()
            {
                AddressU = sampler.ModeU,
                AddressV = sampler.ModeV,
                AddressW = sampler.ModeW,
                BorderColor = Colour.Black,
                ComparisonFunction = Comparison.Always,
                Filter = f,
                MaximumAnisotropy = maxanis,
                MaximumLod = float.MaxValue,
                MinimumLod = 0,
                MipLodBias = 0,
            });

            Samplers[sampler] = state;
            return state;
        }

        public void Invalidate(SceneView view)
        {
            SceneViews.Invalidate(view);
        }
        public void InvalidateImmediate(SceneView view)
        {
            SceneViews.UpdateImmediate(view, CurrentDevice);
        }
        public void Invalidate(Shader shader)
        {
            Shaders.Invalidate(shader);
        }
        public void InvalidateImmediate(Piece piece)
        {
            Pieces.UpdateImmediate(piece, CurrentDevice);
        }
        public void Invalidate(Piece piece)
        {
            Pieces.Invalidate(piece);
        }
        public void Invalidate(Entity entity)
        {
            Entities.Invalidate(entity);
        }
        public void Invalidate(Texture texture)
        {
            Textures.Invalidate(texture);
        }

    }



    public abstract class RenderableCacheLookup
    {
        public Renderer Renderer;
        public long CacheLimit;
        public long CacheUse = 0;
        public double CacheTime;
        public int LoadedCount = 0;//temporary, per loop
        protected double LastFrameTime = 0;
        public abstract int QueueLength { get; }
        public abstract int CurrentLoadedCount { get; }
        public abstract int CurrentCacheCount { get; }
        public abstract void Clear();
        public abstract int LoadProc(Device device, int maxitemsperloop);
        public abstract void UnloadProc();
        public abstract void RenderThreadSync(Device device, double currentTime);
    }
    public class RenderableCacheLookup<TKey, TVal> : RenderableCacheLookup where TVal : Renderable<TKey>, new()
    {
        private ConcurrentQueue<TVal> ItemsToLoad = new ConcurrentQueue<TVal>();
        private ConcurrentQueue<TVal> ItemsToUnload = new ConcurrentQueue<TVal>();
        private ConcurrentQueue<TKey> KeysToInvalidate = new ConcurrentQueue<TKey>();
        private ConcurrentQueue<TVal> PreloadedItems = new ConcurrentQueue<TVal>();
        private LinkedList<TVal> LoadedItems = new LinkedList<TVal>();//only use from content thread!
        private Dictionary<TKey, TVal> CacheItems = new Dictionary<TKey, TVal>();//only use from render thread!

        public RenderableCacheLookup(long limit, double time, Renderer renderer)
        {
            CacheLimit = limit;
            CacheTime = time;
            Renderer = renderer;
        }

        public override int QueueLength
        {
            get
            {
                return ItemsToLoad.Count;
            }
        }
        public override int CurrentLoadedCount
        {
            get
            {
                return LoadedItems.Count;
            }
        }
        public override int CurrentCacheCount
        {
            get
            {
                return CacheItems.Count;
            }
        }

        public override void Clear()
        {
            ItemsToLoad = new ConcurrentQueue<TVal>();
            foreach (TVal item in LoadedItems)
            {
                item.IsLoaded = false;
                item.Unload();
                item.LoadQueued = false;
            }
            LoadedItems.Clear();
            CacheItems.Clear();
            ItemsToUnload = new ConcurrentQueue<TVal>();
            KeysToInvalidate = new ConcurrentQueue<TKey>();
        }


        public override int LoadProc(Device device, int maxitemsperloop)
        {
            TVal item;
            LoadedCount = 0;
            while (ItemsToLoad.TryDequeue(out item))
            {
                if (item.IsLoaded) continue; //don't load it again...
                LoadedCount++;
                long gcachefree = CacheLimit - Interlocked.Read(ref CacheUse);// CacheUse;
                if (gcachefree > item.DataSize)
                {
#if (!DEBUG)
                    try
#endif
                    {
                        item.Load(device);
                        item.IsLoaded = true;
                        LoadedItems.AddLast(item);
                        Interlocked.Add(ref CacheUse, item.DataSize);
                    }
#if (!DEBUG)
                    catch //(Exception ex)
                    {
                        //todo: error handling...
                    }
#endif
                }
                else
                {
                    item.LoadQueued = false; //can try load it again later..
                }
                if (LoadedCount >= maxitemsperloop) break;
            }
            while (PreloadedItems.TryDequeue(out item))
            {
                LoadedItems.AddLast(item);
                Interlocked.Add(ref CacheUse, item.DataSize);
                item.LoadQueued = false;
            }
            return LoadedCount;
        }

        public override void UnloadProc()
        {
            //unload items that haven't been used in longer than the cache period.
            var rnode = LoadedItems.First;
            while (rnode != null)
            {
                if((LastFrameTime - rnode.Value.LastUseTime) > CacheTime)
                {
                    var nextnode = rnode.Next;
                    ItemsToUnload.Enqueue(rnode.Value);
                    LoadedItems.Remove(rnode);
                    rnode = nextnode;
                }
                else
                {
                    rnode = rnode.Next;
                }
            }

        }

        public override void RenderThreadSync(Device device, double currentTime)
        {
            LastFrameTime = currentTime;
            TVal item;
            TKey key;
            while (KeysToInvalidate.TryDequeue(out key))
            {
                if (CacheItems.TryGetValue(key, out item))
                {
                    Interlocked.Add(ref CacheUse, -item.DataSize);
                    item.IsLoaded = false;
                    item.Unload();
                    item.Init(key);
                    item.Load(device);
                    item.IsLoaded = true;
                    Interlocked.Add(ref CacheUse, item.DataSize);
                }
            }
            while (ItemsToUnload.TryDequeue(out item))
            {
                if ((item.Item != null) && (CacheItems.ContainsKey(item.Item)))
                {
                    CacheItems.Remove(item.Item);
                }
                item.IsLoaded = false;
                item.Unload();
                item.LoadQueued = false;
                Interlocked.Add(ref CacheUse, -item.DataSize);
            }

        }

        public TVal Get(TKey key)
        {
            if (key == null) return null;
            TVal item;
            if (!CacheItems.TryGetValue(key, out item))
            {
                item = new TVal();
                item.Renderer = Renderer;
                item.Init(key);
                CacheItems.Add(key, item);
            }
            var t = Interlocked.Exchange(ref item.LastUseTime, LastFrameTime);
            item.RefreshReferences = (t != LastFrameTime);
            if ((item.IsLoaded == false) && (item.LoadQueued == false))
            {
                item.LoadQueued = true;
                ItemsToLoad.Enqueue(item);
            }
            return item;
        }
        public TVal GetImmediate(TKey key, Device device)
        {
            if (key == null) return null;
            TVal item;
            if (!CacheItems.TryGetValue(key, out item))
            {
                item = new TVal();
                item.Renderer = Renderer;
                item.Init(key);
                CacheItems.Add(key, item);
            }
            var t = Interlocked.Exchange(ref item.LastUseTime, LastFrameTime);
            item.RefreshReferences = (t != LastFrameTime);
            if ((item.IsLoaded == false) && (item.LoadQueued == false))
            {
                item.Load(device);
                item.IsLoaded = true;
                item.LoadQueued = true;
                PreloadedItems.Enqueue(item);
            }
            return item;
        }


        public void Invalidate(TKey key)
        {
            if (key == null) return;

            KeysToInvalidate.Enqueue(key);

        }
        public void UpdateImmediate(TKey key, Device device)
        {
            TVal item;
            if (CacheItems.TryGetValue(key, out item))
            {
                Interlocked.Add(ref CacheUse, -item.DataSize);
                item.IsLoaded = false;
                item.Unload();
                item.Init(key);
                item.Load(device);
                item.IsLoaded = true;
                Interlocked.Add(ref CacheUse, item.DataSize);
            }
        }
    }

}
