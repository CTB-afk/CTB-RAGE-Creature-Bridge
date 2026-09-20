using CodeX.Core.Engine;
using CodeX.Games.GTA5.RPF7;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeX.Games.GTA5
{
    public class GTA5Game : Game
    {
        public override string Name => "Grand Theft Auto V";
        public override string ShortName => "GTAV";
        public override string GameFolder { get => GameFolderSetting.GetString(); set => GameFolderSetting.Set(value); }
        public override string GamePathPrefix => "GTA5\\";
        public override bool RequiresGameFolder => true;
        public override bool Enabled { get => GameEnabledSetting.GetBool(); set => GameEnabledSetting.Set(value); }
        public override bool EnableMapView => true;
        public override FileTypeIcon Icon => FileTypeIcon.Hotdog;
        public override string HashAlgorithm => "Jenkins";

        public static Setting GameFolderSetting = Settings.Register("GTA5.GameFolder", SettingType.String, "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Grand Theft Auto V");
        public static Setting GameEnabledSetting = Settings.Register("GTA5.Enabled", SettingType.Bool, true);

        public override bool CheckGameFolder(string folder)
        {
            return Directory.Exists(folder) && File.Exists(folder + "\\gta5.exe");
        }
        public override bool AutoDetectGameFolder(out string source)
        {
            if (AutoDetectFolder(out Dictionary<string, string> matches))
            {
                var match = matches.First();
                source = match.Key;
                GameFolder = match.Value.Trim().TrimEnd('/', '\\', ' ');
                return true;
            }
            source = null;
            return false;
        }

        public override FileManager CreateFileManager()
        {
            return new Rpf7FileManager(this);
        }
        public override PrefabManager CreatePrefabManager()
        {
            return new GTA5Prefabs(this);
        }
        public override Level GetMapLevel()
        {
            return new GTA5Map(this);
        }
        public override Setting[] GetMapSettings()
        {
            return new[] { GTA5Map.EnabledSetting, GTA5Map.StartPositionSetting, Rpf7DataFileMgr.DlcSetting, Rpf7DataFileMgr.MapSetting };
        }




        private bool AutoDetectFolder(out Dictionary<string, string> matches)
        {
            matches = new Dictionary<string, string>();

            if (CheckGameFolder(GameFolder))
            {
                matches.Add("Current CodeX Folder", GameFolder);
            }

            RegistryKey baseKey32 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            string steamPathValue = baseKey32.OpenSubKey(@"Software\Rockstar Games\GTAV")?.GetValue("InstallFolderSteam") as string;
            string retailPathValue = baseKey32.OpenSubKey(@"Software\Rockstar Games\Grand Theft Auto V")?.GetValue("InstallFolder") as string;
            string oivPathValue = Registry.CurrentUser.OpenSubKey(@"Software\NewTechnologyStudio\OpenIV.exe\BrowseForFolder")?.GetValue("game_path_Five_pc") as string;

            if (steamPathValue?.EndsWith("\\GTAV") == true)
            {
                steamPathValue = steamPathValue.Substring(0, steamPathValue.LastIndexOf("\\GTAV"));
            }

            if (CheckGameFolder(steamPathValue))
            {
                matches.Add("Steam", steamPathValue);
            }

            if (CheckGameFolder(retailPathValue))
            {
                matches.Add("Retail", retailPathValue);
            }

            if (CheckGameFolder(oivPathValue))
            {
                matches.Add("OpenIV", oivPathValue);
            }

            return matches.Count > 0;
        }

    }
}
