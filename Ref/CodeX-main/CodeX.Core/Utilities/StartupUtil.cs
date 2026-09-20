using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public class StartupUtil
    {

        public static string GetFolder()
        {
            var path = Assembly.GetExecutingAssembly().Location;
            var dir = Path.GetDirectoryName(path);
            return dir;
        }
        public static string GetFilePath(string name)
        {
            var path = Assembly.GetExecutingAssembly().Location;
            var dir = Path.GetDirectoryName(path);
            var file = Path.Combine(dir, name);
            return file;
        }

        public static void SaveData(string name, byte[] data)
        {
            var file = GetFilePath(name);
            File.WriteAllBytes(file, data);
        }
        public static void SaveString(string name, string text)
        {
            var file = GetFilePath(name);
            File.WriteAllText(file, text);
        }
        public static void SaveLines(string name, string[] lines)
        {
            var file = GetFilePath(name);
            File.WriteAllLines(file, lines);
        }

        public static byte[] LoadData(string name)
        {
            var file = GetFilePath(name);
            if (File.Exists(file))
            {
                return File.ReadAllBytes(file);
            }
            return null;
        }
        public static string LoadString(string name)
        {
            var file = GetFilePath(name);
            if (File.Exists(file))
            {
                return File.ReadAllText(file);
            }
            return null;
        }
        public static string[] LoadLines(string name)
        {
            var file = GetFilePath(name);
            if (File.Exists(file))
            {
                return File.ReadAllLines(file);
            }
            return null;
        }

    }
}
