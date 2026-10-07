using System.Numerics;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace CTB.FXAPLab;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
            {
                PrintHelp();
                return 0;
            }

            var command = args[0].ToLowerInvariant();
            var options = ParseOptions(args.Skip(1).ToArray());

            return command switch
            {
                "analyze" => RunAnalyze(options),
                "oracle" => RunOracle(options),
                "mutate" => RunMutate(options),
                "scan" => RunScan(options),
                "corpus" => RunCorpus(options),
                "transform" => RunTransform(options),
                "chunked" => RunChunked(options),
                "all" => RunAll(options),
                "selftest" => RunSelfTest(),
                _ => throw new ArgumentException($"Unknown command: {command}")
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[CTB-FXAP-Lab] ERROR: {ex.Message}");
            return 1;
        }
    }

    private static int RunAnalyze(Dictionary<string, string> options)
    {
        var openPath = Utility.RequireFile(options, "open");
        var protectedPath = Utility.RequireFile(options, "protected");
        var output = Utility.GetOutputDirectory(options, "ctb-fxap-analysis");
        var codeX = options.TryGetValue("codex-oracle", out var exe) ? Path.GetFullPath(exe) : null;

        var report = AnalyzePair(openPath, protectedPath, codeX);
        ReportWriter.WritePairReport(report, output);

        Console.WriteLine($"[CTB-FXAP-Lab] Analysis: {report.OverallClassification}");
        Console.WriteLine($"[CTB-FXAP-Lab] JSON: {Path.Combine(output, "fxap-analysis.json")}");
        Console.WriteLine($"[CTB-FXAP-Lab] Markdown: {Path.Combine(output, "fxap-analysis.md")}");
        return 0;
    }

    private static int RunOracle(Dictionary<string, string> options)
    {
        var path = Utility.RequireFile(options, "ydr");
        var codeX = options.TryGetValue("codex-oracle", out var exe) ? Path.GetFullPath(exe) : null;
        var result = Rsc7Oracle.Inspect(path, codeX);

        if (options.TryGetValue("output", out var output) && !string.IsNullOrWhiteSpace(output))
        {
            var full = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(full) ?? Environment.CurrentDirectory);
            ReportWriter.WriteObject(result, full);
        }

        Console.WriteLine(JsonSerializer.Serialize(result, ReportWriter.JsonOptions));
        return result.BuiltInStructuralPass ? 0 : 2;
    }

    private static int RunMutate(Dictionary<string, string> options)
    {
        var source = Utility.RequireFile(options, "protected");
        var peer = Utility.RequireFile(options, "peer");
        var output = Utility.GetOutputDirectory(options, "ctb-fxap-mutations");
        var manifest = MutationEngine.Generate(source, peer, output);
        Console.WriteLine($"[CTB-FXAP-Lab] Generated {manifest.Mutations.Count} mutations.");
        Console.WriteLine($"[CTB-FXAP-Lab] Manifest: {Path.Combine(output, "manifest.json")}");
        return manifest.Mutations.Count == 18 ? 0 : 3;
    }

    private static int RunScan(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("path", out var value) || string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Missing required option --path <file-or-directory>.");

        var full = Path.GetFullPath(value);
        IEnumerable<string> paths;
        if (File.Exists(full)) paths = new[] { full };
        else if (Directory.Exists(full)) paths = Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories);
        else throw new FileNotFoundException($"Path not found: {full}");

        var report = new FxapScanReport();
        foreach (var path in paths)
        {
            try
            {
                if (!FxapParser.LooksLikeFxap(path)) continue;
                var item = FxapParser.Inspect(path);
                report.Files.Add(new FxapScanRecord
                {
                    Path = item.Path,
                    Sha256 = item.Sha256,
                    NonceHex = item.NonceHex,
                    SignatureScalarCanonicalEd25519Shape = item.SignatureScalarCanonicalEd25519Shape,
                    PayloadSize = item.PayloadSize,
                    PayloadEntropyBitsPerByte = item.PayloadEntropyBitsPerByte
                });
            }
            catch
            {
            }
        }

        report.FxapFiles = report.Files.Count;
        var groups = report.Files.GroupBy(x => x.NonceHex, StringComparer.OrdinalIgnoreCase).ToList();
        report.UniqueNonces = groups.Count;
        report.DuplicateNonces = groups.Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        report.DuplicateNonceCount = report.Files.Count - report.UniqueNonces;

        if (options.TryGetValue("output", out var output) && !string.IsNullOrWhiteSpace(output))
        {
            var outPath = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath) ?? Environment.CurrentDirectory);
            ReportWriter.WriteObject(report, outPath);
        }

        Console.WriteLine(JsonSerializer.Serialize(report, ReportWriter.JsonOptions));
        return report.DuplicateNonceCount == 0 ? 0 : 4;
    }

    private static int RunCorpus(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("open-root", out var openRoot) || string.IsNullOrWhiteSpace(openRoot))
            throw new ArgumentException("Missing required option --open-root <directory>.");
        if (!options.TryGetValue("protected-root", out var protectedRoot) || string.IsNullOrWhiteSpace(protectedRoot))
            throw new ArgumentException("Missing required option --protected-root <directory>.");

        var output = Utility.GetOutputDirectory(options, "ctb-fxap-blackbox-corpus");
        var codeX = options.TryGetValue("codex-oracle", out var exe) ? Path.GetFullPath(exe) : null;
        var report = BlackBoxCorpusAnalyzer.Analyze(openRoot, protectedRoot, codeX);
        ReportWriter.WriteBlackBoxCorpusReport(report, output);

        Console.WriteLine($"[CTB-FXAP-Lab] Corpus classification: {report.Classification}");
        Console.WriteLine($"[CTB-FXAP-Lab] OPEN RSC7 files: {report.OpenRsc7Files}");
        Console.WriteLine($"[CTB-FXAP-Lab] Protected FXAP files: {report.ProtectedFxapFiles}");
        Console.WriteLine($"[CTB-FXAP-Lab] Matched pairs: {report.MatchedPairs}");
        Console.WriteLine($"[CTB-FXAP-Lab] Unique nonces: {report.UniqueNonces}/{report.ProtectedFxapFiles}");
        Console.WriteLine($"[CTB-FXAP-Lab] Duplicate nonce count: {report.DuplicateNonceCount}");
        Console.WriteLine($"[CTB-FXAP-Lab] Canonical Ed25519-shape signatures: {report.SignatureScalarCanonicalCount}/{report.ProtectedFxapFiles}");
        Console.WriteLine($"[CTB-FXAP-Lab] Cross-file duplicate payload blocks 16: {report.CrossFileDuplicatePayloadBlocks16}");
        Console.WriteLine($"[CTB-FXAP-Lab] Cross-file duplicate payload blocks 32: {report.CrossFileDuplicatePayloadBlocks32}");
        Console.WriteLine($"[CTB-FXAP-Lab] Weakness-signal pairs: {report.WeaknessSignalPairs}");
        Console.WriteLine($"[CTB-FXAP-Lab] Output: {output}");
        return 0;
    }

    private static int RunTransform(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("open-root", out var openRoot) || string.IsNullOrWhiteSpace(openRoot))
            throw new ArgumentException("Missing required option --open-root <directory>.");
        if (!options.TryGetValue("protected-root", out var protectedRoot) || string.IsNullOrWhiteSpace(protectedRoot))
            throw new ArgumentException("Missing required option --protected-root <directory>.");

        var output = Utility.GetOutputDirectory(options, "ctb-fxap-transform-analysis");
        var report = PreEncryptionTransformAnalyzer.Analyze(openRoot, protectedRoot);
        ReportWriter.WritePreEncryptionTransformReport(report, output);

        Console.WriteLine($"[CTB-FXAP-Lab] Transform classification: {report.Classification}");
        Console.WriteLine($"[CTB-FXAP-Lab] Matched pairs: {report.MatchedPairs}");
        Console.WriteLine($"[CTB-FXAP-Lab] payload ~= {report.PayloadVsOpenSlope:F9} * open + {report.PayloadVsOpenIntercept:F3}");
        Console.WriteLine($"[CTB-FXAP-Lab] size-model R^2: {report.PayloadVsOpenR2:F9}");
        if (report.BestAggregateCandidate is not null)
        {
            var b = report.BestAggregateCandidate;
            Console.WriteLine(
                $"[CTB-FXAP-Lab] Best built-in candidate: {b.Name} + tail {b.AssumedTailOverhead} " +
                $"MAD={b.MeanAbsoluteDelta:F3} max={b.MaxAbsoluteDelta} exact={b.ExactMatches}/{b.PairCount}");
        }
        Console.WriteLine($"[CTB-FXAP-Lab] Output: {output}");
        return 0;
    }

    private static int RunChunked(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("open-root", out var openRoot) || string.IsNullOrWhiteSpace(openRoot))
            throw new ArgumentException("Missing required option --open-root <directory>.");
        if (!options.TryGetValue("protected-root", out var protectedRoot) || string.IsNullOrWhiteSpace(protectedRoot))
            throw new ArgumentException("Missing required option --protected-root <directory>.");

        var output = Utility.GetOutputDirectory(options, "ctb-fxap-chunked-analysis");
        var report = ChunkedTransformAnalyzer.Analyze(openRoot, protectedRoot);
        ReportWriter.WriteChunkedTransformReport(report, output);

        Console.WriteLine($"[CTB-FXAP-Lab] Chunked classification: {report.Classification}");
        Console.WriteLine($"[CTB-FXAP-Lab] Matched pairs: {report.MatchedPairs}");
        if (report.BestAggregateCandidate is not null)
        {
            var b = report.BestAggregateCandidate;
            Console.WriteLine(
                $"[CTB-FXAP-Lab] Best chunked candidate: model={b.Model} codec={b.Codec} " +
                $"level={b.Level} chunk={b.ChunkSize} perChunk={b.PerChunkOverhead} tail={b.GlobalTail} " +
                $"MAD={b.MeanAbsoluteDelta:F3} max={b.MaxAbsoluteDelta} exact={b.ExactMatches}/{b.PairCount}");
        }
        Console.WriteLine($"[CTB-FXAP-Lab] Output: {output}");
        return 0;
    }

    private static int RunAll(Dictionary<string, string> options)
    {
        var openPath = Utility.RequireFile(options, "open");
        var protectedPath = Utility.RequireFile(options, "protected");
        var peerPath = Utility.RequireFile(options, "peer");
        var output = Utility.GetOutputDirectory(options, "ctb-fxap-lab-output");
        var codeX = options.TryGetValue("codex-oracle", out var exe) ? Path.GetFullPath(exe) : null;

        var analysisDir = Path.Combine(output, "analysis");
        var mutationDir = Path.Combine(output, "mutations");
        Directory.CreateDirectory(analysisDir);
        Directory.CreateDirectory(mutationDir);

        var report = AnalyzePair(openPath, protectedPath, codeX);
        ReportWriter.WritePairReport(report, analysisDir);
        var manifest = MutationEngine.Generate(protectedPath, peerPath, mutationDir);

        var codeXRequired = !string.IsNullOrWhiteSpace(codeX);
        var codeXPass = !codeXRequired || report.Open.CodeX?.Pass == true;
        var staticPass = string.Equals(
            report.OverallClassification,
            "STATIC_RESISTANT",
            StringComparison.Ordinal);

        Console.WriteLine($"[CTB-FXAP-Lab] Analysis: {report.OverallClassification}");
        Console.WriteLine($"[CTB-FXAP-Lab] RSC7 structural: {(report.Open.BuiltInStructuralPass ? "PASS" : "FAIL")}");
        Console.WriteLine(
            $"[CTB-FXAP-Lab] CodeX semantic: " +
            (report.Open.CodeX is null
                ? (codeXRequired ? "MISSING / FAIL" : "NOT REQUESTED")
                : $"{report.Open.CodeX.Classification} / pass={report.Open.CodeX.Pass}"));
        Console.WriteLine($"[CTB-FXAP-Lab] Known-plaintext: {report.KnownPlaintext.StaticAssessment}");
        Console.WriteLine($"[CTB-FXAP-Lab] Mutations generated: {manifest.Mutations.Count}/18");
        Console.WriteLine($"[CTB-FXAP-Lab] Output: {output}");

        if (manifest.Mutations.Count != 18) return 3;
        if (!report.Open.BuiltInStructuralPass) return 5;
        if (!codeXPass) return 6;
        if (!staticPass) return 7;
        return 0;
    }

    private static PairReport AnalyzePair(string openPath, string protectedPath, string? codeX)
    {
        var open = Rsc7Oracle.Inspect(openPath, codeX);
        var protectedInfo = FxapParser.Inspect(protectedPath);
        var known = KnownPlaintextAnalyzer.Analyze(openPath, protectedPath);

        var report = new PairReport
        {
            Open = open,
            Protected = protectedInfo,
            KnownPlaintext = known
        };

        if (open.BuiltInStructuralPass)
            report.Findings.Add("Open baseline passes the built-in RSC7 header/DEFLATE/page-size oracle.");
        if (open.CodeX?.Pass == true)
            report.Findings.Add("Open baseline also passes the CodeX semantic drawable oracle.");
        if (protectedInfo.MagicValid)
            report.Findings.Add("Protected sample has the expected FXAP magic and inferred 86-byte framing.");
        if (protectedInfo.DuplicateAlignedBlocks.Values.All(x => x == 0))
            report.Findings.Add("No duplicate aligned 8/16/32/64-byte protected-payload blocks were observed.");
        if (known.StaticAssessment == "NO_SIMPLE_STATIC_RELATION_FOUND")
            report.Findings.Add("Known-plaintext scan found no embedded RSC7/open prefix and no low-complexity XOR relation in tested offsets.");
        if (protectedInfo.SignatureScalarCanonicalEd25519Shape)
            report.Findings.Add("The 64-byte signature-like field has an Ed25519-canonical scalar shape; this is evidence, not proof of the signing algorithm.");

        report.OverallClassification =
            !open.BuiltInStructuralPass ? "INVALID_OPEN_BASELINE" :
            !protectedInfo.MagicValid ? "INVALID_PROTECTED_BASELINE" :
            known.StaticAssessment == "PLAINTEXT_PATTERN_LEAK_OBSERVED" ? "STATIC_LEAK_OBSERVED" :
            known.StaticAssessment == "SIMPLE_XOR_OR_LOW_COMPLEXITY_TRANSFORM_SUSPECTED" ? "STATIC_WEAKNESS_SUSPECTED" :
            "STATIC_RESISTANT";

        return report;
    }

    private static int RunSelfTest()
    {
        var temp = Path.Combine(Path.GetTempPath(), "ctb-fxap-lab-selftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);

        try
        {
            var raw = new byte[512];
            for (var i = 0; i < raw.Length; i++) raw[i] = (byte)(i & 0xFF);

            var compressed = Rsc7Oracle.Compress(raw);
            var rsc7 = new byte[16 + compressed.Length];
            BinaryPrimitives.WriteUInt32LittleEndian(rsc7.AsSpan(0, 4), 0x37435352);
            BinaryPrimitives.WriteUInt32LittleEndian(rsc7.AsSpan(4, 4), 165);
            BinaryPrimitives.WriteUInt32LittleEndian(rsc7.AsSpan(8, 4), 0x08000000);
            BinaryPrimitives.WriteUInt32LittleEndian(rsc7.AsSpan(12, 4), 0);
            Buffer.BlockCopy(compressed, 0, rsc7, 16, compressed.Length);

            var rscPath = Path.Combine(temp, "synthetic.ydr");
            File.WriteAllBytes(rscPath, rsc7);
            var oracle = Rsc7Oracle.Inspect(rscPath);
            if (!oracle.BuiltInStructuralPass || oracle.DecompressedSize != 512)
                throw new InvalidOperationException("Synthetic RSC7 oracle self-test failed.");

            byte[] MakeFxap()
            {
                var data = new byte[FxapParser.PayloadOffset + 1024];
                "FXAP"u8.CopyTo(data);
                RandomNumberGenerator.Fill(data.AsSpan(4));
                "FXAP"u8.CopyTo(data);
                return data;
            }

            var firstPath = Path.Combine(temp, "first.ydr");
            var secondPath = Path.Combine(temp, "second.ydr");
            File.WriteAllBytes(firstPath, MakeFxap());
            File.WriteAllBytes(secondPath, MakeFxap());

            var parsed = FxapParser.Inspect(firstPath);
            if (!parsed.MagicValid || parsed.PayloadSize != 1024)
                throw new InvalidOperationException("FXAP parser self-test failed.");

            // Ed25519 subgroup order l =
            // 2^252 + 27742317777372353535851937790883648493.
            // The S half of a canonical Ed25519 signature must satisfy S < l.
            var ed25519Order = BigInteger.Parse(
                "7237005577332262213973186563042994240857116359379907606001950938285454250989");

            var canonicalSignature = new byte[64];
            var canonicalScalar = ed25519Order - BigInteger.One;
            canonicalScalar.TryWriteBytes(
                canonicalSignature.AsSpan(32, 32),
                out _,
                isUnsigned: true,
                isBigEndian: false);

            if (!Utility.IsEd25519CanonicalScalarShape(canonicalSignature))
                throw new InvalidOperationException("Ed25519 canonical scalar lower-bound self-test failed.");

            var nonCanonicalSignature = new byte[64];
            ed25519Order.TryWriteBytes(
                nonCanonicalSignature.AsSpan(32, 32),
                out _,
                isUnsigned: true,
                isBigEndian: false);

            if (Utility.IsEd25519CanonicalScalarShape(nonCanonicalSignature))
                throw new InvalidOperationException("Ed25519 canonical scalar upper-bound self-test failed.");

            var mutationDir = Path.Combine(temp, "mutations");
            var manifest = MutationEngine.Generate(firstPath, secondPath, mutationDir);
            if (manifest.Mutations.Count != 18)
                throw new InvalidOperationException($"Mutation self-test expected 18 variants, got {manifest.Mutations.Count}.");

            Console.WriteLine("[CTB-FXAP-Lab] SELFTEST PASS");
            Console.WriteLine("[CTB-FXAP-Lab] RSC7 structural oracle PASS");
            Console.WriteLine("[CTB-FXAP-Lab] FXAP parser PASS");
            Console.WriteLine("[CTB-FXAP-Lab] Mutation count 18/18 PASS");
            return 0;
        }
        finally
        {
            try { Directory.Delete(temp, recursive: true); } catch { }
        }
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var token = args[i];
            if (!token.StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Unexpected argument: {token}");

            var key = token[2..];
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                result[key] = "true";
                continue;
            }
            result[key] = args[++i];
        }
        return result;
    }

    private static void PrintHelp()
    {
        Console.WriteLine($"""
CTB-FXAP-Lab v{VersionInfo.Version}

Authorized CTB-owned FiveM asset-protection research CLI.

Commands:
  analyze  --open <open.ydr> --protected <protected.ydr> [--codex-oracle <exe>] [--output <dir>]
  oracle   --ydr <candidate.ydr> [--codex-oracle <exe>] [--output <json>]
  mutate   --protected <protected.ydr> --peer <peer-protected.ydr> [--output <dir>]
  scan     --path <file-or-dir> [--output <json>]
  corpus   --open-root <dir> --protected-root <dir> [--codex-oracle <exe>] [--output <dir>]
  transform --open-root <dir> --protected-root <dir> [--output <dir>]
  chunked  --open-root <dir> --protected-root <dir> [--output <dir>]
  all      --open <open.ydr> --protected <protected.ydr> --peer <peer-protected.ydr>
           [--codex-oracle <exe>] [--output <dir>]
  selftest

STRUCTURAL_RSC7_PASS = header + DEFLATE + page-size consistency.
CODEX_SEMANTIC_PASS = CodeX drawable parsing also passed.
BREAK_CONFIRMED remains reserved for a future CodeX + CodeWalker dual-oracle proof.
""");
    }
}
