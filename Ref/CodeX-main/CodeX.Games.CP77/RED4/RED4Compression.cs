using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace CodeX.Games.CP77.RED4
{
    public class RED4Compression
    {

        public static bool Init(string folder)
        {
            var dllname = "oo2ext_7_win64.dll";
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

        /// <summary>
        /// Decompresses a byte[] using Oodle.
        /// </summary>
        /// <param name="data">byte[]: The compressed data</param>
        /// <param name="decompressedSize">int: The expected size of the decompressed data</param>
        /// <returns>byte[]: The decompressed data</returns>
        /// <exception cref="Exception">Gets thrown when "decompressedSize" doesn't match with what Oodle returns</exception>
        public static byte[] DecompressOodle(byte[] data, int decompressedSize)
        {
            byte[] decompressedData = new byte[decompressedSize];
            var verificationSize = DecompressOodle(data, (uint)data.Length, ref decompressedData, (uint)decompressedSize);

            if (verificationSize != decompressedSize)
            {
                throw new Exception("Decompression failed. Verification size does not match given size.");
            }
            return decompressedData;
        }


        private static uint DecompressOodle(byte[] buffer, uint bufferSize, ref byte[] outputBuffer, uint outputBufferSize)
        {
            if (buffer.Length > 0 && bufferSize > 0 && outputBuffer.Length > 0 && outputBufferSize > 0)
            {
                return (uint)OodleLZ_Decompress(buffer, bufferSize, outputBuffer, outputBufferSize, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            }
            return 0;
        }



        /// <summary>
        /// Decompress data using Oodle
        /// </summary>
        /// <param name="Buffer">byte[]: The compressed data.</param>
        /// <param name="BufferSize">long: The size of the compressed data.</param>
        /// <param name="OutputBuffer">ref byte[]: Where the decompressed data will output to.</param>
        /// <param name="OutputBufferSize">long: The size of the decompressed data.</param>
        /// <param name="a">uint: unused</param> fuzzSafe 0/1
        /// <param name="b">uint: unused</param> checkCRC 0/1
        /// <param name="c">uint: unused</param> verbosity 0/1/2/3
        /// <param name="d">uint: unused</param> decBufBase (long?)
        /// <param name="e">uint: unused</param> decBufSize (long?)
        /// <param name="f">uint: unused</param> fpCallback (long?)
        /// <param name="g">uint: unused</param> callbackUserData (long?)
        /// <param name="h">uint: unused</param> decoderMemory (long?)
        /// <param name="i">uint: unused</param> decoderMemorySize (long?)
        /// <param name="ThreadModule">int: not really used?</param> 1/2/3, default 3? 
        /// <returns>int: The length of the decompressed data.</returns>
        [DllImport("oo2ext_7_win64.dll")]
        internal static extern int OodleLZ_Decompress(byte[] Buffer, long BufferSize, byte[] OutputBuffer, long OutputBufferSize, uint a, uint b, uint c, uint d, uint e, uint f, uint g, uint h, uint i, int ThreadModule);


    }
}
