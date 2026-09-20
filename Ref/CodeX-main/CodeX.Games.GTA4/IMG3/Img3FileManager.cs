using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using CodeX.Games.GTA4.Files;
using CodeX.Games.GTA4.RSC5;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeX.Games.GTA4.IMG3
{
    public class Img3FileManager : FileManager
    {
        public override string ArchiveTypeName => "IMG3";
        public override string ArchiveExtension => ".img";

        public Img3DataFileMgr DataFileMgr { get; set; }
        public Img3BoundsStore BoundsStore { get; set; }


        public Img3FileManager(GTA4Game game) : base(game)
        {
            BoundsStore = new Img3BoundsStore(this);
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".img", "Rage Package File", FileTypeIcon.Archive);
            InitFileType(".wtd", "Texture Dictionary", FileTypeIcon.Image, FileTypeAction.ViewTextures, true, true);
            InitFileType(".wdd", "Drawable Dictionary", FileTypeIcon.Level, FileTypeAction.ViewModels, true, true);
            InitFileType(".wdr", "Drawable", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true);
            InitFileType(".wft", "Fragment", FileTypeIcon.Piece, FileTypeAction.ViewModels, true, true);
            InitFileType(".wbn", "Static Collisions", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true);
            InitFileType(".wbd", "Collisions Dictionary", FileTypeIcon.Collisions, FileTypeAction.ViewModels, true);
            InitFileType(".wpl", "Item Placements", FileTypeIcon.Process, FileTypeAction.ViewXml, true);
            InitFileType(".ide", "Item Definitions", FileTypeIcon.Library, FileTypeAction.ViewText);
            InitFileType(".gxt", "Global Text Table", FileTypeIcon.TextFile, FileTypeAction.ViewText);
        }
        public override void InitCreateInfos()
        {
        }

        public override bool Init()
        {
            JenkIndex.LoadStringsFile("GTA4");
            JenkIndex.LoadStringsFile("GTA5");
            LoadStartupCache();
            if (Img3Crypto.Init(Folder))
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
                Core.Engine.Console.Write("Img3FileManager", Game.GamePathPrefix + relpath + "...");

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
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Img3FileEntry fe)
                        {
                            EntryDict[fe.Path] = fe;
                            JenkIndex.Ensure(fe.ShortNameLower, "GTA4");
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
            //TestDrawables();

        }

        private void InitGameFiles()
        {
            Core.Engine.Console.Write("GTA4.InitGameFiles", "Initialising GTAIV...");

            Rsc5BoundsMaterialTypes.Init(this);

            if (DataFileMgr == null)
            {
                DataFileMgr = new Img3DataFileMgr(this);
            }
            DataFileMgr.Init();

            Core.Engine.Console.Write("GTA4.InitGameFiles", "GTAIV Initialised.");
        }

        public override void SaveStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.GTA4.startup.dat");

            Core.Engine.Console.Write("Img3FileManager", "Building GTAIV startup cache...");

            using (var ms = new MemoryStream())
            {
                var bw = new BinaryWriter(ms);
                bw.Write(Img3Crypto.PC_AES_KEY);
                bw.Write(RootArchives.Count);
                foreach (Img3File root in RootArchives)
                {
                    var apath = root.FilePath;
                    var atime = File.GetLastWriteTime(apath);
                    bw.WriteStringNullTerminated(apath);
                    bw.Write(atime.ToBinary());
                }

                BoundsStore.SaveStartupCache(bw);

                var buf = new byte[ms.Length];
                ms.Position = 0;
                ms.Read(buf, 0, buf.Length);

                File.WriteAllBytes(file, buf);

            }
        }
        public override void LoadStartupCache()
        {
            var file = StartupUtil.GetFilePath("CodeX.Games.GTA4.startup.dat");

            if (File.Exists(file) == false) 
            {
                StartupCacheDirty = true;
                return; 
            }

            Core.Engine.Console.Write("Img3FileManager", "Loading GTAIV startup cache...");

            var buf = File.ReadAllBytes(file);
            using (var ms = new MemoryStream(buf))
            {
                var br = new BinaryReader(ms);
                Img3Crypto.PC_AES_KEY = br.ReadBytes(32);

                //load root archive times and compare to validate the cache
                var rootcount = br.ReadInt32();
                for (int i = 0; i < rootcount; i++)
                {
                    var apath = br.ReadStringNullTerminated();
                    var atime = DateTime.FromBinary(br.ReadInt64());
                    var atimetest = File.GetLastWriteTime(apath);
                    var relpath = apath.Replace(Folder + "\\", "");
                    if (atime != atimetest)
                    {
                        StartupCacheDirty = true;
                        return;
                    }
                }

                BoundsStore.LoadStartupCache(br);
            }
        }


        public override bool IsArchive(string filename)
        {
            return filename.EndsWith(".img");
        }
        public override GameArchive GetArchive(string path, string relpath)
        {
            var img = new Img3File(path, relpath);
            img.ReadStructure();
            return img;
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
            uint rsc = (data?.Length > 12) ? BufferUtil.ReadUint(data, 0) : 0;
            var e = new Img3FileEntry();
            e.ResourceType = Img3ResourceType.Generic;
            e.IsResourceFile = (rsc == 0x05435352); //RSC5 header present!
            if (e.IsResourceFile)
            {
                e.ResourceType = (Img3ResourceType)BufferUtil.ReadUint(data, 4);
                e.RscFlags = BufferUtil.ReadUint(data, 8);
                data = BufferUtil.Decompress(data, 14);//have to decompress this here
            }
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
            if (file is Img3FileEntry fe)
            {
                //TODO: determine actual metadata file format!
                fmtext = ".pso";
            }
            newfilename = file.Name + fmtext + ".xml";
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
            var fileext = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
            if (fileext == ".gxt")
            {
                newfilename = file.Name + ".txt";
                //TODO: GXT/TXT conversion
            }
            newfilename = file.Name;
            return TextUtil.GetUTF8Text(data);
        }
        public override byte[] ConvertFromText(string text, string filename)
        {
            var fileext = System.IO.Path.GetExtension(filename).ToLowerInvariant();
            if (fileext == ".gxt.txt")
            {
                //TODO: GXT/TXT conversion
            }
            return Encoding.UTF8.GetBytes(text);
        }

        public override T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null)
        {
            throw new NotImplementedException();
        }
        public override DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null)
        {
            return null;
        }
        public override TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Img3FileEntry;
            if (entry == null) return null;

            var wtd = new WtdFile(entry);
            wtd.Load(data);
            
            return wtd;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Img3FileEntry;
            if (entry == null) return null;

            if (entry.NameLower.EndsWith(".wdr"))
            {
                var wdr = new WdrFile(entry);
                wdr.Load(data);
                if (loadDependencies) LoadDependencies(wdr);
                return wdr;
            }
            if (entry.NameLower.EndsWith(".wdd"))
            {
                var wdd = new WddFile(entry);
                wdd.Load(data);
                if (loadDependencies) LoadDependencies(wdd);
                return wdd;
            }
            if (entry.NameLower.EndsWith(".wft"))
            {
                var wft = new WftFile(entry);
                wft.Load(data);
                if (loadDependencies) LoadDependencies(wft);
                return wft;
            }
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

            return null;
        }
        public override AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Img3FileEntry;
            if (entry == null) return null;

            throw new NotImplementedException();
        }


        private void LoadDependencies(PiecePack pack)
        {
            if (pack?.Pieces == null) return;

            var fileent = pack.FileInfo as Img3FileEntry;
            var filehash = (fileent != null) ? fileent.ShortNameHash : 0;

            var txdentries = DataFileMgr.StreamEntries[Img3ResourceType.Texture];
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
            var fileent = pack.FileInfo as Img3FileEntry;
            var filehash = (fileent != null) ? fileent.ShortNameHash : 0;
            var txdentries = DataFileMgr.StreamEntries[Img3ResourceType.Texture];
            var loadedtxds = new HashSet<JenkHash>();
            var currentxds = new List<Img3FileEntry>();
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool GetArchetypeTxds(JenkHash h, Action<JenkHash> addTxd)
        {
            if (DataFileMgr.AllArchetypes == null) return false;
            if (DataFileMgr.AllArchetypes.TryGetValue(h, out var archetype) == false)
            {
                GetTxds(h, addTxd);
                return false;
            }
            var textureDictionary = JenkHash.GenHash(archetype.TxdName);
            GetTxds(textureDictionary, addTxd);
            return true;
        }



        private void TestDrawables()
        {
            var errorfiles = new List<Img3FileEntry>();
            var cnt = 0;
            bool testwdr = true;
            bool testwdd = true;
            bool testwft = true;
            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();

                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Img3FileEntry fe)
                        {
                            //try
                            {
                                var n = fe.NameLower;
                                if (testwdr && n.EndsWith(".wdr"))
                                {
                                    Core.Engine.Console.Write("TestDrawables", fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var wdr = new WdrFile(fe);
                                        wdr.Load(data);
                                    }
                                    cnt++;
                                }
                                else if (testwdd && n.EndsWith(".wdd"))
                                {
                                    Core.Engine.Console.Write("TestDrawables", fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var wdd = new WddFile(fe);
                                        wdd.Load(data);
                                    }
                                    cnt++;
                                }
                                else if (testwft && n.EndsWith(".wft"))
                                {
                                    Core.Engine.Console.Write("TestDrawables", fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var wft = new WftFile(fe);
                                        wft.Load(data);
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


    public class Img3DataFileMgr
    {
        public Img3FileManager FileManager;
        public Dictionary<string, Img3DataFileDevice> Devices;
        public Dictionary<string, HashSet<string>> EnabledFiles;
        public Dictionary<Img3ResourceType, Dictionary<JenkHash, Img3FileEntry>> StreamEntries;
        public Dictionary<JenkHash, BaseArchetype> AllArchetypes;
        public Dictionary<JenkHash, JenkHash> GtxdHierarchy;
        public Dictionary<JenkHash, WplFile> RootIpls;

        public static Setting LevelSetting = Settings.Register("GTA4.Level", SettingType.String, "gta", null, false, false, new[] { "gta", "cj_gta", "animviewer" });

        public Img3DataFileMgr(Img3FileManager fman)
        {
            FileManager = fman;
        }


        public void Init()
        {
            Devices = new Dictionary<string, Img3DataFileDevice>();
            EnabledFiles = new Dictionary<string, HashSet<string>>();
            StreamEntries = new Dictionary<Img3ResourceType, Dictionary<JenkHash, Img3FileEntry>>();
            AllArchetypes = new Dictionary<JenkHash, BaseArchetype>();
            GtxdHierarchy = new Dictionary<JenkHash, JenkHash>();
            RootIpls = new Dictionary<JenkHash, WplFile>();

            AddDevice("common", "common");
            AddDevice("commonimg", "common");
            AddDevice("platform", "pc");
            AddDevice("platformimg", "pc");

            var titlename = LevelSetting.GetString(); //"gta" or "cj_gta" or "animviewer"
            var titlecontent = "common:/data/" + titlename + ".dat";
            LoadContentDat("common:/data/default.dat");
            LoadContentDat(titlecontent);
            //TODO: load expansion dlc packs

            LoadFiles("IMGLIST", LoadImgList);
            LoadFiles("IDE", LoadIde);
            LoadFiles("IPL", LoadIpl);
            LoadFiles("DELAYED_IDE", LoadIde);

        }

        private void AddDevice(string name, string path)
        {
            var d = new Img3DataFileDevice(this, name, path);
            Devices[name] = d;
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
        private void LoadContentDat(string path)
        {
            var phys = GetPhysicalPath(path);
            if (phys == null) return;

            var lines = File.ReadAllLines(phys);
            foreach (var line in lines)
            {
                var tline = line.Trim();
                if (string.IsNullOrEmpty(tline)) continue;
                if (tline.StartsWith("#")) continue;
                var parts = tline.Split(' ');
                if (parts.Length < 2) continue;
                var p0 = parts[0].Trim();
                for (int i = 1; i < parts.Length; i++)
                {
                    var p = parts[i].Trim();
                    if (string.IsNullOrEmpty(p)) continue;
                    if (p0 == "DISABLE_FILE")
                    {
                        DisableFile(p);
                    }
                    else
                    {
                        //TODO: handle DLC paths - need to add device prefix to those
                        EnableFile(p0, p);
                    }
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
            var phys = GetPhysicalPath(path);
            if (phys == null) return;

            var lines = File.ReadAllLines(phys);
            var schrs = new[] { ' ', '\t' };
            var basepath = FileManager.Folder + "\\";
            foreach (var line in lines)
            {
                var tline = line.Trim();
                if (string.IsNullOrEmpty(tline)) continue;
                if (tline.StartsWith("#")) continue;
                var parts = tline.Split(schrs, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 1) continue;
                var imgstr = parts[0];
                var flag = (parts.Length > 1) ? parts[1] : "0";
                var imgphys = GetPhysicalPath(imgstr);
                var imgpath = imgphys.Substring(basepath.Length) + ".img";
                if (FileManager.ArchiveDict.TryGetValue(imgpath, out var archive))
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Img3FileEntry fe)
                        {
                            var rt = fe.IsResourceFile ? fe.ResourceType : Img3ResourceType.None;
                            if (!StreamEntries.TryGetValue(rt, out var entries))
                            {
                                entries = new Dictionary<JenkHash, Img3FileEntry>();
                                StreamEntries[rt] = entries;
                            }
                            if (entries.ContainsKey(fe.ShortNameHash))
                            { }
                            entries[fe.ShortNameHash] = fe;
                        }
                    }
                }
            }
        }
        private void LoadIde(string path)
        {
            var phys = GetPhysicalPath(path);
            if (phys == null) return;
            if (!File.Exists(phys)) return;

            var lines = File.ReadAllLines(phys);
            var ide = new IdeFile();
            ide.FileEntry = new Img3FileEntry(path);
            ide.Load(lines);

            foreach (var a in ide.Archetypes)
            {
                var name = a.Name.ToLowerInvariant();
                var hash = JenkHash.GenHash(name);
                JenkIndex.Ensure(name, "GTA4");
                if (AllArchetypes.ContainsKey(hash))
                { }
                AllArchetypes[hash] = a;
            }

            foreach (var t in ide.TextureDependencies)
            {
                var phash = JenkHash.GenHash(t.Parent.ToLowerInvariant());
                var chash = JenkHash.GenHash(t.Child.ToLowerInvariant());
                if (GtxdHierarchy.ContainsKey(chash))
                { }
                GtxdHierarchy[chash] = phash;
            }

        }
        private void LoadIpl(string path)
        {
            var phys = GetPhysicalPath(path);
            if (phys == null) return;

            if (phys.EndsWith(".ipl"))
            {
                if (File.Exists(phys))
                {
                    //these are text .ipl's in the filesystem
                    var lines = File.ReadAllLines(phys);
                    //TODO: load text ipl files
                }
                else
                {
                    //these are binary wpl's are in the filesystem... but also are named .wpl and not .ipl
                    phys = phys.Substring(0, phys.Length - 3) + "wpl";
                    if (!File.Exists(phys))
                    { return; }//eg. char_test.ipl?

                    var data = File.ReadAllBytes(phys);
                    var wpl = new WplFile(phys);
                    wpl.Load(data);

                    var name = Path.GetFileNameWithoutExtension(phys).ToLowerInvariant();
                    var hash = JenkHash.GenHash(name);
                    JenkIndex.Ensure(name, "GTA4");
                    if (RootIpls.ContainsKey(hash))
                    { }
                    RootIpls[hash] = wpl;

                }
            }
            else if (phys.EndsWith(".zon"))
            {
                if (File.Exists(phys))
                {
                    var lines = File.ReadAllLines(phys);
                    //TODO: handle map.zon and info.zon (text files)
                }
                else
                { }
            }
            else
            { }
        }


        public Img3FileEntry TryGetStreamEntry(JenkHash hash, Img3ResourceType ext)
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

    public class Img3DataFileDevice
    {
        public Img3DataFileMgr DataFileMgr;
        public Img3FileManager FileManager;
        public string Name;
        public string PhysicalPath;

        public Img3DataFileDevice(Img3DataFileMgr dfm, string name, string path)
        {
            DataFileMgr = dfm;
            FileManager = dfm.FileManager;
            Name = name;
            PhysicalPath = FileManager.Folder + "\\" + path;
        }

        public override string ToString()
        {
            return Name;
        }
    }


    public class Img3BoundsStore
    {
        public Img3FileManager FileMan;
        public Dictionary<string, Img3BoundsStoreItem> Dict;

        public Img3BoundsStore(Img3FileManager fileman)
        {
            FileMan = fileman;
        }

        public void SaveStartupCache(BinaryWriter bw)
        {
            //build and save startup cache
            var archives = FileMan.RootArchives;
            var items = new List<Img3BoundsStoreItem>();
            foreach (Img3File archive in archives)
            {
                foreach (Img3FileEntry entry in archive.AllEntries)
                {
                    if (entry.NameLower.EndsWith(".wbn"))
                    {
                        var wbn = FileMan.LoadPiecePack(entry);
                        if (wbn != null)
                        {
                            var item = new Img3BoundsStoreItem();
                            item.Path = entry.PathLower;
                            item.Hash = entry.ShortNameHash;
                            item.Box = wbn.Piece?.BoundingBox ?? new BoundingBox();
                            items.Add(item);
                        }
                    }
                }
            }

            bw.Write(items.Count);
            foreach (var item in items)
            {
                bw.WriteStringNullTerminated(item.Path);
                bw.Write(item.Hash);
                bw.Write(item.Box.Minimum.X);
                bw.Write(item.Box.Minimum.Y);
                bw.Write(item.Box.Minimum.Z);
                bw.Write(item.Box.Maximum.X);
                bw.Write(item.Box.Maximum.Y);
                bw.Write(item.Box.Maximum.Z);
            }

            Dict = new Dictionary<string, Img3BoundsStoreItem>();
            foreach (var item in items)
            {
                Dict[item.Path] = item;
            }
        }
        public void LoadStartupCache(BinaryReader br)
        {
            var itemCount = br.ReadInt32();
            Dict = new Dictionary<string, Img3BoundsStoreItem>();
            for (int i = 0; i < itemCount; i++)
            {
                var item = new Img3BoundsStoreItem();
                item.Path = br.ReadStringNullTerminated();
                item.Hash = br.ReadUInt32();
                item.Box.Minimum.X = br.ReadSingle();
                item.Box.Minimum.Y = br.ReadSingle();
                item.Box.Minimum.Z = br.ReadSingle();
                item.Box.Maximum.X = br.ReadSingle();
                item.Box.Maximum.Y = br.ReadSingle();
                item.Box.Maximum.Z = br.ReadSingle();
                Dict[item.Path] = item;
            }
        }

    }
    public struct Img3BoundsStoreItem
    {
        public string Path;
        public JenkHash Hash;
        public BoundingBox Box;

        public override string ToString()
        {
            return $"{Hash} : {Box}";
        }
    }

}
