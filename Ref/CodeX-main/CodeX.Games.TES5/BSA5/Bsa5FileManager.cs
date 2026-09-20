using CodeX.Core.Engine;
using CodeX.Core.Formats.Nif;
using CodeX.Core.Utilities;
using CodeX.Games.TES5.Files;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CodeX.Games.TES5.BSA5
{
    public class Bsa5FileManager : FileManager
    {
        public override string ArchiveTypeName => "BSA105";
        public override string ArchiveExtension => ".bsa";

        public Bsa5FileManager(Game game) : base(game)
        {
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".bsa", "Bethesda Software Archive", FileTypeIcon.Archive);
            InitFileType(".esm", "Elder Scrolls Master", FileTypeIcon.SystemFile);//, FileTypeAction.ViewXml, true);
            InitFileType(".esp", "Elder Scrolls Plugin", FileTypeIcon.SystemFile);//, FileTypeAction.ViewXml, true);
            InitFileType(".nif", "NetImmerse Format", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".btr", "Bethesda Terrain", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".bto", "Bethesda Terrain Objects", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".btt", "Bethesda Terrain Trees", FileTypeIcon.Piece, FileTypeAction.ViewHex, false, true);
            InitFileType(".dds", "DirectDraw Surface", FileTypeIcon.Image, FileTypeAction.ViewTextures);
            
        }
        public override void InitCreateInfos()
        {
        }

        public override bool Init()
        {
            //HashIndex.LoadStringsFile("TES5");
            return true;
        }

        public override void InitArchives(string[] files)
        {

            foreach (var path in files)
            {
                var relpath = path.Replace(Folder + "\\", "");
                var filepathl = path.ToLowerInvariant();
                var isFile = File.Exists(path); //could be a folder
                Core.Engine.Console.Write("Bsa5FileManager", Game.GamePathPrefix + relpath + "...");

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
                        if (entry is Bsa5FileEntry fe)
                        {
                            var relpath = fe.PathLower.Substring(archive.Path.Length + 1);
                            if (EntryDict.ContainsKey(relpath))
                            { }
                            EntryDict[relpath] = fe;
                        }
                    }
                }
            }


            ////######## TESTING AREA
            //TestTES5();
            //TestBsas();

        }

        public override void SaveStartupCache()
        {
        }
        public override void LoadStartupCache()
        {
        }


        public override bool IsArchive(string filename)
        {
            return filename.EndsWith(".bsa");
        }
        public override GameArchive GetArchive(string path, string relpath)
        {
            if ((StartupCache != null) && (StartupCache.TryGetValue(path, out GameArchive archive)))
            {
                return archive;
            }
            var bsa = new Bsa5File(path, relpath);
            bsa.ReadStructure();
            return bsa;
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
            var e = new Bsa5FileEntry();
            e.Name = name;
            e.Path = path;
            e.Size = data?.Length ?? 0;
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
            var fileext = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
            switch (fileext)
            {
                case ".xml":
                    newfilename = file.Name;
                    return TextUtil.GetUTF8Text(data);
            }

            var fmtext = "";
            if (file is Bsa5FileEntry fe)
            {
                //TODO: determine actual metadata file format!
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
                return "BSA XML";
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

            var entry = file as Bsa5FileEntry;
            if (entry == null) return null;

            var ext = Path.GetExtension(entry.NameLower);
            switch (ext)
            {
                case ".dds":
                    var tp = new TexturePack(file);
                    var tex = GetDDSTexture(entry, data);
                    tex.Pack = tp;
                    tp.Textures = new Dictionary<string, Texture>();
                    tp.Textures[entry.Name] = tex;
                    return tp;
                default:
                    break;
            }

            return null;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Bsa5FileEntry;
            if (entry == null) return null;

            var ext = Path.GetExtension(entry.NameLower);
            switch (ext)
            {
                case ".nif":
                case ".btr":
                case ".bto":
                    var nif = new NiFile(entry);
                    nif.Load(data);
                    if (loadDependencies) LoadDependencies(nif);
                    return nif;
                default:
                    break;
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



        private void LoadDependencies(PiecePack pack)
        {
            if (pack?.Pieces == null) return;

            var txdict = new Dictionary<string, Texture>();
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
                            }

                            nim.Textures = new Texture[3];
                            nim.Textures[0] = LoadTexture(diffpath, txdict);
                            nim.Textures[1] = LoadTexture(normpath, txdict);

                        }
                    }
                }
            }
        }
        private Texture LoadTexture(string path, Dictionary<string, Texture> txdict)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var pathl = path.ToLowerInvariant();
            if (txdict.TryGetValue(pathl, out var tex))
            {
                return tex;
            }
            if (EntryDict.TryGetValue(pathl, out var entry))
            {
                if (entry is Bsa5FileEntry fe)
                {
                    var data = EnsureFileData(fe, null);
                    if (data != null)
                    {
                        var t = GetDDSTexture(fe, data);
                        txdict[pathl] = t;
                        return t;
                    }
                    else
                    { }
                }
                else
                { }
            }
            else
            {
                if (pathl.StartsWith("data\\"))
                {
                    pathl = pathl.Substring(5);
                    return LoadTexture(pathl, txdict);
                }
            
            }
            return null;
        }
        private Texture GetDDSTexture(GameArchiveFileInfo fe, byte[] data)
        {
            try
            {
                var tex = DDSIO.GetTexture(data);
                tex.Name = fe.Name;
                tex.Sampler = TextureSampler.AnisotropicWrap;
                return tex;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
            }
            return null;
        }



        private void TestTES5()
        {
            var cnt = 0;

            string[] allfiles = Directory.GetFiles(Folder, "*", SearchOption.AllDirectories);
            var tesfiles = new List<TES5File>();

            foreach (var file in allfiles)
            {
                var n = Path.GetFileName(file).ToLowerInvariant();
                var ext = Path.GetExtension(n);
                switch (ext)
                {
                    case ".esm":
                    case ".esp":
                        {
                            Core.Engine.Console.Write("TestTES5", file.Substring(Folder.Length));
                            var data = File.ReadAllBytes(file);
                            if (data != null)
                            {
                                var tes = new TES5File(file);
                                tes.Load(data);
                                tesfiles.Add(tes);

                                var wrld = tes.GetTopGroup("WRLD");
                                if (wrld != null)
                                {
                                    var records = wrld.GetLoadedRecords();
                                    if (records != null)
                                    { }
                                    else
                                    { }
                                }
                                else
                                { }
                            }
                            cnt++;
                        }
                        break;
                    case ".exe":
                    case ".dll":
                    case ".ini":
                    case ".vdf":
                    case ".ccc":
                    case ".bsa":
                    case ".esl":
                    case ".bik":
                        break;
                    default:
                        break;
                }
            }

            if (cnt != 0)
            { }
        }
        private void TestBsas()
        {
            var cnt = 0;

            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();
                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Bsa5FileEntry fe)
                        {
                            //Core.Engine.Console.Write("TestBsas", fe.Path);
                            //var data = EnsureFileData(fe, null);
                            //if (data == null)
                            //{ }

                            var n = fe.NameLower;
                            var ext = Path.GetExtension(n);
                            switch (ext)
                            {
                                case ".nif":
                                case ".btr":
                                case ".bto":
                                    {
                                        Core.Engine.Console.Write("TestBsas", fe.Path);
                                        var data = EnsureFileData(fe, null);
                                        if (data != null)
                                        {
                                            var nif = new NiFile(fe);
                                            nif.Load(data);
                                        }
                                        cnt++;
                                    }
                                    break;
                                case ".seq":
                                case ".dds":
                                case ".wav":
                                case ".hkt":
                                case ".hkx":
                                case ".pex":
                                case ".hkb":
                                case ".ilstrings":
                                case ".dlstrings":
                                case ".strings":
                                case ".hkp":
                                case ".hkc":
                                case ".txt":
                                case ".gfx":
                                case ".swf":
                                case ".tri":
                                case ".lod":
                                case ".btt":
                                case ".lst":
                                case ".gid":
                                case ".lnk":
                                case ".fxp":
                                case ".xwm":
                                case ".png":
                                case ".fuz":
                                    break;
                                default:
                                    break;
                            }

                        }
                    }
                }
            }

            if (cnt != 0)
            { }

        }

    }
}
