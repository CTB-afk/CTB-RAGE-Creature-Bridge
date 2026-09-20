using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.Files;
using CodeX.Games.GTA4.IMG3;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace CodeX.Games.GTA4
{
    public class GTA4Map : StreamingLevel<GTA4Game, GTA4MapFileCache, Img3FileManager>
    {
        public Dictionary<JenkHash, WplFile> WplFiles;
        public Dictionary<JenkHash, WplFile> CurNodes;
        public Dictionary<JenkHash, WplFile> StreamNodesPrev;
        public Dictionary<JenkHash, WplFile> StreamNodes;
        public List<Img3BoundsStoreItem> BoundsStore;

        public Statistic NodeCountStat = Statistics.Register("GTA4Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("GTA4Map.EntityCount", StatisticType.Counter);

        public static Setting StartPositionSetting = Settings.Register("GTA4Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 250));


        public GTA4Map(GTA4Game game) : base(game, "GTA4 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));

            InitPhysicsSim();
        }


        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("GTA4Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Img3FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise GTA4.");
            }

            Core.Engine.Console.Write("GTA4Map", "Initialising " + Game.Name + " map...");

            var dfm = FileManager.DataFileMgr;
            WplFiles = new Dictionary<JenkHash, WplFile>();
            var strmbinfiles = dfm.StreamEntries[Img3ResourceType.None];
            foreach (var rwpl in dfm.RootIpls)
            {
                WplFiles[rwpl.Key] = rwpl.Value;
            }
            foreach (var kvp in strmbinfiles)//load all stream wpls
            {
                var strbin = kvp.Value;
                if (strbin.NameLower.EndsWith(".wpl"))
                {
                    var wpldata = strbin.Archive.ExtractFile(strbin);
                    if (wpldata != null)
                    {
                        var wpl = new WplFile(strbin);
                        wpl.Load(wpldata);

                        var hash = strbin.ShortNameHash;
                        if (WplFiles.ContainsKey(hash))
                        { }
                        WplFiles[hash] = wpl;
                    }
                    else
                    { }
                }
            }
            foreach (var kvp in WplFiles)//assign parents to wpls
            {
                var wpl = kvp.Value;
                if (wpl.FileEntry != null)
                {
                    var pimg = wpl.FileEntry.Archive;
                    var pname = pimg.Name.Substring(0, pimg.Name.Length - 4).ToLowerInvariant();
                    var phash = JenkHash.GenHash(pname);
                    if (WplFiles.TryGetValue(phash, out var pwpl))
                    {
                        wpl.Parent = pwpl;
                    }
                    else
                    { }
                }
            }
            foreach (var kvp in WplFiles)//assign archetypes and parents to entities, and generate 
            {
                var wpl = kvp.Value;
                wpl.InitLods();
                if (wpl.Insts != null)
                {
                    foreach (var inst in wpl.Insts)
                    {
                        if (dfm.AllArchetypes.TryGetValue(inst.ModelName, out var arch))
                        {
                            inst.SetArchetype(arch);
                            var mloents = inst.MloInstance?.Entities;
                            if (mloents != null)
                            {
                                foreach (var mloent in mloents)
                                {
                                    var wplmloent = mloent as WplEntity;
                                    if (wplmloent != null)
                                    {
                                        if (dfm.AllArchetypes.TryGetValue(wplmloent.ModelName, out var mloentarch))
                                        {
                                            wplmloent.SetArchetype(mloentarch);
                                        }
                                        else
                                        { }
                                    }
                                }
                                foreach (var mloent in mloents)
                                {
                                    (mloent as WplEntity)?.UpdateChildLodDist();
                                }
                            }
                        }
                        else
                        { }
                    }
                }
                if (wpl.MloPortals != null)
                {
                    foreach (var inst in wpl.MloPortals)
                    {
                        var hash = JenkHash.GenHash(inst.ModelName.ToLowerInvariant());
                        if (dfm.AllArchetypes.TryGetValue(hash, out var archetype))
                        {
                            inst.SetDoorArchetype(archetype);
                        }
                        else
                        { }
                    }
                }
                wpl.UpdateExtents();
            }
            foreach (var kvp in WplFiles)//calculate ChildLodDist for parent entities
            {
                var wpl = kvp.Value;
                wpl.InitChildLodDists();
            }


            BoundsStore = new List<Img3BoundsStoreItem>();
            var boundsStore = FileManager.BoundsStore.Dict;//filter this to only the current stream entries
            var strmbndfiles = dfm.StreamEntries[Img3ResourceType.Bounds];
            foreach (var kvp in strmbndfiles)
            {
                var entry = kvp.Value;
                if (entry == null) continue;
                var path = entry.PathLower;
                if (path.EndsWith(".wbn") == false) continue;
                if (boundsStore.TryGetValue(path, out var boundsItem))
                {
                    BoundsStore.Add(boundsItem);
                }
                else
                { }
            }


            Cache = new GTA4MapFileCache(FileManager);
            CurNodes = new Dictionary<JenkHash, WplFile>();
            StreamNodesPrev = new Dictionary<JenkHash, WplFile>();
            StreamNodes = new Dictionary<JenkHash, WplFile>();
            StreamPosition = DefaultSpawnPoint;

            Core.Engine.Console.Write("GTA4Map", Game.Name + " map initialised.");

            return true;
        }

        protected override bool StreamingUpdate()
        {
            var ents = StreamEntities.CurrentSet;
            var spos = StreamPosition;
            var nodes = StreamNodesPrev;
            StreamNodesPrev = StreamNodes;
            nodes.Clear();

            CurNodes.Clear();
            foreach (var kvp in WplFiles)
            {
                var wpl = kvp.Value;
                if (wpl.StreamingBox.Contains(ref spos) == ContainmentType.Contains)
                {
                    CurNodes[kvp.Key] = wpl;
                }
            }
            foreach (var kvp in CurNodes)
            {
                var node = kvp.Value;
                while (node != null)
                {
                    if (nodes.ContainsKey(node.Hash)) break;
                    nodes[node.Hash] = node;
                    node = node.Parent;
                }
            }
            foreach (var kvp in nodes) //find current entities for max lod level
            {
                var node = kvp.Value;
                if (node.RootEntities != null)
                {
                    foreach (WplEntity e in node.RootEntities)
                    {
                        RecurseAddStreamEntity(e, ref spos, ents);
                    }
                }
            }
            var needsAnotherUpdate = AddExtraStreamEntities();
            foreach (var ent in ents) //make sure all current entities' assets are loaded
            {
                var wple = ent as WplEntity;
                if (wple == null) continue;
                if (wple.MloInstance != null)
                {
                    var entb = Cache.GetStaticBounds(wple.ModelName);
                    if (entb != null)
                    {
                        var upd = (ent.Piece == null);
                        ent.Piece = entb.Piece;
                        if (upd)
                        {
                            ent.UpdateBounds();
                        }
                    }
                    else
                    { }
                }
                else
                {
                    var upd = (ent.Piece == null);
                    ent.Piece = Cache.GetPiece(wple.Archetype);
                    if (ent.Piece == null)
                    { }
                    if (upd && (ent.Piece != null))
                    {
                        ent.EnsurePieceLightInstances();
                        ent.UpdateBounds();
                    }
                    if (upd && (ent.Piece is RSC5.Rsc5Fragment frag))
                    {
                        ////TESTING dynamic physics fragments... chaos ensues
                        //ent.Skeleton = ent.Piece?.Skeleton?.Clone();
                        //ent.PhysicsType = Core.Physics.PhysicsObjectType.Dynamic;
                    }
                }
            }

            var collsRng = new Vector3(StreamCollisionsRange);
            var collsBox = new BoundingBox(spos - collsRng, spos + collsRng);
            foreach (var bnd in BoundsStore)
            {
                if (bnd.Box.Contains(ref collsBox) == ContainmentType.Intersects)
                {
                    var ent = Cache.GetStaticBounds(bnd.Hash);
                    if (ent != null)
                    {
                        StreamCollisions.Add(ent);
                    }
                }
            }

            NodeCountStat.SetCounter(nodes.Count);
            EntityCountStat.SetCounter(ents.Count);

            StreamNodes = nodes;
            if (needsAnotherUpdate) StreamUpdateRequest = true;

            return true;
        }

        private void RecurseAddStreamEntity(WplEntity e, ref Vector3 spos, HashSet<Entity> ents)
        {
            if (e.IsActive(TimeOfDayHour) == false) return;
            if (e.Lights != null)
            {
                var disable = (TimeOfDay > 6.75f) && (TimeOfDay < 19.25f);//-_-
                foreach (var light in e.Lights)
                {
                    light.Params.Disabled = disable;
                }
            }


            e.StreamingDistance = (e.Position - spos).Length();
            if (e.BoundingBox.Contains(ref spos) == ContainmentType.Contains)
            {
                e.StreamingDistance = 0.0f;
            }
            if (e.StreamingDistance < e.LodDistMax)
            {
                if ((e.LodChildren != null) && (e.StreamingDistance < e.LodDistMin))
                {
                    foreach (WplEntity c in e.LodChildren)
                    {
                        RecurseAddStreamEntity(c, ref spos, ents);
                    }
                }
                else
                {
                    ents.Add(e);
                    if (e.MloInstance != null)
                    {
                        var mloents = e.MloInstance.RootEntities;
                        if (mloents != null)
                        {
                            foreach (var mloent in mloents)
                            {
                                if (mloent is WplEntity wplmloent)
                                {
                                    RecurseAddStreamEntity(wplmloent, ref spos, ents);
                                }
                            }
                        }
                    }
                }
            }
            else if ((e.LodParent != null) && (e.LodParent.StreamingDistance < e.LodParent.LodDistMin))
            {
                //if ((e.StreamingDistance < (e.LodDistMax * 2.0f)) || (e.LodLevel > 1)) //this filters out HD water drawables until they are nearby, perhaps there is some flag for that instead
                if (e.MloParent == null)//currently only do this if this isn't an entity in an MLO - TODO: improve this
                {
                    ents.Add(e);
                }
            }
        }


        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);
            var iscsm = isshadow && (proj.View.ShadowView is Core.Rendering.CSMShadowView);

            var ents = proj.View.ViewEntities ?? StreamEntities.ActiveSet;
            if (ents != null)
            {
                foreach (var ent in ents)
                {
                    if (ent == null)
                    { continue; }
                    if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
                    if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;
                    if (iscsm && (ent is WplEntity wple) && (wple.MloParent != null)) continue;//don't render MLO entities in CSM views - TODO: handle the ones that should cast CSM shadows
                    if (proj.Frustum.ContainsAABB(ref ent.BoundingBox))
                    {
                        ent.CurrentDistance = ent.StreamingDistance;
                        proj.Entities.Add(ent);
                        if ((isshadow == false) && (ent.Lights != null))
                        {
                            proj.Lights.Add(ent);
                        }
                    }
                }
            }

            proj.SortEntities();


            if (isscreen)
            {
                UpdateStreamingPosition(proj.Params.Position);
            }
        }


        public override void GetAssets(uint typeHash, List<Asset> assets)
        {
            //base.GetAssets(typeHash, assets);
            var archs = FileManager?.DataFileMgr?.AllArchetypes;
            if (archs == null) return;
            foreach (var arch in archs)
            {
                assets.Add(new GTA4MapAsset(this, arch.Value));
            }
        }

    }

    public class GTA4MapFileCache : StreamingCache
    {
        public Img3FileManager FileManager;
        private Dictionary<Img3ResourceType, StreamingCacheDict<JenkHash>> Cache = new Dictionary<Img3ResourceType, StreamingCacheDict<JenkHash>>();
        private StreamingCacheDict<JenkHash> GetCache(Img3ResourceType ext)
        {
            if (!Cache.TryGetValue(ext, out var cache))
            {
                cache = new StreamingCacheDict<JenkHash>(this);
                Cache[ext] = cache;
            }
            return cache;
        }
        private StreamingCacheDict<JenkHash> BoundsCache;


        public GTA4MapFileCache(Img3FileManager fman)
        {
            FileManager = fman;
            BoundsCache = new StreamingCacheDict<JenkHash>(this);
        }


        public override void BeginFrame()
        {
            base.BeginFrame();
            foreach (var cache in Cache)
            {
                cache.Value.RemoveOldItems();
            }
            BoundsCache.RemoveOldItems();
        }

        public TexturePack GetTexturePack(JenkHash hash)
        {
            var ext = Img3ResourceType.Texture;
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("GTA4Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadTexturePack(entry);
                    }
                    catch
                    { }
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as TexturePack;
        }
        public PiecePack GetPiecePack(JenkHash hash, Img3ResourceType ext, out bool loaddeps)
        {
            var cache = GetCache(ext);
            loaddeps = false;
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("GTA4Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadPiecePack(entry);
                    }
                    catch
                    { }
                }
                loaddeps = true;
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as PiecePack;
        }
        public Piece GetPiece(BaseArchetype archetype)
        {
            if (archetype == null) return null;

            Piece piece = null;
            PiecePack pack = null;
            JenkHash assetName = JenkHash.GenHash(archetype.Name?.ToLowerInvariant());
            JenkHash textureDictionary = JenkHash.GenHash(archetype.TxdName?.ToLowerInvariant());
            JenkHash drawableDictionary = JenkHash.GenHash(archetype.LODModel?.ToLowerInvariant());
            var loaddeps = false;
            if ((drawableDictionary != 0) && (drawableDictionary != 0x3ADB3357)) //"null"
            {
                pack = GetPiecePack(drawableDictionary, Img3ResourceType.Model, out loaddeps);
                pack?.Pieces?.TryGetValue(assetName, out piece);
                loaddeps = true;
            }
            else
            {
                pack = GetPiecePack(assetName, Img3ResourceType.Model, out loaddeps);
                if (pack == null)
                {
                    pack = GetPiecePack(assetName, Img3ResourceType.ModelFrag, out loaddeps);
                }
                piece = pack?.Piece;
            }

            if (piece?.AllModels != null)
            {
                var txds = new List<TexturePack>();
                void addTxd(JenkHash h)
                {
                    var txd = GetTexturePack(h);
                    if (txd != null)
                    {
                        txds.Add(txd);
                    }
                }
                FileManager.GetTxds(textureDictionary, addTxd);

                if (loaddeps)
                {
                    FileManager.ApplyTextures(piece, txds);
                }

            }


            if (piece != null)
            {
                JenkHash ideName = archetype.Ide?.FileEntry?.ShortNameHash ?? 0;
                if (ideName != 0)//try load item collisions from wbd
                {
                    var wbd = GetPiecePack(ideName, Img3ResourceType.Bounds, out loaddeps);
                    if (wbd?.Pieces != null)
                    {
                        if (wbd.Pieces.TryGetValue(assetName, out var cpiece))
                        {
                            piece.Collider = cpiece.Collider;
                        }
                    }
                    if (piece.Collider == null)
                    {
                        //try to load colliders from other wbd files in the same archive as the ide name... (yuk!)
                        var entry = FileManager.DataFileMgr.TryGetStreamEntry(ideName, Img3ResourceType.Bounds);
                        if (entry?.Archive?.AllEntries != null)
                        {
                            foreach (Img3FileEntry sube in entry.Archive.AllEntries)
                            {
                                if (sube.ResourceType != Img3ResourceType.Bounds) continue;
                                if (sube.NameLower.EndsWith(".wbd") == false) continue;
                                if (sube.ShortNameHash == ideName) continue;
                                
                                wbd = GetPiecePack(sube.ShortNameHash, Img3ResourceType.Bounds, out loaddeps);
                                if (wbd?.Pieces != null)
                                {
                                    if (wbd.Pieces.TryGetValue(assetName, out var cpiece))
                                    {
                                        piece.Collider = cpiece.Collider;
                                        break;
                                    }
                                    else
                                    { }
                                }
                                else
                                { }
                            }
                        }
                    }
                }
            }

            return piece;
        }
        public Entity GetStaticBounds(JenkHash hash)
        {
            if (!BoundsCache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var pack = GetPiecePack(hash, Img3ResourceType.Bounds, out var loaddeps);
                var piece = pack?.Piece;
                if (piece == null)
                {
                    if (pack?.Pieces != null)
                    {
                        pack.Pieces.TryGetValue(hash, out piece);
                    }
                }
                if (piece != null)
                {
                    var ent = new Entity(piece);
                    cacheItem.Object = ent;
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            BoundsCache[hash] = cacheItem;
            return cacheItem.Object as Entity;
        }

    }


    public class GTA4MapAsset : Asset
    {
        public GTA4Map Map;
        public BaseArchetype Archetype;

        public GTA4MapAsset(GTA4Map map, BaseArchetype arch)
        {
            Map = map;
            Level = map;
            Archetype = arch;
            Name = arch?.Name ?? "null!";
            DelayLoad = true;
        }

        public override void DelayLoadPiece()
        {
            Map.Cache.RequestLoadAsset(this);
            Map.StreamUpdateRequest = true;
        }
        public override void LoadPiece()
        {
            Piece = Map.Cache.GetPiece(Archetype);
        }

    }

}
