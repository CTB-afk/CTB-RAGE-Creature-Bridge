using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CodeX.Games.GTA4.IMG3
{
    public class Img3Crypto
    {
        public static byte[] PC_AES_KEY; // 32        // aes decryption/encryption key...
        public static Aes AesAlg;

        public static bool Init(string folder)
        {
            if (PC_AES_KEY == null)
            {
                if (FindKey(folder) == false)
                {
                    return false;
                }
            }

            AesAlg = Aes.Create();
            AesAlg.BlockSize = 128;
            AesAlg.KeySize = 256;
            AesAlg.Mode = CipherMode.ECB;
            AesAlg.Key = PC_AES_KEY;
            AesAlg.IV = new byte[16];
            AesAlg.Padding = PaddingMode.None;

            return true;
        }

        private static bool FindKey(string folder)
        {
            byte[] exedata = File.ReadAllBytes(folder + "\\gtaiv.exe");
            using (var exestr = new MemoryStream(exedata))
            {
                PC_AES_KEY = SearchUtil.HashSearch(exestr, Img3KeyHashes.PC_AES_KEY_HASH, 0x20, 1048576, 4);
                if (PC_AES_KEY == null)
                {
                    return false;
                }
            }
            return true;
        }

        public static byte[] DecryptAESData(byte[] dataIn)
        {
            byte[] data = new byte[dataIn.Length];
            dataIn.CopyTo(data, 0);

            ICryptoTransform transform = AesAlg.CreateDecryptor();

            int dataLen = data.Length & ~0x0F;

            if (dataLen > 0)
            {
                for (int i = 0; i < 16; i++)
                {
                    transform.TransformBlock(data, 0, dataLen, data, 0);
                }
            }

            return data;
        }

    }

    public static class Img3KeyHashes
    {
        public static uint[] PC_AES_KEY_HASH_OFFSETS = new uint[] { 0xA94204, 0xB607C4, 0xB56BC4, 0xB75C9C, 0xB7AEF4, 0xBE1370, 0xBE6540, 0xBE7540, 0xC95FD8, 0xC5B33C, 0xB5B65C, 0xB569F4, 0xB7AEFC, 0xB8813C, 0xB8C38C, 0xBE6510, 0xC5B73C };
        public static byte[] PC_AES_KEY_HASH = new byte[] { 0xDE, 0xA3, 0x75, 0xEF, 0x1E, 0x6E, 0xF2, 0x22, 0x3A, 0x12, 0x21, 0xC2, 0xC5, 0x75, 0xC4, 0x7B, 0xF1, 0x7E, 0xFA, 0x5E };
    }

}
