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

internal sealed class BlackBoxPairRecord
{
    public string FileName { get; set; } = "";
    public string OpenPath { get; set; } = "";
    public string ProtectedPath { get; set; } = "";
    public string OpenSha256 { get; set; } = "";
    public string ProtectedSha256 { get; set; } = "";
    public long OpenSize { get; set; }
    public long ProtectedSize { get; set; }
    public int PayloadSize { get; set; }
    public long SizeDelta { get; set; }
    public double PayloadToOpenRatio { get; set; }
    public int OpenDecompressedSize { get; set; }
    public double PayloadToDecompressedRatio { get; set; }
    public string VersionFlagsHex { get; set; } = "";
    public string NonceHex { get; set; } = "";
    public bool SignatureScalarCanonicalEd25519Shape { get; set; }
    public double PayloadEntropyBitsPerByte { get; set; }
    public bool Rsc7StructuralPass { get; set; }
    public bool? CodeXPass { get; set; }
    public string KnownPlaintextAssessment { get; set; } = "UNPROVEN";
    public int BestXorOffset { get; set; }
    public double BestXorEntropyBitsPerByte { get; set; }
    public int BestXorUniqueByteCount { get; set; }
    public int CommonPrefixBytesOpenVsPayload { get; set; }
    public int CommonSuffixBytesOpenVsPayload { get; set; }
    public int AlignedOpenPayloadBlockCollisions16 { get; set; }
    public int AlignedOpenPayloadBlockCollisions32 { get; set; }
    public int BestRepeatingXorPeriod { get; set; }
    public double BestRepeatingXorMismatchRate { get; set; } = 1.0;
    public List<string> NonceDerivationMatches { get; set; } = new();
    public List<string> SignatureRawHashMatches { get; set; } = new();
}

internal sealed class BlackBoxCorpusReport
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public string OpenRoot { get; set; } = "";
    public string ProtectedRoot { get; set; } = "";
    public int OpenRsc7Files { get; set; }
    public int ProtectedFxapFiles { get; set; }
    public int MatchedPairs { get; set; }
    public int UniqueNonces { get; set; }
    public int DuplicateNonceCount { get; set; }
    public List<string> DuplicateNonces { get; set; } = new();
    public List<string> DuplicateSignatures { get; set; } = new();
    public int SignatureScalarCanonicalCount { get; set; }
    public bool AllSignatureScalarsCanonical { get; set; }
    public Dictionary<string, int> VersionFlagGroups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int CrossFileDuplicatePayloadBlocks16 { get; set; }
    public int CrossFileDuplicatePayloadBlocks32 { get; set; }
    public int WeaknessSignalPairs { get; set; }
    public string Classification { get; set; } = "UNPROVEN";
    public List<string> UnmatchedProtectedFiles { get; set; } = new();
    public List<BlackBoxPairRecord> Pairs { get; set; } = new();
}

internal sealed class TransformSizeCandidate
{
    public string Name { get; set; } = "";
    public int CandidateSize { get; set; }
    public int AssumedTailOverhead { get; set; }
    public int ExpectedPayloadSize { get; set; }
    public long PayloadDelta { get; set; }
    public long AbsoluteDelta { get; set; }
    public bool Exact { get; set; }
}

internal sealed class PreEncryptionTransformPair
{
    public string FileName { get; set; } = "";
    public int OpenSize { get; set; }
    public int OpenCompressedBodySize { get; set; }
    public int DecompressedSize { get; set; }
    public int ProtectedSize { get; set; }
    public int PayloadSize { get; set; }
    public TransformSizeCandidate? BestCandidate { get; set; }
    public List<TransformSizeCandidate> Candidates { get; set; } = new();
}

internal sealed class TransformAggregateCandidate
{
    public string Name { get; set; } = "";
    public int AssumedTailOverhead { get; set; }
    public int PairCount { get; set; }
    public int ExactMatches { get; set; }
    public double MeanAbsoluteDelta { get; set; }
    public long MaxAbsoluteDelta { get; set; }
    public double MeanSignedDelta { get; set; }
}

internal sealed class PreEncryptionTransformReport
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public string OpenRoot { get; set; } = "";
    public string ProtectedRoot { get; set; } = "";
    public int MatchedPairs { get; set; }
    public double PayloadVsOpenSlope { get; set; }
    public double PayloadVsOpenIntercept { get; set; }
    public double PayloadVsOpenR2 { get; set; }
    public string Classification { get; set; } = "UNPROVEN";
    public TransformAggregateCandidate? BestAggregateCandidate { get; set; }
    public List<TransformAggregateCandidate> AggregateCandidates { get; set; } = new();
    public List<PreEncryptionTransformPair> Pairs { get; set; } = new();
}

internal sealed class ChunkedSizeCandidate
{
    public string Model { get; set; } = "";
    public string Codec { get; set; } = "";
    public string Level { get; set; } = "";
    public int ChunkSize { get; set; }
    public int ChunkCount { get; set; }
    public int BaseCompressedSize { get; set; }
    public int PerChunkOverhead { get; set; }
    public int GlobalTail { get; set; }
    public int ExpectedPayloadSize { get; set; }
    public long PayloadDelta { get; set; }
    public long AbsoluteDelta { get; set; }
    public bool Exact { get; set; }
}

internal sealed class ChunkedTransformPair
{
    public string FileName { get; set; } = "";
    public int OpenSize { get; set; }
    public int PayloadSize { get; set; }
    public int DecompressedSize { get; set; }
    public int VirtualSize { get; set; }
    public int PhysicalSize { get; set; }
    public ChunkedSizeCandidate? BestCandidate { get; set; }
    public List<ChunkedSizeCandidate> Candidates { get; set; } = new();
}

internal sealed class ChunkedAggregateCandidate
{
    public string Model { get; set; } = "";
    public string Codec { get; set; } = "";
    public string Level { get; set; } = "";
    public int ChunkSize { get; set; }
    public int PerChunkOverhead { get; set; }
    public int GlobalTail { get; set; }
    public int PairCount { get; set; }
    public int ExactMatches { get; set; }
    public double MeanAbsoluteDelta { get; set; }
    public long MaxAbsoluteDelta { get; set; }
    public double MeanSignedDelta { get; set; }
}

internal sealed class ChunkedTransformReport
{
    public string ToolVersion { get; set; } = VersionInfo.Version;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public string OpenRoot { get; set; } = "";
    public string ProtectedRoot { get; set; } = "";
    public int MatchedPairs { get; set; }
    public string Classification { get; set; } = "UNPROVEN";
    public ChunkedAggregateCandidate? BestAggregateCandidate { get; set; }
    public List<ChunkedAggregateCandidate> AggregateCandidates { get; set; } = new();
    public List<ChunkedTransformPair> Pairs { get; set; } = new();
}

internal static class VersionInfo
{
    public const string Version = "0.2.0";
}
