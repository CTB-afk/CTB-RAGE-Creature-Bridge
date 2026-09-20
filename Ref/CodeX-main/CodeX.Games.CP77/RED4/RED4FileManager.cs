using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.CP77.W2RC;

namespace CodeX.Games.CP77.RED4
{
    public class RED4FileManager : FileManager
    {
        public override string ArchiveTypeName => "RED4";
        public override string ArchiveExtension => ".archive";

        public string BinFolder => Folder + "\\bin\\x64";

        public Dictionary<FnvHash, RED4FileEntry> RED4Entries { get; set; }


        public RED4FileManager(CP77Game game) : base(game)
        {
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".archive", "RED4 Archive", FileTypeIcon.Archive);
            InitFileType(".actionanimdb", "Animation DB", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".acousticdata", "Audio", FileTypeIcon.Audio, FileTypeAction.ViewXml, true);
            InitFileType(".aiarch", "AI Archetype", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".animgraph", "Animation Graph", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".anims", "Animation Data", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".app", "Mesh Appearance", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".archetypes", "Archetypes", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".areas", "Terrain Areas", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".audio_metadata", "Audio Metadata", FileTypeIcon.Audio, FileTypeAction.ViewXml, true);
            InitFileType(".audiovehcurveset", "Audio Vehicle Curves", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".behavior", "Behavior", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".bikecurveset", "Bike Curves", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".bk2", "Bink Video", FileTypeIcon.Movie);
            InitFileType(".bnk", "Bink Video", FileTypeIcon.Movie);
            InitFileType(".camcurveset", "Camera Curves", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".cfoliage", "Foliage", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".charcustpreset", "Character Editor Preset", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".cminimap", "Minimap", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".community", "Quest Community", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".conversations", "Cutscene Conversations", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".cooked_mlsetup", "Multilayer Shader Setup", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".cooked_anims", "Animation Data", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".cookedapp", "Mesh Appearance", FileTypeIcon.Library, FileTypeAction.ViewModels, true);
            InitFileType(".cookedprefab", "Prefab", FileTypeIcon.Library, FileTypeAction.ViewModels, true);
            InitFileType(".credits", "Credits", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".cubemap", "Cubemap", FileTypeIcon.Image, FileTypeAction.ViewTextures, true);//CCubeTexture
            InitFileType(".curveset", "Curves", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".devices", "Devices", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".dtex", "Dtex", FileTypeIcon.File, FileTypeAction.ViewXml, true);//render target def?
            InitFileType(".effect", "Effect", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".ent", "Entity", FileTypeIcon.Process, FileTypeAction.ViewModels, true);
            InitFileType(".env", "Environment", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".envparam", "Environment Param", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".envprobe", "Environment Probe", FileTypeIcon.Image, FileTypeAction.ViewTextures, true);//CReflectionProbeDataResource
            InitFileType(".es", "ES File", FileTypeIcon.File, FileTypeAction.ViewXml, true);
            InitFileType(".facialcustom", "Facial Custom", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".facialsetup", "Facial Setup", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".fb2tl", "FB2TL File", FileTypeIcon.File, FileTypeAction.ViewXml, true);
            InitFileType(".fnt", "Font", FileTypeIcon.TextFile, FileTypeAction.ViewXml, true);
            InitFileType(".folbrush", "Foliage Brush", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".foldest", "Destructible Foliage", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".fp", "FP File", FileTypeIcon.File, FileTypeAction.ViewXml, true);
            InitFileType(".gamedef", "Game Configuration", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true);
            InitFileType(".garmentlayerparams", "Garment Layers", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".genericanimdb", "Animation DB", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".gidata", "GI Data", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".gradient", "Gradient", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".hitrepresentation", "Hit Representation", FileTypeIcon.Collisions, FileTypeAction.ViewXml, true);
            InitFileType(".hp", "Hair Profile", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".ies", "IES File", FileTypeIcon.File, FileTypeAction.ViewXml, true);
            InitFileType(".inkanim", "UI Animation", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".inkatlas", "UI Texture Atlas", FileTypeIcon.ImageFile, FileTypeAction.ViewXml, true);
            InitFileType(".inkcharcustomization", "UI Character File", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkfontfamily", "UI Font", FileTypeIcon.TextFile, FileTypeAction.ViewXml, true);
            InitFileType(".inkfullscreencomposition", "UI Composition", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkgamesettings", "UI Settings", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkhud", "UI HUD", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inklayers", "UI Layers", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkmenu", "UI Menu", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkshapecollection", "UI Shapes", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkstyle", "UI Style", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inktypography", "UI Typography", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".inkwidget", "UI Widget", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".interaction", "Interaction", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".journal", "Quest Journal", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".journaldesc", "Quest Journal", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".json", "JSON File", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".lane_connections", "Lane Connections", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".lane_polygons", "Lane Polygons", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".lane_spots", "Lane Spots", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".lights", "Lights", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".lipmap", "Lip Map", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".location", "Location", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".locopaths", "Loco Paths", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".loot", "Loot", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".mappins", "Map Pins", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".mesh", "Mesh", FileTypeIcon.Piece, FileTypeAction.ViewModels, true);
            InitFileType(".mi", "Material Instance", FileTypeIcon.Library, FileTypeAction.ViewTextures, true);
            InitFileType(".mlmask", "Multilayer Shader Masks", FileTypeIcon.ImageFile, FileTypeAction.ViewTextures, true);//special multilayer textures
            InitFileType(".mlsetup", "Multilayer Shader Setup", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".mltemplate", "Multilayer Shader Template", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".morphtarget", "Blend Shapes/Keys", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".mt", "Material", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".navmesh", "Nav Mesh", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".null_areas", "Null Areas", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".opusinfo", "Audio Info", FileTypeIcon.Audio);
            InitFileType(".opuspak", "Audio Pack", FileTypeIcon.AudioPlayback);
            InitFileType(".particle", "Particles", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".phys", "PhysX Data", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".physicalscene", "PhysX Scene", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".physmatlib", "PhysX Materials", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".poimappins", "Map Pins", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".psrep", "PSREP File", FileTypeIcon.File, FileTypeAction.ViewXml, true);
            InitFileType(".quest", "Quest", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".questphase", "Quest Phase", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".regionset", "Region Set", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".remt", "Material", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".reslist", "Resource List", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".rig", "Skeleton Rigging", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".scene", "Cutscene", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);
            InitFileType(".scenesversions", "Cutscene Versions", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".smartobject", "Smart Object", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".smartobjects", "Smart Objects", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".sp", "Skin Profile", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".spatial_representation", "Spatial Representation", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".streamingblock", "Streaming Block", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".streamingquerydata", "Streaming Query Data", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".streamingsector", "Streaming Sector", FileTypeIcon.Library, FileTypeAction.ViewModels, true);
            InitFileType(".streamingsector_inplace", "Streaming Sector", FileTypeIcon.Library, FileTypeAction.ViewModels, true);
            InitFileType(".streamingworld", "Streaming World", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".terrainsetup", "Terrain Setup", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".texarray", "Texture Array", FileTypeIcon.ImageFile, FileTypeAction.ViewTextures, true);//texture array, CTextureArray
            InitFileType(".traffic_collisions", "Traffic Collisions", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".traffic_persistent", "Persistent Traffic", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".voicetags", "Voice Tags", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".w2mesh", "Mesh", FileTypeIcon.Piece, FileTypeAction.ViewModels, true);
            InitFileType(".w2mi", "Material Instance", FileTypeIcon.Library, FileTypeAction.ViewTextures, true);
            InitFileType(".wem", "Audio", FileTypeIcon.AudioPlayback);
            InitFileType(".workspot", "Work Spot", FileTypeIcon.Library, FileTypeAction.ViewXml, true);
            InitFileType(".xbm", "Texture", FileTypeIcon.Image, FileTypeAction.ViewTextures, true);//texture, CBitmapTexture
            InitFileType(".xcube", "Texture Cube", FileTypeIcon.Image, FileTypeAction.ViewTextures, true);//texture cube, CCubeTexture
            InitFileType("", "File", FileTypeIcon.File, FileTypeAction.ViewModels, true);//extensionless

        }
        public override void InitCreateInfos()
        {
        }

        public override bool Init()
        {
            if (RED4Compression.Init(BinFolder))
            {
                InitStrings();
                InitMetadata();
                //LoadStartupCache();//STARTUP CACHE DISABLED - it doesn't seem to help :(
                return true;
                //if (RED4Crypto.Init(Folder))
                //{
                //    return true;
                //}
            }
            return false;
        }

        private void InitStrings()
        {
            var data = StartupUtil.LoadData("CodeX.Games.CP77.usedhashes.kark");
            var kark = BufferUtil.ReadUint(data, 0);
            var leng = BufferUtil.ReadUint(data, 4);
            var buff = new byte[data.Length - 8];
            Buffer.BlockCopy(data, 8, buff, 0, buff.Length);
            var deco = RED4Compression.DecompressOodle(buff, (int)leng);
            var str = Encoding.ASCII.GetString(deco);
            var sr = new StringReader(str);
            var line = sr.ReadLine();
            while (line != null)
            {
                FnvIndex.Ensure(line.Trim(), "CP77");
                line = sr.ReadLine();
            }
        }
        private void InitMetadata()
        {
            var jsonFile = Folder + "\\tools\\redmod\\metadata.json";
            W2RCSchema.Init(jsonFile);
        }

        public override void InitArchives(string[] files)
        {

            foreach (var path in files)
            {
                var relpath = path.Replace(Folder + "\\", "");
                var filepathl = path.ToLowerInvariant();
                var isFile = File.Exists(path); //could be a folder
                Core.Engine.Console.Write("RED4FileManager", Game.GamePathPrefix + relpath + "...");

                if (isFile)
                {
                    if (IsArchive(filepathl))
                    {
                        var archive = GetArchive(path, relpath);
                        if (archive?.AllEntries == null)
                        {
                            continue;
                        }
                        RootArchives.Add(archive);

                        var queue = new Queue<GameArchive>();
                        queue.Enqueue(archive);
                        while (queue.Count > 0)
                        {
                            var a = queue.Dequeue();
                            if (a.Children != null)
                            {
                                foreach (var ca in a.Children)
                                {
                                    queue.Enqueue(ca);
                                }
                            }
                            AllArchives.Add(a);
                        }

                    }
                }

            }

        }
        public override void InitArchivesComplete()
        {
            RED4Entries = new Dictionary<FnvHash, RED4FileEntry>();
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries != null)
                {
                    ArchiveDict[archive.Path] = archive;
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is GameArchiveFileInfo fe)
                        {
                            EntryDict[fe.Path] = fe;
                        }
                        if (entry is RED4FileEntry rfe)
                        {
                            RED4Entries[rfe.NameHash64] = rfe;//TODO: determine correct load order?
                        }
                    }
                }
            }

            //InitGameFiles();

            if (StartupCacheDirty)
            {
                //SaveStartupCache();//STARTUP CACHE DISABLED - it doesn't seem to help :(
            }



            ////######## TESTING AREA
            //TestW2RC();

        }

        public override void SaveStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.CP77.startup.dat");
            var strfile = StartupUtil.GetFilePath("CodeX.Games.CP77.usedhashes.kark");
            var strtime = 0L;
            if (File.Exists(strfile))
            {
                strtime = File.GetLastWriteTime(strfile).ToBinary();
            }

            Core.Engine.Console.Write("RED4FileManager", "Building CP77 startup cache...");

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(strtime);
                bw.Write(RootArchives.Count);
                foreach (RED4Archive root in RootArchives)
                {
                    var apath = root.FilePath;
                    var atime = File.GetLastWriteTime(apath);
                    bw.WriteStringNullTerminated(apath);
                    bw.Write(atime.ToBinary());
                    root.WriteStartupCache(bw);
                }
                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);
                var cmpbuf = BufferUtil.Compress(buf);
                File.WriteAllBytes(file, cmpbuf);
            }
        }
        public override void LoadStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.CP77.startup.dat");
            if (File.Exists(file) == false)
            {
                StartupCacheDirty = true;
                return;
            }

            var strfile = StartupUtil.GetFilePath("CodeX.Games.CP77.usedhashes.kark");
            var strtime = 0L;
            if (File.Exists(strfile))
            {
                strtime = File.GetLastWriteTime(strfile).ToBinary();
            }


            Core.Engine.Console.Write("RED4FileManager", "Loading CP77 startup cache...");

            var cmpbuf = File.ReadAllBytes(file);
            var buf = BufferUtil.Decompress(cmpbuf);
            using (var ms = new MemoryStream(buf))
            {
                var br = new BinaryReader(ms);
                var strtimet = br.ReadInt64();
                if (strtimet != strtime)
                {
                    StartupCacheDirty = true;//strings file mismatch, rebuild the startup cache.
                    return;
                }

                StartupCache = new Dictionary<string, GameArchive>();
                var rootcount = br.ReadInt32();
                var roots = new List<GameArchive>();
                for (int i = 0; i < rootcount; i++)
                {
                    var apath = br.ReadStringNullTerminated();
                    var atime = DateTime.FromBinary(br.ReadInt64());
                    var atimetest = File.GetLastWriteTime(apath);

                    var relpath = apath.Replace(Folder + "\\", "");

                    Core.Engine.Console.Write("RED4FileManager", Game.GamePathPrefix + relpath);

                    try
                    {
                        var root = new RED4Archive(apath, relpath);
                        root.ReadStartupCache(br);
                        roots.Add(root);

                        if (atime != atimetest)
                        {
                            StartupCacheDirty = true;  //don't cache this file since the times don't match
                        }
                        else
                        {
                            StartupCache[apath] = root;
                        }
                    }
                    catch
                    {
                        StartupCacheDirty = true; //some error while loading the cache for this file, abort!
                        return;
                    }
                }
            }
        }

        public override bool IsArchive(string filename)
        {
            return filename.EndsWith(ArchiveExtension);
        }
        public override GameArchive GetArchive(string path, string relpath)
        {
            if ((StartupCache != null) && (StartupCache.TryGetValue(path, out GameArchive archive)))
            {
                return archive;
            }
            var arch = new RED4Archive(path, relpath);
            arch.ReadStructure();
            return arch;
        }

        public override GameArchive CreateArchive(string gamefolder, string relpath)
        {
            throw new NotImplementedException();
        }
        public override GameArchive CreateArchive(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data)
        {
            var e = new RED4FileEntry();
            e.Size = (uint)data?.Length;
            e.Name = name;
            e.Path = path;
            return e;
        }
        public override void Defragment(GameArchive file, Action<string, float> progress = null)
        {
            throw new NotImplementedException();
        }
        public override void DeleteEntry(GameArchiveEntry entry)
        {
            throw new NotImplementedException();
        }
        public override void RenameArchive(GameArchive file, string newname)
        {
            throw new NotImplementedException();
        }
        public override void RenameEntry(GameArchiveEntry entry, string newname)
        {
            throw new NotImplementedException();
        }

        public override string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "")
        {
            infoObject = null;
            var fileext = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
            switch (fileext)
            {
                case ".xml":
                    newfilename = file.Name;
                    return TextUtil.GetUTF8Text(data);
            }

            var fmtext = "";
            //if (file is RED4FileEntry fe)
            //{
            //    //TODO: determine actual metadata file format!
            //    fmtext = ".metadata";
            //}
            newfilename = file.Name + fmtext + ".xml";

            var w2rc = LoadW2RC(file, data);
            if (w2rc?.Bag != null)
            {
                var xml = w2rc.Bag.ToXml();
                infoObject = w2rc;
                return xml;
            }

            return string.Empty;
        }
        public override byte[] ConvertFromXml(string xml, string filename, string folder = "")
        {
            return null;
        }
        public override string GetXmlFormatName(string filename, out int trimlength)
        {
            trimlength = 4;
            var str1 = filename.Substring(0, filename.Length - trimlength);
            var idx = str1.LastIndexOf('.');
            if (idx < 0)
            {
                return "RED XML";
            }
            trimlength += str1.Length - idx;
            return str1.Substring(idx + 1).ToUpperInvariant() + " XML";
        }

        public override string ConvertToText(GameArchiveFileInfo file, byte[] data, out string newfilename)
        {
            //var fileext = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
            //if (fileext == ".gxt")
            //{
            //    newfilename = file.Name + ".txt";
            //}
            newfilename = file.Name;
            return TextUtil.GetUTF8Text(data);
        }
        public override byte[] ConvertFromText(string text, string filename)
        {
            //var fileext = System.IO.Path.GetExtension(filename).ToLowerInvariant();
            //if (fileext == ".gxt.txt")
            //{
            //}
            return Encoding.UTF8.GetBytes(text);
        }

        public override T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            var w2rc = LoadW2RC(file, data);
            return w2rc;
        }
        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            var w2rc = LoadW2RC(file, data);
            return w2rc?.TexturePack;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            var w2rc = LoadW2RC(file, data);
            if (loadDependencies) LoadDependencies(w2rc);
            return w2rc?.PiecePack;
        }
        public override AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null)
        {
            var w2rc = LoadW2RC(file, data);
            
            //TODO!

            return null;
        }

        public W2RCFile LoadW2RC(GameArchiveFileInfo file, byte[] data = null)
        {
            var entry = file as RED4FileEntry;
            if (entry == null) return null;

            data = EnsureFileData(file, data);
            if (data == null) return null;

            if (W2RCFile.IsW2RC(data))
            {
                var w2rc = new W2RCFile(entry);
                w2rc.Load(data);
                return w2rc;
            }

            return null;
        }


        private void LoadDependencies(W2RCFile w2rc)
        {
            var pp = w2rc?.PiecePack;
            if (pp == null) return;

            var pieces = pp.Pieces?.Values;
            if (pieces == null) return;

            var texs = new Dictionary<string, Texture>();
            var mats = new Dictionary<string, W2RCFile>();
            var externs = new Dictionary<string, W2RCFile>();
            var queue = new Queue<string>();
            var embeds = w2rc.Embeds;
            var embtexs = w2rc.TexturePack?.Textures;
            var imports = w2rc.Imports;
            if (embtexs != null)
            {
                foreach (var kvp in embtexs)
                {
                    texs[kvp.Key] = kvp.Value;
                }
            }


            Texture getTex(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                if (texs.TryGetValue(id, out var tex))
                {
                    return tex;
                }
                var hash = new FnvHash(id);
                if (RED4Entries.TryGetValue(hash, out var texentry))
                {
                    var file = LoadW2RC(texentry);
                    if (file?.TexturePack != null)
                    {
                        foreach (var etex in file.TexturePack.Textures)
                        {
                            if (!texs.ContainsKey(id)) texs[id] = etex.Value;
                            if (!texs.ContainsKey(etex.Key)) texs[etex.Key] = etex.Value;
                        }
                    }
                    else
                    { }
                }
                else
                { }
                if (texs.TryGetValue(id, out var tex2))
                {
                    return tex2;
                }
                return null;
            }
            W2RCFile getMat(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                if (mats.TryGetValue(id, out var mat))
                {
                    return mat;
                }
                var hash = new FnvHash(id);
                if (RED4Entries.TryGetValue(hash, out var matentry))
                {
                    var file = LoadW2RC(matentry);
                    if (file?.Bag != null)
                    {
                        mats[id] = file;
                    }
                    else
                    { }
                    if (file?.TexturePack != null)
                    {
                        foreach (var etex in file.TexturePack.Textures)
                        {
                            if (!texs.ContainsKey(etex.Key)) texs[etex.Key] = etex.Value;
                        }
                    }
                }
                else
                { }
                if (mats.TryGetValue(id, out var mat2))
                {
                    return mat2;
                }
                return null;
            }


            foreach (var piece in pieces)
            {
                var w2rcp = piece as W2RCPiece;
                if (w2rcp == null) continue;

                w2rcp.LoadMaterials(getTex, getMat);
            }

        }



        public void TestW2RC()
        {
            var errorfiles = new List<RED4FileEntry>();
            var skipfiles = new List<RED4FileEntry>();
            //var meshexts = new HashSet<string>();//.w2mesh, .mesh, .ent, .streamingsector_inplace, .streamingsector, .cookedprefab, .cookedapp, also some unknowns
            //var texexts = new HashSet<string>();//.xbm, .texarray, .xcube, .envprobe, .cubemap, .w2mi, .mi, and also above mesh types
            var cnt = 0;
            var onlytypes = new string[]
            {
                //".mesh", ".w2mesh", ".ent", ".streamingsector_inplace", ".streamingsector", ".cookedprefab", ".cookedapp",
                //".xbm", ".texarray", ".xcube", ".envprobe", ".cubemap", ".w2mi", ".mi",
            };
            var ignoretypes = new string[]
            {
                ".bk2", ".bnk", ".opuspak", ".wem"
            };
            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();

                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is RED4FileEntry fe)
                        {
                            var n = fe.NameLower;
                            var ok = (onlytypes.Length == 0);
                            foreach (var ext in onlytypes)
                            {
                                if (n.EndsWith(ext)) { ok = true; break; }
                            }
                            foreach (var ext in ignoretypes)
                            {
                                if (n.EndsWith(ext)) { ok = false; break; }
                            }
                            if (ok == false) continue;

                            //try
                            {
                                Core.Engine.Console.Write("TestW2RC", fe.Path);
                                var data = EnsureFileData(fe, null);

                                if (W2RCFile.IsW2RC(data))
                                {
                                    var w2rc = new W2RCFile(fe);
                                    w2rc.Load(data);
                                    cnt++;
                                    if (w2rc.Exports != null)
                                    {
                                        foreach (var export in w2rc.Exports)
                                        {
                                            var cls = export?.Class as W2RCSchemaClass;
                                            //if (cls?.NameString == "CMesh")
                                            //{
                                            //    meshexts.Add(Path.GetExtension(n));
                                            //    break;
                                            //}
                                            //if (cls?.NameString == "rendRenderTextureBlobPC")//"CBitmapTexture")
                                            //{
                                            //    texexts.Add(Path.GetExtension(n));
                                            //    break;
                                            //}
                                        }
                                    }
                                }
                                else
                                {
                                    skipfiles.Add(fe);
                                }
                            }
                            //catch
                            //{
                            //    errorfiles.Add(fe);
                            //}
                        }
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }
            if (skipfiles.Count > 0)
            { }
        }

    }
}
