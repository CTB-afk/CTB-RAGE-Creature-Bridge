using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace CTB.FXAPLab;

internal static class Utility
{
    public static string Sha256(ReadOnlySpan<byte> data) =>
        Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    public static double ShannonEntropy(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty) return 0.0;
        Span<int> counts = stackalloc int[256];
        foreach (var b in data) counts[b]++;
        var n = (double)data.Length;
        var entropy = 0.0;
        for (var i = 0; i < counts.Length; i++)
        {
            if (counts[i] == 0) continue;
            var p = counts[i] / n;
            entropy -= p * Math.Log2(p);
        }
        return entropy;
    }

    public static int CountDuplicateAlignedBlocks(ReadOnlySpan<byte> data, int blockSize)
    {
        if (blockSize <= 0 || data.Length < blockSize) return 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = 0;
        for (var offset = 0; offset + blockSize <= data.Length; offset += blockSize)
        {
            var key = Convert.ToHexString(data.Slice(offset, blockSize));
            if (!seen.Add(key)) duplicates++;
        }
        return duplicates;
    }

    public static int IndexOf(ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle)
    {
        if (needle.IsEmpty) return 0;
        if (needle.Length > haystack.Length) return -1;
        for (var i = 0; i <= haystack.Length - needle.Length; i++)
            if (haystack.Slice(i, needle.Length).SequenceEqual(needle)) return i;
        return -1;
    }

    public static bool IsEd25519CanonicalScalarShape(ReadOnlySpan<byte> signature)
    {
        if (signature.Length != 64) return false;
        var scalar = new BigInteger(signature.Slice(32, 32), isUnsigned: true, isBigEndian: false);
        var order = BigInteger.Parse("7237005577332262213973186563042994240857116359379907606001950938285454250989");
        return scalar < order;
    }

    public static string RequireFile(Dictionary<string, string> options, string name)
    {
        if (!options.TryGetValue(name, out var path) || string.IsNullOrWhiteSpace(path))
            throw new ArgumentException($"Missing required option --{name} <path>.");
        path = Path.GetFullPath(path);
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found for --{name}: {path}", path);
        return path;
    }

    public static string GetOutputDirectory(Dictionary<string, string> options, string fallbackName)
    {
        var value = options.TryGetValue("output", out var output) && !string.IsNullOrWhiteSpace(output)
            ? output : Path.Combine(Environment.CurrentDirectory, fallbackName);
        var full = Path.GetFullPath(value);
        Directory.CreateDirectory(full);
        return full;
    }
}
