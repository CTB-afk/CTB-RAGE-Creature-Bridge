using System.Text;
using System.Text.Json;

namespace CTB.FXAPLab;

internal static class ReportWriter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void WritePairReport(PairReport report, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        File.WriteAllText(
            Path.Combine(outputDirectory, "fxap-analysis.json"),
            JsonSerializer.Serialize(report, JsonOptions));

        var md = new StringBuilder();
        md.AppendLine("# CTB FXAP Lab - Pair Analysis");
        md.AppendLine();
        md.AppendLine($"- Tool: {report.ToolVersion}");
        md.AppendLine($"- Created UTC: {report.CreatedUtc:O}");
        md.AppendLine($"- Classification: **{report.OverallClassification}**");
        md.AppendLine();
        md.AppendLine("## Open RSC7");
        md.AppendLine();
        md.AppendLine($"- SHA-256: `{report.Open.Sha256}`");
        md.AppendLine($"- Size: {report.Open.Size:N0}");
        md.AppendLine($"- Version: {report.Open.Version}");
        md.AppendLine($"- Virtual size: {report.Open.VirtualSize:N0}");
        md.AppendLine($"- Physical size: {report.Open.PhysicalSize:N0}");
        md.AppendLine($"- Expected decompressed: {report.Open.ExpectedDecompressedSize:N0}");
        md.AppendLine($"- Actual decompressed: {report.Open.DecompressedSize:N0}");
        md.AppendLine($"- Built-in structural oracle: **{report.Open.BuiltInStructuralPass}**");
        md.AppendLine($"- Oracle classification: **{report.Open.Classification}**");
        if (report.Open.CodeX is not null)
            md.AppendLine($"- CodeX: **{report.Open.CodeX.Classification}** / pass={report.Open.CodeX.Pass}");
        md.AppendLine();
        md.AppendLine("## Protected FXAP");
        md.AppendLine();
        md.AppendLine($"- SHA-256: `{report.Protected.Sha256}`");
        md.AppendLine($"- Size: {report.Protected.Size:N0}");
        md.AppendLine($"- Header size: {report.Protected.HeaderSize}");
        md.AppendLine($"- Payload size: {report.Protected.PayloadSize:N0}");
        md.AppendLine($"- Nonce candidate: `{report.Protected.NonceHex}`");
        md.AppendLine($"- Payload entropy: {report.Protected.PayloadEntropyBitsPerByte:F8} bits/byte");
        md.AppendLine($"- Ed25519 canonical-scalar shape: {report.Protected.SignatureScalarCanonicalEd25519Shape}");
        md.AppendLine();
        md.AppendLine("## Known-plaintext probe");
        md.AppendLine();
        md.AppendLine($"- Size delta: {report.KnownPlaintext.SizeDelta:N0}");
        md.AppendLine($"- Payload length == open length: {report.KnownPlaintext.ProtectedPayloadEqualsOpenLength}");
        md.AppendLine($"- Embedded RSC7 magic: {report.KnownPlaintext.ContainsRsc7MagicInProtectedPayload}");
        md.AppendLine($"- Embedded 16-byte open prefix: {report.KnownPlaintext.ContainsOpenPrefixInProtectedPayload}");
        md.AppendLine($"- Best XOR offset: {report.KnownPlaintext.BestXorOffset}");
        md.AppendLine($"- Best XOR entropy: {report.KnownPlaintext.BestXorEntropyBitsPerByte:F8}");
        md.AppendLine($"- Best XOR unique bytes: {report.KnownPlaintext.BestXorUniqueByteCount}");
        md.AppendLine($"- Static assessment: **{report.KnownPlaintext.StaticAssessment}**");
        md.AppendLine();
        md.AppendLine("## Findings");
        md.AppendLine();
        foreach (var finding in report.Findings) md.AppendLine($"- {finding}");

        File.WriteAllText(Path.Combine(outputDirectory, "fxap-analysis.md"), md.ToString());
    }

    public static void WriteBlackBoxCorpusReport(BlackBoxCorpusReport report, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        WriteObject(report, Path.Combine(outputDirectory, "fxap-blackbox-corpus.json"));

        var md = new StringBuilder();
        md.AppendLine("# CTB FXAP Lab - Black-box Corpus Analysis");
        md.AppendLine();
        md.AppendLine($"- Tool: {report.ToolVersion}");
        md.AppendLine($"- Created UTC: {report.CreatedUtc:O}");
        md.AppendLine($"- Classification: **{report.Classification}**");
        md.AppendLine($"- OPEN RSC7 files: {report.OpenRsc7Files}");
        md.AppendLine($"- Protected FXAP files: {report.ProtectedFxapFiles}");
        md.AppendLine($"- Matched pairs: {report.MatchedPairs}");
        md.AppendLine($"- Unique nonces: {report.UniqueNonces}/{report.ProtectedFxapFiles}");
        md.AppendLine($"- Duplicate nonce count: {report.DuplicateNonceCount}");
        md.AppendLine($"- Canonical Ed25519-shape signatures: {report.SignatureScalarCanonicalCount}/{report.ProtectedFxapFiles}");
        md.AppendLine($"- Cross-file duplicate payload blocks (16): {report.CrossFileDuplicatePayloadBlocks16}");
        md.AppendLine($"- Cross-file duplicate payload blocks (32): {report.CrossFileDuplicatePayloadBlocks32}");
        md.AppendLine($"- Weakness-signal pairs: {report.WeaknessSignalPairs}");
        md.AppendLine();

        md.AppendLine("## Version/flag groups");
        md.AppendLine();
        foreach (var group in report.VersionFlagGroups.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            md.AppendLine($"- {group.Key}: {group.Value}");
        md.AppendLine();

        md.AppendLine("## Matched pairs");
        md.AppendLine();
        md.AppendLine("| File | Open | Protected | Payload | Entropy | Static | Repeat-XOR mismatch | CodeX |");
        md.AppendLine("|---|---:|---:|---:|---:|---|---:|---|");
        foreach (var pair in report.Pairs)
        {
            var codeX = pair.CodeXPass is null ? "n/a" : pair.CodeXPass.Value ? "PASS" : "FAIL";
            md.AppendLine($"| {pair.FileName} | {pair.OpenSize} | {pair.ProtectedSize} | {pair.PayloadSize} | {pair.PayloadEntropyBitsPerByte:F6} | {pair.KnownPlaintextAssessment} | {pair.BestRepeatingXorMismatchRate:F6} | {codeX} |");
        }

        md.AppendLine();
        md.AppendLine("## Interpretation");
        md.AppendLine();
        md.AppendLine("BLACKBOX_NO_STATIC_BREAK means this bounded corpus pass found no simple static recovery route.");
        md.AppendLine("It does not prove that decryption is impossible and it does not identify the runtime key source.");

        File.WriteAllText(Path.Combine(outputDirectory, "fxap-blackbox-corpus.md"), md.ToString());
    }

    public static void WritePreEncryptionTransformReport(PreEncryptionTransformReport report, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        WriteObject(report, Path.Combine(outputDirectory, "fxap-pre-encryption-transform.json"));

        var md = new StringBuilder();
        md.AppendLine("# CTB FXAP Lab - V2B Pre-encryption Transform Analysis");
        md.AppendLine();
        md.AppendLine($"- Classification: **{report.Classification}**");
        md.AppendLine($"- Matched pairs: {report.MatchedPairs}");
        md.AppendLine($"- Payload/open slope: {report.PayloadVsOpenSlope:F9}");
        md.AppendLine($"- Payload/open intercept: {report.PayloadVsOpenIntercept:F3}");
        md.AppendLine($"- Payload/open R^2: {report.PayloadVsOpenR2:F9}");
        md.AppendLine();

        if (report.BestAggregateCandidate is not null)
        {
            var best = report.BestAggregateCandidate;
            md.AppendLine("## Best built-in size model");
            md.AppendLine();
            md.AppendLine($"- Candidate: {best.Name}");
            md.AppendLine($"- Assumed tail overhead: {best.AssumedTailOverhead}");
            md.AppendLine($"- Mean absolute delta: {best.MeanAbsoluteDelta:F3}");
            md.AppendLine($"- Maximum absolute delta: {best.MaxAbsoluteDelta}");
            md.AppendLine($"- Exact matches: {best.ExactMatches}/{best.PairCount}");
            md.AppendLine();
        }

        md.AppendLine("## Top aggregate candidates");
        md.AppendLine();
        md.AppendLine("| Candidate | Tail | Pairs | Exact | Mean abs delta | Max abs delta | Mean signed delta |");
        md.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var item in report.AggregateCandidates.Take(20))
            md.AppendLine($"| {item.Name} | {item.AssumedTailOverhead} | {item.PairCount} | {item.ExactMatches} | {item.MeanAbsoluteDelta:F3} | {item.MaxAbsoluteDelta} | {item.MeanSignedDelta:F3} |");

        md.AppendLine();
        md.AppendLine("## Per-pair best candidates");
        md.AppendLine();
        md.AppendLine("| File | Open | Payload | Best candidate | Tail | Candidate size | Delta |");
        md.AppendLine("|---|---:|---:|---|---:|---:|---:|");
        foreach (var pair in report.Pairs)
        {
            var best = pair.BestCandidate;
            if (best is null) continue;
            md.AppendLine($"| {pair.FileName} | {pair.OpenSize} | {pair.PayloadSize} | {best.Name} | {best.AssumedTailOverhead} | {best.CandidateSize} | {best.PayloadDelta} |");
        }

        File.WriteAllText(
            Path.Combine(outputDirectory, "fxap-pre-encryption-transform.md"),
            md.ToString());
    }

    public static void WriteChunkedTransformReport(ChunkedTransformReport report, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        WriteObject(report, Path.Combine(outputDirectory, "fxap-chunked-transform.json"));

        var md = new StringBuilder();
        md.AppendLine("# CTB FXAP Lab - V2C Chunked/Page Transform Analysis");
        md.AppendLine();
        md.AppendLine($"- Classification: **{report.Classification}**");
        md.AppendLine($"- Matched pairs: {report.MatchedPairs}");
        md.AppendLine();

        if (report.BestAggregateCandidate is not null)
        {
            var best = report.BestAggregateCandidate;
            md.AppendLine("## Best aggregate candidate");
            md.AppendLine();
            md.AppendLine($"- Model: {best.Model}");
            md.AppendLine($"- Codec: {best.Codec}");
            md.AppendLine($"- Level: {best.Level}");
            md.AppendLine($"- Chunk size: {best.ChunkSize}");
            md.AppendLine($"- Per-chunk overhead: {best.PerChunkOverhead}");
            md.AppendLine($"- Global tail: {best.GlobalTail}");
            md.AppendLine($"- Mean absolute delta: {best.MeanAbsoluteDelta:F3}");
            md.AppendLine($"- Maximum absolute delta: {best.MaxAbsoluteDelta}");
            md.AppendLine($"- Exact matches: {best.ExactMatches}/{best.PairCount}");
            md.AppendLine();
        }

        md.AppendLine("## Top aggregate candidates");
        md.AppendLine();
        md.AppendLine("| Model | Codec | Level | Chunk | Per-chunk | Tail | Exact | MAD | Max | Mean signed |");
        md.AppendLine("|---|---|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var item in report.AggregateCandidates.Take(30))
            md.AppendLine($"| {item.Model} | {item.Codec} | {item.Level} | {item.ChunkSize} | {item.PerChunkOverhead} | {item.GlobalTail} | {item.ExactMatches}/{item.PairCount} | {item.MeanAbsoluteDelta:F3} | {item.MaxAbsoluteDelta} | {item.MeanSignedDelta:F3} |");

        md.AppendLine();
        md.AppendLine("## Per-pair best candidates");
        md.AppendLine();
        md.AppendLine("| File | Payload | Model | Codec | Level | Chunk | Count | Per-chunk | Tail | Delta |");
        md.AppendLine("|---|---:|---|---|---|---:|---:|---:|---:|---:|");
        foreach (var pair in report.Pairs)
        {
            var best = pair.BestCandidate;
            if (best is null) continue;
            md.AppendLine($"| {pair.FileName} | {pair.PayloadSize} | {best.Model} | {best.Codec} | {best.Level} | {best.ChunkSize} | {best.ChunkCount} | {best.PerChunkOverhead} | {best.GlobalTail} | {best.PayloadDelta} |");
        }

        File.WriteAllText(
            Path.Combine(outputDirectory, "fxap-chunked-transform.md"),
            md.ToString());
    }

    public static void WriteObject<T>(T value, string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOptions));
}
