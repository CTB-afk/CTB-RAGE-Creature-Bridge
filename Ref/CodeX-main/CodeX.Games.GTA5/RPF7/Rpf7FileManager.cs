using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.GTA5.Files;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.GTA5.RPF7
{
    public class Rpf7FileManager : FileManager
    {
        public override string ArchiveTypeName => "RPF7";
        public override string ArchiveExtension => ".rpf";

        public Rpf7DataFileMgr DataFileMgr { get; set; }


        public Rpf7FileManager(GTA5Game game) : base(game)
        { 
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".rpf", "Rage Package File", FileTypeIcon.Archive);
            InitFileType(".gxt2", "Global Text Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);//TODO: GXT2 viewer...
            InitFileType(".sps", "Shader Preset", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".ugc", "User-Generated Content", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".meta", "Metadata (XML)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);
            InitFileType(".ymt", "Metadata (Binary)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".pso", "Metadata (PSO)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".gfx", "Scaleform Flash", FileTypeIcon.ImageFile);
            InitFileType(".ynd", "Path Nodes", FileTypeIcon.LinkFile, FileTypeAction.ViewModels, true);
            InitFileType(".ynv", "Nav Mesh", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);
            InitFileType(".yvr", "Vehicle Record", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);
            InitFileType(".ywr", "Waypoint Record", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);
            InitFileType(".fxc", "Compiled Shaders", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, true);//TODO: fxc viewer/editor
            InitFileType(".yed", "Expression Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".yld", "Cloth Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, true, true);
            InitFileType(".yfd", "Frame Filter Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml);//TODO
            InitFileType(".yft", "Fragment", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true, true);
            InitFileType(".ydr", "Drawable", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true, true);
            InitFileType(".ydd", "Drawable Dictionary", FileTypeIcon.Level, FileTypeAction.ViewModels, true, true, true);
            InitFileType(".cut", "Cutscene", FileTypeIcon.Level, FileTypeAction.ViewXml, true);//TODO: cutscene editor?
            InitFileType(".ysc", "Script", FileTypeIcon.Script);
            InitFileType(".ymf", "Manifest", FileTypeIcon.Manifest, FileTypeAction.ViewXml, true);
            InitFileType(".ytd", "Texture Dictionary", FileTypeIcon.Image, FileTypeAction.ViewTextures, true, true, true);
            InitFileType(".mrf", "Move Network File", FileTypeIcon.Animation, FileTypeAction.ViewXml); //TODO
            InitFileType(".ycd", "Clip Dictionary", FileTypeIcon.Animation, FileTypeAction.ViewXml, true, false, true);//TODO: anim viewer
            InitFileType(".ypt", "Particle Effect", FileTypeIcon.Animation, FileTypeAction.ViewModels, true, true);
            InitFileType(".ybn", "Static Collisions", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true, false, true);
            InitFileType(".ide", "Item Definitions", FileTypeIcon.Library, FileTypeAction.ViewText);
            InitFileType(".ytyp", "Archetype Definitions", FileTypeIcon.Library, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".ymap", "Map Data", FileTypeIcon.Process, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".ipl", "Item Placements", FileTypeIcon.Process, FileTypeAction.ViewText);
            InitFileType(".awc", "Audio Wave Container", FileTypeIcon.Audio, FileTypeAction.ViewAudio, true, true);
            InitFileType(".rel", "Audio Data (REL)", FileTypeIcon.AudioPlayback, FileTypeAction.ViewAudio, true);//TODO
            InitFileType(".nametable", "Name Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".ypdb", "Pose Matcher Database", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true);

            InitSubFileType(".dat", "cache_y.dat", "Cache File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitSubFileType(".dat", "heightmap.dat", "Heightmap", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitSubFileType(".dat", "heightmapheistisland.dat", "Heightmap", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitSubFileType(".dat", "distantlights.dat", "Distant Lights", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);//TODO
            InitSubFileType(".dat", "distantlights_hd.dat", "Distant Lights", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);//TODO
        }
        public override void InitCreateInfos()
        {
            InitCreateInfo(".ymap", "YMAP", CreateNewYmap);
            InitCreateInfo(".ytyp", "YTYP", CreateNewYtyp);
            InitCreateInfo(".ytd", "YTD", CreateNewYtd);
        }

        public override bool Init()
        {
            JenkIndex.LoadStringsFile("GTA5");
            LoadStartupCache();
            if (Rpf7Crypto.Init(Folder))
            {
                return true;
            }
            return false;
        }

        public override void InitArchives(string[] files)
        {

            foreach (var path in files)
            {
                var relpath = path.Replace(Folder + "\\", "");
                var filepathl = path.ToLowerInvariant();
                var isFile = File.Exists(path); //could be a folder
                Core.Engine.Console.Write("Rpf7FileManager", Game.GamePathPrefix + relpath + "...");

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
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries != null)
                {
                    ArchiveDict[archive.Path] = archive;
                    foreach (Rpf7Entry entry in archive.AllEntries)
                    {
                        if (string.IsNullOrEmpty(entry.ShortNameLower)) continue;
                        JenkIndex.Ensure(entry.ShortNameLower, "GTA5");

                        if (entry.NameLower.EndsWith(".sps"))
                        {
                            JenkIndex.Ensure(entry.NameLower, "GTA5");//save the .sps hashes for shaders
                        }

                        if (entry is Rpf7FileEntry fe)
                        {
                            EntryDict[fe.Path] = fe;
                        }
                    }
                }
            }

            InitGameFiles();

            if (StartupCacheDirty)
            {
                SaveStartupCache();
            }


            ////######## TESTING AREA
            //TestStrings();
            //TestMetadata();
            //TestDrawables();
            //TestTextures();
            //TestPrefabs();
        }
        
        private void InitGameFiles()
        {
            Core.Engine.Console.Write("GTA5.InitGameFiles", "Initialising GTA5...");

            Rsc7BoundsMaterialTypes.Init(this);

            if (DataFileMgr != null)
            {
                if (DataFileMgr.UseStartupCache == false)
                {
                    DataFileMgr = null;
                }
            }
            if (DataFileMgr == null)
            {
                DataFileMgr = new Rpf7DataFileMgr(this);
            }
            DataFileMgr.Init();

            Core.Engine.Console.Write("GTA5.InitGameFiles", "GTA5 Initialised.");

        }

        public override void SaveStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.GTA5.startup.dat");

            Core.Engine.Console.Write("Rpf7FileManager", "Building GTAV startup cache...");

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(Rpf7Crypto.PC_AES_KEY);
                bw.Write(RootArchives.Count);
                foreach (Rpf7File root in RootArchives)
                {
                    var apath = root.FilePath;
                    var atime = File.GetLastWriteTime(apath);
                    bw.WriteStringNullTerminated(apath);
                    bw.Write(atime.ToBinary());
                    root.WriteStartupCache(bw);
                }
                //DataFileMgr.WriteStartupCache(bw);
                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);

                File.WriteAllBytes(file, buf);

            }
        }
        public override void LoadStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.GTA5.startup.dat");

            if (File.Exists(file) == false)
            {
                StartupCacheDirty = true;
                return;
            }

            Core.Engine.Console.Write("Rpf7FileManager", "Loading GTAV startup cache...");

            var buf = File.ReadAllBytes(file);
            using (var ms = new MemoryStream(buf))
            {
                var br = new BinaryReader(ms);
                Rpf7Crypto.PC_AES_KEY = br.ReadBytes(32);

                StartupCache = new Dictionary<string, GameArchive>();
                var rootcount = br.ReadInt32();
                var roots = new List<GameArchive>();
                for (int i = 0; i < rootcount; i++)
                {
                    var apath = br.ReadStringNullTerminated();
                    var atime = DateTime.FromBinary(br.ReadInt64());
                    var atimetest = File.GetLastWriteTime(apath);
                    if (atimetest != atime)
                    {
                        StartupCacheDirty = true; //don't cache this file since the times don't match
                        return;
                    }

                    var relpath = apath.Replace(Folder + "\\", "");
                    Core.Engine.Console.Write("Rpf7FileManager", Game.GamePathPrefix + relpath);

                    try
                    {
                        var root = new Rpf7File(apath, relpath);
                        root.ReadStartupCache(br);
                        roots.Add(root);
                        StartupCache[apath] = root;
                    }
                    catch
                    {
                        StartupCacheDirty = true; //some error while loading the cache for this file, abort!
                        return;
                    }
                }

                try
                {
                    DataFileMgr = new Rpf7DataFileMgr(this);
                    //DataFileMgr.ReadStartupCache(br);
                }
                catch
                {
                    DataFileMgr = null;
                    StartupCacheDirty = true;
                    return;
                }
            }
        }


        public override bool IsArchive(string filename)
        {
            return filename.EndsWith(".rpf");
        }
        public override GameArchive GetArchive(string path, string relpath)
        {
            if ((StartupCache != null) && (StartupCache.TryGetValue(path, out GameArchive archive)))
            {
                return archive;
            }
            var rpf = new Rpf7File(path, relpath);
            rpf.ReadStructure();
            return rpf;
        }

        public override GameArchive CreateArchive(string gamefolder, string relpath)
        {
            return Rpf7File.CreateNew(gamefolder, relpath);
        }
        public override GameArchive CreateArchive(GameArchiveDirectory dir, string name)
        {
            return Rpf7File.CreateNew(dir as Rpf7DirectoryEntry, name);
        }
        public override GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true)
        {
            return Rpf7File.CreateFile(dir as Rpf7DirectoryEntry, name, data, overwrite);
        }
        public override GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name)
        {
            return Rpf7File.CreateDirectory(dir as Rpf7DirectoryEntry, name);
        }
        public override GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data)
        {
            GameArchiveFileInfo e;
            uint rsc7 = (data?.Length > 4) ? BitConverter.ToUInt32(data, 0) : 0;
            if (rsc7 == 0x37435352) //RSC7 header present! create RpfResourceFileEntry and decompress data...
            {
                e = Rpf7ResourceFileEntry.Create(ref data, 0);//"version" should be loadable from the header in the data..
                data = BufferUtil.Decompress(data);
            }
            else
            {
                var be = new Rpf7BinaryFileEntry();
                be.Size = (uint)data?.Length;
                be.UncompressedSize = be.Size;
                e = be;
            }
            e.Name = name;
            e.Path = path;
            return e;
        }
        public override void RenameArchive(GameArchive file, string newname)
        {
            Rpf7File.RenameArchive(file as Rpf7File, newname);
        }
        public override void RenameEntry(GameArchiveEntry entry, string newname)
        {
            Rpf7File.RenameEntry(entry as Rpf7Entry, newname);
        }
        public override void DeleteEntry(GameArchiveEntry entry)
        {
            Rpf7File.DeleteEntry(entry as Rpf7Entry);
        }
        public override void Defragment(GameArchive file, Action<string, float> progress = null)
        {
            var f = file as Rpf7File;
            if (f == null) return;
            f.Defragment(progress);
        }

        public override string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "")
        {
            infoObject = null;
            var fileext = Path.GetExtension(file.NameLower);
            switch (fileext)
            {
                case ".xml":
                case ".meta":
                    newfilename = file.Name;
                    return TextUtil.GetUTF8Text(data);
                
                case ".ybn": return ConvertToXml<YbnFile>(file, data, out newfilename, "GTA5Bounds");
                case ".ycd": return ConvertToXml<YcdFile>(file, data, out newfilename, "GTA5ClipDictionary");
                case ".yld": return ConvertToXml<YldFile>(file, data, out newfilename, "GTA5ClothDictionary");
                case ".yed": return ConvertToXml<YedFile>(file, data, out newfilename, "GTA5ExpressionDictionary");
                case ".ytd": return ConvertToXml<YtdFile>(file, data, out newfilename, "GTA5TextureDictionary", GetXmlFileFolder(file, folder));
                case ".ydd": return ConvertToXml<YddFile>(file, data, out newfilename, "GTA5DrawableDictionary", GetXmlFileFolder(file, folder));
                case ".ydr": return ConvertToXml<YdrFile>(file, data, out newfilename, "GTA5Drawable", GetXmlFileFolder(file, folder));

                case ".awc":
                case ".fxc":
                case ".rel":
                case ".yfd":
                case ".yft":
                case ".ynd":
                case ".ynv":
                case ".ypdb":
                case ".ypt":
                case ".yvr":
                case ".ywr":
                    throw new NotImplementedException("Sorry, CodeX currently cannot convert GTAV " + fileext + " files to XML.\nCodeX is a work in progress and this is a planned future feature.");
            }

            var fmtext = "";
            if (file is Rpf7BinaryFileEntry be)
            {
                var id = BufferUtil.ReadUint(data, 0);
                switch (id)
                {
                    default: //unknown?
                        break;
                    case 0x30464252: //"RBF "
                        fmtext = ".rbf";
                        break;
                    case 0x4E495350: //"PSIN"
                        fmtext = ".pso";
                        break;
                }

            }
            else if (file is Rpf7ResourceFileEntry re)
            { }
            newfilename = file.Name + fmtext + ".xml";

            var pack = LoadDataBagPack(file, data);
            if (pack != null)
            {
                infoObject = pack;
                return pack.Bag?.ToXml();
            }
            else
            { }

            return "Sorry, CodeX currently cannot convert this file to XML.";
        }
        public override byte[] ConvertFromXml(string xml, string filename, string folder = "")
        {
            var fnl = filename.ToLowerInvariant();
            if (fnl.EndsWith(".pso.xml"))
            {
                Rpf7Schemas.EnsureSchemas();
                var pso = new PsoFile(xml);
                return pso.Save();
            }
            else if (fnl.EndsWith(".ymt.xml") || fnl.EndsWith(".ymap.xml") || fnl.EndsWith(".ytyp.xml"))
            {
                Rpf7Schemas.EnsureSchemas();
                var rsc = new Rsc7Meta(xml);
                return rsc.Save();
            }
            else if (fnl.EndsWith(".rbf.xml"))
            {
                var rbf = new RbfFile(xml);
                return rbf.Save();
            }
            else if (fnl.EndsWith(".ycd.xml")) return ConvertFromXml<YcdFile>(xml);
            else if (fnl.EndsWith(".yld.xml")) return ConvertFromXml<YldFile>(xml);
            else if (fnl.EndsWith(".yed.xml")) return ConvertFromXml<YedFile>(xml);
            else if (fnl.EndsWith(".ybn.xml")) return ConvertFromXml<YbnFile>(xml);
            else if (fnl.EndsWith(".ytd.xml")) return ConvertFromXml<YtdFile>(xml, folder);
            else if (fnl.EndsWith(".ydd.xml")) return ConvertFromXml<YddFile>(xml, folder);
            else if (fnl.EndsWith(".ydr.xml")) return ConvertFromXml<YdrFile>(xml, folder);
            //else if (fnl.EndsWith(".yft.xml")) return ConvertFromXml<YftFile>(xml, folder);
            //else if (fnl.EndsWith(".ypt.xml")) return ConvertFromXml<YptFile>(xml, folder);
            return null;
        }
        public override string GetXmlFormatName(string filename, out int trimlength)
        {
            trimlength = 4;
            var str1 = filename.Substring(0, filename.Length - trimlength);
            var idx = str1.LastIndexOf('.');
            if (idx < 0)
            {
                return "XML";
            }
            var str = str1.Substring(idx + 1).ToUpperInvariant();
            switch (str)
            {
                case "AWC":
                case "FXC":
                case "REL":
                case "YBN":
                case "YCD":
                case "YDD":
                case "YDR":
                case "YED":
                case "YFD":
                case "YFT":
                case "YLD":
                case "YND":
                case "YNV":
                case "YPDB":
                case "YPT":
                case "YTD":
                case "YVR":
                case "YWR":
                case "YMT":
                case "YMAP":
                case "YTYP":
                    break;
                default:
                    trimlength += str1.Length - idx;
                    break;
            }
            return str + " XML";
        }

        public override string ConvertToText(GameArchiveFileInfo file, byte[] data, out string newfilename)
        {
            //var fileext = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
            newfilename = file.Name;
            return TextUtil.GetUTF8Text(data);
        }
        public override byte[] ConvertFromText(string text, string filename)
        {
            return Encoding.UTF8.GetBytes(text);
        }

        public override T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return default;

            if (file is Rpf7BinaryFileEntry be)
            {
                var id = BufferUtil.ReadUint(data, 0);
                switch (id)
                {
                    default:
                        switch (Path.GetExtension(file.Name).ToLowerInvariant())
                        {
                            case ".xml":
                            case ".meta":
                                return XmlMetaNodeReader.GetMetaNode<T>(TextUtil.GetUTF8Text(data));
                        }
                        break; //unknown?
                    case 0x6d783f3c://"<?xm" ... assume XML
                    case 0x3cbfbbef://BOM and "<" ... assume XML!
                        return XmlMetaNodeReader.GetMetaNode<T>(TextUtil.GetUTF8Text(data));
                    case 0x30464252: //RBF 
                        var rbf = new RbfFile(be);
                        rbf.Load(data);
                        return MetaNodeAuto.Create<T>(rbf.Bag);
                    case 0x4E495350: //PSIN
                        var pso = new PsoFile(be);
                        pso.Load(data);
                        return MetaNodeAuto.Create<T>(pso.Bag);
                }
            }
            else if (file is Rpf7ResourceFileEntry re)
            {
                var meta = Rsc7Meta.Load(data, re);
                return MetaNodeAuto.Create<T>(meta?.Bag);
            }
            return default;
        }
        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            if (file is Rpf7BinaryFileEntry be)
            {
                var id = BufferUtil.ReadUint(data, 0);
                switch (id)
                {
                    default:
                        switch (Path.GetExtension(file.Name).ToLowerInvariant())
                        {
                            case ".xml":
                            case ".meta":
                                return DataBagPack.FromXml(file, TextUtil.GetUTF8Text(data));
                        }
                        break; //unknown?
                    case 0x6d783f3c://"<?xm" ... assume XML
                    case 0x3cbfbbef://BOM and "<" ... assume XML!
                        var bag = DataBagPack.FromXml(file, TextUtil.GetUTF8Text(data));
                        return bag;
                    case 0x30464252: //RBF 
                        var rbf = new RbfFile(be);
                        rbf.Load(data);
                        return rbf;
                    case 0x4E495350: //PSIN
                        var pso = new PsoFile(be);
                        pso.Load(data);
                        return pso;
                }
            }
            else if (file is Rpf7ResourceFileEntry re)
            {
                var meta = Rsc7Meta.Load(data, re);
                return meta;
            }
            return null;
        }
        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Rpf7FileEntry;
            if (entry == null) return null;

            var ytd = new YtdFile(entry);
            ytd.Load(data);

            return ytd;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            var fp = LoadFilePack(file as Rpf7FileEntry, data, loadDependencies);
            return fp as PiecePack;
        }
        public override AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }

        public override object AnalyzeFile(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return new Tuple<string>("Couldn't load file!");

            var ext = Path.GetExtension(file.NameLower);
            var rfe = file as Rpf7ResourceFileEntry;
            if (rfe != null)
            {
                switch (ext)
                {
                    case ".ytyp":
                    case ".ymap":
                    case ".ymt": return Rsc7DataReader.Analyze<Rsc7Meta>(rfe, data);
                    case ".yld": return Rsc7DataReader.Analyze<Rsc7ClothDictionary>(rfe, data);
                    case ".yed": return Rsc7DataReader.Analyze<Rsc7ExpressionDictionary>(rfe, data);
                    case ".yft": return Rsc7DataReader.Analyze<Rsc7Fragment>(rfe, data);
                    case ".ydr": return Rsc7DataReader.Analyze<Rsc7Drawable>(rfe, data);
                    case ".ydd": return Rsc7DataReader.Analyze<Rsc7DrawableDictionary<Rsc7Drawable>>(rfe, data);
                    case ".ytd": return Rsc7DataReader.Analyze<Rsc7TextureDictionary>(rfe, data);
                    case ".ycd": return Rsc7DataReader.Analyze<Rsc7ClipDictionary>(rfe, data);
                    case ".ybn": return Rsc7DataReader.Analyze<Rsc7Bounds>(rfe, data, Rsc7Bounds.Create);
                }
            }
            return new Tuple<string>("Unable to analyze file.");
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FilePack LoadFilePack(Rpf7FileEntry entry, byte[] data, bool loadDependencies = true)
        {
            if (entry == null) return null;

            data = EnsureFileData(entry, data);
            if (data == null) return null;

            var enl = entry.NameLower;
            if (enl.EndsWith(".ydr"))
            {
                var ydr = new YdrFile(entry);
                ydr.Load(data);
                if (loadDependencies) LoadDependencies(ydr);
                return ydr;
            }
            if (enl.EndsWith(".ydd"))
            {
                var ydd = new YddFile(entry);
                ydd.Load(data);
                if (loadDependencies) LoadDependencies(ydd);
                return ydd;
            }
            if (enl.EndsWith(".yft"))
            {
                var yft = new YftFile(entry);
                yft.Load(data);
                if (loadDependencies) LoadDependencies(yft);
                return yft;
            }
            if (enl.EndsWith(".ybn"))
            {
                var ybn = new YbnFile(entry);
                ybn.Load(data);
                return ybn;
            }
            if (enl.EndsWith(".ycd"))
            {
                var ycd = new YcdFile(entry);
                ycd.Load(data);
                return ycd;
            }
            if (enl.EndsWith(".yld"))
            {
                var yld = new YldFile(entry);
                yld.Load(data);
                return yld;
            }
            if (enl.EndsWith(".yed"))
            {
                var yed = new YedFile(entry);
                yed.Load(data);
                return yed;
            }

            return null;
        }


        public static byte[] CreateNewYtd(string name)
        {
            var ytd = new YtdFile() { TextureDictionary = new() };
            var data = ytd.Save();
            return data;
        }
        public static byte[] CreateNewYtyp(string name)
        {
            return CreateNewRscMeta("<CMapTypes />");
        }
        public static byte[] CreateNewYmap(string name)
        {
            var shortname = Path.GetFileNameWithoutExtension(name?.ToLowerInvariant() ?? "new");
            return CreateNewRscMeta($"<CMapData><name>{shortname}</name></CMapData>");
        }
        public static byte[] CreateNewRscMeta(string xmlElement)
        {
            Rpf7Schemas.EnsureSchemas();
            var rsc = new Rsc7Meta(Xml.Header + xmlElement);
            var data = rsc.Save();
            return data;
        }


        public override string GetFileEditWarning(GameArchiveFileInfo file)
        {
            if (file == null) return null;
            if (!file.Path.ToLowerInvariant().StartsWith("mods"))
            {
                return "This file is NOT located in the mods folder";
            }
            return null;
        }





        private void LoadDependencies(PiecePack pack)
        {
            if (pack?.Pieces == null) return;

            var fileent = pack.FileInfo as Rpf7FileEntry;
            var filehash = (fileent != null) ? fileent.ShortNameHash : 0;
            var txdentries = DataFileMgr.StreamEntries[(int)Rpf7FileExt.ytd];
            var loadedtxds = new Dictionary<JenkHash, TexturePack>();
            var currentxds = new List<TexturePack>();
            void addTxd(JenkHash h)
            {
                if (loadedtxds.TryGetValue(h, out var txd))
                {
                    currentxds.Add(txd);
                    return;
                }
                if (txdentries == null) return;
                if (txdentries.TryGetValue(h, out var txde) == false) return;
                txd = LoadTexturePack(txde);
                if (txd == null) return;
                loadedtxds[h] = txd;
                currentxds.Add(txd);
            }

            foreach (var kvp in pack.Pieces)
            {
                currentxds.Clear();
                if (GetArchetypeTxds(kvp.Key, addTxd) == false)
                {
                    GetArchetypeTxds(filehash, addTxd);
                }

                ApplyTextures(kvp.Value, currentxds);

            }

        }

        public override GameArchiveFileInfo[] GetDependencyList(PiecePack pack)
        {
            if (pack?.Pieces == null) return null;
            if (DataFileMgr == null) return null;
            var fileent = pack.FileInfo as Rpf7FileEntry;
            var filehash = (fileent != null) ? fileent.ShortNameHash : 0;
            var txdentries = DataFileMgr.StreamEntries[(int)Rpf7FileExt.ytd];
            var loadedtxds = new HashSet<JenkHash>();
            var currentxds = new List<Rpf7FileEntry>();
            void addTxd(JenkHash h)
            {
                if (loadedtxds.Contains(h)) return;
                if (txdentries == null) return;
                if (txdentries.TryGetValue(h, out var txde) == false) return;
                if (txde == null) return;
                loadedtxds.Add(h);
                currentxds.Add(txde);
            }
            foreach (var kvp in pack.Pieces)
            {
                if (GetArchetypeTxds(kvp.Key, addTxd) == false)
                {
                    GetArchetypeTxds(filehash, addTxd);
                }
            }
            return currentxds.Count > 0 ? currentxds.ToArray() : null;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetTxds(GTA5ArchetypeAssetType assetType, JenkHash assetName, JenkHash textureDictionary, Action<JenkHash> addTxd)
        {
            //get all txd hashes for the given txd hash, iterating the GTXD hierarchy
            var dfm = DataFileMgr;
            var gtxd = dfm?.GtxdHierarchy;
            var hdtxdentries = dfm.HDTxdBindings[0];
            var hddrbentries = hdtxdentries;

            switch (assetType)
            {
                case GTA5ArchetypeAssetType.ASSET_TYPE_DRAWABLE: hddrbentries = dfm.HDTxdBindings[1]; break;
                case GTA5ArchetypeAssetType.ASSET_TYPE_DRAWABLEDICTIONARY: hddrbentries = dfm.HDTxdBindings[2]; break;
                case GTA5ArchetypeAssetType.ASSET_TYPE_FRAGMENT: hddrbentries = dfm.HDTxdBindings[3]; break;
            }
            if (hddrbentries != hdtxdentries)
            {
                if (hddrbentries.TryGetValue(assetName, out var hddrbentry))
                {
                    addTxd(hddrbentry);
                }
            }
            if (textureDictionary != 0)
            {
                if (hdtxdentries.TryGetValue(textureDictionary, out var hdtxdentry))
                {
                    addTxd(hdtxdentry);
                }

                addTxd(textureDictionary);

                if (gtxd != null)
                {
                    while (textureDictionary != 0)
                    {
                        if (!gtxd.TryGetValue(textureDictionary, out var phash)) break;

                        if (hdtxdentries.TryGetValue(phash, out var phdtxdentry))
                        {
                            addTxd(phdtxdentry);
                        }

                        addTxd(phash);

                        textureDictionary = phash;
                    }
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool GetArchetypeTxds(JenkHash h, Action<JenkHash> addTxd)
        {
            if (DataFileMgr.AllArchetypes == null) return false;
            if (DataFileMgr.AllArchetypes.TryGetValue(h, out var archetype) == false) return false;
            var assetType = (GTA5ArchetypeAssetType)archetype.GetInt32(0x69004B2); //"assetType"
            var assetName = archetype.GetHash(0x9A77C7C5); //"assetName"
            var textureDictionary = archetype.GetHash(0x75D215A1); //"textureDictionary"
            GetTxds(assetType, assetName, textureDictionary, addTxd);
            return true;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Rpf7FileExt GetRpf7FileExt(string filename)
        {
            var extstr = Path.GetExtension(filename).Replace(".", "").ToLowerInvariant();
            Enum.TryParse<Rpf7FileExt>(extstr, out var ext);
            return ext;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static JenkHash GetRpf7FileHash(string filename)
        {
            return new JenkHash(Path.GetFileNameWithoutExtension(filename).ToLowerInvariant());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void GetRpf7FileHashExt(string filename, out JenkHash hash, out Rpf7FileExt ext)
        {
            hash = GetRpf7FileHash(filename);
            ext = GetRpf7FileExt(filename);
        }

        public override string GetProjectFileGamePath(string fullpath)
        {
            if (DataFileMgr == null) return base.GetProjectFileGamePath(fullpath);
            GetRpf7FileHashExt(fullpath, out var hash, out var ext);
            var streamentry = DataFileMgr.TryGetStreamEntry(hash, ext);
            if (streamentry != null)
            {
                return streamentry.PathLower;
            }
            return base.GetProjectFileGamePath(fullpath);
        }
        public override void UpdateProjectItem(ProjectItem item, ProjectItemAction action)
        {
            base.UpdateProjectItem(item, action);

            var dfm = DataFileMgr;
            if (dfm == null) return;
            var gamepath = item.GamePath;
            if (string.IsNullOrEmpty(gamepath)) return;
            GetRpf7FileHashExt(gamepath, out var hash, out var ext);

            if (action == ProjectItemAction.LoadFile)
            {
                JenkIndex.Ensure(Path.GetFileNameWithoutExtension(gamepath).ToLowerInvariant(), "GTA5");//make sure project file names have hashes in the index

                var entry = item.FileInfo as Rpf7FileEntry;
                if (entry == null) return;
                if (item.OrigFile == null)
                {
                    item.OrigFile = dfm.TryGetStreamEntry(hash, ext);
                }
                dfm.AddStreamEntry(hash, ext, entry);
            }
            if (action == ProjectItemAction.UnloadFile)
            {
                var orig = item.OrigFile as Rpf7FileEntry;
                if (orig != null)
                {
                    dfm.AddStreamEntry(hash, ext, orig);
                }
                else
                {
                    orig = dfm.TryGetStreamEntry(hash, ext);
                    if (orig == item.FileInfo)
                    {
                        dfm.RemoveStreamEntry(hash, ext);
                    }
                }
            }

        }


        private void TestStrings()
        {
            var matches = new HashSet<string>();

            #region try generate strings for unknown LOD drawables in ydd's
            //var unks = new HashSet<JenkHash>();
            //bool shouldSkip(string nlow)
            //{
            //    if (string.IsNullOrEmpty(nlow)) return true;
            //    if (nlow.Contains("_m_")) return true;//try filter out ped components
            //    if (nlow.Contains("_f_")) return true;
            //    if (nlow.Contains("head_")) return true;
            //    if (nlow.Contains("berd_")) return true;
            //    if (nlow.Contains("hair_")) return true;
            //    if (nlow.Contains("uppr_")) return true;
            //    if (nlow.Contains("lowr_")) return true;
            //    if (nlow.Contains("hand_")) return true;
            //    if (nlow.Contains("feet_")) return true;
            //    if (nlow.Contains("teef_")) return true;
            //    if (nlow.Contains("accs_")) return true;
            //    if (nlow.Contains("task_")) return true;
            //    if (nlow.Contains("decl_")) return true;
            //    if (nlow.Contains("jbib_")) return true;
            //    return false;
            //}
            //foreach (var arch in AllArchives)//find all unknown hashes from ydd's
            //{
            //    var apl = arch.Path.ToLowerInvariant();
            //    if (apl.StartsWith("mods")) continue;
            //    if (arch.AllEntries == null) continue;
            //    foreach (var entry in arch.AllEntries)
            //    {
            //        var fe = entry as Rpf7FileEntry;
            //        if (fe == null) continue;
            //        if (shouldSkip(fe.NameLower)) continue;
            //        if (fe.NameLower.EndsWith(".ydd") == false) continue;
            //        Core.Engine.Console.Write("TestStrings", fe.Path);
            //        var ydd = LoadFilePack<YddFile>(fe);
            //        if (ydd == null) continue;
            //        var hashes = ydd?.DrawableDictionary?.Hashes.Items;
            //        if (hashes == null) continue;
            //        foreach (var hash in hashes)
            //        {
            //            var str = JenkIndex.TryGetStringNoCollision(hash);
            //            if (string.IsNullOrEmpty(str))
            //            {
            //                unks.Add(hash);
            //            }
            //        }
            //    }
            //}
            //void tryHash(string str)
            //{
            //    var hash = JenkHash.GenHash(str);
            //    if (unks.Contains(hash)) matches.Add(str);
            //}
            //foreach (var arch in AllArchives)
            //{
            //    var apl = arch.Path.ToLowerInvariant();
            //    if (apl.StartsWith("mods")) continue;
            //    if (arch.AllEntries == null) continue;
            //    foreach (var entry in arch.AllEntries)
            //    {
            //        var fe = entry as Rpf7FileEntry;
            //        if (fe == null) continue;
            //        var nlow = fe.NameLower;
            //        if (shouldSkip(nlow)) continue;
            //        if (nlow.EndsWith(".ydr"))
            //        {
            //            var sname = fe.ShortNameLower;
            //            tryHash(sname + "_lod");
            //            tryHash(sname + "_loda");
            //            tryHash(sname + "_lodb");
            //            tryHash(sname + "_lodc");
            //        }
            //        else if (nlow.EndsWith(".ydd"))
            //        {
            //            if (nlow.EndsWith("_children.ydd"))
            //            {
            //                var strn = nlow.Substring(0, nlow.Length - 13);
            //                tryHash(strn);
            //                tryHash(strn + "_lod");
            //                tryHash(strn + "_loda");
            //                tryHash(strn + "_lodb");
            //                tryHash(strn + "_lodc");
            //            }
            //            var idx = nlow.LastIndexOf('_');
            //            if (idx <= 0) continue;
            //            var str1 = nlow.Substring(0, idx);
            //            var idx2 = str1.LastIndexOf('_');
            //            if (idx2 <= 0) continue;
            //            var str2 = str1.Substring(0, idx2);
            //            tryHash(str2 + "_lod");
            //            var maxi = 100;
            //            for (int i = 1; i <= maxi; i++)
            //            {
            //                var str3 = str2 + "_" + i.ToString().PadLeft(2, '0');
            //                tryHash(str3);
            //                tryHash(str3 + "_lod");
            //                tryHash(str3 + "_loda");
            //                tryHash(str3 + "_lodb");
            //                tryHash(str3 + "_lodc");
            //            }
            //        }
            //    }
            //}
            #endregion

            var sb = new StringBuilder();
            var list = new List<string>(matches);
            list.Sort();
            foreach (var match in list)
            {
                sb.AppendLine(match);
            }
            var finalstr = sb.ToString();
            if (matches.Count > 0)//70036
            { }


        }
        private void TestMetadata()
        {
            var bags = new Dictionary<Rpf7FileEntry, DataBag2>();
            var archs = new Dictionary<JenkHash, DataBag2>();
            var filetypes = new[]
            {
                ".ytyp", ".ymap", ".ymt", ".ymf", ".pso", ".cut"
            };
            var xmltest = false;
            var schemas = new Rpf7Schemas();
            var buildschema = false;
            if (buildschema == false) Rpf7Schemas.EnsureSchemas();

            var archlist = new List<GameArchive>();//reorder archives with updates last to try generate correct schema
            foreach (var archive in AllArchives)
            {
                if (archive.Path.ToLowerInvariant().StartsWith("update")) continue;
                archlist.Add(archive);
            }
            foreach (var archive in AllArchives)
            {
                if (archive.Path.ToLowerInvariant().StartsWith("update") == false) continue;
                archlist.Add(archive);
            }

            foreach (var archive in archlist)
            {
                if (archive.Path.ToLowerInvariant().StartsWith("mods"))
                { continue; }
                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf7FileEntry fe)
                        {
                            var n = fe.NameLower;
                            var match = false;
                            foreach (var ftyp in filetypes)
                            {
                                if (n.EndsWith(ftyp))
                                {
                                    match = true;
                                    break;
                                }
                            }
                            if (match)
                            {
                                Core.Engine.Console.Write("TestMetas", fe.Path);
                                var pack = LoadDataBagPack(fe);
                                var bag = pack?.Bag;
                                if (bag != null)
                                {
                                    bags[fe] = bag;

                                    var arr = bag.GetArray<DataBag2>(0x018A3B1B);//"archetypes"
                                    if (arr != null)
                                    {
                                        foreach (var arch in arr)
                                        {
                                            archs[arch.GetHash(0xE6E17F14)] = arch;//"name"
                                        }
                                    }

                                    if (xmltest)
                                    {
                                        var xml = bag.ToXml();
                                    }

                                    if (buildschema)
                                    {
                                        schemas.AddSchema(bag);
                                    }

                                }
                            }
                        }
                    }
                }
            }

            if (buildschema) schemas.BuildSchemaFile();

        }
        private void TestDrawables()
        {
            var errorfiles = new List<Rpf7FileEntry>();
            var cnt = 0;
            var testydr = false;
            var testydd = false;
            var testyft = true;
            //var testypt = false;
            var xmltest = false;
            var savetest = false;
            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();
                if (apl.StartsWith("mods")) continue;
                //if ((apl.StartsWith("update") == false) && (apl.StartsWith("x64") == false)) continue;

                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf7FileEntry fe)
                        {
                            try
                            {
                                TestFilePack<YdrFile>(testydr, ".ydr", fe, ydr => cnt++, savetest, xmltest);
                                TestFilePack<YddFile>(testydd, ".ydd", fe, ydd => cnt++, savetest, xmltest);
                                TestFilePack<YftFile>(testyft, ".yft", fe, yft => cnt++, savetest, xmltest);

                            }
                            catch
                            {
                                errorfiles.Add(fe);
                            }
                        }
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }

        }
        private void TestTextures()
        {
            var errorfiles = new List<Rpf7FileEntry>();
            var cnt = 0;
            var savetest = false;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf7FileEntry fe)
                    {
                        try
                        {
                            TestFilePack<YtdFile>(true, ".ytd", fe, ytd => cnt++, savetest, false);
                        }
                        catch
                        {
                            errorfiles.Add(fe);
                        }
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }
        }
        private void TestPrefabs()
        {

            var peds = new Prefabs.GTA5Peds();
            peds.Init(this);

            var vehicles = new Prefabs.GTA5Vehicles();
            vehicles.Init(this);

        }
    }

    public class Rpf7DataFileMgr
    {
        public Rpf7FileManager FileManager;
        public Dictionary<string, Rpf7DataFileDevice> Devices;
        public Rpf7DataPack BasePack; //gta5.meta
        public Rpf7DataPack UpdatePack; //update.rpf
        public List<Rpf7DataPack> MandatoryPacks; //packs in dlclist.xml
        public Dictionary<string, Rpf7LevelData> Levels; //from levels.meta
        public Dictionary<string, Rpf7ContentChangeSet> ContentChangeSets;
        public Dictionary<string, Rpf7ContentChangeSetGroup> ContentChangeSetGroups; //key:group
        public Dictionary<string, Rpf7DataFile> DataFiles;
        public Dictionary<string, List<Rpf7FileEntry>> EnabledDataFiles;
        public List<Rpf7File> EnabledRpfFiles;
        public Dictionary<string, List<Rpf7File>> MapRpfFiles;
        public Dictionary<JenkHash, Rpf7FileEntry>[] StreamEntries;
        public Dictionary<JenkHash, Rpf7FileEntry>[] AllEntries;//non-clipped version of StreamEntries, used for backup if something not found in StreamEntries
        public Dictionary<JenkHash, DataBag2> AllArchetypes;
        public Dictionary<JenkHash, JenkHash> GtxdHierarchy;
        public Dictionary<JenkHash, JenkHash>[] HDTxdBindings; //AT_TXD, AT_DRB, AT_DWD, AT_FRG
        public Dictionary<JenkHash, BoundsStoreItem> BoundsCache;
        public Dictionary<JenkHash, MapDataStoreNode> MapDataCache;
        public Dictionary<JenkHash, DataBag2> MapDataGroupManifest;
        public Dictionary<JenkHash, DataBag2> InteriorManifest;
        public Dictionary<JenkHash, CInteriorProxy> InteriorProxyCache;
        public Dictionary<JenkHash, JenkHash> InteriorBoundsLookup;
        public Dictionary<Rpf7FileEntry, byte[]> AllYtypsData;
        public Dictionary<Rpf7FileEntry, byte[]> AllYchsData;
        public bool UseStartupCache = false;

        public static Setting DlcSetting = Settings.Register("GTA5.DLC", SettingType.String, "[Latest]");
        public static Setting MapSetting = Settings.Register("GTA5.Map", SettingType.String, "MP", null, false, false, new[] { "SP", "MP" });


        public Rpf7DataFileMgr(Rpf7FileManager fman)
        {
            FileManager = fman;

            AllArchetypes = new Dictionary<JenkHash, DataBag2>();
            GtxdHierarchy = new Dictionary<JenkHash, JenkHash>();
            HDTxdBindings = new Dictionary<JenkHash, JenkHash>[4];
            for (int i = 0; i < 4; i++)
            {
                HDTxdBindings[i] = new Dictionary<JenkHash, JenkHash>();
            }
            BoundsCache = new Dictionary<JenkHash, BoundsStoreItem>();
            MapDataCache = new Dictionary<JenkHash, MapDataStoreNode>();
            MapDataGroupManifest = new Dictionary<JenkHash, DataBag2>();
            InteriorManifest = new Dictionary<JenkHash, DataBag2>();
            InteriorProxyCache = new Dictionary<JenkHash, CInteriorProxy>();
            InteriorBoundsLookup = new Dictionary<JenkHash, JenkHash>();
            AllYtypsData = new Dictionary<Rpf7FileEntry, byte[]>();
            AllYchsData = new Dictionary<Rpf7FileEntry, byte[]>();
        }

        public void WriteStartupCache(BinaryWriter bw)
        {
            bw.Write(GtxdHierarchy.Count);
            foreach (var kvp in GtxdHierarchy)
            {
                bw.Write(kvp.Key);
                bw.Write(kvp.Value);
            }
            for (int i = 0; i < 4; i++)
            {
                var hdb = HDTxdBindings[i];
                bw.Write(hdb.Count);
                foreach (var kvp in hdb)
                {
                    bw.Write(kvp.Key);
                    bw.Write(kvp.Value);
                }
            }
            bw.Write(AllYtypsData.Count);
            foreach (var kvp in AllYtypsData)
            {
                kvp.Key.Write(bw);
                bw.Write(kvp.Value.Length);
                bw.Write(kvp.Value);
            }
            bw.Write(AllYchsData.Count);
            foreach (var kvp in AllYchsData)
            {
                kvp.Key.Write(bw);
                bw.Write(kvp.Value.Length);
                bw.Write(kvp.Value);
            }
        }
        public void ReadStartupCache(BinaryReader br)
        {
            var gtxdc = br.ReadInt32();
            for (int i = 0; i < gtxdc; i++)
            {
                var key = br.ReadUInt32();
                var val = br.ReadUInt32();
                GtxdHierarchy[key] = val;
            }
            for (int i = 0; i < 4; i++)
            {
                var hdbc = br.ReadInt32();
                for (int j = 0; j < hdbc; j++)
                {
                    var key = br.ReadUInt32();
                    var val = br.ReadUInt32();
                    HDTxdBindings[i][key] = val;
                }
            }
            var ytypc = br.ReadInt32();
            for (int i = 0; i < ytypc; i++)
            {
                var key = Rpf7Entry.ReadEntry(null, br) as Rpf7FileEntry;
                var dlen = br.ReadInt32();
                var val = br.ReadBytes(dlen);
                AllYtypsData[key] = val;
            }
            foreach (var kvp in AllYtypsData)
            {
                var ytyp = FileManager.LoadDataBagPack(kvp.Key, kvp.Value);
                if (ytyp != null)
                {
                    LoadArchetypes(ytyp);
                }
            }
            var ychc = br.ReadInt32();
            for (int i = 0; i < ychc; i++)
            {
                var key = Rpf7Entry.ReadEntry(null, br) as Rpf7FileEntry;
                var dlen = br.ReadInt32();
                var val = br.ReadBytes(dlen);
                AllYchsData[key] = val;
            }
            foreach (var kvp in AllYchsData)
            {
                var cache = new CacheDatFile();
                cache.Load(kvp.Value, kvp.Key);
                LoadCacheFile(cache);
            }
            UseStartupCache = true;
        }


        public void Init()
        {
            Devices = new Dictionary<string, Rpf7DataFileDevice>();
            ContentChangeSets = new Dictionary<string, Rpf7ContentChangeSet>();
            ContentChangeSetGroups = new Dictionary<string, Rpf7ContentChangeSetGroup>();
            DataFiles = new Dictionary<string, Rpf7DataFile>();
            EnabledDataFiles = new Dictionary<string, List<Rpf7FileEntry>>();
            EnabledRpfFiles = new List<Rpf7File>();
            MapRpfFiles = new Dictionary<string, List<Rpf7File>>();
            AllEntries = new Dictionary<JenkHash, Rpf7FileEntry>[(int)Rpf7FileExt.count];
            StreamEntries = new Dictionary<JenkHash, Rpf7FileEntry>[(int)Rpf7FileExt.count];
            for (int i = 0; i < StreamEntries.Length; i++)
            {
                StreamEntries[i] = new Dictionary<JenkHash, Rpf7FileEntry>();
            }


            GetDevice("common").MountRpfEntries("common.rpf");
            GetDevice("commoncrc").MountRpfEntries("common.rpf");
            var platformDevice = GetDevice("platform");
            var platformcrcDevice = GetDevice("platformcrc");
            var dlcpacksDevice = GetDevice("dlcpacks");
            var updateDevice = GetDevice("update");
            foreach (var root in FileManager.RootArchives)
            {
                var rootpath = root.Path.ToLowerInvariant();
                if (rootpath.StartsWith("x64") && (rootpath.EndsWith(".rpf")))
                {
                    platformDevice.MountRpfEntries(rootpath);
                    platformcrcDevice.MountRpfEntries(rootpath);
                }
                if (rootpath.StartsWith("update\\update"))
                {
                    updateDevice.MountRpfEntries(rootpath, true);
                }
                if (rootpath.StartsWith("update\\x64\\dlcpacks\\"))
                {
                    dlcpacksDevice.MountRpfEntries(rootpath, true, "update\\x64\\dlcpacks");
                }
            }

            GetDevice("common").AddExtraMapping("update:/common/");//these mappings seem to be necessary to load some stuff
            GetDevice("commoncrc").AddExtraMapping("update:/common/");
            GetDevice("platform").AddExtraMapping("update:/x64/");
            GetDevice("platformcrc").AddExtraMapping("update:/x64/");

            var extratu = MetaLoad("common:/data/extratitleupdatedata.meta"); //load SExtraTitleUpdateData (patches)
            if (extratu == null) return;
            var emounts = extratu.GetBags(0x70199276); //"Mounts"
            if (emounts == null) return;
            foreach (var emount in emounts)
            {
                var deviceName = emount.GetString(0x6A9E7997);//"deviceName"
                var path = emount.GetString(0xAD8A7AB5);//"path"

                deviceName = deviceName?.ToLowerInvariant().Replace(":/", "");
                path = path?.ToLowerInvariant();

                GetDevice(deviceName).AddExtraMapping(path);
            }

            var dlclist = MetaLoad("common:/data/dlclist.xml"); //load SMandatoryPacksData
            if (dlclist == null) return;
            var dlclistPaths = dlclist.GetArray<string>(0x90D233BA);//"Paths"
            if (dlclistPaths == null) return;

            MandatoryPacks = new List<Rpf7DataPack>();
            foreach (var dlclistPath in dlclistPaths)
            {
                var path = dlclistPath.ToLowerInvariant();
                var pathnoslash = path.EndsWith("/") ? path.Substring(0, path.Length - 1) : path;
                var dlcpath = pathnoslash + "/";

                ////load pack's setup2.xml and content, using the given path...
                var setup2 = MetaLoad(dlcpath + "dlc.rpf/setup2.xml");
                if (setup2 == null)
                { continue; }

                var deviceName = setup2.GetString(0x6A9E7997);//"deviceName"
                var setup2_patched = MetaLoad(deviceName + ":/setup2.xml");
                if (setup2_patched != null)
                {
                    setup2 = setup2_patched;
                }

                var dlcPack = new Rpf7DataPack(dlcpath, setup2);
                if (dlcPack.datFile == null)
                { continue; }

                var content = MetaLoad(dlcpath + "dlc.rpf/" + dlcPack.datFile);
                if (content == null)
                { continue; }

                var content_patched = MetaLoad(deviceName + ":/content.xml");
                if (content_patched != null)
                {
                    content = content_patched;
                }

                dlcPack.DlcListPath = dlclistPath;
                dlcPack.LoadDatFileContent(this, content);

                MandatoryPacks.Add(dlcPack);
            }
            MandatoryPacks.Sort((a, b) =>
            {
                var c0 = a.order.CompareTo(b.order);
                if (c0 != 0) return c0;
                return a.minorOrder.CompareTo(b.minorOrder);
            });

            var dlcoptions = MandatoryPacks.Select(p => p.Name.ToLowerInvariant()).ToList();
            dlcoptions.Insert(0, "[None]");
            dlcoptions.Add("[Latest]");
            DlcSetting.DropDownOptions = dlcoptions.ToArray();//is this ok to set here..??

            var levelsymt = MetaLoad("platform:/data/levels.ymt");
            if (levelsymt == null) return;
            var aLevelsData = levelsymt.GetBags(0x61EF32B0);//"aLevelsData"
            if (aLevelsData == null) return;

            Levels = new Dictionary<string, Rpf7LevelData>();
            foreach (var levelData in aLevelsData)
            {
                var level = new Rpf7LevelData(levelData);
                Levels[level.cTitle] = level;
            }
            Levels.TryGetValue("MO_JIM_L11", out var gta5level);
            if (gta5level == null) return;

            var gta5meta = MetaLoad(gta5level.cFilename);
            if (gta5meta == null) return;
            BasePack = new Rpf7DataPack(gta5level.cFriendlyName);
            BasePack.LoadDatFileContent(this, gta5meta);
            if (BasePack.dataFiles != null)
            {
                foreach (var kvp in BasePack.dataFiles)
                {
                    DataFiles[SanitizeFilePath(kvp.Key)] = kvp.Value;
                }
            }
            var setup = MetaLoad("update:/setup2.xml");
            UpdatePack = new Rpf7DataPack("update", setup);
            var datFile = MetaLoad("update:/" + UpdatePack.datFile);
            UpdatePack.LoadDatFileContent(FileManager.DataFileMgr, datFile);
            if (UpdatePack.dataFiles != null)
            {
                foreach (var kvp in UpdatePack.dataFiles)
                {
                    DataFiles[SanitizeFilePath(kvp.Key)] = kvp.Value;
                }

                //assemble all the content changesets into the groups
                foreach (var kvp in UpdatePack.contentChangeSets)
                {
                    if (ContentChangeSets.ContainsKey(kvp.Key))
                    { }
                    ContentChangeSets[kvp.Key] = kvp.Value;
                }
                foreach (var kvp in UpdatePack.contentChangeSetGroups)
                {
                    var groupname = kvp.Key;
                    ContentChangeSetGroups.TryGetValue(groupname, out var group);
                    if (group == null)
                    {
                        group = new Rpf7ContentChangeSetGroup();
                        ContentChangeSetGroups[groupname] = group;
                    }
                    if (kvp.Value != null)
                    {
                        foreach (var changesetname in kvp.Value)
                        {
                            var csname = changesetname.ToLowerInvariant();
                            if (UpdatePack.contentChangeSets.TryGetValue(csname, out var changeset))
                            {
                                group.ChangeSets.Add(changeset);
                            }
                            else
                            { }
                        }
                    }
                    else
                    { }
                }

            }


            var maxDLC = DlcSetting.GetString().ToLowerInvariant();//don't load past the selected DLC level
            bool enableMPMap = MapSetting.GetString() == "MP";
            foreach (var pack in MandatoryPacks)
            {
                if (maxDLC == "[None]") break;

                //mount up the DLC contents
                var deviceName = pack.deviceName?.ToLowerInvariant();
                var device = GetDevice(deviceName);
                var devicecrc = GetDevice(deviceName + "crc");
                var path = pack.Path;
                //if (path.EndsWith("/")) path = path.Substring(0, path.Length - 1);
                if (!path.EndsWith("/")) path = path + "/";
                
                var rpfpath = path + "dlc.rpf";
                device.ReMountEntries(rpfpath);
                devicecrc.ReMountEntries(rpfpath);
                for (int i = 0; i < pack.subPackCount; i++)
                {
                    rpfpath = path + "dlc" + (i + 1).ToString() + ".rpf";
                    device.ReMountEntries(rpfpath);
                    devicecrc.ReMountEntries(rpfpath);
                }


                //assemble all the content changesets into the groups
                foreach (var kvp in pack.contentChangeSets)
                {
                    if (ContentChangeSets.ContainsKey(kvp.Key))
                    { }
                    ContentChangeSets[kvp.Key] = kvp.Value;
                }
                foreach (var kvp in pack.contentChangeSetGroups)
                {
                    var groupname = kvp.Key;
                    ContentChangeSetGroups.TryGetValue(groupname, out var group);
                    if (group == null)
                    {
                        group = new Rpf7ContentChangeSetGroup();
                        ContentChangeSetGroups[groupname] = group;
                    }
                    if (kvp.Value != null)
                    {
                        foreach (var changesetname in kvp.Value)
                        {
                            var csname = changesetname.ToLowerInvariant();
                            if (pack.contentChangeSets.TryGetValue(csname, out var changeset))
                            {
                                group.ChangeSets.Add(changeset);
                            }
                            else
                            { }//eg "mpimportexport_anim_overlays", "mpchristmas17_versioned", (and other _versioned)
                        }
                    }
                    else
                    { }
                }


                //put all the dataFiles into the DataFiles dict
                if (pack.dataFiles != null)
                {
                    foreach (var kvp in pack.dataFiles)
                    {
                        var fn = SanitizeFilePath(kvp.Key);
                        if (DataFiles.ContainsKey(fn))
                        { }
                        DataFiles[fn] = kvp.Value;
                    }
                }



                if (pack.Name?.ToLowerInvariant() == maxDLC) break;
            }


            if (BasePack.dataFiles != null)
            {
                foreach (var kvp in BasePack.dataFiles)
                {
                    EnableDataFile(kvp.Value);
                }
            }
            var defaultymt = MetaLoad("platform:/data/default.ymt");
            var defaultpack = new Rpf7DataPack(gta5level.cFriendlyName);
            defaultpack.LoadDatFileContent(this, defaultymt);
            if (defaultpack.dataFiles != null)
            {
                foreach (var kvp in defaultpack.dataFiles)
                {
                    DataFiles[SanitizeFilePath(kvp.Key)] = kvp.Value;
                    EnableDataFile(kvp.Value);
                }
            }

            LoadCacheFile("common:/data/gta5_cache_y.dat");


            var activateChangesetGroups = new[] {
                "GROUP_STARTUP",
                "GROUP_TITLEUPDATE_STARTUP",
                "GROUP_EARLY_ON",
                "GROUP_UPDATE_TEXT",
                "GROUP_UPDATE_STREAMING",
                "GROUP_UPDATE_WEAPON_PATCH",
                "GROUP_UPDATE_DLC_PATCH",
                "GROUP_UPDATE_DLC_METADATA",
                "GROUP_POST_DLC_PATCH",
                "GROUP_MAP",
                "GROUP_ON_DEMAND",
            };
            foreach (var changesetGroupName in activateChangesetGroups)
            {
                if (changesetGroupName == "GROUP_MAP")
                {
                    if (enableMPMap == false) continue;
                }

                ContentChangeSetGroups.TryGetValue(changesetGroupName, out var changesetGroup);
                if (changesetGroup == null) continue;//shouldn't happen
                var allchangesets = changesetGroup.GetAllChangeSets();
                foreach (var changeset in allchangesets)
                {
                    if (changeset.filesToEnable != null)
                    {
                        foreach (var file in changeset.filesToEnable)
                        {
                            EnableDataFile(file);
                        }
                    }
                    if (changeset.mapChangeSetData != null)
                    {
                        foreach (var mcs in changeset.mapChangeSetData)
                        {
                            if (mcs.filesToInvalidate != null)
                            {
                                foreach (var file in mcs.filesToInvalidate)
                                {
                                    InvalidateDataFile(file, true);
                                }
                            }
                            if (mcs.filesToEnable != null)
                            {
                                foreach (var file in mcs.filesToEnable)
                                {
                                    EnableDataFile(file, true);
                                }
                            }
                        }
                    }
                    if (changeset.useCacheLoader == true)
                    {
                        if (changeset.DataPack == null)
                        { }
                        var dlcname = changeset.DataPack?.Name.ToLowerInvariant() ?? "";
                        var dlcdevice = changeset.DataPack?.deviceName.ToLowerInvariant() ?? "";
                        uint cachehash = JenkHash.GenHash(changeset.changeSetName.ToLowerInvariant());
                        string cachefilename = dlcname + "_" + cachehash.ToString() + "_cache_y.dat";
                        string cachefilepath = dlcdevice + ":/x64/data/cacheloaderdata_dlc/" + cachefilename;
                        LoadCacheFile(cachefilepath);
                    }
                }
            }



            foreach (var rpf in EnabledRpfFiles)
            {
                foreach (var rpfentry in rpf.AllEntries)
                {
                    if (rpfentry is Rpf7FileEntry fe)
                    {
                        var extind = fe.PathLower.LastIndexOf('.');
                        var extstr = (extind >= 0) ? fe.PathLower.Substring(extind + 1) : "bin";
                        Rpf7FileExt ext;
                        if (!Enum.TryParse(extstr, out ext)) ext = Rpf7FileExt.bin;
                        StreamEntries[(int)ext][fe.ShortNameHash] = fe;

                        //if (UseStartupCache == false)
                        {
                            switch (fe.ShortNameHash)
                            {
                                case 0xAD680BC3: EnableYmfFile(fe); break; //"_manifest"
                                case 0x8CE32B76: EnableGtxdFile(fe); break; //"gtxd"
                                case 0x0042E511: EnableGtxdFile(fe); break; //"mph4_gtxd"
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < StreamEntries.Length; i++)
            {
                AllEntries[i] = new Dictionary<JenkHash, Rpf7FileEntry>(StreamEntries[i]);
            }

            var ymapentries = StreamEntries[(int)Rpf7FileExt.ymap];
            var ybnentries = StreamEntries[(int)Rpf7FileExt.ybn];
            ymapentries.Clear();
            ybnentries.Clear();
            foreach (var kvp in MapRpfFiles)
            {
                foreach (var rpf in kvp.Value)
                {
                    foreach (var rpfentry in rpf.AllEntries)
                    {
                        if (rpfentry is Rpf7FileEntry fe)
                        {
                            if (fe.PathLower.EndsWith(".ymap"))
                            {
                                ymapentries[fe.ShortNameHash] = fe;
                            }
                            else if (fe.PathLower.EndsWith(".ybn"))
                            {
                                ybnentries[fe.ShortNameHash] = fe;
                            }
                        }
                    }
                }
            }

            var ytypentries = StreamEntries[(int)Rpf7FileExt.ytyp];
            foreach (var kvp in ytypentries)
            {
                EnableYtypFile(kvp.Value);
            }


        }



        private Rpf7DataFileDevice GetDevice(string deviceName)
        {
            if (!Devices.TryGetValue(deviceName, out var device))
            {
                device = new Rpf7DataFileDevice(this, deviceName);
                Devices[deviceName] = device;
            }
            return device;
        }
        private void SplitPathString(string path, out string deviceName, out string filePath)
        {
            var idx = path.IndexOf(":/");
            if (idx < 0)
            {
                deviceName = "";
                filePath = path;
                return;
            }
            deviceName = path.Substring(0, idx).ToLowerInvariant();
            filePath = path.Substring(idx + 2).ToLowerInvariant();
        }
        private string SanitizeFilePath(string path)
        {
            if (path == null) return null;
            var r = path.Replace("%PLATFORM%", "x64").Replace("\\", "/").ToLowerInvariant();
            return r;
        }
        public Rpf7Entry MapLookup(string path)
        {
            SplitPathString(path, out var deviceName, out var fileName);
            return GetDevice(deviceName).MapLookup(fileName);
        }
        public DataBag2 MetaLoad(string path)
        {
            var entry = MapLookup(path) as GameArchiveFileInfo;
            if (entry == null) return null;
            return FileManager.LoadDataBagPack(entry)?.Bag;
        }
        public Rpf7FileEntry TryGetStreamEntry(JenkHash hash, Rpf7FileExt ext)
        {
            var fileextid = (int)ext;
            if (fileextid < StreamEntries.Length)
            {
                if (StreamEntries[fileextid].TryGetValue(hash, out var entry))
                {
                    return entry;
                }
                if (AllEntries[fileextid].TryGetValue(hash, out entry))
                {
                    return entry;
                }
            }
            return null;
        }
        public void AddStreamEntry(JenkHash hash, Rpf7FileExt ext, Rpf7FileEntry entry)
        {
            var fileextid = (int)ext;
            if (fileextid < StreamEntries.Length)
            {
                StreamEntries[fileextid][hash] = entry;
            }


            //perform actions depending on file type, eg add to AllArchetypes
            if (ext == Rpf7FileExt.ymf)
            {
                EnableYmfFile(entry);
            }
            if (ext == Rpf7FileExt.ytyp)
            {
                EnableYtypFile(entry);//HACK ATTACK lol.. but maybe this is ok? somehow need to preserve old entries
            }


        }
        public void RemoveStreamEntry(JenkHash hash, Rpf7FileExt ext)
        {
            var fileextid = (int)ext;
            if (fileextid < StreamEntries.Length)
            {
                StreamEntries[fileextid].Remove(hash);
            }

            //perform actions depending on file type, eg remove from AllArchetypes
            //TODO

        }



        private void InvalidateDataFile(string file, bool mapChangeset = false)
        {
            if (!DataFiles.TryGetValue(SanitizeFilePath(file), out var dataFile))
            { return; }
            InvalidateDataFile(dataFile, mapChangeset);
        }
        private void InvalidateDataFile(Rpf7DataFile dataFile, bool mapChangeset = false)
        {
            if (dataFile == null)
            { return; }
            switch (dataFile.fileType)
            {
                case "RPF_FILE": InvalidateRpfFile(dataFile, mapChangeset); break;
                default:
                    break;
            }
        }
        private void EnableDataFile(string file, bool mapChangeset = false)
        {
            if (!DataFiles.TryGetValue(SanitizeFilePath(file), out var dataFile))
            { return; }
            EnableDataFile(dataFile, mapChangeset);
        }
        private void EnableDataFile(Rpf7DataFile dataFile, bool mapChangeset = false)
        {
            if (dataFile == null)
            { return; }
            switch (dataFile.fileType)
            {
                case "OVERLAY_INFO_FILE": EnableOverlayInfoFile(dataFile); break;
                case "EXTRA_FOLDER_MOUNT_DATA": EnableExtraFolderMountFile(dataFile); break;
                case "RPF_FILE_PRE_INSTALL": EnableRpfFile(dataFile, mapChangeset); break;
                case "RPF_FILE": EnableRpfFile(dataFile, mapChangeset); break;
                case "GTXD_PARENTING_DATA": EnableGtxdFile(dataFile, mapChangeset); break;
                case "EXTRA_TITLE_UPDATE_DATA": break;

                #region all file types
                case "PERMANENT_ITYP_FILE":
                case "DLC_ITYP_REQUEST":
                case "STATS_METADATA_PSO_FILE":
                case "WATER_FILE":
                case "TIME_FILE":
                case "WEATHER_FILE":
                case "TIMECYCLE_FILE":
                case "TIMECYCLEMOD_FILE":
                case "PROCOBJ_FILE":
                case "PROC_META_FILE":
                case "VFX_SETTINGS_FILE":
                case "BLOODFX_FILE":
                case "ENTITYFX_FILE":
                case "EXPLOSIONFX_FILE":
                case "FIREFX_FILE":
                case "LIQUIDFX_FILE":
                case "MATERIALFX_FILE":
                case "WHEELFX_FILE":
                case "WEAPONFX_FILE":
                case "DECALS_FILE":
                case "VFXVEHICLEINFO_FILE":
                case "VFXPEDINFO_FILE":
                case "VFXWEAPONINFO_FILE":
                case "VFXINTERIORINFO_FILE":
                case "VFXREGIONINFO_FILE":
                case "SCRIPTFX_FILE":
                case "PTFXASSETINFO_FILE":
                case "VFXFOGVOLUMEINFO_FILE":
                case "VEHICLE_METADATA_FILE":
                case "POPGRP_FILE":
                case "POPSCHED_FILE":
                case "IPL_FILE":
                case "ZONEBIND_FILE":
                case "TRAINCONFIGS_FILE":
                case "TRAINTRACK_FILE":
                case "NAVMESH_INDEXREMAPPING_FILE":
                case "JUNCTION_TEMPLATES_FILE":
                case "JUNCTION_TEMPLATES_PSO_FILE":
                case "PATH_ZONES_FILE":
                case "VEHICLE_POPULATION_FILE":
                case "VEHGEN_MARKUP_FILE":
                case "STREET_VEHICLE_ASSOCIATION_FILE":
                case "DISTANT_LIGHTS_FILE":
                case "DISTANT_LIGHTS_HD_FILE":
                case "SCENARIO_POINTS_PSO_FILE":
                case "OBJ_COVER_TUNING_FILE":
                case "DOOR_TUNING_FILE":
                case "SLOWNESS_ZONES_FILE":
                case "MAPZONES_FILE":
                case "WORLD_HEIGHTMAP_FILE":
                case "WORLD_WATERHEIGHT_FILE":
                case "PED_FIRST_PERSON_ASSET_DATA":
                case "HANDLING_FILE":
                case "VEHICLE_LAYOUTS_FILE":
                case "WEAPON_ANIMATIONS_FILE":
                case "WEAPONINFO_FILE":
                case "WEAPONCOMPONENTSINFO_FILE":
                case "PED_OVERLAY_FILE":
                case "CARCOLS_FILE":
                case "VEHICLE_VARIATION_FILE":
                case "TEXTFILE_METAFILE":
                case "SHOP_PED_APPAREL_META_FILE":
                case "MP_STATS_DISPLAY_LIST_FILE":
                case "MP_STATS_UI_LIST_FILE":
                case "ALTERNATE_VARIATIONS_FILE":
                case "PED_PERSONALITY_FILE":
                case "DLC_WEAPON_PICKUPS":
                case "TATTOO_SHOP_DLC_FILE":
                case "VEHICLE_SHOP_DLC_FILE":
                case "WEAPON_SHOP_INFO_METADATA_FILE":
                case "SP_STATS_DISPLAY_LIST_FILE":
                case "SP_STATS_UI_LIST_FILE":
                case "WEAPON_METADATA_FILE":
                case "AUDIO_GAMEDATA":
                case "AUDIO_SOUNDDATA":
                case "CONTENT_UNLOCKING_META_FILE":
                case "LOADOUTS_FILE":
                case "CLIP_SETS_FILE":
                case "EXPLOSION_INFO_FILE":
                case "AUDIO_WAVEPACK":
                case "AUDIO_SYNTHDATA":
                case "AUDIO_DYNAMIXDATA":
                case "AUDIO_SPEECHDATA":
                case "INTERIOR_PROXY_ORDER_FILE":
                case "STREAMING_REQUEST_LISTS_FILE":
                case "CONDITIONAL_ANIMS_FILE":
                case "SCENARIO_INFO_FILE":
                case "PED_FIRST_PERSON_ALTERNATE_DATA":
                case "MOVE_NETWORK_DEFS":
                case "PEDSTREAM_FILE":
                case "PED_METADATA_FILE":
                case "PED_DAMAGE_APPEND_FILE":
                case "VEHICLEEXTRAS_FILE":
                case "ISLAND_HOPPER_FILE":
                case "ZONED_ASSET_FILE":
                case "CARCOLS_GEN9_FILE":
                case "CARMODCOLS_GEN9_FILE":
                case "COMMUNITY_STATS_FILE":
                case "GEN9_EXCLUSIVE_ASSETS_VEHICLES_FILE":
                case "GEN9_EXCLUSIVE_ASSETS_PEDS_FILE":
                case "SCALEFORM_DLC_FILE":
                case "DLC_SCRIPT_METAFILE":
                case "THROWNWEAPONINFO_FILE":
                case "PED_PERCEPTION_FILE":
                case "VEHICLE_CAMERA_OFFSETS_FILE":
                case "FRONTEND_MENU_FILE":
                case "LEADERBOARD_DATA_FILE":
                case "NETWORKOPTIONS_FILE":
                case "RADIO_FILE":
                case "MOTION_TASK_DATA_FILE":
                case "DEFAULT_TASK_DATA_FILE":
                case "MOUNT_TUNE_FILE":
                case "PED_BOUNDS_FILE":
                case "PED_HEALTH_FILE":
                case "PED_NAV_CAPABILITES_FILE":
                case "PED_COMPONENT_SETS_FILE":
                case "PED_COMPONENT_CLOTH_FILE":
                case "PED_IK_SETTINGS_FILE":
                case "PED_TASK_DATA_FILE":
                case "PED_SPECIAL_ABILITIES_FILE":
                case "DISPATCH_DATA_FILE":
                case "DEFORMABLE_OBJECTS_FILE":
                case "TUNABLE_OBJECTS_FILE":
                case "FIRINGPATTERNS_FILE":
                case "MOTIVATIONS_FILE":
                case "PED_BRAWLING_STYLE_FILE":
                case "AMBIENT_PED_MODEL_SET_FILE":
                case "AMBIENT_PROP_MODEL_SET_FILE":
                case "AMBIENT_VEHICLE_MODEL_SET_FILE":
                case "LADDER_METADATA_FILE":
                case "CAMERA_METADATA_FILE":
                case "PLAYER_CARD_SETUP":
                case "ACTION_TABLE_DEFINITIONS":
                case "ACTION_TABLE_RESULTS":
                case "ACTION_TABLE_IMPULSES":
                case "ACTION_TABLE_INTERRELATIONS":
                case "ACTION_TABLE_HOMINGS":
                case "ACTION_TABLE_DAMAGES":
                case "ACTION_TABLE_STRIKE_BONES":
                case "ACTION_TABLE_RUMBLES":
                case "ACTION_TABLE_BRANCHES":
                case "ACTION_TABLE_STEALTH_KILLS":
                case "ACTION_TABLE_VFX":
                case "ACTION_TABLE_FACIAL_ANIM_SETS":
                case "CONTROLLER_LABELS_FILE":
                case "CONTROLLER_LABELS_FILE_360":
                case "CONTROLLER_LABELS_FILE_PS3":
                case "CONTROLLER_LABELS_FILE_PS3_JPN":
                case "CONTROLLER_LABELS_FILE_ORBIS":
                case "CONTROLLER_LABELS_FILE_ORBIS_JPN":
                case "CONTROLLER_LABELS_FILE_DURANGO":
                    EnableFile(dataFile);
                    break;
                #endregion


                default:
                    break;
            }


        }


        private void InvalidateRpfFile(Rpf7DataFile dataFile, bool mapChangeSet)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            SplitPathString(filename, out var deviceName, out var filepath);
            var entry = GetDevice(deviceName).MapLookup(filepath);
            if (entry == null)
            { return; }

            if (entry is Rpf7FileEntry ae)
            {
                if (FileManager.ArchiveDict.TryGetValue(ae.Path, out var rpf))
                {


                    if (deviceName != "platform")
                    {
                        if (!filepath.StartsWith("x64/"))
                        { }
                        filepath = filepath.Substring(4);
                    }
                    MapRpfFiles.Remove(filepath);


                }
                else
                { }
            }
            else
            { }
        }
        private void EnableRpfFile(Rpf7DataFile dataFile, bool mapChangeSet)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            SplitPathString(filename, out var deviceName, out var filepath);
            var entry = GetDevice(deviceName).MapLookup(filepath);
            if (entry == null)
            { return; }

            Core.Engine.Console.Write("GTA5.EnableRpfFile", entry.Path);

            if (entry is Rpf7FileEntry ae)
            {
                if (FileManager.ArchiveDict.TryGetValue(ae.Path, out var rpf))
                {
                    EnabledRpfFiles.Add(rpf as Rpf7File);



                    if (deviceName != "platform")
                    {
                        if (!filepath.StartsWith("x64/"))
                        { }
                        filepath = filepath.Substring(4);
                    }
                    if (!MapRpfFiles.TryGetValue(filepath, out var filelist))
                    {
                        filelist = new List<Rpf7File>(2);
                        MapRpfFiles[filepath] = filelist;
                    }
                    filelist.Add(rpf as Rpf7File);


                }
                else
                { }
            }
            else
            { }

        }
        private void EnableOverlayInfoFile(Rpf7DataFile dataFile)
        {
            var file = MetaLoad(dataFile.filename);
            if (file == null)
            { return; }

            var overlayInfos = file.GetBags(0x8B2683C8);//"overlayInfos"
            if (overlayInfos == null)
            { return; }

            foreach (var overlayInfo in overlayInfos)
            {
                var oi = new Rpf7OverlayInfo(overlayInfo);
                var oics = oi.changeSet?.ToLowerInvariant();
                var ocsg = oi.changeSetGroupToExecuteWith;
                if (ocsg == null)
                {
                    ocsg = "GROUP_MAP";//is this right?
                }
                if (ocsg != null)
                {
                    if (ContentChangeSetGroups.TryGetValue(ocsg, out var csg))
                    {
                        var upd = true;
                        if (csg.OverlayInfos.TryGetValue(oi.nameId, out var exoi))
                        {
                            if (oi.version < exoi.version)
                            {
                                upd = false;
                            }
                        }
                        if (upd)
                        {
                            csg.OverlayInfos[oi.nameId] = oi;

                            if (!ContentChangeSets.TryGetValue(oics, out oi.ChangeSet))
                            {
                                ////this probably isn't necessary as these changesets are empty/nonexistent
                                //var newchangeset = new Rpf7ContentChangeSet();
                                //newchangeset.changeSetName = oi.changeSet;
                                //ContentChangeSets[oics] = newchangeset;
                                //oi.ChangeSet = newchangeset;
                            }
                        }
                    }
                    else
                    { }
                }
                else
                {
                    if (!ContentChangeSets.TryGetValue(oics, out oi.ChangeSet))
                    { } //what to do with changesets not found??
                }
            }

        }
        private void EnableExtraFolderMountFile(Rpf7DataFile dataFile)
        {
            var file = MetaLoad(dataFile.filename);
            if (file == null)
            { return; }

            var FolderMounts = file.GetBags(0xE1E4F10);//"FolderMounts"
            if (FolderMounts == null)
            { return; }

            foreach (var folderMount in FolderMounts)
            {
                var type = folderMount.GetString(0x3165B05D);//"type"
                var path = folderMount.GetString(0xAD8A7AB5);//"path"
                var mountAs = folderMount.GetString(0xD4BDA35);//"mountAs"
                var platform = folderMount.GetString(0x2FBE482D);//"platform"
                var devicePathResolver = folderMount.GetBag(0x6A583158);//"devicePathResolver"
                if (devicePathResolver != null)
                {
                    var FilePath = devicePathResolver.GetString(0x4D75AE24);//"FilePath"
                    var OrderType = devicePathResolver.GetString(0x72C3330A);//"OrderType"
                    if (devicePathResolver.Class.Fields.Length > 2)
                    { }
                    switch (OrderType)
                    {
                        //case "DOT_FIRST":
                        //    break;
                        default:
                            break;
                    }
                    //what to do with this..?
                }

                if (folderMount.Class.Fields.Length > 4)
                { }

                SplitPathString(mountAs, out var deviceName, out var filePath);
                if (!string.IsNullOrEmpty(filePath))
                { }

                switch (type)
                {
                    case "SExtraFolderMount":
                        break;
                    default:
                        break;
                }
                switch (platform)
                {
                    case null:
                    case "durango":
                    case "orbis":
                    case "x64":
                        break;
                    default:
                        break;
                }

                path = SanitizeFilePath(path);
                if (!path.EndsWith("/")) path = path + "/";

                var device = GetDevice(deviceName);
                device.AddExtraMapping(path);
            }

        }
        private void EnableGtxdFile(Rpf7DataFile dataFile, bool mapChangeSet)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            var entry = MapLookup(filename) as Rpf7FileEntry;
            if (entry == null)
            { return; }

            Core.Engine.Console.Write("GTA5.EnableGtxdFile", entry.Path);

            EnableGtxdFile(entry);

        }
        private void EnableFile(Rpf7DataFile dataFile)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            var entry = MapLookup(filename) as Rpf7FileEntry;
            if (entry == null)
            { return; }

            if (EnabledDataFiles.TryGetValue(dataFile.fileType, out var flist) == false)
            {
                flist = new List<Rpf7FileEntry>();
                EnabledDataFiles[dataFile.fileType] = flist;
            }

            flist.Add(entry);

        }

        private void EnableYmfFile(Rpf7FileEntry fe)
        {
            Core.Engine.Console.Write("GTA5.EnableYmfFile", fe.Path);

            var manifest = FileManager.LoadDataBagPack(fe)?.Bag;
            if (manifest != null)
            {
                LoadTxdRelationships(manifest);
                LoadHDTxdBindings(manifest);
                LoadMapDataGroups(manifest);
                LoadInteriors(manifest);

                var imapDependencies = manifest.GetBags(0x2BDA143F);//"imapDependencies"
                var imapDependencies_2 = manifest.GetBags(0xDD4C5CCC);//"imapDependencies_2"
                var itypDependencies_2 = manifest.GetBags(0xD2611C99);//"itypDependencies_2"

            }
            else
            { }
        }
        private void EnableGtxdFile(Rpf7FileEntry fe)
        {
            Core.Engine.Console.Write("GTA5.EnableGtxdFile", fe.Path);

            var gtxd = FileManager.LoadDataBagPack(fe)?.Bag;
            if (gtxd != null)
            {
                LoadTxdRelationships(gtxd);
            }
            else
            { }
        }
        private void EnableYtypFile(Rpf7FileEntry fe)
        {
            Core.Engine.Console.Write("GTA5.EnableYtypFile", fe.Path);

            var data = FileManager.EnsureFileData(fe, null);
            AllYtypsData[fe] = data;

            var ytyp = FileManager.LoadDataBagPack(fe, data);
            if (ytyp != null)
            {
                LoadArchetypes(ytyp);

                //var txdRelationships = typ.GetBags(0x69ADF93);//"txdRelationships" (not used)
                //if (txdRelationships != null)
                //{ }
            }
            else
            { }
        }



        private void LoadTxdRelationships(DataBag2 container)
        {
            var txdRelationships = container.GetBags(0x69ADF93);//"txdRelationships"
            if (txdRelationships != null)
            {
                foreach (var txdRelationship in txdRelationships)
                {
                    var parent = txdRelationship.GetString(0xA99C4651);//"parent"
                    var child = txdRelationship.GetString(0x33EC6B5);//"child"
                    var phash = JenkHash.GenHash(parent.ToLowerInvariant());
                    var chash = JenkHash.GenHash(child.ToLowerInvariant());
                    if (GtxdHierarchy.ContainsKey(chash))
                    { }
                    GtxdHierarchy[chash] = phash;
                }
            }
            else
            { }
        }
        private void LoadHDTxdBindings(DataBag2 container)
        {
            var HDTxdBindingArray = container.GetBags(0xF78AFB23);//"HDTxdBindingArray"
            if (HDTxdBindingArray != null)
            {
                foreach (var hdTxdAssetBinding in HDTxdBindingArray)
                {
                    var assetType = hdTxdAssetBinding.GetInt32(0x69004B2);//"assetType"
                    var targetAsset = hdTxdAssetBinding.GetString(0x277DCAE0);//"targetAsset"
                    var HDTxd = hdTxdAssetBinding.GetString(0x64DD3030);//"HDTxd"

                    if ((assetType >= 0) && (assetType < 4))
                    {
                        var t = JenkHash.GenHash(targetAsset.ToLowerInvariant());
                        var h = JenkHash.GenHash(HDTxd.ToLowerInvariant());
                        HDTxdBindings[assetType][t] = h;
                    }
                    else
                    { }

                    //switch (assetType)
                    //{
                    //    case 0://AT_TXD
                    //    case 1://AT_DRB
                    //    case 2://AT_DWD
                    //    case 3://AT_FRG
                    //        break;
                    //    default:
                    //        break;
                    //}

                }
            }
            else
            { }
        }
        private void LoadMapDataGroups(DataBag2 container)
        {
            var MapDataGroups = container.GetBags(0xB52CAE23);//"MapDataGroups"
            if (MapDataGroups != null)
            {
                foreach (var mapDataGroup in MapDataGroups)
                {
                    var Name = mapDataGroup.GetHash(0xACEC22BE);//"Name"
                    var addToDict = true;
                    if (MapDataGroupManifest.TryGetValue(Name, out var exgroup))
                    {
                        var cbnds = mapDataGroup.GetArray<JenkHash>(0xC496E4A8);//"Bounds"
                        var exbnds = exgroup.GetArray<JenkHash>(0xC496E4A8);//"Bounds"
                        if ((cbnds == null) && (exbnds != null))
                        {
                            addToDict = false;//don't overwrite an existing map data group which has bounds specified - there are many of these for some reason
                        }
                    }
                    if (addToDict)
                    {
                        MapDataGroupManifest[Name] = mapDataGroup;
                    }
                }
            }
        }
        private void LoadInteriors(DataBag2 container)
        {
            var Interiors = container.GetBags(0x38767A8F);//"Interiors"
            if (Interiors != null)
            {
                foreach (var interior in Interiors)
                {
                    var Name = interior.GetHash(0xACEC22BE);//"Name"
                    var Bounds = interior.GetArray<JenkHash>(0xC496E4A8);//"Bounds"
                    if (Bounds != null)
                    {
                        foreach (var bound in Bounds)
                        {
                            InteriorBoundsLookup[bound] = Name;
                        }
                    }
                    InteriorManifest[Name] = interior;
                }
            }
        }
        private void LoadArchetypes(DataBagPack ytyp)
        {
            var container = ytyp?.Bag;
            var archetypes = container?.GetBags(0x18A3B1B);//"archetypes"
            if (archetypes != null)
            {
                foreach (var arch in archetypes)
                {
                    var name = arch.GetHash(0xE6E17F14);//"name"
                    AllArchetypes[name] = arch;
                    arch.Owner = ytyp;//this is needed so we can know the ytyp each archetype is in
                }
            }
            else
            { }
        }

        private void LoadCacheFile(string path)
        {
            var entry = MapLookup(path) as Rpf7FileEntry;
            if (entry == null)
            { return; }//mpchristmas2017_4067028238_cache_y.dat hits here - missing?

            var data = FileManager.EnsureFileData(entry, null);
            if (data == null)
            { return; }

            AllYchsData[entry] = data;

            var cache = new CacheDatFile();
            cache.Load(data, entry);

            LoadCacheFile(cache);
        }
        private void LoadCacheFile(CacheDatFile cache)
        {
            if (cache.BoundsStore != null)
            {
                foreach (var item in cache.BoundsStore)
                {
                    if (BoundsCache.ContainsKey(item.Name))
                    { }
                    BoundsCache[item.Name] = item;
                }
            }
            if (cache.MapDataStore != null)
            {
                foreach (var item in cache.MapDataStore)
                {
                    if (MapDataCache.ContainsKey(item.Name))
                    { }
                    MapDataCache[item.Name] = item;
                }
            }
            if (cache.InteriorProxy != null)
            {
                foreach (var item in cache.InteriorProxy)
                {
                    if (InteriorProxyCache.ContainsKey(item.Parent))
                    { }
                    InteriorProxyCache[item.Parent] = item;
                }
            }
        }


    }
    public class Rpf7DataFileDevice
    {
        public Rpf7DataFileMgr DataFileMgr;
        public Rpf7FileManager FileManager;
        public string Name;
        public Dictionary<string, Rpf7Entry> MainMap = new Dictionary<string, Rpf7Entry>();
        public List<string> ExtraMap = new List<string>();


        public Rpf7DataFileDevice(Rpf7DataFileMgr dfm, string name)
        {
            DataFileMgr = dfm;
            FileManager = dfm.FileManager;
            Name = name;
        }


        public void MountRpfEntries(string path, bool forceRoot = false, string subPath = "")
        {
            if (string.IsNullOrEmpty(path)) return;
            if (FileManager.ArchiveDict.TryGetValue(path, out var archive))
            {
                var apath = archive.Path;
                var apathr = apath.Replace('\\', '/').Substring(0, apath.Length - 4);//trim off .rpf
                var aridx = apathr.IndexOf('/');
                if ((forceRoot == false) && (aridx >= 0)) apathr = apathr.Substring(aridx + 1) + "/";
                else apathr = "";
                var apl = apath.Length + 1;

                if (!string.IsNullOrEmpty(subPath))
                {
                    apl = subPath.Length + 1;
                }

                foreach (var e in archive.AllEntries)
                {
                    if (e is Rpf7FileEntry entry)
                    {
                        var pl = entry.PathLower.Replace('\\', '/');
                        var fpath = apathr + pl.Substring(apl);
                        
                        if (MainMap.TryGetValue(fpath, out var exentry))
                        { }//duplicate cutsobjects.rpf hits here... also credits.ymt in update2.rpf
                        MainMap[fpath] = entry;
                    }
                }
            }
            else
            {
                //shouldn't get here
            }
        }
        public void ReMountEntries(string path)
        {
            //var entry = DataFileMgr.MapLookup(path);
            //if (entry is Rpf7DirectoryEntry dir)
            //{
            //    var archive = dir.Archive;
            //    MountRpfEntries(archive.Path);
            //}
            //else
            {
                ExtraMap.Insert(0, path + "/");
            }
        }


        public Rpf7Entry MapLookupMain(string path)
        {
            if (MainMap.TryGetValue(path, out var entry)) return entry;
            return null;
        }
        public Rpf7Entry MapLookup(string fileName)
        {

            for (int n = ExtraMap.Count - 1; n >= 0; n--)
            {
                var extra = ExtraMap[n];
                var path1 = extra + fileName;
                var file1 = DataFileMgr.MapLookup(path1);
                if (file1 != null)
                {
                    return file1;
                }
            }


            var result = MapLookupMain(fileName);
            if (result != null)
            {
                return result;
            }

            var idx = fileName.IndexOf(".rpf");
            if (idx != -1)
            {
                var rpfname = fileName.Substring(0, idx + 4);
                var rpfentry = MapLookupMain(rpfname);
                if (rpfentry != null)
                {
                    if (fileName.Length < idx + 5)
                    {
                        return rpfentry;
                    }
                    fileName = fileName.Substring(idx + 5);

                    if (rpfentry is Rpf7BinaryFileEntry bfe)
                    {
                        if (FileManager.ArchiveDict.TryGetValue(bfe.PathLower, out var archive))
                        {
                            var apl = archive.Path.Length + 1;
                            foreach (var entry in archive.AllEntries)//this is bad, really should recurse thru directories to find the file!
                            {
                                if (entry is Rpf7FileEntry fe)
                                {
                                    var path = fe.PathLower.Substring(apl).Replace('\\', '/');
                                    if (path == fileName)
                                    {
                                        return fe;
                                    }
                                }
                            }
                        }
                    }
                }
                else
                { }
                return null; //vehicles_mp.rpf (doesn't exist?), also script.rpf
            }
            else
            {
                return null;
            }
        }


        public void AddExtraMapping(string path)
        {
            ExtraMap.Add(path);
        }


        public override string ToString()
        {
            return Name + ": " + MainMap.Count.ToString() + " entries";
        }
    }
    public class Rpf7DataPack
    {
        public string Name;
        public string Path;
        public string DlcListPath;
        public DataBag2 SetupData;
        public DataBag2 DatFileContents;


        //fields from setup2.xml
        public string deviceName;
        public string datFile;
        public string timeStamp;
        public string nameHash;
        public string type;
        public bool isLevelPack;
        public int order;
        public int minorOrder;
        public int subPackCount;
        public Dictionary<string, string[]> contentChangeSetGroups;

        //fields from content.xml ("datFile")
        public object disabledFiles;
        public DataBag2[] includedXmlFiles;
        public string[] includedDataFiles;
        public Dictionary<string, Rpf7DataFile> dataFiles;
        public Dictionary<string, Rpf7ContentChangeSet> contentChangeSets;
        public object patchFiles;
        public string[] allowedFolders;


        public Rpf7DataPack(string name)
        {
            Name = name;
        }
        public Rpf7DataPack(string path, DataBag2 setupData)
        {
            Path = path;
            SetupData = setupData;
            deviceName = setupData.GetString(0x6A9E7997);//"deviceName"
            datFile = setupData.GetString(0x2270F8B2);//"datFile"
            timeStamp = setupData.GetString(0xCF39CE5);//"timeStamp"
            nameHash = setupData.GetString(0x97CFED26);//"nameHash"
            type = setupData.GetString(0x3165B05D);//"type"
            isLevelPack = setupData.GetBoolean(0xF0DF9B00);//"isLevelPack"
            order = setupData.GetInt32(0x458F864B);//"order"
            minorOrder = setupData.GetInt32(0x9DC6F0C0);//"minorOrder"
            subPackCount = setupData.GetInt32(0x403C53D0);//"subPackCount"
            var contentChangeSetGroupsData = setupData.GetBags(0x14D2E343);//"contentChangeSetGroups"
            if (contentChangeSetGroupsData != null)
            {
                contentChangeSetGroups = new Dictionary<string, string[]>();
                foreach (var contentChangeSetGroupData in contentChangeSetGroupsData)
                {
                    var nameHash = contentChangeSetGroupData.GetString(0xDF144583);//"NameHash"
                    var contentChangeSets = contentChangeSetGroupData.GetArray<string>(0xD34A932D);//"ContentChangeSets"
                    if (!string.IsNullOrEmpty(nameHash))
                    {
                        contentChangeSetGroups[nameHash] = contentChangeSets;
                    }
                    if (contentChangeSets == null)
                    { }
                }
            }
            else
            { }
            Name = nameHash;
        }

        public void LoadDatFileContent(Rpf7DataFileMgr dfm, DataBag2 content)
        {
            DatFileContents = content;
            disabledFiles = content.Get(0xB9670ADE);//"disabledFiles"
            includedXmlFiles = content.GetBags(0xC38F6DB2);//"includedXmlFiles"
            includedDataFiles = content.GetArray<string>(0x8C588F35);//"includedDataFiles"
            patchFiles = content.Get(0xD20E15A8);//"patchFiles"
            allowedFolders = content.GetArray<string>(0xDA7749A3);//"allowedFolders"
            var _dataFiles = content.GetBags(0xF83AC9E3);//"dataFiles"
            var _contentChangeSets = content.GetBags(0x24A382B4);//"contentChangeSets"
            dataFiles = new Dictionary<string, Rpf7DataFile>();
            contentChangeSets = new Dictionary<string, Rpf7ContentChangeSet>();


            if (includedXmlFiles != null)
            {
                foreach (var includedXmlFile in includedXmlFiles)
                {
                    var xi = includedXmlFile.GetBag(0x671ED6FB);//"xi:include"
                    if (xi != null)
                    {
                        var href = xi.GetString(0x8E926F4B);//"href"
                        var file = dfm.MetaLoad(href.ToLowerInvariant());
                        if (file != null)
                        {
                            var incl_dataFiles = file.GetBags(0xF83AC9E3);//"dataFiles"
                            if (incl_dataFiles != null)
                            {
                                foreach (var dataFile in incl_dataFiles)
                                {
                                    var df = new Rpf7DataFile(dataFile);
                                    if (!string.IsNullOrEmpty(df.filename))
                                    {
                                        if (dataFiles.ContainsKey(df.filename))
                                        { }
                                        dataFiles[df.filename] = df;
                                    }
                                }
                            }
                            else
                            { }
                        }
                        else
                        { }
                    }
                }
            }
            if (includedDataFiles != null)
            {
                foreach (var includedDataFile in includedDataFiles)
                {
                    var file = dfm.MetaLoad(includedDataFile);
                    if (file != null)
                    {
                        var incl_dataFiles = file.GetBags(0xF83AC9E3);//"dataFiles"
                        if (incl_dataFiles != null)
                        {
                            foreach (var dataFile in incl_dataFiles)
                            {
                                var df = new Rpf7DataFile(dataFile);
                                if (!string.IsNullOrEmpty(df.filename))
                                {
                                    if (dataFiles.ContainsKey(df.filename))
                                    { }
                                    dataFiles[df.filename] = df;
                                }
                            }
                        }
                        else
                        { }
                    }
                    else
                    { }
                }
            }
            if (_dataFiles != null)
            {
                foreach (var dataFile in _dataFiles)
                {
                    var df = new Rpf7DataFile(dataFile);
                    if (!string.IsNullOrEmpty(df.filename))
                    {
                        if (dataFiles.ContainsKey(df.filename))
                        { }//"dlc_mpBusiness2CRC:/common/data/mp_f_freemode_01_business2_shop.meta"   hits here
                        dataFiles[df.filename] = df;
                    }
                }
            }
            if (_contentChangeSets != null)
            {
                foreach (var contentChangeSet in _contentChangeSets)
                {
                    var cc = new Rpf7ContentChangeSet(this, contentChangeSet);
                    if (!string.IsNullOrEmpty(cc.changeSetName))
                    {
                        contentChangeSets[cc.changeSetName.ToLowerInvariant()] = cc;
                    }
                }
            }



            if (!(disabledFiles is string))
            { }
            if (!(patchFiles is string) && (patchFiles != null))
            { }

        }

        public override string ToString()
        {
            return Name;
        }
    }
    public class Rpf7DataFile
    {
        public DataBag2 _dataFile;
        public string filename;
        public string fileType;
        public string contents;
        public bool overlay;
        public bool disabled;
        public bool persistent;
        public bool locked;
        public bool loadCompletely;
        public string platform;
        public bool patchFile;
        public string installPartition;
        public bool enforceLsnSorting;

        public Rpf7DataFile(DataBag2 dataFile)
        {
            _dataFile = dataFile;
            filename = dataFile.GetString(0x40CA983A);//"filename"
            fileType = dataFile.GetString(0x149281CE);//"fileType"
            contents = dataFile.GetString(0x2E85D584);//"contents"
            overlay = dataFile.GetBoolean(0x383BEA5E);//"overlay"
            disabled = dataFile.GetBoolean(0x994EDFE1);//"disabled"
            persistent = dataFile.GetBoolean(0xF9555DE7);//"persistent"
            locked = dataFile.GetBoolean(0x91ECDD31);//"locked"
            loadCompletely = dataFile.GetBoolean(0x2A85FB49);//"loadCompletely"
            platform = dataFile.GetString(0x2FBE482D);//"platform"
            patchFile = dataFile.GetBoolean(0x0EB68F8D);//"patchFile"
            installPartition = dataFile.GetString(0xCF20534B);//"installPartition"
            enforceLsnSorting = dataFile.GetBoolean(0xEB66DF66);//"enforceLsnSorting"


            switch (contents)
            {
                case null:
                case "CONTENTS_MAP":
                case "CONTENTS_LODS":
                case "CONTENTS_GTXD":
                case "CONTENTS_PEDS":
                case "CONTENTS_PROPS":
                case "CONTENTS_VEHICLES":
                case "CONTENTS_CUTSCENE":
                case "CONTENTS_ANIMATION":
                case "CONTENTS_DLC_MAP_DATA":
                    break;
                default:
                    break;
            }
            switch (installPartition)
            {
                case null:
                case "PARTITION_0":
                case "PARTITION_1":
                case "PARTITION_2":
                    break;
                default:
                    break;
            }

            foreach (var fld in dataFile.Class.Fields)
            {
                switch (fld.Name)
                {
                    case 0x40ca983a://"filename"
                    case 0x149281ce://"fileType"
                    case 0x2e85d584://"contents"
                    case 0x383bea5e://"overlay"
                    case 0x994edfe1://"disabled"
                    case 0xf9555de7://"persistent"
                    case 0x91ecdd31://"locked"
                    case 0x2a85fb49://"loadCompletely"
                    case 0x2fbe482d://"platform"
                    case 0x0eb68f8d://"patchFile"
                    case 0xcf20534b://"installPartition"
                    case 0xeb66df66://"enforceLsnSorting"
                        break;
                    default:
                        break;
                }
            }

        }

    }
    public class Rpf7ContentChangeSetGroup
    {
        public List<Rpf7ContentChangeSet> ChangeSets = new List<Rpf7ContentChangeSet>();
        public Dictionary<string, Rpf7OverlayInfo> OverlayInfos = new Dictionary<string, Rpf7OverlayInfo>();

        public List<Rpf7ContentChangeSet> GetAllChangeSets()
        {
            var list = new List<Rpf7ContentChangeSet>();
            list.AddRange(ChangeSets);
            foreach (var kvp in OverlayInfos)
            {
                if (kvp.Value.ChangeSet != null)
                {
                    if (!list.Contains(kvp.Value.ChangeSet))//this isn't ideal...
                    {
                        list.Add(kvp.Value.ChangeSet);
                    }
                    else
                    { }
                }
                else
                { }
            }
            return list;
        }


    }
    public class Rpf7ContentChangeSet
    {
        public Rpf7DataPack DataPack;
        public DataBag2 _contentChangeSet;
        public string changeSetName;
        public object filesToInvalidate;
        public object filesToDisable;
        public string[] filesToEnable;
        public DataBag2 executionConditions;
        public List<Rpf7MapChangeSetData> mapChangeSetData;
        public object txdToLoad;
        public object txdToUnload;
        public object residentResources;
        public object unregisterResources;
        public bool requiresLoadingScreen;
        public string loadingScreenContext;
        public bool useCacheLoader;
        public string associatedMap;
        public string platform;


        public Rpf7ContentChangeSet() { }
        public Rpf7ContentChangeSet(Rpf7DataPack dataPack, DataBag2 contentChangeSet)
        {
            DataPack = dataPack;
            _contentChangeSet = contentChangeSet;
            changeSetName = contentChangeSet.GetString(0xD7B2838B);//"changeSetName"
            filesToInvalidate = contentChangeSet.Get(0xE2D5E830);//"filesToInvalidate"
            filesToDisable = contentChangeSet.Get(0xC65D92AE);//"filesToDisable"
            filesToEnable = contentChangeSet.GetArray<string>(0x9017AFD6);//"filesToEnable"
            executionConditions = contentChangeSet.GetBag(0x12A39FB3);//"executionConditions"
            txdToLoad = contentChangeSet.Get(0x1BC0ED1C);//"txdToLoad"
            txdToUnload = contentChangeSet.Get(0x8D684C15);//"txdToUnload"
            residentResources = contentChangeSet.Get(0x4E340F9);//"residentResources"
            unregisterResources = contentChangeSet.Get(0x3642445B);//"unregisterResources"
            requiresLoadingScreen = contentChangeSet.GetBoolean(0xBADD9405);//"requiresLoadingScreen"
            loadingScreenContext = contentChangeSet.GetString(0x3658CD1E);//"loadingScreenContext"
            useCacheLoader = contentChangeSet.GetBoolean(0x897A7A39);//"useCacheLoader"
            var _mapChangeSetData = contentChangeSet.GetBags(0x30965039);//"mapChangeSetData"
            associatedMap = contentChangeSet.GetString(0x5614B5C5);//"associatedMap"
            platform = contentChangeSet.GetString(0x2FBE482D);//"platform"

            if (executionConditions != null)
            {
                var activeChangesetConditions = executionConditions.GetString(0x24DC695C);//"activeChangesetConditions"
                var genericConditions = executionConditions.GetString(0x7FA7CBE6);//"genericConditions"
                switch (genericConditions)
                {
                    case "":
                    case "$level=MO_JIM_L11":
                        break;
                    default:
                        break;
                }
                switch (activeChangesetConditions)
                {
                    case null:
                    case "":
                        break;
                    default:
                        break;
                }
                if (executionConditions.Class.Fields.Length > 2)
                { }
            }
            if (_mapChangeSetData != null)
            {
                mapChangeSetData = new List<Rpf7MapChangeSetData>();
                foreach (var mapChangeSet in _mapChangeSetData)
                {
                    var mc = new Rpf7MapChangeSetData(mapChangeSet);
                    mapChangeSetData.Add(mc);
                }
            }
            switch (associatedMap)
            {
                case null:
                case "":
                    break;
                default:
                    break;
            }
            switch (platform)
            {
                case null:
                case "ps4|xboxone":
                case "x64":
                    break;
                default:
                    break;
            }

            if (!(filesToInvalidate is string) && (filesToInvalidate != null))
            { }
            if (!(filesToDisable is string) && (filesToDisable != null))
            { }
            if (!(txdToLoad is string) && (txdToLoad != null))
            { }
            if (!(txdToUnload is string) && (txdToUnload != null))
            { }
            if (!(residentResources is string) && (residentResources != null))
            { }
            if (!(unregisterResources is string) && (unregisterResources != null))
            { }
            if (contentChangeSet.Class.Fields.Length > 13)
            { }


            foreach (var fld in contentChangeSet.Class.Fields)
            {
                switch (fld.Name)
                {
                    case 0xd7b2838b://"changeSetName"
                    case 0xe2d5e830://"filesToInvalidate"
                    case 0xc65d92ae://"filesToDisable"
                    case 0x9017afd6://"filesToEnable"
                    case 0x12a39fb3://"executionConditions"
                    case 0x30965039://"mapChangeSetData"
                    case 0x1bc0ed1c://"txdToLoad"
                    case 0x8d684c15://"txdToUnload"
                    case 0x04e340f9://"residentResources"
                    case 0x3642445b://"unregisterResources"
                    case 0xbadd9405://"requiresLoadingScreen"
                    case 0x3658cd1e://"loadingScreenContext"
                    case 0x897a7a39://"useCacheLoader"
                    case 0x5614b5c5://"associatedMap"
                    case 0x2fbe482d://"platform"
                        break;
                    default:
                        break;
                }
            }

        }

        public override string ToString()
        {
            return changeSetName;
        }
    }
    public class Rpf7MapChangeSetData
    {
        public DataBag2 _mapChangeSetData;
        public string associatedMap;
        public string[] filesToInvalidate;
        public object filesToDisable;
        public string[] filesToEnable;
        public object txdToLoad;
        public object txdToUnload;
        public object residentResources;
        public object unregisterResources;

        public Rpf7MapChangeSetData(DataBag2 mapChangeSet)
        {
            _mapChangeSetData = mapChangeSet;
            associatedMap = mapChangeSet.GetString(0x5614B5C5);//"associatedMap"
            filesToInvalidate = mapChangeSet.GetArray<string>(0xE2D5E830);//"filesToInvalidate"
            filesToDisable = mapChangeSet.Get(0xC65D92AE);//"filesToDisable"
            filesToEnable = mapChangeSet.GetArray<string>(0x9017AFD6);//"filesToEnable"
            txdToLoad = mapChangeSet.Get(0xC65D92AE);//"txdToLoad"
            txdToUnload = mapChangeSet.Get(0xC65D92AE);//"txdToUnload"
            residentResources = mapChangeSet.Get(0xC65D92AE);//"residentResources"
            unregisterResources = mapChangeSet.Get(0xC65D92AE);//"unregisterResources"

            if ((associatedMap != "MO_JIM_L11") && (associatedMap != ""))
            { }
            if (!(filesToDisable is string) && (filesToDisable != null))
            { }
            if (!(txdToLoad is string) && (txdToLoad != null))
            { }
            if (!(txdToUnload is string) && (txdToUnload != null))
            { }
            if (!(residentResources is string) && (residentResources != null))
            { }
            if (!(unregisterResources is string) && (unregisterResources != null))
            { }
            if (mapChangeSet.Class.Fields.Length > 8)
            { }

            foreach (var fld in mapChangeSet.Class.Fields)
            {
                switch (fld.Name)
                {
                    case 0x5614b5c5://"associatedMap"
                    case 0xe2d5e830://"filesToInvalidate"
                    case 0xc65d92ae://"filesToDisable"
                    case 0x9017afd6://"filesToEnable"
                    case 0x1bc0ed1c://"txdToLoad"
                    case 0x8d684c15://"txdToUnload"
                    case 0x04e340f9://"residentResources"
                    case 0x3642445b://"unregisterResources"
                        break;
                    default:
                        break;
                }
            }

        }
    }
    public class Rpf7OverlayInfo
    {
        public string nameId;
        public string changeSet;
        public int version;
        public string changeSetGroupToExecuteWith;

        public Rpf7ContentChangeSet ChangeSet;

        public Rpf7OverlayInfo(DataBag2 overlayInfo)
        {
            nameId = overlayInfo.GetString(0xA05516F);//"nameId"
            changeSet = overlayInfo.GetString(0x33EFBD82);//"changeSet"
            version = overlayInfo.GetInt32(0x68C27E33);//"version"
            changeSetGroupToExecuteWith = overlayInfo.GetString(0xDA7724AA);//"changeSetGroupToExecuteWith"
        }
    }
    public class Rpf7LevelData
    {
        public DataBag2 _levelData;
        public string cFriendlyName;
        public string cTitle;
        public string cFilename;
        public string cBugstarName;

        public Rpf7LevelData(DataBag2 levelData)
        {
            _levelData = levelData;
            cFriendlyName = levelData.GetString(0x7BCCE6D3);
            cTitle = levelData.GetString(0x31B69372);
            cFilename = levelData.GetString(0xE01F1D17);
            cBugstarName = levelData.GetString(0xECACB34B);
        }

    }


    public class Rpf7Schemas
    {
        private Dictionary<JenkHash, List<DataSchemaClass>> AllClasses = new Dictionary<JenkHash, List<DataSchemaClass>>();
        private Dictionary<JenkHash, List<DataSchemaEnum>> AllEnums = new Dictionary<JenkHash, List<DataSchemaEnum>>();
        private Dictionary<JenkHash, Rsc7MetaClass> RscClasses = new Dictionary<JenkHash, Rsc7MetaClass>();
        private Dictionary<JenkHash, Rsc7MetaEnum> RscEnums = new Dictionary<JenkHash, Rsc7MetaEnum>();
        private Dictionary<JenkHash, PsoStructureInfo> PsoClasses = new Dictionary<JenkHash, PsoStructureInfo>();
        private Dictionary<JenkHash, PsoEnumInfo> PsoEnums = new Dictionary<JenkHash, PsoEnumInfo>();

        public void AddSchema(DataBag2 root)
        {
            var bo = root.Owner;
            if (bo is Rsc7Meta rsc)
            {
                AddSchema(rsc);
            }
            else if (bo is PsoFile pso)
            {
                AddSchema(pso);
            }
            else if (bo is RbfFile rbf)
            { }
            else
            { }//shouldn't get here
        }
        private void AddSchema(Rsc7Meta rsc)
        {
            var classes = rsc.ClassRefs.Items;
            if (classes != null)
            {
                foreach (var cls in classes)
                {
                    AddClass(cls);
                }
            }
            var enums = rsc.EnumRefs.Items;
            if (enums != null)
            {
                foreach (var e in enums)
                {
                    AddEnum(e);
                }
            }
        }
        private void AddSchema(PsoFile pso)
        {
            if (pso.SchemaSection == null) return;
            var classes = pso.SchemaSection.Classes;
            if (classes != null)
            {
                foreach (var kvp in classes)
                {
                    AddClass(kvp.Value);
                }
            }
            var enums = pso.SchemaSection.Enums;
            if (enums != null)
            {
                foreach (var kvp in enums)
                {
                    AddEnum(kvp.Value);
                }
            }
        }
        private void AddClass(DataSchemaClass cls)
        {
            if (cls.Name < 0x10F) return;//key-value pairs get generated hashes in this range - ignore them
            if (AllClasses.TryGetValue(cls.Name, out var clslist) == false)
            {
                clslist = new List<DataSchemaClass>();
                AllClasses[cls.Name] = clslist;
            }
            var found = false;
            var ctyp = cls.GetType();
            foreach (var excls in clslist)
            {
                if (excls.GetType() != ctyp) continue;
                if (excls.CompareTo(cls) == true)
                {
                    found = true;
                    break;
                }
            }
            if (found == false)
            {
                clslist.Add(cls);
            }
        }
        private void AddEnum(DataSchemaEnum e)
        {
            if (AllEnums.TryGetValue(e.Name, out var elist) == false)
            {
                elist = new List<DataSchemaEnum>();
                AllEnums[e.Name] = elist;
            }
            var found = false;
            var etyp = e.GetType();
            foreach (var ee in elist)
            {
                if (ee.GetType() != etyp) continue;
                if (ee.CompareTo(e) == true)
                {
                    found = true;
                    break;
                }
            }
            if (found == false)
            {
                elist.Add(e);
            }
        }


        public void BuildSchemaXML()
        {
            var classes = new List<KeyValuePair<string, List<DataSchemaClass>>>();
            foreach (var kvp in AllClasses)
            {
                classes.Add(new KeyValuePair<string, List<DataSchemaClass>>(kvp.Key.Hex, kvp.Value));
            }
            //classes.Sort((a, b) => a.Key.CompareTo(b.Key));

            var enums = new List<KeyValuePair<string, List<DataSchemaEnum>>>();
            foreach (var kvp in AllEnums)
            {
                enums.Add(new KeyValuePair<string, List<DataSchemaEnum>>(kvp.Key.Hex, kvp.Value));
            }
            //enums.Sort((a, b) => a.Key.CompareTo(b.Key));



            var sb = new StringBuilder();
            sb.AppendLine(Xml.Header);
            sb.AppendLine("<Rpf7Schema>");
            sb.AppendLine(" <Classes>");
            var defxml = " Default=\"True\"";
            foreach (var kvp in classes)
            {
                sb.AppendLine($"  <Item Name=\"{kvp.Key}\">");
                Rsc7MetaClass rscdef = null;
                PsoStructureInfo psodef = null;
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var cls = kvp.Value[i];
                    if (cls is Rsc7MetaClass rsc)
                    {
                        var def = (rscdef == null);
                        if (def) rscdef = rsc;
                        def = def && (kvp.Value.Count > 1);
                        sb.AppendLine($"   <Rsc Key=\"{rsc.StructureKey}\" Size=\"{rsc.DataSize}\" Unk=\"{rsc.Unknown_8h}\"{(def ? defxml : "")}>");
                        var entries = rsc.EntriesRef.Items;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                var unkstr = (e.Unknown_9h != 0) ? $" Unk=\"{e.Unknown_9h}\"" : "";
                                var refstr = (e.ReferenceTypeIndex != 0) ? $" Ref=\"{e.ReferenceTypeIndex}\"" : "";
                                var typstr = (e.TypeName != 0) ? $" TypeName=\"{e.TypeName.Hex}\"" : "";
                                sb.AppendLine($"    <Item Name=\"{e.Name.Hex}\" Offset=\"{e.Offset}\" Type=\"{e.DataType}\"{unkstr}{refstr}{typstr}/>");
                            }
                        }
                        sb.AppendLine("   </Rsc>");
                    }
                    else if (cls is PsoStructureInfo pso)
                    {
                        var def = (psodef == null);
                        if (def) psodef = pso;
                        def = def && (kvp.Value.Count > 1);
                        sb.AppendLine($"   <Pso Size=\"{pso.DataSize}\"{(def ? defxml : "")}>");
                        var entries = pso.Entries;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                var unkstr = (e.Unk_5h != 0) ? $" Unk=\"{e.Unk_5h}\"" : "";
                                var refstr = (e.ReferenceKey != 0) ? $" Ref=\"{e.ReferenceKey.Hex}\"" : "";
                                sb.AppendLine($"    <Item Name=\"{e.Name.Hex}\" Offset=\"{e.Offset}\" Type=\"{e.DataType}\"{unkstr}{refstr}/>");
                            }
                        }
                        sb.AppendLine("   </Pso>");
                    }
                }
                sb.AppendLine($"  </Item>");
            }
            sb.AppendLine(" </Classes>");
            sb.AppendLine(" <Enums>");
            foreach (var kvp in enums)
            {
                sb.AppendLine($"  <Item Name=\"{kvp.Key}\">");
                Rsc7MetaEnum rscdef = null;
                PsoEnumInfo psodef = null;
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var enu = kvp.Value[i];
                    if (enu is Rsc7MetaEnum rsc)
                    {
                        var def = (rscdef == null);
                        if (def) rscdef = rsc;
                        def = def && (kvp.Value.Count > 1);
                        sb.AppendLine($"   <Rsc Key=\"{rsc.EnumKey}\"{(def ? defxml : "")}>");
                        var entries = rsc.EntriesRef.Items;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                sb.AppendLine($"    <Item Name=\"{e.Name.Hex}\" Value=\"{e.Value}\"/>");
                            }
                        }
                        sb.AppendLine("   </Rsc>");
                    }
                    else if (enu is PsoEnumInfo pso)
                    {
                        var def = (psodef == null);
                        if (def) psodef = pso;
                        def = def && (kvp.Value.Count > 1);
                        sb.AppendLine($"   <Pso{(def ? defxml : "")}>");
                        var entries = pso.Entries;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                sb.AppendLine($"    <Item Name=\"{e.Name.Hex}\" Value=\"{e.Value}\"/>");
                            }
                        }
                        sb.AppendLine("   </Pso>");
                    }

                }
                sb.AppendLine($"  </Item>");
            }
            sb.AppendLine(" </Enums>");
            sb.AppendLine("</Rpf7Schema>");
            var xml = sb.ToString();

            var doc = Xml.TryLoadXmlDocument(xml);

        }



        public void BuildSchemaFile()
        {
            //RSC 12345678 124 0 0
            //87654321 0 UnsignedInt 0 0 0
            //82736475 4 Float 0 0 0
            //
            //PSO 12345678 124
            //87654321 0 UInt 0 0
            //82736475 4 Float 0 0
            //

            RscClasses.Clear();
            RscEnums.Clear();
            PsoClasses.Clear();
            PsoEnums.Clear();


            var sb = new StringBuilder();
            foreach (var kvp in AllClasses)
            {
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var cls = kvp.Value[i];
                    //var clsname = JenkIndex.TryGetStringNoCollision(cls.Name);
                    if (cls is Rsc7MetaClass rsc)
                    {
                        if (RscClasses.ContainsKey(cls.Name)) continue;
                        RscClasses[cls.Name] = rsc;
                        sb.AppendLine($"RSCC {cls.Name.Hex} {cls.DataSize} {rsc.StructureKey} {rsc.Unknown_8h}");
                        var entries = rsc.EntriesRef.Items;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                var typeName = (e.TypeName != 0) ? e.TypeName.Hex : "0";
                                sb.AppendLine($"{e.Name.Hex} {e.Offset} {e.DataType} {e.Unknown_9h} {e.ReferenceTypeIndex} {typeName}");
                            }
                        }
                        sb.AppendLine();
                    }
                    else if (cls is PsoStructureInfo pso)
                    {
                        if (PsoClasses.ContainsKey(cls.Name)) continue;
                        PsoClasses[cls.Name] = pso;
                        sb.AppendLine($"PSOC {cls.Name.Hex} {cls.DataSize} {pso.Unk}");
                        var entries = pso.Entries;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                var refKey = (e.ReferenceKey != 0) ? e.ReferenceKey.Hex : "0";
                                sb.AppendLine($"{e.Name.Hex} {e.Offset} {e.DataType} {e.Unk_5h} {refKey}");
                            }
                        }
                        sb.AppendLine();
                    }
                }
            }
            foreach (var kvp in AllEnums)
            {
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var enu = kvp.Value[i];
                    //var enuname = JenkIndex.TryGetStringNoCollision(enu.Name);
                    if (enu is Rsc7MetaEnum rsc)
                    {
                        if (RscEnums.ContainsKey(enu.Name)) continue;
                        RscEnums[enu.Name] = rsc;
                        sb.AppendLine($"RSCE {enu.Name.Hex} {rsc.EnumKey}");
                        var entries = rsc.EntriesRef.Items;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                sb.AppendLine($"{e.Name.Hex} {e.Value}");
                            }
                        }
                        sb.AppendLine();
                    }
                    else if (enu is PsoEnumInfo pso)
                    {
                        if (PsoEnums.ContainsKey(enu.Name)) continue;
                        PsoEnums[enu.Name] = pso;
                        sb.AppendLine($"PSOE {enu.Name.Hex}");
                        var entries = pso.Entries;
                        if (entries != null)
                        {
                            foreach (var e in entries)
                            {
                                sb.AppendLine($"{e.Name.Hex} {e.Value}");
                            }
                        }
                        sb.AppendLine();
                    }
                }
            }
            var text = sb.ToString();

        }

        public void LoadSchemaFile()
        {
            RscClasses.Clear();
            RscEnums.Clear();
            PsoClasses.Clear();
            PsoEnums.Clear();

            var lines = StartupUtil.LoadLines("CodeX.Games.GTA5.schemas.txt");
            var item = new List<string>();
            void processItem()
            {
                if (item.Count == 0) return;
                var idstrs = item[0].Split(' ');
                if (idstrs.Length <= 1) { item.Clear(); return; }
                var itype = idstrs[0];
                var ihash = new JenkHash(Convert.ToUInt32(idstrs[1], 16));

                switch (itype)
                {
                    case "RSCC":
                        if (idstrs.Length == 5)
                        {
                            var csize = uint.Parse(idstrs[2]);
                            var cskey = uint.Parse(idstrs[3]);
                            var csunk = uint.Parse(idstrs[4]);
                            var entries = new Rsc7MetaClassEntry[item.Count - 1];
                            for (int i = 0; i < entries.Length; i++)
                            {
                                var estrs = item[i + 1].Split(' ');
                                if (estrs.Length != 6) continue;
                                var ehash = new JenkHash(Convert.ToUInt32(estrs[0], 16));
                                var eoffs = int.Parse(estrs[1]);
                                var etype = Enum.Parse<Rsc7MetaDataType>(estrs[2]);
                                var eunk1 = byte.Parse(estrs[3]);
                                var ereft = ushort.Parse(estrs[4]);
                                var etypn = new JenkHash(Convert.ToUInt32(estrs[5], 16));
                                entries[i] = RscField(ehash, eoffs, etype, eunk1, ereft, etypn);
                            }
                            RscStruct(ihash, csize, cskey, csunk, entries);
                        }
                        break;
                    case "RSCE":
                        if (idstrs.Length == 3)
                        {
                            var enkey = uint.Parse(idstrs[2]);
                            var entries = new Rsc7MetaEnumValue[item.Count - 1];
                            for (int i = 0; i < entries.Length; i++)
                            {
                                var estrs = item[i + 1].Split(' ');
                                if (estrs.Length != 2) continue;
                                var ehash = new JenkHash(Convert.ToUInt32(estrs[0], 16));
                                var evalu = long.Parse(estrs[1]);
                                entries[i] = RscEnumVal(ehash, evalu);
                            }
                            RscEnum(ihash, enkey, entries);
                        }
                        break;
                    case "PSOC":
                        if (idstrs.Length == 4)
                        {
                            var csize = uint.Parse(idstrs[2]);
                            var csunk = byte.Parse(idstrs[3]);
                            var entries = new PsoStructureEntryInfo[item.Count - 1];
                            for (int i = 0; i < entries.Length; i++)
                            {
                                var estrs = item[i + 1].Split(' ');
                                if (estrs.Length != 5) continue;
                                var ehash = new JenkHash(Convert.ToUInt32(estrs[0], 16));
                                var eoffs = ushort.Parse(estrs[1]);
                                var etype = Enum.Parse<PsoDataType>(estrs[2]);
                                var eunk1 = byte.Parse(estrs[3]);
                                var erefk = new JenkHash(Convert.ToUInt32(estrs[4], 16));
                                entries[i] = PsoField(ehash, eoffs, etype, eunk1, erefk);
                            }
                            PsoStruct(ihash, csize, csunk, entries);
                        }
                        break;
                    case "PSOE":
                        if (idstrs.Length == 2)
                        {
                            var entries = new PsoEnumEntryInfo[item.Count - 1];
                            for (int i = 0; i < entries.Length; i++)
                            {
                                var estrs = item[i + 1].Split(' ');
                                if (estrs.Length != 2) continue;
                                var ehash = new JenkHash(Convert.ToUInt32(estrs[0], 16));
                                var evalu = long.Parse(estrs[1]);
                                entries[i] = PsoEnumVal(ehash, evalu);
                            }
                            PsoEnum(ihash, entries);
                        }
                        break;
                }

                item.Clear();
            }
            foreach (var line in lines)
            {
                if (string.IsNullOrEmpty(line)) processItem();
                else item.Add(line);
            }
            processItem();//in case the file didn't end with a newline



        }


        private Rsc7MetaClass RscStruct(JenkHash name, uint size, uint skey, uint unk, params Rsc7MetaClassEntry[] entries)
        {
            var cls = new Rsc7MetaClass(name, skey, unk, size, entries);
            if (!RscClasses.ContainsKey(name)) RscClasses[name] = cls;
            return cls;
        }
        private Rsc7MetaClassEntry RscField(JenkHash name, int offset, Rsc7MetaDataType dataType, byte unk, ushort refType, JenkHash typeName)
        {
            return new Rsc7MetaClassEntry(name, offset, dataType, unk, refType, typeName);
        }
        private Rsc7MetaEnum RscEnum(JenkHash name, uint key, params Rsc7MetaEnumValue[] values)
        {
            var enu = new Rsc7MetaEnum(name, key, values);
            if (RscEnums.ContainsKey(name) == false) RscEnums[name] = enu;
            return enu;
        }
        private Rsc7MetaEnumValue RscEnumVal(JenkHash name, long value)
        {
            return new Rsc7MetaEnumValue() { Name = name, Value = value };
        }
        private PsoStructureInfo PsoStruct(JenkHash name, uint size, byte unk, params PsoStructureEntryInfo[] entries)
        {
            var cls = new PsoStructureInfo(name, unk, size, entries);
            if (!PsoClasses.ContainsKey(name)) PsoClasses[name] = cls;
            return cls;
        }
        private PsoStructureEntryInfo PsoField(JenkHash name, ushort offset, PsoDataType dataType, byte unk, JenkHash refKey)
        {
            return new PsoStructureEntryInfo(name, dataType, offset, unk, refKey);
        }
        private PsoEnumInfo PsoEnum(JenkHash name, params PsoEnumEntryInfo[] values)
        {
            var enu = new PsoEnumInfo(name, values);
            if (PsoEnums.ContainsKey(name) == false) PsoEnums[name] = enu;
            return enu;
        }
        private PsoEnumEntryInfo PsoEnumVal(JenkHash name, long value)
        {
            return new PsoEnumEntryInfo(name, value);
        }


        public static DataSchema RscSchema;
        public static DataSchema PsoSchema;
        public static void EnsureSchemas()
        {
            if (RscSchema != null) return;

            var inst = new Rpf7Schemas();
            inst.LoadSchemaFile();


            var rscc = new List<DataSchemaClass>();
            var rsce = new List<DataSchemaEnum>();
            var psoc = new List<DataSchemaClass>();
            var psoe = new List<DataSchemaEnum>();
            foreach (var kvp in inst.RscClasses) rscc.Add(kvp.Value);
            foreach (var kvp in inst.RscEnums) rsce.Add(kvp.Value);
            foreach (var kvp in inst.PsoClasses) psoc.Add(kvp.Value);
            foreach (var kvp in inst.PsoEnums) psoe.Add(kvp.Value);

            RscSchema = new DataSchema();
            RscSchema.BuildLookups(rscc.ToArray(), rsce.ToArray());
            PsoSchema = new DataSchema();
            PsoSchema.BuildLookups(psoc.ToArray(), psoe.ToArray());

        }


    }

}
