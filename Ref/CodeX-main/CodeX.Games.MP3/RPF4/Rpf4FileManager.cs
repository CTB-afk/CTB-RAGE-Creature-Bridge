using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using CodeX.Games.MP3.Files;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.MP3.RPF4
{
    public class Rpf4FileManager : FileManager
    {
        public override string ArchiveTypeName => "RPF4";
        public override string ArchiveExtension => ".rpf";

        public Rpf4DataFileMgr DataFileMgr { get; set; }

        public Rpf4FileManager(MP3Game game) : base(game)
        {
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".rpf", "Rage Package File", FileTypeIcon.Archive);
            InitFileType(".gxt2", "Global Text Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);//TODO: GXT2 viewer...
            InitFileType(".sps", "Shader Preset", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".ugc", "User-Generated Content", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".pso", "Metadata (PSO)", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".wnd", "Path Nodes", FileTypeIcon.LinkFile, FileTypeAction.ViewModels, true);
            InitFileType(".wnv", "Nav Mesh", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);
            InitFileType(".wvr", "Vehicle Record", FileTypeIcon.SystemFile, FileTypeAction.ViewModels, true);//TODO: yvr editor
            InitFileType(".fxc", "Compiled Shaders", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, true);//TODO: fxc viewer/editor
            InitFileType(".wed", "Expression Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true);
            InitFileType(".wld", "Cloth Dictionary", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true, true);
            InitFileType(".wft", "Fragment", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true);
            InitFileType(".wdr", "Drawable", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true);
            InitFileType(".wdd", "Drawable Dictionary", FileTypeIcon.Level, FileTypeAction.ViewModels, true, true);
            InitFileType(".cut", "Cutscene", FileTypeIcon.Level, FileTypeAction.ViewXml, true);//TODO: cutscene editor?
            InitFileType(".wtd", "Texture Dictionary", FileTypeIcon.Image, FileTypeAction.ViewTextures, true, true);
            InitFileType(".wcd", "Clip Dictionary", FileTypeIcon.Animation, FileTypeAction.ViewXml, true);//TODO: anim viewer
            InitFileType(".wpt", "Particle Effect", FileTypeIcon.Animation, FileTypeAction.ViewModels, true, true);
            InitFileType(".wbn", "Static Collisions", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true);
            InitFileType(".wbd", "Collision Dictionary", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true);
            InitFileType(".ide", "Item Definitions", FileTypeIcon.Library, FileTypeAction.ViewText);
            InitFileType(".ipl", "Item Placements", FileTypeIcon.Process, FileTypeAction.ViewText);
            InitFileType(".awc", "Audio Wave Container", FileTypeIcon.Audio, FileTypeAction.ViewAudio, true, true);
            InitFileType(".rel", "Audio Data (REL)", FileTypeIcon.AudioPlayback, FileTypeAction.ViewAudio, true);//TODO
            InitFileType(".nametable", "Name Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".wpdb", "Pose Matcher Database", FileTypeIcon.SystemFile, FileTypeAction.ViewXml, true);
            InitFileType(".sco", "Script", FileTypeIcon.Script, FileTypeAction.ViewHex, false);
            InitFileType(".wat", "Action Tree", FileTypeIcon.Animation, FileTypeAction.ViewHex, false);
            InitFileType(".wpfl", "Particle Effects Library", FileTypeIcon.Animation, FileTypeAction.ViewHex, false);
            InitFileType(".wsd", "WSD File", FileTypeIcon.Library, FileTypeAction.ViewHex, false);
            InitFileType(".tune", "Tune File", FileTypeIcon.TextFile, FileTypeAction.ViewText, false);
            InitFileType(".ped", "Ped File", FileTypeIcon.TextFile, FileTypeAction.ViewText, false);
        }

        public override void InitCreateInfos()
        {

        }

        public override bool Init()
        {
            JenkIndex.LoadStringsFile("MP3");
            LoadStartupCache();
            if (Rpf4Crypto.Init(Folder))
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
                var isFile = File.Exists(path);
                Core.Engine.Console.Write("Rfp4FileManager", Game.GamePathPrefix + relpath + "...");

                if (isFile)
                {
                    if (IsArchive(filepathl))
                    {
                        var archive = GetArchive(path, relpath);
                        if (archive?.AllEntries == null)
                            continue;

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
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf4FileEntry fe)
                        {
                            EntryDict[fe.Path] = fe;
                            JenkIndex.Ensure(fe.ShortNameLower, "MP3");
                        }
                    }
                }
            }

            InitGameFiles();
            if (StartupCacheDirty)
            {
                SaveStartupCache();
            }
        }

        private void InitGameFiles()
        {
            Core.Engine.Console.Write("MP3.InitGameFiles", "Initialising MP3...");

            if (DataFileMgr == null)
            {
                DataFileMgr = new Rpf4DataFileMgr(this);
            }
            DataFileMgr.Init();

            Core.Engine.Console.Write("MP3.InitGameFiles", "MP3 Initialised.");
        }

        public override void SaveStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.MP3.startup.dat");

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(Rpf4Crypto.PC_AES_KEY_DEFAULT);
                bw.Write(Rpf4Crypto.PC_AES_KEY_PLATFORM);
                bw.Write(RootArchives.Count);

                foreach (Rpf4File root in RootArchives)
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

                File.WriteAllBytes(file, buf);
            }
        }

        public override void LoadStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.MP3.startup.dat");
            if (File.Exists(file) == false)
            {
                StartupCacheDirty = true;
                return;
            }

            var buf = File.ReadAllBytes(file);
            using (var ms = new MemoryStream(buf))
            {
                var br = new BinaryReader(ms);
                Rpf4Crypto.PC_AES_KEY_DEFAULT = br.ReadBytes(32);
                Rpf4Crypto.PC_AES_KEY_PLATFORM = br.ReadBytes(32);

                StartupCache = new Dictionary<string, GameArchive>();
                var rootcount = br.ReadInt32();
                var roots = new List<GameArchive>();

                for (int i = 0; i < rootcount; i++)
                {
                    var apath = br.ReadStringNullTerminated();
                    var atime = DateTime.FromBinary(br.ReadInt64());
                    var atimetest = File.GetLastWriteTime(apath);

                    var relpath = apath.Replace(Folder + "\\", "");
                    var root = new Rpf4File(apath, relpath);
                    root.ReadStartupCache(br);
                    roots.Add(root);

                    if (atime != atimetest)
                        StartupCacheDirty = true;  //don't cache this file since the times don't match
                    else
                        StartupCache[apath] = root;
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
            var rpf = new Rpf4File(path, relpath);
            rpf.ReadStructure();
            return rpf;
        }

        public override GameArchive CreateArchive(string gamefolder, string relpath)
        {
            return Rpf4File.CreateNew(gamefolder, relpath);
        }

        public override GameArchive CreateArchive(GameArchiveDirectory dir, string name)
        {
            return Rpf4File.CreateNew(dir as Rpf4DirectoryEntry, name);
        }

        public override GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true)
        {
            return Rpf4File.CreateFile(dir as Rpf4DirectoryEntry, name, data, overwrite);
        }

        public override GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name)
        {
            return Rpf4File.CreateDirectory(dir as Rpf4DirectoryEntry, name);
        }

        public override GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data)
        {
            GameArchiveFileInfo e;
            uint rsc7 = (data?.Length > 4) ? BitConverter.ToUInt32(data, 0) : 0;
            if (rsc7 == 0x34435352) //RSC4 header present! create RpfResourceFileEntry and decompress data...
            {
                e = Rpf4ResourceFileEntry.Create(ref data, 0);//"version" should be loadable from the header in the data..
                data = BufferUtil.Decompress(data);
            }
            else
            {
                var be = new Rpf4BinaryFileEntry();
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
            Rpf4File.RenameArchive(file as Rpf4File, newname);
        }

        public override void RenameEntry(GameArchiveEntry entry, string newname)
        {
            Rpf4File.RenameEntry(entry as Rpf4Entry, newname);
        }

        public override void DeleteEntry(GameArchiveEntry entry)
        {
            Rpf4File.DeleteEntry(entry as Rpf4Entry);
        }

        public override void Defragment(GameArchive file, Action<string, float> progress = null)
        {
            if (!(file is Rpf4File f)) return;
            f.Defragment(progress);
        }

        public override string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "")
        {
            infoObject = null;
            var fileext = Path.GetExtension(file.Name).ToLowerInvariant();
            switch (fileext)
            {
                case ".xml":
                    newfilename = file.Name;
                    return TextUtil.GetUTF8Text(data);
            }

            var fmtext = "";
            if (file is Rpf4BinaryFileEntry be)
            {
                //TODO: determine actual metadata file format!
                fmtext = ".pso";
            }

            newfilename = file.Name + fmtext + ".xml";
            string ext = Path.GetExtension(file.Name);

            if (ext == ".wdr")
            {
                var modelData = LoadPiecePack(file, data);
                if (data != null)
                    return (modelData as WdrFile)?.WriteXml() ?? string.Empty;
            }
            else
            {
                var bag = LoadDataBagPack(file, data)?.Bag;
                if (bag != null)
                    return bag.ToXml();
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
                return "RSC XML";
            }
            trimlength += str1.Length - idx;
            return str1.Substring(idx + 1).ToUpperInvariant() + " XML";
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

        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);

            if (data == null) return null;
            if (!(file is Rpf4FileEntry entry)) return null;

            var ytd = new WtdFile(entry);
            ytd.Load(data);

            return ytd;
        }

        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            data = EnsureFileData(file, data);

            if (data == null) return null;
            if (!(file is Rpf4FileEntry entry)) return null;

            if (entry.NameLower.EndsWith(".wbn"))
            {
                var wbn = new WbnFile(entry);
                wbn.Load(data);
                return wbn;
            }
            if (entry.NameLower.EndsWith(".wbd"))
            {
                var wbd = new WbdFile(entry);
                wbd.Load(data);
                return wbd;
            }
            if (entry.NameLower.EndsWith(".wdr"))
            {
                var wdr = new WdrFile(entry);
                wdr.Load(data);
                return wdr;
            }
            if (entry.NameLower.EndsWith(".wdd"))
            {
                var wdd = new WddFile(entry);
                wdd.Load(data);
                return wdd;
            }

            return null;
        }

        public override AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }

        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }

        public override T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }

        public static byte[] CreateNewYtd(string name)
        {
            /*var wtd = new WtdFile();
            wtd.TextureDict = new TextureDictionary();
            wtd.TextureDict.Textures = new ResourcePointerList64<Texture>();
            wtd.TextureDict.TextureNameHashes = new ResourceSimpleList64_uint();
            var data = wtd.Save();*/
            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void GetTxds(JenkHash textureDictionary, Action<JenkHash> addTxd)
        {
            //get all txd hashes for the given txd hash, iterating the GTXD hierarchy
            var gtxd = DataFileMgr?.GtxdHierarchy;
            if (textureDictionary != 0)
            {
                addTxd(textureDictionary);

                if (gtxd != null)
                {
                    while (textureDictionary != 0)
                    {
                        if (!gtxd.TryGetValue(textureDictionary, out var phash)) break;

                        addTxd(phash);

                        textureDictionary = phash;
                    }
                }
            }
        }

    }

    public class Rpf4DataFileMgr
    {
        public Rpf4FileManager FileManager;
        public Dictionary<string, Rpf4DataFileDevice> Devices;
        public Dictionary<string, HashSet<string>> EnabledFiles;
        public Dictionary<Rpf4ResourceType, Dictionary<JenkHash, Rpf4FileEntry>> StreamEntries;
        public Dictionary<JenkHash, BaseArchetype> AllArchetypes;
        public Dictionary<JenkHash, JenkHash> GtxdHierarchy;
        public Dictionary<JenkHash, WplFile> RootIpls;

        //TODO: Add more levels
        public static Setting LevelSetting = Settings.Register("MP3.Level", SettingType.String, "mp3", "Different areas to load", false, false, new[] { "mp3", "s_fashion", "s_clubride", "s_stad", "s_nyc", "s_marina", "s_boat", "s_office", "s_police", "s_air", "s_cemet" });

        public Rpf4DataFileMgr(Rpf4FileManager fman)
        {
            FileManager = fman;
        }

        public void Init()
        {
            Devices = new Dictionary<string, Rpf4DataFileDevice>();
            EnabledFiles = new Dictionary<string, HashSet<string>>();
            StreamEntries = new Dictionary<Rpf4ResourceType, Dictionary<JenkHash, Rpf4FileEntry>>();
            AllArchetypes = new Dictionary<JenkHash, BaseArchetype>();
            GtxdHierarchy = new Dictionary<JenkHash, JenkHash>();
            RootIpls = new Dictionary<JenkHash, WplFile>();

            GetDevice("common").MountRpfEntries("common.rpf");
            GetDevice("platform").MountRpfEntries("pc.rpf");
            GetDevice("update").MountRpfEntries("update.rpf");

            var defaultDat = MapLookup("common:/data/default.dat") as GameArchiveFileInfo;
            LoadContentDat((Rpf4FileEntry)defaultDat);

            var titlename = LevelSetting.GetString();
            if (titlename != "mp3")
            {
                var titlecontent = MapLookup(string.Format("common:/data/levels/{0}/{1}.dat", titlename, titlename)) as GameArchiveFileInfo;
                LoadLevelsEntryPoint((Rpf4FileEntry)titlecontent, true);
            }
            else
            {
                var levelsXml = MapLookup("common:/data/levels.xml") as GameArchiveFileInfo;
                LoadLevelsEntryPoint((Rpf4FileEntry)levelsXml);
            }

            foreach (var archive in FileManager.AllArchives)
            {
                foreach (var entry in archive.AllEntries)
                {
                    if (entry is Rpf4FileEntry fe)
                    {
                        var rt = fe is Rpf4ResourceFileEntry ? (Rpf4ResourceType)((Rpf4ResourceFileEntry)fe).RscVersion : Rpf4ResourceType.None;
                        if (!StreamEntries.TryGetValue(rt, out var entries))
                        {
                            entries = new Dictionary<JenkHash, Rpf4FileEntry>();
                            StreamEntries[rt] = entries;
                        }
                        entries[fe.ShortNameHash] = fe;
                    }
                }
            }
            LoadFiles("IDE", LoadIde);
            LoadFiles("IMGLIST", LoadImgList);
            LoadFiles("IPL", LoadIpl);
        }

        private void AddDevice(string name, string path)
        {
            var d = new Rpf4DataFileDevice(this, name, path);
            Devices[name] = d;
        }

        private Rpf4DataFileDevice GetDevice(string deviceName)
        {
            if (!Devices.TryGetValue(deviceName, out var device))
            {
                device = new Rpf4DataFileDevice(this, deviceName, deviceName);
                Devices[deviceName] = device;
            }
            return device;
        }

        public Rpf4Entry MapLookup(string path)
        {
            SplitPathString(path, out var deviceName, out var fileName);
            return GetDevice(deviceName).MapLookup(fileName);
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

        private string GetPhysicalPath(string path)
        {
            SplitPathString(path, out var deviceName, out var filePath);
            if (Devices.TryGetValue(deviceName, out var device))
            {
                return device.PhysicalPath + "\\" + filePath.Replace('/', '\\');
            }
            return null;
        }

        private void LoadLevelsEntryPoint(Rpf4FileEntry entry, bool skipXml = false)
        {
            if (entry == null)
                return;

            if (skipXml)
            {
                LoadContentDat(entry);
                return;
            }

            var data = entry.Archive.ExtractFile(entry);
            var sb = new StringBuilder();

            using (var textReader = new StreamReader(new MemoryStream(data)))
            {
                string line;
                while ((line = textReader.ReadLine()) != null)
                {
                    sb.Append(line + Environment.NewLine);
                }
            }

            if (sb.Length <= 0)
                return;

            var lines = sb.ToString().Split(Environment.NewLine.ToCharArray());
            foreach (var line in lines)
            {
                var tline = line.Trim();
                if (string.IsNullOrEmpty(tline))
                    continue;
                if (tline.StartsWith("<!--") || !tline.Contains("filename="))
                    continue;

                string newLine = tline.Substring(tline.IndexOf("filename=") + 10);
                int endIndex = newLine.IndexOf(".dat") + 4;

                string fileName = newLine.Substring(0, endIndex).Replace("\\", "/");

                if (!(MapLookup(fileName) is GameArchiveFileInfo file))
                    continue;
                LoadContentDat((Rpf4FileEntry)file);
            }
        }

        private void LoadContentDat(Rpf4FileEntry entry)
        {
            var data = entry.Archive.ExtractFile(entry);
            var sb = new StringBuilder();

            using (var textReader = new StreamReader(new MemoryStream(data)))
            {
                string line;
                while ((line = textReader.ReadLine()) != null)
                {
                    sb.Append(line + Environment.NewLine);
                }
            }

            if (sb.Length <= 0)
                return;

            var lines = sb.ToString().Split(Environment.NewLine.ToCharArray());
            foreach (var line in lines)
            {
                var tline = line.Trim();
                if (string.IsNullOrEmpty(tline))
                    continue;
                if (tline.StartsWith("#"))
                    continue;

                var parts = tline.Split(' ');
                if (parts.Length < 2)
                    continue;

                var p0 = parts[0].Trim();
                for (int i = 1; i < parts.Length; i++)
                {
                    var p = parts[i].Trim();
                    if (string.IsNullOrEmpty(p))
                        continue;

                    if (p0 == "DISABLE_FILE")
                        DisableFile(p);
                    else
                        EnableFile(p0, p);
                }
            }
        }

        private void EnableFile(string type, string path)
        {
            if (!EnabledFiles.TryGetValue(type, out var files))
            {
                files = new HashSet<string>();
                EnabledFiles[type] = files;
            }
            files.Add(path.ToLowerInvariant());
        }

        private void DisableFile(string path)
        {
            foreach (var kvp in EnabledFiles)
            {
                kvp.Value.Remove(path.ToLowerInvariant());
            }
        }

        private void LoadFiles(string type, Action<string> action)
        {
            if (EnabledFiles.TryGetValue(type, out var files))
            {
                foreach (var file in files)
                {
                    action(file);
                }
            }
        }

        private void LoadImgList(string path)
        {
            var imgFile = MapLookup(path) as GameArchiveFileInfo;
            var data = imgFile.Archive.ExtractFile(imgFile);
            var sb = new StringBuilder();

            using (var textReader = new StreamReader(new MemoryStream(data)))
            {
                string line;
                while ((line = textReader.ReadLine()) != null)
                {
                    sb.Append(line + Environment.NewLine);
                }
            }

            if (sb.Length <= 0)
                return;

            var lines = sb.ToString().Split(Environment.NewLine.ToCharArray());
            var schrs = new[] { ' ', '\t' };
            var basepath = FileManager.Folder + "\\";

            foreach (var line in lines)
            {
                var tline = line.Trim();
                if (string.IsNullOrEmpty(tline))
                    continue;
                if (tline.StartsWith("#"))
                    continue;

                var parts = tline.Split(schrs, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 1)
                    continue;

                var imgstr = parts[0];
                var flag = (parts.Length > 1) ? parts[1] : "0";
                var imgphys = GetPhysicalPath(imgstr);
                var imgpath = imgphys.Substring(basepath.Length) + ".rpf";

                if (FileManager.ArchiveDict.TryGetValue(imgpath, out var archive))
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Rpf4FileEntry fe)
                        {
                            var rt = fe is Rpf4ResourceFileEntry ? (Rpf4ResourceType)((Rpf4ResourceFileEntry)fe).RscVersion : Rpf4ResourceType.None;
                            if (!StreamEntries.TryGetValue(rt, out var entries))
                            {
                                entries = new Dictionary<JenkHash, Rpf4FileEntry>();
                                StreamEntries[rt] = entries;
                            }
                            entries[fe.ShortNameHash] = fe;
                        }
                    }
                }
            }
        }

        private void LoadIde(string entry)
        {
            var ideFile = MapLookup(entry) as GameArchiveFileInfo;
            if (ideFile == null)
                return;

            var data = ideFile.Archive.ExtractFile(ideFile);
            var sb = new StringBuilder();

            using (var textReader = new StreamReader(new MemoryStream(data)))
            {
                string line;
                while ((line = textReader.ReadLine()) != null)
                {
                    sb.Append(line + Environment.NewLine);
                }
            }

            if (sb.Length <= 0)
                return;

            var lines = sb.ToString().Split(Environment.NewLine.ToCharArray());
            var ide = new IdeFile();
            ide.Load(lines);

            foreach (var a in ide.Archetypes)
            {
                var name = a.Name.ToLowerInvariant();
                var hash = JenkHash.GenHash(name);
                JenkIndex.Ensure(name, "MP3");
                AllArchetypes[hash] = a;
            }

            foreach (var t in ide.TextureDependencies)
            {
                var phash = JenkHash.GenHash(t.Parent.ToLowerInvariant());
                var chash = JenkHash.GenHash(t.Child.ToLowerInvariant());
                GtxdHierarchy[chash] = phash;
            }
        }

        private void LoadIpl(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".ipl") || path.Contains("occl.ipl"))
                return;

            var newPath = path.Substring(0, path.Length - 3) + "wpl";
            if (!(MapLookup(newPath) is GameArchiveFileInfo ideFile))
                return;

            var data = ideFile.Archive.ExtractFile(ideFile);
            if (data == null)
                return;
            var wpl = new WplFile(newPath);
            wpl.Load(data);

            var name = wpl.Name;
            var hash = JenkHash.GenHash(name);
            JenkIndex.Ensure(name, "MP3");
            RootIpls[hash] = wpl;
        }

        public Rpf4FileEntry TryGetStreamEntry(JenkHash hash, Rpf4ResourceType ext)
        {
            if (StreamEntries.TryGetValue(ext, out var entries))
            {
                if (entries.TryGetValue(hash, out var entry))
                {
                    return entry;
                }
            }
            return null;
        }
    }

    public class Rpf4DataFileDevice
    {
        public Rpf4DataFileMgr DataFileMgr;
        public Rpf4FileManager FileManager;
        public string Name;
        public string PhysicalPath;
        public Dictionary<string, Rpf4Entry> MainMap = new Dictionary<string, Rpf4Entry>();
        public List<string> ExtraMap = new List<string>();

        public Rpf4DataFileDevice(Rpf4DataFileMgr dfm, string name, string path)
        {
            DataFileMgr = dfm;
            FileManager = dfm.FileManager;
            Name = name;
            PhysicalPath = FileManager.Folder + "\\" + path;
        }

        public void MountRpfEntries(string path, bool forceRoot = false, string subPath = "")
        {
            if (string.IsNullOrEmpty(path)) return;
            if (FileManager.ArchiveDict.TryGetValue(path, out var archive))
            {
                var apath = archive.Path;
                var apathr = apath.Replace('\\', '/').Substring(0, apath.Length - 4); //trim off .rpf
                var aridx = apathr.IndexOf('/');

                if ((forceRoot == false) && (aridx >= 0))
                    apathr = apathr.Substring(aridx + 1) + "/";
                else
                    apathr = "";

                var apl = apath.Length + 1;
                if (!string.IsNullOrEmpty(subPath))
                {
                    apl = subPath.Length + 1;
                }

                foreach (var e in archive.AllEntries)
                {
                    if (e is Rpf4FileEntry entry)
                    {
                        var pl = entry.PathLower.Replace('\\', '/');
                        var fpath = apathr + pl.Substring(apl);
                        MainMap[fpath] = entry;
                    }
                }
            }
        }

        public Rpf4Entry MapLookupMain(string path)
        {
            if (MainMap.TryGetValue(path, out var entry)) return entry;
            return null;
        }

        public Rpf4Entry MapLookup(string fileName)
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

                    if (rpfentry is Rpf4BinaryFileEntry bfe)
                    {
                        if (FileManager.ArchiveDict.TryGetValue(bfe.PathLower, out var archive))
                        {
                            var apl = archive.Path.Length + 1;
                            foreach (var entry in archive.AllEntries) //This is bad, really should recurse thru directories to find the file!
                            {
                                if (entry is Rpf4FileEntry fe)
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
                return null; 
            }
            else return null;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
