﻿using CodeX.Core.Engine;
using CodeX.Games.FO3.BSA3;
using System;
using System.IO;

namespace CodeX.Games.FO3
{
    public class FO3Game : Game
    {
        public override string Name => "Fallout 3";
        public override string ShortName => "FO3";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "FO3\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => false;//TODO: fix FO3Map
        public override FileTypeIcon Icon => FileTypeIcon.Library;
        public override string HashAlgorithm => "Bethesda";

        public static Setting GameFolderSetting = Settings.Register("FO3.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Fallout 3 goty");
        public static Setting GameEnabledSetting = Settings.Register("FO3.Enabled", SettingType.Bool, true);


        public static readonly float MetersPerUnit = 0.0142875f; // 1 yard in meters / 64




        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\Fallout3.exe");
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
            return new FO3Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { FO3Map.StartPositionSetting, FO3Map.WorldSpaceSetting };
        }

    }
}
