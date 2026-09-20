using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RPF8;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.RDR2
{
    public class RDR2Map : StreamingLevel<RDR2Game, RDR2MapFileCache, Rpf8FileManager>
    {
        public Dictionary<JenkHash, RDR2MapNode> MapNodeDict;
        public StreamingSet<RDR2MapNode> StreamNodes;
        public RDR2MapDataCullBoxFile CullBoxFile;
        public List<RDR2MapDataCullBox> ActiveCullBoxes;
        public HashSet<JenkHash> ActiveCullContainers;
        public Dictionary<JenkHash, RDR2BoundsStoreItem> StaticBoundsStore;
        public Dictionary<JenkHash, RDR2BoundsStoreItem> InteriorBoundsStore;
        public Dictionary<JenkHash, RDR2MapDataGroup> MapDataGroups;
        public RDR2MapStatesFile MapStatesFile;
        public Dictionary<ulong, bool> InteriorEntitySetsStates;//key: miloYmapHash<<32 + entitySetHash
        public RDR2ImposterManager ImposterManager;

        public Statistic NodeCountStat = Statistics.Register("RDR2Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("RDR2Map.EntityCount", StatisticType.Counter);

        public static Setting EnabledSetting = Settings.Register("RDR2Map.Enabled", SettingType.Bool, true, true);
        public static Setting StartPositionSetting = Settings.Register("RDR2Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 150));
        public static Setting EnableInstancedProps = Settings.Register("RDR2Map.EnableInstancedProps", SettingType.Bool, true);
        public static Setting EnableInstancedGrass = Settings.Register("RDR2Map.EnableInstancedGrass", SettingType.Bool, true);


        public RDR2Map(RDR2Game game) : base(game, "RDR2 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));

            InitPhysicsSim();
            StreamCollisionsRange = 100.0f;

            Commands.Register("ReloadMapStates", "Reload mapstates.txt file", ReloadMapStatesCmd, game);
            Commands.Register("EnableIPL", "Enable or disable the specified IPL", EnableIPLCmd, game);
        }

        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("RDR2Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Rpf8FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise RDR2.");
            }

            if (EnabledSetting.GetBool() == false)
            {
                Cache = new RDR2MapFileCache(FileManager);
                return true;
            }

            var dfm = FileManager.DataFileMgr;
            Cache = new RDR2MapFileCache(FileManager);
            StreamNodes = new StreamingSet<RDR2MapNode>();
            CullBoxFile = new RDR2MapDataCullBoxFile(dfm.MetaLoad("common:/data/mapdatacullboxes_new.meta"));
            ActiveCullBoxes = new List<RDR2MapDataCullBox>();
            ActiveCullContainers = new HashSet<JenkHash>();
            InteriorEntitySetsStates = new Dictionary<ulong, bool>();
            ImposterManager = new RDR2ImposterManager(this);
            StreamPosition = DefaultSpawnPoint;


            MapNodeDict = new Dictionary<JenkHash, RDR2MapNode>();
            var ymapentries = dfm.StreamEntries[dfm.GetStreamEntriesIndex(Rpf8FileExt.ymap)];
            foreach (var kvp in ymapentries)
            {
                var mapnode = new RDR2MapNode(kvp.Value, FileManager);
                MapNodeDict[mapnode.NameHash] = mapnode;
            }


            StaticBoundsStore = new Dictionary<JenkHash, RDR2BoundsStoreItem>();
            InteriorBoundsStore = new Dictionary<JenkHash, RDR2BoundsStoreItem>();
            var boundsStore = dfm.BoundsCache;//filter this to only the current stream entries
            var interiorBounds = dfm.InteriorBoundsLookup;
            var ybnentries = dfm.StreamEntries[(int)Rpf8FileExt.ybn];
            foreach (var kvp in ybnentries)
            {
                var entry = kvp.Value;
                if (entry == null) continue;
                var path = entry.PathLower;
                if (path.EndsWith(".ybn") == false) continue;
                var hash = entry.FileHash;//ShortNameHash
                if (boundsStore.TryGetValue(hash, out var boundsItem))
                {
                    var item = new RDR2BoundsStoreItem(boundsItem);
                    var store = interiorBounds.ContainsKey(kvp.Key) ? InteriorBoundsStore : StaticBoundsStore;
                    store[hash] = item;
                }
                else
                {
                    //(no hits here currently)
                    //TODO: load these and add to the bounds store
                }
            }




            MapDataGroups = new Dictionary<JenkHash, RDR2MapDataGroup>();
            foreach (var kvp in dfm.MapDataGroupManifest)
            {
                var group = new RDR2MapDataGroup(kvp.Value);
                MapDataGroups[group.Name] = group;
                //if (group.IsScripted) //disable all scripted map data groups by default
                //{
                //    EnableIPL(group.Name, false);
                //}
            }

            LoadMapStates();




            StreamBVH = new StreamingBVH();
            foreach (var kvp in MapNodeDict)
            {
                var mapnode = kvp.Value;
                if (mapnode.StreamingBox.Minimum != new Vector3(-1, -1, -1))
                {
                    StreamBVH.Add(mapnode);
                }
            }



            Core.Engine.Console.Write("RDR2Map", Game.Name + " map initialised.");

            return true;
        }

        protected override bool StreamingUpdate()
        {
            if (StreamNodes == null) return false;
            if (EnabledSetting.GetBool() == false) return false;

            foreach (var node in StreamNodes.PreviousSet) //unload nodes that aren't in range any more
            {
                if (!StreamNodes.ActiveSet.Contains(node))
                {
                    node.UnloadMapData();
                }
            }
            StreamNodes.BeginIteration();

            var nodes = StreamNodes.CurrentSet;
            var ents = StreamEntities.CurrentSet;
            var spos = StreamPosition;

            ActiveCullBoxes.Clear();
            ActiveCullContainers.Clear();
            foreach (var cullbox in CullBoxFile.Entries)
            {
                if (cullbox.bEnabled == false) continue;
                if (cullbox.aabb.ToBoundingBox().Contains(ref spos) == ContainmentType.Contains)
                {
                    ActiveCullBoxes.Add(cullbox);
                    if (cullbox.culledContainerHashes != null)
                    {
                        foreach (var hash in cullbox.culledContainerHashes)
                        {
                            ActiveCullContainers.Add(hash);
                        }
                    }
                }
            }

            StreamBVH.BeginIteration();
            StreamBVH.AddStreamPosition(spos);

            foreach (RDR2MapNode node in StreamBVH.StreamItems)
            {
                var n = node;
                if (n.NameHash == 0) continue;
                if (n.Enabled == false) continue;

                bool cull = false;
                while (n != null)
                {
                    if (ActiveCullContainers.Contains(n.NameHash)) { cull = true; break; }
                    if (!MapNodeDict.TryGetValue(n.ParentNameHash, out n)) break;
                }
                if (cull) continue;

                n = node;
                while (!nodes.Contains(n))
                {
                    nodes.Add(n);
                    if (n.ParentNameHash == 0) break;
                    if (!MapNodeDict.TryGetValue(n.ParentNameHash, out n)) break;
                    if (n == null) break;
                }
            }
            foreach (var node in nodes) //make sure all current nodes are loaded
            {
                node.LoadMapData(Cache.GetDataBagPack(node.NameHash, Rpf8FileExt.ymap), this);
            }
            foreach (var node in nodes) //make sure all current nodes are attached to their parents
            {
                if (node.ParentNameHash != 0)
                {
                    if (MapNodeDict.TryGetValue(node.ParentNameHash, out var parentnode))
                    {
                        node.SetParentNode(parentnode);
                    }
                }
            }
            foreach (var node in nodes) //find current entities for max lod level
            {
                var mapdata = node.MapData;
                if (mapdata?.RootEntities != null)
                {
                    foreach (RDR2Entity e in mapdata.RootEntities)
                    {
                        RecurseAddStreamEntity(e, ref spos, ents);
                    }
                }
            }
            var needsAnotherUpdate = AddExtraStreamEntities();
            foreach (var ent in ents) //make sure all current entities' assets are loaded
            {
                if (ent is RDR2MloInstance mloi)
                {
                    ent.SetPiece(Cache.GetStaticBounds(mloi.archetypeName)?.Piece);//TODO: also load hi@ collisions for interiors!
                }
                else if (ent is RDR2Entity rdre)
                {
                    ent.SetPiece(Cache.GetPiece(rdre.CArchetypeDef));
                }

                if (ent.Batch != null)
                {
                    ent.Batch.Update(ref spos);
                }
            }

            var collsRng = new Vector3(StreamCollisionsRange);
            var collsBox = new BoundingBox(spos - collsRng, spos + collsRng);
            foreach (var kvp in StaticBoundsStore)
            {
                var bnd = kvp.Value;
                if (bnd.Enabled == false) continue;
                if (bnd.Box.Contains(ref collsBox) != ContainmentType.Intersects) continue;
                var ent = Cache.GetStaticBounds(bnd.HashKey);
                if (ent == null) continue;
                switch (bnd.AssetType)
                {
                    case 0x0: break;
                    case 0x1: break;//hi@
                    case 0x2: ent.DisablePhysics = true; break;//ma@ (doesn't seem to be used in RDR2)
                    default:
                        break;
                }
                StreamCollisions.Add(ent);
            }

            NodeCountStat.SetCounter(nodes.Count);
            EntityCountStat.SetCounter(ents.Count);

            StreamNodes.EndIteration();
            if (needsAnotherUpdate) StreamUpdateRequest = true;

            return true;
        }

        private void RecurseAddStreamEntity(RDR2Entity e, ref Vector3 spos, HashSet<Entity> ents)
        {
            if (e.IsActive(TimeOfDayHour) == false) return;
            if (e.Lights != null)
            {
                foreach (var light in e.Lights)
                {
                    if (light is RDR2Light rdrlight)
                    {
                        light.Params.Disabled = !rdrlight.IsActive(TimeOfDayHour);
                    }
                }
            }

            if (e.Batch != null)
            {
                if (e is RDR2GrassBatch gb)
                {
                    if (EnableInstancedGrass.GetBool() == false) return;
                    if (gb.IsSLODList) return;
                    //return;
                }
                if (e is RDR2PropBatch pb)
                {
                    if (EnableInstancedProps.GetBool() == false) return;
                    //return;
                }

                var d = (e.Position - spos).Length();
                if (d > e.LodDistMax) return;
                e.StreamingDistance = (e.Batch.Lods == null) ? 1000.0f : d;//

                if (e.Batch.Lods == null)
                {
                    if (e.BoundingBox.Contains(ref spos) == ContainmentType.Contains)
                    {
                        e.StreamingDistance = 0.0f;
                    }
                }

                ents.Add(e);
                return;
            }

            e.StreamingDistance = (e.Position - spos).Length();
            if (e.BoundingBox.Contains(ref spos) == ContainmentType.Contains)
            {
                e.StreamingDistance = 0.0f;
            }
            if (e.StreamingDistance < e.LodDistMax)
            {
                if ((e.LodChildren != null) && (e.LodChildren.Count >= e.numChildren) && (e.StreamingDistance < e.LodDistMin))
                {
                    foreach (RDR2Entity c in e.LodChildren)
                    {
                        RecurseAddStreamEntity(c, ref spos, ents);
                    }
                }
                else
                {
                    ents.Add(e);
                    if (e is RDR2MloInstance mloi)
                    {
                        foreach (var mloe in mloi.Entities)
                        {
                            RecurseAddStreamEntity(mloe, ref spos, ents);
                        }
                        foreach (var mloes in mloi.EntitySets)
                        {
                            if (mloes.Enabled == false) continue;
                            foreach (var mloe in mloes.Entities)
                            {
                                RecurseAddStreamEntity(mloe, ref spos, ents);
                            }
                        }
                    }
                }
            }
            else if ((e.LodParent != null) && (e.LodParent.StreamingDistance < e.LodParent.LodDistMin))
            {
                if ((e.StreamingDistance < (e.LodDistMax * 2.0f)) || (e.LodLevel > 1)) //this filters out HD water drawables until they are nearby, perhaps there is some flag for that instead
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

            var ents = proj.View.ViewEntities ?? StreamEntities.ActiveSet;
            if (ents != null)
            {
                foreach (RDR2Entity ent in ents)
                {
                    if (ent == null)
                    { continue; }
                    //if ((ent.Batch != null) && isshadow) continue;
                    if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
                    if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;
                    if ((isscreen || isshadow) && ent.IsReflectionProxy) continue;//todo: setting to force this?
                    if (isshadow) { if (ent.DisableShadowCasting) continue; }
                    else { if (ent.IsShadowProxy) continue; }

                    ent.CurrentDistance = ent.StreamingDistance;

                    if (proj.Frustum.ContainsAABB(ref ent.BoundingBox))
                    {
                        if (ent.Batch?.Lods != null)
                        {
                            ////add separate entities for the lod batches
                            for (int i = 0; i < ent.Batch.Lods.Length; i++)
                            {
                                var l = ent.Batch.Lods[i];
                                if (l?.RenderEntity != null)
                                {
                                    l.RenderEntity.CurrentDistance = ent.CurrentDistance;
                                    proj.Entities.Add(l.RenderEntity);
                                }
                                //if (isshadow && (i == 0)) break;
                            }
                        }
                        else
                        {
                            proj.Entities.Add(ent);
                        }
                    }

                    if ((isshadow == false) && (ent.Lights != null))
                    {
                        var box = ent.LightsBox.Transform(ent.WorldTransform);
                        if (proj.Frustum.ContainsAABB(ref box))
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
                assets.Add(new RDR2MapAsset(this, arch.Value));
            }
        }



        public override void UpdateProjectItem(ProjectItem item, ProjectItemAction action)
        {
            base.UpdateProjectItem(item, action);

            var gamepath = item.GamePath;
            if (string.IsNullOrEmpty(gamepath)) return;
            var entry = item.FileInfo as Rpf8FileEntry;
            if (entry == null) return;
            Rpf8FileManager.GetRpf8FileHashExt(gamepath, out var hash, out var ext);

            if (ext == Rpf8FileExt.ytyp)
            {
                //TODO: flag to process an update of all loaded ymap archetypes!
                if (action == ProjectItemAction.LoadFile)
                {
                }
                if (action == ProjectItemAction.UnloadFile)
                {
                }
            }
            if (ext == Rpf8FileExt.ymap)
            {
                if (action == ProjectItemAction.LoadFile)
                {
                    //make a new map node for this item, override any original and add to BVH
                    var mapPack = Cache.GetDataBagPack(hash, ext);
                    var mapNode = new RDR2MapNode(this, mapPack);
                    if (MapNodeDict.TryGetValue(hash, out var onode))
                    {
                        mapNode.OriginalNode = onode.OriginalNode ?? onode;//this will make sure to always revert to original, even if there's duplicates in the project... might cause other issues though
                        StreamBVH?.Remove(onode);
                    }
                    MapNodeDict[hash] = mapNode;
                    StreamBVH?.Add(mapNode);
                    item.FilePack = mapPack;
                    Cache.SetPinned(gamepath, true);//keep all project ymap objects loaded
                }
                if (action == ProjectItemAction.UnloadFile)
                {
                    //remove this node if it was added by the project item
                    if (MapNodeDict.TryGetValue(hash, out var tnode) && tnode.IsProjectNode)
                    {
                        MapNodeDict.Remove(hash);
                        StreamBVH?.Remove(tnode);
                        if (tnode.OriginalNode != null)
                        {
                            MapNodeDict[hash] = tnode.OriginalNode;
                            StreamBVH?.Add(tnode.OriginalNode);
                        }
                    }
                    Cache.SetPinned(gamepath, false);//make sure to revert to using original file
                }
                if (action == ProjectItemAction.PinObject)
                {
                    if (MapNodeDict.TryGetValue(hash, out var tnode))
                    {
                        tnode.IsPinned = true;
                    }
                }
                if (action == ProjectItemAction.UnpinObject)
                {
                    if (MapNodeDict.TryGetValue(hash, out var tnode))
                    {
                        tnode.IsPinned = false;
                    }
                }
            }
            if (ext == Rpf8FileExt.ybn)
            {
                var interiorBounds = FileManager.DataFileMgr.InteriorBoundsLookup;//TODO: make sure this is updated for project interiors!
                var store = interiorBounds.ContainsKey(hash) ? InteriorBoundsStore : StaticBoundsStore;
                if (action == ProjectItemAction.LoadFile)
                {
                    //ensure StaticBoundsStore or InteriorBoundsStore item
                    //TODO: handle case where project ybn extents don't mach an existing item!
                    if (store.ContainsKey(hash) == false)
                    {
                        Core.Engine.Console.Write("RDR2Map", entry.Name);
                        var bnd = (FileManager.LoadPiecePack(entry) as YbnFile)?.Bounds;
                        if (bnd != null)
                        {
                            var bsitem = new RDR2BoundsStoreItem(bnd, hash);
                            bsitem.IsProjectItem = true;
                            store[hash] = bsitem;
                        }
                    }
                }
                if (action == ProjectItemAction.UnloadFile)
                {
                    //remove StaticBoundsStore or InteriorBoundsStore item, if it was added by project
                    if (store.TryGetValue(hash, out var bsitem) && bsitem.IsProjectItem)
                    {
                        store.Remove(hash);
                    }
                }
            }

        }


        public void EnableIPL(JenkHash nameHash, bool enable)
        {
            //try to replicate the game's REQUEST_IPL/REMOVE_IPL
            MapNodeDict.TryGetValue(nameHash, out var mapnode);
            if ((mapnode == null) && enable)
            {
                //node isn't in the current streaming set - need to try load it (and parents)
                var thash = nameHash;
                while (thash != 0)
                {
                    var entry = FileManager.DataFileMgr.TryGetStreamEntry(thash, Rpf8FileExt.ymap);
                    if (entry == null) break;
                    var tnode = new RDR2MapNode(entry, FileManager, true);
                    MapNodeDict[thash] = tnode;
                    StreamBVH?.Add(tnode);
                    thash = tnode.ParentNameHash;
                    if (mapnode == null) mapnode = tnode;
                }
            }
            if (mapnode != null)
            {
                mapnode.Enabled = enable;
                var tnode = mapnode;
                while (tnode.ParentNameHash != 0)//apparently parents also need to be toggled
                {
                    if (!MapNodeDict.TryGetValue(tnode.ParentNameHash, out tnode)) break;
                    if (tnode.Enabled == enable) break;
                    tnode.Enabled = enable;
                }
            }
            else
            { }
            if (MapDataGroups.TryGetValue(nameHash, out var group))
            {
                if (group.Bounds != null)
                {
                    foreach (var bndhash in group.Bounds)
                    {
                        if (StaticBoundsStore.TryGetValue(bndhash, out var bnd))
                        {
                            bnd.Enabled = enable;
                        }
                        else
                        { }//what to do here?
                    }
                }
            }
        }
        public void EnableCullBox(JenkHash nameHash, bool enable)
        {
            //try to replicate the game's SET_MAPDATACULLBOX_ENABLED

            if (CullBoxFile?.Entries == null) return;
            foreach (var cullbox in CullBoxFile.Entries)//unfortunately there are duplicate names, so need to iterate
            {
                if (cullbox.nameHash == nameHash)
                {
                    cullbox.bEnabled = enable;
                }
            }
        }
        public void EnableInteriorEntitySet(JenkHash nameHash, Vector3 interiorPos, bool enable)
        {
            //try to replicate the game's ACTIVATE_INTERIOR_ENTITY_SET, and GET_INTERIOR_AT_COORDS
            //note: result of GET_INTERIOR_AT_COORDS seems to be based off a pool index, which we can't use here
            //so, we'll iterate the interior proxies here to resolve interiorPos to a specific ymap
            //TODO: also handle project interiors

            var ymapname = (JenkHash)0;
            var closestdist2 = float.MaxValue;
            foreach (var kvp in FileManager.DataFileMgr.InteriorProxyCache)//find the nearest proxy
            {
                var prx = kvp.Value;
                var bbMin = Vector3.Zero;//prx.BBMin;//TODO: extract these values from DataBag
                var bbMax = Vector3.Zero;//prx.BBMax;/TODO: extract these values from DataBag
                var parent = (JenkHash)0;//prx.Parent;/TODO: extract these values from DataBag
                var cen = (bbMin + bbMax) * 0.5f;
                var siz = (bbMax - bbMin) * 0.5f;
                var rel = interiorPos - cen;
                var rad2 = siz.LengthSquared();
                var dist2 = rel.LengthSquared();
                if ((dist2 <= rad2) && (dist2 <= closestdist2))
                {
                    ymapname = parent;
                    closestdist2 = dist2;
                }
            }
            if (ymapname == 0) return;//no interior found!

            var key = (((ulong)ymapname) << 32) + nameHash;
            InteriorEntitySetsStates[key] = enable;

        }

        public void EnableMapStateGroup(RDR2MapStateGroup group, bool enable)
        {
            group.Enabled = enable;
            if (string.IsNullOrEmpty(group.CullBox) == false)
            {
                EnableCullBox(group.CullBox.ToLowerInvariant(), enable);
            }
            foreach (var ipl in group.IPLs)
            {
                if (string.IsNullOrEmpty(ipl.Item1)) continue;
                var iplname = ipl.Item1.ToLowerInvariant();
                var iplenable = group.IsStateActive(ipl.Item2, ipl.Item3);
                EnableIPL(iplname, iplenable);
            }
            foreach (var entset in group.EntitySets)
            {
                if (string.IsNullOrEmpty(entset.Item1)) continue;
                var esenable = group.IsStateActive(entset.Item3, entset.Item4);
                EnableInteriorEntitySet(entset.Item1, entset.Item2, esenable);
            }
        }

        private void LoadMapStates()
        {
            MapStatesFile = new RDR2MapStatesFile(this);
            if (MapStatesFile.CurrentGroups != null)
            {
                foreach (var group in MapStatesFile.CurrentGroups)
                {
                    EnableMapStateGroup(group, group.Enabled);
                }
            }
        }
        private string ReloadMapStatesCmd()
        {
            StreamInvoke(() =>
            {
                LoadMapStates();
                Commands.TryExecute("EditorUI.ReloadWorldSettings");
            });
            return "Reloading Map States...";
        }
        private string EnableIPLCmd(string[] args)
        {
            var ipl = ((args != null) && (args.Length > 0)) ? args[0].ToLowerInvariant() : "";
            var arg = ((args != null) && (args.Length > 1)) ? args[1].ToLowerInvariant() : "";
            var enable = (arg != "false") && (arg != "disable") && (arg != "0");
            if (string.IsNullOrEmpty(ipl)) return "No IPL specified! Command usage: EnableIPL <iplname> <false/disable/0>";
            StreamInvoke(() =>
            {
                EnableIPL(ipl, enable);
            });
            return $"{ipl} {(enable ? "Enabled" : "Disabled")}";
        }


        public override BaseField[] GetFields() { return BaseFields; }
        private static BaseField[] BaseFields = new[] { new MapStatesField() };
        private class MapStatesField : BaseField
        {
            public MapStatesField() : base(BaseFieldType.ObjectArray, "Map States")
            { }
            public override void GetValue(BaseObject obj, out object value)
            {
                var map = obj as RDR2Map;
                value = map?.MapStatesFile?.CurrentGroups;
            }
            public override void SetValue(BaseObject obj, object value)
            { }
            public override void SetChildEnabled(BaseObject obj, BaseObject child, bool enabled)
            {
                var map = obj as RDR2Map;
                if (map == null) return;
                var group = child as RDR2MapStateGroup;
                if (group == null) return;
                map.StreamInvoke(() =>
                {
                    map.EnableMapStateGroup(group, enabled);
                });
            }
        }
    }


    public class RDR2MapStateGroup : BaseObject
    {
        public RDR2Map Map;
        public string CullBox;
        public bool MP;
        public Dictionary<string, string> States;
        public List<(string, string, string)> IPLs = new();//name,statename,stateval
        public List<(string, Vector3, string, string)> EntitySets = new();//name,miloposition,statename,stateval
        private Dictionary<string, string[]> StateOptions;
        private BaseField[] Fields;

        public RDR2MapStateGroup(RDR2Map map)
        {
            Map = map;
        }
        public bool IsStateActive(string name, string val)
        {
            if (Enabled == false) return false;
            if (string.IsNullOrEmpty(name)) return true;
            if (States == null) return true;
            if (States.TryGetValue(name, out var cstate) == false) return true;
            return cstate == val;
        }
        public void BuildStateOptions()
        {
            if (States == null)
            {
                StateOptions = null;
                return;
            }
            var opts = new Dictionary<string, List<string>>();
            var inputs = new List<(string, string)>();
            if (States != null)
            {
                foreach (var kvp in States)
                {
                    inputs.Add((kvp.Key, kvp.Value));
                }
            }
            foreach (var ipl in IPLs)
            {
                inputs.Add((ipl.Item2, ipl.Item3));
            }
            foreach (var es in EntitySets)
            {
                inputs.Add((es.Item3, es.Item4));
            }
            foreach (var i in inputs)
            {
                var state = i.Item1;
                var val = i.Item2;
                if (string.IsNullOrEmpty(state) || string.IsNullOrEmpty(val)) continue;
                if (opts.TryGetValue(state, out var list) == false)
                {
                    list = new List<string>() { "" };//start with an empty entry, just so that's an option
                    opts[state] = list;
                }
                if (list.Contains(val) == false)
                {
                    list.Add(val);
                }
            }
            if (opts.Count == 0)
            {
                StateOptions = null;
                return;
            }
            StateOptions = new Dictionary<string, string[]>();
            foreach (var kvp in opts)
            {
                StateOptions[kvp.Key] = kvp.Value.ToArray();
            }
        }
        public override BaseField[] GetFields()
        {
            if ((Fields == null) && (StateOptions != null))
            {
                var fields = new BaseField[StateOptions.Count];
                var i = 0;
                foreach (var kvp in StateOptions)
                {
                    fields[i] = new StateField(kvp.Key, kvp.Value);
                    i++;
                }
                Fields = fields;
            }
            return Fields;
        }
        private class StateField : BaseField
        {
            private string[] Options;
            public StateField(string name, string[] options) : base(BaseFieldType.String, name)
            {
                Options = options;
            }
            public override void GetOptions(BaseObject obj, out object[] options)
            {
                options = Options;
            }
            public override void GetValue(BaseObject obj, out object value)
            {
                value = null;
                var group = obj as RDR2MapStateGroup;
                if (group == null) return;
                if (group.States == null) return;
                group.States.TryGetValue(Name, out var str);
                value = str;
            }
            public override void SetValue(BaseObject obj, object value)
            {
                var group = obj as RDR2MapStateGroup;
                if (group == null) return;
                group.Map.StreamInvoke(() =>
                {
                    if (group.States == null)
                    {
                        group.States = new Dictionary<string, string>();
                    }
                    group.States[Name] = value as string;
                    group.Map.EnableMapStateGroup(group, group.Enabled);//need to refresh this group
                });
            }
        }
    }
    public class RDR2MapStatesFile
    {
        public List<RDR2MapStateGroup> AllGroups = new();
        public RDR2MapStateGroup[] CurrentGroups;

        public RDR2MapStatesFile(RDR2Map map)
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.RDR2.mapstates.txt");
            if (System.IO.File.Exists(file) == false) return;
            var lines = System.IO.File.ReadAllLines(file);
            if (lines == null) return;
            var delims = new[] { ' ', '\t' };
            var splitopt = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
            var group = (RDR2MapStateGroup)null;
            var section = Section.None;
            foreach (var line in lines)
            {
                var comment = line.IndexOf("//");
                var tline = (comment >= 0) ? line.Substring(0, comment) : line;
                var parts = tline.Split(delims, splitopt);
                if (parts == null) continue;
                if (parts.Length == 0) continue;
                if (parts[0].StartsWith("group:"))
                {
                    section = Section.None;
                    group = new RDR2MapStateGroup(map);
                    group.Name = parts[0].Substring(6);
                    group.Enabled = true;
                    AllGroups.Add(group);
                    for (int i = 1; i < parts.Length; i++)
                    {
                        var subparts = parts[i].Split(':', splitopt);
                        if (subparts == null) continue;
                        if (subparts.Length < 2) continue;
                        var fname = subparts[0];
                        var fval = subparts[1];
                        var fval2 = (subparts.Length > 2) ? subparts[2] : null;
                        switch (fname)
                        {
                            case "mp": group.MP = (fval == "true"); break;
                            case "enabled": group.Enabled = (fval == "true"); break;
                            case "cullbox": group.CullBox = fval; break;
                        }
                    }
                }
                else if (parts[0] == "ipls:")
                {
                    section = Section.IPLs;
                }
                else if (parts[0] == "states:")
                {
                    section = Section.States;
                }
                else if (parts[0] == "entitysets:")
                {
                    section = Section.EntitySets;
                }
                else if (group != null)
                {
                    var name = parts[0]?.ToLowerInvariant();
                    if (section == Section.IPLs)
                    {
                        var stateparts = (parts.Length > 1) ? parts[1].Split(':') : null;
                        var stateplen = (stateparts != null) ? stateparts.Length : 0;
                        var statename = (stateplen > 0) ? stateparts[0] : null;
                        var stateval = (stateplen > 1) ? stateparts[1] : null;
                        group.IPLs.Add((name, statename, stateval));
                        JenkIndex.Ensure(name, "RDR2");
                    }
                    else if (section == Section.States)
                    {
                        if (group.States == null) group.States = new();
                        var val = (parts.Length > 1) ? parts[1] : "";
                        group.States[name] = val;
                    }
                    else if (section == Section.EntitySets)
                    {
                        var posx = (parts.Length > 1) ? FloatUtil.Parse(parts[1].Replace(",", "")) : 0;
                        var posy = (parts.Length > 2) ? FloatUtil.Parse(parts[2].Replace(",", "")) : 0;
                        var posz = (parts.Length > 3) ? FloatUtil.Parse(parts[3].Replace(",", "")) : 0;
                        var pos = new Vector3(posx, posy, posz);
                        var stateparts = (parts.Length > 4) ? parts[4].Split(':') : null;
                        var stateplen = (stateparts != null) ? stateparts.Length : 0;
                        var statename = (stateplen > 0) ? stateparts[0] : null;
                        var stateval = (stateplen > 1) ? stateparts[1] : null;
                        group.EntitySets.Add((name, pos, statename, stateval));
                        JenkIndex.Ensure(name, "RDR2");
                    }
                }
            }

            //var isSP = Rpf8DataFileMgr.MapSetting.GetString() != "MP";
            var currGroups = new List<RDR2MapStateGroup>();
            foreach (var g in AllGroups)
            {
                g.BuildStateOptions();

                //if (g.MP && isSP) continue;
                currGroups.Add(g);
            }
            CurrentGroups = currGroups.ToArray();
        }

        private enum Section
        {
            None,
            IPLs,
            States,
            EntitySets,
        }
    }


    public class RDR2MapNode : StreamingBVHItem
    {
        public BoundingBox StreamingBox { get; set; }
        public BoundingBox BoundingBox { get; set; }
        public JenkHash NameHash;
        public JenkHash ParentNameHash;
        public uint Flags;
        public uint ContentFlags;
        public bool DynamicStreaming;
        public bool IsParent;
        public bool IsScripted;
        public bool IsUncached;
        public bool IsProjectNode;
        public bool IsPinned;
        public bool Enabled;

        public RDR2MapData MapData;
        public RDR2MapNode ParentNode;
        public RDR2MapNode OriginalNode;//if a project node replaces an original node, it will be here to revert

        public RDR2MapNode(Rpf8FileEntry entry, Rpf8FileManager fileMan, bool loadUncached = false)
        {
            if (fileMan.DataFileMgr.MapDataCache.TryGetValue(entry.FileHash, out var cacheItem))
            {
                NameHash = cacheItem.GetHash(0x97CFED26);//"nameHash"
                ParentNameHash = cacheItem.GetHash(0xADF2C538);//"parentNameHash"
                ContentFlags = cacheItem.GetUInt32(0x6A675035);//"contentFlags"
                StreamingBox = new BoundingBox(new Vector3(
                    cacheItem.GetFloat(0x4954ED3C),//"strMinX"
                    cacheItem.GetFloat(0x3306C0A0),//"strMinY"
                    cacheItem.GetFloat(0xE4D1A437) //"strMinZ"
                ), new Vector3(
                    cacheItem.GetFloat(0xA758BF75),//"strMaxX"
                    cacheItem.GetFloat(0x899283E9),//"strMaxY"
                    cacheItem.GetFloat(0x79DDE47C) //"strMaxZ"
                ));
                BoundingBox = new BoundingBox(new Vector3(
                    cacheItem.GetFloat(0x4A6B5A4B),//"phyMinX"
                    cacheItem.GetFloat(0x2E2C21CD),//"phyMinY"
                    cacheItem.GetFloat(0x1FFE8572) //"phyMinZ"
                ), new Vector3(
                    cacheItem.GetFloat(0x78C1CB28),//"phyMaxX"
                    cacheItem.GetFloat(0x6F0CB7BE),//"phyMaxY"
                    cacheItem.GetFloat(0x5D461431) //"phyMaxZ"
                ));
                DynamicStreaming = cacheItem.GetBoolean(0xA0959197);//"bDynamicStreaming"
                IsParent = cacheItem.GetBoolean(0x884563DD);//"bIsParent"
                //ContainsBlockInfo = cacheItem.GetBoolean(0x318DA607);//"bContainsBlockInfo"
                Enabled = true;
            }
            else
            {
                IsUncached = true;
                NameHash = entry.FileHash;
                if (loadUncached == false) return;
                Core.Engine.Console.Write("RDR2Map", entry.Name);
                var mapData = fileMan.LoadDataBagPack(entry)?.Bag;
                Init(mapData);
            }
        }
        public RDR2MapNode(RDR2Map map, DataBagPack mapDataPack)
        {
            //constructor for loading pinned project ymaps
            IsPinned = true;
            IsUncached = true;
            IsProjectNode = true;
            Init(mapDataPack?.Bag);
            LoadMapData(mapDataPack, map);
        }
        public void Init(DataBag2 mapData)
        {
            if (mapData == null) return;
            NameHash = mapData.GetHash(0xE6E17F14); //"name"
            ParentNameHash = mapData.GetHash(0xA99C4651); //"parent"
            Flags = mapData.GetUInt32(0x67D26872); //"flags"
            ContentFlags = mapData.GetUInt32(0x6A675035); //"contentFlags"
            StreamingBox = new BoundingBox(
                mapData.GetFloat3(0xDD22821F), //"streamingExtentsMin"
                mapData.GetFloat3(0xA22EA335)  //"streamingExtentsMax"
            );
            BoundingBox = new BoundingBox(
                mapData.GetFloat3(0x1C75BCF1), //"entitiesExtentsMin"
                mapData.GetFloat3(0x6D074437)  //"entitiesExtentsMax"
            );
            IsScripted = (Flags & 1) != 0;
            Enabled = !IsScripted;
        }


        public void LoadMapData(DataBagPack mapDataPack, RDR2Map map)
        {
            var mapData = mapDataPack?.Bag;
            if (mapData == MapData?.CMapData) return;
            if (MapData != null)
            {
                UnloadMapData();
            }
            if (mapData != null)
            {
                MapData = new RDR2MapData(mapDataPack, map);
            }
        }
        public void UnloadMapData()
        {
            if (MapData != null)
            {
                foreach (var e in MapData.RootEntities)
                {
                    e.LodParent?.RemoveLodChild(e);
                }
                MapData.LodParent = null;
            }
            if (IsPinned == false)
            {
                MapData = null;
            }
            ParentNode = null;
        }

        public void SetParentNode(RDR2MapNode node)
        {
            if (ParentNode != node)
            {
                ParentNode = node;
                MapData?.SetParent(node?.MapData);

                //make sure MLO lod parents have the correct LodDistMin.
                //TODO: remove this when improving lods switching
                foreach (var ent in MapData.RootEntities)
                {
                    if (ent is RDR2MloInstance mloi)
                    {
                        if ((ent.LodParent != null) && (ent.LodParent.LodDistMin == 0))
                        {
                            ent.LodParent.LodDistMin = mloi.LodDistMax;
                        }
                    }
                }
            }
        }


        public override string ToString()
        {
            return NameHash.ToString();
        }

    }
    public class RDR2MapData : Level
    {
        private RDR2Map Map;
        public DataBag2 CMapData { get; set; }
        public JenkHash name;
        public JenkHash parent;
        public uint flags;
        public uint contentFlags;

        public RDR2MapData(DataBagPack mapDataPack, RDR2Map map)
        {
            Map = map;
            var dfm = map.FileManager.DataFileMgr;
            var mapData = mapDataPack.Bag;
            FilePack = mapDataPack;
            FilePack.EditorObject = this;//allow the editor access to this
            CMapData = mapData;
            name = mapData.GetHash(0xE6E17F14); //"name"
            Name = name.ToString();
            parent = mapData.GetHash(0xA99C4651); //"parent"
            flags = mapData.GetUInt32(0x67D26872); //"flags"
            contentFlags = mapData.GetUInt32(0x6A675035); //"contentFlags"
            StreamingBox = new BoundingBox(
                mapData.GetFloat3(0xDD22821F), //"streamingExtentsMin"
                mapData.GetFloat3(0xA22EA335)  //"streamingExtentsMax"
            );
            BoundingBox = new BoundingBox(
                mapData.GetFloat3(0x1C75BCF1), //"entitiesExtentsMin"
                mapData.GetFloat3(0x6D074437)  //"entitiesExtentsMax"
            );

            var entities = mapData.GetBags(0xCCAB9307); //"entities"
            if (entities != null)
            {
                foreach (var entity in entities)
                {
                    if (entity == null) continue;
                    if (entity.Class == null) continue;
                    var etype = entity.Class.Name;
                    RDR2Entity e;
                    switch (etype)
                    {
                        default:
                        case 0xCE501483://"CEntityDef"
                            e = new RDR2Entity(entity);
                            break;
                        case 0x09CC28BE://"CMloInstanceDef"
                            e = new RDR2MloInstance(entity, map);
                            break;
                    }
                    e.Index = Entities.Count;
                    e.Level = this;
                    if (e.LoadArchetype(dfm))
                    {
                        if (e is RDR2MloInstance mloInst)
                        {
                            foreach (var mloe in mloInst.Entities)
                            {
                                mloe.LoadArchetype(dfm);
                            }
                            foreach (var mloes in mloInst.EntitySets)
                            {
                                foreach (var mloe in mloes.Entities)
                                {
                                    mloe.LoadArchetype(dfm);
                                }
                            }
                        }
                    }
                    else
                    { }//des_ stuff? TODO: investigate why archetypes aren't found
                    Add(e);
                }
                foreach (var entity in Entities)
                {
                    if ((entity.ParentInParentLevel == false) && (entity.ParentIndex >= 0))
                    {
                        if (entity.ParentIndex < Entities.Count)
                        {
                            entity.LodParent = Entities[entity.ParentIndex];
                            if (entity.LodParent != null)
                            {
                                entity.LodParent.AddLodChild(entity);
                            }
                        }
                        else
                        { }
                    }
                }
            }

            var containerLods = mapData.GetBags(0xAEFF8D15); //"containerLods"
            if (containerLods != null)
            { }

            var boxOccluders = mapData.GetBags(0xED70C614); //"boxOccluders"
            if (boxOccluders != null)
            { }

            var occludeModels = mapData.GetBags(0x7F1998DD); //"occludeModels"
            if (occludeModels != null)
            { }

            var physicsDictionaries = mapData.GetArray<JenkHash>(0x38999564); //"physicsDictionaries"
            if (physicsDictionaries != null)
            { }

            var instancedData = mapData.GetBag(0x9920DC29); //"instancedData"
            if (instancedData != null)
            {
                var ImapLink = instancedData.GetHash(0x7FAE45E2); //"ImapLink"
                if (ImapLink != 0)
                { }

                var PropInstanceList = instancedData.GetBags(0xD3AF3360); //"PropInstanceList"
                if (PropInstanceList != null)
                {
                    foreach (var batch in PropInstanceList)
                    {
                        var pbatch = new RDR2PropBatch(batch, map);
                        pbatch.Level = this;
                        if (pbatch.LoadArchetype(dfm))
                        {
                            if (pbatch.Batch != null)
                            {
                                Add(pbatch);
                            }
                        }
                    }
                }

                var GrassInstanceList = instancedData.GetBags(0xF3773DD); //"GrassInstanceList"
                if (GrassInstanceList != null)
                {
                    foreach (var batch in GrassInstanceList)
                    {
                        var gbatch = new RDR2GrassBatch(batch);
                        gbatch.Level = this;

                        //if (gbatch.archetypeName == 0x32584cde) continue;//"dummy_gfx_test"  //..why are these here?
                        //if (gbatch.IsSLODList) continue; //always "dummy_gfx_test" archetype?

                        if (gbatch.LoadArchetype(dfm))
                        {
                            if (gbatch.Batch != null)
                            {
                                Add(gbatch);
                            }
                        }
                    }
                }

            }

            var timeCycleModifiers = mapData.GetBags(0xAF9C3BD9); //"timeCycleModifiers"
            if (timeCycleModifiers != null)
            { }

            var awOyxCA_0x8471928B = mapData.Get(0x8471928B);
            if (awOyxCA_0x8471928B != null)
            { }

            var dakdTAA_0x4D4A0635 = mapData.Get(0x4D4A0635);
            if (dakdTAA_0x4D4A0635 != null)
            { }

            var carGenerators = mapData.GetBags(0xC200AB4C); //"carGenerators"
            if (carGenerators != null)
            { }

            var LODLightsSOA = mapData.GetBag(0x69C2C0FA); //"LODLightsSOA"
            if (LODLightsSOA != null)
            {
                var direction = LODLightsSOA.Get(0x34DF9828); //"direction"
                if (direction != null)
                { }

            }

            var DistantLODLightsSOA = mapData.GetBag(0xB0199551); //"DistantLODLightsSOA"
            if (DistantLODLightsSOA != null)
            {
                var position = DistantLODLightsSOA.Get(0x1166164); //"position"
                if (position != null)
                { }

            }

            var block = mapData.GetBag(0xE433D77D); //"block"
            if (block != null)
            { }


        }


        public override BaseCreateType[] GetCreateTypes()
        {
            return new[] { BaseCreateType.Entity };
        }
        public override BaseObject CreateObject(BaseCreateArgs args)
        {
            if (args.Type.Name == "Entity")
            {
                var ent = new RDR2Entity(args, Map);
                ent.Level = this;
                AddObject(ent);
                return ent;
            }
            return null;
        }
        public override void AddObject(BaseObject obj, int id = -1)
        {
            if (obj is RDR2Entity ent == false) return;
            Map.StreamInvoke(() => //make sure this runs on stream thread to synchronise Entities use
            {
                if ((id >= 0) && (id <= Entities.Count) && (ent.Index == id))//this insert case happens for undo delete
                {
                    Entities.Insert(id, ent);
                    if (ent.ParentInParentLevel || (ent.ParentIndex < 0)) RootEntities.Add(ent);
                    UpdateEntityIndexes();
                    ent.LodParent?.AddLodChild(ent);//BAAAD LodParent unloaded! TODO: update all the other ymap indexes!
                }
                else
                {
                    ent.Index = Entities.Count;
                    Entities.Add(ent);
                    if (ent.ParentInParentLevel || (ent.ParentIndex < 0)) RootEntities.Add(ent);
                }
                UpdateExtents();
            });
        }
        public override void DeleteObject(BaseObject obj)
        {
            if (obj is RDR2Entity ent == false) return;
            Map.StreamInvoke(() => //make sure this runs on stream thread to synchronise Entities use
            {
                Remove(ent);
                UpdateEntityIndexes();
                UpdateExtents();
                ent.LodParent?.RemoveLodChild(ent);//BAAAD LodParent unloaded! TODO: update all the other ymap indexes!
            });
        }

        private void UpdateEntityIndexes()
        {
            for (int i = 0; i < Entities.Count; i++)
            {
                var e = Entities[i];
                if (e == null) continue;
                e.Index = i;
            }
        }


        public override void PreSaveUpdate()
        {
            base.PreSaveUpdate();
            UpdateEntitiesArray();
            UpdateExtents();
            UpdateFlags();
        }
        private void UpdateEntitiesArray()
        {
            if (CMapData == null) return;
            var entities = new List<DataBag2>();
            foreach (var e in Entities)
            {
                var ge = e as RDR2Entity;
                if (ge == null) continue;
                if (ge.CEntityDef == null) continue;
                if (ge is RDR2EntityBatch) continue;//TODO: update PropInstanceList and GrassInstanceList
                entities.Add(ge.CEntityDef);
            }
            CMapData.SetObject(0xCCAB9307, entities.ToArray()); //"entities"
        }
        public void UpdateExtents()
        {
            if (CMapData == null) return;
            var emin = new Vector3(float.MaxValue);
            var emax = new Vector3(float.MinValue);
            var smin = new Vector3(float.MaxValue);
            var smax = new Vector3(float.MinValue);

            foreach (var ent in Entities)
            {
                if (ent is RDR2EntityBatch batch)
                {
                    var box = batch.BatchAABB;
                    var lodoffset = Vector3.Zero;// new Vector3(0, 0, 100);  //IDK WHY -neos7  //dexy: i guess it's not completely necessary... //blame neos
                    var ldvec = new Vector3(batch.LodDistMax) + lodoffset;
                    emin = Vector3.Min(emin, box.Minimum);
                    emax = Vector3.Max(emax, box.Maximum);
                    smin = Vector3.Min(smin, box.Minimum - ldvec);
                    smax = Vector3.Max(smax, box.Maximum + ldvec);
                }
                else if (ent is RDR2Entity ge)
                {
                    var pos = ge.Position;
                    var ori = ge.Orientation;
                    var sca = ge.Scale;
                    var bmin = Vector3.Zero;
                    var bmax = Vector3.Zero;
                    var ldval = ge.LodDistMax;
                    var arch = ge.CArchetypeDef;
                    if (arch != null)
                    {
                        bmin = arch.GetFloat3(0xD9EF8236); //"bbMin"
                        bmax = arch.GetFloat3(0xE78AA618); //"bbMax"
                        if (ldval < 0)
                        {
                            ldval = arch.GetFloat(0xBF74DFA7); //"lodDist"
                        }
                    }
                    var obox = new BoundingBox(bmin, bmax);
                    var wbox = obox.Transform(pos, ori, sca);
                    var ldvec = new Vector3(ldval);
                    emin = Vector3.Min(emin, wbox.Minimum);
                    emax = Vector3.Max(emax, wbox.Maximum);
                    smin = Vector3.Min(smin, wbox.Minimum - ldvec);
                    smax = Vector3.Max(smax, wbox.Maximum + ldvec);
                }
            }

            var boxOccluders = CMapData.GetBags(0xED70C614); //"boxOccluders"
            if (boxOccluders != null)
            {
                foreach (var boxOccluder in boxOccluders)
                {
                    if (boxOccluder == null) continue;
                    var iCenterX = boxOccluder.GetInt16(0x02DCD2B8); //"iCenterX"
                    var iCenterY = boxOccluder.GetInt16(0x3575B7DD); //"iCenterY"
                    var iCenterZ = boxOccluder.GetInt16(0x5F380B61); //"iCenterZ"
                    var iWidth = boxOccluder.GetInt16(0x0A03AEE0); //"iWidth"
                    var iLength = boxOccluder.GetInt16(0xAA25E6E5); //"iLength"
                    var iHeight = boxOccluder.GetInt16(0xCFBD1F29); //"iHeight"
                    var iCosZ = boxOccluder.GetInt16(0xDEA62962); //"iCosZ"
                    var iSinZ = boxOccluder.GetInt16(0x508815C1); //"iSinZ"
                    var pos = new Vector3(iCenterX, iCenterY, iCenterZ) / 4.0f;
                    var siz = new Vector3(iLength, iWidth, iHeight) / 4.0f;
                    siz = new Vector3(siz.Length() * 0.5f);//TODO: should really use box rotation instead....
                    emin = Vector3.Min(emin, pos - siz);
                    emax = Vector3.Max(emax, pos + siz);
                    smin = Vector3.Min(smin, pos - siz);//check this! for some vanilla ymaps it seems right, others not
                    smax = Vector3.Max(smax, pos + siz);//occluders don't seem to have a loddist
                }
            }

            var occludeModels = CMapData.GetBags(0x7F1998DD); //"occludeModels"
            if (occludeModels != null)
            {
                foreach (var occludeModel in occludeModels)
                {
                    var bmin = occludeModel.GetFloat3(0x78E9A1BF); //"bmin"
                    var bmax = occludeModel.GetFloat3(0xBFF5EFEB); //"bmax"
                    emin = Vector3.Min(emin, bmin);
                    emax = Vector3.Max(emax, bmax);
                    smin = Vector3.Min(smin, bmin);//check this! for some vanilla ymaps it seems right, others not
                    smax = Vector3.Max(smax, bmax);//occluders don't seem to have a loddist
                }
            }

            var carGenerators = CMapData.GetBags(0xC200AB4C); //"carGenerators"
            if (carGenerators != null)
            {
                foreach (var cargen in carGenerators)
                {
                    if (cargen == null) continue;
                    var pos = cargen.GetFloat3(0x01166164); //"position"
                    var len = new Vector3(cargen.GetFloat(0x076F0293)); //"perpendicularLength"
                    emin = Vector3.Min(emin, pos - len);
                    emax = Vector3.Max(emax, pos + len);
                    smin = Vector3.Min(smin, pos - len * 2.0f); //just a random guess, maybe should be more?
                    smax = Vector3.Max(smax, pos + len * 2.0f);
                }
            }

            var LODLightsSOA = CMapData.GetBag(0x69C2C0FA); //"LODLightsSOA"
            if (LODLightsSOA != null)
            { } //TODO!

            var DistantLODLightsSOA = CMapData.GetBag(0xB0199551); //"DistantLODLightsSOA"
            if (DistantLODLightsSOA != null)
            { } //TODO!

            if (emin == new Vector3(float.MaxValue)) emin = Vector3.Zero;//just in case there was nothing here
            if (emax == new Vector3(float.MinValue)) emax = Vector3.Zero;
            if (smin == new Vector3(float.MaxValue)) smin = Vector3.Zero;
            if (smax == new Vector3(float.MinValue)) smax = Vector3.Zero;

            BoundingBox = new BoundingBox(emin, emax);
            StreamingBox = new BoundingBox(smin, smax);
            CMapData.SetFloat3(0x1C75BCF1, emin); //"entitiesExtentsMin"
            CMapData.SetFloat3(0x6D074437, emax); //"entitiesExtentsMax"
            CMapData.SetFloat3(0xDD22821F, smin); //"streamingExtentsMin"
            CMapData.SetFloat3(0xA22EA335, smax); //"streamingExtentsMax"

            if ((Map != null) && Map.MapNodeDict.TryGetValue(name, out var node) && (Map.StreamBVH != null))
            {
                //make sure to keep the map node for this ymap updated with the new extents!
                node.BoundingBox = BoundingBox;
                node.StreamingBox = StreamingBox;
                Map.StreamBVH.NeedsRebuild = true;
            }
        }
        public void UpdateFlags()
        {
            if (CMapData == null) return;
            flags = CMapData.GetUInt32(0x67D26872); //"flags"
            contentFlags = CMapData.GetUInt32(0x6A675035); //"contentFlags"

            flags = flags & 0x1u;//preserve scripted flag
            contentFlags = contentFlags & 0x200;//preserve critical flag

            foreach (var ent in Entities)
            {
                var ge = ent as RDR2Entity;
                if (ge == null) continue;
                if (ge is RDR2EntityBatch)
                {
                    contentFlags = BitUtil.SetBit(contentFlags, 10); //1024  (grass)
                    continue;
                }
                if (ge is RDR2MloInstance)
                {
                    contentFlags = BitUtil.SetBit(contentFlags, 3); //8  (interior instance)
                    continue;
                }
                switch (ge.lodLevel)
                {
                    case RDR2LodType.LODTYPES_DEPTH_ORPHANHD:
                    case RDR2LodType.LODTYPES_DEPTH_HD:
                        contentFlags = BitUtil.SetBit(contentFlags, 0); //1  (HD)
                        break;
                    case RDR2LodType.LODTYPES_DEPTH_LOD:
                        contentFlags = BitUtil.SetBit(contentFlags, 1); //2  (LOD)
                        flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                        break;
                    case RDR2LodType.LODTYPES_DEPTH_SLOD1:
                        contentFlags = BitUtil.SetBit(contentFlags, 4); //16  (SLOD)
                        flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                        break;
                    case RDR2LodType.LODTYPES_DEPTH_SLOD2:
                    case RDR2LodType.LODTYPES_DEPTH_SLOD3:
                    case RDR2LodType.LODTYPES_DEPTH_SLOD4:
                        contentFlags = BitUtil.SetBit(contentFlags, 2); //4   (SLOD2+)
                        contentFlags = BitUtil.SetBit(contentFlags, 4); //16  (SLOD)
                        flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                        break;
                }
            }

            var physicsDictionaries = CMapData.GetArray<JenkHash>(0x38999564); //"physicsDictionaries"
            if (physicsDictionaries != null)
            {
                contentFlags = BitUtil.SetBit(contentFlags, 6); //64  (physics)
            }

            var LODLightsSOA = CMapData.GetBag(0x69C2C0FA); //"LODLightsSOA"
            if (LODLightsSOA?.Get(0x34DF9828) != null) //"direction"
            {
                contentFlags = BitUtil.SetBit(contentFlags, 7); //128  (lod lights)
            }

            var DistantLODLightsSOA = CMapData.GetBag(0xB0199551); //"DistantLODLightsSOA"
            if (DistantLODLightsSOA?.Get(0x01166164) != null) //"position"
            {
                flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                contentFlags = BitUtil.SetBit(contentFlags, 8); //256  (distant lights)
            }

            var boxOccluders = CMapData.GetBags(0xED70C614); //"boxOccluders"
            var occludeModels = CMapData.GetBags(0x7F1998DD); //"occludeModels"
            if ((boxOccluders != null) || (occludeModels != null))
            {
                contentFlags = BitUtil.SetBit(contentFlags, 5); //32  (occlusion)
            }


            CMapData.SetUInt32(0x67D26872, flags); //"flags"
            CMapData.SetUInt32(0x6A675035, contentFlags); //"contentFlags"
        }

        public override string ToString()
        {
            return Name;
        }
    }
    public class RDR2MapDataGroup
    {
        public DataBag2 Bag;
        public JenkHash Name;
        public JenkHash[] Bounds;
        public uint Flags;
        public JenkHash[] WeatherTypes;
        public uint HoursOnOff;

        public bool IsTimeDependent => ((Flags & 1) != 0);
        public bool IsWeatherDependent => ((Flags & 2) != 0);
        public bool IsScripted => ((IsTimeDependent == false) && (IsWeatherDependent == false));

        public RDR2MapDataGroup(DataBag2 bag)
        {
            Bag = bag;
            Name = bag.GetHash(0xACEC22BE);//"Name"
            Bounds = bag.GetArray<JenkHash>(0xC496E4A8);//"Bounds"
            Flags = bag.GetUInt32(0x4B621302);//"Flags"
            WeatherTypes = bag.GetArray<JenkHash>(0x977C7282);//"WeatherTypes"
            HoursOnOff = bag.GetUInt32(0xF9CAC411);//"HoursOnOff"
        }
    }
    public class RDR2MapDataCullBoxFile
    {
        public List<RDR2MapDataCullBox> Entries = new List<RDR2MapDataCullBox>();

        public RDR2MapDataCullBoxFile(DataBag2 file)
        {
            var entries = file.GetBags(0x37B8D303); //"entries"
            if (entries != null)
            {
                foreach (var item in entries)
                {
                    Entries.Add(new RDR2MapDataCullBox(item));
                }
            }
        }
    }
    public class RDR2MapDataCullBox
    {
        public string name;
        public JenkHash nameHash;
        public BoundingBox4 aabb;
        public uint[] culledContainerHashes;
        public bool bEnabled;

        public RDR2MapDataCullBox(DataBag2 item)
        {
            name = item.GetString(0xE6E17F14);//"name"
            var _aabb = item.GetBag(0x1180F0B8);//"aabb"
            if (_aabb != null)
            {
                aabb.Min = _aabb.GetFloat4(0xFE30E6F3);//"min"
                aabb.Max = _aabb.GetFloat4(0x606068C4);//"max"
            }
            culledContainerHashes = item.GetArray<uint>(0xEFC0E923);//"culledContainerHashes"
            bEnabled = item.GetBoolean(0x5403564B);//"bEnabled"

            nameHash = new(name);
        }

        public override string ToString()
        {
            return name + " : " + (culledContainerHashes?.Length??0).ToString() + " hashes";
        }
    }
    public class RDR2Entity : Entity
    {
        public DataBag2 CEntityDef { get; set; }
        public DataBag2 CArchetypeDef { get; set; }
        public JenkHash archetypeName;
        public uint flags;
        public ulong id;
        public Vector3 position;//original loaded position value
        public Quaternion rotation;//original loaded rotation value
        public RDR2LodType lodLevel;
        public uint numChildren;
        public RDR2PriorityLevel priorityLevel;
        public DataBag2[] extensions;
        public uint powerGridId;
        public uint tintValue;
        public byte blendAgeLayer;
        public byte blendAgeDirt;

        public bool DisableShadowCasting;
        public bool IsShadowProxy;
        public bool IsReflectionProxy;

        public override string Name => archetypeName.ToString();
        public RDR2MapData Ymap => (Level as RDR2MapData);
        public DataBagPack Ytyp => (CArchetypeDef?.Owner as DataBagPack);
        public RDR2MloInstance MloParent { get; set; }
        public RDR2MloEntitySet MloEntitySet { get; set; }
        public int EntityIndex => Index;


        public RDR2Entity(DataBag2 entityDef)
        {
            CEntityDef = entityDef;
            archetypeName = entityDef.GetHash(0xA023A02C); //"archetypeName"
            flags = entityDef.GetUInt32(0x67D26872); //"flags"
            id = entityDef.GetUInt64(0x1B60404D); //"id"
            position = entityDef.GetFloat3(0x1166164); //"position"
            Position = position;
            rotation = entityDef.GetFloat4(0x77DD4010).ToQuaternion(); //"rotation"
            Orientation = Quaternion.Inverse(rotation);
            OrientationInv = rotation;
            Scale = new Vector3(new Vector2(entityDef.GetFloat(0x9CA32637)), entityDef.GetFloat(0x10FB7C42)); //"scaleXY", "scaleZ"
            ParentIndex = entityDef.GetInt32(0xD89231BD); //"parentIndex"
            LodDistMax = entityDef.GetFloat(0xBF74DFA7); //"lodDist"
            LodDistMin = entityDef.GetFloat(0xCA974BCD); //"childLodDist"
            lodLevel = (RDR2LodType)entityDef.GetUInt32(0x6C8F1715); //"lodLevel"
            numChildren = entityDef.GetUInt32(0xA687AC89); //"numChildren"
            priorityLevel = (RDR2PriorityLevel)entityDef.GetUInt32(0x2691F019); //"priorityLevel"
            extensions = entityDef.GetBags(0xF17E7F28); //"extensions"
            powerGridId = entityDef.GetUInt32(0xFFEC781A); //"powerGridId"
            tintValue = entityDef.GetUInt32(0x3C852527); //"tintValue"
            blendAgeLayer = entityDef.GetUInt8(0x0DC5F270); //"blendAgeLayer"
            blendAgeDirt = entityDef.GetUInt8(0x540CA436); //"blendAgeDirt"


            ParentInParentLevel = ((flags & 0b1000) != 0);
            LodLevel = GetEngineLodLevel(lodLevel);

            DisableShadowCasting = (flags & 0x400000) != 0;
            IsShadowProxy = ((flags & 0x800000) != 0);
            IsReflectionProxy = ((flags & 0x2000000) != 0) || //interior reflection proxy
                                ((flags & 0x8000000) != 0) || //reflection proxy
                                (((flags & 0x20000000) != 0) && ((flags & 0x1000000) == 0)); //mirror proxy + not disable reflections
        }
        public RDR2Entity(DataBag2 entityDef, RDR2MloInstance mloParent, RDR2MloEntitySet entSet, int index) : this(entityDef)
        {
            Index = index;
            if (mloParent == null) return;
            MloEntitySet = entSet;
            MloParent = mloParent;
            var mloo = mloParent.rotation;
            Position = mloParent.position + mloo.Multiply(position);
            Orientation = Quaternion.Normalize(mloo * Quaternion.Inverse(rotation));
            OrientationInv = Quaternion.Inverse(Orientation);
        }
        public RDR2Entity(BaseCreateArgs args, RDR2Map map)
        {
            archetypeName = args.Asset;
            Position = args.Position;
            Orientation = args.Rotation;
            OrientationInv = Quaternion.Inverse(Orientation);
            Scale = args.Scale;
            LodDistMax = -1;//use archetype loddist
            lodLevel = RDR2LodType.LODTYPES_DEPTH_ORPHANHD;

            Rpf8Schemas.EnsureSchemas();//this might cause a hitch on the first run, but it's needed
            CEntityDef = Rpf8Schemas.RscSchema.CreateInstance("CEntityDef");
            CEntityDef.SetHash(0xA023A02C, archetypeName); //"archetypeName"
            CEntityDef.SetInt32(0xD89231BD, ParentIndex); //"parentIndex"
            CEntityDef.SetFloat(0xBF74DFA7, LodDistMax); //"lodDist"
            CEntityDef.SetFloat(0xCA974BCD, LodDistMin); //"childLodDist"
            CEntityDef.SetUInt32(0x6C8F1715, (uint)lodLevel); //"lodLevel"
            CEntityDef.SetUInt8(0x0DC5F270, 255); //"blendAgeLayer"
            CEntityDef.SetUInt8(0x540CA436, 255); //"blendAgeDirt"
            ApplyTransforms();

            LoadArchetype(map.FileManager.DataFileMgr);
        }

        public static int GetEngineLodLevel(RDR2LodType lodLevel)
        {
            switch (lodLevel)
            {
                default:
                case RDR2LodType.LODTYPES_DEPTH_ORPHANHD: return 0;
                case RDR2LodType.LODTYPES_DEPTH_HD: return 1;
                case RDR2LodType.LODTYPES_DEPTH_LOD: return 2;
                case RDR2LodType.LODTYPES_DEPTH_SLOD1: return 3;
                case RDR2LodType.LODTYPES_DEPTH_SLOD2: return 4;
                case RDR2LodType.LODTYPES_DEPTH_SLOD3: return 5;
                case RDR2LodType.LODTYPES_DEPTH_SLOD4: return 6;
            }
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool LoadArchetype(Rpf8DataFileMgr dfm)
        {
            if (dfm.AllArchetypes.TryGetValue(archetypeName, out var archetypeDef) == false) return false;
            SetArchetype(archetypeDef);
            return true;
        }

        public virtual void SetArchetype(DataBag2 archetypeDef)
        {
            CArchetypeDef = archetypeDef;

            if (LodDistMax < 0)
            {
                LodDistMax = archetypeDef.GetFloat(0xBF74DFA7); //"lodDist"
            }
            if (LodDistMin < 0)
            {
            }

            //var aexts = CArchetypeDef?.Get(0xF17E7F28) as DataBag2[]; //"extensions"
            //if (aexts != null)
            //{
            //    foreach (var aext in aexts)
            //    {
            //        if (aext == null) continue;
            //        if (aext.Class == null) continue;
            //        switch (aext.Class.Name)
            //        {
            //            case 0x0C55EA5F: //?
            //            case 0xE5B7A9F2: //?
            //            case 0x2CB3D4E3: //CExtensionDefBuoyancy
            //            case 0x821D5421: //CExtensionDefLadder
            //            case 0x2604683B: //CExtensionDefAudioEmitter
            //            case 0xFE8609BA: //CExtensionDefSwayableEffect
            //            case 0x27922C43: //CExtensionDefLightEffect
            //            case 0x06383F69: //CExtensionDefExplosionEffect
            //            case 0xE6B376F7: //CExtensionDefExpression
            //            case 0x3A26E5E1: //CExtensionDefParticleEffect
            //            case 0x15DEDA27: //CExtensionDefAudioCollisionSettings
            //                break;
            //            default:
            //                break;
            //        }
            //    }
            //}

        }

        public override void SetPiece(Piece p)
        {
            var changed = p != Piece;

            Piece = p;

            if ((p != null) && changed)
            {
                if (Batch == null)//batch bounds are set directly
                {
                    UpdateBounds();
                }
                //EnsurePieceLightInstances();
                EnsureLightInstances();
            }

            if ((tintValue != 0) && (p is Rsc8DrawableBase d))
            {
                if (d.AllModels != null)
                {
                    foreach (var model in d.AllModels)
                    {
                        if (model.Meshes == null) continue;
                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh.Textures == null) continue;
                            if (mesh.Textures.Length != 5) continue;
                            var tinttex = mesh.Textures[4];
                            if (tinttex == null) continue;
                            ColourTintValue = FloatUtil.Saturate((float)tintValue / tinttex.Height);
                            break;
                        }
                    }
                }
            }

        }

        public void EnsureLightInstances()
        {
            List<Light> lights = null;
            var box = BoundingBox;
            var skel = Piece?.Skeleton as Rsc8Skeleton;
            var aexts = CArchetypeDef?.GetBags(0xF17E7F28); //"extensions"
            if (aexts != null)
            {
                foreach (var aext in aexts)
                {
                    if (aext?.Class == null) continue;
                    if (aext.Class.Name == 0x27922C43) //CExtensionDefLightEffect
                    {
                        var name = aext.GetHash(0xE6E17F14); //"name"
                        var offsetPosition = aext.GetFloat3(0xD8950703); //"offsetPosition"
                        var instances = aext.GetBags(0x10579DF2); //"instances"
                        var fRJerEA_0xC4E96A00 = aext.Get(0xC4E96A00);

                        if (instances != null)
                        {
                            foreach (var instance in instances)
                            {
                                var light = new RDR2Light(instance, offsetPosition);
                                light.Entity = this;

                                light.AttachToSkeleton(skel);

                                if (lights == null) lights = new List<Light>();
                                lights.Add(light);

                                var b = light.BoundingBox;//.Transform(WorldTransform);
                                box.Minimum = Vector3.Min(box.Minimum, b.Minimum);
                                box.Maximum = Vector3.Max(box.Maximum, b.Maximum);
                            }
                        }
                        if (fRJerEA_0xC4E96A00 != null)
                        { }
                        if (aext.Class.Fields.Length != 4)
                        { }
                    }
                }
            }


            if ((lights != null) && (lights.Count > 0))
            {
                Lights = lights.ToArray();
                LightsBox = box;
                UpdateNeedsRenderable();
            }
        }


        public bool IsActive(int h)
        {
            if ((h < 0) || (h > 23)) return true;

            if ((CArchetypeDef != null) && (CArchetypeDef.Class != null) && (CArchetypeDef.Class.Name == 0x76B0C56C))//CTimeArchetypeDef
            {
                var tf = CArchetypeDef.GetUInt32(0x8609D52C);//timeFlags
                return ((tf >> h) & 1) == 1;
            }
            return true;
        }


        public override string GetAssetName()
        {
            return archetypeName.ToString();
        }
        public override BaseObject GetContainer()
        {
            return MloEntitySet ?? MloParent ?? base.GetContainer();
        }
        public override FilePack GetProjectFilePack()
        {
            if (MloParent != null)
            {
                return MloParent.Ytyp;//the MLO ytyp is the container of this entity
            }
            return base.GetProjectFilePack();
        }
        public override FilePack[] GetExtraFilePacks()
        {
            if (MloParent != null)
            {
                return new[] { MloParent.GetProjectFilePack() };//include milo ymap in project and pin
            }
            return base.GetExtraFilePacks();
        }
        public override void ApplyTransforms()
        {
            //apply current transform to the databag
            position = Position;//for basic ymap entity
            rotation = OrientationInv;//ymap entity rotation is inverse of the usual orientation quaternion
            if (MloParent != null) //entity in an interior
            {
                var mloi = MloParent.OrientationInv;
                position = mloi.Multiply(Position - MloParent.Position);
                rotation = Quaternion.Normalize(Quaternion.Inverse(mloi * Orientation));
            }
            CEntityDef.SetFloat3(0x1166164, position); //"position"
            CEntityDef.SetFloat4(0x77DD4010, rotation.ToVector4()); //"rotation"
            CEntityDef.SetFloat(0x9CA32637, Scale.X);//"scaleXY"
            CEntityDef.SetFloat(0x10FB7C42, Scale.Z);//"scaleZ"
        }


        public override string ToString()
        {
            return archetypeName.ToString();// + " : " + Position.ToString();
        }
    }
    public class RDR2EntityBatch : RDR2Entity
    {
        public DataBag2[] InstanceList;
        public float InstanceLodDist;
        public BoundingBox BatchAABB;
        public DataBag2 PopulationGridData;
        public ulong DeviceResources;

        //fields from PopulationGridData
        public ulong[] Bitset;
        public float CellSize;
        public sbyte GridSizeX;
        public sbyte GridSizeY;
        public sbyte RowSpan;

        //this data allows InstanceList to be rebuilt before saving/updating, because it gets destroyed to help GC
        private int InstListCount;
        private byte[] InstListData;
        private int InstListOffset;
        private DataSchemaClass InstListClass;

        public RDR2EntityBatch(DataBag2 batch) : base(batch)
        {
            InstanceList = batch.GetBags(0x1C080BB9); //"InstanceList"
            InstanceLodDist = batch.GetFloat(0xc0156d12);//"InstanceLodDist"
            DeviceResources = batch.GetUInt64(0x0dfe0758);//"DeviceResources"

            var _BatchAABB = batch.GetBag(0x6eceba6e);//"BatchAABB"
            if (_BatchAABB != null)
            {
                BatchAABB.Minimum = _BatchAABB.GetFloat4(0xfe30e6f3).XYZ();//"min"
                BatchAABB.Maximum = _BatchAABB.GetFloat4(0x606068c4).XYZ();//"max"
            }

            PopulationGridData = batch.GetBag(0xab130376);//"PopulationGridData"
            if (PopulationGridData != null)
            {
                Bitset = PopulationGridData.GetArray<ulong>(0x9928256B);//"Bitset"
                CellSize = PopulationGridData.GetFloat(0x0C70D409);//"CellSize"
                GridSizeX = PopulationGridData.GetInt8(0x6BC7D2C4);//"GridSizeX"
                GridSizeY = PopulationGridData.GetInt8(0x1E6D3810);//"GridSizeY"
                RowSpan = PopulationGridData.GetInt8(0xE88BA592);//"RowSpan"
            }


            BoundingBox = BatchAABB;
            BoundingSphere.Center = BoundingBox.Center;
            BoundingSphere.Radius = BoundingBox.Size.Length() * 0.5f;
            Position = BatchAABB.Center;
            Orientation = Quaternion.Identity;
            Scale = Vector3.One;
            ParentIndex = -1;

            UpdateWorldTransform();

            //if ((flags & 0x01000000) == 0) {} //(props only?) flag to disable billboarding?
            //if ((flags & 0x00040000) == 0) {} //(props only?) only some rocks have this flag


            //cache instance list info to allow rebuilding it later.
            if ((InstanceList != null) && (InstanceList.Length > 0))
            {
                var inst0 = InstanceList[0];
                InstListCount = InstanceList.Length;
                InstListData = inst0.Data;
                InstListOffset = inst0.Offset;
                InstListClass = inst0.Class;
            }

        }

        public override void SetArchetype(DataBag2 archetypeDef)
        {
            base.SetArchetype(archetypeDef);

            ////need to remove this once distant batches perform better
            LodDistMax = Math.Max(InstanceLodDist, BoundingSphere.Radius * 1.1f);
            //LodDistMax = InstanceLodDist;
            //LodDistMax = BoundingSphere.Radius * 1.5f;
        }


        protected RDR2Entity CreateBatchLodEntity(EntityBatchLod lod, Piece p, int pieceLod)
        {
            var e = new RDR2EntityBatchLod(this, CEntityDef);
            e.CArchetypeDef = CArchetypeDef;
            e.Level = Level;
            e.Piece = p;
            e.PieceLodOverride = pieceLod;
            e.CurrentDistance = lod.LodDist;//this isn't great...
            e.BoundingBox = BoundingBox;
            e.BoundingSphere = BoundingSphere;
            e.Position = BoundingBox.Center;
            e.Orientation = Quaternion.Identity;
            e.Scale = Vector3.One;
            e.ParentIndex = -1;
            e.SetBatchLod(lod);
            e.UpdateWorldTransform();
            return e;
        }


        protected void DestroyInstanceClasses()
        {
            //this is to try reduce GC pressure by removing unused class references.
            InstanceList = null;
            CEntityDef?.SetObject(0x1C080BB9, null); //"InstanceList"
        }
        protected void EnsureInstanceClasses()
        {
            //reconstitute the unused class references destroyed above, for saving purposes
            if (InstanceList != null) return;//already exists.
            if (InstListCount <= 0) return;
            if (InstListData == null) return;
            if (InstListClass == null) return;
            var c = InstListCount;
            var o = InstListOffset;
            InstanceList = new DataBag2[c];
            for (int i = 0; i < c; i++)
            {
                var b = new DataBag2(InstListClass, InstListData, o);
                o += (int)InstListClass.DataSize;
                InstanceList[i] = b;
            }
            CEntityDef?.SetObject(0x1C080BB9, InstanceList); //"InstanceList"
        }
        public override void PreSaveUpdate()
        {
            EnsureInstanceClasses();//make sure instance DataBags exist before saving!
        }


        public override void ApplyTransforms()
        {
            //base.ApplyTransforms();//don't apply base entity position etc to this 
            if ((Batch != null) && (InstListData != null))
            {
                //copy the edited Batch instance data back to the InstanceList DataBag
                var srcdata = Batch.Data;
                var datalen = Math.Min(srcdata.Length, InstListData.Length - InstListOffset);
                if (datalen > 0)
                {
                    Buffer.BlockCopy(srcdata, 0, InstListData, InstListOffset, datalen);
                }
            }
        }
    }
    public class RDR2EntityBatchLod : RDR2Entity
    {
        public RDR2EntityBatch Parent;
        public RDR2EntityBatchLod(RDR2EntityBatch parent, DataBag2 entityDef) : base(entityDef)
        {
            Parent = parent;
        }
        public override void ApplyTransforms()
        {
            base.ApplyTransforms();
            Parent.ApplyTransforms();//need to bounce this because we're actually rendering/editing this object
        }
    }
    public class RDR2PropBatch : RDR2EntityBatch
    {
        public RDR2Map Map;
        public Vector4 ScaleRange;
        public bool EnableEntityPromotion;
        public bool PreBakeCollision;

        public RDR2PropBatch(DataBag2 batch, RDR2Map map) : base(batch)
        {
            Map = map;
            ScaleRange = batch.GetFloat4(0xa0664ee6);//"ScaleRange"
            EnableEntityPromotion = batch.GetBoolean(0x9a953f1e);//"EnableEntityPromotion"
            PreBakeCollision = batch.GetBoolean(0xf9af3e1f);//"PreBakeCollision"

            if ((InstanceList != null) && (InstanceList.Length > 0))
            {
                var i = InstanceList[0];
                if (i != null)
                {
                    var b = new EntityBatch(this);
                    b.InstanceCount = InstanceList.Length;
                    b.InstanceLayout = 1;
                    b.InstanceScaleParams = ScaleRange;//not used?
                    b.InstanceBatchMin = new Vector4(BatchAABB.Minimum, 0.0f);
                    b.InstanceBatchSize = new Vector4(BatchAABB.Size, 0.0f);
                    b.Data = new byte[b.InstanceCount * b.StructureSize];
                    Buffer.BlockCopy(i.Data, i.Offset, b.Data, 0, b.Data.Length);

                    if (PopulationGridData != null)
                    {
                        b.InitGrid(GridSizeX, GridSizeY, CellSize);
                    }
                    else
                    { }

                    SetBatch(b);
                }


                #region InstanceList iteration
                //foreach (var inst in InstanceList)
                //{
                //    var mat = new Matrix3x4(inst.Get(0x7EE6CC43) as Vector4[]); //"InstMat"
                //    var sxy = inst.GetFloat(0x95D3A60C); //"RcpScaleXY"   //offset 48
                //    var szz = inst.GetFloat(0xDD3A8216); //"RcpScaleZ"    //offset 52
                //    var tnt = inst.GetUInt32(0x2D5482DF); //"Tint"        //offset 56
                //    var ent = new RDR2Entity(batch);
                //    if (dfm.AllArchetypes.TryGetValue(ent.archetypeName, out var archetypeDef))
                //    {
                //        ent.SetArchetype(archetypeDef);
                //    }
                //    ent.LocalTransform.Column1 = mat.Row1;
                //    ent.LocalTransform.Column2 = mat.Row2;
                //    ent.LocalTransform.Column3 = mat.Row3;
                //    ent.LocalTransform.Decompose(out ent.Scale, out ent.Orientation, out ent.Position);
                //    ent.ParentIndex = -1;
                //    //Add(ent);
                //}
                #endregion
            }

            DestroyInstanceClasses();
        }


        public override void SetPiece(Piece p)
        {
            var changed = p != Piece;

            base.SetPiece(p);

            if (changed)
            {
                if ((Batch?.Grid != null) && (CArchetypeDef != null) && (p is RSC8.Rsc8DrawableBase d))
                {
                    var tree = Map.ImposterManager.GetTreeData(archetypeName);
                    var useimposter = false;
                    if (tree != null)
                    {
                        useimposter = (tree.slodGUID >= 0);
                    }

                    var hdist = d.LodDistHigh;
                    var mdist = d.LodDistMed;
                    var ldist = d.LodDistLow;
                    var vdist = d.LodDistVlow;
                    var idist = InstanceLodDist;
                    var adist = CArchetypeDef.GetFloat(0xBF74DFA7);//"lodDist"
                    var tdist = tree?.imposterDistance ?? 0;
                    var edist = tree?.entityCreationDistance ?? 0;
                    var sdmin = tree?.SlodIndex.LodDistMin ?? 0;
                    var sdmax = tree?.SlodIndex.LodDistMax ?? 0;


                    var lodcount = 0;
                    if (d.LodHigh.Item != null) lodcount++;
                    if (d.LodMed.Item != null) lodcount++;
                    if (d.LodLow.Item != null) lodcount++;
                    if (d.LodVlow.Item != null) lodcount++;



                    if (mdist == 9998.0f) mdist = adist;
                    if (mdist > ldist) mdist = ldist;
                    if (hdist > mdist)
                    { }
                    if (useimposter) mdist = tdist;


                    Batch.InitLods(hdist, mdist, ldist);
                    Batch.Lods[0].RenderEntity = CreateBatchLodEntity(Batch.Lods[0], p, 0);
                    Batch.Lods[1].RenderEntity = CreateBatchLodEntity(Batch.Lods[1], p, 1);
                    if (d.LodLow.Item != null)
                    {
                        Batch.Lods[2].RenderEntity = CreateBatchLodEntity(Batch.Lods[2], p, 2);
                    }
                    else
                    {
                        if (useimposter)
                        {
                            var lodp = Map.ImposterManager.CreateLodPiece(d, tree);
                            var lode = CreateBatchLodEntity(Batch.Lods[2], lodp, 0);
                            lode.DisableMouseSelect = true;//don't be selecting these slods for now..
                            Batch.Lods[2].RenderEntity = lode;
                        }
                        //else
                        {
                            //Batch.Lods[2].RenderEntity = CreateBatchLodEntity(Batch.Lods[2], p, 1);
                        }
                    }
                }
                else
                { }
            }
        }

    }
    public class RDR2GrassBatch : RDR2EntityBatch
    {
        public Vector3 ScaleRange;
        public ulong slodID;
        public float LodFadeStartDist;
        public float LodInstFadeRange;
        public float OrientToTerrain;
        public bool IsSLODList;

        public RDR2GrassBatch(DataBag2 batch) : base(batch)
        {
            ScaleRange = batch.GetFloat3(0xa0664ee6);//"ScaleRange"
            slodID = batch.GetUInt64(0x9fe78fd1);//"slodID"
            LodFadeStartDist = batch.GetFloat(0x8419a4aa);//"LodFadeStartDist"
            LodInstFadeRange = batch.GetFloat(0x53cdbf13);//"LodInstFadeRange"
            OrientToTerrain = batch.GetFloat(0xc72adefa);//"OrientToTerrain"
            IsSLODList = batch.GetBoolean(0x4579099d);//"IsSLODList"

            if (IsSLODList) return;

            if ((InstanceList != null) && (InstanceList.Length > 0))
            {
                var i = InstanceList[0];
                if (i != null)
                {
                    var b = new EntityBatch(this);
                    b.InstanceCount = InstanceList.Length;
                    b.InstanceLayout = 2;
                    b.InstanceScaleParams = new Vector4(ScaleRange, 1.0f);//x:min, y:max, w:use instance normals
                    b.InstanceBatchMin = new Vector4(BatchAABB.Minimum, OrientToTerrain);
                    b.InstanceBatchSize = new Vector4(BatchAABB.Size, 0.0f);
                    b.Data = new byte[b.InstanceCount * b.StructureSize];
                    Buffer.BlockCopy(i.Data, i.Offset, b.Data, 0, b.Data.Length);

                    if (PopulationGridData != null)
                    {
                        b.InitGrid(GridSizeX, GridSizeY, CellSize);
                    }
                    else
                    { }

                    SetBatch(b);
                }




                #region InstanceList iteration
                //var min = BatchAABB.Minimum;
                //var max = BatchAABB.Maximum;
                //var siz = max - min;
                //foreach (var inst in InstanceList)
                //{
                //    var Position = inst.Get(0x0c928991) as ushort[];//"Position"
                //    var NormalX = inst.GetUInt8(0xbb0b13f0);//"NormalX"
                //    var NormalY = inst.GetUInt8(0x1051be7c);//"NormalY"
                //    var Color = inst.Get(0x4e036667) as byte[];//"Color"
                //    var Scale = inst.GetUInt8(0x3cba3fe6);//"Scale"
                //    var Ao = inst.GetUInt8(0xb2991bc4);//"Ao"
                //    var RotationIdx = inst.GetUInt8(0xba36796d);//"RotationIdx"
                //    if (IsSLODList)
                //    {
                //        var pos = min + siz * (new Vector3(Position[0], Position[1], Position[2])) / 65535.0f;
                //        if ((pos - new Vector3(-2850, -4477, -25)).Length() < 10)//palm tree slod
                //        { }
                //    }
                //}
                #endregion
            }

            DestroyInstanceClasses();
        }

        public override void SetPiece(Piece p)
        {
            var changed = p != Piece;

            base.SetPiece(p);

            if (IsSLODList) return;

            if (changed)
            {
                if ((Batch?.Grid != null) && (CArchetypeDef != null) && (p is RSC8.Rsc8DrawableBase d))
                {
                    //this really should use treeinfo.ymt to setup distances
                    var hdist = d.LodDistHigh/**2.0f*/;
                    var mdist = d.LodDistMed;
                    var ldist = InstanceLodDist;

                    if (mdist == 9998.0f)
                    {
                        mdist = CArchetypeDef.GetFloat(0xBF74DFA7);//"lodDist"
                    }

                    if (mdist > ldist)
                    { mdist = ldist; }
                    if (hdist > mdist)
                    { }

                    Batch.InitLods(hdist, mdist, ldist);
                    Batch.Lods[0].RenderEntity = CreateBatchLodEntity(Batch.Lods[0], p, 0);
                    Batch.Lods[1].RenderEntity = CreateBatchLodEntity(Batch.Lods[1], p, 1);
                    Batch.Lods[2].RenderEntity = CreateBatchLodEntity(Batch.Lods[2], p, 2);
                }
                else
                { }
            }

        }

    }
    public class RDR2Light : Light
    {
        public DataBag2 CLightAttrDef { get; set; }
        public Vector3 posn;
        public Colour3 colour;
        public byte flashiness;
        public float intensity;
        public uint flags;
        public short boneTag;
        public byte lightType;
        public byte groupId;
        public uint timeFlags;
        public float falloff;
        public float falloffExponent;
        public Vector4 cullingPlane;
        public Vector4 cullingPlane1;
        public byte shadowBlur;
        public byte shadowOpacity;
        public short padding2;
        public float roughnessMod;
        public float volIntensity;
        public float volSizeScale;
        public Colour3 volOuterColour;
        public byte lightHash;
        public float volOuterIntensity;
        public bool injectsIntoVoxels;
        public float coronaSize;
        public float volOuterExponent;
        public byte lightFadeDistance;
        public byte shadowFadeDistance;
        public byte specularFadeDistance;
        public byte volumetricFadeDistance;
        public float shadowNearClip;
        public ushort jwWnkOA_0x4855CDE5;
        public ushort aVNWOWA_0x0DA3D86E;
        public float coronaIntensity;
        public float coronaZBias;
        public JenkHash jaUgZFA_0x93C52D2C;
        public Vector3 UqAqJIA_0x52A89335;
        public float emitterSize;
        public float emitterIntensityMult;
        public float emitterTintDesaturation;
        public Vector3 direction;
        public Vector3 tangent;
        public float coneInnerAngle;
        public float coneOuterAngle;
        public float squareAspectRatio;
        public Vector3 extents;
        public uint projectedTextureKey;
        public float SSAOStrength;
        public uint QDrmaAA_0x684C08C5;
        public float falloffBias;
        public float KEQjKDA_0x3F4C1BB0;
        public float xnzMOUA_0x9C23D4E9;
        public float wrapAmount;
        public float nonDirectionality;
        public float zzffvAA_0x5B239A55;
        public float ciMauyA_0xA968034C;
        public byte zuvBbAA_0x5148E7B3;
        public bool uanzvAA_0x83161CBE;
        public float yNonDHA_0xC11AF51B;
        public float hNLtnOA_0x53A339C3;
        public float GQdKoGA_0x0F06E05A;
        public float kbeoGZA_0x724AE3FF;
        public float UuQeEIA_0x73D8B6CB;
        public float gvmiqBA_0x2EBE653A;
        public float JdptERA_0x208D587D;
        public float zsUuaBA_0x2E0E4E3C;
        public float VeekdIA_0xB4B05CF2;
        public float OBPcFAA_0x0963B563;
        public float dynamicShadowFadeDistance;
        public uint JgcwUHA_0x66657D69;
        public float blendTime;
        public float offset;
        public Vector3 pwFikYA_0x30ECA388;
        public uint NUvnFIA_0xCED22A4C;

        public bool FlagShadowsStaticCasters => (flags & 0x80) != 0;
        public bool FlagShadowsDynamicCasters => (flags & 0x100) != 0;
        public bool FlagDisabled => (flags & 0x8000) != 0;


        public RDR2Light(DataBag2 data, Vector3 offsetPosition)
        {
            CLightAttrDef = data;
            posn = data.GetStruct<Vector3>(0x39A625E4); //"posn"
            colour = data.GetStruct<Colour3>(0x5BDC13E3); //"colour"
            flashiness = data.GetUInt8(0xE4447B12); //"flashiness"
            intensity = data.GetFloat(0xEFCD993D); //"intensity"
            flags = data.GetUInt32(0x67D26872); //"flags"
            boneTag = data.GetInt16(0x29D7F7B0); //"boneTag"
            lightType = data.GetUInt8(0x1CBBBE30); //"lightType"
            groupId = data.GetUInt8(0x951BDD14); //"groupId"
            timeFlags = data.GetUInt32(0x8609D52C); //"timeFlags"
            falloff = data.GetFloat(0xCC6806E8); //"falloff"
            falloffExponent = data.GetFloat(0x2BB342BA); //"falloffExponent"
            cullingPlane = data.GetStruct<Vector4>(0x64B51E10); //"cullingPlane"
            cullingPlane1 = data.GetStruct<Vector4>(0xF48DB3A6); //"cullingPlane1"
            shadowBlur = data.GetUInt8(0xDAE93379); //"shadowBlur"
            shadowOpacity = data.GetUInt8(0xED7C0C96); //"shadowOpacity"
            padding2 = data.GetInt16(0x8BD6DABF); //"padding2"
            roughnessMod = data.GetFloat(0x4BAA50C5); //"roughnessMod"
            volIntensity = data.GetFloat(0x291D3720); //"volIntensity"
            volSizeScale = data.GetFloat(0x78F8388F); //"volSizeScale"
            volOuterColour = data.GetStruct<Colour3>(0x8822FBCE); //"volOuterColour"
            lightHash = data.GetUInt8(0x26542706); //"lightHash"
            volOuterIntensity = data.GetFloat(0xB34D77F7); //"volOuterIntensity"
            injectsIntoVoxels = data.GetBoolean(0x6ACDA1EF); //"injectsIntoVoxels"
            coronaSize = data.GetFloat(0x65A03C8B); //"coronaSize"
            volOuterExponent = data.GetFloat(0xA470B2E2); //"volOuterExponent"
            lightFadeDistance = data.GetUInt8(0x4DF55F03); //"lightFadeDistance"
            shadowFadeDistance = data.GetUInt8(0x73E32C64); //"shadowFadeDistance"
            specularFadeDistance = data.GetUInt8(0xF7698288); //"specularFadeDistance"
            volumetricFadeDistance = data.GetUInt8(0x7B33E620); //"volumetricFadeDistance"
            shadowNearClip = data.GetFloat(0x38E6C28A); //"shadowNearClip"
            jwWnkOA_0x4855CDE5 = data.GetUInt16(0x4855CDE5); //"jwWnkOA_0x4855CDE5"
            aVNWOWA_0x0DA3D86E = data.GetUInt16(0x0DA3D86E); //"aVNWOWA_0x0DA3D86E"
            coronaIntensity = data.GetFloat(0x88A2B1FB); //"coronaIntensity"
            coronaZBias = data.GetFloat(0x9639A173); //"coronaZBias"
            jaUgZFA_0x93C52D2C = data.GetHash(0x93C52D2C); //"jaUgZFA_0x93C52D2C"
            UqAqJIA_0x52A89335 = data.GetFloat3(0x52A89335); //"UqAqJIA_0x52A89335"
            emitterSize = data.GetFloat(0x48FB2B93); //"emitterSize"
            emitterIntensityMult = data.GetFloat(0x85E38C38); //"emitterIntensityMult"
            emitterTintDesaturation = data.GetFloat(0x3DDB9FA8); //"emitterTintDesaturation"
            direction = data.GetStruct<Vector3>(0x34DF9828); //"direction"
            tangent = data.GetStruct<Vector3>(0x8E6F0BA9); //"tangent"
            coneInnerAngle = data.GetFloat(0x455C3938); //"coneInnerAngle"
            coneOuterAngle = data.GetFloat(0xF8D9E344); //"coneOuterAngle"
            squareAspectRatio = data.GetFloat(0xD0E057ED); //"squareAspectRatio"
            extents = data.GetStruct<Vector3>(0x2D3F79C0); //"extents"
            projectedTextureKey = data.GetUInt32(0x402D6D92); //"projectedTextureKey"
            SSAOStrength = data.GetFloat(0xE23B9F08); //"SSAOStrength"
            QDrmaAA_0x684C08C5 = data.GetUInt32(0x684C08C5); //"QDrmaAA_0x684C08C5"
            falloffBias = data.GetFloat(0x345D14AD); //"falloffBias"
            KEQjKDA_0x3F4C1BB0 = data.GetFloat(0x3F4C1BB0); //"KEQjKDA_0x3F4C1BB0"
            xnzMOUA_0x9C23D4E9 = data.GetFloat(0x9C23D4E9); //"xnzMOUA_0x9C23D4E9"
            wrapAmount = data.GetFloat(0x383857EA); //"wrapAmount"
            nonDirectionality = data.GetFloat(0x8ABD8E7E); //"nonDirectionality"
            zzffvAA_0x5B239A55 = data.GetFloat(0x5B239A55); //"zzffvAA_0x5B239A55"
            ciMauyA_0xA968034C = data.GetFloat(0xA968034C); //"ciMauyA_0xA968034C"
            zuvBbAA_0x5148E7B3 = data.GetUInt8(0x5148E7B3); //"zuvBbAA_0x5148E7B3"
            uanzvAA_0x83161CBE = data.GetBoolean(0x83161CBE); //"uanzvAA_0x83161CBE"
            yNonDHA_0xC11AF51B = data.GetFloat(0xC11AF51B); //"yNonDHA_0xC11AF51B"
            hNLtnOA_0x53A339C3 = data.GetFloat(0x53A339C3); //"hNLtnOA_0x53A339C3"
            GQdKoGA_0x0F06E05A = data.GetFloat(0x0F06E05A); //"GQdKoGA_0x0F06E05A"
            kbeoGZA_0x724AE3FF = data.GetFloat(0x724AE3FF); //"kbeoGZA_0x724AE3FF"
            UuQeEIA_0x73D8B6CB = data.GetFloat(0x73D8B6CB); //"UuQeEIA_0x73D8B6CB"
            gvmiqBA_0x2EBE653A = data.GetFloat(0x2EBE653A); //"gvmiqBA_0x2EBE653A"
            JdptERA_0x208D587D = data.GetFloat(0x208D587D); //"JdptERA_0x208D587D"
            zsUuaBA_0x2E0E4E3C = data.GetFloat(0x2E0E4E3C); //"zsUuaBA_0x2E0E4E3C"
            VeekdIA_0xB4B05CF2 = data.GetFloat(0xB4B05CF2); //"VeekdIA_0xB4B05CF2"
            OBPcFAA_0x0963B563 = data.GetFloat(0x0963B563); //"OBPcFAA_0x0963B563"
            dynamicShadowFadeDistance = data.GetFloat(0x575E428D); //"dynamicShadowFadeDistance"
            JgcwUHA_0x66657D69 = data.GetUInt32(0x66657D69); //"JgcwUHA_0x66657D69"
            blendTime = data.GetFloat(0xD08D1113); //"blendTime"
            offset = data.GetFloat(0xA13C79EF); //"offset"
            pwFikYA_0x30ECA388 = data.GetFloat3(0x30ECA388); //"pwFikYA_0x30ECA388"
            NUvnFIA_0xCED22A4C = data.GetUInt32(0xCED22A4C); //"NUvnFIA_0xCED22A4C"



            Params.Position = posn + offsetPosition;
            Params.Direction = direction;
            Params.TangentX = tangent;
            Params.Intensity = intensity;
            Params.Type = GetEngineLightType(lightType);
            Params.Colour1 = new Vector3(colour.R, colour.G, colour.B) * Math.Min(intensity, 500.0f) * 0.02f / 255.0f;
            Params.Range = falloff;
            Params.Power = falloffExponent;
            Params.Angle1 = Math.Min(coneInnerAngle, coneOuterAngle) * 0.01745329f;
            Params.Angle2 = Math.Max(coneInnerAngle, coneOuterAngle) * 0.01745329f;
            Params.Extents = extents * 0.5f;
            Params.CastShadows = FlagShadowsStaticCasters;// || FlagShadowsDynamicCasters;
            Params.ShadowNearClip = shadowNearClip;// falloff * 0.001f;
            DisableSelfShadow = true;//TODO: find out how to properly remove this!
            UpdateBoundingBox();
        }


        public bool IsActive(int h)
        {
            if (FlagDisabled) return false;
            if ((h < 0) || (h > 23)) return true;
            return ((timeFlags >> h) & 1) == 1;
        }

        private LightType GetEngineLightType(byte t)
        {
            switch (t)
            {
                default: return LightType.Point;
                case 2: return LightType.Spot;
                case 1: return LightType.Point;
                case 4: return LightType.Capsule;
            }
        }

        public void AttachToSkeleton(Rsc8Skeleton s)
        {
            if (s == null) return;
            if (s.BonesMap == null) return;
            if (s.BonesMap.TryGetValue((ushort)boneTag, out var bone))
            {
                Params.BoneIndex = bone.Index;
                Params.UseBone = true;
            }
        }

    }
    public class RDR2MloInstance : RDR2Entity
    {
        public RDR2Map Map;

        public uint groupId;
        public uint floorId;
        public JenkHash[] defaultEntitySets;
        public uint numExitPortals;
        public uint MLOInstflags;
        public float azxAZNA_0x15810E7F;

        public uint mloFlags;
        public DataBag2[] entities;
        public DataBag2[] rooms;
        public DataBag2[] portals;
        public DataBag2[] entitySets;
        public DataBag2[] timeCycleModifiers;
        public DataBag2[] awOyxCA_0x8471928B;
        public DataBag2[] NuIPvDA_0xEC8E962B;
        public DataBag2 hOImZHA_0x2AF2E200;
        public bool tnISOEA_0xA916F55B;

        public List<RDR2Entity> Entities = new();
        public List<RDR2MloRoom> Rooms = new();
        public List<RDR2MloPortal> Portals = new();
        public List<RDR2MloEntitySet> EntitySets = new();
        public List<RDR2MloTimecycleModifier> TimecycleModifiers = new();


        public RDR2MloInstance(DataBag2 mloInstanceDef, RDR2Map map) : base(mloInstanceDef)
        {
            Map = map;
            groupId = mloInstanceDef.GetUInt32(0x951BDD14);//"groupId" (enum eInteriorGroupId)
            floorId = mloInstanceDef.GetUInt32(0x8264E631);//"floorId"
            defaultEntitySets = mloInstanceDef.GetArray<JenkHash>(0x53DF8649);//"defaultEntitySets"
            numExitPortals = mloInstanceDef.GetUInt32(0x1F837FB7);//"numExitPortals"
            MLOInstflags = mloInstanceDef.GetUInt32(0xE03B0CAA);//"MLOInstflags"
            azxAZNA_0x15810E7F = mloInstanceDef.GetFloat(0x15810E7F);

            if (mloInstanceDef.Class.Fields.Length != 24)
            { }

            Orientation = rotation;
            OrientationInv = Quaternion.Inverse(Orientation);


        }

        public override void SetArchetype(DataBag2 archetypeDef)
        {
            base.SetArchetype(archetypeDef);

            if (archetypeDef == null) return;
            if (archetypeDef.Class == null) return;
            if (archetypeDef.Class.Name != 0x10506455) return; //"CMloArchetypeDef"

            mloFlags = archetypeDef.GetUInt32(0xD607DE68);//"mloFlags"
            entities = archetypeDef.GetArray<DataBag2>(0xCCAB9307);//"entities"
            rooms = archetypeDef.GetArray<DataBag2>(0xCD20D7A8);//"rooms"
            portals = archetypeDef.GetArray<DataBag2>(0x89F7E992);//"portals"
            entitySets = archetypeDef.GetArray<DataBag2>(0x45BCB930);//"entitySets"
            timeCycleModifiers = archetypeDef.GetArray<DataBag2>(0xAF9C3BD9);//"timeCycleModifiers"
            awOyxCA_0x8471928B = archetypeDef.GetArray<DataBag2>(0x8471928B);
            NuIPvDA_0xEC8E962B = archetypeDef.GetArray<DataBag2>(0xEC8E962B);
            hOImZHA_0x2AF2E200 = archetypeDef.GetBag(0x2AF2E200);
            tnISOEA_0xA916F55B = archetypeDef.GetBoolean(0xA916F55B);

            if (archetypeDef.Class.Fields.Length != 30)
            { }

            if (entities != null)
            {
                Entities.Clear();
                foreach (var ent in entities) Entities.Add(new RDR2Entity(ent, this, null, Entities.Count));
            }
            if (rooms != null)
            {
                Rooms.Clear();
                foreach (var room in rooms) Rooms.Add(new RDR2MloRoom(room, Rooms.Count));
            }
            if (portals != null)
            {
                Portals.Clear();
                foreach (var portal in portals) Portals.Add(new RDR2MloPortal(portal, Portals.Count));
            }
            if (entitySets != null)
            {
                EntitySets.Clear();
                foreach (var entitySet in entitySets) EntitySets.Add(new RDR2MloEntitySet(entitySet, this, EntitySets.Count));
            }
            if (timeCycleModifiers != null)
            {
                TimecycleModifiers.Clear();
                foreach (var tcmod in timeCycleModifiers) TimecycleModifiers.Add(new RDR2MloTimecycleModifier(tcmod, TimecycleModifiers.Count));
            }

            if (defaultEntitySets != null)
            {
                foreach (var des in defaultEntitySets)
                {
                    foreach (var es in EntitySets)
                    {
                        if (es.name == des)
                        {
                            es.Enabled = true;
                            break;
                        }
                    }
                }
            }

        }

        public override void ApplyTransforms()
        {
            base.ApplyTransforms();
            rotation = Orientation;//MLO instance rotation is the inverse of a regular entity, so that's why this is here
            CEntityDef.SetFloat4(0x77DD4010, rotation.ToVector4()); //"rotation"
        }

        public override BaseCreateType[] GetCreateTypes()
        {
            return new[] { BaseCreateType.Entity };
        }
        public override BaseObject CreateObject(BaseCreateArgs args)
        {
            return null;//TODO!
        }
    }
    public class RDR2MloRoom : BaseObject
    {
        public string name;
        public Vector3 bbMin;
        public Vector3 bbMax;
        public float blend;
        public JenkHash timecycleName;
        public JenkHash secondaryTimecycleName;
        public uint flags;
        public uint portalCount;
        public int floorId;
        public int exteriorVisibiltyDepth;
        public uint[] attachedObjects;
        public DataBag2[] hgZvWQA_0x4B496F93;

        public RDR2MloRoom(DataBag2 room, int index)
        {
            Index = index;
            name = room.GetString(0xE6E17F14); //"name"
            bbMin = room.GetFloat3(0xD9EF8236); //"bbMin"
            bbMax = room.GetFloat3(0xE78AA618); //"bbMax"
            blend = room.GetFloat(0xEA73A60B); //"blend"
            timecycleName = room.GetHash(0xA261E0A9); //"timecycleName"
            secondaryTimecycleName = room.GetHash(0xC208509C); //"secondaryTimecycleName"
            flags = room.GetUInt32(0x67D26872); //"flags"
            portalCount = room.GetUInt32(0x41E225B3); //"portalCount"
            floorId = room.GetInt32(0x8264E631); //"floorId"
            exteriorVisibiltyDepth = room.GetInt32(0x20F3D23E); //"exteriorVisibiltyDepth"
            attachedObjects = room.GetArray<uint>(0x8E05312C); //"attachedObjects"
            hgZvWQA_0x4B496F93 = room.GetBags(0x4B496F93);

            if (room.Class.Fields.Length != 12)
            { }
        }

        public override string ToString()
        {
            return $"{Index}: {name}";
        }
    }
    public class RDR2MloPortal : BaseObject
    {
        public uint roomFrom;
        public uint roomTo;
        public uint flags;
        public uint mirrorPriority;
        public uint opacity;
        public float yqcrOIA_0x7C096C2E;
        public float dQSUZGA_0x91171666;
        public float YGHCVAA_0x96816DDF;
        public float QaucyCA_0x0854FDEE;
        public uint audioOcclusion;
        public Vector4[] corners;
        public uint[] attachedObjects;

        public RDR2MloPortal(DataBag2 portal, int index)
        {
            Index = index;
            roomFrom = portal.GetUInt32(0xF470D2FD); //"roomFrom"
            roomTo = portal.GetUInt32(0x9B649621); //"roomTo"
            flags = portal.GetUInt32(0x67D26872); //"flags"
            mirrorPriority = portal.GetUInt32(0x46A92719); //"mirrorPriority"
            opacity = portal.GetUInt32(0xD9394F28); //"opacity"
            yqcrOIA_0x7C096C2E = portal.GetFloat(0x7C096C2E);
            dQSUZGA_0x91171666 = portal.GetFloat(0x91171666);
            YGHCVAA_0x96816DDF = portal.GetFloat(0x96816DDF);
            QaucyCA_0x0854FDEE = portal.GetFloat(0x0854FDEE);
            audioOcclusion = portal.GetUInt32(0x4131E934); //"audioOcclusion"
            corners = portal.GetArray<Vector4>(0x4F42AEB3); //"corners"
            attachedObjects = portal.GetArray<uint>(0x8E05312C); //"attachedObjects"

            if (portal.Class.Fields.Length != 12)
            { }
        }

        public override string ToString()
        {
            return $"{Index}: from room {roomFrom} to room {roomTo}";
        }
    }
    public class RDR2MloEntitySet : BaseObject
    {
        public override string Name => name.ToString();
        public JenkHash name;
        public uint[] locations;
        public List<RDR2Entity> Entities = new List<RDR2Entity>();

        public RDR2MloEntitySet(DataBag2 entitySet, RDR2MloInstance mloParent, int index)
        {
            Index = index;
            name = entitySet.GetHash(0xE6E17F14); //"name"
            locations = entitySet.GetArray<uint>(0xDDFC2211); //"locations"
            var entities = entitySet.GetBags(0xCCAB9307); //"entities"

            if (entities != null)
            {
                Entities.Clear();
                foreach (var ent in entities) Entities.Add(new RDR2Entity(ent, mloParent, this, Entities.Count));
            }

            if (entitySet.Class.Fields.Length != 3)
            { }
        }

        public override BaseCreateType[] GetCreateTypes()
        {
            return new[] { BaseCreateType.Entity };
        }
        public override BaseObject CreateObject(BaseCreateArgs args)
        {
            return null;//TODO!
        }

        public override string ToString()
        {
            return $"{Index}: {name} ({Entities.Count} entities)";
        }
    }
    public class RDR2MloTimecycleModifier : BaseObject
    {
        //copied this from GTAV, but doesn't seem to be used in RDR2
        public JenkHash name;
        public Vector4 sphere;
        public float percentage;
        public float range;
        public uint startHour;
        public uint endHour;

        public RDR2MloTimecycleModifier(DataBag2 tcmod, int index)
        {
            Index = index;
            name = tcmod.GetHash(0xE6E17F14); //"name"
            sphere = tcmod.GetFloat4(0x38DA06A2); //"sphere"
            percentage = tcmod.GetFloat(0xAFB02915); //"percentage"
            range = tcmod.GetFloat(0x13D14FA4); //"range"
            startHour = tcmod.GetUInt32(0x2543DC07); //"startHour"
            endHour = tcmod.GetUInt32(0x16AF8FB2); //"endHour"

            if (tcmod.Class.Fields.Length != 6)
            { }
        }

        public override string ToString()
        {
            return $"{Index}: {name}";
        }
    }
    public class RDR2BoundsStoreItem
    {
        public JenkHash HashKey { get; set; }
        public Vector3 Min { get; set; }
        public Vector3 Max { get; set; }
        public uint AssetType { get; set; }

        public BoundingBox Box { get => new BoundingBox(Min, Max); }
        public bool Enabled = true;
        public bool IsProjectItem;

        public RDR2BoundsStoreItem(DataBag2 bag)
        {
            HashKey = bag.GetHash(0xA6CEB34F);//"hashKey"
            Min = new Vector3(bag.GetFloat(0x245D6D2B), bag.GetFloat(0xF4058C7C), bag.GetFloat(0x02102891));//minX, minY, minZ
            Max = new Vector3(bag.GetFloat(0xB76EC073), bag.GetFloat(0xCA3465FE), bag.GetFloat(0x9BD70944));//maxX, maxY, maxZ
            AssetType = bag.GetUInt8(0x069004B2);//"assetType"

            switch (AssetType)
            {
                case 0:
                case 1://hi@
                    break;
                default:
                    break;
            }

        }
        public RDR2BoundsStoreItem(Rsc8Bounds b, JenkHash hash)
        {
            HashKey = hash;
            Min = b.BoxMin;
            Max = b.BoxMax;
            AssetType = 0;
        }

        public override string ToString()
        {
            return HashKey.ToString() + ", " +
                   Min.ToString() + ", " +
                   Max.ToString() + ", " +
                   AssetType.ToString();
        }
    }
    public class RDR2ImposterManager
    {
        public RDR2Map Map;
        public Dictionary<JenkHash, RDR2TreeData> TreeDatas = new();
        public SlodIndexListItem[] SlodIndexList;
        public ImposterExtentsItem[] ImposterExtents;

        public RDR2ImposterManager(RDR2Map map)
        {
            Map = map;

            var dfm = map.FileManager?.DataFileMgr;
            if (dfm == null) return;

            LoadImposterExtents(dfm.MapLookup("common:/data/imposterextents.dat"));
            LoadSlodIndexList(dfm.MapLookup("common:/data/slodindexlist.dat"));
            LoadTreeData(dfm.MetaLoad("common:/data/treeinfo.xml"));
            LoadTreeData(dfm.MetaLoad("platform:/data/metadata/treeinfo"));

        }

        private void LoadTreeData(DataBag2 treeInfo)
        {
            var treeData = treeInfo?.GetBags(0x1A774402);//"treeData"
            if (treeData == null) return;

            foreach (var tree in treeData)
            {
                var data = new RDR2TreeData(tree);
                if (data.name == 0) continue;
                if (data.slodGUID >= 0)
                {
                    if ((SlodIndexList != null) && (SlodIndexList.Length > data.slodGUID))
                    {
                        data.SlodIndex = SlodIndexList[data.slodGUID];
                    }
                    else
                    { }
                }
                TreeDatas[data.name] = data;
            }

            if (ImposterExtents != null)
            {
                foreach (var item in ImposterExtents)
                {
                    if (TreeDatas.TryGetValue(item.Hash, out var tree))
                    {
                        tree.ImposterExtents = item;
                    }
                }
            }

        }

        private void LoadSlodIndexList(Rpf8Entry entry)
        {
            if (entry == null) return;
            var file = Map.FileManager.LoadFilePack<SlodIndexListDatFile>(entry as Rpf8FileEntry);
            SlodIndexList = file?.Items;
        }

        private void LoadImposterExtents(Rpf8Entry entry)
        {
            if (entry == null) return;
            var file = Map.FileManager.LoadFilePack<ImposterExtentsDatFile>(entry as Rpf8FileEntry);
            ImposterExtents = file?.Items;
        }


        public RDR2TreeData GetTreeData(JenkHash hash)
        {
            TreeDatas.TryGetValue(hash, out var tree);
            return tree;
        }


        public Piece CreateLodPiece(Rsc8DrawableBase d, RDR2TreeData tree)
        {

            var texs = new Texture[4];
            var texd = d.TexturePack?.Textures;//TODO: use RDR2MapFileCache.GetTxds to find non-embedded ones
            if (texd != null)
            {
                texd.TryGetValue("imposter_atlas_0", out texs[0]);
                texd.TryGetValue("imposter_atlas_1", out texs[1]);
                texd.TryGetValue("imposter_atlas_2", out texs[2]);
                texd.TryGetValue("imposter_atlas_3", out texs[3]);
            }

            var bbmin = d.BoundingBoxMin;
            var bbmax = d.BoundingBoxMax;
            var bbsiz = bbmax - bbmin;
            var scale = new Vector2(bbsiz.Z);
            var offset = new Vector2(0);
            var count = 0.0f;
            var name = d.Name;
            if (tree != null)
            {
                ref var si = ref tree.SlodIndex;
                scale = new Vector2(si.YScale * 2);//this isn't correct.... but what is???
                offset.X = si.XCenter - si.XScale;
                offset.Y = si.YCenter - si.YScale;
                count = tree.angleCount;
            }

            var ext = tree?.ImposterExtents ?? default;
            var minxs = ext.MinX;
            var maxxs = ext.MaxX;
            var minyf = ext.MinY / 1024.0f;
            var maxyf = ext.MaxY / 1024.0f;
            var verts = new List<ShapeVertex>();
            var inds = new List<ushort>();
            for (var i = 0; i < 8; i++)//build 8 quads for "rows" of the imposter
            {
                var cminy = i / 8.0f;
                var cmaxy = cminy + (1.0f / 8.0f);
                if (cmaxy <= minyf) continue;//still all before min Y
                if (cminy >= maxyf) break;//no need to go further here, all past max Y
                if (cminy < minyf) cminy = minyf;//clip current quad to min Y
                if (cmaxy > maxyf) cmaxy = maxyf;//clip current quad to max Y
                var cminx = minxs[i] / 1024.0f;
                var cmaxx = maxxs[i] / 1024.0f;
                if (cminx >= cmaxx) continue;//apparently this row is empty
                var index = verts.Count;
                var pminy = (1 - cminy) * scale.Y + offset.Y;//Y=0 is at the top of the tree... but position has Y=0 at the base
                var pmaxy = (1 - cmaxy) * scale.Y + offset.Y;
                var pminx = (0.5f - cminx) * scale.X + offset.X;
                var pmaxx = (0.5f - cmaxx) * scale.X + offset.X;
                verts.Add(new ShapeVertex(new Vector4(pminx, pminy, 0, 1), new Vector2(cminx, cminy)));
                verts.Add(new ShapeVertex(new Vector4(pmaxx, pminy, 0, 1), new Vector2(cmaxx, cminy)));
                verts.Add(new ShapeVertex(new Vector4(pminx, pmaxy, 0, 1), new Vector2(cminx, cmaxy)));
                verts.Add(new ShapeVertex(new Vector4(pmaxx, pmaxy, 0, 1), new Vector2(cmaxx, cmaxy)));
                inds.Add((ushort)(index));
                inds.Add((ushort)(index + 1));
                inds.Add((ushort)(index + 3));
                inds.Add((ushort)(index + 3));
                inds.Add((ushort)(index + 2));
                inds.Add((ushort)(index));
            }
            if (verts.Count == 0)//just have a single quad if imposter extents resulted in nothing
            {
                verts.Add(new ShapeVertex(new Vector4(0, 0, 0, 1), new Vector2(0, 0)));
                verts.Add(new ShapeVertex(new Vector4(1, 0, 0, 1), new Vector2(1, 0)));
                verts.Add(new ShapeVertex(new Vector4(0, 1, 0, 1), new Vector2(0, 1)));
                verts.Add(new ShapeVertex(new Vector4(1, 1, 0, 1), new Vector2(1, 1)));
                inds.Add(0);
                inds.Add(1);
                inds.Add(3);
                inds.Add(3);
                inds.Add(2);
                inds.Add(0);
            }

            var shape = Shape.Create(name, verts.ToArray(), inds.ToArray());
            shape.SetCoreShader<Core.Shaders.BillboardShader>(Core.Shaders.ShaderBucket.Alpha1);
            shape.ShaderInputs = shape.Shader.CreateShaderInputs();
            shape.ShaderInputs.SetFloat2(0x70C0AAAF, Vector2.One);//"BillboardSize"
            shape.ShaderInputs.SetFloat2(0x5599B92F, Vector2.Zero);//"BillboardCenter"
            shape.ShaderInputs.SetFloat2(0x2385B692, Vector2.Zero);//"BillboardUVMin"
            shape.ShaderInputs.SetFloat2(0xDE58B6F1, Vector2.One);//"BillboardUVMax"
            shape.ShaderInputs.SetFloat(0x0D229EE9, count);//"BillboardCount"
            shape.ShaderInputs.SetFloat(0x9C75A877, 0.0f);//"BillboardSlice"
            shape.ShaderInputs.SetUInt32(0xA5C7148A, 10); //"BillboardMode" - RDR2 imposters mode
            shape.Textures = texs;
            var piece = new Piece(shape);
            return piece;
        }

    }
    public class RDR2TreeData
    {
        public JenkHash name;
        public RDR2ImposterTextureResolution imposterResolution;
        public int angleCount;
        public float entityCreationDistance;
        public float imposterDistance;
        public int imposterLODIndex;
        public int imposterShadowLODIndex;
        public float slodFadeIn;
        public float slodFadeOut;
        public int slodGUID;
        public float alphaRef;
        public float alphaScale;
        public RDR2InstanceCategoryFlags categoryFlags;
        public bool vNBpOEA_0x79AE0788;
        public bool aPJWdQA_0xEDA93695;

        public SlodIndexListItem SlodIndex;//for convenience, loaded from slodindexlist using slodGUID
        public ImposterExtentsItem ImposterExtents;//also for convenience loaded from imposterextents.dat

        public RDR2TreeData(DataBag2 bag)
        {
            name = bag.GetHashKey(0xE6E17F14);//"name"
            imposterResolution = bag.GetEnum<RDR2ImposterTextureResolution>(0x2597130);//"imposterResolution"
            angleCount = bag.GetInt32(0xB418AED2);//"angleCount"
            entityCreationDistance = bag.GetFloat(0x8241FBE6);//"entityCreationDistance"
            imposterDistance = bag.GetFloat(0x7F1E2571);//"imposterDistance"
            imposterLODIndex = bag.GetInt32(0x2A68AA41);//"imposterLODIndex"
            imposterShadowLODIndex = bag.GetInt32(0xDA4C2B4C);//"imposterShadowLODIndex"
            slodFadeIn = bag.GetFloat(0xBD1A54BE);//"slodFadeIn"
            slodFadeOut = bag.GetFloat(0xD863113E);//"slodFadeOut"
            slodGUID = bag.GetInt32(0x19B87F15);//"slodGUID"
            alphaRef = bag.GetFloat(0xF291D1EA);//"alphaRef"
            alphaScale = bag.GetFloat(0x5C0E14FF);//"alphaScale"
            categoryFlags = bag.GetEnum<RDR2InstanceCategoryFlags>(0xB6A8A28C);//"categoryFlags"
            vNBpOEA_0x79AE0788 = bag.GetBoolean(0x79AE0788);
            aPJWdQA_0xEDA93695 = bag.GetBoolean(0xEDA93695);

        }

    }

    public enum RDR2LodType : uint
    {
        LODTYPES_DEPTH_HD = 0,
        LODTYPES_DEPTH_LOD = 1,
        LODTYPES_DEPTH_SLOD1 = 2,
        LODTYPES_DEPTH_SLOD2 = 3,
        LODTYPES_DEPTH_SLOD3 = 4,
        LODTYPES_DEPTH_ORPHANHD = 5,
        LODTYPES_DEPTH_SLOD4 = 6,
    }
    public enum RDR2PriorityLevel : uint
    {
        PRI_REQUIRED = 0,
        PRI_OPTIONAL_HIGH = 1,
        PRI_OPTIONAL_MEDIUM = 2,
        PRI_OPTIONAL_LOW = 3,
    }
    public enum RDR2ArchetypeAssetType : int
    {
        ASSET_TYPE_UNINITIALIZED = 0,
        ASSET_TYPE_FRAGMENT = 1,
        ASSET_TYPE_DRAWABLE = 2,
        ASSET_TYPE_DRAWABLEDICTIONARY = 3,
        ASSET_TYPE_ASSETLESS = 4,
    }
    public enum RDR2ImposterTextureResolution : int
    {
        SIZE_0x0 = 0,
        SIZE_16x16 = 1,
        SIZE_32x32 = 2,
        SIZE_64x64 = 3,
        SIZE_128x128 = 4,
        SIZE_256x256 = 5,
    }
    [Flags] public enum RDR2InstanceCategoryFlags : int
    {
        Debris = 1,
        Grass = 2,
        Bush = 4,
        Weed = 8,
        Flower = 16,
        Sapling = 32,
        Tree = 64,
        Rock = 128,
        LongGrass = 256,
    }

    public class RDR2MapAsset : Asset
    {
        public RDR2Map Map;
        public JenkHash NameHash;
        public DataBag2 Archetype;

        public RDR2MapAsset(RDR2Map map, DataBag2 arch)
        {
            Map = map;
            Level = map;
            Archetype = arch;
            NameHash = arch.GetHash(0xE6E17F14);//"name"
            Name = JenkIndex.TryGetString(NameHash);
            if (string.IsNullOrEmpty(Name) && (NameHash != 0)) Name = "0x" + NameHash.Hex;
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
    
    public class RDR2MapFileCache : StreamingCache
    {
        private Rpf8FileManager FileManager;
        private Dictionary<Rpf8FileExt, StreamingCacheDict<JenkHash>> Cache = new Dictionary<Rpf8FileExt, StreamingCacheDict<JenkHash>>();
        private StreamingCacheDict<JenkHash> GetCache(Rpf8FileExt ext)
        {
            if (!Cache.TryGetValue(ext, out var cache))
            {
                cache = new StreamingCacheDict<JenkHash>(this);
                Cache[ext] = cache;
            }
            return cache;
        }
        private StreamingCacheDict<JenkHash> BoundsCache;

        public RDR2MapFileCache(Rpf8FileManager fman)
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
        public DataBagPack GetDataBagPack(JenkHash hash, Rpf8FileExt ext)
        {
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("RDR2Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadDataBagPack(entry);
                    }
                    catch
                    { }
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as DataBagPack;
        }
        public TexturePack GetTexturePack(JenkHash hash, Rpf8FileExt ext)
        {
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("RDR2Map", entry.Name);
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
        public PiecePack GetPiecePack(JenkHash hash, Rpf8FileExt ext, out bool loaddeps)
        {
            var cache = GetCache(ext);
            loaddeps = false;
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("RDR2Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadPiecePack(entry);
                    }
                    catch
                    { }
                    ////known problems:
                    //levels_1.rpf\levels\rdr3\area\nopq_07_10\cen_e_01_.rpf\cen_e_01_stage1_a_mp.ydr
                }
                loaddeps = true;
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[hash] = cacheItem;
            return cacheItem.Object as PiecePack;
        }
        public Piece GetPiece(DataBag2 archetype)
        {
            if (archetype == null) return null;

            Piece piece = null;
            PiecePack pack = null;
            var assetType = (RDR2ArchetypeAssetType)archetype.GetInt32(0x69004B2); //"assetType"
            var assetName = archetype.GetHash(0x9A77C7C5); //"assetName"
            var textureDictionary = archetype.GetHash(0x75D215A1); //"textureDictionary"
            var drawableDictionary = archetype.GetHash(0xFC1FB6FB); //"drawableDictionary"
            var loaddeps = false;
            switch (assetType)
            {
                case RDR2ArchetypeAssetType.ASSET_TYPE_DRAWABLE:
                    pack = GetPiecePack(assetName, Rpf8FileExt.ydr, out loaddeps);
                    piece = pack?.Piece;
                    break;
                case RDR2ArchetypeAssetType.ASSET_TYPE_DRAWABLEDICTIONARY:
                    pack = GetPiecePack(drawableDictionary, Rpf8FileExt.ydd, out loaddeps);
                    pack?.Pieces?.TryGetValue(assetName, out piece);
                    loaddeps = true;
                    break;
                case RDR2ArchetypeAssetType.ASSET_TYPE_FRAGMENT:
                    pack = GetPiecePack(assetName, Rpf8FileExt.yft, out loaddeps);
                    piece = pack?.Piece;
                    break;
                default:
                    break;
            }

            if (piece?.AllModels != null)
            {
                var txds = new List<TexturePack>();
                void addTxd(JenkHash h)
                {
                    var txd = GetTexturePack(h, Rpf8FileExt.ytd);
                    if (txd != null)
                    {
                        txds.Add(txd);
                    }
                }
                FileManager.GetTxds(assetType, assetName, textureDictionary, addTxd);

                if (loaddeps)
                {
                    FileManager.ApplyTextures(piece, txds);
                }

            }

            return piece;
        }
        public Entity GetStaticBounds(JenkHash hash)
        {
            if (!BoundsCache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var pack = GetPiecePack(hash, Rpf8FileExt.ybn, out var loaddeps);
                var piece = pack?.Piece;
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

        public override void Invalidate(string gamepath)
        {
            if (string.IsNullOrEmpty(gamepath)) return;
            Rpf8FileManager.GetRpf8FileHashExt(gamepath, out var hash, out var ext);
            Cache.TryGetValue(ext, out var cache);
            cache?.Remove(hash);
            if (ext == Rpf8FileExt.ybn)
            {
                BoundsCache.Remove(hash);
            }
        }
        public override void SetPinned(string gamepath, bool pinned)
        {
            if (string.IsNullOrEmpty(gamepath)) return;
            Rpf8FileManager.GetRpf8FileHashExt(gamepath, out var hash, out var ext);
            Cache.TryGetValue(ext, out var cache);
            cache?.SetPinned(hash, pinned);
            if (ext == Rpf8FileExt.ybn)
            {
                BoundsCache.SetPinned(hash, pinned);
            }
        }
    }



}
