using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Text;

namespace CodeX.Core.Engine
{
    public static class Settings
    {
        public static string FileName = "CodeX.Settings.ini";
        public static Dictionary<string, Setting> AllSettings = new Dictionary<string, Setting>();
        public static Dictionary<string, Setting> LoadedValues = new Dictionary<string, Setting>();
        public static object SyncRoot = new object();
        public static bool Loaded = false;

        static Settings()
        {
            Commands.Register("SaveSettings", "", Save);
            Commands.Register("LoadSettings", "", Load);
            Commands.Register("Settings", "", GetAllSettings);
            Commands.Register("Settings.Reset", "", ResetSettings);
        }

        public static Setting Register(string name, SettingType type, object defaultValue, bool requireRestart = false, bool debugOnly = false)
        {
            return Register(name, type, defaultValue, null, requireRestart, debugOnly);
        }
        public static Setting Register(string name, SettingType type, object defaultValue, string info, bool requireRestart = false, bool debugOnly = false, string[] options = null)
        {
            var namel = name.ToLowerInvariant();

            lock (SyncRoot)
            {
                if (AllSettings.TryGetValue(namel, out Setting exsetting))
                {
                    return exsetting;
                }

                var setting = new Setting(name, type, defaultValue, requireRestart, debugOnly, info, options);

                AllSettings[namel] = setting;

                if (LoadedValues.TryGetValue(namel, out var lval))
                {
                    setting.Parse(lval.GetString());
                }

                //Console.Write(name, setting.ToString());

                return setting;
            }
        }


        public static string Save()
        {
            var sb = new StringBuilder();
            lock (SyncRoot)
            {
                foreach (var kvp in AllSettings)
                {
                    var s = kvp.Value;
                    if (s.DebugOnly) continue;
                    sb.AppendFormat("{0} {1}\r\n", s.Name, s.ToString());
                }
                foreach (var kvp in LoadedValues)
                {
                    if (AllSettings.ContainsKey(kvp.Key) == false)
                    {
                        sb.AppendFormat("{0} {1}\r\n", kvp.Value.Name, kvp.Value.GetString());
                    }
                }
            }
            var str = sb.ToString();

            StartupUtil.SaveString(FileName, str);

            return "Saved " + FileName;
        }
        public static string Load()
        {
            if (Loaded) return "Settings loaded.";

            var str = StartupUtil.LoadString(FileName);
            if (string.IsNullOrEmpty(str))
            {
                return "Using default settings.";
            }
            var lsplit = new[] { '\n' };
            var wsplit = new[] { '\t', ' ' };
            var lines = str.Split(lsplit, StringSplitOptions.RemoveEmptyEntries);
            lock (SyncRoot)
            {
                foreach (var line in lines)
                {
                    if (string.IsNullOrEmpty(line)) continue;
                    var idx = line.IndexOf(" ");
                    if ((idx > 0) && (idx < line.Length))
                    {
                        var name = line.Substring(0, idx);
                        var val = line.Substring(idx + 1).Trim();
                        Setting.Set(name, val);
                        LoadedValues[name.ToLowerInvariant()] = new Setting(name, val);
                    }
                }
            }
            Loaded = true;
            return "Loaded " + FileName;
        }

        public static bool ConsoleTrySetOrGet(CodeXCore core, string name, string[] args, bool tryset)
        {
            if (AllSettings.TryGetValue(name?.ToLowerInvariant(), out var setting))
            {
                if (tryset)
                {
                    if (setting.Parse(string.Join(",", args)) == false)
                    {
                        Console.Write(core, setting.Name, "Error: Unable to parse input of type " + setting.Type.ToString());
                    }
                }
                Console.Write(core, setting.Name, setting.ToString());
                if (tryset && setting.RequireRestart)
                {
                    Console.Write(core, setting.Name, "Requires restart for changes to take effect.");
                }
                return true;
            }
            return false;
        }
        public static bool TrySetSetting(string name, string[] args)
        {
            if (AllSettings.TryGetValue(name?.ToLowerInvariant(), out var setting))
            {
                return setting.Parse(string.Join(",", args));
            }
            return false;
        }
        public static string TryGetSetting(string name)
        {
            if (AllSettings.TryGetValue(name?.ToLowerInvariant(), out var setting))
            {
                return setting.ToString();
            }
            return null;
        }


        private static string GetAllSettings()
        {
            var sb = new StringBuilder();
            foreach (var kvp in AllSettings)
            {
                sb.AppendLine();
                sb.AppendFormat(" {0} : {1}", kvp.Value.Name, kvp.Value.ToString());
            }
            return sb.ToString();
        }
        private static string ResetSettings()
        {
            foreach (var kvp in AllSettings)
            {
                kvp.Value.Reset();
            }
            return "All settings reset to default values. Restart for all changes to take effect.";
        }

    }

    public class Setting
    {
        public string Name;
        public string Info;
        public SettingType Type;
        public bool RequireRestart;
        public bool DebugOnly;
        private ulong ULongValue;
        private ulong ULongDefaultValue;
        private string StringValue;
        private string StringDefaultValue;
        private Vector4 VectorValue;
        private Vector4 VectorDefaultValue;
        public string[] DropDownOptions;
        public event EventHandler<Setting> SettingChanged;

        public Setting(string name, string loadedValue)
        {
            //used for storing loaded settings values in a convenient way
            Name = name;
            Type = SettingType.String;
            StringValue = loadedValue;
        }
        public Setting(string name, SettingType type, object defaultValue, bool requireRestart, bool debugOnly, string info, string[] options)
        {
            Name = name;
            Info = info;
            Type = type;
            RequireRestart = requireRestart;
            DebugOnly = debugOnly;
            DropDownOptions = options;
            switch (type)
            {
                case SettingType.Int: ULongValue = ULongDefaultValue = (ulong)(int)defaultValue; break;
                case SettingType.UInt: ULongValue = ULongDefaultValue = (ulong)defaultValue; break;
                case SettingType.Bool: ULongValue = ULongDefaultValue = ((bool)defaultValue) ? 1u : 0u; break;
                case SettingType.Long: ULongValue = ULongDefaultValue = (ulong)(long)defaultValue; break;
                case SettingType.ULong: ULongValue = ULongDefaultValue = (ulong)defaultValue; break;
                case SettingType.Float: VectorValue = VectorDefaultValue = new Vector4((float)defaultValue); break;
                case SettingType.String: StringValue = StringDefaultValue = (string)defaultValue; break;
                case SettingType.Vector2: VectorValue = VectorDefaultValue = new Vector4((Vector2)defaultValue, 0, 0); break;
                case SettingType.Vector3: VectorValue = VectorDefaultValue = new Vector4((Vector3)defaultValue, 0); break;
                case SettingType.Vector4: VectorValue = VectorDefaultValue = (Vector4)defaultValue; break;
            }
        }
        public void Reset()
        {
            ULongValue = ULongDefaultValue;
            StringValue = StringDefaultValue;
            VectorValue = VectorDefaultValue;
            RaiseChangedEvent();
        }
        public bool Parse(string s)
        {
            switch (Type)
            {
                case SettingType.Int: if (int.TryParse(s, out var i)) { Set(i); return true; } return false;
                case SettingType.UInt: if (uint.TryParse(s, out var u)) { Set(u); return true; } return false;
                case SettingType.Bool: if (bool.TryParse(s, out var b)) { Set(b); return true; } return false;
                case SettingType.Long: if (long.TryParse(s, out var l)) { Set(l); return true; } return false;
                case SettingType.ULong: if (ulong.TryParse(s, out var v)) { Set(v); return true; } return false;
                case SettingType.Float: if (FloatUtil.TryParse(s, out var f)) { Set(f); return true; } return false;
                case SettingType.String: Set(s); return true;
                case SettingType.Vector2: Set(FloatUtil.ParseVector2String(s)); return true;
                case SettingType.Vector3: Set(FloatUtil.ParseVector3String(s)); return true;
                case SettingType.Vector4: Set(FloatUtil.ParseVector4String(s)); return true;
                default: return false;
            }
        }
        public void Set(object value)
        {
            switch (Type)
            {
                case SettingType.Int: Set((int)value); break;
                case SettingType.UInt: Set((uint)value); break;
                case SettingType.Bool: Set((bool)value); break;
                case SettingType.Long: Set((long)value); break;
                case SettingType.ULong: Set((ulong)value); break;
                case SettingType.Float: Set((float)value); break;
                case SettingType.String: Set((string)value); break;
                case SettingType.Vector2: Set((Vector2)value); break;
                case SettingType.Vector3: Set((Vector3)value); break;
                case SettingType.Vector4: Set((Vector4)value); break;
            }
        }
        public void Set(int value)
        {
            ULongValue = (ulong)value;
            RaiseChangedEvent();
        }
        public void Set(uint value)
        {
            ULongValue = value;
            RaiseChangedEvent();
        }
        public void Set(bool value)
        {
            ULongValue = (uint)(value ? 1 : 0);
            RaiseChangedEvent();
        }
        public void Set(long value)
        {
            ULongValue = (ulong)value;
            RaiseChangedEvent();
        }
        public void Set(ulong value)
        {
            ULongValue = value;
            RaiseChangedEvent();
        }
        public void Set(float value)
        {
            VectorValue = new Vector4(value);
            RaiseChangedEvent();
        }
        public void Set(string value)
        {
            StringValue = value;
            RaiseChangedEvent();
        }
        public void Set(Vector2 value)
        {
            VectorValue = new Vector4(value, 0, 0);
            RaiseChangedEvent();
        }
        public void Set(Vector3 value)
        {
            VectorValue = new Vector4(value, 0);
            RaiseChangedEvent();
        }
        public void Set(Vector4 value)
        {
            VectorValue = value;
            RaiseChangedEvent();
        }
        public object Get()
        {
            switch (Type)
            {
                case SettingType.Int: return GetInt();
                case SettingType.UInt: return GetUInt();
                case SettingType.Bool: return GetBool();
                case SettingType.Long: return GetLong();
                case SettingType.ULong: return GetULong();
                case SettingType.Float: return GetFloat();
                case SettingType.String: return GetString();
                case SettingType.Vector2: return GetVector2();
                case SettingType.Vector3: return GetVector3();
                case SettingType.Vector4: return GetVector4();
            }
            return null;
        }
        public int GetInt()
        {
            return (int)ULongValue;
        }
        public uint GetUInt()
        {
            return (uint)ULongValue;
        }
        public bool GetBool()
        {
            return ULongValue != 0;
        }
        public long GetLong()
        {
            return (long)ULongValue;
        }
        public ulong GetULong()
        {
            return ULongValue;
        }
        public float GetFloat()
        {
            return VectorValue.X;
        }
        public string GetString()
        {
            return StringValue;
        }
        public Vector2 GetVector2()
        {
            return new Vector2(VectorValue.X, VectorValue.Y);
        }
        public Vector3 GetVector3()
        {
            return VectorValue.XYZ();
        }
        public Vector4 GetVector4()
        {
            return VectorValue;
        }
        public override string ToString()
        {
            switch (Type)
            {
                case SettingType.Int: return GetInt().ToString();
                case SettingType.UInt: return GetUInt().ToString();
                case SettingType.Bool: return GetBool().ToString();
                case SettingType.Long: return GetLong().ToString();
                case SettingType.ULong: return GetULong().ToString();
                case SettingType.Float: return FloatUtil.ToString(GetFloat());
                case SettingType.String: return GetString().ToString();
                case SettingType.Vector2: return FloatUtil.GetVector2String(GetVector2());
                case SettingType.Vector3: return FloatUtil.GetVector3String(GetVector3());
                case SettingType.Vector4: return FloatUtil.GetVector4String(GetVector4());
            }
            return base.ToString();
        }
        private void RaiseChangedEvent()
        {
            if (SettingChanged != null)
            {
                SettingChanged(this, this);
            }
        }


        public static string Get(string name)
        {
            if (Settings.AllSettings.TryGetValue(name?.ToLowerInvariant(), out var setting))
            {
                return setting.ToString();
            }
            return null;
        }
        public static void Set(string name, string value)
        {
            if (Settings.AllSettings.TryGetValue(name?.ToLowerInvariant(), out var setting))
            {
                setting.Parse(value);
            }
        }


    }

    public enum SettingType
    {
        Int,
        UInt,
        Bool,
        Long,
        ULong,
        Float,
        String,
        Vector2,
        Vector3,
        Vector4,
    }


}
