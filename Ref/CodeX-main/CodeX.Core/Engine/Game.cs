using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace CodeX.Core.Engine
{
    public abstract class Game
    {
        //main base class for game modules
        
        public FileManager FileManager;
        public PrefabManager PrefabManager;
        
        public abstract string Name { get; }
        public abstract string ShortName { get; }
        public virtual string GameFolder { get; set; }
        public virtual string GamePathPrefix { get => null; }
        public virtual bool GameFolderOk { get => CheckGameFolder(GameFolder); }
        public virtual bool RequiresGameFolder { get => false; }
        public virtual bool Enabled { get; set; } = true;
        public virtual bool EnableMapView { get => false; }
        public virtual FileTypeIcon Icon { get => FileTypeIcon.Hotdog; }
        public virtual string HashAlgorithm { get => "None"; }

        public virtual bool CheckGameFolder(string folder)
        {
            return RequiresGameFolder ? Directory.Exists(folder) : true;
        }
        public virtual bool AutoDetectGameFolder(out string source)
        {
            source = null;
            return false;
        }

        public virtual FileManager CreateFileManager()
        {
            return null;
        }
        public virtual FileManager GetFileManager(bool initOnCreate = true)
        {
            if (FileManager == null)
            {
                FileManager = CreateFileManager();
                if (initOnCreate && (FileManager != null))
                {
                    if (FileManager.Init() == false)
                    {
                        //FileManager = null;
                        return null;
                    }
                    FileManager.Clear();
                    FileManager.InitArchives();
                }
            }
            return FileManager;
        }
        public virtual PrefabManager CreatePrefabManager()
        {
            return null;
        }
        public virtual PrefabManager GetPrefabManager(bool initOnCreate = true)
        {
            if (PrefabManager == null)
            {
                PrefabManager = CreatePrefabManager();
                if (initOnCreate && (PrefabManager != null))
                {
                    if (PrefabManager.Init() == false)
                    {
                        //PrefabManager = null;
                        return null;
                    }
                }
            }
            return PrefabManager;
        }

        public virtual Scene GetScene(SceneManager sceneMan)
        {
            var map = GetMapLevel();
            var scene = Scenes.CreateEarthScene(sceneMan, null, map);
            var entity = scene.Camera.FollowEntity;
            entity.Position = map?.DefaultSpawnPoint ?? Vector3.Zero;
            scene.Game = this;
            return scene;
        }
        public virtual Level GetMapLevel()
        {
            return null;
        }
        public virtual Setting[] GetMapSettings()
        {
            return null;
        }

        public override string ToString()
        {
            return Name ?? base.ToString();
        }
    }
}
