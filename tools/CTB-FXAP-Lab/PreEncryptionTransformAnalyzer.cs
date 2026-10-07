using System.IO.Compression;

namespace CTB.FXAPLab;

internal static class PreEncryptionTransformAnalyzer
{
    private static readonly int[] CandidateTailOverheads = [0, 16, 32, 64];

    public static PreEncryptionTransformReport Analyze(string openRoot, string protectedRoot)
    {
        openRoot = Path.GetFullPath(openRoot);
        protectedRoot = Path.GetFullPath(protectedRoot);

        if (!Directory.Exists(openRoot))
            throw new DirectoryNotFoundException($"Open root not found: {openRoot}");
        if (!Directory.Exists(protectedRoot))
            throw new DirectoryNotFoundException($"Protected root not found: {protectedRoot}");

        var report = new PreEncryptionTransformReport
        {
            OpenRoot = openRoot,
            ProtectedRoot = protectedRoot
        };

        var openFiles = Directory.EnumerateFiles(openRoot, "*.ydr", SearchOption.AllDirectories)
            .Where(LooksLikeRsc7)
            .Select(path => new
            {
                Path = path,
                Name = Path.GetFileName(path)
                    ?? throw new InvalidDataException($"Unable to resolve file name: {path}")
            })
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Path).ToList(),
                StringComparer.OrdinalIgnoreCase);

        var protectedFiles = Directory.EnumerateFiles(protectedRoot, "*.ydr", SearchOption.AllDirectories)
            .Where(FxapParser.LooksLikeFxap)
            .ToList();

        var aggregate = new Dictionary<(string Name, int Tail), AggregateAccumulator>();

        foreach (var protectedPath in protectedFiles.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileName(protectedPath)
                ?? throw new InvalidDataException($"Unable to resolve protected file name: {protectedPath}");

            if (!openFiles.TryGetValue(fileName, out var candidates) || candidates.Count != 1)
                continue;

            var openPath = candidates[0];
            var openBytes = File.ReadAllBytes(openPath);
            var protectedBytes = File.ReadAllBytes(protectedPath);
            if (openBytes.Length < 16 || protectedBytes.Length < FxapParser.PayloadOffset)
                continue;

            var payloadSize = protectedBytes.Length - FxapParser.PayloadOffset;
            var decompressed = Rsc7Oracle.Decompress(openBytes.AsSpan(16));

            var pair = new PreEncryptionTransformPair
            {
                FileName = fileName,
                OpenSize = openBytes.Length,
                OpenCompressedBodySize = openBytes.Length - 16,
                DecompressedSize = decompressed.Length,
                ProtectedSize = protectedBytes.Length,
                PayloadSize = payloadSize
            };

            var variants = BuildVariants(openBytes, decompressed);
            foreach (var variant in variants)
            {
                foreach (var tail in CandidateTailOverheads)
                {
                    var delta = payloadSize - (variant.Size + tail);
                    pair.Candidates.Add(new TransformSizeCandidate
                    {
                        Name = variant.Name,
                        CandidateSize = variant.Size,
                        AssumedTailOverhead = tail,
                        ExpectedPayloadSize = variant.Size + tail,
                        PayloadDelta = delta,
                        AbsoluteDelta = Math.Abs((long)delta),
                        Exact = delta == 0
                    });

                    var key = (variant.Name, tail);
                    if (!aggregate.TryGetValue(key, out var acc))
                    {
                        acc = new AggregateAccumulator(variant.Name, tail);
                        aggregate[key] = acc;
                    }
                    acc.Add(delta);
                }
            }

            pair.Candidates = pair.Candidates
                .OrderBy(x => x.AbsoluteDelta)
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .ThenBy(x => x.AssumedTailOverhead)
                .ToList();

            pair.BestCandidate = pair.Candidates.FirstOrDefault();
            report.Pairs.Add(pair);
        }

        report.MatchedPairs = report.Pairs.Count;

        if (report.Pairs.Count > 1)
        {
            var xs = report.Pairs.Select(x => (double)x.OpenSize).ToArray();
            var ys = report.Pairs.Select(x => (double)x.PayloadSize).ToArray();
            var regression = LinearRegression(xs, ys);
            report.PayloadVsOpenSlope = regression.Slope;
            report.PayloadVsOpenIntercept = regression.Intercept;
            report.PayloadVsOpenR2 = regression.R2;
        }

        report.AggregateCandidates = aggregate.Values
            .Select(x => x.ToResult())
            .OrderBy(x => x.MeanAbsoluteDelta)
            .ThenBy(x => x.MaxAbsoluteDelta)
            .ThenByDescending(x => x.ExactMatches)
            .ToList();

        report.BestAggregateCandidate = report.AggregateCandidates.FirstOrDefault();

        report.Classification =
            report.MatchedPairs == 0 ? "INSUFFICIENT_MATCHED_PAIRS" :
            report.BestAggregateCandidate is { ExactMatches: > 0 } best &&
            best.ExactMatches == report.MatchedPairs
                ? "EXACT_PRE_ENCRYPTION_SIZE_MODEL_FOUND"
                : report.BestAggregateCandidate is { MeanAbsoluteDelta: <= 64 }
                    ? "STRONG_PRE_ENCRYPTION_SIZE_MODEL"
                    : "NO_BUILTIN_PRE_ENCRYPTION_SIZE_MODEL";

        return report;
    }

    private static List<(string Name, int Size)> BuildVariants(byte[] openBytes, byte[] decompressed)
    {
        var variants = new List<(string Name, int Size)>
        {
            ("original-rsc7-whole", openBytes.Length),
            ("original-rsc7-body", openBytes.Length - 16)
        };

        foreach (var level in new[]
        {
            CompressionLevel.Fastest,
            CompressionLevel.Optimal,
            CompressionLevel.SmallestSize,
            CompressionLevel.NoCompression
        })
        {
            var suffix = level.ToString().ToLowerInvariant();

            var raw = CompressDeflate(decompressed, level);
            variants.Add(($"deflate-{suffix}", raw.Length));
            variants.Add(($"rsc7-header+deflate-{suffix}", 16 + raw.Length));

            var zlib = CompressZlib(decompressed, level);
            variants.Add(($"zlib-{suffix}", zlib.Length));

            var gzip = CompressGzip(decompressed, level);
            variants.Add(($"gzip-{suffix}", gzip.Length));

            var brotli = CompressBrotli(decompressed, level);
            variants.Add(($"brotli-{suffix}", brotli.Length));

            var wholeRaw = CompressDeflate(openBytes, level);
            variants.Add(($"deflate-whole-rsc7-{suffix}", wholeRaw.Length));

            var wholeZlib = CompressZlib(openBytes, level);
            variants.Add(($"zlib-whole-rsc7-{suffix}", wholeZlib.Length));
        }

        return variants;
    }

    private static byte[] CompressDeflate(ReadOnlySpan<byte> data, CompressionLevel level)
    {
        using var output = new MemoryStream();
        using (var stream = new DeflateStream(output, level, leaveOpen: true))
            stream.Write(data);
        return output.ToArray();
    }

    private static byte[] CompressZlib(ReadOnlySpan<byte> data, CompressionLevel level)
    {
        using var output = new MemoryStream();
        using (var stream = new ZLibStream(output, level, leaveOpen: true))
            stream.Write(data);
        return output.ToArray();
    }

    private static byte[] CompressGzip(ReadOnlySpan<byte> data, CompressionLevel level)
    {
        using var output = new MemoryStream();
        using (var stream = new GZipStream(output, level, leaveOpen: true))
            stream.Write(data);
        return output.ToArray();
    }

    private static byte[] CompressBrotli(ReadOnlySpan<byte> data, CompressionLevel level)
    {
        using var output = new MemoryStream();
        using (var stream = new BrotliStream(output, level, leaveOpen: true))
            stream.Write(data);
        return output.ToArray();
    }

    private static bool LooksLikeRsc7(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 4) return false;
        Span<byte> magic = stackalloc byte[4];
        return stream.Read(magic) == 4 && magic.SequenceEqual("RSC7"u8);
    }

    private static (double Slope, double Intercept, double R2) LinearRegression(double[] x, double[] y)
    {
        var n = x.Length;
        var meanX = x.Average();
        var meanY = y.Average();

        var ssXX = 0.0;
        var ssXY = 0.0;
        for (var i = 0; i < n; i++)
        {
            var dx = x[i] - meanX;
            ssXX += dx * dx;
            ssXY += dx * (y[i] - meanY);
        }

        if (ssXX == 0) return (0, meanY, 0);

        var slope = ssXY / ssXX;
        var intercept = meanY - slope * meanX;

        var ssTot = 0.0;
        var ssRes = 0.0;
        for (var i = 0; i < n; i++)
        {
            var predicted = slope * x[i] + intercept;
            var dy = y[i] - meanY;
            var residual = y[i] - predicted;
            ssTot += dy * dy;
            ssRes += residual * residual;
        }

        var r2 = ssTot == 0 ? 1.0 : 1.0 - (ssRes / ssTot);
        return (slope, intercept, r2);
    }

    private sealed class AggregateAccumulator
    {
        private long _sumAbs;
        private long _maxAbs;
        private long _sumSigned;
        private int _count;
        private int _exact;

        public AggregateAccumulator(string name, int tail)
        {
            Name = name;
            Tail = tail;
        }

        public string Name { get; }
        public int Tail { get; }

        public void Add(long delta)
        {
            var abs = Math.Abs(delta);
            _sumAbs += abs;
            _maxAbs = Math.Max(_maxAbs, abs);
            _sumSigned += delta;
            _count++;
            if (delta == 0) _exact++;
        }

        public TransformAggregateCandidate ToResult() => new()
        {
            Name = Name,
            AssumedTailOverhead = Tail,
            PairCount = _count,
            ExactMatches = _exact,
            MeanAbsoluteDelta = _count == 0 ? 0 : _sumAbs / (double)_count,
            MaxAbsoluteDelta = _maxAbs,
            MeanSignedDelta = _count == 0 ? 0 : _sumSigned / (double)_count
        };
    }
}
