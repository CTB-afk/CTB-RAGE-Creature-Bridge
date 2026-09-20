using CodeX.Core.Editor;
using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.RDR2.RPF8
{
    public class Rpf8FileManager : FileManager
    {
        public override string ArchiveTypeName => "RPF8";
        public override string ArchiveExtension => ".rpf";

        public Rpf8DataFileMgr DataFileMgr { get; set; }


        public Rpf8FileManager(RDR2Game game) : base(game)
        {
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".rpf", "Rage Package File", FileTypeIcon.Archive);
            //InitFileType(".gxt2", "Global Text Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);//TODO: GXT2 viewer...
            //InitFileType(".sps", "Shader Preset", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            //InitFileType(".ugc", "User-Generated Content", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".meta", "Metadata (XML)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);
            InitFileType(".ymt", "Metadata (Binary)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".pso", "Metadata (PSO)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            //InitFileType(".gfx", "Scaleform Flash", FileTypeIcon.ImageFile);
            //InitFileType(".ynd", "Path Nodes", FileTypeIcon.LinkFile, FileTypeAction.ViewModels, true);
            //InitFileType(".ynv", "Nav Mesh", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);
            InitFileType(".yvr", "Vehicle Record", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".ywr", "Waypoint Record", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            //InitFileType(".fxc", "Compiled Shaders", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true);//TODO: fxc viewer/editor
            InitFileType(".yed", "Expression Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".yld", "Cloth Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".yfd", "Frame Filter Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".yft", "Fragment", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true, true);
            InitFileType(".ydr", "Drawable", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true, true);
            InitFileType(".ydd", "Drawable Dictionary", FileTypeIcon.Level, FileTypeAction.ViewModels, true, true, true);
            //InitFileType(".ysc", "Script", FileTypeIcon.Script);
            InitFileType(".ymf", "Manifest", FileTypeIcon.Manifest, FileTypeAction.ViewXml, true);
            InitFileType(".ytd", "Texture Dictionary", FileTypeIcon.Image, FileTypeAction.ViewTextures, true, true, true);
            //InitFileType(".mrf", "Move Network File", FileTypeIcon.Animation, FileTypeAction.ViewXml); //TODO
            InitFileType(".ycd", "Clip Dictionary", FileTypeIcon.Animation, FileTypeAction.ViewXml, true, false, true);//TODO: anim viewer
            InitFileType(".yad", "Animation Dictionary", FileTypeIcon.Animation, FileTypeAction.ViewXml, true, false, true);//TODO: anim viewer
            //InitFileType(".ypt", "Particle Effect", FileTypeIcon.Animation, FileTypeAction.ViewModels, true);
            InitFileType(".ybn", "Static Collisions", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true, false, true);
            //InitFileType(".ide", "Item Definitions", FileTypeIcon.Library, FileTypeAction.ViewText);
            InitFileType(".ytyp", "Archetype Definitions", FileTypeIcon.Library, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".ymap", "Map Data", FileTypeIcon.Process, FileTypeAction.ViewXml, true, false, true);
            //InitFileType(".ipl", "Item Placements", FileTypeIcon.Process, FileTypeAction.ViewText);
            //InitFileType(".awc", "Audio Wave Container", FileTypeIcon.Audio, FileTypeAction.ViewAudio, true);
            //InitFileType(".rel", "Audio Data (REL)", FileTypeIcon.AudioPlayback, FileTypeAction.ViewAudio, true);//TODO
            //InitFileType(".nametable", "Name Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".ypmd", "Pose Matcher Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, false, true);
            InitFileType(".ych", "Cache File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".yas", "Animation Scene", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".fxdb", "Shader Effects Database", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true, true);
            InitFileType(".yldb", "Language Database", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true, false, true);

            InitSubFileType(".dat", "slodindexlist.dat", "SLOD Index File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitSubFileType(".dat", "imposterextents.dat", "Imposter Extents File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            //InitSubFileType(".dat", "cache_y.dat", "Cache File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            //InitSubFileType(".dat", "heightmap.dat", "Heightmap", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            //InitSubFileType(".dat", "heightmapheistisland.dat", "Heightmap", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            //InitSubFileType(".dat", "distantlights.dat", "Distant Lights", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);//TODO
            //InitSubFileType(".dat", "distantlights_hd.dat", "Distant Lights", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);//TODO
        }
        public override void InitCreateInfos()
        {
            InitCreateInfo(".ymap", "YMAP", CreateNewYmap);
            InitCreateInfo(".ytyp", "YTYP", CreateNewYtyp);
            InitCreateInfo(".ytd", "YTD", CreateNewYtd);
        }

        public override bool Init()
        {
            JenkIndex.LoadStringsFile("RDR2");
            JenkIndex.LoadStringsFile("GTA5");//load gta5 strings also, since a lot of them are used in RDR files
            if (Rpf8Compression.Init(Folder))
            {
                LoadStartupCache();
                if (Rpf8Crypto.Init(Folder))
                {
                    return true;
                }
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
                Core.Engine.Console.Write("Rpf8FileManager", Game.GamePathPrefix + relpath + "...");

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
                    foreach (Rpf8Entry entry in archive.AllEntries)
                    {
                        if (entry is Rpf8FileEntry fe)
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
            //TestCollisions();
            //TestRecords();
            //TestAnimations();
            //TestFxdb();
        }

        private void InitGameFiles()
        {
            Core.Engine.Console.Write("RDR2.InitGameFiles", "Initialising RDR2...");

            Rsc8BoundsMaterialTypes.Init(this);

            if (DataFileMgr != null)
            {
                if (DataFileMgr.UseStartupCache == false)
                {
                    DataFileMgr = null;
                }
            }
            if (DataFileMgr == null)
            {
                DataFileMgr = new Rpf8DataFileMgr(this);
            }
            DataFileMgr.Init();

            Core.Engine.Console.Write("RDR2.InitGameFiles", "RDR2 Initialised.");
        }



        public override void SaveStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.RDR2.startup.dat");
            var strfile = StartupUtil.GetFilePath("CodeX.Games.RDR2.strings.txt");
            var strtime = 0L;
            if (File.Exists(strfile))
            {
                strtime = File.GetLastWriteTime(strfile).ToBinary();
            }

            Core.Engine.Console.Write("Rpf8FileManager", "Building RDR2 startup cache...");

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(Rpf8Crypto.PC_AES_KEY);
                bw.Write(strtime);
                bw.Write(RootArchives.Count);
                foreach (Rpf8File root in RootArchives)
                {
                    var apath = root.FilePath;
                    var atime = File.GetLastWriteTime(apath);
                    bw.WriteStringNullTerminated(apath);
                    bw.Write(atime.ToBinary());
                    root.WriteStartupCache(bw);
                }
                DataFileMgr.WriteStartupCache(bw);
                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);
                var cmpbuf = BufferUtil.Compress(buf);
                File.WriteAllBytes(file, cmpbuf);

            }
        }
        public override void LoadStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.RDR2.startup.dat");
            if (File.Exists(file) == false)
            {
                StartupCacheDirty = true;
                return;
            }

            var strfile = StartupUtil.GetFilePath("CodeX.Games.RDR2.strings.txt");
            var strtime = 0L;
            if (File.Exists(strfile))
            {
                strtime = File.GetLastWriteTime(strfile).ToBinary();
            }


            Core.Engine.Console.Write("Rpf8FileManager", "Loading RDR2 startup cache...");

            var cmpbuf = File.ReadAllBytes(file);
            var buf = BufferUtil.Decompress(cmpbuf);
            using (var ms = new MemoryStream(buf))
            {
                var br = new BinaryReader(ms);
                Rpf8Crypto.PC_AES_KEY = br.ReadBytes(32);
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
                    if (atimetest != atime)
                    {
                        StartupCacheDirty = true; //don't cache this file since the times don't match
                        return;
                    }

                    var relpath = apath.Replace(Folder + "\\", "");
                    Core.Engine.Console.Write("Rpf8FileManager", Game.GamePathPrefix + relpath);

                    try
                    {
                        var root = new Rpf8File(apath, relpath);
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
                    DataFileMgr = new Rpf8DataFileMgr(this);
                    DataFileMgr.ReadStartupCache(br);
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
            var rpf = new Rpf8File(path, relpath);
            rpf.ReadStructure();
            return rpf;
        }

        public override GameArchive CreateArchive(string gamefolder, string relpath)
        {
            throw new NotImplementedException();
        }
        public override GameArchive CreateArchive(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name)
        {
            throw new NotImplementedException();
        }
        public override GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data)
        {
            GameArchiveFileInfo e;
            uint rsc8 = (data?.Length > 4) ? BitConverter.ToUInt32(data, 0) : 0;
            if (rsc8 == 0x38435352) //RSC8 header present! create RpfResourceFileEntry and decompress data...
            {
                var re = Rpf8ResourceFileEntry.Create(ref data, 0);//"version" should be loadable from the header in the data..
                re.FileExtId = GetRpf8FileExt(name);
                re.FileHash = GetRpf8FileHash(name);

                e = re;
                switch (re.CompressorId)
                {
                    case 1:
                        data = BufferUtil.Decompress(data);
                        break;
                    case 2:
                        data = Rpf8Compression.Decompress(data, (int)re.DecompressedSize);
                        break;
                }
            }
            else
            {
                var be = new Rpf8BinaryFileEntry();
                be.Size = (uint)data?.Length;
                e = be;
            }
            e.Name = name;
            e.Path = path;
            return e;
        }
        public override void RenameArchive(GameArchive file, string newname)
        {
            throw new NotImplementedException();
        }
        public override void RenameEntry(GameArchiveEntry entry, string newname)
        {
            throw new NotImplementedException();
        }
        public override void DeleteEntry(GameArchiveEntry entry)
        {
            throw new NotImplementedException();
        }
        public override void Defragment(GameArchive file, Action<string, float> progress = null)
        {
            throw new NotImplementedException();
        }

        public override string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "")
        {
            infoObject = null;
            var fileext = Path.GetExtension(file.Name).ToLowerInvariant();
            switch (fileext)
            {
                case ".xml":
                case ".meta":
                    newfilename = file.Name;
                    return TextUtil.GetUTF8Text(data);
            }

            var fmtext = "";
            if (file is Rpf8BinaryFileEntry be)
            {
                if (file.NameLower.EndsWith("slodindexlist.dat")) return ConvertToXml<SlodIndexListDatFile>(file, data, out newfilename, "RDR2SlodIndexList");
                if (file.NameLower.EndsWith("imposterextents.dat")) return ConvertToXml<ImposterExtentsDatFile>(file, data, out newfilename, "RDR2ImposterExtents");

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
                    case (uint)FxdbMagic.SGDB:
                    case (uint)FxdbMagic.SGD1:
                        return ConvertToXml<FxdbFile>(be, data, out newfilename, "RDR2EffectsDatabase", GetXmlFileFolder(file, folder));
                }

            }
            else if (file is Rpf8ResourceFileEntry re)
            {
                fmtext = ".rsc";
                switch (re.FileExtId)
                {
                    case Rpf8FileExt.ydr: return ConvertToXml<YdrFile>(re, data, out newfilename, "RDR2Drawable", GetXmlFileFolder(file, folder));
                    case Rpf8FileExt.yft: return ConvertToXml<YftFile>(re, data, out newfilename, "RDR2Fragment", GetXmlFileFolder(file, folder));
                    case Rpf8FileExt.ydd: return ConvertToXml<YddFile>(re, data, out newfilename, "RDR2DrawableDictionary", GetXmlFileFolder(file, folder));
                    case Rpf8FileExt.ytd: return ConvertToXml<YtdFile>(re, data, out newfilename, "RDR2TextureDictionary", GetXmlFileFolder(file, folder));
                    case Rpf8FileExt.ybn: return ConvertToXml<YbnFile>(re, data, out newfilename, "RDR2Bounds");
                    case Rpf8FileExt.ycd: return ConvertToXml<YcdFile>(re, data, out newfilename, "RDR2ClipDictionary");
                    case Rpf8FileExt.yld: return ConvertToXml<YldFile>(re, data, out newfilename, "RDR2ClothDictionary");
                    case Rpf8FileExt.yed: return ConvertToXml<YedFile>(re, data, out newfilename, "RDR2ExpressionDictionary");
                    case Rpf8FileExt.yldb: return ConvertToXml<YldbFile>(re, data, out newfilename, "RDR2LanguageDatabase");
                    case Rpf8FileExt.yad: return ConvertToXml<YadFile>(re, data, out newfilename, "RDR2AnimDictionary");
                    case Rpf8FileExt.yvr: return ConvertToXml<YvrFile>(re, data, out newfilename, "RDR2VehicleRecords");
                    case Rpf8FileExt.ywr: return ConvertToXml<YwrFile>(re, data, out newfilename, "RDR2WaypointRecords");
                    case Rpf8FileExt.yfd: return ConvertToXml<YfdFile>(re, data, out newfilename, "RDR2FrameFilterDictionary");
                    case Rpf8FileExt.ypmd: return ConvertToXml<YpmdFile>(re, data, out newfilename, "RDR2PoseMatcherDictionary");

                    case Rpf8FileExt.ypt:
                        throw new NotImplementedException("Sorry, CodeX currently cannot convert RDR2 " + re.FileExtId.ToString() + " files to XML.\nCodeX is a work in progress and this is a planned future feature.");
                }
            }
            newfilename = file.Name + fmtext + ".xml";

            var pack = LoadDataBagPack(file, data);
            if (pack != null)
            {
                infoObject = pack;
                return pack.Bag?.ToXml();
            }
            else
            { }

            return string.Empty;
        }
        public override byte[] ConvertFromXml(string xml, string filename, string folder = "")
        {            
            var fnl = filename.ToLowerInvariant();
            if (fnl.EndsWith(".pso.xml"))
            {
                Rpf8Schemas.EnsureSchemas();
                var pso = new PsoFile(xml);
                return pso.Save();
            }
            if (fnl.EndsWith(".rsc.xml"))
            {
                Rpf8Schemas.EnsureSchemas();
                var rsc = new Rsc8Meta(xml);
                return rsc.Save();
            }
            if (fnl.EndsWith(".rbf.xml"))
            {
                var rbf = new RbfFile(xml);
                return rbf.Save();
            }
            if (fnl.EndsWith(".ydr.xml")) return ConvertFromXml<YdrFile>(xml, folder);
            if (fnl.EndsWith(".yft.xml")) return ConvertFromXml<YftFile>(xml, folder);
            if (fnl.EndsWith(".ydd.xml")) return ConvertFromXml<YddFile>(xml, folder);
            if (fnl.EndsWith(".ytd.xml")) return ConvertFromXml<YtdFile>(xml, folder);
            if (fnl.EndsWith(".ybn.xml")) return ConvertFromXml<YbnFile>(xml);
            if (fnl.EndsWith(".ycd.xml")) return ConvertFromXml<YcdFile>(xml);
            if (fnl.EndsWith(".yld.xml")) return ConvertFromXml<YldFile>(xml);
            if (fnl.EndsWith(".yed.xml")) return ConvertFromXml<YedFile>(xml);
            if (fnl.EndsWith(".yldb.xml")) return ConvertFromXml<YldbFile>(xml);
            if (fnl.EndsWith(".yad.xml")) return ConvertFromXml<YadFile>(xml);
            if (fnl.EndsWith(".yvr.xml")) return ConvertFromXml<YvrFile>(xml);
            if (fnl.EndsWith(".ywr.xml")) return ConvertFromXml<YwrFile>(xml);
            if (fnl.EndsWith(".yfd.xml")) return ConvertFromXml<YfdFile>(xml);
            if (fnl.EndsWith(".ypmd.xml")) return ConvertFromXml<YpmdFile>(xml);
            if (fnl.EndsWith("slodindexlist.dat.xml")) return ConvertFromXml<SlodIndexListDatFile>(xml);
            if (fnl.EndsWith("imposterextents.dat.xml")) return ConvertFromXml<ImposterExtentsDatFile>(xml);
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
                case "YDR":
                case "YFT":
                case "YDD":
                case "YTD":
                case "YBN":
                case "YCD":
                case "YLD":
                case "YED":
                case "YPT":
                case "YLDB":
                case "YAD":
                case "YVR":
                case "YWR":
                case "DAT":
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

            if (file is Rpf8BinaryFileEntry be)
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
            else if (file is Rpf8ResourceFileEntry re)
            {
                var meta = Rsc8Meta.Load(data, re);
                return MetaNodeAuto.Create<T>(meta?.Bag);
            }
            return default;
        }
        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            if (file is Rpf8BinaryFileEntry be)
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
            else if (file is Rpf8ResourceFileEntry re)
            {
                var meta = Rsc8Meta.Load(data, re);
                return meta;
            }
            return null;
        }
        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Rpf8FileEntry;
            if (entry == null) return null;

            var ytd = new YtdFile(entry);
            ytd.Load(data);

            return ytd;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Rpf8FileEntry;
            if (entry == null) return null;

            switch (entry.FileExtId)
            {
                case Rpf8FileExt.ydr:
                    var ydr = new YdrFile(entry);
                    ydr.Load(data);
                    if (loadDependencies) LoadDependencies(ydr);
                    return ydr;
                case Rpf8FileExt.yft:
                    var yft = new YftFile(entry);
                    yft.Load(data);
                    if (loadDependencies) LoadDependencies(yft);
                    return yft;
                case Rpf8FileExt.ydd:
                    var ydd = new YddFile(entry);
                    ydd.Load(data);
                    if (loadDependencies) LoadDependencies(ydd);
                    return ydd;
                case Rpf8FileExt.ybn:
                    var ybn = new YbnFile(entry);
                    ybn.Load(data);
                    return ybn;
            }

            return null;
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
            var rfe = file as Rpf8ResourceFileEntry;
            if (rfe != null)
            {
                switch (ext)
                {
                    case ".ytyp":
                    case ".ymap":
                    case ".ymt": return Rsc8DataReader.Analyze<Rsc8Meta>(rfe, data);
                    case ".ydr": return Rsc8DataReader.Analyze<Rsc8Drawable>(rfe, data);
                    case ".yft": return Rsc8DataReader.Analyze<Rsc8Fragment>(rfe, data);
                    case ".ydd": return Rsc8DataReader.Analyze<Rsc8DrawableDictionary>(rfe, data);
                    case ".ytd": return Rsc8DataReader.Analyze<Rsc8TextureDictionary>(rfe, data);
                    case ".ybn": return Rsc8DataReader.Analyze<Rsc8Bounds>(rfe, data, Rsc8Bounds.Create);
                    case ".ycd": return Rsc8DataReader.Analyze<Rsc8ClipDictionary>(rfe, data);
                    case ".yld": return Rsc8DataReader.Analyze<Rsc8ClothDictionary>(rfe, data);
                    case ".yed": return Rsc8DataReader.Analyze<Rsc8ExpressionDictionary>(rfe, data);
                    case ".yldb": return Rsc8DataReader.Analyze<Rsc8LanguageDatabase>(rfe, data);
                    case ".yad": return Rsc8DataReader.Analyze<Rsc8AnimDictionary>(rfe, data);
                    case ".yvr": return Rsc8DataReader.Analyze<Rsc8VehicleRecordList>(rfe, data);
                    case ".ywr": return Rsc8DataReader.Analyze<Rsc8WaypointRecordList>(rfe, data);
                }
            }
            return new Tuple<string>("Unable to analyze file.");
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
            Rpf8Schemas.EnsureSchemas();
            var rsc = new Rsc8Meta(Xml.Header + xmlElement);
            var data = rsc.Save();
            return data;
        }



        private void LoadDependencies(PiecePack pack)
        {
            if (pack?.Pieces == null) return;
            if (DataFileMgr == null) return;

            var fileent = pack.FileInfo as Rpf8FileEntry;
            var filehash = (fileent != null) ? fileent.FileHash : 0;
            var txdentries = DataFileMgr.StreamEntries[DataFileMgr.GetStreamEntriesIndex(Rpf8FileExt.ytd)];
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
            var fileent = pack.FileInfo as Rpf8FileEntry;
            var filehash = (fileent != null) ? fileent.FileHash : 0;
            var txdentries = DataFileMgr.StreamEntries[DataFileMgr.GetStreamEntriesIndex(Rpf8FileExt.ytd)];
            var loadedtxds = new HashSet<JenkHash>();
            var currentxds = new List<Rpf8FileEntry>();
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
        public void GetTxds(RDR2ArchetypeAssetType assetType, JenkHash assetName, JenkHash textureDictionary, Action<JenkHash> addTxd)
        {
            //get all txd hashes for the given txd hash, iterating the GTXD hierarchy
            var dfm = DataFileMgr;
            var gtxd = dfm?.GtxdHierarchy;
            var hdtxdentries = dfm.HDTxdBindings[0];
            var hddrbentries = hdtxdentries;

            switch (assetType)
            {
                case RDR2ArchetypeAssetType.ASSET_TYPE_DRAWABLE: hddrbentries = dfm.HDTxdBindings[1]; break;
                case RDR2ArchetypeAssetType.ASSET_TYPE_DRAWABLEDICTIONARY: hddrbentries = dfm.HDTxdBindings[2]; break;
                case RDR2ArchetypeAssetType.ASSET_TYPE_FRAGMENT: hddrbentries = dfm.HDTxdBindings[3]; break;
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
            var assetType = (RDR2ArchetypeAssetType)archetype.GetInt32(0x69004B2); //"assetType"
            var assetName = archetype.GetHash(0x9A77C7C5); //"assetName"
            var textureDictionary = archetype.GetHash(0x75D215A1); //"textureDictionary"
            GetTxds(assetType, assetName, textureDictionary, addTxd);
            return true;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Rpf8FileExt GetRpf8FileExt(string filename)
        {
            var extstr = Path.GetExtension(filename).Replace(".", "").ToLowerInvariant();
            Enum.TryParse<Rpf8FileExt>(extstr, out var ext);
            return ext;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static JenkHash GetRpf8FileHash(string filename)
        {
            return new JenkHash(Path.GetFileNameWithoutExtension(filename).ToLowerInvariant());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void GetRpf8FileHashExt(string filename, out JenkHash hash, out Rpf8FileExt ext)
        {
            hash = GetRpf8FileHash(filename);
            ext = GetRpf8FileExt(filename);
        }

        public override string GetProjectFileGamePath(string fullpath)
        {
            if (DataFileMgr == null) return base.GetProjectFileGamePath(fullpath);
            GetRpf8FileHashExt(fullpath, out var hash, out var ext);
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
            GetRpf8FileHashExt(gamepath, out var hash, out var ext);

            if (action == ProjectItemAction.LoadFile)
            {
                JenkIndex.Ensure(Path.GetFileNameWithoutExtension(gamepath).ToLowerInvariant(), "RDR2");//make sure project file names have hashes in the index

                var entry = item.FileInfo as Rpf8FileEntry;
                if (entry == null) return;
                if (item.OrigFile == null)
                {
                    item.OrigFile = dfm.TryGetStreamEntry(hash, ext);
                }
                dfm.AddStreamEntry(hash, ext, entry);
            }
            if (action == ProjectItemAction.UnloadFile)
            {
                var orig = item.OrigFile as Rpf8FileEntry;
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

            #region generate strings file with only strings for known filename hashes
            //var strdic = new Dictionary<string, string>();
            //foreach (var arch in AllArchives)
            //{
            //    foreach (Rpf8FileEntry entry in arch.AllEntries)
            //    {
            //        var str = JenkIndex.TryGetString(entry.FileHash);
            //        if (!string.IsNullOrEmpty(str))
            //        {
            //            strdic[str] = str;
            //        }
            //    }
            //}
            //var strlist = new List<string>(strdic.Keys);
            //strlist.Sort();
            //var strs = string.Join("\r\n", strlist);
            //if (!string.IsNullOrEmpty(strs))
            //{ }
            #endregion

            #region try and figure out unknown hashes, using patterns
            //var unks = new HashSet<JenkHash>();
            //void tryAddUnk(JenkHash hash)
            //{
            //    var str = JenkIndex.TryGetStringNoCollision(hash);
            //    if (string.IsNullOrEmpty(str))
            //    {
            //        unks.Add(hash);
            //    }
            //}
            //foreach (var arch in AllArchives)
            //{
            //    foreach (Rpf8FileEntry entry in arch.AllEntries)
            //    {
            //        //tryAddUnk(entry.FileHash);//find unknown hashes from filenames
            //        if (entry.NameLower.EndsWith(".ydd"))//load all ydd's and find unknown hashes in them...
            //        {
            //            var data = EnsureFileData(entry, null);
            //            var ydd = new YddFile(entry);
            //            ydd.Load(data);
            //            foreach (var kvp in ydd.Pieces)
            //            {
            //                tryAddUnk(kvp.Key);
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
            //    var aname = arch.Name.ToLowerInvariant().Substring(0, arch.Name.Length - 4);
            //    //for (int i = 0; i <= 200; i++)//ybn names searching
            //    //{
            //    //    tryHash($"{aname}_{i}");
            //    //    tryHash($"{aname}_collision_{i}");
            //    //    tryHash($"{aname}_static_instance_{i}");
            //    //    tryHash($"hi@{aname}_{i}");
            //    //    tryHash($"hi@{aname}_collision_{i}");
            //    //    tryHash($"hi@{aname}_static_instance_{i}");
            //    //}
            //    if ((aname.Length > 2) && aname.EndsWith("_") && (aname[1] == '_'))
            //    {
            //        for (int x = -4; x < 4; x++)
            //        {
            //            for (int y = -4; y < 4; y++)
            //            {
            //                tryHash($"{aname}_lod_1_{x}_{y}");
            //            }
            //        }
            //        for (int x = -2; x < 2; x++)
            //        {
            //            for (int y = -2; y < 2; y++)
            //            {
            //                tryHash($"{aname}_slod1_2_{x}_{y}");
            //            }
            //        }
            //    }
            //}
            #endregion

            #region find outfit names
            
            //var entry = DataFileMgr.MapLookup("common:/data/stats_and_challenges/stats_group_item_sets.meta");
            //var data = EnsureFileData(entry as GameArchiveFileInfo, null);
            //var xml = TextUtil.GetUTF8Text(data);
            //var doc = Xml.TryLoadXmlDocument(xml);
            //var nodes = doc.SelectNodes("CStatsGroupItemSetsFile/MiscData/PedModels/Model/Outfits/Outfit");
            //foreach (System.Xml.XmlElement node in nodes)
            //{
            //    var key = node.GetAttribute("key");
            //    if (!string.IsNullOrEmpty(key))
            //    {
            //        matches.Add(key.ToLowerInvariant());
            //    }
            //}

            //var entry = DataFileMgr.MapLookup("common:/data/ai/ambientpedmodelsets.meta");
            //var data = EnsureFileData(entry as GameArchiveFileInfo, null);
            //var xml = TextUtil.GetUTF8Text(data);
            //var doc = Xml.TryLoadXmlDocument(xml);
            //var nodes = doc.SelectNodes("CAmbientModelSets/ModelSets/Item/Models/Item/Variations/Outfit");
            //foreach (System.Xml.XmlElement node in nodes)
            //{
            //    var outfit = node.InnerText;
            //    if (!string.IsNullOrEmpty(outfit))
            //    {
            //        matches.Add(outfit.ToLowerInvariant());
            //    }
            //}

            #endregion

            var strspath = "C:\\GitHub\\CodeX.Games.RDR2.strings.txt";//this has to be modified version to ONLY include the lower filenames etc section
            var strs = new List<string>(new HashSet<string>(File.ReadAllLines(strspath)));
            strs.AddRange(matches);
            strs.Sort();
            //File.WriteAllLines(strspath, strs);

        }
        private void TestMetadata()
        {
            //var bags = new Dictionary<Rpf8FileEntry, DataBag2>();
            var filetypes = new[]
            {
                //".xml", ".meta",
                ".ytyp", ".ymap", ".ymt", ".ymf", ".pso", ".cut", ".ych", ".yas"
            };
            var xmltest = false;
            var savetest = false;
            var testrsc = true;
            var testpso = true;
            var testrbf = false;
            var buildschema = false;
            var schemas = new Rpf8Schemas();
            var cnt = 0;
            var cntpso = 0;
            var cntrsc = 0;
            var problemlist = new List<Rpf8FileEntry>();

            if (buildschema == false) Rpf8Schemas.EnsureSchemas();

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
                var apl = archive.Path.ToLowerInvariant();
                //if (apl.StartsWith("mods")) continue;
                //if ((apl.StartsWith("update") == false) && (apl.StartsWith("x64") == false)) continue;
                if ((apl.Contains("\\parseddata"))) continue;//these PSOs need more work

                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf8FileEntry fe)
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
                            if (testrsc && (testpso == false) && (testrbf == false))
                            {
                                if (!(entry is Rpf8ResourceFileEntry)) continue;
                            }
                            if (testrsc == false)
                            {
                                if (entry is Rpf8ResourceFileEntry) continue;
                            }
                            if (match)
                            {
                                Core.Engine.Console.Write("TestMetas", fe.Path);
                                var pack = LoadDataBagPack(fe);
                                var bag = pack?.Bag;
                                if (bag != null)
                                {
                                    string xml = null;
                                    if (xmltest)
                                    {
                                        xml = bag.ToXml();
                                        //var data = EnsureFileData(fe, null);
                                        //var oxml = Encoding.UTF8.GetString(data);
                                    }
                                    if (savetest)
                                    {
                                        if (bag.Owner is Rsc8Meta rsc)
                                        {
                                            if (testrsc == false) continue;
                                            cntrsc++;
                                            xml = xml ?? bag.ToXml();
                                            ////leaving this commented out as for some reason it triggered an antivirus warning
                                            //var rsc2 = rsc;
                                            //if (xmltest)
                                            //{
                                            //    rsc2 = new Rsc8Meta(xml);
                                            //}
                                            //var data2 = rsc2.Save();
                                            //var data3 = BufferUtil.Decompress(data2, 16);
                                            //var rsc3 = Rsc8Meta.Load(data3, fe as Rpf8ResourceFileEntry);
                                            //var xml3 = rsc3.Root.ToXml();
                                            //if (xml3 != xml)
                                            //{ }
                                        }
                                        else if (bag.Owner is PsoFile pso)
                                        {
                                            if (testpso == false) continue;
                                            cntpso++;
                                            xml = xml ?? bag.ToXml();
                                            var pso2 = pso;
                                            if (xmltest)
                                            {
                                                pso2 = new PsoFile(xml);
                                            }
                                            var data2 = pso2.Save();
                                            var pso3 = new PsoFile(fe);
                                            pso3.Load(data2);
                                            var xml3 = pso3.Bag.ToXml();
                                            if (xml3 != xml)
                                            { 
                                                var ldif = xml3.Length - xml.Length;
                                                problemlist.Add(fe); 
                                            }
                                        }
                                        else if (bag.Owner is RbfFile rbf)
                                        {
                                            if (testrbf == false) continue;
                                        }
                                        else
                                        { }
                                    }
                                    if (buildschema)
                                    {
                                        schemas.AddSchema(bag);
                                    }

                                    cnt++;
                                    //bags[fe] = bag;

                                }
                            }
                        }
                    }
                }
            }
            if (buildschema) schemas.BuildSchemaFile();
            if (cnt != 0)
            { }
            if ((cntpso != 0) || (cntrsc != 0))
            { }
        }
        private void TestDrawables()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var testydr = false;
            var testydd = false;
            var testyft = true;
            //var testypt = false;
            var xmltest = false;
            var savetest = false;
            var shadersxml = false;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                var apl = archive.Path.ToLowerInvariant();
                //if (apl.StartsWith("mods")) continue;
                //if ((apl.StartsWith("update") == false) && (apl.StartsWith("x64") == false)) continue;

                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf8FileEntry fe)
                    {
                        try
                        {
                            TestFilePack<YdrFile>(testydr, ".ydr", fe, ydr => 
                            {
                                cnt++;
                                if (shadersxml)
                                {
                                    Rsc8ShadersXml.CollectDrawable(ydr.Drawable);
                                }
                            }, savetest, xmltest);
                            TestFilePack<YddFile>(testydd, ".ydd", fe, ydd => 
                            {
                                cnt++;
                                if (shadersxml)
                                {
                                    var drbs = ydd?.DrawableDictionary?.Drawables.Items;
                                    if (drbs != null)
                                    {
                                        foreach (var drb in drbs) Rsc8ShadersXml.CollectDrawable(drb);
                                    }
                                }
                            }, savetest, xmltest);
                            TestFilePack<YftFile>(testyft, ".yft", fe, yft =>
                            {
                                cnt++;
                                if (shadersxml)
                                {
                                    Rsc8ShadersXml.CollectDrawable(yft.Fragment?.Drawable.Item);
                                    var drbs = yft.Fragment?.DrawableArray.Items;
                                    if (drbs != null)
                                    {
                                        foreach (var drb in drbs) Rsc8ShadersXml.CollectDrawable(drb);
                                    }
                                }
                            }, savetest, xmltest);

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
            if (shadersxml)
            {
                var xmldata = Rsc8ShadersXml.GetXml();
            }
            ////problems with:
            //levels_1.rpf\levels\rdr3\area\nopq_07_10\cen_e_01_.rpf\cen_e_01_stage1_a_mp.ydr
            //levels_4.rpf\levels\rdr3\terrain\fghi_11_14\i_11_.rpf\i_11__hd_0_1_-2.ydr

        }
        private void TestTextures()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var savetest = false;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf8FileEntry fe)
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
        private void TestCollisions()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var testybn = true;
            var testydr = false;
            var testydd = false;
            var testyft = false;
            //var testypt = false;
            var savetest = false;
            var xmltest = false;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf8FileEntry fe)
                    {
                        //try
                        {
                            TestFilePack<YbnFile>(testybn, ".ybn", fe, ybn => cnt++, savetest, xmltest);
                            TestFilePack<YdrFile>(testydr, ".ydr", fe, ydr => cnt++, savetest, xmltest);
                            TestFilePack<YddFile>(testydd, ".ydd", fe, ydd => cnt++, savetest, xmltest);
                            TestFilePack<YftFile>(testyft, ".yft", fe, yft => cnt++, savetest, xmltest);
                            //TestFilePack<YptFile>(testypt, ".ypt", fe, ypt => cnt++, savetest, xmltest);
                        }
                        //catch
                        //{
                        //    errorfiles.Add(fe);
                        //}
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }
        }
        private void TestRecords()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var testywr = true;
            var testyvr = true;
            var savetest = true;
            var xmltest = true;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf8FileEntry fe)
                    {
                        //try
                        {
                            TestFilePack<YwrFile>(testywr, ".ywr", fe, ywr => cnt++, savetest, xmltest);
                            TestFilePack<YvrFile>(testyvr, ".yvr", fe, yvr => cnt++, savetest, xmltest);
                        }
                        //catch
                        //{
                        //    errorfiles.Add(fe);
                        //}
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }
        }
        private void TestAnimations()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var testycd = false;
            var testyad = false;
            var testyld = false;
            var testyed = true;
            var savetest = false;
            var xmltest = false;
            foreach (var archive in AllArchives)
            {
                if (archive.AllEntries == null) continue;
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf8FileEntry fe)
                    {
                        //try
                        {
                            TestFilePack<YcdFile>(testycd, ".ycd", fe, ycd => cnt++, savetest, xmltest);
                            TestFilePack<YadFile>(testyad, ".yad", fe, yad => cnt++, savetest, xmltest);
                            TestFilePack<YldFile>(testyld, ".yld", fe, yld => cnt++, savetest, xmltest);
                            TestFilePack<YedFile>(testyed, ".yed", fe, yed => cnt++, savetest, xmltest);
                        }
                        //catch
                        //{
                        //    errorfiles.Add(fe);
                        //}
                    }
                }
            }
            if (cnt != 0)
            { }
            if (errorfiles.Count > 0)
            { }
        }
        private void TestFxdb()
        {
            var errorfiles = new List<Rpf8FileEntry>();
            var cnt = 0;
            var exportPath = "";// "D:\\re\\rdr2\\shaders_new";
            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();
                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf8FileEntry fe)
                        {
                            //try
                            {
                                var n = fe.NameLower;
                                if (n.EndsWith(".fxdb"))
                                {
                                    Core.Engine.Console.Write("TestFxdb", "Exporting " + fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var fxdb = new FxdbFile(fe);
                                        fxdb.Load(data);

                                        if (string.IsNullOrEmpty(exportPath)) continue;

                                        var fxdbExportPath = Path.Join(exportPath, fe.ShortName.Replace(".fxdb", ""));
                                        Directory.CreateDirectory(fxdbExportPath);
                                        var fxdbXmlExportPath = Path.Join(exportPath, fe.Name + ".xml");
                                        var fxdbXml = XmlMetaNodeWriter.GetXml("RDR2EffectsDatabase", fxdb);
                                        File.WriteAllText(fxdbXmlExportPath, fxdbXml);

                                        // Write standalone XML files for each effect
                                        foreach (var effect in fxdb.Effects)
                                        {
                                            var effectExportPath = Path.Join(fxdbExportPath, effect.Name);
                                            Directory.CreateDirectory(effectExportPath);

                                            var fxcXmlExportPath = Path.Join(effectExportPath, effect.Name + ".fxc.xml");
                                            var fxcXml = XmlMetaNodeWriter.GetXml("RDR2Effect", new FxdbEffectStandalone(fxdb, effect));
                                            File.WriteAllText(fxcXmlExportPath, fxcXml);

                                            if (effect.Techniques == null) { continue; }

                                            // Dump shader bytecode per technique and RSS, in different folders
                                            foreach (var tech in effect.Techniques)
                                            {
                                                var techExportPath = Path.Join(effectExportPath, effect.LookupString((int)tech.NameOffset));
                                                Directory.CreateDirectory(techExportPath);
                                                for (int rssIdx = 0; rssIdx < tech.RenderShaderSetCount; rssIdx++)
                                                {
                                                    var rssExportPath = Path.Join(techExportPath, rssIdx.ToString("000"));
                                                    Directory.CreateDirectory(rssExportPath);

                                                    var rss = effect.RenderShaderSets[tech.RenderShaderSetStartIndex + rssIdx];

                                                    FxdbShader getShader(FxdbShader[] shaders, uint[] shaderIndices, byte index)
                                                    {
                                                        if (index >= (shaderIndices?.Length ?? 0))
                                                            return null;
                                                        var shaderIndex = shaderIndices[index];
                                                        if (shaderIndex >= (shaders?.Length ?? 0))
                                                            return null;
                                                        return shaders[shaderIndex];
                                                    }

                                                    void writeShaderBytecode(FxdbShader shader)
                                                    {
                                                        if (shader == null) { return; }

                                                        File.WriteAllBytes(Path.Join(rssExportPath, shader.GetBytecodeExternalFilename()), shader.Bytecode);
                                                    }

                                                    var vertexShader = getShader(fxdb.VertexShaders, effect.VertexShaderIndices, rss.VertexShaderIndex);
                                                    var pixelShader = getShader(fxdb.PixelShaders, effect.PixelShaderIndices, rss.PixelShaderIndex);
                                                    var geometryShader = getShader(fxdb.GeometryShaders, effect.GeometryShaderIndices, rss.GeometryShaderIndex);
                                                    var domainShader = getShader(fxdb.DomainShaders, effect.DomainShaderIndices, rss.DomainShaderIndex);
                                                    var hullShader = getShader(fxdb.HullShaders, effect.HullShaderIndices, rss.HullShaderIndex);
                                                    var computeShader = getShader(fxdb.ComputeShaders, effect.ComputeShaderIndices, rss.ComputeShaderIndex);

                                                    writeShaderBytecode(vertexShader);
                                                    writeShaderBytecode(pixelShader);
                                                    writeShaderBytecode(geometryShader);
                                                    writeShaderBytecode(domainShader);
                                                    writeShaderBytecode(hullShader);
                                                    writeShaderBytecode(computeShader);
                                                }
                                            }
                                        }
                                    }
                                    cnt++;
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
        }
    }


    public class Rpf8DataFileMgr
    {
        public Rpf8FileManager FileManager;
        public Dictionary<string, Rpf8DataFileDevice> Devices;
        public Dictionary<string, List<string>> ExtraMap; //(pack_patch etc)  map dlcName -> extra paths, in order, from SExtraTitleUpdateData
        public Rpf8DataPack BasePack; //rdr3.meta
        public List<Rpf8DataPack> MandatoryPacks; //packs in dlclist.xml
        public Dictionary<string, Rpf8LevelData> Levels; //from levels.meta
        public Dictionary<string, Rpf8ContentChangeSet> ContentChangeSets;
        public Dictionary<string, Rpf8ContentChangeSetGroup> ContentChangeSetGroups; //key:group
        public Dictionary<string, Rpf8DataFile> DataFiles;
        public Dictionary<string, List<Rpf8FileEntry>> EnabledDataFiles;
        public List<Rpf8File> EnabledRpfFiles;
        public Dictionary<JenkHash, Rpf8FileEntry>[] StreamEntries;
        public Dictionary<JenkHash, DataBag2> AllArchetypes;
        public Dictionary<JenkHash, JenkHash> GtxdHierarchy;
        public Dictionary<JenkHash, JenkHash>[] HDTxdBindings; //AT_TXD, AT_DRB, AT_DWD, AT_FRG
        public Dictionary<JenkHash, DataBag2> BoundsCache;
        public Dictionary<JenkHash, DataBag2> MapDataCache;
        public Dictionary<JenkHash, DataBag2> MapDataGroupManifest;
        public Dictionary<JenkHash, DataBag2> InteriorManifest;
        public Dictionary<JenkHash, DataBag2> InteriorProxyCache;
        public Dictionary<JenkHash, JenkHash> InteriorBoundsLookup;
        public Dictionary<JenkHash, CAssetOwnerEntry> AssetOwnerMap;
        public Dictionary<Rpf8FileEntry, byte[]> AllYtypsData;
        public Dictionary<Rpf8FileEntry, byte[]> AllYchsData;
        public Dictionary<Rpf8FileEntry, byte[]> AllYmfsData;
        public bool UseStartupCache = false;


        public Rpf8DataFileMgr(Rpf8FileManager fman)
        {
            FileManager = fman;

            AllArchetypes = new Dictionary<JenkHash, DataBag2>();
            GtxdHierarchy = new Dictionary<JenkHash, JenkHash>();
            HDTxdBindings = new Dictionary<JenkHash, JenkHash>[4];
            for (int i = 0; i < 4; i++)
            {
                HDTxdBindings[i] = new Dictionary<JenkHash, JenkHash>();
            }
            BoundsCache = new Dictionary<JenkHash, DataBag2>();
            MapDataCache = new Dictionary<JenkHash, DataBag2>();
            MapDataGroupManifest = new Dictionary<JenkHash, DataBag2>();
            InteriorManifest = new Dictionary<JenkHash, DataBag2>();
            InteriorProxyCache = new Dictionary<JenkHash, DataBag2>();
            InteriorBoundsLookup = new Dictionary<JenkHash, JenkHash>();
            AssetOwnerMap = new Dictionary<JenkHash, CAssetOwnerEntry>();
            AllYtypsData = new Dictionary<Rpf8FileEntry, byte[]>();
            AllYchsData = new Dictionary<Rpf8FileEntry, byte[]>();
            AllYmfsData = new Dictionary<Rpf8FileEntry, byte[]>();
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
            bw.Write(AllYmfsData.Count);
            foreach (var kvp in AllYmfsData)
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
                var key = Rpf8Entry.ReadEntry(null, br) as Rpf8FileEntry;
                var dlen = br.ReadInt32();
                var val = br.ReadBytes(dlen);
                AllYtypsData[key] = val;
                var ytyp = FileManager.LoadDataBagPack(key, val);
                if (ytyp != null)
                {
                    LoadArchetypes(ytyp);
                }
            }
            var ychc = br.ReadInt32();
            for (int i = 0; i < ychc; i++)
            {
                var key = Rpf8Entry.ReadEntry(null, br) as Rpf8FileEntry;
                var dlen = br.ReadInt32();
                var val = br.ReadBytes(dlen);
                AllYchsData[key] = val;
                var cache = FileManager.LoadDataBagPack(key, val)?.Bag;
                if (cache != null)
                {
                    LoadCaches(cache);
                }
            }
            var ymfc = br.ReadInt32();
            for (int i = 0; i < ymfc; i++)
            {
                var key = Rpf8Entry.ReadEntry(null, br) as Rpf8FileEntry;
                var dlen = br.ReadInt32();
                var val = br.ReadBytes(dlen);
                AllYmfsData[key] = val;
                var manifest = FileManager.LoadDataBagPack(key, val)?.Bag;
                if (manifest != null)
                {
                    LoadMapDataGroups(manifest);
                    LoadAssetOwnerMap(manifest);
                    LoadImapAliases(manifest);
                    LoadInteriors(manifest);
                }
            }
            UseStartupCache = true;
        }


        private Rpf8DataFileDevice GetDevice(string deviceName)
        {
            if (!Devices.TryGetValue(deviceName, out var device))
            {
                device = new Rpf8DataFileDevice(this, deviceName);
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
        public Rpf8Entry MapLookup(string path)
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
        public DataBag2 MetaDlcLoad(string dlcname, string dlcpath, string name, out string path)
        {
            ExtraMap.TryGetValue(dlcname, out var extra);
            if (extra != null)
            {
                for (int n = extra.Count - 1; n >= 0; n--)
                {
                    path = extra[n];
                    var bag = MetaLoad(path + name);
                    if (bag != null) return bag;
                }
            }
            path = dlcpath;
            return MetaLoad(dlcpath + name);
        }
        public byte GetStreamEntriesIndex(Rpf8FileExt ext)
        {
            var fileextid = (byte)ext;
            if (fileextid >= 64) fileextid = (byte)(fileextid - 64 + 14);
            return fileextid;
        }
        public Rpf8FileEntry TryGetStreamEntry(JenkHash hash, Rpf8FileExt ext)
        {
            var fileextid = GetStreamEntriesIndex(ext);
            if (fileextid < StreamEntries.Length)
            {
                if (StreamEntries[fileextid].TryGetValue(hash, out var entry))
                {
                    return entry;
                }
            }
            return null;
        }
        public void AddStreamEntry(JenkHash hash, Rpf8FileExt ext, Rpf8FileEntry entry)
        {
            var fileextid = GetStreamEntriesIndex(ext);
            if (fileextid < StreamEntries.Length)
            {
                StreamEntries[fileextid][hash] = entry;
            }


            //perform actions depending on file type, eg add to AllArchetypes
            if (ext == Rpf8FileExt.ymf)
            {
                EnableYmfFile(entry);
            }
            if (ext == Rpf8FileExt.ytyp)
            {
                EnableYtypFile(entry);//HACK ATTACK lol.. but maybe this is ok? somehow need to preserve old entries
            }


        }
        public void RemoveStreamEntry(JenkHash hash, Rpf8FileExt ext)
        {
            var fileextid = GetStreamEntriesIndex(ext);
            if (fileextid < StreamEntries.Length)
            {
                StreamEntries[fileextid].Remove(hash);
            }

            //perform actions depending on file type, eg remove from AllArchetypes
            //TODO

        }


        public void Init()
        {
            Devices = new Dictionary<string, Rpf8DataFileDevice>();
            ExtraMap = new Dictionary<string, List<string>>();
            ContentChangeSets = new Dictionary<string, Rpf8ContentChangeSet>();
            ContentChangeSetGroups = new Dictionary<string, Rpf8ContentChangeSetGroup>();
            DataFiles = new Dictionary<string, Rpf8DataFile>();
            EnabledDataFiles = new Dictionary<string, List<Rpf8FileEntry>>();
            EnabledRpfFiles = new List<Rpf8File>();
            var typecount = 14 + 24; //Rpf8FileEntry.BaseExts.Length + Rpf8FileEntry.ExtraExts.Length;
            StreamEntries = new Dictionary<JenkHash, Rpf8FileEntry>[typecount];
            for (int i = 0; i < StreamEntries.Length; i++)
            {
                StreamEntries[i] = new Dictionary<JenkHash, Rpf8FileEntry>();
            }


            var mountmanifest = FileManager.GetFileDataBag("appdata0_update.rpf\\mountmanifest_tu.xml"); //load MountManifest
            if (mountmanifest == null) return;
            var mounts = mountmanifest.GetBags(0x70199276); //"Mounts"
            if (mounts == null) return;
            foreach (var mount in mounts)
            {
                var isCrc = mount.GetBoolean(0x4091AE43);//"IsCrcMount"
                var path = mount.GetString(0x5B183DDC); //"Path"
                var mountPoint = mount.GetString(0xDC79CE51); //"MountPoint"

                if ((path != null) && (mountPoint != null))
                {
                    GetDevice(mountPoint).MountRpfEntries(path);
                    if (isCrc)
                    {
                        GetDevice(mountPoint + "crc").MountRpfEntries(path);//is this right? or does something else tell to create the crc devices?
                    }
                }
            }

            var dlcpacksDevice = GetDevice("dlcpacks");//mount dlcpacks folder to dlcpacks:/ device  -is there any file telling the game to do this?
            foreach (var root in FileManager.RootArchives)
            {
                var rootpath = root.Path.ToLowerInvariant().Replace('\\', '/');
                if (rootpath.StartsWith("x64/dlcpacks/"))
                {
                    rootpath = rootpath.Substring(13);
                    JenkIndex.Ensure(rootpath, "RDR2");
                    var roothash = JenkHash.GenHash(rootpath);
                    dlcpacksDevice.MainMap[roothash] = root.Root as Rpf8Entry;
                }
            }

            GetDevice("common").AddExtraMapping("update_common:/common/");//these mappings seem to be necessary to load some stuff
            GetDevice("commoncrc").AddExtraMapping("update_common:/common/");
            GetDevice("platform").AddExtraMapping("update_platform:/x64/");
            GetDevice("platformcrc").AddExtraMapping("update_platform:/x64/");

            var extratu = MetaLoad("common:/data/extratitleupdatedata.meta"); //load SExtraTitleUpdateData (patches)
            if (extratu == null) return;
            var emounts = extratu.GetBags(0x70199276); //"Mounts"
            if (emounts == null) return;
            foreach (var emount in emounts)
            {
                var dlcName = emount.GetString(0x8B566EA2); //"dlcName"
                var mappings = emount.GetBags(0x972EE0A3); //"mappings"
                if (mappings != null)
                {
                    foreach (var mapping in mappings)
                    {
                        var deviceType = mapping.GetString(0xF525A1CB); //"DeviceType"
                        var pathToMap = mapping.GetString(0xA63ED6CB); //"PathToMap"

                        var deviceName = dlcName.ToLowerInvariant();
                        switch (deviceType)
                        {
                            case "DM_DLCROOT": //should really map to the dlc's device name...
                                if (!ExtraMap.TryGetValue(deviceName, out var emlist))
                                {
                                    emlist = new List<string>();
                                    ExtraMap[deviceName] = emlist;
                                }
                                emlist.Add(pathToMap);
                                break;
                            case "DM_COMMON": 
                                deviceName = "common";
                                GetDevice(deviceName).AddExtraMapping(pathToMap);
                                break;
                            case "DM_PLATFORM": 
                                deviceName = "platform"; 
                                pathToMap = pathToMap.Replace("%PLATFORM%", "x64");
                                GetDevice(deviceName).AddExtraMapping(pathToMap);
                                break;
                            default:
                                break;
                        }

                    }
                }
            }
            if (ExtraMap.TryGetValue("base", out var extrabase))
            {
                //extrabase.Add("update_common:/pack_patch/base/");//not sure if this should be in there or not
            }


            var dlclist = MetaLoad("common:/data/dlclist.xml"); //load SMandatoryPacksData
            var dlclistPacks = dlclist.GetBags(0x8BC90C94);//"Packs"
            if (dlclistPacks == null) return;

            MandatoryPacks = new List<Rpf8DataPack>();
            foreach (var dlclistPack in dlclistPacks)
            {
                var path = dlclistPack.GetString(0x5B183DDC);//"Path"                       eg. "dlcpacks:/opt001/dlc.rpf"
                var type = dlclistPack.GetString(0xEF3665C9);//"Type"                       eg. "PT_RPF" or "PT_BASEPKG" or null
                var condition = dlclistPack.GetString(0x86C3D806);//"Condition"             eg. "$row=true"
                var backupData = dlclistPack.GetBags(0x4CE8C0F2);//"BackupData"
                if (condition != null)
                {
                    switch (condition)
                    {
                        case "$row=true": //this seems to be the only option
                            break;
                        default:
                            break;
                    }
                }
                if (backupData != null)
                {
                    foreach (var item in backupData)//only a few of these, what to do with them?
                    {
                        var backupContent = item.GetString(0x95613699);//"BackupContent"    eg. "update:/pack_patch/opt001/content.xml"
                        var readAs = item.GetString(0x26D02E68);//"ReadAs"                  eg. "dlc_opt001CRC:/content.xml"
                    }
                }

                var pathnoslash = path.EndsWith("/") ? path.Substring(0, path.Length - 1) : path;
                var dlcpath = pathnoslash + "/";
                var dlcname = "base";
                if (type != "PT_BASEPKG")
                {
                    var idx = pathnoslash.LastIndexOf('/');
                    if (idx != -1)
                    {
                        dlcname = pathnoslash.Substring(0, idx);
                        idx = dlcname.LastIndexOf('/');
                        dlcname = dlcname.Substring(idx + 1).ToLowerInvariant(); //this is a total hacque, but what else to do?
                    }
                }

                //load pack's setup2.xml and content, using the given path...
                //have to use MetaDlcLoad here which uses the ExtraMap, since we don't know the dlc's device name until after setup2.xml is loaded! not sure how the game handles this...
                var setup2 = MetaDlcLoad(dlcname, dlcpath, "setup2.xml", out var setupPath);
                if (setup2 == null)
                { continue; }

                var dlcPack = new Rpf8DataPack(dlcname, dlcpath, setup2);
                if (dlcPack.datFile == null)
                { continue; }

                var content = MetaDlcLoad(dlcname, dlcpath, dlcPack.datFile, out var contentPath);
                if (content == null)
                { continue; }


                dlcPack.DlcListData = dlclistPack;
                dlcPack.Setup2Path = setupPath;
                dlcPack.ContentPath = contentPath;
                dlcPack.LoadDatFileContent(this, content);


                MandatoryPacks.Add(dlcPack);
            }
            MandatoryPacks.Sort((a, b) =>
            {
                var c0 = a.order.CompareTo(b.order);
                if (c0 != 0) return c0;
                return a.minorOrder.CompareTo(b.minorOrder);
            });


            var levelsymt = MetaLoad("platform:/data/levels");
            if (levelsymt == null) return;
            var aLevelsData = levelsymt.GetBags(0x61EF32B0);//"aLevelsData"
            if (aLevelsData == null) return;

            Levels = new Dictionary<string, Rpf8LevelData>();
            foreach (var levelData in aLevelsData)
            {
                var level = new Rpf8LevelData(levelData);
                Levels[level.cTitle] = level;
            }
            Levels.TryGetValue("MO_JIM_L11", out var rdr3level);
            if (rdr3level == null) return;

            var rdr3meta = MetaLoad(rdr3level.cFilename.Replace('\\', '/') + ".meta");
            if (rdr3meta == null) return;
            var rdr3pack = new Rpf8DataPack(rdr3level.cFriendlyName);
            rdr3pack.LoadDatFileContent(this, rdr3meta);
            BasePack = rdr3pack;
            if (BasePack.dataFiles != null)
            {
                foreach (var kvp in BasePack.dataFiles)
                {
                    DataFiles[kvp.Key] = kvp.Value;
                }
            }



            var maxDLC = "";//don't load past the selected DLC level - TODO: make this a setting
            foreach (var pack in MandatoryPacks)
            {

                //mount up the DLC contents
                var deviceName = pack.deviceName?.ToLowerInvariant();
                var device = GetDevice(deviceName);
                var path = pack.Path;
                if (path.EndsWith("/")) path = path.Substring(0, path.Length - 1);

                ExtraMap.TryGetValue(pack.nameHash, out var extra);
                if (extra != null)
                {
                    foreach (var epath in extra)
                    {
                        device.AddExtraMapping(epath);
                    }
                }

                device.ReMountEntries(path);



                //assemble all the content changesets into the groups
                foreach (var kvp in pack.contentChangeSetGroups)
                {
                    var groupname = kvp.Key;
                    ContentChangeSetGroups.TryGetValue(groupname, out var group);
                    if (group == null)
                    {
                        group = new Rpf8ContentChangeSetGroup();
                        ContentChangeSetGroups[groupname] = group;
                    }
                    if (kvp.Value != null)
                    {
                        foreach (var changesetname in kvp.Value)
                        {
                            if (pack.contentChangeSets.TryGetValue(changesetname, out var changeset))
                            {
                                group.ChangeSets.Add(changeset);

                                if (ContentChangeSets.ContainsKey(changesetname))
                                { }
                                ContentChangeSets[changesetname] = changeset;
                            }
                            else
                            { }//couldn't find changeset - only a couple of hits here, possibly errors on R* side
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
                        if (DataFiles.ContainsKey(kvp.Key))
                        { }
                        DataFiles[kvp.Key] = kvp.Value;
                    }
                }



                if (pack.Name == maxDLC) break;
            }




            if (BasePack.dataFiles != null)
            {
                foreach (var kvp in BasePack.dataFiles)
                {
                    EnableDataFile(kvp.Value);
                }
            }
            var defaultymt = MetaLoad("platform:/data/default");
            var defaultpack = new Rpf8DataPack(rdr3level.cFriendlyName);
            defaultpack.LoadDatFileContent(this, defaultymt);
            if (defaultpack.dataFiles != null)
            {
                foreach (var kvp in defaultpack.dataFiles)
                {
                    DataFiles[SanitizeFilePath(kvp.Key)] = kvp.Value;
                    EnableDataFile(kvp.Value);
                }
            }

            var activateChangesetGroups = new[] {
                "GROUP_STARTUP",
                "GROUP_EARLY_ON",
                "INIT_LEVEL_WITH_MAP_UNLOADED_PRE",
                "INIT_LEVEL_WITH_MAP_UNLOADED",
                "GROUP_UPDATE_SCRIPT",
                "GROUP_UPDATE_TEXT",
                "GROUP_UPDATE_STREAMING",
                "GROUP_UPDATE_WEAPON_PATCH",
                "GROUP_MAP",
                "GROUP_MAP_SP",
                "INIT_SESSION",
                "GROUP_ON_DEMAND",
            };
            foreach (var changesetGroupName in activateChangesetGroups)
            {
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
                            if (mcs.filesToEnable != null)
                            {
                                foreach (var file in mcs.filesToEnable)
                                {
                                    EnableDataFile(file, true);
                                }
                            }
                        }
                    }
                }
            }


            if (UseStartupCache == false)
            {
                var typents = StreamEntries[GetStreamEntriesIndex(Rpf8FileExt.ytyp)];//ytyp
                if (typents != null)
                {
                    //Core.Engine.Console.Write("RDR2.Init", "Loading Archetypes...");
                    foreach (var typent in typents)
                    {
                        EnableYtypFile(typent.Value);
                    }
                }
            }
        }

        private void EnableDataFile(string file, bool mapChangeset = false)
        {
            if (!DataFiles.TryGetValue(file, out var dataFile))
            { return; }
            EnableDataFile(dataFile, mapChangeset);
        }
        private void EnableDataFile(Rpf8DataFile dataFile, bool mapChangeset = false)
        {
            if (dataFile == null)
            { return; }
            switch (dataFile.fileType)
            {
                case "OVERLAY_INFO_FILE": EnableOverlayInfoFile(dataFile); break;
                case "EXTRA_FOLDER_MOUNT_DATA": EnableExtraFolderMountFile(dataFile); break;
                case "RPF_FILE": EnableRpfFile(dataFile, mapChangeset); break;

                #region all file types
                case "PERMANENT_ITYP_FILE":
                case "DLC_ITYP_REQUEST":
                case "LOADING_SCREEN_DATA_FILE":
                case "WHEEL_INFO_FILE":
                case "WHEEL_SLOT_FILE":
                case "PED_METADATA_FILE":
                case "METAPED_SETTINGS":
                case "METAPED_ASSETS":
                case "METAPED_SHOP_ITEMS":
                case "VFXVEHICLEINFO_FILE":
                case "VEHICLE_AMV_FILE":
                case "VEHICLE_FOG_VOLUME_FILE":
                case "VEHICLE_LAYOUTS_FILE":
                case "VEHICLE_METADATA_FILE":
                case "VEHICLE_VARIATION_FILE":
                case "CARCOLS_FILE":
                case "CARMODCOLS_FILE":
                case "TRANSPORT_ANIMATIONS_FILE":
                case "MOTIONDBG_FOLDER":
                case "AUDIO_WAVEPACK":
                case "AUDIO_GAMEDATA":
                case "AUDIO_SOUNDDATA":
                case "AUDIO_SYNTHDATA":
                case "AUDIO_CURVEDATA":
                case "AUDIO_SPEECHDATA":
                case "AUDIO_DYNAMIXDATA":
                case "AUDIO_BUFFERED_GAMEDATA":
                case "AUDIO_BUFFERED_SOUNDDATA":
                case "MEMGRPS_FOLDER":
                case "RESIDENT_TXD":
                case "PROJ_DECAL_TXD_OVERRIDE_FILE":
                case "EXPRESSION_SETS_FILE":
                case "CLIP_SETS_FILE":
                case "MOTION_SETS_FILE":
                case "CLIP_DICTIONARY_BUDGET_FLAGS_FILE":
                case "MOTION_DICTIONARY_BUDGET_FLAGS_FILE":
                case "DLC_WEAPON_PICKUPS":
                case "WEAPON_TXD_CHAIN_FILE":
                case "WEAPON_METADATA_FILE":
                case "PED_BRAWLING_REFERENCE_FILE":
                case "PED_BRAWLING_STYLE_FILE":
                case "AI_KNOWLEDGE_FILE":
                case "WEAPONCOMPONENTSINFO_FILE":
                case "WEAPON_ANIMATIONS_FILE":
                case "WEAPON_HOLDING_ANIMATIONS_FILE":
                case "WEAPONINFO_FILE":
                case "WEAPONINFO_MP_PATCH_FILE":
                case "VFXWEAPONINFO_FILE":
                case "SATCHEL_ITEMS_FILE":
                case "COVER_WEAPON_FILE":
                case "SWATCHES_TXD":
                case "HANDLING_FILE":
                case "AIM_UPPER_BODY_DATA_FILE":
                case "ONLINE_SERVICES_CONFIG":
                case "VFX_SETTINGS_FILE":
                case "VFXPEDINFO_FILE":
                case "VFXMATERIALINFO_FILE":
                case "VFXINTERIORINFO_FILE":
                case "VFXREGIONINFO_FILE":
                case "VFXVOLUMEPLACEMENTINFO_FILE":
                case "VFXLIGHTNINGINFO_FILE":
                case "PTFXASSETINFO_FILE":
                case "VFXENTITYINFO_FILE":
                case "VFXEXPLOSIONINFO_FILE":
                case "VFXLIQUIDINFO_FILE":
                case "VFXSCRIPTINFO_FILE":
                case "VFXCUTSCENEINFO_FILE":
                case "VFXPROJECTILEINFO_FILE":
                case "VFXBLOODINFO_FILE":
                case "VFXWHEELINFO_FILE":
                case "VFXCOLLISIONINFO_FILE":
                case "VFXFIREINFO_FILE":
                case "VFXWATERINFO_FILE":
                case "VFXVEGETATIONINFO_FILE":
                case "DECALINFO_FILE":
                case "WINDINFO_FILE":
                case "LIGHTEMITTERINFO_FILE":
                case "DAMAGEMODELINFO_FILE":
                case "VFXANIMINFO_FILE":
                case "VFXGROUPINFO_FILE":
                case "EAGLEEYEINFO_FILE":
                case "DECALOVERRIDEINFO_FILE":
                case "INTERACTIVEFIREINFO_FILE":
                case "PROC_META_FILE":
                case "AMBIENT_SCANNER_ENUM_FILE":
                case "DOOR_TUNING_FILE":
                case "VEHICLE_BONE_COLLISION_FLAG_FILE":
                case "PED_REASONER_FILE":
                case "AI_MARKUP_FILE":
                case "SCENARIO_PERS_PROP_FILE":
                case "AMV_LOW_RES_GRID_FILE":
                case "AMV_HIGH_RES_GRID_FILE":
                case "AMV_GROUP_DEFINITIONS_FILE":
                case "SCENARIO_POINTS_FILE_RESOURCED":
                case "GENERATED_SCENARIO_POINTS_FILE_RESOURCED":
                case "PROP_SCENARIOS_FILE":
                case "PROP_SET_SCENARIOS_FILE":
                case "CUSTOM_OBJECT_COVER_POINTS_SETS_FILE":
                case "AMBIENT_SCANNER_FILE":
                case "AMBIENT_SCANNER_IPL_FILE":
                case "TIMECYCLE_FILE":
                case "TIMECYCLEMOD_FILE":
                case "MISSION_METADATA_FILE":
                case "TIME_FILE":
                case "TIME_WEATHER_FILE":
                case "WEATHER_FILE":
                case "WATER_FILE":
                case "WATERFOG_TGS_INFO_FILE":
                case "MISTMAP_TGS_INFO_FILE":
                case "FALLEN_SNOW_TGS_INFO_FILE":
                case "UNDERWATERHEIGHT_TGS_INFO_FILE":
                case "PATH_ZONES_FILE":
                case "POPGRP_FILE":
                case "POPSCHED_FILE":
                case "POPZONE_FILE":
                case "TRAINCONFIGS_FILE":
                case "TRAINTRACK_FILE":
                case "TROLLEY_CABLE_TRACK_FILE":
                case "WORLD_HEIGHTMAP_FILE":
                case "WORLD_WATERHEIGHT_FILE":
                case "PROP_SET_TUNING_FILE":
                case "PERSCHARS_INFO_FILE":
                case "VEHICLE_POPULATION_FILE":
                case "CUSTOM_MODEL_BOUNDS_FILE":
                case "OBJ_COVER_TUNING_FILE":
                case "BAR_BRAWL_FILE":
                case "FLEE_FILE":
                case "FLUID_VESSELS_FILE":
                case "ENVIRONMENTAL_WATER_DISTURBERS_FILE":
                case "DYNAMIC_SCENARIOS_FILE":
                case "GRIDSTREAMER_INFO_FILE":
                case "SLOWNESS_ZONES_FILE":
                case "SCENIC_VIEWS_FILE":
                case "ZONED_ASSET_FILE":
                case "CONVEX_HULL_MODIFIER_VOLUMES_FILE":
                case "IDLE_PREFERENCE_FILE":
                case "FLOCK_VARIATIONS_FILE":
                case "EMOTE_INFO_FILE":
                case "mJZFaAA_0x66B2F671":
                case "MAPZONES_FILE":
                case "MARKERSINFO_FILE":
                case "CHECKPOINTSINFO_FILE":
                case "CONSTELLATIONS_FILE":
                case "IeUClzA_0x578A23BD":
                case "GvLeJDA_0x886D3FF0":
                case "BENDABLEPLANTS_FILE":
                case "STREAMING_REQUEST_LISTS_FILE":
                case "PED_PERSONALITY_FILE":
                case "VEHICLE_CAMERA_OFFSETS_FILE":
                case "FRONTEND_MENU_FILE":
                case "LEADERBOARD_DATA_FILE":
                case "STATS_GROUP_ITEM_SETS_FILE":
                case "XtRTsXA_0x793734AD":
                case "QEFNWJA_0x4F04BED0":
                case "RADIO_FILE":
                case "DEFAULT_TASK_DATA_FILE":
                case "MOTION_TASK_DATA_FILE":
                case "MOUNT_TUNE_FILE":
                case "PED_BOUNDS_FILE":
                case "DOOR_INTERACTION_DATA_FILE":
                case "PED_DUELING_FILE":
                case "GRAVITY_WELL_DEFS_FILE":
                case "LASSO_DATA_FILE":
                case "SCENE_TERRAIN_ANALYZER_DATA_FILE":
                case "CARRYING_DATA_FILE":
                case "LOOT_CONFIG_FILE":
                case "LOOT_TABLE_CONDITIONS_FILE":
                case "LOOT_TABLES_FILE":
                case "LOOT_TABLES_FILE_MP":
                case "LOOT_SOUNDS_FILE":
                case "LOOT_VFX_FILE":
                case "JHDwOpA_0xD371F2CD":
                case "QsjpoUA_0xB463F2DB":
                case "KDPJvGA_0xC98BD115":
                case "DEFAULT_CARRIABLES_DATA_FILE":
                case "DEFAULT_LOOT_DATA_FILE":
                case "LOOT_ITEMS_DATA_FILE":
                case "SCENARIO_PROP_DATA_FILE":
                case "PED_HEALTH_FILE":
                case "PED_NAV_CAPABILITES_FILE":
                case "PED_COMPONENT_SETS_FILE":
                case "PED_PERCEPTION_FILE":
                case "PED_IK_SETTINGS_FILE":
                case "GESTURE_CONDITIONS_FILE":
                case "PED_GESTURE_SETTINGS_FILE":
                case "PED_TASK_DATA_FILE":
                case "PED_SPECIAL_ABILITIES_FILE":
                case "DISPATCH_DATA_FILE":
                case "DEFORMABLE_OBJECTS_FILE":
                case "TUNABLE_OBJECTS_FILE":
                case "LOADOUTS_FILE":
                case "FIRINGPATTERNS_FILE":
                case "MOTIVATIONS_FILE":
                case "AMBIENT_PED_MODEL_SET_FILE":
                case "AMBIENT_PROP_MODEL_SET_FILE":
                case "AMBIENT_VEHICLE_MODEL_SET_FILE":
                case "LADDER_METADATA_FILE":
                case "CAMERA_METADATA_FILE":
                case "sKFYRAA_0x1D4D6564":
                case "qZFKMRA_0x0E3041B8":
                case "LIGHTING_DATA_MANAGER_FILE":
                case "EXPLOSION_INFO_FILE":
                case "ZFPUDSA_0xDDA81DAD":
                case "quZqkBA_0xC870D0FC":
                case "NmALxSA_0x2436E878":
                case "sXzdUIA_0x440A9E62":
                case "uLgcvQA_0x03988D65":
                case "xyWwSCA_0x34221B50":
                case "ACTION_TABLE_DEFINITIONS":
                case "gqHUDYA_0xE4D87F60":
                case "ACTION_TABLE_RESULTS":
                case "ACTION_TABLE_IMPULSES":
                case "ACTION_TABLE_INTERRELATIONS":
                case "hxlDZKA_0x15C553A2":
                case "qjlHqAA_0x2DE38B84":
                case "ZtJAmIA_0xD8FAB2EC":
                case "rlxDETA_0xA0CB6547":
                case "ACTION_TABLE_HOMINGS":
                case "asUYUIA_0x316182C5":
                case "ACTION_TABLE_DAMAGES":
                case "ACTION_TABLE_STRIKE_BONES":
                case "ACTION_TABLE_RUMBLES":
                case "ACTION_TABLE_BRANCHES":
                case "ExHVMjA_0x44F9EB8D":
                case "zjJcKBA_0x8BDDFCBD":
                case "CLIMB_TUNE_FILE":
                case "RELATIONSHIPS_FILE":
                case "ZwEiSUA_0x74083861":
                case "PERSISTENCE_CONSTANTS_FILE":
                case "MODEL_AGING_FILE":
                case "TASK_LOCO_FILE":
                case "SPEED_VOLUMES_FILE":
                case "OBJECT_EXPLOSION_INFO_FILE":
                case "COMPANION_BEHAVIOR_ANALYSIS_FILE":
                case "COMPANION_PERSONALITY_FILE":
                case "QqfDQJA_0x1FE7656B":
                case "REFERENCED_CONDITIONS_FILE":
                case "wVLAyAA_0xCE439F21":
                case "UI_TRACKING_FILE":
                case "PTFXSHADERINFO_FILE":
                case "PED_SPEED_DATA_FILE":
                case "NM_ART_FILE":
                case "YcLgmEA_0x48AC3E2D":
                case "DAMAGE_DATA_FILE":
                case "LOOT_ITEM_MATRIX_FILE":
                case "STzosJA_0x27CBA7D2":
                case "zGzOABA_0x14FA2DDE":
                case "HKcrrlA_0xCC253FA0":
                case "UNFveDA_0x69BA843D":
                case "nOQZtKA_0xAAD88FA6":
                case "MFrVjCA_0xA119C847":
                case "RBJuaGA_0xC007E0AF":
                case "CKPdQYA_0x22139B6D":
                case "otnYlaA_0xCB0391E6":
                case "iSWMGQA_0x590824C4":
                case "TREE_INFO_FILE":
                case "STRAFE_ANIMATION_FILE":
                case "YjTyUJA_0xC8A8522B":
                case "DDQUpTA_0x2B277A51":
                case "kwYHkHA_0x05752057":
                case "PED_DAMAGE_INFO_FILE":
                case "SPECIES_FILE":
                case "SPECIES_RELATIONS_FILE":
                case "ANIMAL_TUNING_FILE":
                case "FLOCK_TUNING_FILE":
                case "PED_ATTRIBUTE_FILE":
                case "MODEL_INDICES_FILE":
                case "PTFX_SHADERINFO_FILE":
                case "PTFX_QUALITYSETTINGS_FILE":
                case "YrJyREA_0xB68C9646":
                case "lOVfXAA_0xB55C7C9C":
                case "zONlgAA_0x5AD6321C":
                case "DhJqKNA_0x24162D27":
                case "COVER_HELPERS_FILE":
                case "kxppTDA_0xDD11711C":
                case "ITEM_INTERACTION_INFO_FILE":
                case "FISHING_INTERACTION_DATA_FILE":
                case "lDxqnEA_0x186204FC":
                case "HLkmBZA_0xA3A87FB6":
                case "COVER_STREAMING_FILE":
                case "zMVtRAA_0x6E38CA3F":
                case "IihTYAA_0x26D3B9F0":
                case "COMPENDIUM":
                case "COMPENDIUM_MP":
                case "COLLECTABLES_SP":
                case "COLLECTABLES_MP":
                case "JkXyUAB_0xB2B575A3":
                case "CoNCAJA_0xF53A8C0B":
                case "EjOdrAA_0x0EC47CA6":
                case "KiLsxXA_0xFB65A5C9":
                case "WaWSqOA_0xA5A3502E":
                case "TSHzeBA_0x5438022C":
                case "mjWGtOA_0x37493E72":
                    EnableFile(dataFile);
                    break;
                #endregion


                default:
                    break;
            }


        }

        private void EnableOverlayInfoFile(Rpf8DataFile dataFile)
        {
            var file = MetaLoad(dataFile.filename);
            if (file == null)
            { return; }

            var overlayInfos = file.GetBags(0x8B2683C8);//"overlayInfos"
            if (overlayInfos == null)
            { return; }

            foreach (var overlayInfo in overlayInfos)
            {
                var oi = new Rpf8OverlayInfo(overlayInfo);
                if (ContentChangeSetGroups.TryGetValue(oi.changeSetGroupToExecuteWith, out var csg))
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

                        if (!ContentChangeSets.TryGetValue(oi.changeSet, out oi.ChangeSet))
                        { } //what to do with changesets not found?? possibly error on R* part?
                    }
                }
                else
                { }
            }

        }
        private void EnableExtraFolderMountFile(Rpf8DataFile dataFile)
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
                var devicePathResolver = folderMount.GetBag(0x6A583158);//"devicePathResolver"
                if (devicePathResolver != null)
                {
                    var FilePath = devicePathResolver.GetString(0x4D75AE24);//"FilePath"
                    var OrderType = devicePathResolver.GetString(0x72C3330A);//"OrderType"
                    if (devicePathResolver.Class.Fields.Length > 2)
                    { }
                    switch (OrderType)
                    {
                        case "DOT_FIRST":
                            break;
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

                path = SanitizeFilePath(path);
                if (!path.EndsWith("/")) path = path + "/";

                var device = GetDevice(deviceName);
                device.AddExtraMapping(path);
            }

        }
        private void EnableRpfFile(Rpf8DataFile dataFile, bool mapChangeSet)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            var entry = MapLookup(filename);
            if (entry == null)
            { return; }//some entries hit here, eg rpf's we can't read, and some UI rpf's (not sure why)

            Core.Engine.Console.Write("RDR2.EnableRpfFile", entry.Path);

            if (entry is Rpf8DirectoryEntry dir)
            {
                var rpf = dir.Archive as Rpf8File;
                if (rpf != null)
                {
                    EnabledRpfFiles.Add(rpf);

                    foreach (var rpfentry in rpf.AllEntries)
                    {
                        if (rpfentry is Rpf8FileEntry fe)
                        {
                            var fileextid = GetStreamEntriesIndex(fe.FileExtId);
                            if (fileextid < StreamEntries.Length)
                            {
                                StreamEntries[fileextid][fe.FileHash] = fe;
                            }

                            if (UseStartupCache == false)
                            {
                                switch (fe.FileHash)
                                {
                                    case 0xAD680BC3: EnableYmfFile(fe); break; //"_manifest"
                                    case 0xD50EBAA1: EnableYchFile(fe); break; //"_cache"
                                    case 0x8CE32B76: EnableGtxdFile(fe); break; //"gtxd"
                                }
                            }
                        }
                        else
                        { }
                    }

                }
            }
            else
            { }

        }
        private void EnableFile(Rpf8DataFile dataFile)
        {
            if (dataFile.filename == null)
            { return; }

            var filename = SanitizeFilePath(dataFile.filename);

            var entry = MapLookup(filename) as Rpf8FileEntry;
            if (entry == null)
            { return; }

            if (EnabledDataFiles.TryGetValue(dataFile.fileType, out var flist) == false)
            {
                flist = new List<Rpf8FileEntry>();
                EnabledDataFiles[dataFile.fileType] = flist;
            }

            flist.Add(entry);

        }
        private void EnableYmfFile(Rpf8FileEntry fe)
        {
            Core.Engine.Console.Write("RDR2.EnableYmfFile", fe.Path);

            var data = FileManager.EnsureFileData(fe, null);
            AllYmfsData[fe] = data;

            var manifest = FileManager.LoadDataBagPack(fe, data)?.Bag;
            if (manifest != null)
            {
                LoadTxdRelationships(manifest);
                LoadHDTxdBindings(manifest);
                LoadMapDataGroups(manifest);
                LoadAssetOwnerMap(manifest);
                LoadImapAliases(manifest);
                LoadInteriors(manifest);

                var imapDependencies = manifest.GetBags(0x2BDA143F);//"imapDependencies"
                var imapDependencies_2 = manifest.GetBags(0xDD4C5CCC);//"imapDependencies_2"
                var itypDependencies_2 = manifest.GetBags(0xD2611C99);//"itypDependencies_2"
                var QFCESDA_0xE4E2A5F7 = manifest.Get(0xE4E2A5F7);
                var BwREReA_0x637C584A = manifest.Get(0x637C584A);

            }
            else
            { }
        }
        private void EnableYchFile(Rpf8FileEntry fe)
        {
            Core.Engine.Console.Write("RDR2.EnableYchFile", fe.Path);

            var data = FileManager.EnsureFileData(fe, null);
            AllYchsData[fe] = data;

            var cache = FileManager.LoadDataBagPack(fe, data)?.Bag;
            if (cache != null)
            {
                LoadCaches(cache);
            }
            else
            { }
        }
        private void EnableGtxdFile(Rpf8FileEntry fe)
        {
            Core.Engine.Console.Write("RDR2.EnableGtxdFile", fe.Path);

            var gtxd = FileManager.LoadDataBagPack(fe)?.Bag;
            if (gtxd != null)
            {
                LoadTxdRelationships(gtxd);
            }
            else
            { }
        }
        private void EnableYtypFile(Rpf8FileEntry fe)
        {
            Core.Engine.Console.Write("RDR2.EnableYtypFile", fe.Path);

            var data = FileManager.EnsureFileData(fe, null);
            AllYtypsData[fe] = data;

            var ytyp = FileManager.LoadDataBagPack(fe, data);
            if (ytyp != null)
            {
                LoadArchetypes(ytyp);

                //var txdRelationships = typ.Get(0x69ADF93) as DataBag2[];//"txdRelationships" (not used)
                //if (txdRelationships != null)
                //{ }
            }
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
                            //no hits here currently in RDR2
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
        private void LoadAssetOwnerMap(DataBag2 container)
        {
            var assetOwnerMap = container.GetBags(0x7F091F5A);//"assetOwnerMap"
            if (assetOwnerMap != null)
            {
                foreach (var kvp in assetOwnerMap)
                {
                    var key = kvp.GetHash(0x6098A50E);//"Key"
                    var item = kvp.GetBag(0x063FA3F2);//"Item"
                    if (item == null) continue;
                    if (key == 0) continue;
                    var aoe = new CAssetOwnerEntry(item);
                    if (AssetOwnerMap.ContainsKey(key))
                    { }
                    AssetOwnerMap[key] = aoe;
                }
            }
        }
        private void LoadImapAliases(DataBag2 container)
        {
            var imapAliases = container.Get(0x7DDADF44);//"imapAliases"
            if (imapAliases != null)
            {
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
        private void LoadCaches(DataBag2 container)
        {

            var staticBoundsCache = container.GetBag(0xBBE9E016);//"staticBoundsCache"
            if (staticBoundsCache != null)
            {
                var cacheEntries = staticBoundsCache.GetBags(0x16CB4432);//"cacheEntries"
                if (cacheEntries != null)
                {
                    foreach (var cacheEntry in cacheEntries)
                    {
                        var hash = cacheEntry.GetHash(0xA6CEB34F);//ybn name
                        //if (StaticBoundsCache.ContainsKey(hash))
                        //{ }
                        BoundsCache[hash] = cacheEntry;
                    }
                }
            }

            var mapDataCache = container.GetBag(0xBFBF83D9);//"mapDataCache"
            if (mapDataCache != null)
            {
                var cacheEntries = mapDataCache.GetBags(0x16CB4432);//"cacheEntries"
                if (cacheEntries != null)
                {
                    foreach (var cacheEntry in cacheEntries)
                    {
                        var nameHash = cacheEntry.GetHash(0x97CFED26);//"nameHash"
                        var parentNameHash = cacheEntry.GetHash(0xADF2C538);//"parentNameHash"
                        //if (MapDataCache.ContainsKey(nameHash))
                        //{ }
                        MapDataCache[nameHash] = cacheEntry;
                    }
                }
            }

            var interiorProxyCache = container.GetBag(0xF9199DAE);//"interiorProxyCache"
            if (interiorProxyCache != null)
            {
                var cacheEntries = interiorProxyCache.GetBags(0x16CB4432);//"cacheEntries"
                if (cacheEntries != null)
                {
                    foreach (var cacheEntry in cacheEntries)
                    {
                        var hash1 = cacheEntry.GetHash(0x4E292F18);//ytyp/ybn name
                        var hash2 = cacheEntry.GetHash(0x314F87F8);//ymap name
                        var str1 = cacheEntry.GetString(0x2EFA0869);//interior name
                        //if (InteriorProxyCache.ContainsKey(hash2))
                        //{ }
                        InteriorProxyCache[hash2] = cacheEntry;
                    }
                }
            }

        }

    }
    public class Rpf8DataFileDevice
    {
        public Rpf8DataFileMgr DataFileMgr;
        public Rpf8FileManager FileManager;
        public string Name;
        public Dictionary<JenkHash, Rpf8Entry> MainMap = new Dictionary<JenkHash, Rpf8Entry>();
        public List<string> ExtraMap = new List<string>();
        //public Dictionary<string, List<string>> ExtraMappings = new Dictionary<string, List<string>>();


        public Rpf8DataFileDevice(Rpf8DataFileMgr dfm, string name)
        {
            DataFileMgr = dfm;
            FileManager = dfm.FileManager;
            Name = name;
        }


        public void MountRpfEntries(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (FileManager.ArchiveDict.TryGetValue(path, out var archive))
            {
                foreach (Rpf8FileEntry entry in archive.AllEntries)
                {
                    var fhash = entry.FileHash;
                    Rpf8Entry ent = entry;
                    if (entry.IsArchive)
                    {
                        FileManager.ArchiveDict.TryGetValue(entry.PathLower, out var carch);
                        if (carch != null)
                        {
                            ent = carch.Root as Rpf8Entry;
                        }
                        else
                        { }//archives we can't read hit here
                        var rpfpath = fhash.ToString() + ".rpf"; //technically cheating
                        JenkIndex.Ensure(rpfpath, "RDR2");
                        fhash = JenkHash.GenHash(rpfpath);
                    }
                    if (MainMap.TryGetValue(fhash, out var exentry))
                    { }
                    MainMap[fhash] = ent;
                }
            }
            else
            {
                ////what to do here..? for eg "common/" and "x64/" paths
                //// -- perhaps it means to add redirects for anything already mounted starting with that path?
                //var didanything = false;
                //foreach (var root in RootArchives)
                //{
                //    var rootpath = root.Path.ToLowerInvariant().Replace('\\', '/');
                //    if (rootpath.StartsWith(path)) //is this right?? seems only way to mount audios?
                //    {
                //        rootpath = rootpath.Substring(path.Length);
                //        JenkIndex.Ensure(rootpath, "RDR2");
                //        var roothash = JenkHash.GenHash(rootpath);
                //        var rootdir = root.Root;
                //        if (device.TryGetValue(roothash, out var exentry))
                //        { }
                //        device[roothash] = rootdir as Rpf8Entry;
                //        //didanything = true;
                //    }
                //}
                //if (!didanything)
                //{ }//hit when path=="/common" - should we be re-mounting things here instead?
            }
        }
        public void ReMountEntries(string path)
        {
            var entry = DataFileMgr.MapLookup(path);
            if (entry is Rpf8DirectoryEntry dir)
            {
                var archive = dir.Archive;
                MountRpfEntries(archive.Path);
            }
            else
            {
                //base pack only hits this case, so we'll just set the first extra redirect to the given path
                ExtraMap.Insert(0, path + "/");
            }
        }


        public Rpf8Entry MapLookupHash(JenkHash hash)
        {
            if (MainMap.TryGetValue(hash, out var entry)) return entry;
            return null;
        }
        public Rpf8Entry MapLookup(string fileName)
        {
            //RedirMap.TryGetValue(deviceName, out var redirs);
            //if (redirs != null)
            //{
            //    for (int i = redirs.Count - 1; i >= 0; i--)
            //    {
            //        var redir = redirs[i];
            //    }
            //}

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



            var idx = fileName.IndexOf(".rpf");
            if (idx != -1)
            {
                var rpfname = fileName.Substring(0, idx + 4);
                var rpfhash = JenkHash.GenHash(rpfname);
                var rpfentry = MapLookupHash(rpfhash);
                if (rpfentry != null)
                {
                    if (fileName.Length < idx + 5)
                    {
                        return rpfentry;
                    }
                    fileName = fileName.Substring(idx + 5);
                    var fileHash = JenkHash.GenHash(fileName);
                    if (rpfentry is Rpf8DirectoryEntry rpfdir)
                    {
                        foreach (Rpf8FileEntry file in rpfdir.Files)//this is bad, rpf/dir should have its own lookup!
                        {
                            if (file.FileHash == fileHash)
                            {
                                return file;
                            }
                        }
                    }
                    else
                    { }
                }
                else
                { }
                return null;
            }
            else
            {
                var fileHash = JenkHash.GenHash(fileName);
                return MapLookupHash(fileHash);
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
    public class Rpf8DataPack
    {
        public string Name;
        public string Path;
        public string Setup2Path;
        public string ContentPath;
        public DataBag2 SetupData;
        public DataBag2 DlcListData;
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
        public Dictionary<string, string[]> contentChangeSetGroups;

        //fields from content.xml ("datFile")
        public object disabledFiles;
        public DataBag2[] includedXmlFiles;
        public object includedDataFiles;
        public Dictionary<string, Rpf8DataFile> dataFiles;
        public Dictionary<string, Rpf8ContentChangeSet> contentChangeSets;
        public object patchFiles;
        public string[] allowedFolders;


        public Rpf8DataPack(string name)
        {
            Name = name;
        }
        public Rpf8DataPack(string name, string path, DataBag2 setupData)
        {
            Name = name;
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
            var contentChangeSetGroupsData = setupData.GetBags(0x14D2E343);//"contentChangeSetGroups"
            if (contentChangeSetGroupsData != null)
            {
                contentChangeSetGroups = new Dictionary<string, string[]>();
                foreach (var contentChangeSetGroupData in contentChangeSetGroupsData)
                {
                    var nameHash = contentChangeSetGroupData.GetString(0xDF144583);//"NameHash"
                    var contentChangeSets = contentChangeSetGroupData.Get(0xD34A932D);//"ContentChangeSets"
                    if ((!string.IsNullOrEmpty(nameHash)) && (contentChangeSets is string[] strarr))
                    {
                        contentChangeSetGroups[nameHash] = strarr;
                    }
                    if (contentChangeSets == null)
                    { }
                }
            }
            else
            { }
        }

        public void LoadDatFileContent(Rpf8DataFileMgr dfm, DataBag2 content)
        {
            DatFileContents = content;
            disabledFiles = content.Get(0xB9670ADE);//"disabledFiles"
            includedXmlFiles = content.GetBags(0xC38F6DB2);//"includedXmlFiles"
            includedDataFiles = content.Get(0x8C588F35);//"includedDataFiles"
            patchFiles = content.Get(0xD20E15A8);//"patchFiles"
            allowedFolders = content.GetArray<string>(0xDA7749A3);//"allowedFolders"
            var _dataFiles = content.GetBags(0xF83AC9E3);//"dataFiles"
            var _contentChangeSets = content.GetBags(0x24A382B4);//"contentChangeSets"
            dataFiles = new Dictionary<string, Rpf8DataFile>();
            contentChangeSets = new Dictionary<string, Rpf8ContentChangeSet>();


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
                                    var df = new Rpf8DataFile(dataFile);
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
                        { }//one hit here for "common:/data/levels/rdr3/non_final.meta" (in rdr3.meta) - presumably it doesn't exist in release
                    }
                }
            }
            if (_dataFiles != null)
            {
                foreach (var dataFile in _dataFiles)
                {
                    var df = new Rpf8DataFile(dataFile);
                    if (!string.IsNullOrEmpty(df.filename))
                    {
                        if (dataFiles.ContainsKey(df.filename))
                        { }
                        dataFiles[df.filename] = df;
                    }
                }
            }
            if (_contentChangeSets != null)
            {
                foreach (var contentChangeSet in _contentChangeSets)
                {
                    var cc = new Rpf8ContentChangeSet(contentChangeSet);
                    if (!string.IsNullOrEmpty(cc.changeSetName))
                    {
                        contentChangeSets[cc.changeSetName] = cc;
                    }
                }
            }



            if (!(disabledFiles is string))
            { }
            if (!(includedDataFiles is string) && (includedDataFiles != null))
            { }
            if (!(patchFiles is string) && (patchFiles != null))
            { }

        }

        public override string ToString()
        {
            return Name;
        }
    }
    public class Rpf8DataFile
    {
        public DataBag2 _dataFile;
        public string filename;
        public string fileType;
        public string contents;
        public bool overlay;
        public bool disabled;
        public bool persistent;
        public bool devOnly;
        public bool doPostLoad;
        public string filter;
        public string installPartition;

        public Rpf8DataFile(DataBag2 dataFile)
        {
            _dataFile = dataFile;
            filename = dataFile.GetString(0x40CA983A);//"filename"
            fileType = dataFile.GetString(0x149281CE);//"fileType"
            contents = dataFile.GetString(0x2E85D584);//"contents"
            overlay = dataFile.GetBoolean(0x383BEA5E);//"overlay"
            disabled = dataFile.GetBoolean(0x994EDFE1);//"disabled"
            persistent = dataFile.GetBoolean(0xF9555DE7);//"persistent"
            devOnly = dataFile.GetBoolean(0xE9759387);//"devOnly"
            doPostLoad = dataFile.GetBoolean(0x6E74031D);//"doPostLoad"
            filter = dataFile.GetString(0x49DC73B3);//"filter"
            installPartition = dataFile.GetString(0xCF20534B);//"installPartition"

            switch (contents)
            {
                case null:
                case "CONTENTS_MAP":
                case "CONTENTS_PROPS":
                case "CONTENTS_ANIMATION":
                case "CONTENTS_DLC_MAP_DATA":
                    break;
                default:
                    break;
            }
            switch (filter)//what even is the point of this
            {
                case null:
                case "FILTER_NONE":
                    break;
                default:
                    break;
            }
            switch (installPartition)
            {
                case null:
                case "PARTITION_2":
                    break;
                default:
                    break;
            }

        }

    }
    public class Rpf8ContentChangeSetGroup
    {
        public List<Rpf8ContentChangeSet> ChangeSets = new List<Rpf8ContentChangeSet>();
        public Dictionary<string, Rpf8OverlayInfo> OverlayInfos = new Dictionary<string, Rpf8OverlayInfo>();

        public List<Rpf8ContentChangeSet> GetAllChangeSets()
        {
            var list = new List<Rpf8ContentChangeSet>();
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
    public class Rpf8ContentChangeSet
    {
        public DataBag2 _contentChangeSet;
        public string changeSetName;
        public object filesToInvalidate;
        public object filesToDisable;
        public string[] filesToEnable;
        public DataBag2 executionConditions;
        public List<Rpf8MapChangeSetData> mapChangeSetData;
        public object txdToLoad;
        public object txdToUnload;
        public object residentResources;
        public object unregisterResources;
        public bool requiresLoadingScreen;
        public string loadingScreenContext;
        public bool useCacheLoader;

        public Rpf8ContentChangeSet(DataBag2 contentChangeSet)
        {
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

            if (executionConditions != null)
            {
                var activeChangesetConditions = executionConditions.GetString(0x24DC695C);//"activeChangesetConditions"
                var genericConditions = executionConditions.GetString(0x7FA7CBE6);//"genericConditions"
                switch (genericConditions)
                {
                    case "$level=MO_JIM_L11":
                    case "$level=MO_JIM_L11&$mp=false":
                    case "$level=MO_JIM_L11&$mp=true|$dirMode=true":
                    case "$level=Testbed":
                    case "$hd=true":
                    case "$mp=true":
                    case "$mp=true|$mpOvr=true":
                    case "$mp=true|$mpOvr=true|$dirMode=true":
                    case "$mp=true|$dirMode=true|$dirMode=true":
                    case "$mp=true|$dirMode=true":
                    case "":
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
                mapChangeSetData = new List<Rpf8MapChangeSetData>();
                foreach (var mapChangeSet in _mapChangeSetData)
                {
                    var mc = new Rpf8MapChangeSetData(mapChangeSet);
                    mapChangeSetData.Add(mc);
                }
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
        }

        public override string ToString()
        {
            return changeSetName;
        }
    }
    public class Rpf8MapChangeSetData
    {
        public DataBag2 _mapChangeSetData;
        public string associatedMap;
        public object filesToInvalidate;
        public object filesToDisable;
        public string[] filesToEnable;

        public Rpf8MapChangeSetData(DataBag2 mapChangeSet)
        {
            _mapChangeSetData = mapChangeSet;
            associatedMap = mapChangeSet.GetString(0x5614B5C5);//"associatedMap"
            filesToInvalidate = mapChangeSet.Get(0xE2D5E830);//"filesToInvalidate"
            filesToDisable = mapChangeSet.Get(0xC65D92AE);//"filesToDisable"
            filesToEnable = mapChangeSet.GetArray<string>(0x9017AFD6);//"filesToEnable"

            if (associatedMap != "MO_JIM_L11")
            { }
            if (!(filesToInvalidate is string) && (filesToInvalidate != null))
            { }
            if (!(filesToDisable is string) && (filesToDisable != null))
            { }
            if (mapChangeSet.Class.Fields.Length > 4)
            { }
        }
    }
    public class Rpf8OverlayInfo
    {
        public string nameId;
        public string changeSet;
        public int version;
        public string changeSetGroupToExecuteWith;

        public Rpf8ContentChangeSet ChangeSet;

        public Rpf8OverlayInfo(DataBag2 overlayInfo)
        {
            nameId = overlayInfo.GetString(0xA05516F);//"nameId"
            changeSet = overlayInfo.GetString(0x33EFBD82);//"changeSet"
            version = overlayInfo.GetInt32(0x68C27E33);//"version"
            changeSetGroupToExecuteWith = overlayInfo.GetString(0xDA7724AA);//"changeSetGroupToExecuteWith"
        }
    }
    public class Rpf8LevelData
    {
        public DataBag2 _levelData;
        public string cFriendlyName;
        public string cTitle;
        public string cFilename;
        public string cBugstarName;
        public int VBrwuAA_0x32C54E46;
        public int BTVqTPA_0xF4F460BB;
        public int lrImENA_0x439288BF;
        public int xmHJHJA_0x56F4BF43;
        public int RVsByGA_0x3EBD5703;
        public int qFzXFnA_0x68CCE0CB;
        public int TAsWfMA_0x5A794424;
        public int GXODqjA_0x4D4F29D0;
        public int WzoQqBA_0xD0AA66A7;
        public int unsHwEA_0x225A0A11;
        public int JyJznSA_0x549BEE94;
        public int rimoSGA_0x828D3205;
        public int uBLcOKB_0x523B5162;
        public int OrwchGA_0xB639325A;
        public int XDYAIBA_0x03EBCDBE;
        public int pgFQTCA_0x9C82F7F3;
        public int saOLQQA_0x8A47537C;
        public int pLKpnBA_0x3A7A0F26;
        public int qzEmRKA_0xA437E2A0;

        public Rpf8LevelData(DataBag2 levelData)
        {
            _levelData = levelData;
            cFriendlyName = levelData.GetString(0x7BCCE6D3);
            cTitle = levelData.GetString(0x31B69372);
            cFilename = levelData.GetString(0xE01F1D17);
            cBugstarName = levelData.GetString(0xECACB34B);
            VBrwuAA_0x32C54E46 = levelData.GetInt32(0x32C54E46);
            BTVqTPA_0xF4F460BB = levelData.GetInt32(0xF4F460BB);
            lrImENA_0x439288BF = levelData.GetInt32(0x439288BF);
            xmHJHJA_0x56F4BF43 = levelData.GetInt32(0x56F4BF43);
            RVsByGA_0x3EBD5703 = levelData.GetInt32(0x3EBD5703);
            qFzXFnA_0x68CCE0CB = levelData.GetInt32(0x68CCE0CB);
            TAsWfMA_0x5A794424 = levelData.GetInt32(0x5A794424);
            GXODqjA_0x4D4F29D0 = levelData.GetInt32(0x4D4F29D0);
            WzoQqBA_0xD0AA66A7 = levelData.GetInt32(0xD0AA66A7);
            unsHwEA_0x225A0A11 = levelData.GetInt32(0x225A0A11);
            JyJznSA_0x549BEE94 = levelData.GetInt32(0x549BEE94);
            rimoSGA_0x828D3205 = levelData.GetInt32(0x828D3205);
            uBLcOKB_0x523B5162 = levelData.GetInt32(0x523B5162);
            OrwchGA_0xB639325A = levelData.GetInt32(0xB639325A);
            XDYAIBA_0x03EBCDBE = levelData.GetInt32(0x03EBCDBE);
            pgFQTCA_0x9C82F7F3 = levelData.GetInt32(0x9C82F7F3);
            saOLQQA_0x8A47537C = levelData.GetInt32(0x8A47537C);
            pLKpnBA_0x3A7A0F26 = levelData.GetInt32(0x3A7A0F26);
            qzEmRKA_0xA437E2A0 = levelData.GetInt32(0xA437E2A0);


        }

    }




    //TODO: find a better place for this
    //used by Rpf8DataFileMgr and located in _manifest.ymf as CPackFileMetaData.assetOwnerMap
    public struct CAssetOwnerEntry
    {
        public JenkHash owner;
        public JenkHash ownerHd;
        public ushort index1;
        public ushort index2;

        public CAssetOwnerEntry(DataBag2 item)
        {
            owner = item.GetHash(0x8C060170);//"owner"
            ownerHd = item.GetHash(0xB328AAEC);//"ownerHd"
            index1 = item.GetUInt16(0x9F3BF7B7);//"index1"
            index2 = item.GetUInt16(0x2FD118D3);//"index2"
        }
    }



    public partial class Rpf8Schemas
    {
        private Dictionary<JenkHash, List<DataSchemaClass>> AllClasses = new Dictionary<JenkHash, List<DataSchemaClass>>(); 
        private Dictionary<JenkHash, List<DataSchemaEnum>> AllEnums = new Dictionary<JenkHash, List<DataSchemaEnum>>();
        private Dictionary<JenkHash, Rsc8MetaClass> RscClasses = new Dictionary<JenkHash, Rsc8MetaClass>();
        private Dictionary<JenkHash, Rsc8MetaEnum> RscEnums = new Dictionary<JenkHash, Rsc8MetaEnum>();
        private Dictionary<JenkHash, PsoStructureInfo> PsoClasses = new Dictionary<JenkHash, PsoStructureInfo>();
        private Dictionary<JenkHash, PsoEnumInfo> PsoEnums = new Dictionary<JenkHash, PsoEnumInfo>();

        public void AddSchema(DataBag2 root)
        {
            var bo = root.Owner;
            if (bo is Rsc8Meta rsc)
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
        private void AddSchema(Rsc8Meta rsc)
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
            sb.AppendLine("<Rpf8Schema>");
            sb.AppendLine(" <Classes>");
            var defxml = " Default=\"True\"";
            foreach (var kvp in classes)
            {
                sb.AppendLine($"  <Item Name=\"{kvp.Key}\">");
                Rsc8MetaClass rscdef = null;
                PsoStructureInfo psodef = null;
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var cls = kvp.Value[i];
                    if (cls is Rsc8MetaClass rsc)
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
                Rsc8MetaEnum rscdef = null;
                PsoEnumInfo psodef = null;
                for (int i = kvp.Value.Count - 1; i >= 0; i--)
                {
                    var enu = kvp.Value[i];
                    if (enu is Rsc8MetaEnum rsc)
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
            sb.AppendLine("</Rpf8Schema>");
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
                    if (cls is Rsc8MetaClass rsc)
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
                        sb.AppendLine($"PSOC {cls.Name.Hex} {cls.DataSize}");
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
                    if (enu is Rsc8MetaEnum rsc)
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

            var lines = StartupUtil.LoadLines("CodeX.Games.RDR2.schemas.txt");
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
                            var entries = new Rsc8MetaClassEntry[item.Count - 1];
                            for (int i = 0; i < entries.Length; i++)
                            {
                                var estrs = item[i + 1].Split(' ');
                                if (estrs.Length != 6) continue;
                                var ehash = new JenkHash(Convert.ToUInt32(estrs[0], 16));
                                var eoffs = int.Parse(estrs[1]);
                                var etype = Enum.Parse<Rsc8MetaDataType>(estrs[2]);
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
                            var entries = new Rsc8MetaEnumValue[item.Count - 1];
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
                        if (idstrs.Length == 3)
                        {
                            var csize = uint.Parse(idstrs[2]);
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
                            PsoStruct(ihash, csize, entries);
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


        private Rsc8MetaClass RscStruct(JenkHash name, uint size, uint skey, uint unk, params Rsc8MetaClassEntry[] entries)
        {
            var cls = new Rsc8MetaClass(name, skey, unk, size, entries);
            if (!RscClasses.ContainsKey(name)) RscClasses[name] = cls;
            return cls;
        }
        private Rsc8MetaClassEntry RscField(JenkHash name, int offset, Rsc8MetaDataType dataType, byte unk, ushort refType, JenkHash typeName)
        {
            return new Rsc8MetaClassEntry(name, offset, dataType, unk, refType, typeName);
        }
        private Rsc8MetaEnum RscEnum(JenkHash name, uint key, params Rsc8MetaEnumValue[] values)
        {
            var enu = new Rsc8MetaEnum(name, key, values);
            if (RscEnums.ContainsKey(name) == false) RscEnums[name] = enu;
            return enu;
        }
        private Rsc8MetaEnumValue RscEnumVal(JenkHash name, long value)
        {
            return new Rsc8MetaEnumValue() { Name = name, Value = value };
        }
        private PsoStructureInfo PsoStruct(JenkHash name, uint size, params PsoStructureEntryInfo[] entries)
        {
            var cls = new PsoStructureInfo(name, 0, size, entries);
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

            var inst = new Rpf8Schemas();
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
