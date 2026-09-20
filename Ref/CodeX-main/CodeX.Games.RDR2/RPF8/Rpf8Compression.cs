using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace CodeX.Games.RDR2.RPF8
{
    public class Rpf8Compression
    {

        public static bool Init(string folder)
        {
            var dllname = "oo2core_5_win64.dll";
            var dir = StartupUtil.GetFolder();
            var file = Path.Combine(dir, dllname);
            if (File.Exists(file))
            {
                return true;
            }

            var dll = Path.Combine(folder, dllname);
            if (File.Exists(dll) && Directory.Exists(dir))
            {
                File.Copy(dll, file, true);
                if (File.Exists(file))
                {
                    return true;
                }
            }
            return false;
        }




        //from: https://github.com/Tamely/Oodle-Tools/blob/main/OodleTools/Oodle.cs

        /// <summary>
        /// Compresses a byte[] using Oodle.
        /// </summary>
        /// <param name="data">byte[]: The decompressed data you want to compress</param>
        /// <returns>byte[]: The compressed data</returns>
        public static byte[] Compress(byte[] data, int level = 9)
        {
            var maxSize = GetCompressedBounds((uint)data.Length);
            var compressedData = new byte[maxSize];

            var compressedSize = Compress(data, (uint)data.Length, ref compressedData, maxSize, OodleFormat.Kraken, (OodleCompressionLevel)level);

            byte[] result = new byte[compressedSize];
            Buffer.BlockCopy(compressedData, 0, result, 0, (int)compressedSize);

            return result;
        }

        /// <summary>
        /// Decompresses a byte[] using Oodle.
        /// </summary>
        /// <param name="data">byte[]: The compressed data</param>
        /// <param name="decompressedSize">int: The expected size of the decompressed data</param>
        /// <returns>byte[]: The decompressed data</returns>
        /// <exception cref="Exception">Gets thrown when "decompressedSize" doesn't match with what Oodle returns</exception>
        public static byte[] Decompress(byte[] data, int decompressedSize)
        {
            byte[] decompressedData = new byte[decompressedSize];
            var verificationSize = Decompress(data, (uint)data.Length, ref decompressedData, (uint)decompressedSize);

            if (verificationSize != decompressedSize)
            {
                throw new Exception("Decompression failed. Verification size does not match given size.");
            }
            return decompressedData;
        }

        private static uint Compress(byte[] buffer, uint bufferSize, ref byte[] OutputBuffer, uint OutputBufferSize, OodleFormat format, OodleCompressionLevel level)
        {
            if (buffer.Length > 0 && bufferSize > 0 && OutputBuffer.Length > 0 && OutputBufferSize > 0)
            {
                return (uint)OodleLZ_Compress(format, buffer, bufferSize, OutputBuffer, level, 0, 0, 0);
            }
            return 0;
        }
        private static uint Decompress(byte[] buffer, uint bufferSize, ref byte[] outputBuffer, uint outputBufferSize)
        {
            if (buffer.Length > 0 && bufferSize > 0 && outputBuffer.Length > 0 && outputBufferSize > 0)
            {
                return (uint)OodleLZ_Decompress(buffer, bufferSize, outputBuffer, outputBufferSize, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            }
            return 0;
        }

        private enum OodleFormat : uint
        {
            LZH = 0,
            LZHLW = 1,
            LZNIB = 2,
            None = 3,
            LZB16 = 4,
            LZBLW = 5,
            LZA = 6,
            LZNA = 7,
            Kraken = 8,
            Mermaid = 9,
            BitKnit = 10,
            Selkie = 11,
            Hydra = 12,
            Leviathan = 13
        }
        private enum OodleCompressionLevel : uint
        {
            None = 0,
            SuperFast = 1,
            VeryFast = 2,
            Fast = 3,
            Normal = 4,
            Optimal1 = 5,
            Optimal2 = 6,
            Optimal3 = 7,
            Optimal4 = 8,
            Optimal5 = 9
        }

        private static uint GetCompressedBounds(uint BufferSize)
        {
            return BufferSize + 274 * ((BufferSize + 0x3FFFF) / 0x400000);
        }


        /// <summary>
        /// Compress data using Oodle
        /// </summary>
        /// <param name="Format">OodleFormat: The compression format used.</param>
        /// <param name="Buffer">byte[]: The decompressed data.</param>
        /// <param name="BufferSize">long: The size of the decompressed data.</param>
        /// <param name="OutputBuffer">ref byte[]: Where the compressed data will output to.</param>
        /// <param name="Level">OodleCompressionLevel: The compression level used.</param>
        /// <param name="a">uint: unused</param>
        /// <param name="b">uint: unused</param>
        /// <param name="c">uint: unused</param>
        /// <returns>int: The length of the compressed data.</returns>
        [DllImport("oo2core_5_win64.dll")]
        private static extern int OodleLZ_Compress(OodleFormat Format, byte[] Buffer, long BufferSize, byte[] OutputBuffer, OodleCompressionLevel Level, uint a, uint b, uint c);


        /// <summary>
        /// Decompress data using Oodle
        /// </summary>
        /// <param name="Buffer">byte[]: The compressed data.</param>
        /// <param name="BufferSize">long: The size of the compressed data.</param>
        /// <param name="OutputBuffer">ref byte[]: Where the decompressed data will output to.</param>
        /// <param name="OutputBufferSize">long: The size of the decompressed data.</param>
        /// <param name="a">uint: unused</param>
        /// <param name="b">uint: unused</param>
        /// <param name="c">uint: unused</param>
        /// <param name="d">uint: unused</param>
        /// <param name="e">uint: unused</param>
        /// <param name="f">uint: unused</param>
        /// <param name="g">uint: unused</param>
        /// <param name="h">uint: unused</param>
        /// <param name="i">uint: unused</param>
        /// <param name="ThreadModule">int: not really used, pass nullptr/void* in cpp or just 0 in C#</param>
        /// <returns>int: The length of the decompressed data.</returns>
        [DllImport("oo2core_5_win64.dll")]
        internal static extern int OodleLZ_Decompress(byte[] Buffer, long BufferSize, byte[] OutputBuffer, long OutputBufferSize, uint a, uint b, uint c, uint d, uint e, uint f, uint g, uint h, uint i, int ThreadModule);
        

    }
}
