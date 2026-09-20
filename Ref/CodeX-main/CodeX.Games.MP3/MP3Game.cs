using CodeX.Core.Engine;
using CodeX.Games.MP3.RPF4;
using System;
using System.IO;

namespace CodeX.Games.MP3
{
    public class MP3Game : Game
    {
        public override string Name => "Max Payne 3";
        public override string ShortName => "MP3";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "MP3\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Collisions;
        public override string HashAlgorithm => "Jenkins";

        public static Setting GameFolderSetting = Settings.Register("MP3.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Max Payne 3\\Max Payne 3");
        public static Setting GameEnabledSetting = Settings.Register("MP3.Enabled", SettingType.Bool, true);

        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\MaxPayne3.exe");
        }

        public override bool AutoDetectGameFolder(out string source)
        {
            //Could also be "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Max Payne 3 Complete Edition"
            source = null;
            return false;
        }

        public override FileManager CreateFileManager()
        {
            return new Rpf4FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new MP3Map(this);
        }

        public override Setting[] GetMapSettings()
        {
            return new[] { MP3Map.StartPositionSetting, Rpf4DataFileMgr.LevelSetting };
        }
    }
}
