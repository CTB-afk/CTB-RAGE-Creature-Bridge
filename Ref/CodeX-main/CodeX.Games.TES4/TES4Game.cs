using CodeX.Core.Engine;
using CodeX.Games.TES4.BSA3;
using System;
using System.IO;

namespace CodeX.Games.TES4
{
    public class TES4Game : Game
    {
        public override string Name => "The Elder Scrolls IV: Oblivion";
        public override string ShortName => "TES4";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "TES4\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Library;
        public override string HashAlgorithm => "Bethesda";

        public static Setting GameFolderSetting = Settings.Register("TES4.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Oblivion");
        public static Setting GameEnabledSetting = Settings.Register("TES4.Enabled", SettingType.Bool, true);


        public static readonly float MetersPerUnit = 0.01428f;//[SKYRIM]: A game unit is 1.428 cm or 0.5625"




        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\Oblivion.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            //TODO: add more search sources

            source = null; return false;//TODO
        }



        public override FileManager CreateFileManager()
        {
            return new Bsa3FileManager(this);
        }

        public override Level GetMapLevel()
        {
            return new TES4Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { TES4Map.StartPositionSetting, TES4Map.WorldSpaceSetting };
        }

    }
}
