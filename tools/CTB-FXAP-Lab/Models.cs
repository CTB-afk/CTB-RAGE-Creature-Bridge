namespace CTB.FXAPLab;

internal sealed class FxapInspection
{
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public bool MagicValid { get; set; }
    public string VersionFlagsHex { get; set; } = "";
    public string SignatureHex { get; set; } = "";
    public bool SignatureScalarCanonicalEd25519Shape { get; set; }
    public string NonceHex { get; set; } = "";
    public int HeaderSize { get; set; }
    public int PayloadSize { get; set; }
    public double PayloadEntropyBitsPerByte { get; set; }
    public Dictionary<int, int> DuplicateAlignedBlocks { get; set; } = new();
}

internal sealed class Rsc7Inspection
{
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public bool MagicValid { get; set; }
    public uint Version { get; set; }
    public uint VirtualFlags { get; set; }
    public uint PhysicalFlags { get; set; }
    public int VirtualSize { get; set; }
    public int PhysicalSize { get; set; }
    public int ExpectedDecompressedSize { get; set; }
    public bool DecompressionPass { get; set; }
    public int DecompressedSize { get; set; }
    public string DecompressedSha256 { get; set; } = "";
    public double CompressedEntropyBitsPerByte { get; set; }
    public double DecompressedEntropyBitsPerByte { get; set; }
    public bool PageSizeContractPass { get; set; }
    public int VirtualPointerCandidates { get; set; }
    public int VirtualPointerCandidatesOutOfRange { get; set; }
    public int PhysicalPointerCandidates { get; set; }
    public int PhysicalPointerCandidatesOutOfRange { get; set; }
    public bool BuiltInStructuralPass { get; set; }
    public CodeXOracleResult? CodeX { get; set; }
    public string Classification { get; set; } = "INVALID_RSC7";
    public string? Error { get; set; }
}

internal sealed class CodeXOracleResult
{
    public bool Requested { get; set; }
    public bool Executed { get; set; }
    public bool Pass { get; set; }
    public string Classification { get; set; } = "NOT_RUN";
    public string? DrawableName { get; set; }
    public int? LodCount { get; set; }
    public int? ModelCount { get; set; }
    public bool? HasSkeleton { get; set; }
    public bool? HasShaderGroup { get; set; }
    public string? Error { get; set; }
    public string? StandardError { get; set; }
}

internal sealed class KnownPlaintextInspection
{
    public long OpenSize { get; set; }
    public long ProtectedSize { get; set; }
    public long SizeDelta { get; set; }
    public bool ProtectedPayloadEqualsOpenLength { get; set; }
    public bool ContainsRsc7MagicInProtectedPayload { get; set; }
    public bool ContainsOpenPrefixInProtectedPayload { get; set; }
    public int BestXorOffset { get; set; }
    public double BestXorEntropyBitsPerByte { get; set; }
    public int BestXorUniqueByteCount { get; set; }
    public int XorBytesSampled { get; set; }
    public string StaticAssessment { get; set; } = "UNPROVEN";
}

internal sealed class PairReport
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public FxapInspection Protected { get; set; } = new();
    public Rsc7Inspection Open { get; set; } = new();
    public KnownPlaintextInspection KnownPlaintext { get; set; } = new();
    public string OverallClassification { get; set; } = "UNPROVEN";
    public List<string> Findings { get; set; } = new();
}

internal sealed class MutationRecord
{
    public string Id { get; set; } = "";
    public string FileName { get; set; } = "";
    public string Description { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public string ExpectedSecureResult { get; set; } = "REJECT";
    public string SeverityIfAccepted { get; set; } = "HIGH";
}

internal sealed class MutationManifest
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public string SourceSha256 { get; set; } = "";
    public string PeerSha256 { get; set; } = "";
    public List<MutationRecord> Mutations { get; set; } = new();
}

internal sealed class FxapScanRecord
{
    public string Path { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string NonceHex { get; set; } = "";
    public bool SignatureScalarCanonicalEd25519Shape { get; set; }
    public int PayloadSize { get; set; }
    public double PayloadEntropyBitsPerByte { get; set; }
}

internal sealed class FxapScanReport
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public int FxapFiles { get; set; }
    public int UniqueNonces { get; set; }
    public int DuplicateNonceCount { get; set; }
    public List<string> DuplicateNonces { get; set; } = new();
    public List<FxapScanRecord> Files { get; set; } = new();
}

internal static class VersionInfo
{
    public const string Version = "0.1.1";
}
