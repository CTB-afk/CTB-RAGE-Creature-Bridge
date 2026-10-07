using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using CodeX.Games.GTA5.Files;
using CodeX.Games.GTA5.RPF7;

internal sealed class OracleResult
{
    public bool Requested { get; set; } = true;
    public bool Executed { get; set; } = true;
    public bool Pass { get; set; }
    public string Classification { get; set; } = "CODEX_FAIL";
    public string? DrawableName { get; set; }
    public int? LodCount { get; set; }
    public int? ModelCount { get; set; }
    public bool? HasSkeleton { get; set; }
    public bool? HasShaderGroup { get; set; }
    public string? Error { get; set; }
}

internal static class Program
{
    private static int Main(string[] args)
    {
        var result = new OracleResult();
        try
        {
            var input = GetOption(args, "--input") ?? throw new ArgumentException("Missing --input <ydr>.");
            var bytes = File.ReadAllBytes(Path.GetFullPath(input));
            if (bytes.Length < 16 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(0, 4)) != 0x37435352)
                throw new InvalidDataException("Input is not an RSC7 resource.");

            var entry = new Rpf7ResourceFileEntry
            {
                VirtualFlags = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(8, 4)),
                PhysicalFlags = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12, 4)),
                Size = (uint)bytes.Length,
                Name = Path.GetFileName(input)
            };

            byte[] decompressed;
            using (var inputStream = new MemoryStream(bytes, 16, bytes.Length - 16, writable: false))
            using (var inflater = new DeflateStream(inputStream, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                inflater.CopyTo(output);
                decompressed = output.ToArray();
            }

            var expected = entry.VirtualSize + entry.PhysicalSize;
            if (decompressed.Length != expected)
                throw new InvalidDataException($"Page-size contract failed: expected {expected}, got {decompressed.Length}.");

            var ydr = new YdrFile(entry);
            ydr.Load(decompressed);
            var drawable = ydr.Drawable ?? throw new InvalidDataException("CodeX returned a null Rsc7Drawable.");

            result.DrawableName = drawable.Name;
            result.LodCount = drawable.Lods?.Count(x => x is not null) ?? 0;
            result.ModelCount = drawable.AllModels?.Length ?? 0;
            result.HasSkeleton = drawable.Skeleton is not null;
            result.HasShaderGroup = drawable.ShaderGroup.Item is not null;

            if (drawable.BlockMap.Item is null)
                throw new InvalidDataException("Drawable parsed but BlockMap is null.");

            result.Pass = true;
            result.Classification = "CODEX_SEMANTIC_PASS";
        }
        catch (Exception ex)
        {
            result.Pass = false;
            result.Classification = "CODEX_SEMANTIC_FAIL";
            result.Error = ex.ToString();
        }

        Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));

        return result.Pass ? 0 : 2;
    }

    private static string? GetOption(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }
}
