using CodeX.Core.Engine;
using CodeX.Games.FO4.BA2;
using System;
using System.IO;

namespace CodeX.Games.FO4
{
    public class FO4Game : Game
    {
        public override string Name => "Fallout 4";
        public override string ShortName => "Fallout 4";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "FO4\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.AudioPlayback;
        public override string HashAlgorithm => "Bethesda";

        public static Setting GameFolderSetting = Settings.Register("FO4.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Fallout 4");
        public static Setting GameEnabledSetting = Settings.Register("FO4.Enabled", SettingType.Bool, true);


        public static readonly float MetersPerUnit = 0.0142875f; // 1 yard in meters / 64




        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\Fallout4.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            //TODO: add more search sources

            source = null; return false;//TODO
        }



        public override FileManager CreateFileManager()
        {
            return new Ba2FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new FO4Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { FO4Map.StartPositionSetting, FO4Map.WorldSpaceSetting };
        }

    }
}
