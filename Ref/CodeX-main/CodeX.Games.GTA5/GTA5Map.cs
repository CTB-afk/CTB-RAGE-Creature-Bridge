using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.Files;
using CodeX.Games.GTA5.RPF7;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.GTA5
{
    public class GTA5Map : StreamingLevel<GTA5Game, GTA5MapFileCache, Rpf7FileManager>
    {
        public Dictionary<JenkHash, GTA5MapNode> MapNodeDict;
        public StreamingSet<GTA5MapNode> StreamNodes;
        public GTA5MapDataCullBoxFile CullBoxFile;
        public List<GTA5MapDataCullBox> ActiveCullBoxes;
        public HashSet<JenkHash> ActiveCullContainers;
        public Dictionary<JenkHash, BoundsStoreItem> StaticBoundsStore;
        public Dictionary<JenkHash, BoundsStoreItem> InteriorBoundsStore;
        public Dictionary<JenkHash, GTA5MapDataGroup> MapDataGroups;
        public GTA5MapStatesFile MapStatesFile;
        public Dictionary<ulong, bool> InteriorEntitySetsStates;//key: miloYmapHash<<32 + entitySetHash
        public bool IslandHopperEnabled;

        public Statistic NodeCountStat = Statistics.Register("GTA5Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("GTA5Map.EntityCount", StatisticType.Counter);

        public static Setting EnabledSetting = Settings.Register("GTA5Map.Enabled", SettingType.Bool, true, true);
        public static Setting StartPositionSetting = Settings.Register("GTA5Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 100));
        public static Setting EnableInstancedGrass = Settings.Register("GTA5Map.EnableInstancedGrass", SettingType.Bool, true);




        public GTA5Map(GTA5Game game) : base(game, "GTA5 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));

            InitPhysicsSim();

            Commands.Register("ReloadMapStates", "Reload mapstates.txt file", ReloadMapStatesCmd, game);
            Commands.Register("EnableIPL", "Enable or disable the specified IPL", EnableIPLCmd, game);
        }

        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("GTA5Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Rpf7FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise GTA5.");
            }

            if (EnabledSetting.GetBool() == false)
            {
                Cache = new GTA5MapFileCache(FileManager);
                return true;
            }

            var dfm = FileManager.DataFileMgr;
            Cache = new GTA5MapFileCache(FileManager);
            StreamNodes = new StreamingSet<GTA5MapNode>();
            CullBoxFile = new GTA5MapDataCullBoxFile(dfm.MetaLoad("platform:/data/mapdatacullboxes.ymt"));
            ActiveCullBoxes = new List<GTA5MapDataCullBox>();
            ActiveCullContainers = new HashSet<JenkHash>();
            InteriorEntitySetsStates = new Dictionary<ulong, bool>();
            StreamPosition = DefaultSpawnPoint;



            MapNodeDict = new Dictionary<JenkHash, GTA5MapNode>();
            var ymapentries = dfm.StreamEntries[(int)Rpf7FileExt.ymap];
            foreach (var kvp in ymapentries)
            {
                var mapnode = new GTA5MapNode(kvp.Value, FileManager, true);
                MapNodeDict[mapnode.NameHash] = mapnode;
            }


            StaticBoundsStore = new Dictionary<JenkHash, BoundsStoreItem>();
            InteriorBoundsStore = new Dictionary<JenkHash, BoundsStoreItem>();
            var boundsStore = dfm.BoundsCache;//filter this to only the current stream entries
            var interiorBounds = dfm.InteriorBoundsLookup;
            var ybnentries = dfm.StreamEntries[(int)Rpf7FileExt.ybn];
            foreach (var kvp in ybnentries)
            {
                if (boundsStore.TryGetValue(kvp.Key, out var boundsItem))//filter this to only the current stream entries
                {
                    var store = interiorBounds.ContainsKey(kvp.Key) ? InteriorBoundsStore : StaticBoundsStore;
                    store[kvp.Key] = boundsItem;
                }
                else
                {
                    //TODO: load these and add to the bounds store
                }
            }




            MapDataGroups = new Dictionary<JenkHash, GTA5MapDataGroup>();
            foreach (var kvp in dfm.MapDataGroupManifest)
            {
                var group = new GTA5MapDataGroup(kvp.Value);
                MapDataGroups[group.Name] = group;
                if (group.IsScripted) //disable all scripted map data groups by default
                {
                    EnableIPL(group.Name, false);
                }
            }

            LoadMapStates();




            StreamBVH = new StreamingBVH();
            foreach (var kvp in MapNodeDict)
            {
                var mapnode = kvp.Value;
                if (mapnode.StreamingBox.Minimum != mapnode.StreamingBox.Maximum)
                {
                    StreamBVH.Add(mapnode);
                }
            }


            Core.Engine.Console.Write("GTA5Map", Game.Name + " map initialised.");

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
            if (CullBoxFile?.Entries != null)
            {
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
            }

            StreamBVH.BeginIteration();
            StreamBVH.AddStreamPosition(spos);

            foreach (GTA5MapNode node in StreamBVH.StreamItems)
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
                node.LoadMapData(Cache.GetDataBagPack(node.NameHash, Rpf7FileExt.ymap), this);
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
                    foreach (GTA5Entity e in mapdata.RootEntities)
                    {
                        RecurseAddStreamEntity(e, ref spos, ents);
                    }
                }
            }
            var needsAnotherUpdate = AddExtraStreamEntities();
            foreach (var ent in ents) //make sure all current entities' assets are loaded
            {
                if (ent is GTA5MloInstance mloi)
                {
                    ent.SetPiece(Cache.GetStaticBounds(mloi.archetypeName)?.Piece);//TODO: also load hi@ collisions for interiors!
                }
                else if (ent is GTA5Entity gtae)
                {
                    ent.SetPiece(Cache.GetPiece(gtae.CArchetypeDef));
                    if (ent.Piece == null)
                    { }
                }
                //TODO: - load closest to furthest?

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
                var ent = Cache.GetStaticBounds(bnd.Name);
                if (ent == null) continue;
                switch (bnd.AssetType)
                {
                    case 0x7f00: break;
                    case 0x7f01: break;//hi@
                    case 0x7f02: ent.DisablePhysics = true; break;//ma@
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

        private void RecurseAddStreamEntity(GTA5Entity e, ref Vector3 spos, HashSet<Entity> ents)
        {
            if (e.IsActive(TimeOfDayHour) == false) return;
            if (e.Lights != null)
            {
                foreach (var light in e.Lights)
                {
                    if (light is Rsc7LightAttributes rsclight)
                    {
                        light.Params.Disabled = !rsclight.IsActive(TimeOfDayHour);
                    }
                }
            }

            if (e.Batch != null)
            {
                if (e is GTA5GrassBatch gb)
                {
                    if (EnableInstancedGrass.GetBool() == false) return;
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
                    foreach (GTA5Entity c in e.LodChildren)
                    {
                        RecurseAddStreamEntity(c, ref spos, ents);
                    }
                }
                else
                {
                    ents.Add(e);
                    if (e is GTA5MloInstance mloi)
                    {
                        foreach (var mloe in mloi.Entities)
                        {
                            RecurseAddStreamEntity(mloe, ref spos, ents);
                        }
                        foreach (var mloes in mloi.EntitySets)
                        {
                            var enabled = mloes.Enabled;
                            var key = (((ulong)mloi.Ymap.name) << 32) + mloes.name;
                            if (InteriorEntitySetsStates.TryGetValue(key, out var esenable)) enabled = esenable;
                            if (enabled == false) continue;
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
                if ((e.StreamingDistance < (e.LodDistMax * 2.0f)) /*|| (e.LodLevel > 1)*/)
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
                foreach (GTA5Entity ent in ents)
                {
                    if (ent == null) continue;
                    if (ent.Piece == null) continue;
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
                assets.Add(new GTA5MapAsset(this, arch.Value));
            }
        }



        public override void UpdateProjectItem(ProjectItem item, ProjectItemAction action)
        {
            base.UpdateProjectItem(item, action);

            var gamepath = item.GamePath;
            if (string.IsNullOrEmpty(gamepath)) return;
            var entry = item.FileInfo as Rpf7FileEntry;
            if (entry == null) return;
            Rpf7FileManager.GetRpf7FileHashExt(gamepath, out var hash, out var ext);

            if (ext == Rpf7FileExt.ytyp)
            {
                //TODO: flag to process an update of all loaded ymap archetypes!
                if (action == ProjectItemAction.LoadFile)
                {
                }
                if (action == ProjectItemAction.UnloadFile)
                {
                }
            }
            if (ext == Rpf7FileExt.ymap)
            {
                if (action == ProjectItemAction.LoadFile)
                {
                    //make a new map node for this item, override any original and add to BVH
                    var mapPack = Cache.GetDataBagPack(hash, ext);
                    var mapNode = new GTA5MapNode(this, mapPack);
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
            if (ext == Rpf7FileExt.ybn)
            {
                var interiorBounds = FileManager.DataFileMgr.InteriorBoundsLookup;//TODO: make sure this is updated for project interiors!
                var store = interiorBounds.ContainsKey(hash) ? InteriorBoundsStore : StaticBoundsStore;
                if (action == ProjectItemAction.LoadFile)
                {
                    //ensure StaticBoundsStore or InteriorBoundsStore item
                    //TODO: handle case where project ybn extents don't mach an existing item!
                    if (store.ContainsKey(hash) == false)
                    {
                        Core.Engine.Console.Write("GTA5Map", entry.Name);
                        var bnd = (FileManager.LoadPiecePack(entry) as YbnFile)?.Bounds;
                        if (bnd != null)
                        {
                            var bsitem = new BoundsStoreItem(bnd, hash);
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
                    var entry = FileManager.DataFileMgr.TryGetStreamEntry(thash, Rpf7FileExt.ymap);
                    if (entry == null) break;
                    var tnode = new GTA5MapNode(entry, FileManager, true);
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
                if (cullbox.name == nameHash)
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
                var cen = (prx.BBMin + prx.BBMax) * 0.5f;
                var siz = (prx.BBMax - prx.BBMin) * 0.5f;
                var rel = interiorPos - cen;
                var rad2 = siz.LengthSquared();
                var dist2 = rel.LengthSquared();
                if ((dist2 <= rad2) && (dist2 <= closestdist2))
                {
                    ymapname = prx.Parent;
                    closestdist2 = dist2;
                }
            }
            if (ymapname == 0) return;//no interior found!

            var key = (((ulong)ymapname) << 32) + nameHash;
            InteriorEntitySetsStates[key] = enable;

        }

        public void EnableMapStateGroup(GTA5MapStateGroup group, bool enable)
        {
            group.Enabled = enable;
            if (group.Name == "island_hopper")
            {
                EnableIslandHopper(enable);
                return;
            }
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
        public void EnableIslandHopper(bool enable)
        {
            if (enable == IslandHopperEnabled) return;
            IslandHopperEnabled = enable;

            var meta = FileManager.DataFileMgr.MetaLoad("dlc_mpheist4:/common/data/islandhopper.meta");//TODO: investigate why it's not found at common:/data
            if (meta == null) return;

            var name = meta.GetString("Name");
            var cullbox = meta.GetString("Cullbox");
            var heightmap = meta.GetString("HeightMap");
            var lodlights = meta.GetString("LodLights");
            var iplstoenable = meta.GetArray<string>("IPLsToEnable");
            var imapstopreempt = meta.GetArray<string>("IMAPsToPreempt");

            if (iplstoenable != null)
            {
                foreach (var ipl in iplstoenable)
                {
                    EnableIPL(ipl.ToLowerInvariant(), enable);
                }
            }
            if (!string.IsNullOrEmpty(cullbox))
            {
                EnableCullBox(cullbox.ToLowerInvariant(), enable);
            }

        }

        private void LoadMapStates()
        {
            MapStatesFile = new GTA5MapStatesFile(this);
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
                var map = obj as GTA5Map;
                value = map?.MapStatesFile?.CurrentGroups;
            }
            public override void SetValue(BaseObject obj, object value)
            { }
            public override void SetChildEnabled(BaseObject obj, BaseObject child, bool enabled)
            {
                var map = obj as GTA5Map;
                if (map == null) return;
                var group = child as GTA5MapStateGroup;
                if (group == null) return;
                map.StreamInvoke(() =>
                {
                    map.EnableMapStateGroup(group, enabled);
                });
            }
        }
    }


    public class GTA5MapStateGroup : BaseObject
    {
        public GTA5Map Map;
        public string CullBox;
        public bool MP;
        public Dictionary<string, string> States;
        public List<(string, string, string)> IPLs = new();//name,statename,stateval
        public List<(string, Vector3, string, string)> EntitySets = new();//name,miloposition,statename,stateval
        private Dictionary<string, string[]> StateOptions;
        private BaseField[] Fields;

        public GTA5MapStateGroup(GTA5Map map)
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
                var group = obj as GTA5MapStateGroup;
                if (group == null) return;
                if (group.States == null) return;
                group.States.TryGetValue(Name, out var str);
                value = str;
            }
            public override void SetValue(BaseObject obj, object value)
            {
                var group = obj as GTA5MapStateGroup;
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
    public class GTA5MapStatesFile
    {
        public List<GTA5MapStateGroup> AllGroups = new();
        public GTA5MapStateGroup[] CurrentGroups;

        public GTA5MapStatesFile(GTA5Map map)
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.GTA5.mapstates.txt");
            if (System.IO.File.Exists(file) == false) return;
            var lines = System.IO.File.ReadAllLines(file);
            if (lines == null) return;
            var delims = new[] { ' ', '\t' };
            var splitopt = StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;
            var group = (GTA5MapStateGroup)null;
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
                    group = new GTA5MapStateGroup(map);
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
                        JenkIndex.Ensure(name, "GTA5");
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
                        JenkIndex.Ensure(name, "GTA5");
                    }
                }
            }

            var isSP = Rpf7DataFileMgr.MapSetting.GetString() != "MP";
            var currGroups = new List<GTA5MapStateGroup>();
            foreach (var g in AllGroups)
            {
                g.BuildStateOptions();

                if (g.MP && isSP) continue;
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

    public class GTA5MapNode : StreamingBVHItem
    {
        public BoundingBox StreamingBox { get; set; }
        public BoundingBox BoundingBox { get; set; }
        public JenkHash NameHash;
        public JenkHash ParentNameHash;
        public uint Flags;
        public uint ContentFlags;
        public bool IsScripted;
        public bool IsUncached;
        public bool IsProjectNode;
        public bool IsPinned;
        public bool Enabled;

        public GTA5MapData MapData;
        public GTA5MapNode ParentNode;
        public GTA5MapNode OriginalNode;//if a project node replaces an original node, it will be here to revert

        public GTA5MapNode(Rpf7FileEntry entry, Rpf7FileManager fileMan, bool loadUncached = false)
        {
            if (fileMan.DataFileMgr.MapDataCache.TryGetValue(entry.ShortNameHash, out var cacheItem))
            {
                NameHash = cacheItem.Name;
                ParentNameHash = cacheItem.ParentName;
                ContentFlags = cacheItem.ContentFlags;
                StreamingBox = new BoundingBox(cacheItem.streamingExtentsMin, cacheItem.streamingExtentsMax);
                BoundingBox = new BoundingBox(cacheItem.entitiesExtentsMin, cacheItem.entitiesExtentsMax);
                Enabled = true;
            }
            else
            {
                IsUncached = true;
                NameHash = entry.ShortNameHash;
                if (loadUncached == false) return;
                Core.Engine.Console.Write("GTA5Map", entry.Name);
                var mapData = fileMan.LoadDataBagPack(entry)?.Bag;
                Init(mapData);
            }
        }
        public GTA5MapNode(GTA5Map map, DataBagPack mapDataPack)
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


        public void LoadMapData(DataBagPack mapDataPack, GTA5Map map)
        {
            var mapData = mapDataPack?.Bag;
            if (mapData == MapData?.CMapData) return;
            if (MapData != null)
            {
                UnloadMapData();
            }
            if (mapData != null)
            {
                MapData = new GTA5MapData(mapDataPack, map);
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

        public void SetParentNode(GTA5MapNode node)
        {
            if (ParentNode != node)
            {
                ParentNode = node;
                if (MapData != null)
                {
                    MapData.SetParent(node?.MapData);

                    //make sure MLO lod parents have the correct LodDistMin.
                    //TODO: remove this when improving lods switching
                    foreach (var ent in MapData.RootEntities)
                    {
                        if (ent is GTA5MloInstance mloi)
                        {
                            if ((ent.LodParent != null) && (ent.LodParent.LodDistMin == 0))
                            {
                                ent.LodParent.LodDistMin = mloi.LodDistMax;
                            }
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
    public class GTA5MapData : Level
    {
        private GTA5Map Map;
        public DataBag2 CMapData { get; set; }
        public JenkHash name;
        public JenkHash parent;
        public uint flags;
        public uint contentFlags;

        public GTA5MapData(DataBagPack mapDataPack, GTA5Map map)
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
                    if (entity.Class == null) continue;
                    GTA5Entity e;
                    switch (entity.Class.Name)
                    {
                        default:
                        case 0xCE501483: //"CEntityDef"
                            e = new GTA5Entity(entity);
                            break;
                        case 0x09CC28BE: //"CMloInstanceDef"
                            e = new GTA5MloInstance(entity);
                            break;
                    }

                    e.Index = Entities.Count;
                    e.Level = this;
                    if (e.LoadArchetype(dfm))
                    {
                        if (e is GTA5MloInstance mloInst)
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
                { }

                var GrassInstanceList = instancedData.GetBags(0xF3773DD); //"GrassInstanceList"
                if (GrassInstanceList != null)
                {
                    foreach (var batch in GrassInstanceList)
                    {
                        var gbatch = new GTA5GrassBatch(batch);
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
                var ent = new GTA5Entity(args, Map);
                ent.Level = this;
                AddObject(ent);
                return ent;
            }
            return null;
        }
        public override void AddObject(BaseObject obj, int id = -1)
        {
            if (obj is GTA5Entity ent == false) return;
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
            if (obj is GTA5Entity ent == false) return;
            Map.StreamInvoke(() => //make sure this runs on stream thread to synchronise Entities use
            {
                Remove(ent);
                UpdateEntityIndexes();
                UpdateExtents();
                ent.LodParent?.RemoveLodChild(ent);//BAAAD LodParent unloaded? TODO: update all the other ymap indexes!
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
                var ge = e as GTA5Entity;
                if (ge == null) continue;
                if (ge.CEntityDef == null) continue;
                if (ge is GTA5EntityBatch) continue;//TODO: update GrassInstanceList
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
                if (ent is GTA5EntityBatch batch)
                {
                    var box = batch.BatchAABB;
                    var lodoffset = Vector3.Zero;// new Vector3(0, 0, 100);  //IDK WHY -neos7  //dexy: i guess it's not completely necessary... //blame neos
                    var ldvec = new Vector3(batch.LodDistMax) + lodoffset;
                    emin = Vector3.Min(emin, box.Minimum);
                    emax = Vector3.Max(emax, box.Maximum);
                    smin = Vector3.Min(smin, box.Minimum - ldvec);
                    smax = Vector3.Max(smax, box.Maximum + ldvec);
                }
                else if (ent is GTA5Entity ge)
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
                var ge = ent as GTA5Entity;
                if (ge == null) continue;
                if (ge is GTA5EntityBatch)
                {
                    contentFlags = BitUtil.SetBit(contentFlags, 10); //1024  (grass)
                    continue;
                }
                if (ge is GTA5MloInstance)
                {
                    contentFlags = BitUtil.SetBit(contentFlags, 3); //8  (interior instance)
                    continue;
                }
                switch (ge.lodLevel)
                {
                    case GTA5LodType.LODTYPES_DEPTH_ORPHANHD:
                    case GTA5LodType.LODTYPES_DEPTH_HD:
                        contentFlags = BitUtil.SetBit(contentFlags, 0); //1  (HD)
                        break;
                    case GTA5LodType.LODTYPES_DEPTH_LOD:
                        contentFlags = BitUtil.SetBit(contentFlags, 1); //2  (LOD)
                        flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                        break;
                    case GTA5LodType.LODTYPES_DEPTH_SLOD1:
                        contentFlags = BitUtil.SetBit(contentFlags, 4); //16  (SLOD)
                        flags = BitUtil.SetBit(flags, 1); //2  (LOD)
                        break;
                    case GTA5LodType.LODTYPES_DEPTH_SLOD2:
                    case GTA5LodType.LODTYPES_DEPTH_SLOD3:
                    case GTA5LodType.LODTYPES_DEPTH_SLOD4:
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
    public class GTA5MapDataGroup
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

        public GTA5MapDataGroup(DataBag2 bag)
        {
            Bag = bag;
            Name = bag.GetHash(0xACEC22BE);//"Name"
            Bounds = bag.GetArray<JenkHash>(0xC496E4A8);//"Bounds"
            Flags = bag.GetUInt32(0x4B621302);//"Flags"
            WeatherTypes = bag.GetArray<JenkHash>(0x977C7282);//"WeatherTypes"
            HoursOnOff = bag.GetUInt32(0xF9CAC411);//"HoursOnOff"
        }
    }
    public class GTA5MapDataCullBoxFile
    {
        public List<GTA5MapDataCullBox> Entries = new List<GTA5MapDataCullBox>();

        public GTA5MapDataCullBoxFile(DataBag2 file)
        {
            if (file == null)
            { return; }

            var entries = file.GetBags(0x37B8D303); //"entries"
            if (entries != null)
            {
                foreach (var item in entries)
                {
                    Entries.Add(new GTA5MapDataCullBox(item));
                }
            }
        }
    }
    public class GTA5MapDataCullBox
    {
        public JenkHash name;
        public BoundingBox4 aabb;
        public JenkHash[] culledContainerHashes;
        public bool bEnabled;

        public GTA5MapDataCullBox(DataBag2 item)
        {
            name = item.GetHash(0xE6E17F14);//"name"
            var _aabb = item.GetBag(0x1180F0B8);//"aabb"
            if (_aabb != null)
            {
                aabb.Min = _aabb.GetFloat4(0xFE30E6F3);//"min"
                aabb.Max = _aabb.GetFloat4(0x606068C4);//"max"
            }
            var hashes = item.GetArray<uint>(0xEFC0E923);//"culledContainerHashes"
            if (hashes != null)
            {
                culledContainerHashes = new JenkHash[hashes.Length];
                for (int i = 0; i < hashes.Length; i++)
                {
                    culledContainerHashes[i] = hashes[i];
                }
            }

            bEnabled = item.GetBoolean(0x5403564B);//"bEnabled"

        }

        public override string ToString()
        {
            return name + " : " + (culledContainerHashes?.Length ?? 0).ToString() + " hashes";
        }
    }
    public class GTA5Entity : Entity
    {
        public DataBag2 CEntityDef { get; set; }
        public DataBag2 CArchetypeDef { get; set; }
        public JenkHash archetypeName;
        public uint flags;
        public uint guid;
        public Vector3 position;//original loaded position value
        public Quaternion rotation;//original loaded rotation value
        public GTA5LodType lodLevel;
        public uint numChildren;
        public GTA5PriorityLevel priorityLevel;
        public DataBag2[] extensions;
        public uint tintValue;

        public bool DisableShadowCasting;
        public bool IsShadowProxy;
        public bool IsReflectionProxy;

        public override string Name => archetypeName.ToString();
        public GTA5MapData Ymap => (Level as GTA5MapData);
        public DataBagPack Ytyp => (CArchetypeDef?.Owner as DataBagPack);
        public GTA5MloInstance MloParent { get; set; }
        public GTA5MloEntitySet MloEntitySet { get; set; }
        public int EntityIndex => Index;

        public GTA5Entity(DataBag2 entityDef)
        {
            CEntityDef = entityDef;
            archetypeName = entityDef.GetHash(0xA023A02C); //"archetypeName"
            flags = entityDef.GetUInt32(0x67D26872); //"flags"
            guid = entityDef.GetUInt32(0x9A7B6E6D); //"guid"
            position = entityDef.GetFloat3(0x1166164); //"position"
            Position = position;
            rotation = entityDef.GetFloat4(0x77DD4010).ToQuaternion(); //"rotation"
            Orientation = Quaternion.Inverse(rotation);
            OrientationInv = rotation;
            Scale = new Vector3(new Vector2(entityDef.GetFloat(0x9CA32637)), entityDef.GetFloat(0x10FB7C42)); //"scaleXY", "scaleZ"
            ParentIndex = entityDef.GetInt32(0xD89231BD); //"parentIndex"
            LodDistMax = entityDef.GetFloat(0xBF74DFA7); //"lodDist"
            LodDistMin = entityDef.GetFloat(0xCA974BCD); //"childLodDist"
            lodLevel = (GTA5LodType)entityDef.GetUInt32(0x6C8F1715); //"lodLevel"
            numChildren = entityDef.GetUInt32(0xA687AC89); //"numChildren"
            priorityLevel = (GTA5PriorityLevel)entityDef.GetUInt32(0x2691F019); //"priorityLevel"
            extensions = entityDef.GetBags(0xF17E7F28); //"extensions"
            tintValue = entityDef.GetUInt32(0x3C852527); //"tintValue"


            ParentInParentLevel = ((flags & 0b1000) != 0);
            LodLevel = GetEngineLodLevel(lodLevel);

            DisableShadowCasting = (flags & 0x400000) != 0;
            IsShadowProxy =     ((flags & 0x800000) != 0);
            IsReflectionProxy = ((flags & 0x2000000) != 0) || //interior reflection proxy
                                ((flags & 0x8000000) != 0) || //reflection proxy
                                (((flags & 0x20000000) != 0) && ((flags & 0x1000000) == 0)); //mirror proxy + not disable reflections

        }
        public GTA5Entity(DataBag2 entityDef, GTA5MloInstance mloParent, GTA5MloEntitySet entSet, int index) : this(entityDef)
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
        public GTA5Entity(BaseCreateArgs args, GTA5Map map)
        {
            archetypeName = args.Asset;
            Position = args.Position;
            Orientation = args.Rotation;
            OrientationInv = Orientation.IsIdentity ? Quaternion.Identity : Quaternion.Inverse(Orientation);
            Scale = args.Scale;
            LodDistMax = -1;//use archetype loddist
            lodLevel = GTA5LodType.LODTYPES_DEPTH_ORPHANHD;

            Rpf7Schemas.EnsureSchemas();//this might cause a hitch on the first run, but it's needed
            CEntityDef = Rpf7Schemas.RscSchema.CreateInstance("CEntityDef");
            CEntityDef.SetHash(0xA023A02C, archetypeName); //"archetypeName"
            CEntityDef.SetInt32(0xD89231BD, ParentIndex); //"parentIndex"
            CEntityDef.SetFloat(0xBF74DFA7, LodDistMax); //"lodDist"
            CEntityDef.SetFloat(0xCA974BCD, LodDistMin); //"childLodDist"
            CEntityDef.SetUInt32(0x6C8F1715, (uint)lodLevel); //"lodLevel"
            CEntityDef.SetUInt8(0x18C1D587, 255); //"ambientOcclusionMultiplier"
            CEntityDef.SetUInt8(0x23C0E543, 255); //"artificialAmbientOcclusion"
            ApplyTransforms();

            LoadArchetype(map.FileManager.DataFileMgr);
        }

        public static int GetEngineLodLevel(GTA5LodType lodLevel)
        {
            switch (lodLevel)
            {
                default:
                case GTA5LodType.LODTYPES_DEPTH_ORPHANHD: return 0;
                case GTA5LodType.LODTYPES_DEPTH_HD: return 1;
                case GTA5LodType.LODTYPES_DEPTH_LOD: return 2;
                case GTA5LodType.LODTYPES_DEPTH_SLOD1: return 3;
                case GTA5LodType.LODTYPES_DEPTH_SLOD2: return 4;
                case GTA5LodType.LODTYPES_DEPTH_SLOD3: return 5;
                case GTA5LodType.LODTYPES_DEPTH_SLOD4: return 6;
            }
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool LoadArchetype(Rpf7DataFileMgr dfm)
        {
            if (dfm.AllArchetypes.TryGetValue(archetypeName, out var archetypeDef) == false) return false;
            SetArchetype(archetypeDef);
            return true;
        }

        public virtual void SetArchetype(DataBag2 archetypeDef)
        {
            CArchetypeDef = archetypeDef;

            if (archetypeDef == null) return;

            if (LodDistMax < 0)
            {
                LodDistMax = archetypeDef.GetFloat(0xBF74DFA7); //"lodDist"
            }
            if (LodDistMin < 0)
            {
            }

            var f = archetypeDef.GetUInt32(0x67D26872); //"flags"
            IsShadowProxy = IsShadowProxy || ((f & 0x800) != 0);
        }

        public override void SetPiece(Piece p)
        {
            var changed = p != Piece;

            Piece = p;
            //Skeleton = p?.Skeleton;

            if ((p != null) && changed)
            {
                if (Batch == null)//batch bounds are set directly
                {
                    UpdateBounds();
                }
                EnsurePieceLightInstances();
            }

            if ((tintValue != 0) && (p is Rsc7DrawableBase d))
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
    public class GTA5EntityBatch : GTA5Entity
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


        public GTA5EntityBatch(DataBag2 batch) : base(batch)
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
            LodDistMax = CEntityDef.GetUInt32(0xBF74DFA7); //"lodDist" //FOR SOME REASON IT'S A UINT HERE?
            LodDistMax = Math.Max(LodDistMax, BoundingSphere.Radius * 1.5f);
        }


        protected GTA5Entity CreateBatchLodEntity(EntityBatchLod lod, Piece p, int pieceLod)
        {
            var e = new GTA5EntityBatchLod(this, CEntityDef);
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
    public class GTA5EntityBatchLod : GTA5Entity
    {
        public GTA5EntityBatch Parent;
        public GTA5EntityBatchLod(GTA5EntityBatch parent, DataBag2 entityDef) : base(entityDef)
        {
            Parent = parent;
        }
        public override void ApplyTransforms()
        {
            base.ApplyTransforms();
            Parent.ApplyTransforms();//need to bounce this because we're actually rendering/editing this object
        }
    }
    public class GTA5GrassBatch : GTA5EntityBatch
    {
        public Vector3 ScaleRange;
        public ulong slodID;
        public float LodFadeStartDist;
        public float LodInstFadeRange;
        public float OrientToTerrain;
        public bool IsSLODList;

        public GTA5GrassBatch(DataBag2 batch) : base(batch)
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
                    b.InstanceScaleParams = new Vector4(ScaleRange, 0.0f);
                    b.InstanceBatchMin = new Vector4(BatchAABB.Minimum, OrientToTerrain);
                    b.InstanceBatchSize = new Vector4(BatchAABB.Size, 0.0f);//(0.0f:not used now, see below)the 1.0f here signals to use instance id for rotation matrix
                    b.Data = new byte[b.InstanceCount * b.StructureSize];
                    Buffer.BlockCopy(i.Data, i.Offset, b.Data, 0, b.Data.Length);
                    for (int n = 0; n < b.InstanceCount; n++)
                    {
                        var o = n * b.StructureSize + 13;
                        b.Data[o] = (byte)(n % 72);//asign rotation id's to the instances, for use in the shader
                    }

                    if (PopulationGridData != null)
                    {
                        b.InitGrid(GridSizeX, GridSizeY, CellSize);
                    }
                    else
                    {
                        var bbs = BatchAABB.Size;
                        var csx = bbs.X / 32;
                        var csy = bbs.Y / 32;
                        if (csx >= csy)
                        {
                            CellSize = csx;
                            GridSizeX = 32;
                            GridSizeY = (sbyte)((int)(bbs.Y / csx) + 1);
                        }
                        else
                        {
                            CellSize = csy;
                            GridSizeY = 32;
                            GridSizeX = (sbyte)((int)(bbs.X / csy) + 1);
                        }
                        if (CellSize < 1)
                        { }
                        b.InitGrid(GridSizeX, GridSizeY, CellSize);
                    }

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
                if ((Batch?.Grid != null) && (CArchetypeDef != null) && (p is RSC7.Rsc7DrawableBase d))
                {
                    var hdist = d.LodDistHigh/**2.0f*/;
                    var mdist = LodDistMax;// d.LodDistMed;
                    if (mdist < 100) mdist = 100;
                    if ((d.Lods != null) && (d.Lods[1] == null))
                    { hdist = mdist; }

                    Batch.InitLods(hdist, mdist);
                    Batch.Lods[0].RenderEntity = CreateBatchLodEntity(Batch.Lods[0], p, 0);
                    Batch.Lods[1].RenderEntity = CreateBatchLodEntity(Batch.Lods[1], p, 1);
                }
                else
                { }
            }

        }

    }
    public class GTA5MloInstance : GTA5Entity
    {
        public int ambientOcclusionMultiplier;
        public int artificialAmbientOcclusion;
        public uint groupId;
        public uint floorId;
        public JenkHash[] defaultEntitySets;
        public uint numExitPortals;
        public uint MLOInstflags;
        public uint mloFlags;//from archetype
        public List<GTA5Entity> Entities = new();
        public List<GTA5MloRoom> Rooms = new();
        public List<GTA5MloPortal> Portals = new();
        public List<GTA5MloEntitySet> EntitySets = new();
        public List<GTA5MloTimecycleModifier> TimecycleModifiers = new();

        public GTA5MloInstance(DataBag2 mloInstanceDef) : base(mloInstanceDef)
        {
            ambientOcclusionMultiplier = mloInstanceDef.GetInt32(0x18C1D587); //"ambientOcclusionMultiplier"
            artificialAmbientOcclusion = mloInstanceDef.GetInt32(0x23C0E543); //"artificialAmbientOcclusion"
            groupId = mloInstanceDef.GetUInt32(0x951BDD14); //"groupId"
            floorId = mloInstanceDef.GetUInt32(0x8264E631); //"floorId"
            defaultEntitySets = mloInstanceDef.GetArray<JenkHash>(0x53DF8649); //"defaultEntitySets"
            numExitPortals = mloInstanceDef.GetUInt32(0x1F837FB7); //"numExitPortals"
            MLOInstflags = mloInstanceDef.GetUInt32(0xE03B0CAA); //"MLOInstflags"

            if (mloInstanceDef.Class.Fields.Length != 22)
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

            mloFlags = archetypeDef.GetUInt32(0xD607DE68); //"mloFlags"
            var entities = archetypeDef.GetBags(0xCCAB9307); //"entities"
            var rooms = archetypeDef.GetBags(0xCD20D7A8); //"rooms"
            var portals = archetypeDef.GetBags(0x89F7E992); //"portals"
            var entitySets = archetypeDef.GetBags(0x45BCB930); //"entitySets"
            var timeCycleModifiers = archetypeDef.GetBags(0xAF9C3BD9); //"timeCycleModifiers"

            if (archetypeDef.Class.Fields.Length != 22)
            { }

            if (entities != null)
            {
                Entities.Clear();
                foreach (var ent in entities) Entities.Add(new GTA5Entity(ent, this, null, Entities.Count));
            }
            if (rooms != null)
            {
                Rooms.Clear();
                foreach (var room in rooms) Rooms.Add(new GTA5MloRoom(room, Rooms.Count));
            }
            if (portals != null)
            {
                Portals.Clear();
                foreach (var portal in portals) Portals.Add(new GTA5MloPortal(portal, Portals.Count));
            }
            if (entitySets != null)
            {
                EntitySets.Clear();
                foreach (var entitySet in entitySets) EntitySets.Add(new GTA5MloEntitySet(entitySet, this, EntitySets.Count));
            }
            if (timeCycleModifiers != null)
            {
                TimecycleModifiers.Clear();
                foreach (var tcmod in timeCycleModifiers) TimecycleModifiers.Add(new GTA5MloTimecycleModifier(tcmod, TimecycleModifiers.Count));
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
    public class GTA5MloRoom : BaseObject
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

        public GTA5MloRoom(DataBag2 room, int index)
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

            if (room.Class.Fields.Length != 11)
            { }
        }

        public override string ToString()
        {
            return $"{Index}: {name}";
        }
    }
    public class GTA5MloPortal : BaseObject
    {
        public uint roomFrom;
        public uint roomTo;
        public uint flags;
        public uint mirrorPriority;
        public uint opacity;
        public uint audioOcclusion;
        public Vector4[] corners;
        public uint[] attachedObjects;

        public GTA5MloPortal(DataBag2 portal, int index)
        {
            Index = index;
            roomFrom = portal.GetUInt32(0xF470D2FD); //"roomFrom"
            roomTo = portal.GetUInt32(0x9B649621); //"roomTo"
            flags = portal.GetUInt32(0x67D26872); //"flags"
            mirrorPriority = portal.GetUInt32(0x46A92719); //"mirrorPriority"
            opacity = portal.GetUInt32(0xD9394F28); //"opacity"
            audioOcclusion = portal.GetUInt32(0x4131E934); //"audioOcclusion"
            corners = portal.GetArray<Vector4>(0x4F42AEB3); //"corners"
            attachedObjects = portal.GetArray<uint>(0x8E05312C); //"attachedObjects"

            if (portal.Class.Fields.Length != 8)
            { }
        }

        public override string ToString()
        {
            return $"{Index}: from room {roomFrom} to room {roomTo}";
        }
    }
    public class GTA5MloEntitySet : BaseObject
    {
        public override string Name => name.ToString();
        public JenkHash name;
        public uint[] locations;
        public List<GTA5Entity> Entities = new List<GTA5Entity>();

        public GTA5MloEntitySet(DataBag2 entitySet, GTA5MloInstance mloParent, int index)
        {
            Index = index;
            name = entitySet.GetHash(0xE6E17F14); //"name"
            locations = entitySet.GetArray<uint>(0xDDFC2211); //"locations"
            var entities = entitySet.GetBags(0xCCAB9307); //"entities"

            if (entities != null)
            {
                Entities.Clear();
                foreach (var ent in entities) Entities.Add(new GTA5Entity(ent, mloParent, this, Entities.Count));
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
    public class GTA5MloTimecycleModifier : BaseObject
    {
        public JenkHash name;
        public Vector4 sphere;
        public float percentage;
        public float range;
        public uint startHour;
        public uint endHour;

        public GTA5MloTimecycleModifier(DataBag2 tcmod, int index)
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
    public enum GTA5LodType : uint
    {
        LODTYPES_DEPTH_HD = 0,
        LODTYPES_DEPTH_LOD = 1,
        LODTYPES_DEPTH_SLOD1 = 2,
        LODTYPES_DEPTH_SLOD2 = 3,
        LODTYPES_DEPTH_SLOD3 = 4,
        LODTYPES_DEPTH_ORPHANHD = 5,
        LODTYPES_DEPTH_SLOD4 = 6,
    }
    public enum GTA5PriorityLevel : uint
    {
        PRI_REQUIRED = 0,
        PRI_OPTIONAL_HIGH = 1,
        PRI_OPTIONAL_MEDIUM = 2,
        PRI_OPTIONAL_LOW = 3,
    }
    public enum GTA5ArchetypeAssetType : int
    {
        ASSET_TYPE_UNINITIALIZED = 0,
        ASSET_TYPE_FRAGMENT = 1,
        ASSET_TYPE_DRAWABLE = 2,
        ASSET_TYPE_DRAWABLEDICTIONARY = 3,
        ASSET_TYPE_ASSETLESS = 4,
    }


    public class GTA5MapAsset : Asset
    {
        public GTA5Map Map;
        public JenkHash NameHash;
        public DataBag2 Archetype;

        public GTA5MapAsset(GTA5Map map, DataBag2 arch)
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


    public class GTA5MapFileCache : StreamingCache
    {
        private Rpf7FileManager FileManager;
        private Dictionary<Rpf7FileExt, StreamingCacheDict<JenkHash>> Cache = new Dictionary<Rpf7FileExt, StreamingCacheDict<JenkHash>>();
        private StreamingCacheDict<JenkHash> GetCache(Rpf7FileExt ext)
        {
            if (!Cache.TryGetValue(ext, out var cache))
            {
                cache = new StreamingCacheDict<JenkHash>(this);
                Cache[ext] = cache;
            }
            return cache;
        }
        private StreamingCacheDict<JenkHash> BoundsCache;

        public GTA5MapFileCache(Rpf7FileManager fman)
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
        public DataBagPack GetDataBagPack(JenkHash hash, Rpf7FileExt ext)
        {
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("GTA5Map", entry.Name);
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
        public TexturePack GetTexturePack(JenkHash hash, Rpf7FileExt ext)
        {
            var cache = GetCache(ext);
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("GTA5Map", entry.Name);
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
        public PiecePack GetPiecePack(JenkHash hash, Rpf7FileExt ext, out bool loaddeps)
        {
            var cache = GetCache(ext);
            loaddeps = false;
            if (!cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                var entry = FileManager.DataFileMgr.TryGetStreamEntry(hash, ext);
                if (entry != null)
                {
                    Core.Engine.Console.Write("GTA5Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadPiecePack(entry);
                    }
                    catch
                    { }
                }
                else
                { }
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
            var assetType = (GTA5ArchetypeAssetType)archetype.GetInt32(0x69004B2); //"assetType"
            var assetName = archetype.GetHash(0x9A77C7C5); //"assetName"
            var textureDictionary = archetype.GetHash(0x75D215A1); //"textureDictionary"
            var drawableDictionary = archetype.GetHash(0xFC1FB6FB); //"drawableDictionary"
            var loaddeps = false;
            switch (assetType)
            {
                case GTA5ArchetypeAssetType.ASSET_TYPE_DRAWABLE:
                    pack = GetPiecePack(assetName, Rpf7FileExt.ydr, out loaddeps);
                    piece = pack?.Piece;
                    break;
                case GTA5ArchetypeAssetType.ASSET_TYPE_DRAWABLEDICTIONARY:
                    pack = GetPiecePack(drawableDictionary, Rpf7FileExt.ydd, out loaddeps);
                    pack?.Pieces?.TryGetValue(assetName, out piece);
                    loaddeps = true;
                    break;
                case GTA5ArchetypeAssetType.ASSET_TYPE_FRAGMENT:
                    pack = GetPiecePack(assetName, Rpf7FileExt.yft, out loaddeps);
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
                    var txd = GetTexturePack(h, Rpf7FileExt.ytd);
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
                var pack = GetPiecePack(hash, Rpf7FileExt.ybn, out var loaddeps);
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
            Rpf7FileManager.GetRpf7FileHashExt(gamepath, out var hash, out var ext);
            Cache.TryGetValue(ext, out var cache);
            cache?.Remove(hash);
            if (ext == Rpf7FileExt.ybn)
            {
                BoundsCache.Remove(hash);
            }
        }
        public override void SetPinned(string gamepath, bool pinned)
        {
            if (string.IsNullOrEmpty(gamepath)) return;
            Rpf7FileManager.GetRpf7FileHashExt(gamepath, out var hash, out var ext);
            Cache.TryGetValue(ext, out var cache);
            cache?.SetPinned(hash, pinned);
            if (ext == Rpf7FileExt.ybn)
            {
                BoundsCache.SetPinned(hash, pinned);
            }
        }
    }



}
