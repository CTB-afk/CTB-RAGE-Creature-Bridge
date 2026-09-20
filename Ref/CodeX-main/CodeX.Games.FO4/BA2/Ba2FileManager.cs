using CodeX.Core.Engine;
using CodeX.Core.Formats.Nif;
using CodeX.Core.Utilities;
using CodeX.Games.FO4.Files;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using static CodeX.Core.Utilities.DDSIO;

namespace CodeX.Games.FO4.BA2
{
    public class Ba2FileManager : FileManager
    {
        public override string ArchiveTypeName => "BA2";
        public override string ArchiveExtension => ".ba2";

        public Ba2FileManager(Game game) : base(game)
        {
        }

        public override void InitFileTypes()
        {
            InitGenericFileTypes();
            InitFileType(".ba2", "Bethesda Archive", FileTypeIcon.Archive);
            InitFileType(".esm", "Elder Scrolls Master", FileTypeIcon.SystemFile);//, FileTypeAction.ViewXml, true);
            InitFileType(".esp", "Elder Scrolls Plugin", FileTypeIcon.SystemFile);//, FileTypeAction.ViewXml, true);
            InitFileType(".nif", "NetImmerse Format", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".btr", "Bethesda Terrain", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".bto", "Bethesda Terrain Objects", FileTypeIcon.Piece, FileTypeAction.ViewModels, false, true);
            InitFileType(".btt", "Bethesda Terrain Trees", FileTypeIcon.Piece, FileTypeAction.ViewHex, false, true);
            InitFileType(".dds", "DirectDraw Surface", FileTypeIcon.Image, FileTypeAction.ViewTextures);
            InitFileType(".bgem", "Effect Material Data", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".bgsm", "Shared Material Data", FileTypeIcon.XmlFile, FileTypeAction.ViewXml, true);
            InitFileType(".csg", "CSG File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".cdx", "CDX File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".tri", "TRI File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".pex", "PEX File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".psc", "Script File", FileTypeIcon.Script, FileTypeAction.ViewText);
            InitFileType(".tlx", "TLX File", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".clx", "CLX File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".ccc", "CCC File", FileTypeIcon.SystemFile, FileTypeAction.ViewHex);
            InitFileType(".swf", "Shockwave Flash", FileTypeIcon.Movie, FileTypeAction.ViewHex);
            
        }
        public override void InitCreateInfos()
        {
        }

        public override bool Init()
        {
            //HashIndex.LoadStringsFile("FO4");
            return true;
        }

        public override void InitArchives(string[] files)
        {

            foreach (var path in files)
            {
                var relpath = path.Replace(Folder + "\\", "");
                var filepathl = path.ToLowerInvariant();
                var isFile = File.Exists(path); //could be a folder
                Core.Engine.Console.Write("Ba2FileManager", Game.GamePathPrefix + relpath + "...");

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
                        if (entry is Ba2FileEntry fe)
                        {
                            var relpath = fe.PathLower.Substring(archive.Path.Length + 1);
                            if (EntryDict.ContainsKey(relpath))
                            { }
                            EntryDict[relpath] = fe;
                        }
                        else if (entry is Ba2TextureEntry te)
                        {
                            var relpath = te.PathLower.Substring(archive.Path.Length + 1);
                            if (EntryDict.ContainsKey(relpath))
                            { }
                            EntryDict[relpath] = te;
                        }
                    }
                }
            }


            ////######## TESTING AREA
            //TestFO4();
            //TestBA2s();

        }

        public override void SaveStartupCache()
        {
        }
        public override void LoadStartupCache()
        {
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

            // #TODOFO4: checkbox for disabling ultra-high resolution textures?
            //if (relpath.Contains("DLCUltraHighResolution"))
            //{
            //    return null;
            //}

            var ba2 = new Ba2File(path, relpath);
            ba2.ReadStructure();
            return ba2;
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
            var e = new Ba2FileEntry(null);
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
            var fileext = Path.GetExtension(file.Name).ToLowerInvariant();
            newfilename = file.Name + ".xml";

            switch (fileext)
            {
                case ".xml":
                    return TextUtil.GetUTF8Text(data);
                case ".bgsm":
                    using (MemoryStream ms = new MemoryStream(data))
                    {
                        var bgsm = new BGSMFile(file);
                        bgsm.Read(new DataReader(ms));
                        return bgsm.ToXml();
                    }
                case ".bgem":
                    using (MemoryStream ms = new MemoryStream(data))
                    {
                        var bgem = new BGEMFile(file);
                        bgem.Read(new DataReader(ms));
                        return bgem.ToXml();
                    }
            }

            newfilename = string.Empty;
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
                return "BA2 XML";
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
            if (file is Ba2FileEntry fe)
            {
                data = EnsureFileData(file, data);
                if (data == null) return null;

                var ext = Path.GetExtension(fe.NameLower);
                switch (ext)
                {
                    case ".dds":
                        var tp = new TexturePack(file);
                        tp.Textures = new Dictionary<string, Texture>();
                        tp.Textures[fe.Name] = GetDDSTexture(fe, data);
                        return tp;
                    default:
                        break;
                }

            }
            else if (file is Ba2TextureEntry te)
            {
                var ext = Path.GetExtension(te.NameLower);
                switch (ext)
                {
                    case ".dds":
                        var physicalPath = te.Archive.GetPhysicalFilePath();
                        BinaryReader br = new BinaryReader(File.OpenRead(physicalPath));

                        var tp = new TexturePack(file);
                        tp.Textures = new Dictionary<string, Texture>();

                        var ms = new MemoryStream();
                        BinaryWriter bw = new BinaryWriter(ms);

                        TexMetadata meta = te.GetTexMetadata();
                        if (!DXTex._EncodeDDSHeader(meta, 0, bw, out int required))
                        {
                            throw new Exception("Couldn't make DDS header");
                        }

                        foreach (var chunk in te.Chunks)
                        {
                            br.BaseStream.Position = (long)chunk.Offset;
                            
                            var length = chunk.IsCompressed ? chunk.PackSize : chunk.FullSize;
                            var chunkData = br.ReadBytes((int)length);

                            if (chunk.IsCompressed)
                            {
                                chunkData = BufferUtil.Decompress(chunkData, 2);
                            }

                            bw.Write(chunkData);
                        }

                        tp.Textures[te.Name] = GetDDSTexture(te, ms.ToArray());

                        bw.Close();
                        br.Close();

                        return tp;
                    default:
                        break;
                }
            }

            return null;
        }
        public override PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false)
        {
            data = EnsureFileData(file, data);
            if (data == null) return null;

            var entry = file as Ba2FileEntry;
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

        public MaterialFile LoadMaterialFile(string path)
        {
            if (EntryDict.TryGetValue(path, out var entry))
            {
                return LoadMaterialFile(entry as GameArchiveFileInfo);
            }

            return null;
        }
        public MaterialFile LoadMaterialFile(GameArchiveFileInfo entry)
        {
            if (entry is Ba2FileEntry fe)
            {
                var data = EnsureFileData(fe, null);
                if (data != null)
                {
                    if (entry.Name.EndsWith(".bgsm"))
                    {
                        var bgsm = new BGSMFile(fe);
                        bgsm.Load(data);
                        return bgsm;
                    }
                    else if (entry.Name.EndsWith(".bgse"))
                    {
                        var bgem = new BGEMFile(fe);
                        bgem.Load(data);
                        return bgem;
                    }
                }
            }

            return null;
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

                            // BGSM/BGEM support for Fallout 4
                            if (nim.textureSet == null)
                            {
                                if (nim.NiObject is BSTriShape tri)
                                {
                                    if (tri.shaderProperty.Item is BSLightingShaderProperty lsp)
                                    {
                                        var fileName = lsp.name.Replace("/", "\\").ToLowerInvariant().Split(new string[] { "\\pc\\data\\" }, StringSplitOptions.None).Last();
                                        var materialFile = LoadMaterialFile(fileName);

                                        if (materialFile != null)
                                        {
                                            if (fileName.EndsWith(".bgsm"))
                                            {
                                                var bgsm = materialFile as BGSMFile;
                                                diffpath = Path.Combine("textures", bgsm.DiffuseTexture.Replace("/", "\\"));
                                                normpath = Path.Combine("textures", bgsm.NormalTexture.Replace("/", "\\"));
                                            }
                                            else if (fileName.EndsWith(".bgem"))
                                            {
                                                var bgem = materialFile as BGEMFile;
                                                diffpath = Path.Combine("textures", bgem.BaseTexture.Replace("/", "\\"));
                                                normpath = Path.Combine("textures", bgem.NormalTexture.Replace("/", "\\"));
                                            }
                                        }
                                        else { }
                                    }
                                }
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
            var pathl = path.ToLowerInvariant().Replace("/", "\\");
            if (pathl.EndsWith(".tga"))
            {
                pathl = pathl.Replace(".tga", ".dds");
            }
            if (!pathl.Contains("\\"))
            {
                foreach (var fileEntry in EntryDict)
                {
                    if (fileEntry.Value.NameLower == pathl)
                    {
                        pathl = fileEntry.Key;
                        break;
                    }
                }
            }
            if (!pathl.StartsWith("textures\\"))
            {
                pathl = "textures\\" + pathl;
            }
            if (txdict.TryGetValue(pathl, out var tex))
            {
                return tex;
            }
            if (EntryDict.TryGetValue(pathl, out var entry))
            {
                if (entry is Ba2FileEntry fe)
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
                else if (entry is Ba2TextureEntry te)
                {
                    var data = EnsureFileData(te, null);
                    if (data != null)
                    {
                        var t = GetDDSTexture(te, data);
                        txdict[pathl] = t;
                        return t;
                    }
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



        private void TestFO4()
        {
            var cnt = 0;

            string[] allfiles = Directory.GetFiles(Folder, "*", SearchOption.AllDirectories);
            var gamefiles = new List<FO4File>();

            foreach (var file in allfiles)
            {
                var n = Path.GetFileName(file).ToLowerInvariant();
                var ext = Path.GetExtension(n);
                switch (ext)
                {
                    case ".esm":
                    case ".esp":
                        {
                            Core.Engine.Console.Write("TestFO4", file.Substring(Folder.Length));
                            var data = File.ReadAllBytes(file);
                            if (data != null)
                            {
                                var tes = new FO4File(file);
                                tes.Load(data);
                                gamefiles.Add(tes);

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
                    case ".ba2":
                    case ".esl":
                    case ".bik":
                    case ".csg":
                    case ".cdx":
                        break;
                    default:
                        break;
                }
            }

            if (cnt != 0)
            { }
        }
        private void TestBA2s()
        {
            var cnt = 0;
            bool testbto = false;
            bool testbgsm = false;
            bool testbgem = false;

            foreach (var archive in AllArchives)
            {
                var apl = archive.Path.ToLowerInvariant();
                if (archive.AllEntries != null)
                {
                    foreach (var entry in archive.AllEntries)
                    {
                        if (entry is Ba2FileEntry fe)
                        {
                            var n = fe.NameLower;
                            var ext = Path.GetExtension(n);

                            switch (ext)
                            {
                                case ".nif":
                                case ".btr":
                                case ".bto":
                                {
                                    if (!testbto) continue;
                                    Core.Engine.Console.Write("TestBA2s", fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var nif = new NiFile(fe);
                                        nif.Load(data);
                                    }
                                    cnt++;
                                    break;
                                }
                                case ".bgsm":
                                {
                                    if (!testbgsm) continue;
                                    Core.Engine.Console.Write("TestBA2s", fe.Path);
                                    var data = EnsureFileData(fe, null);
                                    if (data != null)
                                    {
                                        var bgsm = new BGSMFile(fe);
                                        bgsm.Load(data);
                                    }
                                    cnt++;
                                    break;
                                }
                                case ".bgem":
                                {
                                    if (!testbgem) continue;
                                    Core.Engine.Console.Write("TestBA2s", fe.Path);
                                    var data = EnsureFileData(fe, null);

                                    if (data != null)
                                    {
                                        var bgem = new BGEMFile(fe);
                                        bgem.Load(data);
                                    }
                                    cnt++;
                                    break;
                                }
                                case ".wav":
                                case ".hkx":
                                case ".pex":
                                case ".ilstrings":
                                case ".dlstrings":
                                case ".strings":
                                case ".txt":
                                case ".gfx":
                                case ".swf":
                                case ".tri":
                                case ".lod":
                                case ".lst":
                                case ".fxp":
                                case ".xwm":
                                case ".fuz":
                                case ".hko":
                                case ".max":
                                case ".sclp":
                                    break;
                                default:
                                    break;
                            }

                        }
                        else if (entry is Ba2TextureEntry te)
                        {
                            var n = te.NameLower;
                            var ext = Path.GetExtension(n);

                            switch (ext)
                            {
                                case ".dds":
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
