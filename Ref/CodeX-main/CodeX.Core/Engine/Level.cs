using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;

namespace CodeX.Core.Engine
{
    public class Level : Entity
    {
        public Scene Scene;
        public bool Pinned;//don't dispose when removed from parent
        public LevelsCollection Levels = new LevelsCollection();
        public List<Entity> Entities = new List<Entity>();
        public List<Entity> RootEntities = new List<Entity>();
        public HashSet<Entity> TempEntities;
        public BoundingBox StreamingBox;
        public bool BoundsDirty = false;
        public float MetersPerUnit = 1.0f;
        public float UnitsPerMeter = 1.0f;
        public bool Use64bitCoords = false;
        public bool RenderFurthestFirst = false;
        public bool IsLoading = false;
        public Action<float> UpdateAction;//optional additional update action to perform each frame
        public Vector3 DefaultSpawnPoint = Vector3.Zero;
        public float TimeOfDay;
        public int TimeOfDayHour;
        public int TimeOfDayMinute;
        public Weather Weather;
        public Water Water;
        public LevelPhysics PhysicsSim;
        public BackgroundBox Background;
        public bool InBackground = false;
        public Level BackgroundLevel;
        public HashSet<Entity> BackgroundLocals;
        public bool HideWhenInside;//don't render this level's piece in outer projection, if camera is in this level

        private static Setting EntityMinRenderSize = Settings.Register("Scene.EntityMinRenderSize", SettingType.Float, 0.001f);


        public Level(string name = "", float metersPerUnit = 1.0f, bool use64bitCoords = false, bool renderFurthestFirst = false)
        {
            Name = name;
            MetersPerUnit = metersPerUnit;
            UnitsPerMeter = 1.0f / metersPerUnit;
            Use64bitCoords = use64bitCoords;
            RenderFurthestFirst = renderFurthestFirst;
        }

        public void Dispose()
        {
            if (Pinned) return;
            Levels.Dispose();
            DisposePhysicsSim();
            DisposeBackground();
            //Console.Write(this, "Disposed Level: " + (Name ?? "(no name)"));
        }


        public void Add(Entity e, bool temp = false)
        {
            var prevlevel = e.Level;
            e.Level = this;
            if (temp)
            {
                if (TempEntities == null) TempEntities = new HashSet<Entity>();
                TempEntities.Add(e);
            }
            else
            {
                Entities.Add(e);
                if (e.ParentInParentLevel || (e.ParentIndex < 0))
                {
                    RootEntities.Add(e);
                }
            }
            if (e is Level l)
            {
                AddLevel(l);
            }
            if (PhysicsSim != null)
            {
                PhysicsSim.Add(e);
            }
            BoundsDirty = true;
            e.OnLevelChanged(prevlevel);
        }
        public void Remove(Entity e)
        {
            //e.Level = null;
            if ((TempEntities == null) || (TempEntities.Remove(e) == false))
            {
                Entities.Remove(e);
                RootEntities.Remove(e);
            }
            if (e is Level l)
            {
                RemoveLevel(l);
            }
            if (PhysicsSim != null)
            {
                PhysicsSim.Remove(e);
            }
            BoundsDirty = true;
        }

        public void AddLevel(Level l)
        {
            if (Scene != null)
            {
                l.SetScene(Scene);
            }
            Levels.Add_Direct(l);
        }
        public void RemoveLevel(Level l)
        {
            Levels.Remove_Direct(l);
        }



        public virtual void Update(float elapsed)
        {
            UpdateBackground();

            if (Scene != null)
            {
                TimeOfDay = Scene.TimeOfDay;
                TimeOfDayHour = ((int)TimeOfDay) % 24;
                TimeOfDayMinute = ((int)(FloatUtil.Frac(TimeOfDay) * 60.0f));
                Weather = Scene.Weather;
            }

            if (BoundsDirty == true)
            {
                UpdateBounds();
                BoundsDirty = false;
            }

            if (UpdateAction != null)
            {
                UpdateAction(elapsed);
            }

            if (Water != null)
            {
                Water.Update(elapsed);
            }
            if (PhysicsSim != null)
            {
                PhysicsSim.Update(elapsed);
            }

            Levels.Update(elapsed);

            PropagateInBackground();
        }
        public virtual void PreRender()
        {
            Levels.PreRender();
        }

        public virtual bool ContentThreadProc()
        {
            var itemsPending = Levels.ContentThread();
            return itemsPending;
        }

        public virtual void GetSceneViews(List<SceneView> views)
        {
            var shadows = Rendering.Renderer.EnableShadows.GetBool();

            void addEntityLights(Entity entity)
            {
                for (int l = 0; l < entity.Lights.Length; l++)
                {
                    var light = entity.Lights[l];
                    if (light != null)
                    {
                        if ((shadows == false) && (light.Params.Type != LightType.Ambient))
                        {
                            continue;
                        }
                        light.EnsureSceneView(Scene);
                        if ((light.SceneView != null) && (light.Params.Disabled == false))
                        {
                            views.Add(light.SceneView);
                        }
                    }
                }
            }
            for (int i = 0; i < Entities.Count; i++)
            {
                var entity = Entities[i];
                if (entity.Lights != null)
                {
                    addEntityLights(entity);
                }
            }
            if (TempEntities != null)
            {
                foreach (var entity in TempEntities)
                {
                    if (entity.Lights != null)
                    {
                        addEntityLights(entity);
                    }
                }
            }

            Background?.GetSceneView(views);

            Levels.GetSceneViews(views);
        }

        public virtual void GetEntities(SceneViewProjection proj)
        {
            proj.Clear();

            if (proj.View.ViewEntities != null)
            {
                proj.Entities.AddRange(proj.View.ViewEntities);//this isn't ideal
            }
            else
            {
                Background?.GetEntities(proj);

                var minsize = EntityMinRenderSize.GetFloat();
                var isscreen = (proj.View.Type == SceneViewType.Screen);
                var isshadow = (proj.View.Type == SceneViewType.ShadowMap);

                for (int i = 0; i < Entities.Count; i++)
                {
                    var entity = Entities[i];
                    CullOrAddEntity(proj, entity, minsize, isshadow, isscreen);
                }

                GetTempEntities(proj);
            }

            proj.SortEntities(RenderFurthestFirst);
        }

        public virtual void GetEntities(BoundingBox box, List<Entity> entities)
        {

            for (int i = 0; i < Entities.Count; i++)
            {
                var entity = Entities[i];
                if (box.Contains(ref entity.BoundingBox) != ContainmentType.Disjoint)
                {
                    entities.Add(entity);
                }
            }

            GetTempEntities(box, entities);

        }

        public virtual void GetHelpers(uint typeHash, List<Entity> helpers)
        {
            //for the base level, just include all entities in the helpers list. editor will filter it anyway
            switch (typeHash)
            {
                case 0:
                case 0x38A936E6://"Entity"
                case 0x0E13B5F6://"Light"
                    return;//don't need any helpers in these modes.

                //case 0x9629054C://"Collision"
                //case 0x5857FA39://"Navmesh"
                //    break;
            }
            for (int i = 0; i < Entities.Count; i++)
            {
                var e = Entities[i];
                if (e.Piece != null)
                {
                    helpers.Add(e);
                }
            }
            if (TempEntities != null)
            {
                foreach (var entity in TempEntities)
                {
                    if (entity.Piece != null)
                    {
                        helpers.Add(entity);
                    }
                }
            }
        }

        public virtual void GetAssets(uint typeHash, List<Asset> assets)
        {
            assets.AddRange(Asset.BaseAssets);
        }

        public override void UpdateBounds()
        {
            var bmin = new Vector3(float.MaxValue);
            var bmax = new Vector3(float.MinValue);
            var smin = new Vector3(float.MaxValue);
            var smax = new Vector3(float.MinValue);
            if (Piece != null)
            {
                bmin = Piece.BoundingBox.Minimum;
                bmax = Piece.BoundingBox.Maximum;
                smin = Piece.BoundingBox.Minimum - new Vector3(LodDistMax);
                smax = Piece.BoundingBox.Maximum + new Vector3(LodDistMax);
            }
            foreach (var entity in Entities)
            {
                bmin = Vector3.Min(bmin, entity.BoundingBox.Minimum);
                bmax = Vector3.Max(bmax, entity.BoundingBox.Maximum);
                smin = Vector3.Min(smin, entity.BoundingBox.Minimum - new Vector3(entity.LodDistMax));
                smax = Vector3.Max(smax, entity.BoundingBox.Maximum + new Vector3(entity.LodDistMax));
            }

            BoundingSphere = new BoundingSphere((bmin + bmax) * 0.5f, (bmax - bmin).Length() * 0.5f);
            BoundingBox = new BoundingBox(bmin, bmax);
            StreamingBox = new BoundingBox(smin, smax);
        }


        public void SetParent(Level parent)
        {
            if (LodParent == parent) return;
            LodParent = parent;

            foreach (var ent in RootEntities)
            {
                if (ent.ParentInParentLevel == false) continue;
                int pind = ent.ParentIndex;
                if (pind >= 0) //connect root entities to parents if they have them..
                {
                    Entity p = null;
                    if ((parent != null) && (parent.Entities != null))
                    {
                        if ((pind < parent.Entities.Count))
                        {
                            p = parent.Entities[pind];
                            ent.LodParent = p;
                            if (p != null)
                            {
                                p.AddLodChild(ent);
                            }
                        }
                    }
                    else
                    { }//should only happen if parent not loaded yet...
                }
            }

        }

        public void SetScene(Scene s)
        {
            Scene = s;
            Levels.ForEach(l => l.SetScene(s));
        }




        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CullOrAddEntity(SceneViewProjection proj, Entity entity, float minsize, bool isshadow, bool isscreen)
        {
            if (entity.Enabled == false) return;
            if (entity.BoundingSphere.Radius < proj.MinEntitySize) return;
            var visible = false;
            var camrel = Use64bitCoords ?
                (entity.Position64 - proj.Params.Position64).ToVector3() :
                (entity.Position - proj.Params.Position);
            if (isscreen)
            {
                entity.CurrentDistance = camrel.Length();//this probably shouldn't be here
            }
            if (entity.UseBoundingSphere)
            {
                var rad = entity.BoundingSphere.Radius;
                var dist = entity.CurrentDistance;
                if (dist == 0) dist = camrel.Length();
                if (dist <= 0) dist = 0.1f;
                var size = rad / dist;
                if (size > minsize)
                {
                    if (proj.Frustum.ContainsSphereNoOpt(ref camrel, rad))
                    {
                        visible = true;
                    }
                }
            }
            else
            {
                if (proj.Frustum.ContainsAABB(ref entity.BoundingBox))
                {
                    visible = true;
                }
            }
            if (visible)
            {
                if (entity.Piece != null)
                {
                    proj.Entities.Add(entity);
                }
                if ((entity.Lights != null) && (isshadow == false))
                {
                    proj.Lights.Add(entity);
                }
            }
        }

        public void GetTempEntities(SceneViewProjection proj)
        {
            if (TempEntities == null) return;

            var minsize = EntityMinRenderSize.GetFloat();
            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);

            foreach (var entity in TempEntities)
            {
                CullOrAddEntity(proj, entity, minsize, isshadow, isscreen);
            }
        }
        public void GetTempEntities(BoundingBox box, List<Entity> entities)
        {
            if (TempEntities == null) return;

            foreach (var entity in TempEntities)
            {
                if (box.Contains(ref entity.BoundingBox) != ContainmentType.Disjoint)
                {
                    entities.Add(entity);
                }
            }
        }


        public void InitPhysicsSim()
        {
            if (PhysicsSim != null) return;

            PhysicsSim = new LevelPhysics(this);
        }
        public void DisposePhysicsSim()
        {
            if (PhysicsSim == null) return;

            PhysicsSim.Dispose();
            PhysicsSim = null;
        }



        public void InitBackground(float size)
        {
            if (Background != null) return;

            Background = new BackgroundBox(this, size);
        }
        public void DisposeBackground()
        {
            Background = null;
        }
        public void UpdateBackground()
        {
            InBackground = false;
            if (Background != null)
            {
                Background.Update();
                if (Level != null)
                {
                    Level.EnsureBackgroundLocals(this);
                    if (Background.IsActive)
                    {
                        Level.InBackground = true;
                    }
                }
            }
        }
        public void PropagateInBackground()
        {
            if (Level != null)
            {
                if (InBackground)
                {
                    Level.InBackground = true;
                }
            }
        }
        public virtual void EnsureBackgroundLocals(Level childLevel)
        {
            //if (BackgroundLevel == childLevel) return;
            //BackgroundLevel = childLevel;
            //BackgroundLocals = new HashSet<Entity>();
            
            //determine nearby entities that shouldn't be captured in the background but rendered normally
            //but only do this as necessary in subclasses
        }


        public override BaseCreateType[] GetCreateTypes()
        {
            return new[] { BaseCreateType.Entity };
        }
        public override BaseObject CreateObject(BaseCreateArgs args)
        {
            //override this in subclasses to create an object and add it to this level
            if (args.Type.Name == "Entity")
            {
                var piece = Asset.GetBaseAsset(args.Asset)?.Piece;
                if (piece == null) return null;
                var ent = new Entity(piece, args.Position, args.Rotation, args.Scale);
                AddObject(ent);
                return ent;
            }
            return null;
        }
        public override void AddObject(BaseObject obj, int id = -1)
        {
            if (obj is Entity ent)
            {
                Add(ent);
            }
        }
        public override void DeleteObject(BaseObject obj)
        {
            if (obj is Entity ent)
            {
                Remove(ent);
            }
        }

        public override void PreSaveUpdate()
        {
            for (int i = 0; i < Entities.Count; i++)
            {
                Entities[i]?.PreSaveUpdate();
            }
        }


        public override string ToString()
        {
            return $"Level: {base.ToString()}";
        }
    }


    public class LevelsCollection : HashSet<Level>
    {
        public ReaderWriterLockSlim Lock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);
        private List<Level> AddContentThread;
        private List<Level> RemContentThread;
        private List<Level> AddUpdateThread;
        private List<Level> RemUpdateThread;
        private List<Level> ContentThreadTemp;


        public void Add_Direct(Level l)
        {
            if (l == null) return;

            Lock.EnterWriteLock();
            try
            {
                Add(l);
            }
            finally
            {
                Lock.ExitWriteLock();
            }
        }
        public void Remove_Direct(Level l)
        {
            if (l == null) return;

            Lock.EnterWriteLock();
            try
            {
                Remove(l);
            }
            finally
            {
                Lock.ExitWriteLock();
            }

            //this level shouldn't be owned or updated by anything anymore, so it should be finished with.
            l.Dispose();
        }

        public void Add_ContentThread(Level l)
        {
            if (AddContentThread == null) AddContentThread = new List<Level>();
            AddContentThread.Add(l);
        }
        public void Remove_ContentThread(Level l)
        {
            if (RemContentThread == null) RemContentThread = new List<Level>();
            RemContentThread.Add(l);
        }

        public void Add_UpdateThread(Level l)
        {
            if (AddUpdateThread == null) AddUpdateThread = new List<Level>();
            AddUpdateThread.Add(l);
        }
        public void Remove_UpdateThread(Level l)
        {
            if (RemUpdateThread == null) RemUpdateThread = new List<Level>();
            RemUpdateThread.Add(l);
        }


        public void Update(float elapsed)
        {
            if (Lock.TryEnterReadLock(10))
            {
                try
                {
                    foreach (var l in this)
                    {
                        l.Update(elapsed);
                    }
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }

            if (AddUpdateThread != null)
            {
                foreach (var l in AddUpdateThread)
                {
                    Add_Direct(l);
                }
                AddUpdateThread.Clear();
            }
            if (RemUpdateThread != null)
            {
                foreach (var l in RemUpdateThread)
                {
                    Remove_Direct(l);
                }
                RemUpdateThread.Clear();
            }
        }
        public void PreRender()
        {
            if (Lock.TryEnterReadLock(1000))
            {
                try
                {
                    foreach (var l in this)
                    {
                        l.PreRender();
                    }
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }
        }
        public bool ContentThread()
        {
            if (ContentThreadTemp == null) ContentThreadTemp = new List<Level>();
            ContentThreadTemp.Clear();
            
            if (Lock.TryEnterReadLock(1000))
            {
                try
                {
                    ContentThreadTemp.AddRange(this);//this is just to avoid locking the collection the whole time
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }

            var itemsPending = false;
            foreach (var l in ContentThreadTemp)
            {
                itemsPending = itemsPending || l.ContentThreadProc();
            }
            ContentThreadTemp.Clear();

            if (AddContentThread != null)
            {
                foreach (var l in AddContentThread)
                {
                    Add_Direct(l);
                }
                AddContentThread.Clear();
            }
            if (RemContentThread != null)
            {
                foreach (var l in RemContentThread)
                {
                    Remove_Direct(l);
                }
                RemContentThread.Clear();
            }

            return itemsPending;
        }
        public void Dispose()
        {
            Lock.EnterWriteLock();
            try
            {
                foreach (var l in this)
                {
                    l.Dispose();
                }
            }
            finally
            {
                Lock.ExitWriteLock();
            }
        }

        public void GetSceneViews(List<SceneView> views)
        {
            if (Lock.TryEnterReadLock(1000))
            {
                try
                {
                    foreach (var l in this)
                    {
                        l.GetSceneViews(views);
                    }
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }
        }

        public Level Find(Func<Level, bool> where)
        {
            if (where == null) return null;
            if (Lock.TryEnterReadLock(1000))
            {
                try
                {
                    foreach (var level in this)
                    {
                        if (where(level)) return level;
                    }
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }
            return null;
        }

        public void ForEach(Action<Level> action)
        {
            if (action == null) return;
            if (Lock.TryEnterReadLock(1000))
            {
                try
                {
                    foreach (var level in this)
                    {
                        action(level);
                    }
                }
                finally
                {
                    Lock.ExitReadLock();
                }
            }
        }

        public int RemoveEmpty()
        {
            Lock.EnterWriteLock();
            int n;
            try
            {
                n = RemoveWhere(l =>
                    (l.Levels.Count == 0) &&
                    (l.Entities.Count == 0) &&
                    (l.RootEntities.Count == 0) &&
                    ((l.TempEntities == null) || (l.TempEntities.Count == 0))
                );
            }
            finally
            {
                Lock.ExitWriteLock();
            }
            return n;
        }
    }

}
