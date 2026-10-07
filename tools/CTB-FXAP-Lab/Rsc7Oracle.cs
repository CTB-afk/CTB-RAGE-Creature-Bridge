using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;

namespace CTB.FXAPLab;

internal static class Rsc7Oracle
{
    private const uint Rsc7Magic = 0x37435352;

    public static Rsc7Inspection Inspect(string path, string? codeXOracleExe = null)
    {
        var result = new Rsc7Inspection { Path = Path.GetFullPath(path) };
        try
        {
            var data = File.ReadAllBytes(path);
            result.Size = data.LongLength;
            result.Sha256 = Utility.Sha256(data);

            if (data.Length < 16)
            {
                result.Error = "File is smaller than the 16-byte RSC7 header.";
                return FinalizeClassification(result);
            }

            result.MagicValid = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0, 4)) == Rsc7Magic;
            result.Version = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4, 4));
            result.VirtualFlags = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8, 4));
            result.PhysicalFlags = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(12, 4));
            result.VirtualSize = GetSizeFromFlags(result.VirtualFlags);
            result.PhysicalSize = GetSizeFromFlags(result.PhysicalFlags);
            result.ExpectedDecompressedSize = checked(result.VirtualSize + result.PhysicalSize);
            result.CompressedEntropyBitsPerByte = Utility.ShannonEntropy(data.AsSpan(16));

            if (!result.MagicValid)
            {
                result.Error = "RSC7 magic is missing.";
                return FinalizeClassification(result);
            }

            try
            {
                var decompressed = Decompress(data.AsSpan(16));
                result.DecompressionPass = true;
                result.DecompressedSize = decompressed.Length;
                result.DecompressedSha256 = Utility.Sha256(decompressed);
                result.DecompressedEntropyBitsPerByte = Utility.ShannonEntropy(decompressed);
                result.PageSizeContractPass = result.DecompressedSize == result.ExpectedDecompressedSize;

                CollectPointerDiagnostics(
                    decompressed,
                    result.VirtualSize,
                    result.PhysicalSize,
                    out var virtualCandidates,
                    out var virtualInvalid,
                    out var physicalCandidates,
                    out var physicalInvalid);

                result.VirtualPointerCandidates = virtualCandidates;
                result.VirtualPointerCandidatesOutOfRange = virtualInvalid;
                result.PhysicalPointerCandidates = physicalCandidates;
                result.PhysicalPointerCandidatesOutOfRange = physicalInvalid;
            }
            catch (Exception ex)
            {
                result.DecompressionPass = false;
                result.Error = $"DEFLATE failed: {ex.Message}";
            }

            result.BuiltInStructuralPass =
                result.MagicValid &&
                result.DecompressionPass &&
                result.ExpectedDecompressedSize > 0 &&
                result.PageSizeContractPass;

            if (!string.IsNullOrWhiteSpace(codeXOracleExe))
                result.CodeX = RunCodeXOracle(codeXOracleExe, result.Path);

            return FinalizeClassification(result);
        }
        catch (Exception ex)
        {
            result.Error = ex.ToString();
            return FinalizeClassification(result);
        }
    }

    public static int GetSizeFromFlags(uint flags)
    {
        var s0 = ((flags >> 27) & 0x1) << 0;
        var s1 = ((flags >> 26) & 0x1) << 1;
        var s2 = ((flags >> 25) & 0x1) << 2;
        var s3 = ((flags >> 24) & 0x1) << 3;
        var s4 = ((flags >> 17) & 0x7F) << 4;
        var s5 = ((flags >> 11) & 0x3F) << 5;
        var s6 = ((flags >> 7) & 0xF) << 6;
        var s7 = ((flags >> 5) & 0x3) << 7;
        var s8 = ((flags >> 4) & 0x1) << 8;
        var shift = (int)(flags & 0xF);
        var baseSize = 0x200L << shift;
        var size = baseSize * (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8);
        if (size > int.MaxValue) throw new InvalidDataException($"RSC7 page flags resolve to unsupported size {size}.");
        return (int)size;
    }

    public static byte[] Decompress(ReadOnlySpan<byte> compressed)
    {
        using var input = new MemoryStream(compressed.ToArray(), writable: false);
        using var inflater = new DeflateStream(input, CompressionMode.Decompress, leaveOpen: false);
        using var output = new MemoryStream();
        inflater.CopyTo(output);
        return output.ToArray();
    }

    public static byte[] Compress(ReadOnlySpan<byte> uncompressed)
    {
        using var output = new MemoryStream();
        using (var deflater = new DeflateStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
            deflater.Write(uncompressed);
        return output.ToArray();
    }

    private static void CollectPointerDiagnostics(
        ReadOnlySpan<byte> data,
        int virtualSize,
        int physicalSize,
        out int virtualCandidates,
        out int virtualInvalid,
        out int physicalCandidates,
        out int physicalInvalid)
    {
        virtualCandidates = 0;
        virtualInvalid = 0;
        physicalCandidates = 0;
        physicalInvalid = 0;

        for (var offset = 0; offset + 8 <= data.Length; offset += 8)
        {
            var value = BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(offset, 8));
            if ((value & 0xF0000000UL) == 0x50000000UL)
            {
                virtualCandidates++;
                var relative = value & 0x0FFFFFFFUL;
                if (relative >= (ulong)Math.Max(virtualSize, 0)) virtualInvalid++;
            }
            else if ((value & 0xF0000000UL) == 0x60000000UL)
            {
                physicalCandidates++;
                var relative = value & 0x1FFFFFFFUL;
                if (relative >= (ulong)Math.Max(physicalSize, 0)) physicalInvalid++;
            }
        }
    }

    private static CodeXOracleResult RunCodeXOracle(string exePath, string inputPath)
    {
        var result = new CodeXOracleResult { Requested = true };
        exePath = Path.GetFullPath(exePath);

        if (!File.Exists(exePath))
        {
            result.Error = $"CodeX oracle executable not found: {exePath}";
            result.Classification = "NOT_FOUND";
            return result;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("--input");
            psi.ArgumentList.Add(inputPath);

            using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start CodeX oracle process.");
            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            result.Executed = true;
            result.StandardError = string.IsNullOrWhiteSpace(stderr) ? null : stderr.Trim();

            if (process.ExitCode != 0)
            {
                result.Pass = false;
                result.Classification = "PROCESS_FAIL";
                result.Error = string.IsNullOrWhiteSpace(stdout) ? $"Exit code {process.ExitCode}." : stdout.Trim();
                return result;
            }

            var parsed = JsonSerializer.Deserialize<CodeXOracleResult>(
                stdout,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed is null)
            {
                result.Pass = false;
                result.Classification = "INVALID_JSON";
                result.Error = "CodeX oracle returned no parseable JSON.";
                return result;
            }

            parsed.Requested = true;
            parsed.Executed = true;
            parsed.StandardError = string.IsNullOrWhiteSpace(stderr) ? parsed.StandardError : stderr.Trim();
            return parsed;
        }
        catch (Exception ex)
        {
            result.Pass = false;
            result.Classification = "EXECUTION_ERROR";
            result.Error = ex.Message;
            return result;
        }
    }

    private static Rsc7Inspection FinalizeClassification(Rsc7Inspection result)
    {
        result.Classification =
            !result.BuiltInStructuralPass ? "INVALID_RSC7" :
            result.CodeX is null ? "STRUCTURAL_RSC7_PASS" :
            result.CodeX.Pass ? "CODEX_SEMANTIC_PASS" :
            "CODEX_SEMANTIC_FAIL";
        return result;
    }
}
