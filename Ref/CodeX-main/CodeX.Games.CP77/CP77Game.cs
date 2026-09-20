using System;
using System.IO;
using CodeX.Core.Engine;
using CodeX.Games.CP77.RED4;

namespace CodeX.Games.CP77
{
    public class CP77Game : Game
    {
        public override string Name => "Cyberpunk 2077";
        public override string ShortName => "CP77";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "CP77\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Hotdog;
        public override string HashAlgorithm => "FowlerNollVo";

        public static Setting GameFolderSetting = Settings.Register("CP77.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Cyberpunk 2077");
        public static Setting GameEnabledSetting = Settings.Register("CP77.Enabled", SettingType.Bool, true);

        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\bin\\x64\\Cyberpunk2077.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            source = null; return false;//TODO
        }

        public override FileManager CreateFileManager()
        {
            return new RED4FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new CP77Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { CP77Map.StartPositionSetting };
        }

    }
}
