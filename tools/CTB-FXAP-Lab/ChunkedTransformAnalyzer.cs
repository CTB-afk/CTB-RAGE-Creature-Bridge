using System.IO.Compression;

namespace CTB.FXAPLab;

internal static class ChunkedTransformAnalyzer
{
    private static readonly int[] ChunkSizes = [4096, 8192, 16384, 32768, 65536, 131072, 262144];
    private static readonly int[] PerChunkOverheads = [0, 4, 8, 12, 16, 20, 24, 32];
    private static readonly int[] GlobalTails = [0, 16, 32, 64];

    public static ChunkedTransformReport Analyze(string openRoot, string protectedRoot)
    {
        openRoot = Path.GetFullPath(openRoot);
        protectedRoot = Path.GetFullPath(protectedRoot);

        if (!Directory.Exists(openRoot))
            throw new DirectoryNotFoundException($"Open root not found: {openRoot}");
        if (!Directory.Exists(protectedRoot))
            throw new DirectoryNotFoundException($"Protected root not found: {protectedRoot}");

        var report = new ChunkedTransformReport
        {
            OpenRoot = openRoot,
            ProtectedRoot = protectedRoot
        };

        var openByName = Directory.EnumerateFiles(openRoot, "*.ydr", SearchOption.AllDirectories)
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
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var aggregate = new Dictionary<string, ChunkAggregateAccumulator>(StringComparer.Ordinal);

        foreach (var protectedPath in protectedFiles)
        {
            var fileName = Path.GetFileName(protectedPath)
                ?? throw new InvalidDataException($"Unable to resolve protected file name: {protectedPath}");

            if (!openByName.TryGetValue(fileName, out var openCandidates) || openCandidates.Count != 1)
                continue;

            var openPath = openCandidates[0];
            var openBytes = File.ReadAllBytes(openPath);
            var protectedBytes = File.ReadAllBytes(protectedPath);
            if (openBytes.Length < 16 || protectedBytes.Length < FxapParser.PayloadOffset)
                continue;

            var rsc = Rsc7Oracle.Inspect(openPath);
            if (!rsc.BuiltInStructuralPass)
                continue;

            var raw = Rsc7Oracle.Decompress(openBytes.AsSpan(16));
            var payloadSize = protectedBytes.Length - FxapParser.PayloadOffset;

            var pair = new ChunkedTransformPair
            {
                FileName = fileName,
                OpenSize = openBytes.Length,
                PayloadSize = payloadSize,
                DecompressedSize = raw.Length,
                VirtualSize = rsc.VirtualSize,
                PhysicalSize = rsc.PhysicalSize
            };

            var bases = new List<ChunkBaseCandidate>();

            foreach (var codec in new[] { "deflate", "zlib", "brotli" })
            {
                foreach (var level in new[] { CompressionLevel.Fastest, CompressionLevel.Optimal, CompressionLevel.SmallestSize })
                {
                    foreach (var chunkSize in ChunkSizes)
                    {
                        var total = CompressChunks(raw, codec, level, chunkSize, out var count);
                        bases.Add(new ChunkBaseCandidate
                        {
                            Model = "fixed-chunks",
                            Codec = codec,
                            Level = level.ToString(),
                            ChunkSize = chunkSize,
                            ChunkCount = count,
                            BaseCompressedSize = total
                        });
                    }

                    if (rsc.VirtualSize > 0 && rsc.PhysicalSize > 0 &&
                        rsc.VirtualSize + rsc.PhysicalSize == raw.Length)
                    {
                        var virtualPart = raw.AsSpan(0, rsc.VirtualSize);
                        var physicalPart = raw.AsSpan(rsc.VirtualSize, rsc.PhysicalSize);
                        var total = CompressOne(virtualPart, codec, level).Length +
                                    CompressOne(physicalPart, codec, level).Length;

                        bases.Add(new ChunkBaseCandidate
                        {
                            Model = "virtual-physical-split",
                            Codec = codec,
                            Level = level.ToString(),
                            ChunkSize = 0,
                            ChunkCount = 2,
                            BaseCompressedSize = total
                        });
                    }
                }
            }

            foreach (var baseCandidate in bases)
            {
                foreach (var perChunk in PerChunkOverheads)
                {
                    foreach (var tail in GlobalTails)
                    {
                        var expected = checked(
                            baseCandidate.BaseCompressedSize +
                            baseCandidate.ChunkCount * perChunk +
                            tail);

                        var delta = payloadSize - expected;
                        var candidate = new ChunkedSizeCandidate
                        {
                            Model = baseCandidate.Model,
                            Codec = baseCandidate.Codec,
                            Level = baseCandidate.Level,
                            ChunkSize = baseCandidate.ChunkSize,
                            ChunkCount = baseCandidate.ChunkCount,
                            BaseCompressedSize = baseCandidate.BaseCompressedSize,
                            PerChunkOverhead = perChunk,
                            GlobalTail = tail,
                            ExpectedPayloadSize = expected,
                            PayloadDelta = delta,
                            AbsoluteDelta = Math.Abs((long)delta),
                            Exact = delta == 0
                        };
                        pair.Candidates.Add(candidate);

                        var key = CandidateKey(candidate);
                        if (!aggregate.TryGetValue(key, out var acc))
                        {
                            acc = new ChunkAggregateAccumulator(candidate);
                            aggregate[key] = acc;
                        }
                        acc.Add(delta);
                    }
                }
            }

            pair.Candidates = pair.Candidates
                .OrderBy(x => x.AbsoluteDelta)
                .ThenBy(x => x.Codec, StringComparer.Ordinal)
                .ThenBy(x => x.Model, StringComparer.Ordinal)
                .ThenBy(x => x.ChunkSize)
                .ThenBy(x => x.PerChunkOverhead)
                .ThenBy(x => x.GlobalTail)
                .ToList();

            pair.BestCandidate = pair.Candidates.FirstOrDefault();
            report.Pairs.Add(pair);
        }

        report.MatchedPairs = report.Pairs.Count;
        report.AggregateCandidates = aggregate.Values
            .Select(x => x.ToResult())
            .OrderBy(x => x.MeanAbsoluteDelta)
            .ThenBy(x => x.MaxAbsoluteDelta)
            .ThenByDescending(x => x.ExactMatches)
            .ToList();

        report.BestAggregateCandidate = report.AggregateCandidates.FirstOrDefault();

        if (report.MatchedPairs == 0)
        {
            report.Classification = "INSUFFICIENT_MATCHED_PAIRS";
        }
        else if (report.BestAggregateCandidate is { } exact &&
                 exact.ExactMatches == report.MatchedPairs)
        {
            report.Classification = "EXACT_CHUNKED_MODEL_FOUND";
        }
        else if (report.BestAggregateCandidate is { MeanAbsoluteDelta: <= 64, MaxAbsoluteDelta: <= 256 })
        {
            report.Classification = "STRONG_CHUNKED_MODEL";
        }
        else if (report.BestAggregateCandidate is { MeanAbsoluteDelta: <= 1024, MaxAbsoluteDelta: <= 4096 })
        {
            report.Classification = "CHUNKED_MODEL_SIGNAL";
        }
        else
        {
            report.Classification = "NO_BUILTIN_CHUNKED_MODEL";
        }

        return report;
    }

    private static int CompressChunks(
        ReadOnlySpan<byte> data,
        string codec,
        CompressionLevel level,
        int chunkSize,
        out int chunkCount)
    {
        var total = 0;
        chunkCount = 0;

        for (var offset = 0; offset < data.Length; offset += chunkSize)
        {
            var length = Math.Min(chunkSize, data.Length - offset);
            total = checked(total + CompressOne(data.Slice(offset, length), codec, level).Length);
            chunkCount++;
        }

        return total;
    }

    private static byte[] CompressOne(ReadOnlySpan<byte> data, string codec, CompressionLevel level)
    {
        using var output = new MemoryStream();

        Stream stream = codec switch
        {
            "deflate" => new DeflateStream(output, level, leaveOpen: true),
            "zlib" => new ZLibStream(output, level, leaveOpen: true),
            "brotli" => new BrotliStream(output, level, leaveOpen: true),
            _ => throw new ArgumentOutOfRangeException(nameof(codec), codec, "Unknown codec.")
        };

        using (stream)
            stream.Write(data);

        return output.ToArray();
    }

    private static string CandidateKey(ChunkedSizeCandidate c) =>
        string.Join("|",
            c.Model,
            c.Codec,
            c.Level,
            c.ChunkSize,
            c.PerChunkOverhead,
            c.GlobalTail);

    private static bool LooksLikeRsc7(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 4) return false;
        Span<byte> magic = stackalloc byte[4];
        return stream.Read(magic) == 4 && magic.SequenceEqual("RSC7"u8);
    }

    private sealed class ChunkBaseCandidate
    {
        public string Model { get; set; } = "";
        public string Codec { get; set; } = "";
        public string Level { get; set; } = "";
        public int ChunkSize { get; set; }
        public int ChunkCount { get; set; }
        public int BaseCompressedSize { get; set; }
    }

    private sealed class ChunkAggregateAccumulator
    {
        private long _sumAbs;
        private long _maxAbs;
        private long _sumSigned;
        private int _count;
        private int _exact;

        public ChunkAggregateAccumulator(ChunkedSizeCandidate sample)
        {
            Model = sample.Model;
            Codec = sample.Codec;
            Level = sample.Level;
            ChunkSize = sample.ChunkSize;
            PerChunkOverhead = sample.PerChunkOverhead;
            GlobalTail = sample.GlobalTail;
        }

        public string Model { get; }
        public string Codec { get; }
        public string Level { get; }
        public int ChunkSize { get; }
        public int PerChunkOverhead { get; }
        public int GlobalTail { get; }

        public void Add(long delta)
        {
            var abs = Math.Abs(delta);
            _sumAbs += abs;
            _maxAbs = Math.Max(_maxAbs, abs);
            _sumSigned += delta;
            _count++;
            if (delta == 0) _exact++;
        }

        public ChunkedAggregateCandidate ToResult() => new()
        {
            Model = Model,
            Codec = Codec,
            Level = Level,
            ChunkSize = ChunkSize,
            PerChunkOverhead = PerChunkOverhead,
            GlobalTail = GlobalTail,
            PairCount = _count,
            ExactMatches = _exact,
            MeanAbsoluteDelta = _count == 0 ? 0 : _sumAbs / (double)_count,
            MaxAbsoluteDelta = _maxAbs,
            MeanSignedDelta = _count == 0 ? 0 : _sumSigned / (double)_count
        };
    }
}
