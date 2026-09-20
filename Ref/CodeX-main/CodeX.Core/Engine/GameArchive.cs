using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;

namespace CodeX.Core.Engine
{
    [TC(typeof(EXP))] public abstract class GameArchive
    {
        public string Name { get; set; }
        public string Path { get; set; } //relative to game root
        public string FilePath { get; set; } //full physical file path
        public string Attributes { get; set; } //eg Encryption.ToString() + " encryption"
        public long Size { get; set; }
        public GameArchiveDirectory Root { get; set; }
        public GameArchive Parent { get; set; }
        public GameArchiveFileInfo ParentFileInfo { get; set; }
        public List<GameArchiveEntry> AllEntries { get; set; }
        public List<GameArchive> Children { get; set; }


        public void ReadStructure()
        {
            using (var br = new BinaryReader(File.OpenRead(FilePath)))
            {
                if (br.BaseStream.Length > 0)
                {
                    ReadStructure(br);
                }
            }
        }
        public abstract void ReadStructure(BinaryReader br);
        public abstract bool EnsureEditable(Func<string, string, bool> confirm); //bool confirm(message, title)
        public abstract byte[] ExtractFile(GameArchiveFileInfo f, bool compressed = false);

        public virtual long GetDefragmentedSize() { return Size; }


        public GameArchive FindChildArchive(GameArchiveEntry f)
        {
            GameArchive c = null;
            if (Children != null)
            {
                foreach (var child in Children)//kinda messy, but no other option really...
                {
                    if (child.ParentFileInfo == f)
                    {
                        c = child;
                        break;
                    }
                }
            }
            return c;
        }
        public GameArchive GetTopParent()
        {
            var pfile = this;
            while (pfile.Parent != null)
            {
                pfile = pfile.Parent;
            }
            return pfile;
        }
        public string GetPhysicalFilePath()
        {
            return GetTopParent().FilePath;
        }

        public bool IsInModsFolder()
        {
            return GetTopParent().Path.StartsWith(@"mods\");
        }
        public string CopyToModsFolder(out string status) // Returns string to new path
        {
            var parentFile = GetTopParent();
            string rel_parent_path = parentFile.Path;
            string full_parent_path = parentFile.FilePath;

            if (rel_parent_path.StartsWith(@"mods\"))
            {
                status = "already in mods folder";
                return null;
            }

            if (!full_parent_path.EndsWith(rel_parent_path))
            {
                throw new DirectoryNotFoundException("Expected full parent path to end with relative path");
            }

            string mods_base_path = full_parent_path.Replace(rel_parent_path, @"mods\");
            string dest_path = mods_base_path + rel_parent_path;

            try
            {
                File.Copy(full_parent_path, dest_path);
                status = $"copied \"{parentFile.Name}\" from \"{full_parent_path}\" to \"{dest_path}\"";
                return dest_path;
            }
            catch (IOException e)
            {
                status = $"unable to copy \"{parentFile.Name}\" from \"{full_parent_path}\" to \"{dest_path}\": {e.Message}";
                return null;
            }
        }

        public override string ToString()
        {
            return Path;
        }
    }



    [TC(typeof(EXP))] public abstract class GameArchiveEntryBase : GameArchiveEntry
    {
        public GameArchive Archive { get; set; }
        public GameArchiveDirectory Parent { get; set; }
        private string _Name;
        private string _NameLower;
        private string _ShortName;
        private string _ShortNameLower;
        private string _Path;
        private string _PathLower;
        public string Name
        {
            get => _Name;
            set
            {
                _Name = value;
                _NameLower = null;
                _ShortName = null;
                _ShortNameLower = null;
            }
        }
        public string Path
        {
            get => _Path;
            set
            {
                _Path = value;
                _PathLower = null;
            }
        }
        public string NameLower
        {
            get
            {
                if (_NameLower == null)
                {
                    _NameLower = Name?.ToLowerInvariant();
                }
                return _NameLower;
            }
        }
        public string PathLower
        {
            get
            {
                if (_PathLower == null)
                {
                    _PathLower = Path?.ToLowerInvariant();
                }
                return _PathLower;
            }
        }
        public string ShortName
        {
            get
            {
                if ((_ShortName == null) && (Name != null))
                {
                    int ind = Name.LastIndexOf('.');
                    if (ind > 0)
                    {
                        _ShortName = Name.Substring(0, ind);
                    }
                    else
                    {
                        _ShortName = Name;
                    }
                }
                return _ShortName;
            }
        }
        public string ShortNameLower
        {
            get
            {
                if ((_ShortNameLower == null) && (NameLower != null))
                {
                    int ind = NameLower.LastIndexOf('.');
                    if (ind > 0)
                    {
                        _ShortNameLower = NameLower.Substring(0, ind);
                    }
                    else
                    {
                        _ShortNameLower = NameLower;
                    }
                }
                return _ShortNameLower;
            }
        }
        public virtual string Attributes => "";
        public long Size { get; set; }

        private JenkHash _NameHash;
        private JenkHash _ShortNameHash;
        public JenkHash NameHash
        {
            get
            {
                if ((_NameHash == 0) && (string.IsNullOrEmpty(NameLower) == false))
                {
                    _NameHash = JenkHash.GenHash(NameLower);
                }
                return _NameHash;
            }
            set
            {
                _NameHash = value;
            }
        }
        public JenkHash ShortNameHash
        {
            get
            {
                if ((_ShortNameHash == 0) && (string.IsNullOrEmpty(ShortNameLower) == false))
                {
                    _ShortNameHash = JenkHash.GenHash(ShortNameLower);
                }
                return _ShortNameHash;
            }
            set
            {
                _ShortNameHash = value;
            }
        }

        public override string ToString()
        {
            return Path;
        }
    }
    [TC(typeof(EXP))] public interface GameArchiveEntry
    {
        GameArchive Archive { get; set; }
        GameArchiveDirectory Parent { get; set; }
        string Name { get; set; }
        string Path { get; set; }
        string NameLower { get; }
        string PathLower { get; }
        string Attributes { get; }
        long Size { get; set; }
    }
    [TC(typeof(EXP))] public interface GameArchiveDirectory : GameArchiveEntry
    {
        List<GameArchiveDirectory> Directories { get; set; }
        List<GameArchiveFileInfo> Files { get; set; }
    }
    [TC(typeof(EXP))] public interface GameArchiveFileInfo : GameArchiveEntry
    {
        bool IsArchive { get; }
    }

}
