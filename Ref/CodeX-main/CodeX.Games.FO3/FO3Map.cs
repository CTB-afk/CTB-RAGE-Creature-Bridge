﻿using System;
using System.Collections.Generic;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Formats.Nif;
using CodeX.Core.Numerics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.FO3.BSA3;
using CodeX.Games.FO3.Files;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using System.Numerics;

namespace CodeX.Games.FO3
{
    public class FO3Map : StreamingLevel<FO3Game, FO3MapFileCache, Bsa3FileManager>
    {
        public List<FO3File> TesFiles;
        public List<FO3WorldSpace> WorldSpaces;
        public FO3WorldSpace CurrentWorldSpace;
        public HashSet<FO3GridTile> StreamNodesPrev;
        public HashSet<FO3GridTile> StreamNodes;
        public Vector2I StreamCellsMin;
        public Vector2I StreamCellsMax;
        public Vector2I StreamCellsMinPrev;
        public Vector2I StreamCellsMaxPrev;

        public static Setting StartPositionSetting = Settings.Register("FO3Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 200));
        public static Setting WorldSpaceSetting = Settings.Register("FO3Map.WorldSpace", SettingType.String, "Wasteland");
        public static Setting ShowMarkersSetting = Settings.Register("FO3Map.ShowMarkers", SettingType.Bool, false);
        public static Setting ShowPersistentSetting = Settings.Register("FO3Map.ShowPersistent", SettingType.Bool, true);

        public Statistic NodeCountStat = Statistics.Register("FO3Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("FO3Map.EntityCount", StatisticType.Counter);

        public List<string> OptionalFiles = new List<string>
        {
            "Anchorage.esm",
            "BrokenSteel.esm",
            "PointLookout.esm",
            "ThePitt.esm",
            "Zeta.esm",
        };

        public FO3Map(FO3Game game) : base(game, "FO3 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));
        }


        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("FO3Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Bsa3FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise FO3.");
            }

            Core.Engine.Console.Write("FO3Map", "Initialising " + Game.Name + " map...");


            TesFiles = new List<FO3File>();
            LoadFO3File("Fallout3.esm");

            foreach (var name in OptionalFiles)
            {
                var fpath = FileManager.Folder + "\\data\\" + name;

                if (System.IO.File.Exists(fpath))
                {
                    LoadFO3File(name);
                }
            }

            WorldSpaces = new List<FO3WorldSpace>();
            var wsnames = new List<string>();
            foreach (var tes in TesFiles)
            {
                var wrld = tes.GetTopGroup("WRLD");
                if (wrld != null)
                {
                    var wrldrecs = wrld.GetLoadedRecords();
                    if (wrldrecs != null)
                    {
                        foreach (var wrldrec in wrldrecs)
                        {
                            var ws = new FO3WorldSpace(FileManager, tes, wrldrec);
                            WorldSpaces.Add(ws);
                            wsnames.Add(ws.EditorID);
                        }
                    }
                    else
                    { }
                }
                else
                { }
            }
            WorldSpaceSetting.DropDownOptions = wsnames.ToArray();


            Cache = new FO3MapFileCache(FileManager);
            StreamNodesPrev = new HashSet<FO3GridTile>();
            StreamNodes = new HashSet<FO3GridTile>();
            StreamPosition = DefaultSpawnPoint;

            Core.Engine.Console.Write("FO3Map", Game.Name + " map initialised.");

            return true;
        }

        protected override void CheckNeedsStreamUpdate()
        {
            //base.CheckNeedsStreamUpdate();
            var wsname = WorldSpaceSetting.GetString();
            if ((CurrentWorldSpace == null) || (string.Compare(CurrentWorldSpace.EditorID, wsname, true) != 0))
            {
                var cws = CurrentWorldSpace;
                if (WorldSpaces.Count > 0)
                {
                    foreach (var ws in WorldSpaces)
                    {
                        if (string.Compare(ws.EditorID, wsname) == 0)
                        {
                            CurrentWorldSpace = ws;
                            break;
                        }
                    }
                    if (CurrentWorldSpace == null)
                    {
                        CurrentWorldSpace = WorldSpaces[0];
                    }
                }
                if (CurrentWorldSpace != cws)
                {
                    StreamUpdateRequest = true;
                }
            }
        }

        protected override void StreamingPreUpdate()
        {
            foreach (var ent in StreamEntities.PreviousSet) //unload entities that aren't in range any more
            {
                if (!StreamEntities.ActiveSet.Contains(ent))
                {
                    if (ent is FO3Land)
                    {
                        if (ent.Piece?.AllModels != null)
                        {
                            foreach (var model in ent.Piece.AllModels)
                            {
                                if (model?.Meshes == null) continue;
                                foreach (var mesh in model.Meshes)
                                {
                                    mesh.Textures = null;
                                }
                            }
                        }
                    }
                    else
                    {
                        ent.Piece = null;
                    }
                }
            }
        }

        protected override bool StreamingUpdate()
        {
            var ents = StreamEntities.CurrentSet;
            var spos = StreamPosition;
            var nodes = StreamNodesPrev;
            StreamNodesPrev = StreamNodes;
            nodes.Clear();


            StreamCellsMinPrev = StreamCellsMin;
            StreamCellsMaxPrev = StreamCellsMax;
            StreamCellsMin = new Vector2I(1000);
            StreamCellsMax = new Vector2I(-1000);

            var cposf = spos / FO3Game.MetersPerUnit;
            var cpos = new Vector2I((int)cposf.X, (int)cposf.Y);
            if (CurrentWorldSpace.Grid != null)
            {
                foreach (var tile in CurrentWorldSpace.Grid.Tiles)
                {
                    RecurseAddStreamTile(tile, ref cpos, nodes, ents);
                }
            }
            foreach (var cell in CurrentWorldSpace.OrphanCells)
            {
                AddCell(cell, ref cpos, ents, true);
            }
            foreach (var node in nodes)
            {
                ents.Add(node);
                //node.EnsureLodObjects(); //TODO: handle lod objects
                //if (node.LODObjects != null)
                //{
                //    foreach (var lodobj in node.LODObjects)
                //    {
                //        if (lodobj == null) continue;
                //        ents.Add(lodobj);
                //    }
                //}
            }
            var needsAnotherUpdate = AddExtraStreamEntities();
            foreach (var ent in ents) //make sure all current entities' assets are loaded
            {
                //if (ent.Piece == null)
                {
                    var upd = (ent.Piece == null);
                    if (ent is FO3GridTile tile)
                    {
                        ent.Piece = Cache.GetPiece(tile.LODTerrainEntry);
                        if (ent.Piece != null) ent.Piece.Skeleton = null;//don't use skeleton/node transforms for lods
                        if (ent.Piece is NiPiece tnip)
                        {
                            foreach (var tmesh in tnip.MainMeshes)
                            {
                                var tset = tmesh.textureSet;
                                if (tset == null)
                                {
                                    tset = new string[3];
                                    var tname = tile.LODTerrainEntry.Name.Replace(".nif", "");
                                    var tpath = "textures\\landscapelod\\generated\\" + tname;
                                    tset[0] = tpath + ".dds";
                                    tset[1] = tpath + "_fn.dds";
                                    tmesh.textureSet = tset;
                                }
                                if (tmesh.Textures == null) tmesh.Textures = new Texture[3];
                                if ((tset.Length < 3) || (tmesh.Textures.Length < 3))
                                { }
                                else
                                {
                                    for (int i = 0; i < 3; i++)
                                    {
                                        tmesh.Textures[i] = Cache.GetTexture(tset[i]);
                                    }
                                }
                                if (tmesh.ShaderInputs != null)
                                {
                                    tmesh.ShaderInputs.SetUInt32(0x249983FD, 41); //"ParamsMapConfig" - oblivion terrain LODs mode
                                    tmesh.ShaderInputs.SetUInt32(0xE0D5A584, 1); //"NormalMapConfig" - direct normalmap output mode 1

                                    var cmin = Vector2I.Max(StreamCellsMin, StreamCellsMinPrev);
                                    var cmax = Vector2I.Min(StreamCellsMax, StreamCellsMaxPrev);
                                    var epos = new Vector2(ent.Position.X, ent.Position.Y) / ent.Scale.X;
                                    var cbmin = (cmin * 4096).ToVector2() - epos;
                                    var cbmax = (cmax * 4096).ToVector2() - epos + new Vector2(4096.0f);
                                    var cbox = new Vector4(cbmin.X, cbmin.Y, cbmax.X, cbmax.Y);
                                    tmesh.ShaderInputs.SetFloat4(0xB98C0F8D, cbox); //"ParamsMasks" - oblivion terrain LODs mode
                                }
                            }
                        }
                    }
                    else if (ent is FO3GridObjects lodobj)
                    {
                        ent.Piece = Cache.GetPiece(lodobj.Model);
                        upd = false;
                    }
                    else if (ent is FO3Land.GrassLayer grass)
                    {
                        ent.Piece = Cache.GetPiece(grass.Model);
                        if (ent.Piece is NiPiece tnip)
                        {
                            foreach (var tmesh in tnip.MainMeshes)
                            {
                                if (tmesh.ShaderInputs != null)
                                {
                                    tmesh.ShaderInputs.SetUInt32(0xD1822635, 1); //"MeshFoliageMode" //foliage shading mode
                                    tmesh.ShaderInputs.SetUInt32(0x65DD2E63, 1); //"MeshWindMode"  //grass wind mode
                                    tmesh.ShaderInputs.SetFloat(0x8B342EF3, 1); //"MeshWindAmount"
                                    tmesh.ShaderInputs.SetFloat(0xB52CC88F, tmesh.BoundingBox.Size.Z); //"MeshWindHeight"
                                    tmesh.EnsureTextures(5);
                                    tmesh.Textures[3] = Noise.Perm;
                                }
                            }
                        }
                        upd = false;
                    }
                    else if (ent is FO3StaticObject sobj)
                    {
                        ent.Piece = Cache.GetPiece(sobj.Model);
                        upd = false;
                    }
                    else if (ent is FO3Land landobj)
                    {
                        if (ent.Piece?.AllModels != null)
                        {
                            foreach (var model in ent.Piece.AllModels)
                            {
                                if (model.Meshes == null) continue;
                                foreach (var mesh in model.Meshes)
                                {
                                    if (mesh is FO3LandMesh tlm)
                                    {
                                        if (tlm.Textures == null) tlm.Textures = new Texture[15];
                                        tlm.Textures[0] = Cache.GetTexture(tlm.LayerTexturesD[0]);
                                        tlm.Textures[1] = Cache.GetTexture(tlm.LayerTexturesD[1]);
                                        tlm.Textures[2] = Cache.GetTexture(tlm.LayerTexturesD[2]);
                                        tlm.Textures[3] = Cache.GetTexture(tlm.LayerTexturesD[3]);
                                        tlm.Textures[4] = Cache.GetTexture(tlm.LayerTexturesD[4]);
                                        tlm.Textures[5] = Cache.GetTexture(tlm.LayerTexturesD[5]);
                                        tlm.Textures[6] = Cache.GetTexture(tlm.LayerTexturesN[0]);
                                        tlm.Textures[7] = Cache.GetTexture(tlm.LayerTexturesN[1]);
                                        tlm.Textures[8] = Cache.GetTexture(tlm.LayerTexturesN[2]);
                                        tlm.Textures[9] = Cache.GetTexture(tlm.LayerTexturesN[3]);
                                        tlm.Textures[10] = Cache.GetTexture(tlm.LayerTexturesN[4]);
                                        tlm.Textures[11] = Cache.GetTexture(tlm.LayerTexturesN[5]);
                                        tlm.Textures[13] = Cache.GetTexture(tlm.BaseTextureD);
                                        tlm.Textures[14] = Cache.GetTexture(tlm.BaseTextureN);
                                        if (tlm.Textures[0] == null) tlm.Textures[0] = tlm.Textures[13];
                                        if (tlm.Textures[1] == null) tlm.Textures[1] = tlm.Textures[13];
                                        if (tlm.Textures[2] == null) tlm.Textures[2] = tlm.Textures[13];
                                        if (tlm.Textures[3] == null) tlm.Textures[3] = tlm.Textures[13];
                                        if (tlm.Textures[4] == null) tlm.Textures[4] = tlm.Textures[13];
                                        if (tlm.Textures[5] == null) tlm.Textures[5] = tlm.Textures[13];
                                        if (tlm.Textures[6] == null) tlm.Textures[6] = tlm.Textures[14];
                                        if (tlm.Textures[7] == null) tlm.Textures[7] = tlm.Textures[14];
                                        if (tlm.Textures[8] == null) tlm.Textures[8] = tlm.Textures[14];
                                        if (tlm.Textures[9] == null) tlm.Textures[9] = tlm.Textures[14];
                                        if (tlm.Textures[10] == null) tlm.Textures[10] = tlm.Textures[14];
                                        if (tlm.Textures[11] == null) tlm.Textures[11] = tlm.Textures[14];

                                    }
                                }
                            }
                        }
                    }
                    if (ent.Piece == null)
                    { }
                    if (ent.Piece is NiPiece nip)
                    {
                        if (nip.MarkerModel != null)
                        {
                            nip.MarkerModel.Enabled = ShowMarkersSetting.GetBool();
                        }
                    }
                    if (upd && (ent.Piece != null))
                    {
                        var sca = ent.Scale.Z;
                        ent.BoundingBox.Minimum.Z = ent.Piece.BoundingBox.Minimum.Z * sca;
                        ent.BoundingBox.Maximum.Z = ent.Piece.BoundingBox.Maximum.Z * sca;
                        //ent.UpdateBounds();
                    }
                }
            }

            NodeCountStat.SetCounter(nodes.Count);
            EntityCountStat.SetCounter(ents.Count);

            StreamNodes = nodes;
            if (needsAnotherUpdate) StreamUpdateRequest = true;

            return true;
        }


        private void RecurseAddStreamTile(FO3GridTile tile, ref Vector2I cpos, HashSet<FO3GridTile> nodes, HashSet<Entity> ents)
        {
            //var haster = tile.LODTerrainEntry != null;
            //var hasobj = tile.LODObjectsEntry != null;
            //var hastre = tile.LODTreesEntry != null;
            //if ((haster || hasobj || hastre) == false) return;

            var cellLoadDistance = 15000.0f;//TODO: make this configurable..
            //var fTreeLoadDistance = 75000.0f;
            var fBlockLevel0Distance = 60000.0f;
            var fBlockLevel1Distance = 90000.0f;
            var fBlockMaximumDistance = 250000.0f;
            var fBlockFinalDistance = 100000000.0f;
            //var fSplitDistanceMult = 1.5f;
            var ts = tile.Size;
            var fblkdist = (ts <= 4) ? fBlockLevel0Distance :
                            (ts <= 8) ? fBlockLevel1Distance :
                            (ts <= 16) ? fBlockMaximumDistance : fBlockFinalDistance;
            var hts = ts * 2048;
            var fts = ts * 4096;
            var tmin = new Vector2I(4096 * tile.Pos.X, 4096 * tile.Pos.Y);
            var tmax = tmin + fts;
            var dist = (float)Vector2I.BoxDistance(tmin, tmax, cpos);


            if (dist < fblkdist)
            {
                tile.StreamingDistance = dist;
                nodes.Add(tile);

                if (tile.Children != null)
                {
                    foreach (var child in tile.Children)
                    {
                        RecurseAddStreamTile(child, ref cpos, nodes, ents);
                    }
                }
                else if ((dist < cellLoadDistance) && (tile.Cells != null))
                {
                    foreach (var cell in tile.Cells)
                    {
                        if (cell == null) continue;
                        var cmin = new Vector2I(4096 * cell.Location.X, 4096 * cell.Location.Y);
                        var cmax = cmin + 4096;
                        var cdist = Vector2I.BoxDistance(cmin, cmax, cpos);
                        if (cdist < cellLoadDistance)
                        {
                            AddCell(cell, ref cpos, ents);
                        }
                    }
                }
            }
        }
        private void AddCell(FO3Cell cell, ref Vector2I cpos, HashSet<Entity> ents, bool orphan = false)
        {
            if (cell == null) return;
            if ((cell.TemporaryRecords == null) && (cell.PersistentRecords == null) && (cell.DistantRecords == null))
            {
                cell.LoadGroups();
            }
            if (cell.Land?.Piece != null)
            {
                ents.Add(cell.Land);

                if (cell.Land.GrassBatchEntities != null)
                {
                    foreach (var grassbatch in cell.Land.GrassBatchEntities)
                    {
                        ents.Add(grassbatch);
                    }
                }
            }
            if (cell.References != null)
            {
                var cposv = new Vector3(cpos.X, cpos.Y, 0);
                foreach (var reference in cell.References)
                {
                    if (reference.IsQuestPersistentItem && (ShowPersistentSetting.GetBool() == false)) continue;
                    var sobj = reference.StaticObject;
                    if (sobj != null)
                    {
                        if (sobj.IsMarker && (ShowMarkersSetting.GetBool() == false)) continue;

                        //if (orphan)
                        {
                            var diff = cposv - reference.Position;
                            var dist = new Vector2(diff.X, diff.Y).Length() * FO3Game.MetersPerUnit;
                            var irad = sobj.BoundingSphere.Radius;
                            var asiz = irad / Math.Max(dist, 1);
                            var detail = 0.02f;
                            if (reference.IsQuestPersistentItem)
                            {
                                if (dist > 300.0f) continue;
                                //detail = 0.1f;//TODO: figure out how best to cull these
                            }
                            if (asiz > detail)
                            {
                                sobj.StreamingDistance = dist;
                                ents.Add(sobj);
                            }
                        }
                        //else
                        //{
                        //    ents.Add(sobj);
                        //}
                    }
                }
            }

            if (cell.GridTile != null)
            {
                var cp = new Vector2I(cell.Location.X, cell.Location.Y);
                StreamCellsMin = Vector2I.Min(StreamCellsMin, cp);
                StreamCellsMax = Vector2I.Max(StreamCellsMax, cp);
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
                    if (ent == null)
                    { continue; }
                    if (ent.BoundingSphere.Radius < proj.MinEntitySize) continue;
                    if (ent.BoundingBox.Minimum == ent.BoundingBox.Maximum) continue;
                    if (proj.Frustum.ContainsAABB(ref ent.BoundingBox))
                    {
                        ent.CurrentDistance = ent.StreamingDistance;
                        proj.Entities.Add(ent);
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
            var entries = FileManager.EntryDict;
            foreach (var kvp in entries)
            {
                if (kvp.Key.EndsWith(".nif", StringComparison.InvariantCultureIgnoreCase))
                {
                    assets.Add(new FO3MapAsset(this, kvp.Value));
                }
            }
        }



        private void LoadFO3File(string name)
        {
            Core.Engine.Console.Write("FO3Map", "Loading " + name + "...");

            var sname = System.IO.Path.GetFileNameWithoutExtension(name);
            var fpath = FileManager.Folder + "\\data\\" + name;
            var fdata = System.IO.File.ReadAllBytes(fpath);
            var file = new FO3File(fpath);
            file.Load(fdata);
            //file.StringsFile = LoadStringsFile("strings\\" + sname + "_english.strings");
            TesFiles.Add(file);

            Core.Engine.Console.Write("FO3Map", "Loaded " + name);
        }

    }



    public class FO3MapFileCache : StreamingCache
    {
        public Bsa3FileManager FileManager;
        private StreamingCacheDict<GameArchiveFileInfo> PieceCache;
        private StreamingCacheDict<string> TextureCache;


        public FO3MapFileCache(Bsa3FileManager fman)
        {
            FileManager = fman;
            PieceCache = new StreamingCacheDict<GameArchiveFileInfo>(this);
            TextureCache = new StreamingCacheDict<string>(this);
        }

        public override void BeginFrame()
        {
            base.BeginFrame();
            PieceCache.RemoveOldItems();
            TextureCache.RemoveOldItems();
        }

        public TexturePack GetTexturePack(string path)
        {
            var cache = TextureCache;
            if (!cache.TryGetValue(path, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                if (FileManager.EntryDict.TryGetValue(path, out var entry))
                {
                    Core.Engine.Console.Write("FO3Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadTexturePack(entry as GameArchiveFileInfo);
                    }
                    catch
                    { }
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[path] = cacheItem;
            return cacheItem.Object as TexturePack;
        }
        public Texture GetTexture(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            path = path.ToLowerInvariant();
            if (path.StartsWith("data\\"))
            {
                path = path.Substring(5);
            }

            var pack = GetTexturePack(path);
            if (pack == null)
            {
                if (path.StartsWith("textures\\landscape") == false)
                {
                    path = "textures\\landscape\\" + path;
                    pack = GetTexturePack(path);
                }
            }

            if (pack?.Textures != null)
            {
                foreach (var kvp in pack.Textures)
                {
                    return kvp.Value;
                }
            }
            if (!path.EndsWith("_n.dds"))
            { }
            return null;
        }
        public PiecePack GetPiecePack(GameArchiveFileInfo fi, out bool loaddeps)
        {
            var cache = PieceCache;
            loaddeps = false;
            if (!cache.TryGetValue(fi, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                Core.Engine.Console.Write("FO3Map", fi.Name);
                try
                {
                    cacheItem.Object = FileManager.LoadPiecePack(fi);
                }
                catch
                { }
                loaddeps = true;
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[fi] = cacheItem;
            return cacheItem.Object as PiecePack;
        }

        public Piece GetPiece(GameArchiveEntry entry)
        {
            if (entry is GameArchiveFileInfo fi)
            {
                var pack = GetPiecePack(fi, out var loaddeps);
                if (pack != null)
                {
                    LoadDependencies(pack);
                    return pack.Piece;
                }
            }
            return null;
        }
        public Piece GetPiece(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            path = path.ToLowerInvariant();
            if (FileManager.EntryDict.TryGetValue(path, out var entry))
            {
                return GetPiece(entry);
            }
            if (path.StartsWith("meshes") == false)
            {
                if (path.StartsWith("\\")) path = "meshes" + path;
                else path = "meshes\\" + path;
                if (FileManager.EntryDict.TryGetValue(path, out var entry2))
                {
                    return GetPiece(entry2);
                }
            }
            if (!path.EndsWith(".spt"))
            { }
            return null;
        }

        private void LoadDependencies(PiecePack pack)
        {
            if (pack?.Pieces == null) return;

            foreach (var kvp in pack.Pieces)
            {
                var piece = kvp.Value;
                if (piece.AllModels == null) continue;
                foreach (var model in piece.AllModels)
                {
                    if (model.Meshes == null) continue;
                    foreach (var mesh in model.Meshes)
                    {
                        if (mesh is NiMesh nim)
                        {
                            var diffpath = "";
                            var normpath = "";
                            var parmpath = "";
                            if ((nim.textureSet != null) && (nim.textureSet.Length > 2))
                            {
                                //0: Diffuse
                                //1: Normal
                                //2: Gloss
                                //3: Glow
                                diffpath = nim.textureSet[0];
                                normpath = nim.textureSet[1];
                                parmpath = nim.textureSet[2];
                            }

                            if (nim.Textures == null) nim.Textures = new Texture[3];
                            nim.Textures[0] = GetTexture(diffpath);
                            nim.Textures[1] = GetTexture(normpath);
                            nim.Textures[2] = GetTexture(parmpath);

                        }
                    }
                }
            }
        }

    }



    public class FO3WorldSpace
    {
        public Bsa3FileManager FileManager;
        public FO3File File;
        public FO3Record RecWRLD;
        
        public string EditorID;
        public string FullName;
        public FO3Record ParentWorldSpaceRecord;
        public uint Sound;
        public string MapFileName;
        public MapSizeStruct MapSize;
        public FO3Record ClimateRecord;
        public FO3Record WaterRecord;
        public WorldSpaceFlags Flags;
        public Vector2 GridMin;
        public Vector2 GridMax;
        public string NAM3;

        public List<FO3Cell> Cells = new List<FO3Cell>();
        public List<FO3ExteriorCell> ExteriorCells = new List<FO3ExteriorCell>();
        public Dictionary<uint, FO3Cell> CellMap = new Dictionary<uint, FO3Cell>();//key: (x<<16)+(y&0xFFFF)
        public List<FO3Cell> OrphanCells = new List<FO3Cell>();
        //public LODFileStruct LODFile;
        public FO3Grid Grid;


        public FO3WorldSpace(Bsa3FileManager fman, FO3File file, FO3Record wrld)
        {
            FileManager = fman;
            File = file;
            RecWRLD = wrld;


            foreach (var field in wrld.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "FULL": FullName = field.GetZString(); break;
                    case "WNAM": ParentWorldSpaceRecord = file.GetRecord(field.GetUint()); break;//Parent worldspace - formID
                    case "SNAM": Sound = field.GetUint(); break;
                    case "MNAM": MapSize = field.GetStruct<MapSizeStruct>(); break;//Map size struct - uint2 width, uint2 height, short2 NWcell, short2 SEcell, float minHeight, float maxHeight, float initialPitch
                    case "ICON": MapFileName = field.GetZString(); break;
                    case "CNAM": ClimateRecord = file.GetRecord(field.GetUint()); break;//Climate - CLMT formID
                    case "NAM2": WaterRecord = file.GetRecord(field.GetUint()); break;//unknown - WATR formID
                    case "DATA": Flags = (WorldSpaceFlags)field.GetByte(); break;//flags - byte - WorldSpaceFlags
                    case "NAM0": GridMin = field.GetStruct<Vector2>(); break;//unknown - int2 - Coordinates for the bottom left corner of the worldspace (assumed from Oblivion)
                    case "NAM9": GridMax = field.GetStruct<Vector2>(); break;//unknown - int2 - Coordinates for the top right corner of the worldspace (assumed from Oblivion)
                    case "XXXX": break;
                    case "OFST": break;
                    case "NAM3":
                    case "XNAM":
                    case "NAM4":
                    case "PNAM":
                    case "DNAM":
                    case "ONAM":
                    case "INAM":
                    case "NNAM":
                    case "XEZN":
                    case "ZNAM":
                    case "IMPS":
                    case "IMPF":
                        break;
                    default:
                        break;
                }
            }


            Core.Engine.Console.Write("FO3Map", "Loading " + EditorID + "...");

            if (wrld.Groups == null) return;

            foreach (var group in wrld.Groups)
            {
                var records = group.GetLoadedRecords();
                foreach (var record in records)
                {
                    switch (record.TypeStr)
                    {
                        case "CELL":
                            Cells.Add(new FO3Cell(this, record));
                            break;
                        case "ROAD"://what to do with this?
                            break;
                        default:
                            break;
                    }
                }

                if (group.Groups == null) continue;
                foreach (var group2 in group.Groups)
                {
                    switch (group2.GroupType)
                    {
                        case FO3GroupType.Cell:
                            break;
                        case FO3GroupType.ExteriorCell:
                            ExteriorCells.Add(new FO3ExteriorCell(this, group2));
                            break;
                        default:
                            break;
                    }
                }
            }


            foreach (var ec in ExteriorCells)
            {
                foreach (var sub in ec.Subs)
                {
                    foreach (var cell in sub.Cells)
                    {
                        Cells.Add(cell);
                    }
                }
            }




            var fgmin = GridMin / 4096.0f;
            var fgmax = GridMax / 4096.0f;
            var cmin = new Vector2I(100, 100);
            var cmax = new Vector2I(-100, -100);
            foreach (var cell in Cells)
            {
                var cx = cell.Location.X;
                var cy = cell.Location.Y;
                cmin.X = Math.Min(cmin.X, cx);
                cmin.Y = Math.Min(cmin.Y, cy);
                cmax.X = Math.Max(cmax.X, cx);
                cmax.Y = Math.Max(cmax.Y, cy);
                var cid = (((uint)cx) << 16) + (((uint)cy) & 0xFFFF);
                if (CellMap.TryGetValue(cid, out var excell))
                {
                    if (cid != 0)
                    { }
                }
                CellMap[cid] = cell;
            }
            if (fgmin != new Vector2(cmin.X, cmin.Y)) 
            { }
            if (fgmax != new Vector2(cmax.X + 1, cmax.Y + 1)) 
            { }//not always the same here, but close


            var minx = ((cmin.X / 32) * 32); /*if ((cmin.X % 32) != 0)*/ minx -= 32;
            var miny = ((cmin.Y / 32) * 32); /*if ((cmin.Y % 32) != 0)*/ miny -= 32;
            var maxx = ((cmax.X / 32) * 32); /*if ((cmax.X % 32) != 0)*/ maxx += 32;
            var maxy = ((cmax.Y / 32) * 32); /*if ((cmax.Y % 32) != 0)*/ maxy += 32;
            var siz = Math.Max(maxx - minx, maxy - miny);

            Grid = new FO3Grid(this, minx, miny, siz, 4, 32);

            //if (fman.EntryDict.TryGetValue($"lodsettings\\{(EditorID?.ToLowerInvariant() ?? "")}.lod", out var lodfileentry))
            //{
            //    var lodfiledata = fman.EnsureFileData(lodfileentry as GameArchiveFileInfo, null);
            //}

            foreach (var cell in Cells)
            {
                if (cell.GridTile == null)
                {
                    OrphanCells.Add(cell);
                }
            }


        }


        public override string ToString()
        {
            return EditorID + " : " + FullName;
        }


        [Flags] public enum WorldSpaceFlags : byte
        {
            SmallWorld = 0x1,
            CantFastTravel = 0x2,
            OblivionWorldSpace = 0x4,
            NoLODWater = 0x10,
            //NoLandscape = 0x10,
            //NoSky = 0x20,
            //FixedDimensions = 0x40,
            //NoGrass = 0x80,
        }
        public struct MapSizeStruct //length 16
        {
            public int Width;
            public int Height;
            public MapShort2 NWCell;
            public MapShort2 SECell;
        }
        public struct MapShort2
        {
            public short X;
            public short Y;

            public override string ToString()
            {
                return $"{X}, {Y}";
            }
        }
    }

    public class FO3Grid
    {
        public FO3WorldSpace WorldSpace;
        public Vector2I Corner;
        public int Size;
        public int MinTileSize;
        public int MaxTileSize;
        public int TileStride;
        public int TileCount;
        public FO3GridTile[] Tiles;

        public FO3Grid(FO3WorldSpace worldSpace, int minx, int miny, int size, int minTileSize, int maxTileSize)
        {
            WorldSpace = worldSpace;
            Corner = new Vector2I(minx, miny);
            Size = size;
            MinTileSize = minTileSize;
            MaxTileSize = maxTileSize;
            TileStride = size / Math.Max(MaxTileSize, 1);
            TileCount = TileStride * TileStride;
            Tiles = new FO3GridTile[TileCount];
            for (int i = 0; i < Tiles.Length; i++)
            {
                int x = MaxTileSize * (i % TileStride);
                int y = MaxTileSize * (i / TileStride);
                Tiles[i] = new FO3GridTile(this, Corner + new Vector2I(x, y), MaxTileSize, MinTileSize);
            }
        }
    }
    public class FO3GridTile : Entity
    {
        public FO3Grid Owner;
        public Vector2I Pos;
        public int Size;
        public FO3GridTile[] Children;
        public FO3Cell[] Cells;
        public string IDString => $"{Pos.X}.{Pos.Y}.{Size}";
        public GameArchiveEntry LODTerrainEntry;
        public GameArchiveEntry[] LODObjectsEntries;
        public FO3GridObjects[] LODObjects;


        public FO3GridTile(FO3Grid owner, Vector2I pos, int size, int minSize)
        {
            Owner = owner;
            Pos = pos;
            Size = size;

            var meterspercell = FO3Game.MetersPerUnit * 4096.0f;
            Scale = new Vector3(FO3Game.MetersPerUnit);// * Size);
            Position = new Vector3(pos.X, pos.Y, 0) * meterspercell;
            BoundingBox.Minimum = Position;
            BoundingBox.Maximum = Position + new Vector3(Size * meterspercell);
            BoundingSphere.Center = (BoundingBox.Minimum + BoundingBox.Maximum) * 0.5f;
            BoundingSphere.Radius = Size * meterspercell;
            UpdateWorldTransform();



            if (size > minSize)
            {
                var fman = owner.WorldSpace.FileManager;
                var wfid = owner.WorldSpace.RecWRLD?.FormID.ToString() ?? "";
                var px2 = Pos.X.ToString().PadLeft(2, '0');
                var py2 = Pos.Y.ToString().PadLeft(2, '0');
                var lodter = $"meshes\\landscape\\lod\\{wfid}.{px2}.{py2}.{Size}.nif";
                fman.EntryDict.TryGetValue(lodter, out LODTerrainEntry);

                var csize = size / 2;
                Children = new FO3GridTile[4];
                for (int i = 0; i < 4; i++)
                {
                    int x = csize * (i % 2);
                    int y = csize * (i / 2);
                    Children[i] = new FO3GridTile(owner, pos + new Vector2I(x, y), csize, minSize);
                    Children[i].SetLodParent(this);
                }
            }
            else
            {
                var ncells = size * size;
                var cells = new FO3Cell[ncells];
                var found = false;
                for (int i = 0; i < ncells; i++)
                {
                    var x = (uint)(i % size);
                    var y = (uint)(i / size);
                    var cid = (((uint)pos.X + x) << 16) + (((uint)pos.Y + y) & 0xFFFF);
                    if (owner.WorldSpace.CellMap.TryGetValue(cid, out var cell))
                    {
                        cells[i] = cell;
                        cell.GridTile = this;
                        found = true;
                    }
                }
                if (found)
                {
                    Cells = cells;
                }

                ////4x4 tile, which can contain the lod objects for child cells (up to 16x .lod files)
                var fman = owner.WorldSpace.FileManager;
                var weid = owner.WorldSpace.EditorID?.ToLowerInvariant() ?? "";
                var lodentries = new GameArchiveEntry[ncells];
                found = false;
                for (int i = 0; i < ncells; i++)
                {
                    var x = Pos.X + (i % size);
                    var y = Pos.Y + (i / size);
                    var lodobj = $"distantlod\\{weid}_{x}_{y}.lod";
                    var haslodobj = fman.EntryDict.TryGetValue(lodobj, out lodentries[i]);
                    if (haslodobj)
                    {
                        found = true;
                    }
                }
                if (found)
                {
                    LODObjectsEntries = lodentries;
                }
                
            }

        }

        public void EnsureLodObjects()
        {
            //TODO: figure out how to handle these lod objects batches, and be able to switch out and replace with the cell

            if (LODObjectsEntries == null) return;
            if (LODObjects != null) return;

            var lodobjs = new List<FO3GridObjects>();
            var dict = new Dictionary<uint, List<EntityBatchInstance1>>();//formid->instances

            var fman = Owner.WorldSpace.FileManager;
            foreach (var entry in LODObjectsEntries)
            {
                var lodfiledata = fman.EnsureFileData(entry as GameArchiveFileInfo, null);
                if (lodfiledata == null) continue;
                using (var ms = new System.IO.MemoryStream(lodfiledata))//load .lod file
                {
                    var r = new DataReader(ms);
                    var n = r.ReadUInt32();
                    for (int i = 0; i < n; i++)
                    {
                        var formid = r.ReadUInt32();
                        var icount = r.ReadUInt32();
                        if (dict.TryGetValue(formid, out var ilist) == false)
                        {
                            ilist = new List<EntityBatchInstance1>();
                            dict[formid] = ilist;
                        }
                        var positions = r.ReadVector3s(icount);
                        var rotations = r.ReadVector3s(icount);
                        var scales = r.ReadFloats(icount);
                        for (int j = 0; j < icount; j++)
                        {
                            var inst = new EntityBatchInstance1();

                            ilist.Add(inst);
                        }
                    }
                }


            }


            //var lodent = new FO3GridObjects();
            //lodent.Entries = lodentries;
            //lodent.Scale = Scale;
            //lodent.Position = Position;
            //lodent.BoundingBox = BoundingBox;
            //lodent.BoundingSphere = BoundingSphere;
            //lodent.UpdateWorldTransform();
            //LODObjects = lodent;

            LODObjects = lodobjs.ToArray();
        }

        private void SetLodParent(FO3GridTile t)
        {
            LodParent = t;
        }


        public override string ToString()
        {
            var tstr = (LODTerrainEntry != null) ? (" : " + LODTerrainEntry.Name) : "";
            return IDString + tstr;
        }
    }
    public class FO3GridObjects : Entity
    {
        public string Model { get; set; }
        //private bool Initialised;



    }





    public class FO3Cell
    {
        public FO3WorldSpace WorldSpace;
        public FO3Record Record;

        public string EditorID;
        public string FullName;
        public CellFlags Flags;
        public FO3Record OwnerNpcOrFaction;
        public FO3Record OwnerNpcVariable;
        public uint OwnerFactionRank;
        public FO3Record ClimateRecord;
        public FO3Record WaterRecord;
        public float WaterHeight;
        public CellLocation Location;

        public FO3Record[] CellRecords;
        public FO3Record[] DistantRecords;
        public FO3Record[] PersistentRecords;
        public FO3Record[] TemporaryRecords;
        public FO3Land Land;
        public FO3GridTile GridTile;
        public List<FO3Refr> References;

        public FO3Cell(FO3WorldSpace ws, FO3Record record)
        {
            WorldSpace = ws;
            Record = record;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "FULL": FullName = field.GetZString(); break;
                    case "DATA": Flags = (CellFlags)field.GetUshort(); break;
                    case "XCLL": break;//lighting (only used for interior cells)
                    case "XCMT": break;//music type if not default - 1:public, 2:dungeon
                    case "XOWN": OwnerNpcOrFaction = ws.File.GetRecord(field.GetUint()); break;
                    case "XGLB": OwnerNpcVariable = ws.File.GetRecord(field.GetUint()); break;
                    case "XRNK": OwnerFactionRank = field.GetUint(); break;
                    case "XCCM": ClimateRecord = ws.File.GetRecord(field.GetUint()); break;
                    case "XCWT": WaterRecord = ws.File.GetRecord(field.GetUint()); break;
                    case "XCLW": WaterHeight = field.GetFloat(); break;
                    case "XCLR": break;//formid[] - regions containing this cell?
                    case "XCLC": Location = field.GetStruct<CellLocation>(); break;
                    default:
                        break;
                }
            }

            ////use this to pre-load all cell data
            //LoadGroups();

        }


        public void LoadGroups()
        {

            if (Record.Groups != null)
            {
                foreach (var group in Record.Groups)
                {
                    switch (group.GroupType)
                    {
                        case FO3GroupType.Cell:
                            CellRecords = group.GetLoadedRecords();
                            AddCellRecords(CellRecords);
                            break;
                        case FO3GroupType.CellDistant:
                            DistantRecords = group.GetLoadedRecords();
                            AddCellRecords(DistantRecords);
                            break;
                        case FO3GroupType.CellPersistent:
                            PersistentRecords = group.GetLoadedRecords();
                            AddCellRecords(PersistentRecords);
                            break;
                        case FO3GroupType.CellTemporary:
                            TemporaryRecords = group.GetLoadedRecords();
                            AddCellRecords(TemporaryRecords);
                            break;
                        default:
                            break;
                    }
                }
            }



        }


        private void AddCellRecords(FO3Record[] cellrecs)
        {
            if (cellrecs != null)
            {
                foreach (var cellrec in cellrecs)
                {
                    switch (cellrec.TypeStr)
                    {
                        case "LAND":
                            if (Land != null)
                            { }
                            Land = new FO3Land(WorldSpace, cellrec, Location.X, Location.Y, 0 /*Location.Flags*/); 
                            break;
                        case "REFR":
                            if (References == null) References = new List<FO3Refr>();
                            var refr = new FO3Refr(WorldSpace, cellrec);
                            References.Add(refr);
                            break;
                        case "PGRD": break;//path grid
                        case "ACHR": break;
                        case "ACRE": break;
                        //case "PHZD": break;
                        //case "PGRE": break;
                        //case "NAVM": break;
                        default:
                            break;
                    }
                }
            }
            else
            { }
        }



        public override string ToString()
        {
            var namstr = FullName ?? EditorID ?? "";
            //if ((Flags & CellFlags.ForceHideLandOrIsInterior) != 0)
            //{
            //    return namstr;
            //}
            //else
            {
                var ns = string.IsNullOrEmpty(namstr) ? "" : " : " + namstr;
                return $"[{Location.X}, {Location.Y}]{ns}";
            }
        }


        [Flags] public enum CellFlags : ushort
        {
            CantTravelFromHere = 0x1,
            HasWater = 0x2,
            Unknownx4 = 0x4,
            ForceHideLandOrIsInterior = 0x8,
            Unknownx10 = 0x10,
            PublicArea = 0x20,
            HandEdited = 0x40,
            BehaveLikeExterior = 0x80,
        }
        public struct CellLocation
        {
            public int X;
            public int Y;
            //public uint Flags;//1: hide land q1, 2: hide land q2, 4: hide land q3, 8: hide land q4
        }

    }

    public class FO3ExteriorCell
    {
        public FO3WorldSpace WorldSpace;
        public FO3Group Group;
        public string Label;
        public List<FO3ExteriorCellSub> Subs = new List<FO3ExteriorCellSub>();

        public FO3ExteriorCell(FO3WorldSpace ws, FO3Group group)
        {
            WorldSpace = ws;
            Group = group;
            Label = group.LabelStr;

            var records = group.GetLoadedRecords();
            foreach (var record in records)
            { }


            if (group.Groups != null)
            {
                foreach (var group2 in group.Groups)
                {
                    switch (group2.GroupType)
                    {
                        case FO3GroupType.ExteriorCellSub:
                           Subs.Add(new FO3ExteriorCellSub(ws, group2));
                            break;
                        default:
                            break;
                    }
                }
            }

        }

        public override string ToString()
        {
            return "ExteriorCell: " + Label;
        }
    }
    public class FO3ExteriorCellSub
    {
        public FO3WorldSpace WorldSpace;
        public FO3Group Group;
        public string Label;
        public List<FO3Cell> Cells = new List<FO3Cell>();


        public FO3ExteriorCellSub(FO3WorldSpace ws, FO3Group group)
        {
            WorldSpace = ws;
            Group = group;
            Label = group.LabelStr;

            var records = group.GetLoadedRecords();
            foreach (var record in records)
            {
                switch (record.TypeStr)
                {
                    case "CELL":
                        Cells.Add(new FO3Cell(ws, record));
                        break;
                    default:
                        break;
                }
            }

            if (group.Groups != null)
            {
                foreach (var group2 in group.Groups)
                {
                    switch (group2.GroupType)
                    {
                        case FO3GroupType.Cell: break;
                        default:
                            break;
                    }
                }
            }

            if (Cells.Count > 64)
            { }
        }

        public override string ToString()
        {
            return "ExteriorCellSub: " + Label;
        }
    }



    public class FO3Land : Entity
    {
        public FO3WorldSpace WorldSpace;
        public FO3Record Record;
        public int CellX;
        public int CellY;
        public uint HideFlags;
        public byte[] VertexHeights;
        public byte[] VertexColours;
        public byte[] VertexNormals;
        public uint Unknown1;//"DATA" field
        public List<TextureLayer> BaseTextures;
        public List<TextureLayer> AdditionalTextures;
        public List<VertexTxData> VertexTxDatas;
        public float[] VertexHeightsUnpacked;//relative to HeightBase
        public float HeightBase;
        public float HeightMin;
        public float HeightMax;
        public List<GrassLayer> GrassBatchEntities;

        public new string Name => $"LAND {CellX},{CellY}";

        public FO3Land(FO3WorldSpace ws, FO3Record record, int cellX, int cellY, uint hideFlags)
        {
            WorldSpace = ws;
            Record = record;
            CellX = cellX;
            CellY = cellY;
            HideFlags = hideFlags;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "DATA": Unknown1 = field.GetUint(); break;
                    case "VHGT": VertexHeights = field.Data; break;
                    case "VCLR": VertexColours = field.Data; break;
                    case "VNML": VertexNormals = field.Data; break;
                    case "BTXT": AddBaseTexture(field.GetStruct<TextureLayerData>()); break;
                    case "ATXT": AddAdditionalTexture(field.GetStruct<TextureLayerData>()); break;
                    case "VTXT": AddVertexTxData(field); break;
                    default:
                        break;
                }
            }

            UnpackVertexHeights();
            AssemblePiece();
            AssembleGrass();


            Position = new Vector3(cellX * 4096, cellY * 4096, HeightBase) * FO3Game.MetersPerUnit;
            Scale = new Vector3(FO3Game.MetersPerUnit);
            if (Piece != null)
            {
                UpdateBounds();
            }

        }

        private void UnpackVertexHeights()
        {
            if (VertexHeights == null) return;
            if (VertexHeights.Length < 1093)
            { return; }

            VertexHeightsUnpacked = new float[1089];
            HeightBase = BufferUtil.ReadSingle(VertexHeights, 0) * 8.0f;
            HeightMin = float.MaxValue;
            HeightMax = float.MinValue;
            var colh = 0.0f;
            var rowh = 0.0f;
            for (int i = 0; i < 1089; i++)
            {
                var v = ((sbyte)VertexHeights[i + 4]) * 8.0f;
                if ((i % 33) == 0)
                {
                    rowh = 0.0f;
                    colh += v;
                }
                else
                {
                    rowh += v;
                }
                var h = colh + rowh;
                var th = HeightBase + h;
                HeightMin = Math.Min(HeightMin, th);
                HeightMax = Math.Max(HeightMax, th);
                VertexHeightsUnpacked[i] = h;
            }

        }
        private void AssemblePiece()
        {
            if (VertexHeightsUnpacked == null) return;

            var gridsiz = 4096.0f;
            var cellsiz = 128.0f;
            var bmin = new Vector3(0, 0, HeightMin - HeightBase);
            var bmax = new Vector3(gridsiz, gridsiz, HeightMax - HeightBase);
            var bb = new BoundingBox(bmin, bmax);
            var bs = new BoundingSphere((bmin + bmax) * 0.5f, (bmax - bmin).Length() * 0.5f);


            var meshes = new List<Mesh>();
            for (int qi = 0; qi < 4; qi++)
            {
                if (((HideFlags >> qi) & 1) == 1) continue;

                var m = new FO3LandMesh();
                meshes.Add(m);

                if (BaseTextures != null)
                {
                    foreach (var tex in BaseTextures)
                    {
                        if (tex.Data.Quadrant != qi) continue;
                        m.BaseTextureD = tex.TextureFileName;
                        m.BaseTextureN = tex.TextureFileName?.Replace(".dds", "_n.dds");
                        break;
                    }
                }
                if (string.IsNullOrEmpty(m.BaseTextureD)) m.BaseTextureD = "textures\\landscape\\dirt01.dds";
                if (string.IsNullOrEmpty(m.BaseTextureN)) m.BaseTextureN = "textures\\landscape\\dirt01_n.dds";


                #region vertex layout generation
                //ulong formats = 0;
                //ulong semantics = 0;
                //int offset = 0;
                //void addElement(VertexElementFormat f, char s)
                //{
                //    var si = VertexLayout.GetSemanticIndex(s);
                //    formats += (((ulong)f) & 0xF) << offset;
                //    semantics += (((ulong)si) & 0x7) << offset;
                //    offset += 4;
                //}
                //addElement(VertexElementFormat.Float3, 'P');
                //addElement(VertexElementFormat.Colour, 'N');
                //addElement(VertexElementFormat.Colour, 'C');
                //addElement(VertexElementFormat.Colour, 'C');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Float2, 'T');
                //addElement(VertexElementFormat.Colour, 'X');
                //addElement(VertexElementFormat.Colour, 'X');
                #endregion
                ulong formats = 0x0000552222225553;//these generated with the above commented code
                ulong semantics = 0x0000665555554430;
                m.VertexLayout = new VertexLayout(formats, semantics);
                m.VertexStride = m.VertexLayout.Stride;

                var vcols = (VertexColours != null) && (VertexColours.Length >= 3267);
                var vnrms = (VertexNormals != null) && (VertexNormals.Length >= 3267);
                var strid = m.VertexStride;
                var qix = (qi % 2) * 16;
                var qiy = (qi / 2) * 16;
                var data = new byte[strid * 289];
                for (int i = 0; i < 289; i++)
                {
                    var ix = (i % 17) + qix;
                    var iy = (i / 17) + qiy;
                    var ii = (iy * 33) + ix;
                    var i3 = ii * 3;
                    var o = i * strid;
                    var h = VertexHeightsUnpacked[ii];
                    var nx = vnrms ? (sbyte)VertexNormals[i3] : 0;
                    var ny = vnrms ? (sbyte)VertexNormals[i3 + 1] : 0;
                    var nz = vnrms ? (sbyte)VertexNormals[i3 + 2] : sbyte.MaxValue;
                    var xv = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Vector3.Normalize(new Vector3(nx, ny, nz))));
                    var xx = (sbyte)(xv.X * sbyte.MaxValue);
                    var xy = (sbyte)(xv.Y * sbyte.MaxValue);
                    var xz = (sbyte)(xv.Z * sbyte.MaxValue);
                    var p = new Vector3(cellsiz * ix, cellsiz * iy, h);
                    var c = vcols ? (uint)(VertexColours[i3] + (VertexColours[i3 + 1] << 8) + (VertexColours[i3 + 2] << 16)) + 0xFF000000 : 0xFFFFFFFF;
                    var n = vnrms ? (uint)((0x80 + nx) + ((0x80 + ny) << 8) + ((0x80 + nz) << 16)) + 0x00000000 : 0xFFFF0000;
                    var t = new Vector2(ix, iy) * 0.5f;
                    var x = vnrms ? (uint)((0x80 + xx) + ((0x80 + xy) << 8) + ((0x80 + xz) << 16)) + 0xFF000000 : 0xFFFF0000;
                    BufferUtil.WriteVector3(data, o, ref p);
                    BufferUtil.WriteUint(data, o + 12, n);
                    BufferUtil.WriteUint(data, o + 16, 0x00000000);//blend factors 1-4
                    BufferUtil.WriteUint(data, o + 20, 0x00000000);//blend factors 5-6
                    BufferUtil.WriteVector2(data, o + 24, ref t);
                    BufferUtil.WriteVector2(data, o + 32, ref t);
                    BufferUtil.WriteVector2(data, o + 40, ref t);
                    BufferUtil.WriteVector2(data, o + 48, ref t);
                    BufferUtil.WriteVector2(data, o + 56, ref t);
                    BufferUtil.WriteVector2(data, o + 64, ref t);
                    BufferUtil.WriteUint(data, o + 72, x);
                    BufferUtil.WriteUint(data, o + 76, c);//actual vertex colour (tint?)
                }
                if (VertexTxDatas != null)
                {
                    foreach (var txData in VertexTxDatas)
                    {
                        //var txData = additionalTexture.TxData;
                        var additionalTexture = txData.TxData;
                        if (additionalTexture == null) continue;
                        if (txData?.Items == null) continue;
                        var l = additionalTexture.Data.Layer;
                        var q = additionalTexture.Data.Quadrant;
                        if (q != qi) 
                        { continue; }
                        if (l >= 6) 
                        { continue; }
                        if (m.LayerTexturesD[l] != null)
                        { }
                        if (m.LayerTexturesN[l] != null)
                        { }
                        m.LayerTexturesD[l] = additionalTexture.TextureFileName;
                        m.LayerTexturesN[l] = additionalTexture.TextureFileName?.Replace(".dds", "_n.dds");
                        foreach (var item in txData.Items)
                        {
                            var i = item.Index;
                            var u = item.Unk1;
                            var v = item.Unk2;
                            var a = (byte)(item.Opacity * 255.0f);
                            var t = new Vector2(u, v) / 255.0f;
                            var ix = i % 17;
                            var iy = i / 17;
                            var o = i * strid;
                            var oa = o + 16 + l;
                            var ot = o + 24 + l * 8;
                            data[oa] = a;
                            //BufferUtil.WriteVector2(data, ot, ref t);
                        }
                    }
                }

                m.VertexData = data;
                m.Indices = GetLandIndices();
                m.VertexCount = 289;
                m.BoundingBox = bb;
                m.BoundingSphere = bs;


                m.SetCoreShader<BlendShader>(ShaderBucket.Solid);
                m.ShaderInputs = m.Shader.CreateShaderInputs();
                m.ShaderInputs.SetFloat4(0x7CB163F5, new Vector4(2.0f));//"BumpScales"
                m.ShaderInputs.SetFloat4(0xAD966CCC, new Vector4(1, 1, 0, 0));//"UVScaleOffset"
                m.ShaderInputs.SetFloat4(0x640811D6, Vector4.One);//"UVIndices"
                m.ShaderInputs.SetFloat4(0x401BDDBB, Vector4.One);//"UVLookupIndex"
                m.ShaderInputs.SetFloat4(0xA83AA336, Vector4.One);//"LODColourLevels"
                m.ShaderInputs.SetUInt32(0x9B920BD, 50);//"BlendMode" - skyrimSE mode








            }


            var model = new Model() { Meshes = meshes.ToArray() };
            var pclod = new PieceLod() { LodDist = 1000000.0f, Models = new[] { model } };
            var piece = new Piece() { Lods = new[] { pclod } };
            piece.BoundingBox = bb;
            piece.BoundingSphere = bs;
            piece.UpdateAllModels();
            Piece = piece;


        }
        private void AssembleGrass()
        {
            if (VertexHeightsUnpacked == null) return;

            List<KeyValuePair<GrassLayer, VertexTxData>> GrassLayers = null;
            //if (BaseTextures != null) //TODO: handle Base texture grass!!
            //{
            //    foreach (var layer in BaseTextures)
            //    {
            //        if (layer.GrassLayers == null) continue;
            //        foreach (var batch in layer.GrassLayers)
            //        {
            //            if (GrassLayers == null) GrassLayers = new List<KeyValuePair<GrassLayer, VertexTxData>>();
            //            GrassLayers.Add(new KeyValuePair<GrassLayer, VertexTxData>(batch, null));
            //        }
            //    }
            //}
            if (VertexTxDatas != null)
            {
                foreach (var txdata in VertexTxDatas)
                {
                    var layer = txdata.TxData;
                    if (layer == null) continue;
                    if (layer.GrassLayers == null) continue;
                    foreach (var batch in layer.GrassLayers)
                    {
                        if (GrassLayers == null) GrassLayers = new List<KeyValuePair<GrassLayer, VertexTxData>>();
                        GrassLayers.Add(new KeyValuePair<GrassLayer, VertexTxData>(batch, txdata));
                    }
                }
            }
            if (GrassLayers == null) return;


            var grassdict = new Dictionary<FO3Record, List<KeyValuePair<GrassLayer, VertexTxData>>>();
            foreach (var layer in GrassLayers)
            {
                var txlayer = layer.Value;
                if (txlayer?.Items == null) continue;
                var record = layer.Key.Record;
                if (grassdict.TryGetValue(record, out var list) == false)
                {
                    list = new List<KeyValuePair<GrassLayer, VertexTxData>>();
                    grassdict[record] = list;
                }
                list.Add(layer);
            }


            var orientToTerrain = 1.0f;
            var density = 0.25f;
            var gridsiz = 4096.0f;
            var cellsiz = 128.0f;
            var bbmin = new Vector3(0, 0, HeightMin - HeightBase);
            var bbmax = new Vector3(gridsiz, gridsiz, HeightMax - HeightBase);
            var bbsiz = bbmax - bbmin;
            var bbpos = new Vector3(CellX * 4096, CellY * 4096, HeightBase);
            var bipos = new Vector3(CellX * 4096, CellY * 4096, HeightMin);
            var bb = new BoundingBox(bbmin, bbmax);
            var bs = new BoundingSphere((bbmin + bbmax) * 0.5f, bbsiz.Length() * 0.5f);
            var mpu = FO3Game.MetersPerUnit;
            var seed = 236184211u;
            foreach (var kvp in grassdict)
            {
                var idcnt = 0;
                var ilist = new List<EntityBatchInstance2>();
                var inst = new EntityBatchInstance2();
                GrassLayer uselayer = null;
                foreach (var kvp2 in kvp.Value)
                {
                    var glayer = kvp2.Key;
                    var txdata = kvp2.Value;
                    var txlayer = glayer.Layer;
                    if (txdata?.Items == null) continue;
                    if (uselayer == null) uselayer = glayer;
                    var fpi = MathF.PI;
                    var dtr = (fpi / 180.0f);
                    var cosminslope = MathF.Cos(glayer.Data.MinSlope * dtr);
                    var cosmaxslope = MathF.Cos(glayer.Data.MaxSlope * dtr);
                    var dens = glayer.Data.Density;
                    var qi = txlayer.Data.Quadrant;
                    var qix = (qi % 2) * 16;
                    var qiy = (qi / 2) * 16;
                    var numpercell = 2.0f * cellsiz / Math.Max(glayer.Data.PositionRange, 20.0f);
                    foreach (var area in txdata.Items)
                    {
                        var i = area.Index;
                        var ix = (i % 17) + qix;
                        var iy = (i / 17) + qiy;
                        if (ix >= 32) continue;//the final row of vertices begins the next cell
                        if (iy >= 32) continue;
                        var ii = (iy * 33) + ix;
                        var h00 = VertexHeightsUnpacked[ii];
                        var h01 = VertexHeightsUnpacked[ii + 1];
                        var h10 = VertexHeightsUnpacked[ii + 33];
                        var h11 = VertexHeightsUnpacked[ii + 34];
                        var ndx = (h01 - h00) / cellsiz;
                        var ndy = (h10 - h00) / cellsiz;
                        var n = Vector3.Normalize(Vector3.Cross(new Vector3(1, 0, ndx), new Vector3(0, 1, ndy)));
                        var cosa = n.Z;
                        if ((cosa <= cosminslope) && (cosa >= cosmaxslope))
                        {
                            for (int j = 0; j < numpercell; j++)
                            {
                                idcnt++;
                                var rnd = (uint)(seed * idcnt);
                                var rndp = (rnd >> 11) % 100u;
                                if (rndp <= dens * density)
                                {
                                    var rn2 = (uint)(seed + idcnt) * seed;
                                    var rx = ((rnd * 7) & 0x7FF);
                                    var ry = ((rn2 * 13) & 0x7FF);
                                    var px = (ushort)(((ix & 0x1F) << 11) + rx);//5 bits for area coord, 11 random
                                    var py = (ushort)(((iy & 0x1F) << 11) + ry);
                                    var fx = (float)rx / 0x7FF;
                                    var fy = (float)ry / 0x7FF;
                                    var fh0 = h00 * (1.0f - fx) + h01 * fx;
                                    var fh1 = h10 * (1.0f - fx) + h11 * fx;
                                    var fhv = fh0 * (1.0f - fy) + fh1 * fy;
                                    var pz = (ushort)(FloatUtil.Saturate((fhv + HeightBase - HeightMin) / (HeightMax - HeightMin)) * 0xFFFF);
                                    inst.PositionX = px;
                                    inst.PositionY = py;
                                    inst.PositionZ = pz;
                                    inst.NormalX = (byte)((n.X * 0.5f + 0.5f) * 0xFF);
                                    inst.NormalY = (byte)((n.Y * 0.5f + 0.5f) * 0xFF);
                                    inst.ColourR = 0x7F;
                                    inst.ColourG = 0x7F;
                                    inst.ColourB = 0x7F;
                                    inst.Scale = (byte)(rn2 >> 16);
                                    inst.ParamX = 0;
                                    inst.ParamY = (byte)(rn2 >> 24);
                                    inst.ParamZ = 0;
                                    inst.ParamW = 0;
                                    ilist.Add(inst);
                                }
                            }
                        }
                    }
                }

                if (ilist.Count > 0)
                {
                    var batchdata = ilist.ToArray();

                    var hrange = uselayer.Data.HeightRange;
                    var minscale = 1 - hrange;
                    var maxscale = 1 + hrange;
                    var instnorms = ((uselayer.Data.Flags & 1) == 0) ? 1.0f : 0.0f;

                    var b = new EntityBatch(this);
                    b.InstanceCount = batchdata.Length;
                    b.InstanceLayout = 2;
                    b.InstanceScaleParams = new Vector4(minscale, maxscale, 0.0f, instnorms);//x:min, y:max, w:use instance normals
                    b.InstanceBatchMin = new Vector4(bipos, orientToTerrain);
                    b.InstanceBatchSize = new Vector4(bbsiz, 0.0f);
                    b.Data = new byte[b.InstanceCount * b.StructureSize];
                    BufferUtil.WriteArray(b.Data, 0, batchdata);

                    var useGrid = false;
                    if (useGrid)
                    {
                        b.InitGrid(16, 16, gridsiz / 16.0f);
                    }
                    b.InitLods(100.0f);

                    uselayer.SetBatch(b);

                    uselayer.Position = bbpos * mpu;
                    uselayer.Scale = new Vector3(mpu);
                    uselayer.UpdateBounds(ref bs, ref bb);
                    if (GrassBatchEntities == null) GrassBatchEntities = new List<GrassLayer>();
                    GrassBatchEntities.Add(uselayer);
                }
            }

        }

        private static ushort[] _LandIndices;
        public static ushort[] GetLandIndices()
        {
            if (_LandIndices == null)
            {
                var inds = new ushort[1536];
                for (int i = 0; i < 256; i++)
                {
                    var x = i % 16;
                    var y = i / 16;
                    var o = i * 6;
                    var i00 = (ushort)(y * 17 + x);
                    var i01 = (ushort)((y + 1) * 17 + x);
                    var i10 = (ushort)(i00 + 1);
                    var i11 = (ushort)(i01 + 1);
                    inds[o + 0] = i00;
                    inds[o + 1] = i10;
                    inds[o + 2] = i01;
                    inds[o + 3] = i01;
                    inds[o + 4] = i10;
                    inds[o + 5] = i11;
                }
                _LandIndices = inds;
            }
            return _LandIndices;
        }


        private void AddBaseTexture(TextureLayerData d)
        {
            if (BaseTextures == null) BaseTextures = new List<TextureLayer>();
            BaseTextures.Add(new TextureLayer(WorldSpace, d));
        }
        private void AddAdditionalTexture(TextureLayerData d)
        {
            if (AdditionalTextures == null) AdditionalTextures = new List<TextureLayer>();
            AdditionalTextures.Add(new TextureLayer(WorldSpace, d));
        }
        private void AddVertexTxData(FO3Field field)
        {
            if (VertexTxDatas == null) VertexTxDatas = new List<VertexTxData>();
            var vtx = new VertexTxData(field);
            VertexTxDatas.Add(vtx);
            if (AdditionalTextures != null)
            {
                if (AdditionalTextures.Count > 0)
                {
                    vtx.TxData = AdditionalTextures[AdditionalTextures.Count - 1];
                }
                else
                { }
            }
            else
            { }
        }

        public struct TextureLayerData
        {
            public uint FormID;
            public byte Quadrant;
            public byte Unknown1;
            public byte Layer;//0-5
            public byte Unknown2;
        }
        public class TextureLayer
        {
            public TextureLayerData Data;
            public FO3Record Record;
            public string EditorID;
            public List<GrassLayer> GrassLayers;
            public byte HavokMaterial;
            public byte HavokFriction;
            public byte HavokRestitution;
            public byte TextureSpecular;

            public string TextureFileName;


            public TextureLayer(FO3WorldSpace ws, TextureLayerData data)
            {
                Data = data;
                Record = ws.File.GetRecord(Data.FormID);

                if (Record?.Fields != null)
                {
                    foreach (var field in Record.Fields)
                    {
                        switch (field.TypeStr)
                        {
                            case "EDID": EditorID = field.GetZString();
                                break;
                            case "ICON": TextureFileName = field.GetZString(); break;
                            case "SNAM": TextureSpecular = field.GetByte(0); break;
                            case "GNAM": AddGrassLayer(ws.File.GetRecord(field.GetUint())); break;
                            case "HNAM": 
                                HavokMaterial = field.GetByte(0); 
                                HavokFriction = field.GetByte(1); 
                                HavokRestitution = field.GetByte(2); 
                                break;
                            case "TNAM":
                                var str = field.GetUint();
                                break;
                            case "DATA":
                            case "NAME":
                                break;
                            default:
                                break;
                        }
                    }
                    if (Record.Flags != 0)
                    { }
                }
                //switch (TextureSpecular)
                //{
                //    case 0:
                //    case 3:
                //    case 4:
                //    case 30:
                //        break;
                //    default:
                //        break;
                //}
            }

            private void AddGrassLayer(FO3Record record)
            {
                if (GrassLayers == null) GrassLayers = new List<GrassLayer>();
                GrassLayers.Add(new GrassLayer(this, record));
            }


            public override string ToString()
            {
                return EditorID;
            }
        }
        public class VertexTxData
        {
            public FO3Field Field;
            public VertexTxDataItem[] Items;
            public TextureLayer TxData;


            public VertexTxData(FO3Field field)
            {
                Field = field;
                var data = field.Data;
                var n = data.Length / 8;
                Items = BufferUtil.ReadArray<VertexTxDataItem>(data, 0, n);
            }
        }
        public struct VertexTxDataItem
        {
            public ushort Index;//The position in this quadrant to apply the texture to. A number from 0 to 288.
            public byte Unk1;
            public byte Unk2;
            public float Opacity;

            public override string ToString()
            {
                return $"{Index}: {Unk1}, {Unk2} : {Opacity}";
            }
        }

        public class GrassLayer : FO3StaticObject
        {
            public TextureLayer Layer;
            public GrassLayerData Data;

            public GrassLayer(TextureLayer layer, FO3Record record) : base(null, record)
            {
                Layer = layer;

                if (record?.Fields != null)
                {
                    foreach (var field in record.Fields)
                    {
                        switch (field.TypeStr)
                        {
                            case "EDID":
                                var str = field.GetZString();
                                break;
                            case "MODL": break;
                            case "MODB": break;
                            case "MODT": break;
                            case "DATA": Data = field.GetStruct<GrassLayerData>(); break;
                            case "OBND": break;
                            default:
                                break;
                        }
                    }
                }
            }

        }
        public struct GrassLayerData
        {
            public byte Density;
            public byte MinSlope;
            public byte MaxSlope;
            public byte Unused1;
            public ushort DistanceFromWater;
            public ushort Unused2;
            public GrassLayerWaterMode WaterMode;
            public float PositionRange;
            public float HeightRange;
            public float ColourRange;
            public float WavePeriod;
            public byte Flags;//1: vertex lighting, 2: uniform scaling, 4: fit to slope
            public byte Unused3;
            public ushort Unused4;
        }
        public enum GrassLayerWaterMode : uint
        {
            AboveAtLeast = 1,
            AboveAtMost = 2,
            BelowAtLeast = 3,
            BelowAtMost = 4,
            EitherAtLeast = 5,
            EitherAtMost = 6,
            EitherAtMostAbove = 7,
            EitherAtMostBelow = 8,
        }

    }
    public class FO3LandMesh : Mesh
    {
        public string BaseTextureD;
        public string BaseTextureN;
        public string[] LayerTexturesD = new string[6];
        public string[] LayerTexturesN = new string[6];
    }


    [TC(typeof(EXP))] public class FO3Refr
    {
        public FO3WorldSpace WorldSpace { get; set; }
        public FO3Record Record { get; set; }
        public FO3RecordFlags RecordFlags { get; set; }
        public string EditorID { get; set; }
        public FO3Record BaseObject { get; set; }
        public FO3StaticObject StaticObject { get; set; }
        public float Scale = 1.0f;
        public Vector3 Position { get; set; }
        public Vector3 Rotation { get; set; }
        public string FullName { get; set; }
        public Vector3 LodVec;

        public bool IsQuestPersistentItem;

        public FO3Refr(FO3WorldSpace ws, FO3Record record)
        {
            WorldSpace = ws;
            Record = record;

            RecordFlags = record.Flags;
            IsQuestPersistentItem = (RecordFlags & (FO3RecordFlags)0x400) != 0;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "NAME": BaseObject = ws.File.GetRecord(field.GetUint()); break;
                    case "XMRK": break;//map marker?
                    case "FNAM": break;//byte marker flags
                    case "XOWN": break;//formid owner
                    case "XRNK": break;//owner faction rank
                    case "XGLB": break;//owner npc global variable
                    case "XSCL": Scale = field.GetFloat(); break;//scale
                    case "XTEL": break;//struct door teleport
                    case "XTRG": break;//target reference
                    case "XSED": break;//1b?
                    case "XLOD": LodVec = field.GetStruct<Vector3>(); break;//what actually is this?
                    case "XPCI": break;
                    case "XLOC": break;//lock information
                    case "XESP": break;//struct enable parent
                    case "XLCM": break;
                    case "XRTM": break;//cell reference?
                    case "XACT": break;
                    case "XCNT": break;//item count if more than 1
                    case "FULL": FullName = field.GetZString(); break;
                    case "TNAM": break;//ushort marker type
                    case "ONAM": break;//open by default (for doors)
                    case "DATA": 
                        Position = field.GetStruct<Vector3>(0); 
                        Rotation = field.GetStruct<Vector3>(12); 
                        break;
                    default:
                        break;
                }
            }

            if (BaseObject != null)
            {
                switch (BaseObject.TypeStr)
                {
                    case "STAT": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "FLOR": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "TREE": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "DOOR": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "CONT": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "FURN": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "ALCH": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "AMMO": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "WEAP": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "APPA": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "BOOK": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "INGR": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "LIGH": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "ARMO": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "SLGM": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "KEYM": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "MISC": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "CLOT": StaticObject = new FO3StaticObject(this, BaseObject); break;
                    case "LVLC": break;
                    case "ACTI": break;
                    case "SOUN": break;
                    case "SBSP": break;
                    default:
                        break;
                }
            }

        }

        public override string ToString()
        {
            return EditorID ?? Record?.ToString() ?? base.ToString();
        }

    }

    public class FO3StaticObject : Entity
    {
        public FO3Refr Refr { get; set; }
        public FO3Record Record { get; set; }
        public FO3RecordFlags RecordFlags;
        public string EditorID { get; set; }
        public string Model { get; set; }
        public float Radius { get; set; }
        public float RadiusM { get; set; }
        public string Icon { get; set; }

        public BoundingBox NodeBounding { get; set; } 

        public bool IsMarker;

        public new string Name => EditorID ?? "";
        public string ModelName => Model ?? "";

        public FO3StaticObject(FO3Refr refr, FO3Record record)
        {
            Refr = refr;
            Record = record;
            RecordFlags = record.Flags;

            IsMarker = (RecordFlags & (FO3RecordFlags)0x800000) != 0;

            // #TODOFO3
            Radius = 500.0f;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "MODL": Model = field.GetZString(); break;//ztring model filename
                    case "MODB": Radius = field.GetFloat(); break;
                    case "MODT": break;//model textures field
                    case "DNAM": break;//8b struct - float maxAngle(30-120), formid directionalMaterial
                    case "MNAM": break;//4b?
                    case "ICON":
                        Icon = field.GetZString();
                        break;
                    case "OBND":
                        var fromX = field.GetShort(0);
                        var fromY = field.GetShort(2);
                        var fromZ = field.GetShort(4);
                        var toX = field.GetShort(6);
                        var toY = field.GetShort(8);
                        var toZ = field.GetShort(10);

                        NodeBounding = new BoundingBox(new Vector3(fromX, fromY, fromZ), new Vector3(toX, toY, toZ));
                        break;
                    case "MODS":
                        break;
                    case "PFIG":
                    case "SNAM":
                    case "PFPC":
                    case "FULL":
                    case "CNAM":
                    case "DATA":
                    case "PNAM":
                    case "RNAM":
                    case "FNAM":
                    case "COCT":
                    case "CNTO":
                    case "QNAM":
                    case "VMAD":
                    case "ANAM":
                    case "SCRI":
                    case "BNAM":
                    case "TNAM":
                    case "DESC":
                    case "ENAM":
                    case "ENIT":
                    case "EFID":
                    case "EFIT":
                    case "BMDT":
                    case "MOD2":
                    case "MO2B":
                    case "MO2T":
                    case "MOD3":
                    case "MO3B":
                    case "MO3T":
                    case "MOD4":
                    case "MO4B":
                    case "MO4T":
                    case "ICO2":
                    case "SOUL":
                    case "SLCP":
                        break;
                    default:
                        break;
                }
            }


            if (refr != null)
            {
                var rot = refr.Rotation;
                var pos = refr.Position;
                Position = pos * FO3Game.MetersPerUnit;
                Orientation = EulerToQuat(rot);
                Scale = new Vector3(FO3Game.MetersPerUnit * ((refr.Scale == 0) ? 1.0f : refr.Scale));
            }

            //if (NodeBounding != null)
            //{
            //    var gridsiz = 4096.0f;
            //    var cellsiz = 128.0f;
            //    var mpu = FO3Game.MetersPerUnit;
            //
            //    var bbmin = new Vector3(NodeBounding.Minimum.X * gridsiz * mpu, NodeBounding.Minimum.Y * gridsiz * mpu, NodeBounding.Minimum.Z * gridsiz * mpu);
            //    var bbmax = new Vector3(NodeBounding.Maximum.X * gridsiz * mpu, NodeBounding.Maximum.Y * gridsiz * mpu, NodeBounding.Maximum.Z * gridsiz * mpu);
            //    var bbsiz = bbmax - bbmin;
            //
            //    var bb = new BoundingBox(bbmin, bbmax);
            //    var bs = new BoundingSphere((bbmin + bbmax) * 0.5f, bbsiz.Length() * 0.5f);
            //
            //    UpdateBounds(ref bs, ref bb);
            //}
            //else
            {
                RadiusM = Radius * Scale.X;

                var bbox = new BoundingBox(new Vector3(-Radius), new Vector3(Radius));// Bounds.BoundingBox;
                var bsph = new BoundingSphere(Vector3.Zero, (bbox.Maximum - bbox.Minimum).Length() * 0.5f);
                UpdateBounds(ref bsph, ref bbox);
            }

        }


        private Quaternion EulerToQuat(Vector3 e)
        {
            //return Quaternion.RotationYawPitchRoll(-e.Y, -e.X, -e.Z);//this probably isn't right

            var qz = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -e.Z);
            var qy = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -e.Y);
            var qx = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -e.X);
            return qx * qy * qz; //this actually seems correct - TODO: optimise into the form of below

            //var p = e.X * -0.5f;
            //var r = e.Y * -0.5f;
            //var y = e.Z * -0.5f;
            //var cr = MathF.Cos(r);
            //var sr = MathF.Sin(r);
            //var cp = MathF.Cos(p);
            //var sp = MathF.Sin(p);
            //var cy = MathF.Cos(y);
            //var sy = MathF.Sin(y);
            //Quaternion q;
            //q.W = cr * cp * cy + sr * sp * sy;
            //q.X = sr * cp * cy - cr * sp * sy;
            //q.Y = cr * sp * cy + sr * cp * sy;
            //q.Z = cr * cp * sy - sr * sp * cy;
            //return q;
        }



        public override string ToString()
        {
            return Name;
        }
    }


    public class FO3MapAsset : Asset
    {
        public FO3Map Map;
        public GameArchiveEntry Entry;

        public FO3MapAsset(FO3Map map, GameArchiveEntry e)
        {
            Map = map;
            Level = map;
            Entry = e;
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
            Piece = Map.Cache.GetPiece(Entry);
        }
    }

}
