using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TC = System.ComponentModel.TypeConverterAttribute;
using EXP = System.ComponentModel.ExpandableObjectConverter;
using CodeX.Core.Engine;

namespace CodeX.Core.Utilities
{

    [TC(typeof(EXP))] public struct JenkHash : IEquatable<JenkHash>
    {
        public uint Hash;

        public string Hex
        {
            get
            {
                return Hash.ToString("X").PadLeft(8, '0');
            }
        }
        public string Dec
        {
            get
            {
                return Hash.ToString();
            }
        }
        public string Str
        {
            get
            {
                return ToString();
            }
        }

        public JenkHash(uint h) { Hash = h; }
        public JenkHash(string str) { Hash = GenHash(str); }

        public override string ToString()
        {
            if (Hash == 0) return "";
            var str = JenkIndex.TryGetString(Hash);
            if (!string.IsNullOrEmpty(str)) return str;
            return JenkIndex.GenerateCollision(this);
            //return "0x" + Hex;
        }

        public static implicit operator uint(JenkHash h)
        {
            return h.Hash;  //implicit conversion
        }

        public static implicit operator JenkHash(uint v)
        {
            return new JenkHash(v);
        }

        public static implicit operator JenkHash(string s)
        {
            return new JenkHash(s);
        }


        public static uint GenHash(string text)
        {
            if (text == null) return 0;
            uint h = 0;
            for (int i = 0; i < text.Length; i++)
            {
                h += (byte)text[i];
                h += (h << 10);
                h ^= (h >> 6);
            }
            h += (h << 3);
            h ^= (h >> 11);
            h += (h << 15);

            return h;
        }

        public static uint GenHash(byte[] data)
        {
            uint h = 0;
            for (uint i = 0; i < data.Length; i++)
            {
                h += data[i];
                h += (h << 10);
                h ^= (h >> 6);
            }
            h += (h << 3);
            h ^= (h >> 11);
            h += (h << 15);
            return h;
        }



        public bool Equals(JenkHash other)
        {
            return Hash == other.Hash;
        }
        public override bool Equals(object obj)
        {
            if (obj is JenkHash h)
            {
                return Hash == h;
            }
            return false;
        }
        public override int GetHashCode()
        {
            return (int)Hash;
        }

    }


    public static class JenkIndex
    { 
        public static Dictionary<string, Dictionary<uint, string>> Index = new Dictionary<string, Dictionary<uint, string>>();
        private static object SyncRoot = new object();

        public static Setting LowerCaseCollisionsSetting = Settings.Register("Hashing.Jenkins.LowerCaseCollisions", SettingType.Bool, false, true);


        public static Dictionary<uint, string> EnsureIndex(string category)
        {
            lock (SyncRoot)
            {
                Dictionary<uint, string> dic;
                if (!Index.TryGetValue(category, out dic))
                {
                    dic = new Dictionary<uint, string>();
                    Index[category] = dic;
                }
                return dic;
            }
        }
        public static bool Ensure(string str, string category = "")
        {
            var dic = EnsureIndex(category);

            uint hash = JenkHash.GenHash(str);
            if (hash == 0) return true;

            lock (SyncRoot)
            {
                if (!dic.ContainsKey(hash))
                {
                    dic.Add(hash, str);
                    return false;
                }
            }

            return true;
        }

        public static string TryGetString(uint hash, string category = "")
        {
            lock (SyncRoot)
            {
                if (string.IsNullOrEmpty(category))
                {
                    foreach (var kvp in Index)
                    {
                        var dic = kvp.Value;
                        if (dic.TryGetValue(hash, out var res))
                        {
                            return res;
                        }
                    }
                }
                else
                {
                    if (Index.TryGetValue(category, out var dic))
                    {
                        if (dic.TryGetValue(hash, out var res))
                        {
                            return res;
                        }
                    }
                }
            }
            return string.Empty;
        }
        public static string TryGetStringNoCollision(uint hash)
        {
            lock (SyncRoot)
            {
                foreach (var kvp in Index)
                {
                    if (kvp.Key == "Collisions") continue;
                    var dic = kvp.Value;
                    if (dic.TryGetValue(hash, out var res))
                    {
                        return res;
                    }
                }
            }
            return string.Empty;
        }


        public static void LoadStringsFile(string game)
        {
            var lines = StartupUtil.LoadLines("CodeX.Games." + game + ".strings.txt");
            if (lines != null)
            {
                var dic = EnsureIndex(game);
                lock (SyncRoot)
                {
                    foreach (var line in lines)
                    {
                        var parts = line.Split('=');
                        if (parts.Length > 0)
                        {
                            var str = parts[0].Trim();
                            if (!string.IsNullOrEmpty(str))
                            {
                                if (!str.StartsWith("//"))
                                {
                                    uint hash = JenkHash.GenHash(str);
                                    dic[hash] = str;
                                }
                            }
                            if (parts.Length > 1)
                            { }
                        }
                    }
                }
            }
        }



        public static string GenerateCollision(JenkHash hash, bool forceLower = false)
        {
            bool lowercase = LowerCaseCollisionsSetting.GetBool() || forceLower;

            var hex = "0x" + hash.Hex;
            var hexs = "_" + hex;
            //var hexp = hex + "_";

            if (lowercase)
            {
                hexs = hexs.ToLowerInvariant();
            }

            //uint p = 0;//get initial hash starting value for the prefix part //TODO: make prefix perform better so it can be used?
            //for (int n = 0; n < hexp.Length; n++)
            //{
            //    p += (byte)hexp[n];
            //    p += (p << 10);
            //    p ^= (p >> 6);
            //}


            var h = hash.Hash; //step the hash function back to the point of the last char in the input string
            h *= 0x3FFF8001; // inverse of h += h << 15;
            h ^= (h >> 11) ^ (h >> 22);
            h *= 0x38E38E39; // inverse of h += h << 3;

            var i = hexs.Length;
            while (i > 0) //reverse the function back given our chosen suffix
            {
                h ^= (h >> 6) ^ (h >> 12) ^ (h >> 18) ^ (h >> 24) ^ (h >> 30);
                h *= 0xC00FFC01;  // inverse of h += h << 10;
                h -= (byte)hexs[--i];
            }

            
            var buf = lowercase ? 
                new byte[] { 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61 } : 
                new byte[] { 0x41, 0x41, 0x41, 0x41, 0x41, 0x41, 0x41 };
            var found = lowercase ? FindHashPreImageLower(h, buf, 7) : FindHashPreImage(h, buf, 6);
            var str = Encoding.ASCII.GetString(buf) + hexs;
            var test = JenkHash.GenHash(str);
            if (found && (test == hash))
            {
                Ensure(str, "Collisions");
                return str;
            }

            return "HASH_ERROR_" + hex;
        }


        private static bool FindHashPreImage(uint hash, byte[] buf, int depth)
        {
            // first invert the hash mixing step
            hash ^= (hash >> 6) ^ (hash >> 12) ^ (hash >> 18) ^ (hash >> 24) ^ (hash >> 30);
            hash *= 0xC00FFC01;  // inverse of hash += hash << 10;

            // for the lowest three levels, abort early if no solution is possible
            const uint CHAR_A = 0x41;//the lowest allowed byte value
            const uint CHAR_Z = 0x5A;//(don't allow chars between Z and a)
            const uint CHAR_a = 0x61;//(don't allow chars between Z and a)
            const uint CHAR_z = 0x7A;//the highest allowed byte value
            //var thash = hash - pre;//when searching given a prefix, need to disable the case 1 and 2 performance improvements
            switch (depth)
            {
                case 0:
                    if (hash < CHAR_A || hash > CHAR_z) return false;
                    if (hash > CHAR_Z && hash < CHAR_a) return false;
                    buf[0] = (byte)hash;
                    return true;
                case 1:
                    if (hash > CHAR_z * 1043) return false;
                    break;
                case 2:
                    if (hash > CHAR_z * 1084746) return false;
                    break;
            }

            // otherwise try all possible values for this byte
            const string allchars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            for (int i = 0; i < allchars.Length; i++)
            {
                byte ch = (byte)allchars[i];
                bool found = FindHashPreImage(hash - ch, buf, depth - 1);
                if (found) 
                { 
                    buf[depth] = ch; 
                    return true; 
                }
            }
            return false;
        }
        private static bool FindHashPreImageLower(uint hash, byte[] buf, int depth)
        {
            // first invert the hash mixing step
            hash ^= (hash >> 6) ^ (hash >> 12) ^ (hash >> 18) ^ (hash >> 24) ^ (hash >> 30);
            hash *= 0xC00FFC01;  // inverse of hash += hash << 10;

            // for the lowest three levels, abort early if no solution is possible
            const uint CHAR_a = 0x61;//the lowest allowed byte value
            const uint CHAR_z = 0x7A;//the highest allowed byte value
            //var thash = hash - pre;//when searching given a prefix, need to disable the case 1 and 2 performance improvements
            switch (depth)
            {
                case 0:
                    if (hash < CHAR_a || hash > CHAR_z) return false;
                    buf[0] = (byte)hash;
                    return true;
                case 1:
                    if (hash > CHAR_z * 1043) return false;
                    break;
                case 2:
                    if (hash > CHAR_z * 1084746) return false;
                    break;
            }

            // otherwise try all possible values for this byte
            const string allchars = "abcdefghijklmnopqrstuvwxyz";
            for (int i = 0; i < allchars.Length; i++)
            {
                byte ch = (byte)allchars[i];
                bool found = FindHashPreImageLower(hash - ch, buf, depth - 1);
                if (found)
                {
                    buf[depth] = ch;
                    return true;
                }
            }
            return false;
        }



    }



    [TC(typeof(EXP))] public struct FnvHash : IEquatable<FnvHash>
    {
        public ulong Hash;

        public string Hex
        {
            get
            {
                return Hash.ToString("X").PadLeft(16, '0');
            }
        }
        public string Dec
        {
            get
            {
                return Hash.ToString();
            }
        }
        public string Str
        {
            get
            {
                return ToString();
            }
        }

        public FnvHash(ulong h) { Hash = h; }
        public FnvHash(string str) { Hash = GenHash(str); }

        public override string ToString()
        {
            if (Hash == 0) return "";
            if (Hash == FnvHashInitial) return "";
            var str = FnvIndex.TryGetString(Hash);
            if (!string.IsNullOrEmpty(str)) return str;
            //return FnvIndex.GenerateCollision(this);
            return "0x" + Hex;
        }

        public static implicit operator ulong(FnvHash h)
        {
            return h.Hash;  //implicit conversion
        }

        public static implicit operator FnvHash(ulong v)
        {
            return new FnvHash(v);
        }


        private static readonly ulong FnvHashInitial = 0xCBF29CE484222325;
        private static readonly ulong FnvHashPrime = 0x00000100000001B3;

        public static ulong GenHash(string text) //WARNING: ASCII only!
        {
            if (text == null) return FnvHashInitial;
            ulong h = FnvHashInitial;
            for (int i = 0; i < text.Length; i++)
            {
                h = (h ^ (ulong)text[i]) * FnvHashPrime;
            }
            return h;
        }

        public static ulong GenHash(byte[] data)
        {
            if (data == null) return FnvHashInitial;
            ulong h = FnvHashInitial;
            for (int i = 0; i < data.Length; i++)
            {
                h = (h ^ (ulong)data[i]) * FnvHashPrime;
            }
            return h;
        }



        public bool Equals(FnvHash other)
        {
            return Hash == other.Hash;
        }
        public override bool Equals(object obj)
        {
            if (obj is FnvHash h)
            {
                return Hash == h;
            }
            return false;
        }
        public override int GetHashCode()
        {
            return (int)Hash;//this isn't ideal
        }

    }


    public static class FnvIndex
    {
        public static Dictionary<string, Dictionary<ulong, string>> Index = new Dictionary<string, Dictionary<ulong, string>>();
        private static object SyncRoot = new object();

        public static Dictionary<ulong, string> EnsureIndex(string category)
        {
            lock (SyncRoot)
            {
                Dictionary<ulong, string> dic;
                if (!Index.TryGetValue(category, out dic))
                {
                    dic = new Dictionary<ulong, string>();
                    Index[category] = dic;
                }
                return dic;
            }
        }
        public static bool Ensure(string str, string category = "")
        {
            var dic = EnsureIndex(category);

            ulong hash = FnvHash.GenHash(str);
            if (hash == 0) return true;

            lock (SyncRoot)
            {
                if (!dic.ContainsKey(hash))
                {
                    dic.Add(hash, str);
                    return false;
                }
            }

            return true;
        }

        public static string TryGetString(ulong hash, string category = "")
        {
            lock (SyncRoot)
            {
                if (string.IsNullOrEmpty(category))
                {
                    foreach (var kvp in Index)
                    {
                        var dic = kvp.Value;
                        if (dic.TryGetValue(hash, out var res))
                        {
                            return res;
                        }
                    }
                }
                else
                {
                    if (Index.TryGetValue(category, out var dic))
                    {
                        if (dic.TryGetValue(hash, out var res))
                        {
                            return res;
                        }
                    }
                }
            }
            return string.Empty;
        }


        public static void LoadStringsFile(string game)
        {
            var lines = StartupUtil.LoadLines("CodeX.Games." + game + ".strings.txt");
            if (lines != null)
            {
                var dic = EnsureIndex(game);
                lock (SyncRoot)
                {
                    foreach (var line in lines)
                    {
                        var parts = line.Split('=');
                        if (parts.Length > 0)
                        {
                            var str = parts[0].Trim();
                            if (!string.IsNullOrEmpty(str))
                            {
                                if (!str.StartsWith("//"))
                                {
                                    ulong hash = FnvHash.GenHash(str);
                                    dic[hash] = str;
                                }
                            }
                            if (parts.Length > 1)
                            { }
                        }
                    }
                }
            }
        }




    }



    [TC(typeof(EXP))] public struct BsaHash
    {
        public ulong Hash;

        public string Hex
        {
            get
            {
                return Hash.ToString("X").PadLeft(16, '0');
            }
        }

        public BsaHash(ulong h) { Hash = h; }
        public BsaHash(string path) { Hash = GenHash(path); }

        public override string ToString()
        {
            if (Hash == 0) return "";
            //var str = BsaHashIndex.TryGetString(Hash);
            //if (!string.IsNullOrEmpty(str)) return str;
            //return BsaHashIndex.GenerateCollision(this);
            return "0x" + Hex;
        }

        public static implicit operator ulong(BsaHash h)
        {
            return h.Hash;  //implicit conversion
        }

        public static implicit operator BsaHash(ulong v)
        {
            return new BsaHash(v);
        }


        public static ulong GenHash(string path)
        {
            //from https://en.uesp.net/wiki/Oblivion_Mod:Hash_Calculation
            if (path == null) return 0;
            path = path.Replace('/', '\\');
            return GenHash(Path.ChangeExtension(path, null), Path.GetExtension(path));
        }
        public static ulong GenHash(string name, string ext)
        {
            name = name.ToLowerInvariant();
            ext = ext.ToLowerInvariant();
            var hashBytes = new byte[]
            {
                (byte)(name.Length == 0 ? '\0' : name[name.Length - 1]),
                (byte)(name.Length < 3 ? '\0' : name[name.Length - 2]),
                (byte)name.Length,
                (byte)(name.Length == 0 ? '\0' : name[0])
            };
            var hash1 = BitConverter.ToUInt32(hashBytes, 0);
            switch (ext)
            {
                case ".kf":
                    hash1 |= 0x80;
                    break;
                case ".nif":
                    hash1 |= 0x8000;
                    break;
                case ".dds":
                    hash1 |= 0x8080;
                    break;
                case ".wav":
                    hash1 |= 0x80000000;
                    break;
            }

            uint hash2 = 0;
            for (var i = 1; i < name.Length - 2; i++)
            {
                hash2 = hash2 * 0x1003f + (byte)name[i];
            }

            uint hash3 = 0;
            for (var i = 0; i < ext.Length; i++)
            {
                hash3 = hash3 * 0x1003f + (byte)ext[i];
            }

            return (((ulong)(hash2 + hash3)) << 32) + hash1;
        }

        public override bool Equals(object obj)
        {
            if (obj is BsaHash h)
            {
                return Hash == h;
            }
            return false;
        }
        public override int GetHashCode()
        {
            return (int)Hash + ((int)(Hash >> 32));//is this ok?
        }

    }



}
