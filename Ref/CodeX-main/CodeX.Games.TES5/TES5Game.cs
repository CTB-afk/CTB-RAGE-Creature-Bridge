using CodeX.Core.Engine;
using CodeX.Games.TES5.BSA5;
using System;
using System.IO;

namespace CodeX.Games.TES5
{
    public class TES5Game : Game
    {
        public override string Name => "The Elder Scrolls V: Skyrim Special Edition";
        public override string ShortName => "TES5";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "TES5\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Library;
        public override string HashAlgorithm => "Bethesda";

        public static Setting GameFolderSetting = Settings.Register("TES5.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Skyrim Special Edition");
        public static Setting GameEnabledSetting = Settings.Register("TES5.Enabled", SettingType.Bool, true);


        public static readonly float MetersPerUnit = 0.01428f;//[SKYRIM]: A game unit is 1.428 cm or 0.5625"




        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\SkyrimSE.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            //TODO: add more search sources

            source = null; return false;//TODO
        }



        public override FileManager CreateFileManager()
        {
            return new Bsa5FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new TES5Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { TES5Map.StartPositionSetting, TES5Map.WorldSpaceSetting };
        }

    }
}
