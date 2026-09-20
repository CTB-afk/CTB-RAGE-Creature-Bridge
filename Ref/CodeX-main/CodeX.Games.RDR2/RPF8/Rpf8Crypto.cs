using CodeX.Core.Engine;
using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace CodeX.Games.RDR2.RPF8
{
    public static class Rpf8Crypto
    {
        public static byte[] PC_AES_KEY; // 32        // aes decryption/encryption key...

        private static Rpf8CipherIV CipherIV;
        private static Rpf8CipherKeys[] CipherKeys { get; set; }
        private static Rpf8CipherContext CipherContext { get; set; }


        public static bool Init(string folder)
        {
            if (PC_AES_KEY == null)
            {
                if (FindKeys(folder) == false)
                {
                    return false;
                }
            }
            return LoadKeys();
        }

        private static bool FindKeys(string folder)
        {
            byte[] exedata = File.ReadAllBytes(folder + "\\rdr2.exe");
            using (var exestr = new MemoryStream(exedata))
            {
                PC_AES_KEY = SearchUtil.HashSearch(exestr, Rpf8KeyHashes.PC_AES_KEY_HASH, 0x20, 1048576, 8);
                if (PC_AES_KEY == null)
                {
                    return false;
                }
            }
            return true;
        }
        private static bool LoadKeys()
        {
            Random rnd = new Random((int)JenkHash.GenHash(PC_AES_KEY));
            byte[] m = Rpf8Resource.magic;
            int dbl = m.Length;
            byte[] rb1 = new byte[dbl];
            byte[] rb2 = new byte[dbl];
            byte[] rb3 = new byte[dbl];
            byte[] rb4 = new byte[dbl];
            rnd.NextBytes(rb1);
            rnd.NextBytes(rb2);
            rnd.NextBytes(rb3);
            rnd.NextBytes(rb4);
            byte[] db = new byte[dbl];
            for (int i = 0; i < dbl; i++)
            {
                db[i] = (byte)((m[i] - rb1[i] - rb2[i] - rb3[i] - rb4[i]) & 0xFF);
            }

            db = DecryptAESData(db, PC_AES_KEY);

            byte[] b = null;
            using (MemoryStream dms = new MemoryStream(db))
            {
                using (DeflateStream ds = new DeflateStream(dms, CompressionMode.Decompress))
                {
                    using (MemoryStream outstr = new MemoryStream())
                    {
                        ds.CopyTo(outstr);
                        b = outstr.GetBuffer();
                    }
                }
            }
            if (b == null)
            {
                throw new Exception("Error inflating magic data.");
            }


            using (var ms = new MemoryStream(b))
            {
                using (var reader = new BinaryReader(ms))
                {
                    CipherKeys = new Rpf8CipherKeys[164];
                    for (int i = 0; i < 164; i++)
                    {
                        CipherKeys[i] = new Rpf8CipherKeys();
                        for (int c = 0; c < 18; c++)
                        {
                            for (int j = 0; j < 2; j++)
                            {
                                CipherKeys[i].Values[c, j] = reader.ReadUInt64();
                            }
                        }
                    }
                    CipherIV.V0 = reader.ReadUInt64();
                    CipherIV.V1 = reader.ReadUInt64();
                    CipherContext = new Rpf8CipherContext(reader);
                }
            }

            return true;
        }

        public static byte[] DecryptAES(byte[] data)
        {
            return DecryptAESData(data, PC_AES_KEY);
        }
        public static byte[] DecryptAESData(byte[] data, byte[] key, int rounds = 1)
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
        public static byte[] EncryptAES(byte[] data)
        {
            return EncryptAESData(data, PC_AES_KEY);
        }
        public static byte[] EncryptAESData(byte[] data, byte[] key, int rounds = 1)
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

        public static byte[] DecryptDecompressed(ushort platformId, Rpf8FileEntry entry, byte[] inBuffer, long outSize, bool compressed = false)
        {
            byte compressorId = entry.CompressorId;
            byte encryptionKeyId = entry.EncryptionKeyId;
            byte encryptionConfig = entry.EncryptionConfig;
            var inSize = inBuffer.Length;
            if (encryptionKeyId != 0xFF)
            {
                var cipher = GetCipher(platformId, encryptionKeyId);
                if (cipher == null)
                {
                    return inBuffer;
                }

                bool is_compressed = entry.CompressorId != 0;
                var chunkSize = entry.IsResource
                    // pgStreamer reads compressed data in chunks of 0x80000
                    ? (is_compressed ? 0x80000 : outSize)
                    // fiPackFile8 reads compressed data in chunks of 0x2000
                    // fiStream reads data in chunks of 0x1000 (depending on reads)
                    : (is_compressed ? 0x2000 : 0x1000);

                var scipher = new Rpf8StridedCipher(encryptionConfig, inSize, cipher, chunkSize);

                scipher.Update(inBuffer, inBuffer.Length);

                var decBuffer = inBuffer;
                switch (compressorId)
                {
                    case 1:
                        decBuffer = compressed ? decBuffer : BufferUtil.Decompress(decBuffer);//this doesn't seem to be actually used
                        break;
                    case 2:
                        decBuffer = compressed ? decBuffer : Rpf8Compression.Decompress(decBuffer, (int)outSize);
                        break;
                    default:
                        decBuffer = new byte[inSize];
                        Buffer.BlockCopy(inBuffer, 0, decBuffer, 0, inSize);//cipher transforms results in place
                        break;
                }

                return decBuffer;
            }
            else
            {
                var outBuffer = inBuffer;//not encrypted, but maybe compressed
                switch (compressorId)
                {
                    case 2:
                        outBuffer = compressed ? inBuffer : Rpf8Compression.Decompress(inBuffer, (int)outSize);
                        break;
                    default:
                        break;
                }
                return outBuffer;
            }

        }
        public static byte[] DecryptCompressed(ushort platformId, ushort decryptionTag, byte[] input)
        {
            if (input.Length == 0)
            {
                return input;
            }

            var cipher = GetCipher(platformId, decryptionTag);

            if (cipher == null)
            {
                return input;
            }

            cipher.Update(input, (ulong)input.Length);

            return input;
        }
        public static Rpf8Cipher GetCipher(ushort platformId, ushort decryptionTag)
        {
            if (decryptionTag == 0xFF)
            {
                return null;
            }

            if (platformId == 'y')
            {
                if (decryptionTag < 163)
                {
                    return new Rpf8Cipher(CipherKeys[decryptionTag].Values, ref CipherIV, CipherContext);
                }
                if (decryptionTag == 0xC0)
                {
                    return new Rpf8Cipher(CipherKeys[163].Values, ref CipherIV, CipherContext);
                }
                if (decryptionTag > 0xC0)
                {
                    throw new Exception($"Unknown key: {decryptionTag:X}");
                }
            }
            else
            {
                throw new Exception("Unknown platform id");
            }

            return null;
        }



        private static void Generate(string path)
        {
            byte[] b1 = File.ReadAllBytes(path + "\\rdr2_pc_keys.bin");
            byte[] b2 = File.ReadAllBytes(path + "\\rdr2_pc_tables.bin");

            var bt = new byte[47248];
            Buffer.BlockCopy(b1, 0, bt, 0, bt.Length);
            b1 = bt;

            int bl = b1.Length + b2.Length;
            byte[] b = new byte[bl];
            int bp = 0;
            Buffer.BlockCopy(b1, 0, b, bp, b1.Length); bp += b1.Length;//47248
            Buffer.BlockCopy(b2, 0, b, bp, b2.Length); bp += b2.Length;//630864

            byte[] db = null;
            using (MemoryStream dms = new MemoryStream())
            {
                using (DeflateStream ds = new DeflateStream(dms, CompressionMode.Compress))
                {
                    ds.Write(b, 0, b.Length);
                    ds.Close();
                    db = dms.ToArray();
                }
            }

            if (db == null)
            {
                throw new Exception("Error deflating data.");
            }

            db = EncryptAESData(db, PC_AES_KEY);


            Random rnd = new Random((int)JenkHash.GenHash(PC_AES_KEY));
            int dbl = db.Length;
            byte[] rb1 = new byte[dbl];
            byte[] rb2 = new byte[dbl];
            byte[] rb3 = new byte[dbl];
            byte[] rb4 = new byte[dbl];
            rnd.NextBytes(rb1);
            rnd.NextBytes(rb2);
            rnd.NextBytes(rb3);
            rnd.NextBytes(rb4);
            byte[] fb = new byte[dbl];
            for (int i = 0; i < dbl; i++)
            {
                fb[i] = (byte)((db[i] + rb1[i] + rb2[i] + rb3[i] + rb4[i]) & 0xFF);
            }

            File.WriteAllBytes(path + "\\magic.dat", fb);

        }

    }


    public class Rpf8CipherTableRound
    {
        public ulong[] Lookup = new ulong[4096];
        public ulong[] Masks = new ulong[256];
        public uint[] Xor = new uint[16];

        public Rpf8CipherTableRound(BinaryReader reader)
        {
            for (int i = 0; i < 4096; ++i)
            {
                Lookup[i] = reader.ReadUInt64();
            }

            for (int i = 0; i < 16; ++i)
            {
                for (int j = 0; j < 16; ++j)
                {
                    Masks[i * 16 + j] = reader.ReadUInt64();
                }

                Xor[i] = reader.ReadUInt32();

                if (Xor[i] > 0xFFF)
                {
                    throw new Exception("Invalid xor value in block");
                }
            }
        }
    }

    public class Rpf8CipherEndMask
    {
        public ulong[] Values = new ulong[8];

        public Rpf8CipherEndMask(BinaryReader reader)
        {
            for (int i = 0; i < 8; ++i)
            {
                Values[i] = reader.ReadUInt64();
            }
        }
    }

    public class Rpf8CipherKeys
    {
        public ulong[,] Values = new ulong[18, 2];
    }

    public struct Rpf8CipherTemp
    {
        public ulong V0;
        public ulong V1;
        public ulong V2;
        public ulong V3;
        public ulong V4;
        public ulong V5;
        public ulong V6;
        public ulong V7;
        public ulong V8;
        public ulong V9;
        public ulong VA;
        public ulong VB;
        public ulong VC;
        public ulong VD;
        public ulong VE;
        public ulong VF;
    }

    public struct Rpf8CipherIV
    {
        public ulong V0;
        public ulong V1;
    }

    public class Rpf8Cipher
    {
        private ulong[,] Keys;
        private Rpf8CipherIV IV;
        private Rpf8CipherContext Context;
        private readonly int BlockSize = 16;
        
        public Rpf8Cipher(ulong[,] keys, ref Rpf8CipherIV iv, Rpf8CipherContext context)
        {
            Keys = keys;
            IV = iv;
            Context = context;
        }

        public ulong Update(byte[] data, ulong length, ulong dataOffset = 0)
        {
            var currentIV = IV;
            int offset = 0;
            var nblocks = length / (ulong)BlockSize;

            unsafe
            {
                Rpf8CipherIV swapIV;
                Rpf8CipherIV nextIV;
                Rpf8CipherTemp temp;//stack allocating this data seems to improve the performance slightly
                ulong* t = (ulong*)&temp;
                fixed (byte* ptr = &data[dataOffset])
                {
                    fixed (ulong* k = Keys) //[18, 2]
                    {
                        for (ulong blocks = nblocks; blocks != 0; --blocks)
                        {
                            nextIV = *(Rpf8CipherIV*)(ptr + offset);

                            DecryptBlock(ptr + offset, t, k, (byte*)&currentIV);

                            swapIV = currentIV;
                            currentIV = nextIV;
                            nextIV = swapIV;

                            offset += 16;
                        }
                    }
                }
            }

            IV = currentIV;

            return length;
        }

        private unsafe void DecryptBlock(byte* data, ulong* t, ulong* k, byte* iv)
        {

            DecryptRoundA(data);

            for (int i = 0; i <= 16; i++)
            {
                var sel = ((i < 2) || (i >= 16)) ? 0xFF00 : 0x39C6; // 11111111 00000000 : 00111001 11000110
                var kp = k + (i + 1) * 2;
                DecryptSplatBytes(data, t);
                DecryptRoundBlocks(data, t, sel, i, kp);
            }

            DecryptRoundD(data, t, iv);

        }

        private unsafe void DecryptRoundA(byte* data)
        {
            fixed (ulong* t = Context.InitTables)//[16,256]
            {
                ulong r0 =
                    t[0x0 * 256 + data[0x0]] ^ 
                    t[0x1 * 256 + data[0x1]] ^ 
                    t[0x2 * 256 + data[0x2]] ^
                    t[0x3 * 256 + data[0x3]] ^ 
                    t[0x4 * 256 + data[0x4]] ^ 
                    t[0x5 * 256 + data[0x5]] ^
                    t[0x6 * 256 + data[0x6]] ^ 
                    t[0x7 * 256 + data[0x7]];
                ulong r1 =
                    t[0x8 * 256 + data[0x8]] ^ 
                    t[0x9 * 256 + data[0x9]] ^ 
                    t[0xA * 256 + data[0xA]] ^
                    t[0xB * 256 + data[0xB]] ^ 
                    t[0xC * 256 + data[0xC]] ^ 
                    t[0xD * 256 + data[0xD]] ^
                    t[0xE * 256 + data[0xE]] ^ 
                    t[0xF * 256 + data[0xF]];

                *((ulong*)(data + 0)) = r0;
                *((ulong*)(data + 8)) = r1;
            }
        }

        private unsafe void DecryptRoundD(byte* data, ulong* t, byte* iv)
        {
            fixed (byte* xor = Context.EndXor, tab = Context.EndTables)//[16, 256]
            {
                fixed (ulong* masks = Context.EndMasks) //[16, 8]
                {
                    DecryptSplatBytes(data, t);

                    for (int i = 0; i < 16; i++)
                    {
                        var input = t + ((i < 8) ? 0 : 8);
                        ulong v =
                            masks[i * 8 + 7] & input[7] ^
                            masks[i * 8 + 6] & input[6] ^
                            masks[i * 8 + 5] & input[5] ^
                            masks[i * 8 + 4] & input[4] ^
                            masks[i * 8 + 3] & input[3] ^
                            masks[i * 8 + 2] & input[2] ^
                            masks[i * 8 + 1] & input[1] ^
                            masks[i * 8 + 0] & input[0];

                        v ^= v >> 1;
                        v ^= v >> 2;
                        v ^= v >> 4;

                        v &= 0x101010101010101u;

                        v |= v >> 7;
                        v |= v >> 14;
                        v |= v >> 28;

                        data[i] = (byte)(tab[i * 256 + (byte)v ^ xor[i]] ^ iv[i]);
                    }
                }
            }
        }

        private unsafe void DecryptSplatBytes(byte* data, ulong* result)
        {
            result[0x0] = 0x0101010101010101u * data[0x7];
            result[0x1] = 0x0101010101010101u * data[0x6];
            result[0x2] = 0x0101010101010101u * data[0x5];
            result[0x3] = 0x0101010101010101u * data[0x4];
            result[0x4] = 0x0101010101010101u * data[0x3];
            result[0x5] = 0x0101010101010101u * data[0x2];
            result[0x6] = 0x0101010101010101u * data[0x1];
            result[0x7] = 0x0101010101010101u * data[0x0];
            result[0x8] = 0x0101010101010101u * data[0xF];
            result[0x9] = 0x0101010101010101u * data[0xE];
            result[0xA] = 0x0101010101010101u * data[0xD];
            result[0xB] = 0x0101010101010101u * data[0xC];
            result[0xC] = 0x0101010101010101u * data[0xB];
            result[0xD] = 0x0101010101010101u * data[0xA];
            result[0xE] = 0x0101010101010101u * data[0x9];
            result[0xF] = 0x0101010101010101u * data[0x8];
        }

        private unsafe void DecryptRoundBlocks(byte* data, ulong* t, int sel, int index, ulong* kp)
        {
            var round = Context.Rounds[index];
            fixed (ulong* lookup = round.Lookup, bmasks = round.Masks)
            {
                fixed (uint* xor = round.Xor)
                {
                    for (int o = 0; o < 2; o++)
                    {
                        int off = o * 8;
                        int s = sel >> off;
                        ulong r = *(kp + o);

                        for (int i = 0; i < 8; i++)
                        {
                            int io = i + off;
                            ulong* input = t + (((s >> i) & 1) * 8);
                            ulong* masks = bmasks + io * 16;
                            ulong lower =
                                masks[0xF] & input[0x7] ^
                                masks[0xE] & input[0x6] ^
                                masks[0xD] & input[0x5] ^
                                masks[0xC] & input[0x4] ^
                                masks[0xB] & input[0x3] ^
                                masks[0xA] & input[0x2] ^
                                masks[0x9] & input[0x1] ^
                                masks[0x8] & input[0x0];

                            ulong upper =
                                masks[0x7] & input[0x7] ^
                                masks[0x6] & input[0x6] ^
                                masks[0x5] & input[0x5] ^
                                masks[0x4] & input[0x4] ^
                                masks[0x3] & input[0x3] ^
                                masks[0x2] & input[0x2] ^
                                masks[0x1] & input[0x1] ^
                                masks[0x0] & input[0x0];

                            lower ^= lower >> 1;
                            lower ^= lower >> 2;
                            lower ^= lower >> 4;
                            lower &= 0x101010101010101u;

                            lower |= lower >> 7;
                            lower |= lower >> 14;
                            lower |= lower >> 28;

                            upper ^= upper << 1;
                            upper ^= upper >> 2;
                            upper ^= upper >> 4;
                            upper &= 0x202020202020202u;

                            upper |= upper << 7;
                            upper |= upper >> 14;

                            r = r ^ lookup[(lower & 0xFF) ^ (upper & 0xF00) ^ xor[io]];
                        }
                        *(ulong*)(data + off) = r;

                    }
                }

            }
        }

    }

    public class Rpf8CipherContext
    {
        public ulong[,] InitTables = new ulong[16, 256];
        public Rpf8CipherTableRound[] Rounds = new Rpf8CipherTableRound[17];

        public ulong[,] EndMasks = new ulong[16, 8];
        public byte[,] EndTables = new byte[16, 256];
        public byte[] EndXor = new byte[16];

        public Rpf8CipherContext(BinaryReader reader)
        {
            for (int i = 0; i < 16; ++i)
            {
                for (int c = 0; c < 256; ++c)
                {
                    InitTables[i, c] = reader.ReadUInt64();
                }
            }

            for (int i = 0; i < 17; ++i)
            {
                Rounds[i] = new Rpf8CipherTableRound(reader);
            }

            for (int i = 0; i < 16; ++i)
            {
                for (int c = 0; c < 8; ++c)
                {
                    EndMasks[i, c] = reader.ReadUInt64();
                }
            }

            for (int i = 0; i < 16; ++i)
            {
                for (int c = 0; c < 256; c++)
                {
                    EndTables[i, c] = reader.ReadByte();
                }
            }

            EndXor = reader.ReadBytes(16);
        }
    }

    public class Rpf8StridedCipher
    {
        private byte Config;
        private long Size;
        private Rpf8Cipher Cipher;
        private long ChunkSize;
        private long Offset;

        public Rpf8StridedCipher(byte config, long size, Rpf8Cipher cipher, long chunk_size)
        {
            Config = config;
            Size = size;
            Cipher = cipher;
            ChunkSize = chunk_size;
        }

        private static void UnpackConfig(byte config, ref long head_length, ref long block_length, ref long block_stride)
        {
            // rage::AES::UnpackConfig
            // head_length  in [0, 0x1000, 0x4000, 0x10000]
            // block_length in [0, 0x400, 0x800, 0x1000, 0x2000, 0x4000, 0x8000, 0x10000, 0x20000]
            // block_stride in [0, 0x10000, 0x20000, 0x30000, 0x40000, 0x50000, 0x60000, 0x70000, 0x80000]
            byte head_config = (byte)(config & 0b11);
            if (head_config != 0) // Config[0:2]
            {
                head_length = ((long)0x400) << (head_config * 2);
            }

            byte length_config = (byte)((config >> 2) & 0b111);
            if (length_config != 0) // Config[2:5]
            {
                byte stride_config = (byte)((config >> 5) & 0b111); // Config[5:8]
                block_length = ((long)0x400) << length_config;
                block_stride = ((long)stride_config + 1) << 16;
            }
        }


        public void Update(byte[] input, long length)
        {
            long file_size = Size;
            long chunk_size = ChunkSize;
            long offset = 0;
            long tail_length = 0x400;
            long tail_offset = file_size - tail_length;
            long head_length = 0;
            long block_length = 0;
            long block_stride = 0;
            ulong inputOffset = 0;

            UnpackConfig(Config, ref head_length, ref block_length, ref block_stride);

            bool update(long offs, bool cipher) 
            {
                if (offs < Offset)
                { }

                int n = (int)Math.Min(offs - Offset, length);
                if (n != 0)
                {
                    if (cipher)
                    {
                        Cipher.Update(input, (ulong)n, inputOffset);
                    }

                    Offset += n;
                    inputOffset += (ulong)n;
                    length -= n;
                }

                return Offset == offs;
            }
            bool updateB(long start, long end) 
            {
                start = Math.Max(start, offset);
                end = Math.Min(end, file_size);

                if (start < end)
                {
                    if (Offset < end)
                    {
                        if (Offset < start)
                        {
                            if (!update(start, false)) return false;
                        }

                        if (!update(end, true)) return false;

                        offset = end;
                    }
                    else
                    { }
                    return true;
                }
                return false;
            }


            if (!updateB(0, head_length))
            { }

            if (head_length < tail_offset)
            {
                if ((block_length!=0) || (block_stride!=0))
                {
                    if (offset > block_stride)
                    { }

                    if ((block_stride == chunk_size) && (tail_offset < block_stride) && (block_stride < file_size))
                    {
                        // There is a bug in rage::AES::Cipher.
                        // Under certain conditions, the ranges of data it ciphers can change depending on how you call it.
                        // SwLogInfo("{:02X} {:X}", config, file_size);

                        // This should mirror what the game does, but a few files still fail to decompress
                        // (and some others probably just decompress incorrectly, as there are no CRCs)
                        offset = block_stride;
                    }
                    else
                    {
                        var startblock = (offset != 0) ? block_stride : 0;
                        var endblock = tail_offset - block_length; //block + block_length <= tail_offset
                        for (long block = startblock; block <= endblock; block += block_stride)
                        {
                            if (!updateB(block, block + block_length))
                            { return; }
                        }
                    }
                }

                if (!updateB(tail_offset, file_size))
                { return; }
            }


            update(long.MaxValue, false);

        }

    }

    public static class Rpf8KeyHashes
    {
        // aes decryption/encryption key...
        public static byte[] PC_AES_KEY_HASH = new byte[] { 0xA0, 0x79, 0x61, 0x28, 0xA7, 0x75, 0x72, 0x0A, 0xC2, 0x04, 0xD9, 0x81, 0x9F, 0x68, 0xC1, 0x72, 0xE3, 0x95, 0x2C, 0x6D };

    }

}
