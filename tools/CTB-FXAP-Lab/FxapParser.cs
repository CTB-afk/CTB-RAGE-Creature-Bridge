namespace CTB.FXAPLab;

internal static class FxapParser
{
    public const int SignatureOffset = 10;
    public const int SignatureSize = 64;
    public const int NonceOffset = 74;
    public const int NonceSize = 12;
    public const int PayloadOffset = 86;

    public static FxapInspection Inspect(string path)
    {
        var data = File.ReadAllBytes(path);
        if (data.Length < PayloadOffset)
            throw new InvalidDataException($"FXAP sample is too small: {data.Length} bytes.");

        var payload = data.AsSpan(PayloadOffset);
        var signature = data.AsSpan(SignatureOffset, SignatureSize);
        return new FxapInspection
        {
            Path = Path.GetFullPath(path),
            Size = data.LongLength,
            Sha256 = Utility.Sha256(data),
            MagicValid = data.AsSpan(0, 4).SequenceEqual("FXAP"u8),
            VersionFlagsHex = Convert.ToHexString(data.AsSpan(4, 6)).ToLowerInvariant(),
            SignatureHex = Convert.ToHexString(signature).ToLowerInvariant(),
            SignatureScalarCanonicalEd25519Shape = Utility.IsEd25519CanonicalScalarShape(signature),
            NonceHex = Convert.ToHexString(data.AsSpan(NonceOffset, NonceSize)).ToLowerInvariant(),
            HeaderSize = PayloadOffset,
            PayloadSize = payload.Length,
            PayloadEntropyBitsPerByte = Utility.ShannonEntropy(payload),
            DuplicateAlignedBlocks = new Dictionary<int, int>
            {
                [8] = Utility.CountDuplicateAlignedBlocks(payload, 8),
                [16] = Utility.CountDuplicateAlignedBlocks(payload, 16),
                [32] = Utility.CountDuplicateAlignedBlocks(payload, 32),
                [64] = Utility.CountDuplicateAlignedBlocks(payload, 64)
            }
        };
    }

    public static bool LooksLikeFxap(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 4) return false;
        Span<byte> magic = stackalloc byte[4];
        return stream.Read(magic) == 4 && magic.SequenceEqual("FXAP"u8);
    }
}
