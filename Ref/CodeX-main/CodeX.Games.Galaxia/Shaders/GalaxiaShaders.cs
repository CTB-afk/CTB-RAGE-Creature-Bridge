using CodeX.Core.Engine;
using CodeX.Core.Shaders;
using System;
using System.Collections.Generic;

namespace CodeX.Games.Galaxia.Shaders
{
    //TODO: refactor this with CoreShaders class in Shader.cs

    public static class GalaxiaShaders
    {
        private static Dictionary<Type, Shader> ShaderCache = new Dictionary<Type, Shader>();
        private static object CacheSyncRoot = new object();

        private static Setting ShadersFolderSetting = Settings.Register("Galaxia.ShadersFolder", SettingType.String, "", true);

        public static T Get<T>() where T : Shader, new()
        {
            lock (CacheSyncRoot)
            {
                var t = typeof(T);
                if (ShaderCache.TryGetValue(t, out var shader))
                {
                    return (T)shader;
                }
                shader = new T();
                ShaderCache.Add(t, shader);
                return (T)shader;
            }
        }

        public static T GetCode<T>(string name) where T : ShaderCode, new()
        {
            var folder = ShadersFolderSetting.GetString();
            byte[] code = null;
            if (string.IsNullOrEmpty(folder) == false)
            {
                folder = folder.Replace("/", "\\");
                if (!folder.EndsWith("\\")) folder += "\\";
                var path = folder + name + ".cso";
                if (System.IO.File.Exists(path))
                {
                    code = System.IO.File.ReadAllBytes(path);
                }
            }
            if (code == null)
            {
                code = (byte[])GalaxiaShadersResource.ResourceManager.GetObject(name, null);
            }
            if (code != null)
            {
                var r = new T();
                r.Name = name;
                r.Bytecode = code;
                return r;
            }


            CodeX.Core.Engine.Console.Write("GalaxiaShaders", "Couldn't find " + name);

            return null;
        }


    }
}
