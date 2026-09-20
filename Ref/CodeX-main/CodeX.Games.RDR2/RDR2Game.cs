using CodeX.Core.Engine;
using CodeX.Games.RDR2.RPF8;
using System;
using System.IO;

namespace CodeX.Games.RDR2
{
    public class RDR2Game : Game
    {
        public override string Name => "Red Dead Redemption 2";
        public override string ShortName => "RDR2";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "RDR2\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Cowboy;
        public override string HashAlgorithm => "Jenkins";

        public static Setting GameFolderSetting = Settings.Register("RDR2.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Red Dead Redemption 2");
        public static Setting GameEnabledSetting = Settings.Register("RDR2.Enabled", SettingType.Bool, true);

        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\rdr2.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            source = null; return false;//TODO
        }

        public override FileManager CreateFileManager()
        {
            return new Rpf8FileManager(this);
        }
        public override PrefabManager CreatePrefabManager()
        {
            return new RDR2Prefabs(this);
        }
        public override Level GetMapLevel()
        {
            return new RDR2Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { RDR2Map.EnabledSetting, RDR2Map.StartPositionSetting };
        }

    }
}
