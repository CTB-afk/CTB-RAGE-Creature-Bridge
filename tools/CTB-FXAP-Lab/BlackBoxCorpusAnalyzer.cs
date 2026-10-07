using System.Security.Cryptography;
using System.Text;

namespace CTB.FXAPLab;

internal static class BlackBoxCorpusAnalyzer
{
    public static BlackBoxCorpusReport Analyze(string openRoot, string protectedRoot, string? codeXOracleExe = null)
    {
        openRoot = Path.GetFullPath(openRoot);
        protectedRoot = Path.GetFullPath(protectedRoot);

        if (!Directory.Exists(openRoot))
            throw new DirectoryNotFoundException($"Open root not found: {openRoot}");
        if (!Directory.Exists(protectedRoot))
            throw new DirectoryNotFoundException($"Protected root not found: {protectedRoot}");

        var report = new BlackBoxCorpusReport { OpenRoot = openRoot, ProtectedRoot = protectedRoot };

        var openFiles = Directory.EnumerateFiles(openRoot, "*.ydr", SearchOption.AllDirectories)
            .Where(LooksLikeRsc7).ToList();
        var protectedFiles = Directory.EnumerateFiles(protectedRoot, "*.ydr", SearchOption.AllDirectories)
            .Where(FxapParser.LooksLikeFxap).ToList();

        report.OpenRsc7Files = openFiles.Count;
        report.ProtectedFxapFiles = protectedFiles.Count;

        var openByName = openFiles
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

        var fxap = new List<(string Path, FxapInspection Info, byte[] Bytes)>();
        foreach (var path in protectedFiles)
        {
            var bytes = File.ReadAllBytes(path);
            var info = FxapParser.Inspect(path);
            fxap.Add((path, info, bytes));

            report.VersionFlagGroups.TryGetValue(info.VersionFlagsHex, out var count);
            report.VersionFlagGroups[info.VersionFlagsHex] = count + 1;
            if (info.SignatureScalarCanonicalEd25519Shape) report.SignatureScalarCanonicalCount++;
        }

        report.UniqueNonces = fxap.Select(x => x.Info.NonceHex)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count();
        report.DuplicateNonces = fxap
            .GroupBy(x => x.Info.NonceHex, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        report.DuplicateNonceCount = report.ProtectedFxapFiles - report.UniqueNonces;
        report.DuplicateSignatures = fxap
            .GroupBy(x => x.Info.SignatureHex, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();

        report.CrossFileDuplicatePayloadBlocks16 = CountCrossFileDuplicatePayloadBlocks(fxap.Select(x => x.Bytes).ToList(), 16);
        report.CrossFileDuplicatePayloadBlocks32 = CountCrossFileDuplicatePayloadBlocks(fxap.Select(x => x.Bytes).ToList(), 32);

        foreach (var item in fxap.OrderBy(x => x.Path, StringComparer.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileName(item.Path)
                ?? throw new InvalidDataException($"Unable to resolve protected file name: {item.Path}");
            if (!openByName.TryGetValue(fileName, out var candidates) || candidates.Count != 1)
            {
                report.UnmatchedProtectedFiles.Add(item.Path);
                continue;
            }

            var openPath = candidates[0];
            var openBytes = File.ReadAllBytes(openPath);
            var payload = item.Bytes.AsSpan(FxapParser.PayloadOffset);
            var openInspection = Rsc7Oracle.Inspect(openPath, codeXOracleExe);
            var known = KnownPlaintextAnalyzer.Analyze(openPath, item.Path);

            byte[]? decompressed = null;
            if (openInspection.DecompressionPass && openBytes.Length > 16)
            {
                try { decompressed = Rsc7Oracle.Decompress(openBytes.AsSpan(16)); }
                catch { decompressed = null; }
            }

            var pair = new BlackBoxPairRecord
            {
                FileName = fileName,
                OpenPath = openPath,
                ProtectedPath = item.Path,
                OpenSha256 = Utility.Sha256(openBytes),
                ProtectedSha256 = item.Info.Sha256,
                OpenSize = openBytes.LongLength,
                ProtectedSize = item.Bytes.LongLength,
                PayloadSize = payload.Length,
                SizeDelta = item.Bytes.LongLength - openBytes.LongLength,
                PayloadToOpenRatio = openBytes.Length == 0 ? 0 : payload.Length / (double)openBytes.Length,
                OpenDecompressedSize = openInspection.DecompressedSize,
                PayloadToDecompressedRatio = openInspection.DecompressedSize == 0 ? 0 : payload.Length / (double)openInspection.DecompressedSize,
                VersionFlagsHex = item.Info.VersionFlagsHex,
                NonceHex = item.Info.NonceHex,
                SignatureScalarCanonicalEd25519Shape = item.Info.SignatureScalarCanonicalEd25519Shape,
                PayloadEntropyBitsPerByte = item.Info.PayloadEntropyBitsPerByte,
                Rsc7StructuralPass = openInspection.BuiltInStructuralPass,
                CodeXPass = openInspection.CodeX?.Pass,
                KnownPlaintextAssessment = known.StaticAssessment,
                BestXorOffset = known.BestXorOffset,
                BestXorEntropyBitsPerByte = known.BestXorEntropyBitsPerByte,
                BestXorUniqueByteCount = known.BestXorUniqueByteCount,
                CommonPrefixBytesOpenVsPayload = CommonPrefix(openBytes, payload),
                CommonSuffixBytesOpenVsPayload = CommonSuffix(openBytes, payload),
                AlignedOpenPayloadBlockCollisions16 = CountCrossSetBlockCollisions(openBytes, payload, 16),
                AlignedOpenPayloadBlockCollisions32 = CountCrossSetBlockCollisions(openBytes, payload, 32)
            };

            var nonce = Convert.FromHexString(item.Info.NonceHex);
            TestNonce(pair.NonceDerivationMatches, nonce, "sha256(open)[0:12]", SHA256.HashData(openBytes));
            TestNonce(pair.NonceDerivationMatches, nonce, "sha256(payload)[0:12]", SHA256.HashData(payload));
            TestNonce(pair.NonceDerivationMatches, nonce, "sha256(filename)[0:12]", SHA256.HashData(Encoding.UTF8.GetBytes(fileName)));
            if (decompressed is not null)
                TestNonce(pair.NonceDerivationMatches, nonce, "sha256(decompressed)[0:12]", SHA256.HashData(decompressed));

            var signature = item.Bytes.AsSpan(FxapParser.SignatureOffset, FxapParser.SignatureSize);
            TestSignatureHash(pair.SignatureRawHashMatches, signature, "sha512(open)", openBytes);
            TestSignatureHash(pair.SignatureRawHashMatches, signature, "sha512(payload)", payload);
            TestSignatureHash(pair.SignatureRawHashMatches, signature, "sha512(nonce+payload)", item.Bytes.AsSpan(FxapParser.NonceOffset));
            if (decompressed is not null)
                TestSignatureHash(pair.SignatureRawHashMatches, signature, "sha512(decompressed)", decompressed);

            var repeating = AnalyzeRepeatingXor(openBytes, payload, 64 * 1024, 64);
            pair.BestRepeatingXorPeriod = repeating.Period;
            pair.BestRepeatingXorMismatchRate = repeating.MismatchRate;
            report.Pairs.Add(pair);
        }

        report.MatchedPairs = report.Pairs.Count;
        report.AllSignatureScalarsCanonical =
            report.ProtectedFxapFiles > 0 &&
            report.SignatureScalarCanonicalCount == report.ProtectedFxapFiles;

        report.WeaknessSignalPairs = report.Pairs.Count(p =>
            p.KnownPlaintextAssessment != "NO_SIMPLE_STATIC_RELATION_FOUND" ||
            p.NonceDerivationMatches.Count > 0 ||
            p.SignatureRawHashMatches.Count > 0 ||
            p.BestRepeatingXorMismatchRate < 0.01 ||
            p.CommonPrefixBytesOpenVsPayload >= 16 ||
            p.CommonSuffixBytesOpenVsPayload >= 16 ||
            p.AlignedOpenPayloadBlockCollisions16 > 0);

        report.Classification =
            report.MatchedPairs == 0 ? "INSUFFICIENT_MATCHED_PAIRS" :
            report.DuplicateNonceCount > 0 ? "NONCE_REUSE_OBSERVED" :
            report.WeaknessSignalPairs > 0 ? "BLACKBOX_STATIC_WEAKNESS_SIGNAL" :
            "BLACKBOX_NO_STATIC_BREAK";

        return report;
    }

    private static bool LooksLikeRsc7(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 4) return false;
        Span<byte> magic = stackalloc byte[4];
        return stream.Read(magic) == 4 && magic.SequenceEqual("RSC7"u8);
    }

    private static void TestNonce(List<string> matches, ReadOnlySpan<byte> nonce, string label, ReadOnlySpan<byte> hash)
    {
        if (hash.Length >= nonce.Length && nonce.SequenceEqual(hash[..nonce.Length])) matches.Add(label);
    }

    private static void TestSignatureHash(List<string> matches, ReadOnlySpan<byte> signature, string label, ReadOnlySpan<byte> message)
    {
        if (signature.SequenceEqual(SHA512.HashData(message))) matches.Add(label);
    }

    private static int CommonPrefix(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        var n = Math.Min(a.Length, b.Length);
        var i = 0;
        while (i < n && a[i] == b[i]) i++;
        return i;
    }

    private static int CommonSuffix(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        var n = Math.Min(a.Length, b.Length);
        var i = 0;
        while (i < n && a[a.Length - 1 - i] == b[b.Length - 1 - i]) i++;
        return i;
    }

    private static int CountCrossSetBlockCollisions(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b, int blockSize)
    {
        if (a.Length < blockSize || b.Length < blockSize) return 0;
        var blocks = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i + blockSize <= a.Length; i += blockSize)
            blocks.Add(Convert.ToHexString(a.Slice(i, blockSize)));
        var collisions = 0;
        for (var i = 0; i + blockSize <= b.Length; i += blockSize)
            if (blocks.Contains(Convert.ToHexString(b.Slice(i, blockSize)))) collisions++;
        return collisions;
    }

    private static int CountCrossFileDuplicatePayloadBlocks(List<byte[]> files, int blockSize)
    {
        var owner = new Dictionary<string, int>(StringComparer.Ordinal);
        var duplicates = 0;
        for (var fileIndex = 0; fileIndex < files.Count; fileIndex++)
        {
            var file = files[fileIndex];
            if (file.Length <= FxapParser.PayloadOffset) continue;
            var payload = file.AsSpan(FxapParser.PayloadOffset);
            var perFile = new HashSet<string>(StringComparer.Ordinal);
            for (var offset = 0; offset + blockSize <= payload.Length; offset += blockSize)
                perFile.Add(Convert.ToHexString(payload.Slice(offset, blockSize)));
            foreach (var block in perFile)
            {
                if (owner.TryGetValue(block, out var previousOwner) && previousOwner != fileIndex) duplicates++;
                else owner[block] = fileIndex;
            }
        }
        return duplicates;
    }

    private static (int Period, double MismatchRate) AnalyzeRepeatingXor(ReadOnlySpan<byte> open, ReadOnlySpan<byte> payload, int sampleLimit, int maxPeriod)
    {
        var count = Math.Min(sampleLimit, Math.Min(open.Length, payload.Length));
        if (count < 2) return (0, 1.0);

        var xor = new byte[count];
        for (var i = 0; i < count; i++) xor[i] = (byte)(open[i] ^ payload[i]);

        var bestPeriod = 0;
        var bestRate = 1.0;
        for (var period = 1; period <= maxPeriod && period < xor.Length; period++)
        {
            var mismatches = 0;
            var compared = xor.Length - period;
            for (var i = period; i < xor.Length; i++)
                if (xor[i] != xor[i % period]) mismatches++;
            var rate = compared == 0 ? 1.0 : mismatches / (double)compared;
            if (rate < bestRate)
            {
                bestRate = rate;
                bestPeriod = period;
            }
        }
        return (bestPeriod, bestRate);
    }
}
