using CodeX.Core.Editor;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public abstract class StreamingLevelBase : Level
    {
        public StreamingBVH StreamBVH;
        public Vector3 StreamPosition;
        public Vector3L StreamPosition64;
        public volatile bool StreamUpdate;//the flag to allow the streaming thread to start a new iteration
        public volatile bool StreamUpdateRequest;//set this to true to start a new iteration asap
        public StreamingSet<Entity> StreamEntities = new StreamingSet<Entity>();
        public StreamingSet<Light> StreamLights = new StreamingSet<Light>();
        public StreamingSet<Entity> StreamCollisions = new StreamingSet<Entity>();
        public StreamingSet<Entity> StreamAnimations = new StreamingSet<Entity>();
        public EntityBVH StreamEntitiesBVH;//BVH of the current iteration's entities for eg light views
        public float StreamingUpdateDistance = 1.0f; //TODO: make this a setting?
        public int StreamSleepTime = 50;
        public bool StreamTimeOfDayUpdate = true;//set true to trigger a stream update when TimeOfDay changes
        private float StreamTimeOfDayPrev;
        public float StreamCollisionsRange = 200.0f;
        public ConcurrentQueue<Action> StreamInvokeActions = new();

        public static Setting EnableStreamShadowmaps = Settings.Register("Streaming.EnableStreamShadowmaps", SettingType.Bool, true);

        public StreamingLevelBase(string name) : base(name)
        {
        }

        public void UpdateStreamingPosition(Vector3 pos)
        {
            if ((pos - StreamPosition).Length() > StreamingUpdateDistance)
            {
                StreamPosition = pos;
                StreamUpdateRequest = true;
            }
        }

        public override void Update(float elapsed)
        {
            var animEnts = StreamAnimations.ActiveSet;
            if (animEnts.Count > 0)
            {
                foreach (var animEnt in animEnts)
                {
                    animEnt.Animator?.Update(elapsed);
                }
            }
            base.Update(elapsed);
        }

        public override void PreRender()
        {
            base.PreRender();
            if (StreamUpdateRequest)
            {
                StreamUpdateRequest = false;
                StreamUpdate = true;
            }
        }

        protected bool AddExtraStreamEntities()
        {
            //for use in StreamingUpdate to add parents of freshly added entities to reduce lod switching flicker

            var extras = new List<Entity>();
            var ents = StreamEntities.CurrentSet;
            var prev = StreamEntities.PreviousSet;

            var needsAnotherUpdate = false;
            foreach (var ent in ents) //if this is the first time using this entity, draw its parent also to prevent lods flashing
            {
                if (!prev.Contains(ent))
                {
                    var p = ent.LodParent;
                    if (p != null)
                    {
                        if (prev.Contains(p))
                        {
                            extras.Add(p);
                            needsAnotherUpdate = true;
                        }
                    }
                }
            }
            foreach (var ent in extras)
            {
                ents.Add(ent);
            }
            return needsAnotherUpdate;
        }

        protected virtual void CheckNeedsStreamUpdate()
        {
            if (StreamTimeOfDayUpdate)
            {
                if (TimeOfDay != StreamTimeOfDayPrev)
                {
                    StreamTimeOfDayPrev = TimeOfDay;
                    StreamUpdateRequest = true;
                }
            }
        }

        protected virtual void StreamingPreUpdate()
        {
            foreach (var ent in StreamEntities.PreviousSet) //unload entities that aren't in range any more
            {
                if (!StreamEntities.ActiveSet.Contains(ent))
                {
                    ent.Piece = null;
                }
            }
            while (StreamInvokeActions.TryDequeue(out var action))//invoke streaming actions
            {
                action();
            }
        }

        protected virtual void StreamingLightsUpdate()
        {
            StreamEntitiesBVH = new EntityBVH(StreamEntities.CurrentSet.ToArray());

            if (EnableStreamShadowmaps.GetBool() == false) return;
            if (Rendering.Renderer.EnableShadows.GetBool() == false) return;

            //find lights from streamed entities and create views for them if needed
            foreach (var ent in StreamEntities.CurrentSet)
            {
                var el = ent.Lights;
                if (el == null) continue;
                if (ent.StreamingDistance > 50.0f) continue;//TODO: improve this!

                for (int i = 0; i < el.Length; i++)
                {
                    var light = el[i];
                    if (light == null) continue;
                    if (light.Params.Disabled) continue;
                    light.EnsureSceneView(Scene);
                    if (light.SceneView != null)
                    {
                        var box = light.BoundingBox.Transform(ent.WorldTransform);
                        light.SceneView.ViewEntities = StreamEntitiesBVH.GetEntitiesInBox(box);
                        if (light.DisableSelfShadow)
                        {
                            light.SceneView.ViewEntities.Remove(ent);
                        }
                    }
                    light.StreamStaticShadowmap = true;// (ent.StreamingDistance > 20.0f);
                    light.StreamUpdateShadowmap = true;
                    StreamLights.Add(light);
                }
            }
        }

        protected virtual void StreamingCollisionsUpdate()
        {
            //TODO: only include entities in box around streaming position?
            //find collisions from streamed entities and add them to the collisions set
            //then add/remove collisions to the physics sim as needed

            foreach (var ent in StreamEntities.CurrentSet)
            {
                if (ent.StreamingDistance > StreamCollisionsRange) continue;
                if (ent.Batch != null) continue;//just ignore collisions for instanced entities here
                var p = ent.Piece;
                if (p == null) continue;
                if (p.Collider == null) continue;
                StreamCollisions.Add(ent);
            }

            if (PhysicsSim != null)
            {
                foreach (var ent in StreamCollisions.PreviousSet)
                {
                    if (StreamCollisions.CurrentSet.Contains(ent)) continue;
                    PhysicsSim.Remove(ent);
                }
                foreach (var ent in StreamCollisions.CurrentSet)
                {
                    if (StreamCollisions.PreviousSet.Contains(ent)) continue;
                    PhysicsSim.Add(ent);
                }
            }

        }

        protected virtual void StreamingAnimationsUpdate()
        {
            //find animations from streamed entities and add them to the animations set
            
            foreach (var ent in StreamEntities.CurrentSet)
            {
                var a = ent.Animator;
                if (a == null) continue;
                StreamAnimations.Add(ent);
            }

        }

        public override void GetSceneViews(List<SceneView> views)
        {
            base.GetSceneViews(views);

            var mainview = Scene?.DefaultView;
            var mainproj = mainview?.LocalProjection;
            if (mainproj == null) return;

            //get streamed lights views that need to be updated
            var lights = StreamLights.ActiveSet;
            if (lights != null)
            {
                foreach (var light in lights)
                {
                    if (light == null) continue;
                    if (light.SceneView == null) continue;
                    //if (light.SceneView.RenderCompleted) continue;
                    if (light.Entity == null) continue;

                    var box = light.BoundingBox.Transform(light.Entity.WorldTransform);
                    if (mainproj.Frustum.ContainsAABB(ref box) == false) continue;

                    //if (light.Entity.StreamingDistance > 20.0f) continue;
                    //if (light.SceneView.RenderCompleted)
                    {
                        if (light.StreamStaticShadowmap && (light.StreamUpdateShadowmap == false)) continue;
                        light.StreamUpdateShadowmap = false;
                    }

                    views.Add(light.SceneView);
                }
            }
        }

        public override void GetEntities(SceneViewProjection proj)
        {
            //base.GetEntities(proj);
            proj.Clear();
            if (proj.View.ViewEntities == null)
            {
                Background?.GetEntities(proj);

                GetTempEntities(proj);
            }
        }

        public override void GetHelpers(uint typeHash, List<Entity> helpers)
        {
            base.GetHelpers(typeHash, helpers);

            switch (typeHash)
            {
                //case 0:
                //case 0x38A936E6://"Entity"
                //case 0x0E13B5F6://"Light"
                //    return;//don't need any helpers in these modes.
                //case 0x5857FA39://"Navmesh"
                //    break;

                case 0x9629054C://"Collision"
                    helpers.AddRange(StreamCollisions.ActiveSet);
                    break;
                case 0xE7C2FAE3://"Skeleton"
                    helpers.AddRange(StreamEntities.ActiveSet);
                    break;
            }


        }

        public abstract Game GetGame();
        public abstract StreamingCache GetCache();
        public abstract FileManager GetFileManager();


        public void StreamInvoke(Action a)
        {
            if (a == null) return;
            StreamInvokeActions.Enqueue(a);
            StreamUpdateRequest = true;
        }


        public virtual void UpdateProjectItem(ProjectItem item, ProjectItemAction action)
        {
            if (action == ProjectItemAction.LoadFile)
            {
                GetCache()?.Invalidate(item.GamePath);
                StreamUpdateRequest = true;
            }
            if (action == ProjectItemAction.UnloadFile)
            {
                GetCache()?.Invalidate(item.GamePath);
                StreamUpdateRequest = true;
            }
            if (action == ProjectItemAction.PinObject)
            {
                GetCache()?.SetPinned(item.GamePath, true);
            }
            if (action == ProjectItemAction.UnpinObject)
            {
                GetCache()?.SetPinned(item.GamePath, false);
            }
        }

        public override BaseCreateType[] GetCreateTypes()
        {
            return null;//don't allow things to be created directly in here by default
        }
    }
    public abstract class StreamingLevel<TGame, TCache, TFMan> : StreamingLevelBase where TGame : Game where TCache : StreamingCache where TFMan : FileManager
    {
        public TGame Game;
        public TCache Cache;
        public TFMan FileManager;

        public StreamingLevel(TGame game, string name) : base(name)
        {
            Game = game;
            IsLoading = true;
        }

        public override bool ContentThreadProc()
        {
            if (Cache == null)
            {
                if (StreamingInit() == false)
                {
                    return false;
                }

                StreamUpdate = true;
            }

            if (Cache == null) return false;

            CheckNeedsStreamUpdate();

            if (StreamUpdate == false)
            {
                if (base.ContentThreadProc() == false)
                {
                    System.Threading.Thread.Sleep(StreamSleepTime);
                }
                return false;//don't let the streaming thread get ahead of the main thread
            }
            StreamUpdate = false;
            
            Cache.BeginFrame();


            StreamingPreUpdate();

            StreamEntities.BeginIteration();
            StreamLights.BeginIteration();
            StreamCollisions.BeginIteration();
            StreamAnimations.BeginIteration();

            StreamingUpdate();
            StreamingLightsUpdate();
            StreamingCollisionsUpdate();

            StreamEntities.EndIteration();
            StreamLights.EndIteration();
            StreamCollisions.EndIteration();
            StreamAnimations.EndIteration();

            IsLoading = false;


            if (base.ContentThreadProc() == false)
            {
                System.Threading.Thread.Sleep(StreamSleepTime);
            }

            return true;
        }

        protected abstract bool StreamingInit();
        protected abstract bool StreamingUpdate();

        public override Game GetGame()
        {
            return Game;
        }
        public override StreamingCache GetCache()
        {
            return Cache;
        }
        public override FileManager GetFileManager()
        {
            return FileManager;
        }
    }


    public abstract class StreamingCache
    {
        public long CurrentFrame = 0;
        public long CacheFrameCount = 2;
        public ConcurrentQueue<Asset> AssetQueue = new(); 

        public virtual void BeginFrame()
        {
            CurrentFrame++;
            while (AssetQueue.TryDequeue(out var a))
            {
                if (a.Piece == null)
                {
                    a.LoadPiece();
                }
            }
        }

        public void RequestLoadAsset(Asset a)
        {
            if (a.Piece == null)
            {
                AssetQueue.Enqueue(a);
            }
        }

        public virtual void Invalidate(string gamepath)
        {
            //subclasses should use this to flush items from the cache when project items are opened
            //this should only be called from the streaming thread.
        }
        public virtual void SetPinned(string gamepath, bool pinned)
        {
            //subclasses should use this to set the pinned status on items in the cache
            //this should only be called from the streaming thread.
        }

    }
    public struct StreamingCacheEntry
    {
        public long LastUseFrame;
        public object Object;
        public bool Pinned;
    }
    public class StreamingCacheDict<TKey> : Dictionary<TKey, StreamingCacheEntry>
    {
        private StreamingCache Cache;
        private List<TKey> RemoveOldItemsTemp = new();

        public StreamingCacheDict(StreamingCache cache)
        {
            Cache = cache;
        }

        public void RemoveOldItems()
        {
            var currentFrame = Cache.CurrentFrame;
            var cacheFrameCount = Cache.CacheFrameCount;
            RemoveOldItemsTemp.Clear();
            foreach (var kvp in this)
            {
                var item = kvp.Value;
                if (item.Pinned) continue;
                if ((currentFrame - item.LastUseFrame) > cacheFrameCount)
                {
                    RemoveOldItemsTemp.Add(kvp.Key);
                }
            }
            foreach (var remitem in RemoveOldItemsTemp)
            {
                Remove(remitem);
            }
            RemoveOldItemsTemp.Clear();
        }

        public void SetPinned(TKey key, bool pinned)
        {
            if (TryGetValue(key, out var entry))
            {
                entry.Pinned = pinned;
                this[key] = entry;
            }
        }

    }


    public class StreamingSet<T>
    {
        public HashSet<T> ActiveSet;//the set to use in the main thread and provide to the renderer
        public HashSet<T> CurrentSet;//the set to build and work on in the current iteration
        public HashSet<T> PreviousSet;//the set from the previous iteration


        public StreamingSet()
        {
            PreviousSet = new HashSet<T>();
            CurrentSet = new HashSet<T>();
            ActiveSet = CurrentSet;
        }

        public void BeginIteration()
        {
            CurrentSet = PreviousSet;
            PreviousSet = ActiveSet;
            CurrentSet.Clear();
        }

        public void EndIteration()
        {
            ActiveSet = CurrentSet;
        }

        public void Add(T item)
        {
            CurrentSet.Add(item);
        }
    }
    public class StreamingList<T>
    {
        public List<T> ActiveList;//the list to use in the main thread and provide to the renderer
        public List<T> CurrentList;//the list to build and work on in the current iteration
        public List<T> PreviousList;//the list from the previous iteration


        public StreamingList()
        {
            PreviousList = new List<T>();
            CurrentList = new List<T>();
            ActiveList = CurrentList;
        }

        public void BeginIteration()
        {
            CurrentList = PreviousList;
            PreviousList = ActiveList;
            CurrentList.Clear();
        }

        public void EndIteration()
        {
            ActiveList = CurrentList;
        }

        public void Add(T item)
        {
            CurrentList.Add(item);
        }
    }



    public class StreamingBVH
    {
        public StreamingBVHNode RootNode;
        public bool NeedsRebuild = true;
        public int SplitThreshold = 10;
        public HashSet<StreamingBVHItem> SourceItems = new();
        public HashSet<StreamingBVHItem> StreamItems = new();

        public void Add(IEnumerable<StreamingBVHItem> items)
        {
            foreach (var item in items)
            {
                SourceItems.Add(item);
            }
            NeedsRebuild = true;
        }
        public void Add(StreamingBVHItem item)
        {
            SourceItems.Add(item);
            NeedsRebuild = true;
        }
        public void Remove(StreamingBVHItem item)
        {
            SourceItems.Remove(item);
            NeedsRebuild = true;
        }

        public void Build()
        {
            RootNode = new StreamingBVHNode();
            RootNode.Owner = this;
            foreach (var item in SourceItems)
            {
                RootNode.Add(item);
            }
            RootNode.TrySplit(SplitThreshold);
        }

        public void BeginIteration()
        {
            StreamItems.Clear();
            if (NeedsRebuild)
            {
                Build();
                NeedsRebuild = false;
            }
        }

        public void AddStreamPosition(Vector3 p)
        {
            if (RootNode != null)
            {
                RootNode.GetItems(p, StreamItems);
            }
        }


    }
    public class StreamingBVHNode
    {
        public StreamingBVH Owner;
        public StreamingBVHNode[] Children;
        public List<StreamingBVHItem> Items;
        public BoundingBox BoundingBox = new BoundingBox(new Vector3(float.MaxValue), new Vector3(float.MinValue));
        public int Depth;

        public void Add(StreamingBVHItem item)
        {
            if (Items == null)
            {
                Items = new List<StreamingBVHItem>();
            }
            var ibox = item.StreamingBox;
            BoundingBox.Minimum = Vector3.Min(BoundingBox.Minimum, ibox.Minimum);
            BoundingBox.Maximum = Vector3.Max(BoundingBox.Maximum, ibox.Maximum);
            Items.Add(item);
        }

        public void TrySplit(int threshold)
        {
            if ((Items == null) || (Items.Count <= threshold))
            { return; }

            Children = new StreamingBVHNode[4];

            var newItems = new List<StreamingBVHItem>();

            var ncen = BoundingBox.Center;
            var next = (BoundingBox.Maximum - BoundingBox.Minimum) * 0.5f;
            var nsiz = Math.Max(next.X, next.Y);
            var nsizh = nsiz * 0.5f;

            for (int i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                var ibox = item.StreamingBox;
                var imin = ibox.Minimum;
                var imax = ibox.Maximum;
                var icen = (imax + imin) * 0.5f;
                var iext = (imax - imin) * 0.5f;
                var isiz = Math.Max(iext.X, iext.Y);

                if (isiz >= nsizh)
                {
                    newItems.Add(item);
                }
                else
                {
                    var cind = ((icen.X > ncen.X) ? 1 : 0) + ((icen.Y > ncen.Y) ? 2 : 0);
                    var c = Children[cind];
                    if (c == null)
                    {
                        c = new StreamingBVHNode();
                        c.Owner = Owner;
                        c.Depth = Depth + 1;
                        Children[cind] = c;
                    }
                    c.Add(item);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                var c = Children[i];
                if (c != null)
                {
                    if (c.Items.Count != Items.Count)//try not recurse infinitely..!
                    {
                        c.TrySplit(threshold);
                    }
                }
            }

            Items = newItems;
        }

        public void GetItems(in Vector3 p, HashSet<StreamingBVHItem> items) //get items at a point, using the streaming boxes
        {
            if ((p.X >= BoundingBox.Minimum.X) && (p.X <= BoundingBox.Maximum.X) && (p.Y >= BoundingBox.Minimum.Y) && (p.Y <= BoundingBox.Maximum.Y) && (p.Z >= BoundingBox.Minimum.Z) && (p.Z <= BoundingBox.Maximum.Z))
            {
                if (Items != null)
                {
                    for (int i = 0; i < Items.Count; i++)
                    {
                        var item = Items[i];
                        var ibox = item.StreamingBox;
                        var imin = ibox.Minimum;
                        var imax = ibox.Maximum;
                        if ((p.X >= imin.X) && (p.X <= imax.X) && (p.Y >= imin.Y) && (p.Y <= imax.Y) && (p.Z >= imin.Z) && (p.Z <= imax.Z))
                        {
                            items.Add(item);
                        }
                    }
                }
                if (Children != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var c = Children[i];
                        if (c != null)
                        {
                            c.GetItems(p, items);
                        }
                    }
                }
            }
        }

    }
    public interface StreamingBVHItem
    {
        public BoundingBox StreamingBox { get; }
    }


}
