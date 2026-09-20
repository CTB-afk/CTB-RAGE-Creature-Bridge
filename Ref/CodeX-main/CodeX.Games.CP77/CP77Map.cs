using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.CP77.RED4;
using CodeX.Games.CP77.W2RC;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.CP77
{
    public class CP77Map : StreamingLevel<CP77Game, CP77MapFileCache, RED4FileManager>
    {
        public StreamingSet<CP77MapSector> StreamSectors;

        public Statistic SectorCountStat = Statistics.Register("CP77Map.SectorCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("CP77Map.EntityCount", StatisticType.Counter);

        public static Setting StartPositionSetting = Settings.Register("CP77Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 200));

        public CP77Map(CP77Game game) : base(game, "CP77 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));
        }


        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("CP77Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as RED4FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise CP77.");
            }



            Cache = new CP77MapFileCache(FileManager);


            var streamingWorld = Cache.GetMetaData("base\\worlds\\03_night_city\\_compiled\\default\\03_night_city.streamingworld");
            if (streamingWorld == null) return false;
            var worldBoundingBox = W2RCPiece.GetBoundingBox4(streamingWorld, 0xDA689CC4);//"worldBoundingBox"

            var blockRefs = streamingWorld.GetArray<string>(0xAD8D4E73);//"blockRefs"
            if (blockRefs == null) return false;
            if (blockRefs.Length == 0) return false;
            var blockRef = blockRefs[0];
            var block = Cache.GetMetaData(blockRef);
            if (block == null) return false;
            var descriptors = block.GetArray<DataBag2>(0x1FB90D5D);//"descriptors"
            if (descriptors == null) return false;

            var sectors = new List<CP77MapSector>();
            var quests = new List<CP77MapSector>();
            var alwaysLoaded = new List<CP77MapSector>();
            var descriptorDict = new Dictionary<FnvHash, DataBag2>();
            foreach (var descriptor in descriptors)
            {
                var data = descriptor.GetString(0x5EB5E655);//"data"
                var hash = new FnvHash(data);
                descriptorDict[hash] = descriptor;
                var sector = new CP77MapSector(data, descriptor);
                switch (sector.Category)
                {
                    case "Quest": quests.Add(sector); break;
                    case "AlwaysLoaded": alwaysLoaded.Add(sector); break;
                    default: sectors.Add(sector); break;
                }
            }
            StreamBVH = new StreamingBVH();
            StreamBVH.Add(sectors);

            StreamSectors = new StreamingSet<CP77MapSector>();
            StreamPosition = DefaultSpawnPoint;

            Core.Engine.Console.Write("CP77Map", Game.Name + " map initialised.");

            return true;
        }
        protected override bool StreamingUpdate()
        {
            foreach (var sector in StreamSectors.PreviousSet) //unload sectors that aren't in range any more
            {
                if (!StreamSectors.ActiveSet.Contains(sector))
                {
                    sector.UnloadMapData();
                }
            }
            StreamSectors.BeginIteration();

            var sectors = StreamSectors.CurrentSet;
            var ents = StreamEntities.CurrentSet;
            var spos = StreamPosition;

            StreamBVH.BeginIteration();
            StreamBVH.AddStreamPosition(spos);

            var loddict = new Dictionary<ulong, CP77Entity>();
            foreach (CP77MapSector sector in StreamBVH.StreamItems)
            {
                sector.LoadMapData(this);
                sectors.Add(sector);
                if (sector.Entities != null)
                {
                    foreach (var e in sector.Entities)
                    {
                        var lodfactor = 1.0f;
                        if (e.LodHash != 0)
                        {
                            loddict[e.LodHash] = e;
                        }
                        //if (e.LodParentHash == 0)
                        //{
                        //    if (sector.Level < 3)
                        //    {
                        //        lodfactor = 2.0f;
                        //    }
                        //}

                        var plodcen = e.LodPosParent;
                        var nlodcen = e.LodPos;
                        var clodcen = e.LodPosChild;
                        var pdist = (plodcen - spos).Length() * lodfactor;
                        var ndist = (nlodcen - spos).Length() * lodfactor;
                        var cdist = (clodcen - spos).Length() * lodfactor;
                        e.StreamingDistance = ndist;
                        if (e.BoundingBox.Contains(ref spos) == ContainmentType.Contains)
                        {
                            e.StreamingDistance = 0.0f;//backup
                        }
                        var maxd = e.MaxStreamingDistance;
                        var mind = e.NearAutoHideDistance;
                        var fahd = e.ForceAutoHideDistance;
                        var eatd = e.EntityAttachDistance;
                        var unkd = e.UnkStreamingDistance;
                        if ((pdist > maxd)) continue;
                        if ((cdist < mind)) continue;
                        if ((ndist > fahd) && (fahd > 0)) continue;
                        if ((ndist < eatd)) continue;

                        //if (e.LodHash == 0) continue;

                        //var rad = e.BoundingSphere.Radius;
                        //if ((rad > 0.0f) && (e.LodHash == 0))
                        //{
                        //    var asiz = rad / Math.Max(e.CurrentDistance, 1.0f);
                        //    if (asiz < 0.01f) continue;
                        //}


                        //var epos = e.BoundsMin.XYZ();// e.Position;
                        //if (epos == Vector3.Zero) continue;//why is this happening..?
                        //e.StreamingDistance = (epos - spos).Length();
                        ////e.StreamingDistance = e.BoundingBox.BoxDistance(spos);
                        //e.CurrentDistance = Math.Max(e.StreamingDistance /*- e.BoundingSphere.Radius*/, 0);
                        //if (e.BoundingBox.Contains(ref spos) == ContainmentType.Contains)
                        //{
                        //    e.CurrentDistance = 0.0f;
                        //}
                        //if (e.CurrentDistance > e.LodDistMax) continue;
                        //if (e.CurrentDistance < e.LodDistMin) continue;


                        ents.Add(e);
                        //if (e.LodParentHash == 0)
                        //{
                        //    ents.Add(e);
                        //}
                    }
                }
            }

            var needsAnotherUpdate = AddExtraStreamEntities();

            foreach (CP77Entity ent in ents)
            {
                //if (ent.Piece != null) continue;
                var mesh = ent.Node?.Mesh;
                var piece = Cache.GetPiece(mesh);
                if (piece == null)
                {
                    var mdf = ent.Sector?.MapDataFile;
                    var mdfp = mdf?.PiecePack?.Pieces;
                    if (mdfp != null)
                    {
                        var meshhash = new JenkHash(mesh);
                        mdfp.TryGetValue(meshhash, out piece);
                        if (piece != null)
                        {
                            Cache.LoadDependencies(piece, mdf);
                        }
                    }
                }
                if (piece == null)
                {
                    var extRes = ent.Sector?.ExternInplaceResource?.Pieces;
                    if (extRes != null)
                    {
                        var meshhash = new JenkHash(mesh);
                        extRes.TryGetValue(meshhash, out piece);
                    }
                }
                ent.SetPiece(piece);
            }

            SectorCountStat.SetCounter(sectors.Count);
            EntityCountStat.SetCounter(ents.Count);

            StreamSectors.EndIteration();
            if (needsAnotherUpdate) StreamUpdateRequest = true;

            return true;
        }


        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);

            var ents = proj.View.ViewEntities ?? StreamEntities.ActiveSet;
            if (ents != null)
            {
                foreach (CP77Entity ent in ents)
                {
                    if (ent == null) continue;
                    if (ent.Piece == null) continue;
                    //if ((ent.Batch != null) && isshadow) continue;
                    if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
                    if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;
                    //if ((isscreen || isshadow) && ent.IsReflectionProxy) continue;//todo: setting to force this?
                    if (isshadow) { if (ent.DisableShadowCasting) continue; }
                    //else { if (ent.IsShadowProxy) continue; }
                    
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
            var entries = FileManager.RED4Entries;
            foreach (var kvp in entries)
            {
                var n = kvp.Value.Name;
                var c = StringComparison.InvariantCultureIgnoreCase;
                if (n.EndsWith(".cookedapp", c) ||
                    n.EndsWith(".cookedprefab", c) ||
                    n.EndsWith(".ent", c) ||
                    n.EndsWith(".mesh", c) ||
                    n.EndsWith(".w2mesh", c))
                {
                    assets.Add(new CP77MapAsset(this, kvp.Value));
                }
            }
        }
    }


    public class CP77MapFileCache : StreamingCache
    {
        public RED4FileManager FileManager;
        public StreamingCacheDict<FnvHash> Cache;

        public CP77MapFileCache(RED4FileManager fman)
        {
            FileManager = fman;
            Cache = new StreamingCacheDict<FnvHash>(this);
        }

        public override void BeginFrame()
        {
            base.BeginFrame();
            Cache.RemoveOldItems();
        }

        public W2RCFile GetW2RC(string id)
        {
            return GetW2RC(new FnvHash(id), out _);
        }
        public W2RCFile GetW2RC(FnvHash hash, out bool refresh)
        {
            refresh = false;
            if (!Cache.TryGetValue(hash, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                if (FileManager.RED4Entries.TryGetValue(hash, out var entry))
                {
                    Core.Engine.Console.Write("CP77Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadW2RC(entry);
                    }
                    catch
                    { }
                }
                refresh = true;
            }
            refresh = refresh || (cacheItem.LastUseFrame != CurrentFrame);
            cacheItem.LastUseFrame = CurrentFrame;
            Cache[hash] = cacheItem;
            return cacheItem.Object as W2RCFile;
        }

        public DataBag2 GetMetaData(string id)
        {
            return GetMetaData(new FnvHash(id));
        }
        public DataBag2 GetMetaData(FnvHash hash)
        {
            var w2rc = GetW2RC(hash, out _);
            return w2rc?.Bag;
        }

        public PiecePack GetPiecePack(string id)
        {
            return GetPiecePack(new FnvHash(id));
        }
        public PiecePack GetPiecePack(FnvHash hash)
        {
            var w2rc = GetW2RC(hash, out var refresh);
            var pack = w2rc?.PiecePack;
            if (pack == null) return null;
            if (refresh && (pack.Pieces != null))
            {
                foreach (var kvp in pack.Pieces)
                {
                    var piece = kvp.Value;
                    LoadDependencies(piece, w2rc);
                }
            }
            return pack;
        }

        public Piece GetPiece(string id)
        {
            return GetPiece(new FnvHash(id));
        }
        public Piece GetPiece(FnvHash hash)
        {
            var w2rc = GetW2RC(hash, out var refresh);
            if (w2rc == null) return null;
            var pack = w2rc.PiecePack;
            if (pack == null) return null;
            var piece = pack.Piece;
            if (piece == null) return null;
            if (refresh)
            {
                LoadDependencies(piece, w2rc);
            }
            return piece;
        }

        public void LoadDependencies(Piece piece, W2RCFile w2rc)
        {
            var w2rcp = piece as W2RCPiece;
            if (w2rcp == null) return;
            if (w2rc == null) return;
            var embtexs = w2rc.TexturePack?.Textures;

            Texture getTex(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                if (embtexs != null)
                {
                    if (embtexs.TryGetValue(id, out var tex))
                    {
                        return tex;
                    }
                }
                var file = GetW2RC(id);
                var texs = file?.TexturePack?.Textures;
                if (texs != null)
                {
                    if (texs.Count == 1)
                    {
                        foreach (var kvp in texs) return kvp.Value;
                    }
                    if (texs.TryGetValue(id, out var tex))
                    {
                        return tex;
                    }
                }
                return null;
            }
            W2RCFile getMat(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                var file = GetW2RC(id);
                if (file?.TexturePack != null)
                { }
                return file;
            }

            w2rcp.LoadMaterials(getTex, getMat);

        }

    }



    [TC(typeof(EXP))] public class CP77MapSector : StreamingBVHItem
    {
        public BoundingBox StreamingBox { get; set; }
        public string ID { get; set; }
        public DataBag2 Descriptor { get; set; }
        public DataBag2[] Variants { get; set; }
        public string Category { get; set; }
        public uint NumNodeRanges { get; set; }
        public byte Level { get; set; }

        public W2RCFile MapDataFile { get; set; }
        public DataBag2 MapData { get; set; }
        public CP77Entity[] Entities { get; set; }
        public PiecePack ExternInplaceResource { get; set; }
        public string[] LocalInplaceResource { get; set; }

        public CP77MapSector(string id, DataBag2 descriptor)
        {
            ID = id;
            Descriptor = descriptor;
            Variants = descriptor.GetArray<DataBag2>(0x1B6AEA38);//"variants"
            Category = descriptor.GetString(0x7A5C560D);//"category"
            NumNodeRanges = descriptor.GetUInt32(0x72BC751D);//"numNodeRanges"
            Level = descriptor.GetUInt8(0xF66D3B99);//"level"
            StreamingBox = W2RCPiece.GetBoundingBox4(descriptor, 0x54C1CF9A).ToBoundingBox();//"streamingBox"
        }

        public void LoadMapData(CP77Map map)
        {
            var iscached = (MapData != null);

            MapDataFile = map.Cache.GetW2RC(ID);
            MapData = MapDataFile?.Bag;
            if (MapData == null) return;

            var externInplaceResource = MapData.GetString(0x38E3C6A9);//"externInplaceResource"
            if (externInplaceResource != null)
            {
                ExternInplaceResource = map.Cache.GetPiecePack(externInplaceResource);
            }
            var localInplaceResource = MapData.GetArray<string>(0x1A3D0856);//"localInplaceResource"
            if (localInplaceResource != null)
            {
                LocalInplaceResource = localInplaceResource;
            }

            if (iscached) return;

            var nodeData = MapData.GetArray<DataBag2>(0xE492EE45);//"nodeData"
            if (nodeData == null) return;

            var nodes = MapData.GetArray<DataBag2>(0x2043F8DD);//"nodes"
            if (nodes == null) return;

            var cp77nodes = new CP77Node[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                cp77nodes[i] = new CP77Node(nodes[i]);
            }

            var ents = new List<CP77Entity>();
            foreach (var worldNodeData in nodeData)
            {
                var nodeIndex = worldNodeData.GetUInt16(0x86304329);//"nodeIndex"
                if (nodeIndex >= nodes.Length) continue;

                var node = cp77nodes[nodeIndex];
                if (node == null) continue;

                var hasmesh = !string.IsNullOrEmpty(node.Mesh);
                var notoccl = string.IsNullOrEmpty(node.OccluderType);
                var notinst = (node.Type != "worldInstancedMeshNode");//TODO: instanced mesh nodes

                if (hasmesh && notoccl && notinst)
                {
                    var ent = new CP77Entity(this, node, worldNodeData);
                    ents.Add(ent);
                }
            }
            Entities = ents.ToArray();

        }
        public void UnloadMapData()
        {
            MapDataFile = null;
            MapData = null;
            Entities = null;
            ExternInplaceResource = null;
        }

        public override string ToString()
        {
            return $"{Level}: {Category}: {ID}: {StreamingBox}";
        }
    }
    [TC(typeof(EXP))] public class CP77Node
    {
        public DataBag2 Data { get; set; }
        public string Type { get; set; }
        public string Name { get; set; }
        public string Mesh { get; set; }
        public DataBag2 Shape { get; set; }
        public string OccluderType { get; set; }
        public float forceAutoHideDistance { get; set; }
        public float nearAutoHideDistance { get; set; }
        public float entityAttachDistance { get; set; }
        public uint nbNodesUnderProxy { get; set; }
        public bool castShadows { get; set; }
        public bool castLocalShadows { get; set; }

        public CP77Node(DataBag2 data)
        {
            if (data == null) return;
            Type = (data.Class as W2RCSchemaClass)?.NameString;
            Data = data;
            Name = data.GetString(0xAE0DCC01);//"debugName"
            Mesh = data.GetString(0xE1E7DCCA);//"mesh"
            Shape = data.GetBag(0xE43D0DDD);//"shape"

            if (string.IsNullOrEmpty(Mesh))
            {
                Mesh = data.GetString(0xAC0B6480);//"meshRef"
            }

            forceAutoHideDistance = data.GetFloat(0x354B63C5);//"forceAutoHideDistance"
            nearAutoHideDistance = data.GetFloat(0x2F9FD28D);//"nearAutoHideDistance"
            entityAttachDistance = data.GetFloat(0xAAD010B5);//"entityAttachDistance"
            nbNodesUnderProxy = data.GetUInt32(0x863424D1);//"nbNodesUnderProxy"
            castShadows = data.Class.GetField(0xD905375F) == null;//"castShadows"
            castLocalShadows = data.Class.GetField(0x78C63FD3) == null;//"castLocalShadows"


            OccluderType = data.GetString(0x634B728E);//"occluderType"

            switch (Type)
            {
                case "worldStaticOccluderMeshNode":
                case "worldInstancedOccluderNode":
                    OccluderType = OccluderType ?? Type;
                    break;
            }

            switch (Type)
            {
                #region types discovery
                case "worldLightChannelShapeNode":
                case "worldGIShapeNode":
                case "worldGISpaceNode":
                case "worldGINode":
                case "worldAcousticSectorNode":
                case "worldGenericProxyMeshNode":
                case "gameWorldBoundaryNode":
                case "worldTerrainProxyMeshNode":
                case "worldTerrainCollisionNode":
                case "worldTerrainMeshNode":
                case "worldAmbientAreaNode":
                case "worldStaticParticleNode":
                case "worldLocationAreaNode":
                case "worldTriggerAreaNode":
                case "worldStaticMeshNode":
                case "worldInstancedOccluderNode":
                case "worldInteriorAreaNode":
                case "worldStaticDecalNode":
                case "worldStaticOccluderMeshNode":
                case "worldStaticFogVolumeNode":
                case "worldCollisionNode":
                case "worldAISpotNode":
                case "worldStaticQuestMarkerNode":
                case "worldFoliageNode":
                case "worldCrowdNullAreaNode":
                case "worldSpeedSplineNode":
                case "worldBuildingProxyMeshNode":
                case "worldWaterNullAreaNode":
                case "worldInstancedMeshNode":
                case "worldStaticStickerNode":
                case "worldSplineNode":
                case "worldRoadProxyMeshNode":
                case "worldReflectionProbeNode":
                case "gameEffectTriggerNode":
                case "MinimapDataNode":
                case "worldEntityProxyMeshNode":
                case "worldEntityNode":
                case "worldBendedMeshNode":
                case "worldStaticLightNode":
                case "worldVehicleForbiddenAreaNode":
                case "worldCompiledCommunityAreaNode_Streamable":
                case "worldGuardAreaNode":
                case "worldTrafficCompiledNode":
                case "worldCableMeshNode":
                case "gameDynamicEventNode":
                case "worldLightChannelVolumeNode":
                case "worldInterestingConversationsAreaNode":
                case "worldPerformanceAreaNode":
                case "worldEffectNode":
                case "worldAdvertisementNode":
                case "worldAudioSignpostTriggerNode":
                case "worldInteriorMapNode":
                case "worldInstancedDestructibleMeshNode":
                case "worldDestructibleEntityProxyMeshNode":
                case "worldRotatingMeshNode":
                case "worldCompiledSmartObjectsNode":
                case "worldDeviceNode":
                case "worldWaterPatchNode":
                case "worldStaticSoundEmitterNode":
                case "worldPopulationSpawnerNode":
                case "worldMeshNode":
                case "worldNavigationNode":
                case "worldBakedDestructionNode":
                case "worldCompiledCrowdParkingSpaceNode":
                case "worldSmartObjectNode":
                case "worldPhysicalDestructionNode":
                case "worldSaveSanitizationForbiddenAreaNode":
                case "worldInvalidProxyMeshNode":
                case "worldDynamicMeshNode":
                case "worldStaticGpsLocationEntranceMarkerNode":
                case "worldFoliageDestructionNode":
                case "worldDecorationMeshNode":
                case "worldAudioTagNode":
                case "worldPatrolSplineNode":
                case "worldClothMeshNode":
                case "worldDestructibleProxyMeshNode":
                case "gameKillTriggerNode":
                case "worldCrowdParkingSpaceNode":
                case "worldAudioAttractAreaNode":
                case "worldMirrorNode":
                case "worldAcousticZoneNode":
                    break;
                #endregion
                default:
                    break;
            }
        }

        public override string ToString()
        {
            return $"{Type} : {Name} : {Mesh}";
        }
    }
    [TC(typeof(EXP))] public class CP77Entity : Entity
    {
        public CP77MapSector Sector { get; set; }
        public CP77Node Node { get; set; }
        public DataBag2 WorldNodeData { get; set; }
        public Vector3 LodPosParent { get; set; }
        public Vector3 LodPos { get; set; }
        public Vector3 LodPosChild { get; set; }
        public float MaxStreamingDistance { get; set; }
        public float NearAutoHideDistance { get; set; }
        public float ForceAutoHideDistance { get; set; }
        public float EntityAttachDistance { get; set; }
        public float UnkStreamingDistance { get; set; }
        public FnvHash LodHash { get; set; }
        public FnvHash LodParentHash { get; set; }
        public bool DisableShadowCasting { get; set; }

        public CP77Entity(CP77MapSector sector, CP77Node node, DataBag2 worldNodeData)
        {
            Sector = sector;
            Node = node;
            WorldNodeData = worldNodeData;

            Position = worldNodeData.GetFloat3(0x1166164);//"position"
            Orientation = worldNodeData.GetFloat4(0x74893BE4).ToQuaternion();//"orientation"
            Scale = worldNodeData.GetFloat3(0x50032CDC);//"scale"
            LodPosParent = worldNodeData.GetFloat3(0xFAA17109);//"lodPosParent"
            LodPos = worldNodeData.GetFloat3(0xDE113D6F);//"lodPos"
            LodPosChild = worldNodeData.GetFloat3(0x8A3BD9BD);//"lodPosChild"
            MaxStreamingDistance = worldNodeData.GetFloat(0x7C2FA66D);//"maxStreamingDistance"
            UnkStreamingDistance = worldNodeData.GetFloat(0x645FCDBB);//"unkFloat1"
            LodHash = worldNodeData.GetFnvHash(0x4D0E2423);//"lodHash"
            LodParentHash = worldNodeData.GetFnvHash(0xD430046B);//"lodParentHash"

            var fah = node.forceAutoHideDistance;
            LodDistMax = Math.Min(MaxStreamingDistance, (fah > 0) ? fah : MaxStreamingDistance);
            LodDistMin = node.nearAutoHideDistance;
            NearAutoHideDistance = node.nearAutoHideDistance;
            ForceAutoHideDistance = node.forceAutoHideDistance;
            EntityAttachDistance = node.entityAttachDistance;
            //BoundingBox = new BoundingBox(boundsMin.XYZ() + Pivot, boundsMax.XYZ() + Pivot);
            //BoundingSphere = new BoundingSphere(Pivot, (BoundingBox.Maximum - BoundingBox.Minimum).Length() * 0.5f);

            DisableShadowCasting = (node.castShadows == false);// || (node.castLocalShadows == false);


            Name = node.Name;

            UpdateWorldTransform();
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
        }
    }


    public class CP77MapAsset : Asset
    {
        public CP77Map Map;
        public FnvHash NameHash;

        public CP77MapAsset(CP77Map map, RED4FileEntry e)
        {
            Map = map;
            Level = map;
            NameHash = e.NameHash64;
            Name = e.Name;
            DelayLoad = true;
        }

        public override void DelayLoadPiece()
        {
            Map.Cache.RequestLoadAsset(this);
            Map.StreamUpdateRequest = true;
        }
        public override void LoadPiece()
        {
            Piece = Map.Cache.GetPiece(NameHash);
        }

    }

}
