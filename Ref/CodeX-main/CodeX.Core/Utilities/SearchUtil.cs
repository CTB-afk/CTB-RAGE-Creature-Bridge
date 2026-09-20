using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public static class SearchUtil
    {

        public static byte[] HashSearch(Stream stream, byte[] hash, int length = 32, long block = 1048576, long align = 16)
        {
            return HashSearch(stream, new List<byte[]> { hash }, length, block, align)[0];
        }
        public static byte[][] HashSearch(Stream stream, IList<byte[]> hashes, int length = 32, long block = 1048576, long align = 16)
        {
            var result = new byte[hashes.Count][];

            Parallel.For(0, (stream.Length / block), (long k) => {

                var hashProvider = SHA1.Create();
                var buffer = new byte[length];
                for (long i = 0; i < (block / align); i++)
                {
                    var position = k * block + i * align;
                    if (position >= stream.Length)
                        continue;

                    lock (stream)
                    {
                        stream.Position = position;
                        stream.Read(buffer, 0, length);
                    }

                    var hash = hashProvider.ComputeHash(buffer);
                    for (int j = 0; j < hashes.Count; j++)
                        if (hash.SequenceEqual(hashes[j]))
                            result[j] = (byte[])buffer.Clone();
                }


            });

            return result;
        }


    }
}
