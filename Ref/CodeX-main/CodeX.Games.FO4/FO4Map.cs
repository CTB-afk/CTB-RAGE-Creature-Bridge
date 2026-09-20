using CodeX.Core.Engine;
using CodeX.Core.Formats.Nif;
using CodeX.Core.Numerics;
using CodeX.Core.Physics;
using CodeX.Core.Shaders;
using CodeX.Core.Utilities;
using CodeX.Games.FO4.BA2;
using CodeX.Games.FO4.Files;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;
using System.Numerics;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Games.FO4
{
    public class FO4Map : StreamingLevel<FO4Game, FO4MapFileCache, Ba2FileManager>
    {
        public List<FO4File> TesFiles;
        public List<FO4WorldSpace> WorldSpaces;
        public FO4WorldSpace CurrentWorldSpace;
        public HashSet<FO4GridTile> StreamNodesPrev;
        public HashSet<FO4GridTile> StreamNodes;

        public static Setting StartPositionSetting = Settings.Register("FO4Map.StartPosition", SettingType.Vector3, new Vector3(0, 0, 35));
        public static Setting WorldSpaceSetting = Settings.Register("FO4Map.WorldSpace", SettingType.String, "Commonwealth");
        public static Setting ShowMarkersSetting = Settings.Register("FO4Map.ShowMarkers", SettingType.Bool, false);
        public static Setting ShowPersistentSetting = Settings.Register("FO4Map.ShowPersistent", SettingType.Bool, true);

        public Statistic NodeCountStat = Statistics.Register("FO4Map.NodeCount", StatisticType.Counter);
        public Statistic EntityCountStat = Statistics.Register("FO4Map.EntityCount", StatisticType.Counter);

        public List<string> OptionalFiles = new List<string>
        {
            "DLCCoast.esm",
            "DLCNukaWorld.esm",
            "DLCRobot.esm",
            "DLCworkshop01.esm",
            "DLCworkshop02.esm",
            "DLCworkshop03.esm",
        };

        public FO4Map(FO4Game game) : base(game, "FO4 Map Level")
        {
            DefaultSpawnPoint = StartPositionSetting.GetVector3();

            BoundingBox = new BoundingBox(new Vector3(-100000.0f), new Vector3(100000.0f));

            InitPhysicsSim();
        }


        protected override bool StreamingInit()
        {
            Core.Engine.Console.Write("FO4Map", "Initialising " + Game.Name + "...");
            FileManager = Game.GetFileManager() as Ba2FileManager;
            if (FileManager == null)
            {
                throw new Exception("Failed to initialise Fallout 4.");
            }

            Core.Engine.Console.Write("FO4Map", "Initialising " + Game.Name + " map...");


            TesFiles = new List<FO4File>();
            LoadFO4File("Fallout4.esm");
            
            foreach (var name in OptionalFiles)
            {
                var fpath = FileManager.Folder + "\\data\\" + name;

                if (File.Exists(fpath))
                {
                    LoadFO4File(name);
                }
            }

            WorldSpaces = new List<FO4WorldSpace>();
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
                            var ws = new FO4WorldSpace(FileManager, tes, wrldrec);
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


            Cache = new FO4MapFileCache(FileManager);
            StreamNodesPrev = new HashSet<FO4GridTile>();
            StreamNodes = new HashSet<FO4GridTile>();
            StreamPosition = DefaultSpawnPoint;

            Core.Engine.Console.Write("FO4Map", Game.Name + " map initialised.");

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
                    if ((ent is FO4Land) == false)
                    {
                        ent.Piece = null;
                    }
                    else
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


            var cposf = spos / FO4Game.MetersPerUnit;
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
                if (node.LODObjectsEntity != null)
                {
                    ents.Add(node.LODObjectsEntity);
                }
            }
            var needsAnotherUpdate = AddExtraStreamEntities();
            foreach (var ent in ents) //make sure all current entities' assets are loaded
            {
                //if (ent.Piece == null)
                {
                    var upd = (ent.Piece == null);
                    if (ent is FO4GridTile tile)
                    {
                        ent.Piece = Cache.GetPiece(tile.LODTerrainEntry);
                        if (ent.Piece != null) ent.Piece.Skeleton = null;//don't use skeleton/node transforms for lods
                    }
                    else if (ent is FO4GridObjects lodobj)
                    {
                        ent.Piece = Cache.GetPiece(lodobj.Entry);
                        if (ent.Piece != null) ent.Piece.Skeleton = null;//don't use skeleton/node transforms for lods
                    }
                    else if (ent is FO4Land.GrassLayer grass)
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
                    else if (ent is FO4StaticObject sobj)
                    {
                        ent.Piece = Cache.GetPiece(sobj.Model);
                        upd = false;
                    }
                    else if (ent is FO4Land landobj)
                    {
                        if (ent.Piece?.AllModels != null)
                        {
                            foreach (var model in ent.Piece.AllModels)
                            {
                                if (model.Meshes == null) continue;
                                foreach (var mesh in model.Meshes)
                                {
                                    if (mesh is FO4LandMesh tlm)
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


        private void RecurseAddStreamTile(FO4GridTile tile, ref Vector2I cpos, HashSet<FO4GridTile> nodes, HashSet<Entity> ents)
        {
            var haster = tile.LODTerrainEntry != null;
            var hasobj = tile.LODObjectsEntry != null;
            var hastre = tile.LODTreesEntry != null;
            if ((haster || hasobj || hastre) == false) return;

            var cellLoadDistance = 12000.0f;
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
            var cdif = cpos - (new Vector2I(4096 * tile.Pos.X + hts, 4096 * tile.Pos.Y + hts));
            //var dist = Math.Max(Math.Abs(cdif.X), Math.Abs(cdif.Y));
            var dist = new Vector2(cdif.X, cdif.Y).Length();
            tile.StreamingDistance = dist;
            if (dist < fblkdist)
            {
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
                        AddCell(cell, ref cpos, ents);
                    }
                }
                else
                {
                    nodes.Add(tile);
                }
            }
            else
            {
                nodes.Add(tile);
            }
        }
        private void AddCell(FO4Cell cell, ref Vector2I cpos, HashSet<Entity> ents, bool orphan = false)
        {
            if (cell == null) return;
            if ((cell.TemporaryRecords == null) && (cell.PersistentRecords == null))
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
                    if (reference.StaticObject != null)
                    {
                        if(reference.StaticObject.IsMarker && (ShowMarkersSetting.GetBool() == false)) continue;

                        //if (orphan)
                        {
                            var diff = cposv - reference.LocationData.Position;
                            var dist = new Vector2(diff.X, diff.Y).Length() * FO4Game.MetersPerUnit;
                            var asiz = reference.StaticObject.BoundingSphere.Radius / Math.Max(dist, 1);
                            if (asiz > 0.02f)
                            {
                                reference.StaticObject.StreamingDistance = dist;
                                ents.Add(reference.StaticObject);
                            }
                        }
                        //else
                        //{
                        //    ents.Add(reference.StaticObject);
                        //}
                    }
                }
            }
        }


        public override void GetEntities(SceneViewProjection proj)
        {
            base.GetEntities(proj);

            var isscreen = (proj.View.Type == SceneViewType.Screen);
            var isshadow = (proj.View.Type == SceneViewType.ShadowMap);

            //var cells = CurrentWorldSpace?.Cells;
            //if (cells != null)
            //{
            //    foreach (var cell in cells)
            //    {
            //        if (cell == null) continue;
            //        var land = cell.Land;
            //        if (land?.Piece != null)
            //        {
            //            if (land.BoundingSphere.Radius < proj.MinEntitySize) continue;
            //            if (land.BoundingBox.Minimum == land.BoundingBox.Maximum) continue;
            //            if (proj.Frustum.ContainsAABBNoClip(ref land.BoundingBox))
            //            {
            //                proj.Entities.Add(land);
            //            }
            //        }
            //    }
            //}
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
            var entries = FileManager.EntryDict;
            foreach (var kvp in entries)
            {
                var k = kvp.Key;
                var c = StringComparison.InvariantCultureIgnoreCase;
                if (k.EndsWith(".nif", c) ||
                    k.EndsWith(".btr", c) ||
                    k.EndsWith(".bto", c) ||
                    k.EndsWith(".btt", c))
                {
                    assets.Add(new FO4MapAsset(this, kvp.Value));
                }
            }
        }




        private void LoadFO4File(string name)
        {
            Core.Engine.Console.Write("FO4Map", "Loading " + name + "...");

            var sname = System.IO.Path.GetFileNameWithoutExtension(name);
            var fpath = FileManager.Folder + "\\data\\" + name;
            var fdata = System.IO.File.ReadAllBytes(fpath);
            var file = new FO4File(fpath);
            file.Load(fdata);
            file.StringsFile = LoadStringsFile("strings\\" + sname + "_english.strings");
            TesFiles.Add(file);

            Core.Engine.Console.Write("FO4Map", "Loaded " + name);
        }

        private StringsFile LoadStringsFile(string name)
        {
            if (FileManager.EntryDict.TryGetValue(name.ToLowerInvariant(), out var entry))
            {
                if (entry is GameArchiveFileInfo fi)
                {
                    var data = FileManager.EnsureFileData(fi, null);
                    var sf = new StringsFile(fi);
                    sf.Load(data);
                    return sf;
                }
            }
            else
            { }
            return null;
        }


    }


    public class FO4MapFileCache : StreamingCache
    {
        public Ba2FileManager FileManager;
        private StreamingCacheDict<GameArchiveFileInfo> PieceCache;
        private StreamingCacheDict<string> TextureCache;
        private StreamingCacheDict<string> MaterialCache;


        public FO4MapFileCache(Ba2FileManager fman)
        {
            FileManager = fman;
            PieceCache = new StreamingCacheDict<GameArchiveFileInfo>(this);
            TextureCache = new StreamingCacheDict<string>(this);
            MaterialCache = new StreamingCacheDict<string>(this);
        }

        public override void BeginFrame()
        {
            base.BeginFrame();
            PieceCache.RemoveOldItems();
            TextureCache.RemoveOldItems();
            MaterialCache.RemoveOldItems();
        }

        public TexturePack GetTexturePack(string path)
        {
            var cache = TextureCache;
            if (!cache.TryGetValue(path, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                if (FileManager.EntryDict.TryGetValue(path, out var entry))
                {
                    Core.Engine.Console.Write("FO4Map", entry.Name);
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
        public MaterialFile GetMaterialFile(string path)
        {
            var cache = MaterialCache;
            if (!cache.TryGetValue(path, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                if (FileManager.EntryDict.TryGetValue(path, out var entry))
                {
                    Core.Engine.Console.Write("FO4Map", entry.Name);
                    try
                    {
                        cacheItem.Object = FileManager.LoadMaterialFile(entry as GameArchiveFileInfo);
                    }
                    catch
                    { }
                }
            }
            cacheItem.LastUseFrame = CurrentFrame;
            cache[path] = cacheItem;
            return cacheItem.Object as MaterialFile;
        }
        public Texture GetTexture(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            path = path.ToLowerInvariant().Replace("/", "\\");
            // #TODOFO4: ensure how it should work. If not a path? Search for file path by name
            if (path.EndsWith(".tga"))
            {
                path = path.Replace(".tga", ".dds");
            }
            if (!path.Contains("\\"))
            {
                foreach (var fileEntry in FileManager.EntryDict)
                {
                    if (fileEntry.Value.NameLower == path)
                    {
                        path = fileEntry.Key;
                        break;
                    }
                }
            }
            if (path.StartsWith("data\\"))
            {
                path = path.Substring(5);
            }

            var pack = GetTexturePack(path);
            if (pack == null)
            {
                if (path.StartsWith("textures") == false)
                {
                    path = "textures\\" + path;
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
            return null;
        }
        public PiecePack GetPiecePack(GameArchiveFileInfo fi, out bool loaddeps)
        {
            var cache = PieceCache;
            loaddeps = false;
            if (!cache.TryGetValue(fi, out var cacheItem))
            {
                cacheItem = new StreamingCacheEntry();
                Core.Engine.Console.Write("FO4Map", fi.Name);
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
                path = "meshes\\" + path;
                if (FileManager.EntryDict.TryGetValue(path, out var entry2))
                {
                    return GetPiece(entry2);
                }
            }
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
                            if ((nim.textureSet != null) && (nim.textureSet.Length > 2))
                            {
                                //0: Diffuse
                                //1: Normal / Gloss
                                //2: Glow(SLSF2_Glow_Map) / Skin / Hair / Rim light(SLSF2_Rim_Lighting)
                                //3: Height / Parallax
                                //4: Environment
                                //5: Environment Mask
                                //6: Subsurface for Multilayer Parallax
                                //7: Back Lighting Map(SLSF2_Back_Lighting)
                                diffpath = nim.textureSet[0];
                                normpath = nim.textureSet[1];
                                if (normpath == "\bNOR")
                                {
                                    normpath = "";// diffpath.Substring(0, diffpath.Length - 4) + "_n.dds";
                                }
                                if (diffpath == "\bERR")
                                {
                                    diffpath = "";
                                }
                            }

                            // #TODOFO4: proper BGSM/BGEM support
                            if (nim.textureSet == null)
                            {
                                if (nim.NiObject is BSTriShape tri)
                                {
                                    if (tri.shaderProperty.Item is BSLightingShaderProperty lsp)
                                    {
                                        var fileName = lsp.name.Replace("/", "\\").ToLowerInvariant().Split(new string[] { "\\pc\\data\\" }, StringSplitOptions.None).Last();
                                        var materialFile = GetMaterialFile(fileName);

                                        if (materialFile != null)
                                        { 
                                            if (materialFile is BGSMFile bgsm)
                                            {
                                                diffpath = Path.Combine("textures", bgsm.DiffuseTexture.Replace("/", "\\"));
                                                normpath = Path.Combine("textures", bgsm.NormalTexture.Replace("/", "\\"));
                                            }
                                            else if (materialFile is BGEMFile bgem)
                                            {
                                                diffpath = Path.Combine("textures", bgem.BaseTexture.Replace("/", "\\"));
                                                normpath = Path.Combine("textures", bgem.NormalTexture.Replace("/", "\\"));
                                            }
                                        }
                                        else { }
                                    }
                                }
                            }

                            if (nim.Textures == null) nim.Textures = new Texture[3];
                            nim.Textures[0] = GetTexture(diffpath);
                            nim.Textures[1] = GetTexture(normpath);
                        }
                    }
                }
            }
        }
    }



    public class FO4WorldSpace
    {
        public Ba2FileManager FileManager;
        public FO4File File;
        public FO4Record RecWRLD;
        public string EditorID;
        public string FullName;
        public WorldSpaceFlags Flags;
        public WorldSpaceUseFlags UseFlags;
        public List<FO4Cell> Cells = new List<FO4Cell>();
        public List<FO4ExteriorCell> ExteriorCells = new List<FO4ExteriorCell>();
        public Dictionary<uint, FO4Cell> CellMap = new Dictionary<uint, FO4Cell>();//key: (x<<16)+(y&0xFFFF)
        public List<FO4Cell> OrphanCells = new List<FO4Cell>();
        public Vector2 GridMin;
        public Vector2 GridMax;
        public MapSizeStruct MapSize;
        public FO4Record ClimateRecord;
        public FO4Record WaterRecord;
        public FO4Record WaterLODRecord;
        public float WaterLODHeight;
        public Vector2 LandHeights;//land and ocean levels
        public float DistantLODMultiplier;
        public FO4Record MusicRecord;
        public string HDLODDiffuse;
        public string HDLODNormal;
        public FO4Record ExitLocationRecord;
        public FO4Record ParentWorldSpaceRecord;
        public MapShort2 CenterCell;
        public FO4Record InteriorLightingRecord;
        public FO4Record EncounterZoneRecord;
        public List<WorldRNAM> UnkRNAM = new List<WorldRNAM>();
        public LODFileStruct LODFile;
        public FO4Grid Grid;


        public FO4WorldSpace(Ba2FileManager fman, FO4File file, FO4Record wrld)
        {
            FileManager = fman;
            File = file;
            RecWRLD = wrld;


            foreach (var field in wrld.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "FULL": FullName = file.GetString(field.GetUint()); break;
                    case "DATA": Flags = (WorldSpaceFlags)field.GetByte(); break;//flags - byte - WorldSpaceFlags
                    case "PNAM": UseFlags = (WorldSpaceUseFlags)field.GetUshort(); break;//unknown - ushort - WorldSpaceUseFlags
                    case "RNAM": UnkRNAM.Add(new WorldRNAM(file, field)); break;//unknown - short[2], uint count, [REFR formID, short[2]]xcount
                    case "CNAM": ClimateRecord = file.GetRecord(field.GetUint()); break;//Climate - CLMT formID
                    case "NAM2": WaterRecord = file.GetRecord(field.GetUint()); break;//unknown - WATR formID
                    case "NAM3": WaterLODRecord = file.GetRecord(field.GetUint()); break;//LOD Water Type - formID
                    case "NAM4": WaterLODHeight = field.GetFloat(); break;//LOD Water Height - float
                    case "DNAM": LandHeights = field.GetStruct<Vector2>(); break;//Land Data - float2 - Default land- and oceanwater-levels (-27000 & -14000.0 for Tamriel)
                    case "MNAM": MapSize = field.GetStruct<MapSizeStruct>(); break;//Map size struct - uint2 width, uint2 height, short2 NWcell, short2 SEcell, float minHeight, float maxHeight, float initialPitch
                    case "ONAM": break;//unknown - map markers - float scale, float3 cell offset
                    case "NAMA": DistantLODMultiplier = field.GetFloat(); break;//unknown - float - distant LOD multiplier
                    case "NAM0": GridMin = field.GetStruct<Vector2>(); break;//unknown - int2 - Coordinates for the bottom left corner of the worldspace (assumed from Oblivion)
                    case "NAM9": GridMax = field.GetStruct<Vector2>(); break;//unknown - int2 - Coordinates for the top right corner of the worldspace (assumed from Oblivion)
                    case "ZNAM": MusicRecord = file.GetRecord(field.GetUint()); break;//music - MUSC formID
                    case "TNAM": HDLODDiffuse = field.GetZString(); break;//HD LOD Diffuse - zstring - The name of a texture file.
                    case "UNAM": HDLODNormal = field.GetZString(); break;//HD LOD Normal - zstring - The name of the normals file matching the TNAM.
                    case "OFST": break;//unknown - large struct (tamriel = 45600) offset? apparently, contains absolute file offsets to cells, for debugging purposes.
                    case "XLCN": ExitLocationRecord = file.GetRecord(field.GetUint()); break;//exit location - LCTN formID
                    case "MHDT": break;//unknown - ?
                    case "WNAM": ParentWorldSpaceRecord = file.GetRecord(field.GetUint()); break;//Parent worldspace - formID
                    case "XXXX": break;
                    case "WCTR": CenterCell = field.GetStruct<MapShort2>(); break;//center cell - short2
                    case "LTMP": InteriorLightingRecord = file.GetRecord(field.GetUint()); break;//unknown - LGTM formID - Interior Lighting
                    case "XEZN": EncounterZoneRecord = file.GetRecord(field.GetUint()); break;//unknown - ECZN formID - Encounter Zone
                    default:
                        break;
                }
            }


            Core.Engine.Console.Write("FO4Map", "Loading " + EditorID + "...");


            foreach (var group in wrld.Groups)//should only be one group here
            {
                var records = group.GetLoadedRecords();//should be a single CELL record, maybe the default starting cell for the world
                foreach (var record in records)
                {
                    switch (record.TypeStr)
                    {
                        case "CELL":
                            Cells.Add(new FO4Cell(this, record));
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
                        case FO4GroupType.Cell:
                            break;
                        case FO4GroupType.ExteriorCell:
                            ExteriorCells.Add(new FO4ExteriorCell(this, group2));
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
            if (fgmin != new Vector2(cmin.X, cmin.Y)) { }
            if (fgmax != new Vector2(cmax.X + 1, cmax.Y + 1)) { }//not always the same here, but close


            if (fman.EntryDict.TryGetValue($"lodsettings\\{(EditorID?.ToLowerInvariant() ?? "")}.lod", out var lodfileentry))
            {
                var lodfiledata = fman.EnsureFileData(lodfileentry as GameArchiveFileInfo, null);
                if ((lodfiledata != null) && (lodfiledata.Length == 16))
                {
                    LODFile = BufferUtil.ReadStruct<LODFileStruct>(lodfiledata, 0);
                    var minx = (int)LODFile.MinX;
                    var miny = (int)LODFile.MinY;
                    var size = (int)LODFile.GridSize;
                    var mints = (int)LODFile.MinTileSize;
                    var maxts = (int)LODFile.MaxTileSize;
                    Grid = new FO4Grid(this, minx, miny, size, mints, maxts);
                }
                else
                { }
            }
            else
            { }
            if (Grid == null)
            {

            }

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
            CantFastTravelFrom = 0x2,
            Unknown = 0x4,
            NoLODWater = 0x8,
            NoLandscape = 0x10,
            NoSky = 0x20,
            FixedDimensions = 0x40,
            NoGrass = 0x80,
        }
        [Flags] public enum WorldSpaceUseFlags : ushort
        {
            UseLandData_DNAM = 0x1,
            UseLODData_NAM3_NAM4 = 0x2,
            UseMapData_MNAM_MODL = 0x4,
            UseWaterData_NAM2 = 0x8,
            Unknown = 0x10,
            UseClimateData_CNAM = 0x20,
            UseSkyCell = 0x40,
        }
        public struct MapSizeStruct //length 28
        {
            public int Width;
            public int Height;
            public MapShort2 NWCell;
            public MapShort2 SECell;
            public float MinHeight;
            public float MaxHeight;
            public float InitialPitch;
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
        public class WorldRNAM
        {
            public MapShort2 Cell;
            public uint Count;
            public WorldRNAMItem[] Items;

            public WorldRNAM(FO4File file, FO4Field f)
            {
                Cell = f.GetStruct<MapShort2>(0);
                Count = f.GetUint(4);
                if (Count == 0)
                { }
                Items = new WorldRNAMItem[Count];
                for (int i = 0; i < Count; i++)
                {
                    Items[i].Record = file.GetRecord(f.GetUint(8 + i * 8));
                    Items[i].Cell = f.GetStruct<MapShort2>(12 + i * 8);
                }
                var end = 8 + Count * 8;
                if (end != f.Data.Length)
                { }
            }

            public override string ToString()
            {
                return $"[{Cell}] : {Count} items";
            }
        }
        public struct WorldRNAMItem
        {
            public FO4Record Record;
            public MapShort2 Cell;

            public override string ToString()
            {
                return $"[{Cell}] : {Record?.ToString() ?? ""}";
            }
        }
        public struct LODFileStruct
        {
            public short MinX;
            public short MinY;
            public uint GridSize;
            public uint MinTileSize;
            public uint MaxTileSize;
        }
    }


    public class FO4Grid
    {
        public FO4WorldSpace WorldSpace;
        public Vector2I Corner;
        public int Size;
        public int MinTileSize;
        public int MaxTileSize;
        public int TileStride;
        public int TileCount;
        public FO4GridTile[] Tiles;

        public FO4Grid(FO4WorldSpace worldSpace, int minx, int miny, int size, int minTileSize, int maxTileSize)
        {
            WorldSpace = worldSpace;
            Corner = new Vector2I(minx, miny);
            Size = size;
            MinTileSize = minTileSize;
            MaxTileSize = maxTileSize;
            TileStride = size / Math.Max(MaxTileSize, 1);
            TileCount = TileStride * TileStride;
            Tiles = new FO4GridTile[TileCount];
            for (int i = 0; i < Tiles.Length; i++)
            {
                int x = MaxTileSize * (i % TileStride);
                int y = MaxTileSize * (i / TileStride);
                Tiles[i] = new FO4GridTile(this, Corner + new Vector2I(x, y), MaxTileSize, MinTileSize);
            }
        }
    }
    public class FO4GridTile : Entity
    {
        public FO4Grid Owner;
        public Vector2I Pos;
        public int Size;
        public FO4GridTile[] Children;
        public FO4Cell[] Cells;
        public string LODString => $"{Size}.{Pos.X}.{Pos.Y}";
        public GameArchiveEntry LODTerrainEntry;
        public GameArchiveEntry LODObjectsEntry;
        public GameArchiveEntry LODTreesEntry;
        public FO4GridObjects LODObjectsEntity;
        public FO4GridTrees LODTreesEntity;


        public FO4GridTile(FO4Grid owner, Vector2I pos, int size, int minSize)
        {
            Owner = owner;
            Pos = pos;
            Size = size;

            var fman = owner.WorldSpace.FileManager;
            var wrld = owner.WorldSpace.EditorID?.ToLowerInvariant() ?? "";
            var name = $"{wrld}.{LODString}";
            var path = $"meshes\\terrain\\{wrld}\\";
            var lodter = $"{path}{name}.btr";
            var lodobj = $"{path}objects\\{name}.bto";
            var lodtre = $"{path}trees\\{name}.btt";
            var haslodter = fman.EntryDict.TryGetValue(lodter, out LODTerrainEntry);
            var haslodobj = fman.EntryDict.TryGetValue(lodobj, out LODObjectsEntry);
            var haslodtre = fman.EntryDict.TryGetValue(lodtre, out LODTreesEntry);

            if ((size > minSize) && (haslodter || haslodobj || haslodtre))
            {
                var csize = size / 2;
                Children = new FO4GridTile[4];
                for (int i = 0; i < 4; i++)
                {
                    int x = csize * (i % 2);
                    int y = csize * (i / 2);
                    Children[i] = new FO4GridTile(owner, pos + new Vector2I(x, y), csize, minSize);
                    Children[i].SetLodParent(this);
                }
            }

            var meterspercell = FO4Game.MetersPerUnit * 4096.0f;
            Scale = new Vector3(FO4Game.MetersPerUnit * Size);
            Position = new Vector3(pos.X, pos.Y, 0) * meterspercell;
            BoundingBox.Minimum = Position;
            BoundingBox.Maximum = Position + new Vector3(Size * meterspercell);
            BoundingSphere.Center = (BoundingBox.Minimum + BoundingBox.Maximum) * 0.5f;
            BoundingSphere.Radius = Size * meterspercell;
            UpdateWorldTransform();

            if (LODObjectsEntry != null)
            {
                LODObjectsEntity = new FO4GridObjects();
                LODObjectsEntity.Entry = LODObjectsEntry;
                LODObjectsEntity.Scale = Scale;
                LODObjectsEntity.Position = Position;
                LODObjectsEntity.BoundingBox = BoundingBox;
                LODObjectsEntity.BoundingSphere = BoundingSphere;
                LODObjectsEntity.UpdateWorldTransform();
            }

            if (LODTreesEntry != null)
            {
                ////TODO: LOD Trees!
                //LODTreesEntity = new FO4GridTrees(this, LODTreesEntry);
            }



            if (size <= minSize)
            {
                var ncells = size * size;
                var cells = new FO4Cell[ncells];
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
            }

        }

        private void SetLodParent(FO4GridTile t)
        {
            LodParent = t;
            if (LODObjectsEntity != null)
            {
                LODObjectsEntity.LodParent = this;
            }
        }


        public override string ToString()
        {
            var tstr = (LODTerrainEntry != null) ? (" : " + LODTerrainEntry.Name) : "";
            var ostr = (LODObjectsEntry != null) ? (" : " + LODObjectsEntry.Name) : "";
            var rstr = (LODTreesEntry != null) ? (" : " + LODTreesEntry.Name) : "";
            return LODString + tstr + ostr + rstr;
        }
    }
    public class FO4GridObjects : Entity
    {
        public GameArchiveEntry Entry;

    }

    public class FO4GridTrees
    {
        public FO4GridTile Tile;
        public GameArchiveEntry Entry;
        public FO4GridTreesGroup[] TreeGroups;

        public FO4GridTrees(FO4GridTile tile, GameArchiveEntry entry)
        {
            Tile = tile;
            Entry = entry;


            var fman = tile.Owner.WorldSpace.FileManager;
            var data = fman.EnsureFileData(entry as GameArchiveFileInfo, null);

            if (data == null)
            { return; }


            using (var ms = new MemoryStream(data))
            {
                using (var r = new DataReader(ms))
                {
                    var count = r.ReadUInt32();
                    TreeGroups = new FO4GridTreesGroup[count];
                    for (int i = 0; i < count; i++)
                    {
                        TreeGroups[i] = new FO4GridTreesGroup(r);
                    }
                    if (ms.Position != ms.Length)
                    { }
                    if (count > 8)
                    { }
                }
            }


        }



    }
    public class FO4GridTreesGroup
    {
        public uint Unknown1;
        public uint Count;
        public FO4GridTree[] Trees;

        public FO4GridTreesGroup(DataReader r)
        {
            Unknown1 = r.ReadUInt32();
            Count = r.ReadUInt32();
            Trees = r.ReadStructs<FO4GridTree>((int)Count);
        }

        public override string ToString()
        {
            return $"{Unknown1} : {Count} Trees";
        }
    }
    public struct FO4GridTree
    {
        public Vector3 Position;
        public float Unknown2;
        public float Unknown3;
        public uint FormID;
        public uint GroupIndex;//or quadrant?
        public float Unknown6;

        public override string ToString()
        {
            return $"{FormID} : {GroupIndex} : {Position} : {Unknown2} : {Unknown3} : {Unknown6}";
        }
    }


    public class FO4Cell
    {
        public FO4WorldSpace WorldSpace;
        public FO4Record Record;
        public string EditorID;
        public string FullName;
        public CellFlags Flags;
        public CellLocation Location;
        public FO4Record LocationRecord;
        public FO4Record[] CellRecords;
        public FO4Record[] PersistentRecords;
        public FO4Record[] TemporaryRecords;
        public FO4Land Land;
        public FO4GridTile GridTile;
        public List<FO4Refr> References;

        public FO4Cell(FO4WorldSpace ws, FO4Record record)
        {
            WorldSpace = ws;
            Record = record;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "FULL": FullName = ws.File.GetString(field.GetUint()); break;
                    case "DATA": Flags = (CellFlags)field.GetUshort(); break;
                    case "XCLC": Location = field.GetStruct<CellLocation>(); break;
                    case "XLCN": LocationRecord = ws.File.GetRecord(field.GetUint()); break;
                    case "XCLR": break;//formid[] - regions containing this cell?
                    case "LTMP": break;//formid - lighting template
                    case "XCLW": break;//float - non-ocean water height
                    case "XCWT": break;//formid - water ref?
                    case "XCAS": break;//formid - acoustic space
                    case "XCMO": break;//formid - music type
                    case "XCIM": break;//formid - image space
                    case "XEZN": break;//formid - encounter zone
                    case "XWCU": break;//float4[] - water current
                    case "XNAM": break;//1b
                    case "LNAM": break;//4b
                    case "TVDT": break;//684b?
                    case "MHDT": break;//1028b?
                    case "XWCN": break;//uint - ? val 4
                    case "XWCS": break;//uint - ? val 3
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
                        case FO4GroupType.Cell:
                            CellRecords = group.GetLoadedRecords();
                            if ((CellRecords != null) && (CellRecords.Length > 0))
                            { }
                            break;
                        case FO4GroupType.CellPersistent:
                            PersistentRecords = group.GetLoadedRecords();
                            AddCellRecords(PersistentRecords);
                            break;
                        case FO4GroupType.CellTemporary:
                            TemporaryRecords = group.GetLoadedRecords();
                            AddCellRecords(TemporaryRecords);
                            break;
                        default:
                            break;
                    }
                }
            }



        }


        private void AddCellRecords(FO4Record[] cellrecs)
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
                            Land = new FO4Land(WorldSpace, cellrec, Location.X, Location.Y, Location.Flags); 
                            break;
                        case "REFR":
                            if (References == null) References = new List<FO4Refr>();
                            var refr = new FO4Refr(WorldSpace, cellrec);
                            References.Add(refr);
                            break;
                        case "ACHR": break;
                        case "PHZD": break;
                        case "PGRE": break;
                        case "NAVM": break;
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
            if ((Flags & CellFlags.Interior) != 0)
            {
                return namstr;
            }
            else
            {
                var ns = string.IsNullOrEmpty(namstr) ? "" : " : " + namstr;
                return $"[{Location.X}, {Location.Y}]{ns}";
            }
        }


        [Flags] public enum CellFlags : ushort
        {
            Interior = 0x1,
            HasWater = 0x2,
            CanFastTravel = 0x4,
            NoLODWater = 0x8,
            Unknown = 0x10,
            PublicArea = 0x20,
            HandEdited = 0x40,
            ShowSky = 0x80,
            UseSkyLighting = 0x100,
        }
        public struct CellLocation
        {
            public int X;
            public int Y;
            public uint Flags;//1: hide land q1, 2: hide land q2, 4: hide land q3, 8: hide land q4
        }

    }

    public class FO4ExteriorCell
    {
        public FO4WorldSpace WorldSpace;
        public FO4Group Group;
        public string Label;
        public List<FO4ExteriorCellSub> Subs = new List<FO4ExteriorCellSub>();

        public FO4ExteriorCell(FO4WorldSpace ws, FO4Group group)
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
                        case FO4GroupType.ExteriorCellSub:
                            Subs.Add(new FO4ExteriorCellSub(ws, group2));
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
    public class FO4ExteriorCellSub
    {
        public FO4WorldSpace WorldSpace;
        public FO4Group Group;
        public string Label;
        public List<FO4Cell> Cells = new List<FO4Cell>();


        public FO4ExteriorCellSub(FO4WorldSpace ws, FO4Group group)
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
                        Cells.Add(new FO4Cell(ws, record));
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
                        case FO4GroupType.Cell: break;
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




    public class FO4Land : Entity
    {
        public FO4WorldSpace WorldSpace;
        public FO4Record Record;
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
        public List<GrassLayer> GrassLayers;
        public List<GrassLayer> GrassBatchEntities;

        public new string Name => $"LAND {CellX},{CellY}";

        public FO4Land(FO4WorldSpace ws, FO4Record record, int cellX, int cellY, uint hideFlags)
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
                    case "MPCD":
                        break;  
                    default:
                        break;
                }
            }

            switch (Unknown1)
            {
                case 0x1F:
                case 0x1D:
                case 0x19:
                case 0x1B:
                case 0x409:
                case 0x40D:
                case 0x40F:
                case 0x41F:
                case 0x40B:
                case 0x41D:
                case 0x1C:
                case 0x1E:
                case 0xC:
                case 0x9:
                case 0x41B:
                    break;
                default:
                    break;
            }


            UnpackVertexHeights();
            AssemblePiece();
            AssembleGrass();


            Position = new Vector3(cellX * 4096, cellY * 4096, HeightBase) * FO4Game.MetersPerUnit;
            Scale = Vector3.One;// new Vector3(FO4Game.MetersPerUnit);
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
            var bmin = new Vector3(0, 0, HeightMin - HeightBase) * FO4Game.MetersPerUnit;
            var bmax = new Vector3(gridsiz, gridsiz, HeightMax - HeightBase) * FO4Game.MetersPerUnit;
            var bb = new BoundingBox(bmin, bmax);
            var bs = new BoundingSphere((bmin + bmax) * 0.5f, (bmax - bmin).Length() * 0.5f);


            var meshes = new List<Mesh>();
            for (int qi = 0; qi < 4; qi++)
            {
                if (((HideFlags >> qi) & 1) == 1) continue;

                var m = new FO4LandMesh();
                meshes.Add(m);

                if (BaseTextures != null)
                {
                    foreach (var tex in BaseTextures)
                    {
                        if (tex.Data.Quadrant != qi) continue;
                        m.BaseTextureD = tex.TexRecTX00;
                        m.BaseTextureN = tex.TexRecTX01;
                        break;
                    }
                }
                if (string.IsNullOrEmpty(m.BaseTextureD)) m.BaseTextureD = "textures\\landscape\\dirt02.dds";
                if (string.IsNullOrEmpty(m.BaseTextureN)) m.BaseTextureN = "textures\\landscape\\dirt02_n.dds";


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
                    var p = new Vector3(cellsiz * ix, cellsiz * iy, h) * FO4Game.MetersPerUnit;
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
                if (AdditionalTextures != null)
                {
                    foreach (var additionalTexture in AdditionalTextures)
                    {
                        var txData = additionalTexture.TxData;
                        if (txData.Items == null) continue;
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
                        m.LayerTexturesD[l] = additionalTexture.TexRecTX00;
                        m.LayerTexturesN[l] = additionalTexture.TexRecTX01;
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
                var df = m.Shader as BlendShader;
                m.ShaderInputs = df.MeshVars.GetDataBag();
                m.ShaderInputs.SetFloat4(0x7CB163F5, new Vector4(1.5f));//"BumpScales"
                m.ShaderInputs.SetFloat4(0xAD966CCC, new Vector4(1, 1, 0, 0));//"UVScaleOffset"
                m.ShaderInputs.SetFloat4(0x640811D6, Vector4.One);//"UVIndices"
                m.ShaderInputs.SetFloat4(0x401BDDBB, Vector4.One);//"UVLookupIndex"
                m.ShaderInputs.SetFloat4(0xA83AA336, Vector4.One);//"LODColourLevels"
                m.ShaderInputs.SetUInt32(0x9B920BD, 50);//"BlendMode" - skyrimSE mode








            }


            var collider = new Collider(ColliderType.None);
            var colliders = new Collider[meshes.Count];
            var parmtex = Texture.CreateOnePx(new Colour(0.1f, 0.0f, 1.0f, 1.0f));
            var colourtex = Texture.CreateOnePx(new Colour(0.8f, 0.8f, 0.8f, 1.0f));
            for (int i = 0; i < meshes.Count; i++)
            {
                var c = new Collider(ColliderType.Mesh);
                var m = meshes[i].Clone();
                m.SetDefaultShader();
                m.SetDefaultTextures(colourtex, null, parmtex);
                m.ShaderInputs = null;
                c.PartMesh = m;
                c.UpdateBounds();
                colliders[i] = c;
            }
            collider.PartChildren = colliders;
            collider.UpdateBounds();


            var model = new Model() { Meshes = meshes.ToArray() };
            var pclod = new PieceLod() { LodDist = 1000000.0f, Models = new[] { model } };
            var piece = new Piece() { Lods = new[] { pclod } };
            piece.BoundingBox = bb;
            piece.BoundingSphere = bs;
            piece.UpdateAllModels();
            piece.Collider = collider;
            Piece = piece;


        }
        private void AssembleGrass()
        {
            if (BaseTextures != null)
            {
                foreach (var layer in BaseTextures)
                {
                    if (layer.GrassLayers == null) continue;
                    foreach (var batch in layer.GrassLayers)
                    {
                        if (GrassLayers == null) GrassLayers = new List<GrassLayer>();
                        GrassLayers.Add(batch);
                    }
                }
            }
            if (AdditionalTextures != null)
            {
                foreach (var layer in AdditionalTextures)
                {
                    if (layer.GrassLayers == null) continue;
                    foreach (var batch in layer.GrassLayers)
                    {
                        if (GrassLayers == null) GrassLayers = new List<GrassLayer>();
                        GrassLayers.Add(batch);
                    }
                }
            }
            if (GrassLayers == null) return;


            var grassdict = new Dictionary<FO4Record, List<GrassLayer>>();
            foreach (var layer in GrassLayers)
            {
                var txlayer = layer.Layer;
                if (txlayer?.TxData?.Items == null) continue;
                var record = layer.Record;
                if (grassdict.TryGetValue(record, out var list) == false)
                {
                    list = new List<GrassLayer>();
                    grassdict[record] = list;
                }
                list.Add(layer);
            }


            var orientToTerrain = 1.0f;

            var gridsiz = 4096.0f;
            var cellsiz = 128.0f;
            var bbmin = new Vector3(0, 0, HeightMin - HeightBase);
            var bbmax = new Vector3(gridsiz, gridsiz, HeightMax - HeightBase);
            var bbsiz = bbmax - bbmin;
            var bbpos = new Vector3(CellX * 4096, CellY * 4096, HeightBase);
            var bipos = new Vector3(CellX * 4096, CellY * 4096, HeightMin);
            var bb = new BoundingBox(bbmin, bbmax);
            var bs = new BoundingSphere((bbmin + bbmax) * 0.5f, bbsiz.Length() * 0.5f);
            var mpu = FO4Game.MetersPerUnit;
            var seed = 236184211u;
            foreach (var kvp in grassdict)
            {
                var idcnt = 0;
                var ilist = new List<EntityBatchInstance2>();
                var inst = new EntityBatchInstance2();
                GrassLayer uselayer = null;
                foreach (var glayer in kvp.Value)
                {
                    var txlayer = glayer.Layer;
                    if (txlayer?.TxData?.Items == null) continue;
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
                    foreach (var area in txlayer.TxData.Items)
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
                                if (rndp <= dens)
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
        private void AddVertexTxData(FO4Field field)
        {
            if (VertexTxDatas == null) VertexTxDatas = new List<VertexTxData>();
            VertexTxDatas.Add(new VertexTxData(field));
            if (AdditionalTextures != null)
            {
                if (AdditionalTextures.Count == VertexTxDatas.Count)
                {
                    var n = VertexTxDatas.Count - 1;
                    AdditionalTextures[n].TxData = VertexTxDatas[n];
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
            public FO4Record Record;
            public string EditorID;
            public FO4Record TextureRecord;
            public FO4Record MaterialRecord;
            public List<GrassLayer> GrassLayers;
            public byte HavokFriction;
            public byte HavokRestitution;
            public byte TextureSpecular;

            public string TexRecEditorID;
            public string TexRecTX00;
            public string TexRecTX01;
            public ushort TexRecFlags;

            public VertexTxData TxData;


            public TextureLayer(FO4WorldSpace ws, TextureLayerData data)
            {
                Data = data;
                Record = ws.File.GetRecord(Data.FormID);

                if (Record?.Fields != null)
                {
                    foreach (var field in Record.Fields)
                    {
                        switch (field.TypeStr)
                        {
                            case "EDID": EditorID = field.GetZString(); break;
                            case "TNAM": TextureRecord = ws.File.GetRecord(field.GetUint()); break;
                            case "MNAM": MaterialRecord = ws.File.GetRecord(field.GetUint()); break;
                            case "HNAM": HavokFriction = field.GetByte(0); HavokRestitution = field.GetByte(1); break;
                            case "SNAM": TextureSpecular = field.GetByte(0); break;
                            case "GNAM": AddGrassLayer(ws.File.GetRecord(field.GetUint())); break;
                            default:
                                break;
                        }
                    }
                    if (Record.Flags != 0)
                    { }
                }

                if (TextureRecord?.Fields != null)
                {
                    foreach (var field in TextureRecord.Fields)
                    {
                        switch (field.TypeStr)
                        {
                            case "EDID": TexRecEditorID = field.GetZString(); break;
                            case "OBND": break;
                            case "TX00": TexRecTX00 = field.GetZString(); break;
                            case "TX01": TexRecTX01 = field.GetZString(); break;
                            case "DNAM": TexRecFlags = field.GetUshort(); break;
                            case "TX07":
                            case "MNAM":
                                break;
                            default:
                                break;
                        }
                    }
                    if (TexRecFlags != 0)
                    { }
                    if (TextureRecord.Flags != 0)
                    { }
                }

                if (MaterialRecord?.Fields != null)
                {

                }

            }

            private void AddGrassLayer(FO4Record record)
            {
                if (record == null) return;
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
            public FO4Field Field;
            public VertexTxDataItem[] Items;

            public VertexTxData(FO4Field field)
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

        public class GrassLayer : FO4StaticObject
        {
            public TextureLayer Layer;
            public GrassLayerData Data;

            public GrassLayer(TextureLayer layer, FO4Record record) : base(null, record)
            {
                Layer = layer;

                if (record?.Fields != null)
                {
                    foreach (var field in record.Fields)
                    {
                        switch (field.TypeStr)
                        {
                            case "EDID": break;
                            case "OBND": break;
                            case "MODL": break;
                            case "MODT": break;
                            case "DATA": Data = field.GetStruct<GrassLayerData>(); break;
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
    public class FO4LandMesh : Mesh
    {
        public string BaseTextureD;
        public string BaseTextureN;
        public string[] LayerTexturesD = new string[6];
        public string[] LayerTexturesN = new string[6];
    }


    [TC(typeof(EXP))] public class FO4Refr
    {
        public FO4WorldSpace WorldSpace { get; set; }
        public FO4Record Record { get; set; }
        public FO4RecordFlags RecordFlags { get; set; }
        public string EditorID { get; set; }
        public FO4Record BasicObject { get; set; }
        public FO4StaticObject StaticObject { get; set; }
        public Vector3 ModelBounds;
        public PrimitiveStruct Primitive;
        public PortalDestinationStruct PortalDestination;
        public ReferenceMarkerStruct ReferenceMarker;
        public float Radius;
        public float Scale;
        public LocationStruct LocationData { get; set; }

        public bool IsQuestPersistentItem;

        public FO4Refr(FO4WorldSpace ws, FO4Record record)
        {
            WorldSpace = ws;
            Record = record;

            RecordFlags = record.Flags;
            IsQuestPersistentItem = (RecordFlags & (FO4RecordFlags)0x400) != 0;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "VMAD": break; //script info
                    case "NAME": BasicObject = ws.File.GetRecord(field.GetUint()); break;
                    case "XMBO": ModelBounds = field.GetStruct<Vector3>(); break;
                    case "XPRM": Primitive = field.GetStruct<PrimitiveStruct>(); break;
                    case "XPOD": PortalDestination = field.GetStruct<PortalDestinationStruct>(); break;
                    case "XRMR": ReferenceMarker = field.GetStruct<ReferenceMarkerStruct>(); break;
                    case "LNAM": break;//formid lighting template
                    case "INAM": break;//formid image space
                    case "SCHR": break;//old script
                    case "XLRM": break;//formid location room marker
                    case "XRGD": break;//ragdoll data
                    case "XRDS": Radius = field.GetFloat(); break;//radius
                    case "XEMI": break;//formid emitted light
                    case "XLIG": break;//light data
                    case "XESP": break;//struct enable parent
                    case "XALP": break;//byte[2] alpha cutoff
                    case "XNDP": break;//struct door pivot?
                    case "XTEL": break;//struct door teleport
                    case "XSCL": Scale = field.GetFloat(); break;//scale
                    case "XAPD": break;//parent activation flag
                    case "XAPR": break;//activation parent
                    case "XLIB": break;//formid leveled item base
                    case "XLKR": break;//struct linked ref
                    case "XLOC": break;//lock information
                    case "XLRT": break;//formid location ref type
                    case "XOWN": break;//formid owner
                    case "XCNT": break;//item count if more than 1
                    case "XCVL": break;//float3 water current linear vel
                    case "XCVR": break;//float3 water current rotational vel
                    case "XCZA": break;//?
                    case "XCZC": break;//?
                    case "XEZN": break;//formid encounter zone
                    case "XFVC": break;//float favor cost
                    case "FNAM": break;//byte marker flags
                    case "FULL": break;//lstring name of the marker
                    case "TNAM": break;//ushort marker type
                    case "XHTW": break;//float head tracking weight
                    case "XIS2": break;//?
                    case "XLCM": break;//uint? type? 0,2 or 3
                    case "XMBR": break;//formid MultiBound reference
                    case "XOCP": break;//?
                    case "XPWR": break;//formid reflected by
                    case "XTRI": break;//uint collision layer
                    case "ONAM": break;//?
                    case "XACT": break;//?uint 0x0d
                    case "XATR": break;//formid attach ref
                    case "XWCN": break;//uint size of XWCU/16
                    case "XWCU": break;//float4[] water currents
                    case "XLRL": break;//formid LCTN
                    case "DATA": LocationData = field.GetStruct<LocationStruct>(); break;//float3[2] locational data (pos,rot)
                    case "XPRD": break;//float patrol data idle time
                    case "XPPA": break;//marker
                    case "PDTO": break;//struct patrol data topic
                    //case "INAM": break;//formid? idle name?
                    case "XMRK": break;//? marker?
                    case "XTNM": break;//?
                    case "XLCN": break;//formid? location? 
                    case "SCTX": break;//? 0b
                    case "XMBP": break;//? 0b
                    case "XLYR": break;
                    case "XMSP": break;
                    case "XRNK": break;
                    case "XBSD": break;
                    case "XRFG": break;
                    case "XPLK": break;
                    case "XPDD": break;
                    case "XATP": break;
                    case "XRDO": break;
                    case "XLKT": break;
                    case "XWPG": break;
                    case "XWPN": break;
                    case "XAMC": break;
                    case "XSPC": break;
                    case "MNAM":
                    {
                        var value = field.GetZString(0);
                        break;
                    }
                    default:
                        break;
                }
            }

            if (BasicObject != null)
            {
                switch (BasicObject.TypeStr)
                {
                    case "STAT": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "MSTT": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "TREE": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "FLOR": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "DOOR": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "CONT": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "FURN": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "ALCH": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "AMMO": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "WEAP": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "APPA": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "SCRL": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "BOOK": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "INGR": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "LIGH": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "ARMO": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "SLGM": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "KEYM": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "MISC": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "SCOL": StaticObject = new FO4StaticObject(this, BasicObject); break;
                    case "ACTI": break;
                    case "SOUN": break;
                    case "TXST": break;
                    case "IDLM": break;
                    case "ASPC": break;
                    case "TACT": break;
                    case "BNDS": break;
                    case "TERM": break;
                    case "NOTE": break;
                    default:
                        break;
                }
            }

        }

        public override string ToString()
        {
            return EditorID ?? Record?.ToString() ?? base.ToString();
        }


        [TC(typeof(EXP))] public struct PrimitiveStruct
        {
            public Vector3 Extents;
            public Vector3 Colour;
            public float Unknown1;
            public uint Unknown2;//1 - Box, 2 - Sphere, 3 - Portal Box, 4 - Unknown
        }
        [TC(typeof(EXP))] public struct PortalDestinationStruct
        {
            public uint OriginFormID;
            public uint DestinationFormID;
        }
        [TC(typeof(EXP))] public struct ReferenceMarkerStruct
        {
            public byte XLRMCount;
            public byte Flags;
            public byte Unknown1;
            public byte Unknown2;
        }
        [TC(typeof(EXP))] public struct LocationStruct
        {
            public Vector3 Position { get; set; }
            public Vector3 Rotation { get; set; }
        }

    }

    public class FO4StaticObject : Entity
    {
        public FO4Refr Refr { get; set; }
        public FO4Record Record { get; set; }
        public FO4RecordFlags RecordFlags;
        public string EditorID { get; set; }
        public ObjectBound Bounds;
        public string Model { get; set; }
        public string ModelLOD0 { get; set; }
        public string ModelLOD1 { get; set; }
        public string ModelLOD2 { get; set; }
        public string ModelLOD3 { get; set; }
        public AlternateTexture[] AlternateTextures { get; set; }

        public string DiffModel { get; set; }
        public string FilterString { get; set; }

        public bool IsMarker;

        public new string Name => EditorID ?? "";
        public string ModelName => Model ?? "";

        public FO4StaticObject(FO4Refr refr, FO4Record record)
        {
            Refr = refr;
            Record = record;
            RecordFlags = record.Flags;

            IsMarker = (RecordFlags & (FO4RecordFlags)0x800000) != 0;

            foreach (var field in record.Fields)
            {
                switch (field.TypeStr)
                {
                    case "EDID": EditorID = field.GetZString(); break;
                    case "OBND": Bounds = field.GetStruct<ObjectBound>(); break;
                    case "MODL": Model = field.GetZString(); break;//ztring model filename
                    case "MODT":
                        if (record.VersionInternal >= 40)
                        { }
                        else if (record.VersionInternal >= 38)
                        { }
                        else
                        { }
                        break;
                    case "MODS":
                        var unknown = field.GetUint(0);
                        break;
                    case "DNAM": break;//8b struct - float maxAngle(30-120), formid directionalMaterial
                    case "MNAM": //1040b LOD models, 4x null-terminated strings at offsets 260*i
                        if (field.Data.Length == 1040)
                        { 
                            ModelLOD0 = field.GetZString(0);
                            ModelLOD1 = field.GetZString(260);
                            ModelLOD2 = field.GetZString(520);
                            ModelLOD3 = field.GetZString(780);
                        }
                        else
                        { }
                        break;
                    case "DMDL": DiffModel = field.GetZString(0); break;
                    case "FLTR": FilterString = field.GetZString(0); break;
                    case "DSTA":
                    {
                        var value = field.GetZString(0);
                        if (value != "stage2")
                        { }
                        break;
                    }
                    case "XMRK":
                    {
                        var value = field.GetZString(0);
                        break;
                    }
                    case "MOD2":
                    {
                        var value = field.GetZString(0);
                        break;
                    }
                    case "MOD4":
                    {
                        var value = field.GetZString(0);
                        break;
                    }
                    case "NAM1":
                    {
                        var value = field.GetZString(0);
                        break;
                    }
                    case "NAM2":
                    case "DESC":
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
                    case "KSIZ":
                    case "KWDA":
                    case "PTRN":
                    case "WBDT":
                    case "PRPS":
                    case "TNAM":
                    case "ENAM":
                    case "NAM0":
                    case "FNPR":
                    case "DEST":
                    case "DSTD":
                    case "DSTF":
                    case "DMDT":
                    case "ONAM":
                    case "DMDS":
                    case "MODC":
                    case "CVPA":
                    case "YNAM":
                    case "ZNAM":
                    case "ETYP":
                    case "BAMT":
                    case "INRD":
                    case "APPR":
                    case "OBTE":
                    case "OBTF":
                    case "OBTS":
                    case "STOP":
                    case "MO4T":
                    case "CRDT":
                    case "INAM":
                    case "MASE":
                    case "CDIX":
                    case "ENIT":
                    case "EFIT":
                    case "CTDA":
                    case "EFID":
                    case "NVNM":
                    case "NTRM":
                    case "BIDS":
                    case "MO2T":
                    case "BOD2":
                    case "INDX":
                    case "EITM":
                    case "CUSD":
                    case "FIMD":
                    case "ATTX":
                    case "MO2S":
                    case "LNAM":
                    case "WZMD":
                    case "FTYP":
                    case "WAMD":
                    case "WGDR":
                    case "DAMA":
                        break;
                    default:
                        break;
                }
            }


            if (refr != null)
            {
                var rot = refr.LocationData.Rotation;
                var pos = refr.LocationData.Position;
                Position = pos * FO4Game.MetersPerUnit;
                Orientation = EulerToQuat(rot);
                Scale = new Vector3(FO4Game.MetersPerUnit * ((refr.Scale == 0) ? 1.0f : refr.Scale));
            }

            var bbox = Bounds.BoundingBox;
            var bsph = new BoundingSphere(Vector3.Zero, (bbox.Maximum - bbox.Minimum).Length() * 0.5f);

            UpdateBounds(ref bsph, ref bbox);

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



        public struct ObjectBound
        {
            public short MinX;
            public short MinY;
            public short MinZ;
            public short MaxX;
            public short MaxY;
            public short MaxZ;

            public BoundingBox BoundingBox
            {
                get
                {
                    // #TODOFO4: hacky performance trick.
                    const float mod = 0.75f;
                    return new BoundingBox(new Vector3(MinX * mod, MinY * mod, MinZ * mod), new Vector3(MaxX * mod, MaxY * mod, MaxZ * mod));
                }
            }

            public override string ToString()
            {
                return BoundingBox.ToString();
            }
        }
        public struct AlternateTexture
        {
            public string Name;
            public uint TextureID;//formid
            public uint Index3D;//3D index

            public override string ToString()
            {
                return $"{Name} : {TextureID} : {Index3D}";
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }



    public class FO4MapAsset : Asset
    {
        public FO4Map Map;
        public GameArchiveEntry Entry;

        public FO4MapAsset(FO4Map map, GameArchiveEntry e)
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
