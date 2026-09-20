using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CodeX.Games.MP3.RPF4
{
    public static class Rpf4Crypto
    {
        public static byte[] PC_AES_KEY_PLATFORM; // 32, default key
        public static byte[] PC_AES_KEY_DEFAULT; // 32, 'platform-specific'

        public static bool Init(string folder)
        {
            if (PC_AES_KEY_PLATFORM == null || PC_AES_KEY_DEFAULT == null)
            {
                if (FindKeys(folder) == false)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool FindKeys(string folder)
        {
            byte[] exedata = File.ReadAllBytes(folder + "\\MaxPayne3.exe");
            using (var exestr = new MemoryStream(exedata))
            {
                PC_AES_KEY_PLATFORM = SearchUtil.HashSearch(exestr, Rpf4KeyHashes.PC_AES_KEY_PLATFORM_HASH, 0x20, 1048576, 4);
                if (PC_AES_KEY_PLATFORM == null)
                {
                    return false;
                }

                PC_AES_KEY_DEFAULT = SearchUtil.HashSearch(exestr, Rpf4KeyHashes.PC_AES_KEY_DEFAULT_HASH, 0x20, 1048576, 4);
                if (PC_AES_KEY_DEFAULT == null)
                {
                    return false;
                }
            }
            return true;
        }

        public static byte[] DecryptAES(byte[] data, Rpf4Encryption encryption)
        {
            switch (encryption)
            {
                case Rpf4Encryption.AES_DEFAULT:
                    return DecryptAESData(data, PC_AES_KEY_DEFAULT);
                case Rpf4Encryption.AES_PLATFORM:
                    return DecryptAESData(data, PC_AES_KEY_PLATFORM);
            }

            return null;
        }
        public static byte[] DecryptAESData(byte[] data, byte[] key, int rounds = 16)
        {
            var rijndael = Aes.Create();
            rijndael.KeySize = 256;
            rijndael.Key = key;
            rijndael.BlockSize = 128;
            rijndael.Mode = CipherMode.ECB;
            rijndael.Padding = PaddingMode.None;

            var buffer = (byte[])data.Clone();
            var length = data.Length - data.Length % 16;

            // decrypt...
            if (length > 0)
            {
                var decryptor = rijndael.CreateDecryptor();
                for (var roundIndex = 0; roundIndex < rounds; roundIndex++)
                    decryptor.TransformBlock(buffer, 0, length, buffer, 0);
            }

            return buffer;
        }
        public static byte[] EncryptAES(byte[] data, Rpf4Encryption encryption)
        {
            switch (encryption)
            {
                case Rpf4Encryption.AES_DEFAULT:
                    return EncryptAESData(data, PC_AES_KEY_DEFAULT);
                case Rpf4Encryption.AES_PLATFORM:
                    return EncryptAESData(data, PC_AES_KEY_PLATFORM);
            }

            return null;
        }
        public static byte[] EncryptAESData(byte[] data, byte[] key, int rounds = 16)
        {
            var rijndael = Aes.Create();
            rijndael.KeySize = 256;
            rijndael.Key = key;
            rijndael.BlockSize = 128;
            rijndael.Mode = CipherMode.ECB;
            rijndael.Padding = PaddingMode.None;

            var buffer = (byte[])data.Clone();
            var length = data.Length - data.Length % 16;

            // encrypt...
            if (length > 0)
            {
                var encryptor = rijndael.CreateEncryptor();
                for (var roundIndex = 0; roundIndex < rounds; roundIndex++)
                    encryptor.TransformBlock(buffer, 0, length, buffer, 0);
            }

            return buffer;
        }
    }

    public static class Rpf4KeyHashes
    {
        // aes decryption/encryption key...
        public static byte[] PC_AES_KEY_PLATFORM_HASH = new byte[] { 0xB1, 0x79, 0xD4, 0x78, 0xA8, 0x04, 0x1C, 0x50, 0x7F, 0x52, 0x30, 0x57, 0x70, 0x42, 0xB4, 0x9D, 0xC3, 0xDD, 0x12, 0x16 };
        public static byte[] PC_AES_KEY_DEFAULT_HASH = new byte[] { 0xDE, 0xA3, 0x75, 0xEF, 0x1E, 0x6E, 0xF2, 0x22, 0x3A, 0x12, 0x21, 0xC2, 0xC5, 0x75, 0xC4, 0x7B, 0xF1, 0x7E, 0xFA, 0x5E };
    }

}
