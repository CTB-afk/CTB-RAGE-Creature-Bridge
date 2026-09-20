using CodeX.Core.Engine;
using CodeX.Games.GTA4.IMG3;
using System;
using System.IO;

namespace CodeX.Games.GTA4
{
    public class GTA4Game : Game
    {
        public override string Name => "Grand Theft Auto IV";
        public override string ShortName => "GTAIV";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "GTA4\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Library;
        public override string HashAlgorithm => "Jenkins";

        public static Setting GameFolderSetting = Settings.Register("GTA4.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Grand Theft Auto IV\\GTAIV");
        public static Setting GameEnabledSetting = Settings.Register("GTA4.Enabled", SettingType.Bool, true);

        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\gtaiv.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            source = null; return false;//TODO
        }

        public override FileManager CreateFileManager()
        {
            return new Img3FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new GTA4Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { GTA4Map.StartPositionSetting, Img3DataFileMgr.LevelSetting };
        }

    }
}
