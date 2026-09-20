using CodeX.Core.Editor;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;

namespace CodeX.Core.Engine
{
    public abstract class FileManager
    {
        public Game Game;
        public string Folder;
        public Dictionary<string, FileTypeInfo> FileTypes;
        public Dictionary<string, FileCreateInfo> CreateInfos;
        public Dictionary<string, GameArchive> ArchiveDict;
        public Dictionary<string, GameArchiveEntry> EntryDict;
        public Dictionary<string, GameArchiveFileInfo> ProjectDict;
        public List<GameArchive> AllArchives;
        public List<GameArchive> RootArchives;

        public Dictionary<string, GameArchive> StartupCache;
        public bool StartupCacheDirty;

        public abstract string ArchiveTypeName { get; }
        public abstract string ArchiveExtension { get; }

        private object ProjectSyncRoot;


        public FileManager(Game game)
        {
            Game = game;
            Folder = Game.GameFolder;
            FileTypes = new Dictionary<string, FileTypeInfo>();
            CreateInfos = new Dictionary<string, FileCreateInfo>();
            Clear();
            InitFileTypes();
            InitCreateInfos();
        }

        public virtual void Clear()
        {
            ArchiveDict = new Dictionary<string, GameArchive>();
            EntryDict = new Dictionary<string, GameArchiveEntry>();
            AllArchives = new List<GameArchive>();
            RootArchives = new List<GameArchive>();
        }

        public abstract void InitFileTypes();
        protected void InitGenericFileTypes()
        {
            InitFileType("", "File", FileTypeIcon.File);
            InitFileType(".dat", "Data File", FileTypeIcon.File);
            InitFileType(".cab", "CAB File", FileTypeIcon.File);
            InitFileType(".txt", "Text File", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".log", "LOG File", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".ini", "Config Text", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".vdf", "Steam Script File", FileTypeIcon.TextFile, FileTypeAction.ViewText);
            InitFileType(".xml", "XML File", FileTypeIcon.XmlFile, FileTypeAction.ViewXml);
            InitFileType(".asi", "ASI Plugin", FileTypeIcon.SystemFile);
            InitFileType(".dll", "Dynamic Link Library", FileTypeIcon.SystemFile);
            InitFileType(".exe", "Executable", FileTypeIcon.Application);
            InitFileType(".bik", "Bink Video", FileTypeIcon.Movie);
            InitFileType(".jpg", "JPEG Image", FileTypeIcon.Image);
            InitFileType(".jpeg", "JPEG Image", FileTypeIcon.Image);
            InitFileType(".gif", "GIF Image", FileTypeIcon.Image);
            InitFileType(".png", "Portable Network Graphics", FileTypeIcon.Image);
            InitFileType(".dds", "DirectDraw Surface", FileTypeIcon.Image);
        }
        protected void InitFileType(string ext, string name, FileTypeIcon icon, FileTypeAction defaultAction = FileTypeAction.ViewHex, bool xmlConvertible = false, bool xmlNeedsFolder = false, bool canAnalyze = false)
        {
            var ft = new FileTypeInfo(ext, name, icon, defaultAction, xmlConvertible, xmlNeedsFolder, canAnalyze);
            FileTypes[ext] = ft;
        }
        protected void InitSubFileType(string ext, string subext, string name, FileTypeIcon icon, FileTypeAction defaultAction = FileTypeAction.ViewHex, bool xmlConvertible = false, bool xmlNeedsFolder = false, bool canAnalyze = false)
        {
            FileTypeInfo pti = null;
            if (FileTypes.TryGetValue(ext, out pti))
            {
                var ft = new FileTypeInfo(subext, name, icon, defaultAction, xmlConvertible, xmlNeedsFolder, canAnalyze);
                pti.AddSubType(ft);
            }
        }
        public FileTypeInfo GetFileType(string fn)
        {
            if (string.IsNullOrEmpty(fn)) return FileTypes[""];
            var fi = new FileInfo(fn);
            var ext = fi.Extension.ToLowerInvariant();
            if (!string.IsNullOrEmpty(ext))
            {
                FileTypeInfo ft;
                if (FileTypes.TryGetValue(ext, out ft))
                {
                    if (ft.SubTypes != null)
                    {
                        var fnl = fn.ToLowerInvariant();
                        foreach (var sft in ft.SubTypes)
                        {
                            if (fnl.EndsWith(sft.Extension))
                            {
                                return sft;
                            }
                        }
                    }
                    return ft;
                }
                else
                {
                    ft = new FileTypeInfo(ext, ext.Substring(1).ToUpperInvariant() + " File", FileTypeIcon.File, FileTypeAction.ViewHex, false, false, false);
                    FileTypes[ft.Extension] = ft; //save it for later!
                    return ft;
                }
            }
            else
            {
                return FileTypes[""];
            }
        }

        public abstract void InitCreateInfos();
        protected void InitCreateInfo(string ext, string name, Func<string, byte[]> create)
        {
            var i = new FileCreateInfo();
            FileTypes.TryGetValue(ext, out i.FileType);
            i.TypeName = name;
            i.Create = create;
            CreateInfos[name] = i;
        }

        public abstract bool Init();

        public abstract void InitArchives(string[] files);
        public abstract void InitArchivesComplete();
        public string[] InitArchives()
        {
            string[] allfiles = Directory.GetFiles(Folder, "*", SearchOption.AllDirectories);
            InitArchives(allfiles);
            InitArchivesComplete();
            return allfiles;
        }

        public abstract void SaveStartupCache();
        public abstract void LoadStartupCache();

        public abstract bool IsArchive(string filename);
        public abstract GameArchive GetArchive(string path, string relpath);


        public abstract GameArchive CreateArchive(string gamefolder, string relpath);
        public abstract GameArchive CreateArchive(GameArchiveDirectory dir, string name);
        public abstract GameArchiveFileInfo CreateFile(GameArchiveDirectory dir, string name, byte[] data, bool overwrite = true);
        public abstract GameArchiveDirectory CreateDirectory(GameArchiveDirectory dir, string name);
        public abstract GameArchiveFileInfo CreateFileEntry(string name, string path, ref byte[] data);
        public abstract void RenameArchive(GameArchive file, string newname);
        public abstract void RenameEntry(GameArchiveEntry entry, string newname);
        public abstract void DeleteEntry(GameArchiveEntry entry);
        public abstract void Defragment(GameArchive file, Action<string, float> progress = null);

        public abstract string ConvertToXml(GameArchiveFileInfo file, byte[] data, out string newfilename, out object infoObject, string folder = "");
        public abstract byte[] ConvertFromXml(string xml, string filename, string folder = "");
        public abstract string GetXmlFormatName(string filename, out int trimlength);

        public abstract string ConvertToText(GameArchiveFileInfo file, byte[] data, out string newfilename);
        public abstract byte[] ConvertFromText(string text, string filename);

        public abstract T LoadMetaNode<T>(GameArchiveFileInfo file, byte[] data = null) where T : MetaNode, new();
        public abstract DataBagPack LoadDataBagPack(GameArchiveFileInfo file, byte[] data = null);
        public abstract TexturePack LoadTexturePack(GameArchiveFileInfo file, byte[] data = null);
        public abstract PiecePack LoadPiecePack(GameArchiveFileInfo file, byte[] data = null, bool loadDependencies = false);
        public abstract AudioPack LoadAudioPack(GameArchiveFileInfo file, byte[] data = null);

        public virtual object AnalyzeFile(GameArchiveFileInfo file, byte[] data = null) { return null; }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected GameArchiveFileInfo TryGetProjectEntry(GameArchiveFileInfo file)
        {
            if (ProjectSyncRoot == null) return file;
            lock (ProjectSyncRoot)
            {
                if (ProjectDict.TryGetValue(file.PathLower, out var entry))
                {
                    return entry;
                }
            }
            return file;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected GameArchiveFileInfo TryGetProjectEntry(string path)
        {
            if (ProjectSyncRoot == null) return null;
            lock (ProjectSyncRoot)
            {
                ProjectDict.TryGetValue(path, out var entry);
                return entry;
            }
        }
        public virtual GameArchiveFileInfo CreateProjectFileEntry(string path)
        {
            if (File.Exists(path) == false) return null;
            var data = File.ReadAllBytes(path);
            var name = Path.GetFileName(path);
            var file = CreateFileEntry(name, path, ref data);
            return file;
        }
        public virtual string GetProjectFileGamePath(string fullpath)
        {
            //override this in subclasses to provide a correct game path for a given project file
            var fname = Path.GetFileName(fullpath).ToLowerInvariant();
            if (EntryDict != null)
            {
                //foreach (var kvp in EntryDict)//ouch! any better way to do this? need a lookup per filename!
                //{
                //    if (kvp.Key.EndsWith(fname))
                //    {
                //        return kvp.Value.PathLower;
                //    }
                //}
            }
            return fname;
        }
        public virtual void UpdateProjectItem(ProjectItem item, ProjectItemAction action)
        {
            if (action == ProjectItemAction.LoadFile)
            {
                if (string.IsNullOrEmpty(item.GamePath))
                {
                    item.GamePath = GetProjectFileGamePath(item.FilePath);
                }
                if (item.FileInfo == null)
                {
                    item.FileInfo = CreateProjectFileEntry(item.FilePath);
                }
                if (ProjectSyncRoot == null)
                {
                    ProjectDict = new();
                    ProjectSyncRoot = new();
                }
                lock (ProjectSyncRoot)
                {
                    ProjectDict[item.GamePath] = item.FileInfo;
                }
            }
            if (action == ProjectItemAction.UnloadFile)
            {
                if (ProjectSyncRoot == null) return;
                lock (ProjectSyncRoot)
                {
                    ProjectDict.Remove(item.GamePath);
                    if (ProjectDict.Count == 0)
                    {
                        ProjectSyncRoot = null;
                        ProjectDict = null;
                    }
                }
            }
        }

        public byte[] EnsureFileData(GameArchiveFileInfo file, byte[] data)
        {
            //main helper function for loading file data
            if (file == null) return data;
            if (data != null) return data;
            file = TryGetProjectEntry(file);
            if (file.Archive != null)
            {
                data = file.Archive.ExtractFile(file);
            }
            else if (File.Exists(file.Path))
            {
                data = File.ReadAllBytes(file.Path);
                CreateFileEntry(file.Name, file.Path, ref data);//data might need to be decompressed etc by this
            }
            return data;
        }

        public T LoadFilePack<T>(GameArchiveFileInfo file, byte[] data = null) where T : FilePack, new()
        {
            if (file == null) return null;

            data = EnsureFileData(file, data);
            if (data == null) return null;

            var pack = new T();
            pack.FileInfo = file;
            pack.Load(data);

            return pack;
        }
        public string ConvertToXml<T>(GameArchiveFileInfo file, byte[] data, out string newfilename, string elementName, string folder = "") where T : FilePack, new()
        {
            //utility method for ConvertToXml(), to conveniently convert FilePack objects to XML
            var pack = LoadFilePack<T>(file, data);
            newfilename = file.Name + ".xml";
            return XmlMetaNodeWriter.GetXml(elementName, pack, folder);
        }
        public byte[] ConvertFromXml<T>(string xml, string folder = "") where T : FilePack, new()
        {
            //utility method for ConvertFromXml(), to conveniently convert XML to FilePack objects
            var pack = XmlMetaNodeReader.GetMetaNode<T>(xml, null, folder);
            var data = pack.Save();
            return data;
        }
        public string GetXmlFileFolder(GameArchiveFileInfo file, string folder)
        {
            //utility method for ConvertToXml(), to conveniently make the subfolder path for a given file
            return string.IsNullOrEmpty(folder) ? "" : Path.Combine(folder, Path.GetFileNameWithoutExtension(file?.Name ?? ""));
        }


        public GameArchiveEntry GetEntry(string path)
        {
            var pathl = path.ToLowerInvariant();
            var pfile = TryGetProjectEntry(pathl);
            if (pfile != null)
            {
                return pfile;
            }
            if (EntryDict != null)
            {
                if (EntryDict.TryGetValue(pathl, out var entry))
                {
                    return entry;
                }
            }

            pathl = pathl.Replace("/", "\\");
            pfile = TryGetProjectEntry(pathl);
            if (pfile != null)
            {
                return pfile;
            }
            if (EntryDict != null)
            {
                if (EntryDict.TryGetValue(pathl, out var entry))
                {
                    return entry;
                }
            }

            return null;
        }
        public byte[] GetFileData(string path)
        {
            var entry = GetEntry(path) as GameArchiveFileInfo;
            var data = EnsureFileData(entry, null);
            return data;
        }
        public string GetFileUTF8Text(string path)
        {
            byte[] bytes = GetFileData(path);
            return TextUtil.GetUTF8Text(bytes);
        }
        public XmlDocument GetFileXml(string path)
        {
            XmlDocument doc = new XmlDocument();
            string text = GetFileUTF8Text(path);
            if (!string.IsNullOrEmpty(text))
            {
                doc.LoadXml(text);
            }
            return doc;
        }
        public DataBag2 GetFileDataBag(string path)
        {
            var entry = GetEntry(path) as GameArchiveFileInfo;
            if (entry != null)
            {
                return LoadDataBagPack(entry)?.Bag;
            }
            return null;
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ApplyTextures(Piece piece, IEnumerable<TexturePack> texturePacks)
        {
            //replace textures in a piece with matching ones from given texture packs
            if (texturePacks == null) return;
            if (piece == null) return;
            if (piece.AllModels == null) return;
            for (int m = 0; m < piece.AllModels.Length; m++)
            {
                var model = piece.AllModels[m];
                if (model == null) continue;
                if (model.Meshes == null) continue;
                for (int n = 0; n < model.Meshes.Length; n++)
                {
                    var mesh = model.Meshes[n];
                    if (mesh == null) continue;
                    if (mesh.Textures == null) continue;
                    for (int i = 0; i < mesh.Textures.Length; i++)
                    {
                        var texture = mesh.Textures[i];
                        if (texture == null) continue;
                        var texnamel = texture.Name?.ToLowerInvariant() ?? "";
                        bool found = false;
                        foreach (var pack in texturePacks)
                        {
                            if (pack.Textures == null) continue;
                            if (pack.Textures.TryGetValue(texnamel, out var packtex))
                            {
                                found = true;
                                mesh.Textures[i] = packtex;
                                break;
                            }
                        }
                        if (!found)
                        { }
                    }
                }
            }
        }

        public virtual GameArchiveFileInfo[] GetDependencyList(PiecePack piecePack) { return null; }


        public virtual string GetFileEditWarning(GameArchiveFileInfo file)
        {
            return null;
        }


        protected bool TestFilePack<T>(bool enabled, string extension, GameArchiveFileInfo file, Action<T> successaction, bool savetest, bool xmltest, string xmlname = "") where T : FilePack, new()
        {
            //utility method to test loading and converting file packs - use breakpoints
            if (enabled == false) return false;
            if (file == null) return false;
            if (file.NameLower.EndsWith(extension) == false) return false;
            Console.Write("TestFilePack", file.Path);
            var pack = LoadFilePack<T>(file);
            if (pack == null) throw new Exception("Unable to load file.");
            if (savetest)
            {
                if (xmltest)
                {
                    var tag = string.IsNullOrEmpty(xmlname) ? "XmlTest" : xmlname;
                    var xml1 = ConvertToXml<T>(file, null, out var fntest, tag);
                    if (string.IsNullOrEmpty(xml1))
                        return false;
                    var data2 = ConvertFromXml<T>(xml1);
                    if (data2 == null)
                        return false;
                    var pack2 = new T();
                    pack2.FileInfo = CreateFileEntry(file.Name, file.Path, ref data2);
                    pack2.Load(data2);
                    var xml2 = XmlMetaNodeWriter.GetXml(tag, pack2);
                    if (string.IsNullOrEmpty(xml2))
                        return false;
                    if (xml1 != xml2)
                        return false;
                }
                else
                {
                    var data2 = pack.Save();
                    if (data2 == null)
                        return false;
                    var pack2 = new T();
                    pack2.FileInfo = CreateFileEntry(file.Name, file.Path, ref data2);
                    pack2.Load(data2);
                }
            }
            else if (xmltest)
            {
                var tag = string.IsNullOrEmpty(xmlname) ? "XmlTest" : xmlname;
                var xml1 = ConvertToXml<T>(file, null, out var fntest, tag);
                if (string.IsNullOrEmpty(xml1))
                    return false;
            }
            if (successaction != null)
            {
                successaction(pack);
            }
            return true;
        }

    }





    public class FileTypeInfo
    {
        public string Extension { get; set; }
        public string Name { get; set; }
        public FileTypeIcon Icon { get; set; }
        public FileTypeAction DefaultAction { get; set; }
        public List<FileTypeInfo> SubTypes { get; set; }
        public bool XmlConvertible { get; set; }
        public bool XmlExportNeedsFolder { get; set; }
        public bool CanAnalyze;

        public FileTypeInfo(string extension, string name, FileTypeIcon icon, FileTypeAction defaultAction, bool xmlConvertible, bool xmlNeedsFolder, bool canAnalyze)
        {
            Extension = extension;
            Name = name;
            Icon = icon;
            DefaultAction = defaultAction;
            XmlConvertible = xmlConvertible;
            XmlExportNeedsFolder = xmlNeedsFolder;
            CanAnalyze = canAnalyze;
        }

        public void AddSubType(FileTypeInfo t)
        {
            if (SubTypes == null) SubTypes = new List<FileTypeInfo>();
            SubTypes.Add(t);
        }
    }

    public enum FileTypeAction : int
    {
        ViewHex = 0,
        ViewText = 1,
        ViewXml = 2,
        ViewModels = 3,
        ViewTextures = 4,
        ViewAudio = 5,
    }

    public enum FileTypeIcon : int //maps to the FileImageList index in ExploreForm
    {
        Hotdog = 0,
        Cowboy = 1,
        Folder = 2,
        FolderOpen = 3,
        Archive = 4,
        File = 5,
        TextFile = 6,
        XmlFile = 7,
        ImageFile = 8,
        LinkFile = 9,
        SystemFile = 10,
        Application = 11,
        Piece = 12,
        Level = 13,
        Script = 14,
        Manifest = 15,
        Movie = 16,
        Image = 17,
        Canvas = 18,
        Animation = 19,
        Collisions = 20,
        Library = 21,
        Process = 22,
        Audio = 23,
        AudioPlayback = 24,
    }


    public class FileCreateInfo
    {
        public string TypeName;
        public FileTypeInfo FileType;
        public Func<string, byte[]> Create; //byte[] Create(string name)

        public override string ToString()
        {
            if (FileType == null) return TypeName;
            return $"{FileType.Name} (*{FileType.Extension})";
        }
    }

}
