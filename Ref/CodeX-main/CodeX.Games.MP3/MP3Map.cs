using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.Files;
using CodeX.Games.MP3.RPF4;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace CodeX.Games.MP3
{
    public class MP3Map : StreamingLevel<MP3Game, MP3MapFileCache, Rpf4FileManager>
    {
        public Dictionary<JenkHash, WplFile> WplFiles;
        public Dictionary<JenkHash, WplFile> CurNodes;
        public Dictionary<JenkHash, WplFile> StreamNodesPrev;
        public Dictionary<JenkHash, WplFile> StreamNodes;

        public Statistic NodeCountStat = Statistics.Register("MP3Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("MP3Map.EntityCount", StatisticType.Counter);

        public static Setting StartPositionSetting = Settings.Register("MP3Map.StartPosition", SettingType.Vector3, new Vector3(53.0f, -83.0f, 95.0f));

        public MP3Map(MP3Game game) : base(game, "MP3 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();
            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));
        }

        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("MP3Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Rpf4FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise MP3.");
            }

            Core.Engine.Console.Write("MP3Map", "Initialising " + Game.Name + " map...");

            var dfm = FileManager.DataFileMgr;
            var strmbinfiles = dfm.StreamEntries[Rpf4ResourceType.None];
            WplFiles = new Dictionary<JenkHash, WplFile>();

            foreach (var rwpl in dfm.RootIpls)
            {
                WplFiles[rwpl.Key] = rwpl.Value;
            }

            if (Rpf4DataFileMgr.LevelSetting.GetString() != "mp3")
            {
                foreach (var kvp in strmbinfiles) //Load all stream wpls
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
                            WplFiles[hash] = wpl;
                        }
                    }
                }
            }

            foreach (var kvp in WplFiles) //Assign parents to wpls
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
                }
            }

            foreach (var kvp in WplFiles) //assign archetypes and parents to entities, and generate 
            {
                var wpl = kvp.Value;
                var bbmin = new Vector3(float.MaxValue);
                var bbmax = new Vector3(float.MinValue);
                var semin = new Vector3(float.MaxValue);
                var semax = new Vector3(float.MinValue);

                if (wpl.Insts != null)
                {
                    if (wpl.RootEntities == null)
                    {
                        wpl.RootEntities = new List<WplEntity>();
                    }

                    foreach (var inst in wpl.Insts)
                    {
                        if (dfm.AllArchetypes.TryGetValue(inst.ModelName, out inst.Archetype))
                        {
                            if (inst.LodDist <= 0)
                            {
                                inst.LodDistMax = inst.Archetype.DrawDistance;
                            }
                            else
                            {
                                inst.LodDistMax = inst.LodDist;
                            }

                            var bs = inst.Archetype.BoundingSphere;
                            var bb = inst.Archetype.BoundingBox;
                            inst.UpdateBounds(ref bs, ref bb);

                            bbmin = Vector3.Min(bbmin, inst.BoundingBox.Minimum);
                            bbmax = Vector3.Max(bbmax, inst.BoundingBox.Maximum);
                            semin = Vector3.Min(semin, inst.BoundingBox.Minimum - new Vector3(inst.LodDistMax));
                            semax = Vector3.Max(semax, inst.BoundingBox.Maximum + new Vector3(inst.LodDistMax));
                        }

                        if (inst.ParentIndex >= 0)
                        {
                            if (wpl.Parent != null)
                            {
                                if (wpl.Parent.Insts != null)
                                {
                                    if (inst.ParentIndex < wpl.Parent.Insts.Length)
                                    {
                                        inst.LodParent = wpl.Parent.Insts[inst.ParentIndex];
                                    }
                                }
                            }
                            else
                            {
                                if (inst.ParentIndex < wpl.Insts.Length)
                                {
                                    inst.LodParent = wpl.Insts[inst.ParentIndex];
                                }
                            }
                        }
                        if (inst.LodParent != null)
                        {
                            inst.LodParent.AddLodChild(inst);
                        }
                        else
                        {
                            wpl.RootEntities.Add(inst);
                        }
                    }
                }
                if (wpl.MloPortals != null)
                {
                    foreach (var inst in wpl.MloPortals)
                    {
                        var hash = JenkHash.GenHash(inst.ModelName.ToLowerInvariant());
                        if (dfm.AllArchetypes.TryGetValue(hash, out var archetype))
                        {
                            inst.DoorArchetype = archetype;
                            inst.LodDistMax = archetype.DrawDistance;

                            var bs = archetype.BoundingSphere;
                            var bb = archetype.BoundingBox;
                            inst.UpdateBounds(ref bs, ref bb);

                            bbmin = Vector3.Min(bbmin, inst.BoundingBox.Minimum);
                            bbmax = Vector3.Max(bbmax, inst.BoundingBox.Maximum);
                            semin = Vector3.Min(semin, inst.BoundingBox.Minimum - new Vector3(100.0f));
                            semax = Vector3.Max(semax, inst.BoundingBox.Maximum + new Vector3(100.0f));
                        }
                    }
                }

                if (bbmin.X != float.MaxValue)
                {
                    wpl.BoundingBox = new BoundingBox(bbmin, bbmax);
                    wpl.StreamingBox = new BoundingBox(semin, semax);
                }
            }

            foreach (var kvp in WplFiles)//calculate ChildLodDist for parent entities
            {
                var wpl = kvp.Value;
                if (wpl.Insts != null)
                {
                    foreach (var inst in wpl.Insts)
                    {
                        if (inst.LodChildren != null)
                        {
                            var cloddist = 0.0f;
                            foreach (var child in inst.LodChildren)
                            {
                                cloddist = Math.Max(cloddist, child.LodDistMax);
                            }
                            inst.LodDistMin = cloddist;
                        }
                    }
                }
            }

            Cache = new MP3MapFileCache(FileManager);
            CurNodes = new Dictionary<JenkHash, WplFile>();
            StreamNodesPrev = new Dictionary<JenkHash, WplFile>();
            StreamNodes = new Dictionary<JenkHash, WplFile>();
            StreamPosition = DefaultSpawnPoint;
            Core.Engine.Console.Write("MP3Map", Game.Name + " map initialised.");
            return true;
        }

        protected override bool StreamingUpdate() //At this point we should have ~500MB of used RAM at the 1st call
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

            foreach (var kvp in nodes) //Find current entities for max lod level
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
            foreach (var ent in ents) //Make sure all current entities' assets are loaded
            {
                var upd = (ent.Piece == null);
                ent.Piece = Cache.GetPiece(((WplEntity)ent).Archetype);

                if (upd && (ent.Piece != null))
                {
                    ent.EnsurePieceLightInstances();
                    ent.UpdateBounds();
                }      
            }

            NodeCountStat.SetCounter(nodes.Count);
            EntityCountStat.SetCounter(ents.Count);

            StreamNodes = nodes;
            if (needsAnotherUpdate)
                StreamUpdateRequest = true;
            return true;
        }

        private void RecurseAddStreamEntity(WplEntity e, ref Vector3 spos, HashSet<Entity> ents)
        {
            if (e.IsActive(TimeOfDayHour) == false) return;
            if (e.Lights != null)
            {
                var disable = (TimeOfDay > 6.75f) && (TimeOfDay < 19.25f);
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
                }
            }
            else if ((e.LodParent != null) && (e.LodParent.StreamingDistance < e.LodParent.LodDistMin))
            {
                ents.Add(e);
            }
        }

        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);
            var ents = proj.View.ViewEntities ?? StreamEntities.ActiveSet;

            if (ents != null)
            {
                foreach (var ent in ents)
                {
                    if (ent == null) continue;
                    if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
                    if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;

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
                assets.Add(new MP3MapAsset(this, arch.Value));
            }
        }
    }

    public class MP3MapFileCache : StreamingCache
    {
        public Rpf4FileManager FileManager;
        private Dictionary<Rpf4ResourceType, StreamingCacheDict<JenkHash>> Cache = new Dictionary<Rpf4ResourceType, StreamingCacheDict<JenkHash>>();
        private StreamingCacheDict<JenkHash> GetCache(Rpf4ResourceType ext)
        {
            if (!Cache.TryGetValue(ext, out var cache))
            {
                cache = new StreamingCacheDict<JenkHash>(this);
                Cache[ext] = cache;
            }
            return cache;
        }


        public MP3MapFileCache(Rpf4FileManager fman)
        {
            FileManager = fman;
        }

        public override void BeginFrame()
        {
            base.BeginFrame();
            foreach (var cache in Cache)
            {
                cache.Value.RemoveOldItems();
            }
        }

        public TexturePack GetTexturePack(JenkHash hash)
        {
            var ext = Rpf4ResourceType.Texture;
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("MP3Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadTexturePack(entry);
                    }
                    catch  { }
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as TexturePack;
        }

        public PiecePack GetPiecePack(JenkHash hash, Rpf4ResourceType ext, out bool loaddeps)
        {
            ext = Rpf4ResourceType.Model;
            var cache = GetCache(ext);
            loaddeps = false;
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);

                if (entry != null)
                {
                    Core.Engine.Console.Write("MP3Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadPiecePack(entry);
                    }
                    catch { }
                }
                loaddeps = true;
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as PiecePack;
        }

        public Piece GetPiece(BaseArchetype archetype)
        {
            if (archetype == null)
                return null;

            Piece piece = null;
            PiecePack pack = null;
            JenkHash assetName = JenkHash.GenHash(archetype.Name?.ToLowerInvariant());
            JenkHash textureDictionary = JenkHash.GenHash(archetype.TxdName?.ToLowerInvariant());
            JenkHash drawableDictionary = JenkHash.GenHash(archetype.LODModel?.ToLowerInvariant());

            var loaddeps = false;
            if ((drawableDictionary != 0) && (drawableDictionary != 0x3ADB3357)) //"null"
            {
                pack = GetPiecePack(drawableDictionary, Rpf4ResourceType.None, out loaddeps);
                pack?.Pieces?.TryGetValue(assetName, out piece);
                loaddeps = true;
            }
            else
            {
                pack = GetPiecePack(assetName, Rpf4ResourceType.None, out loaddeps);
                if (pack == null)
                {
                    pack = GetPiecePack(assetName, Rpf4ResourceType.None, out loaddeps);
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
            return piece;
        }
    }



    public class MP3MapAsset : Asset
    {
        public MP3Map Map;
        public BaseArchetype Archetype;

        public MP3MapAsset(MP3Map map, BaseArchetype arch)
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