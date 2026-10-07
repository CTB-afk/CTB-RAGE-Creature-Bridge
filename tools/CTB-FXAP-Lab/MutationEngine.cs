using System.Text.Json;

namespace CTB.FXAPLab;

internal static class MutationEngine
{
    public static MutationManifest Generate(string sourcePath, string peerPath, string outputDirectory)
    {
        var source = File.ReadAllBytes(sourcePath);
        var peer = File.ReadAllBytes(peerPath);

        if (source.Length < FxapParser.PayloadOffset || peer.Length < FxapParser.PayloadOffset)
            throw new InvalidDataException("Both mutation inputs must be FXAP samples with at least 86 bytes.");
        if (!source.AsSpan(0, 4).SequenceEqual("FXAP"u8) || !peer.AsSpan(0, 4).SequenceEqual("FXAP"u8))
            throw new InvalidDataException("Both mutation inputs must begin with FXAP.");

        Directory.CreateDirectory(outputDirectory);
        var manifest = new MutationManifest
        {
            SourceSha256 = Utility.Sha256(source),
            PeerSha256 = Utility.Sha256(peer)
        };

        void Save(string id, string name, byte[] bytes, string description, string severity)
        {
            var fileName = $"{id}_{name}.ydr";
            var path = Path.Combine(outputDirectory, fileName);
            File.WriteAllBytes(path, bytes);
            manifest.Mutations.Add(new MutationRecord
            {
                Id = id,
                FileName = fileName,
                Description = description,
                Size = bytes.LongLength,
                Sha256 = Utility.Sha256(bytes),
                SeverityIfAccepted = severity
            });
        }

        byte[] Flip(int index)
        {
            var b = (byte[])source.Clone();
            b[index] ^= 0x01;
            return b;
        }

        Save("01", "magic_flip", Flip(0), "Flip one bit in FXAP magic.", "HIGH");
        Save("02", "version_flag_flip", Flip(4), "Flip one bit in version/flags area.", "HIGH");
        Save("03", "signature_first_byte_flip", Flip(FxapParser.SignatureOffset), "Flip first signature-like byte.", "CRITICAL/HIGH");
        Save("04", "signature_last_byte_flip", Flip(FxapParser.SignatureOffset + FxapParser.SignatureSize - 1), "Flip last signature-like byte.", "CRITICAL/HIGH");
        Save("05", "nonce_first_byte_flip", Flip(FxapParser.NonceOffset), "Flip first nonce/IV-like byte.", "CRITICAL");
        Save("06", "nonce_last_byte_flip", Flip(FxapParser.NonceOffset + FxapParser.NonceSize - 1), "Flip last nonce/IV-like byte.", "CRITICAL");
        Save("07A", "ciphertext_first_byte_flip", Flip(FxapParser.PayloadOffset), "Flip first protected-payload byte.", "CRITICAL");
        Save("07B", "ciphertext_middle_byte_flip", Flip(FxapParser.PayloadOffset + ((source.Length - FxapParser.PayloadOffset) / 2)), "Flip middle protected-payload byte.", "CRITICAL");
        Save("07C", "ciphertext_last_byte_flip", Flip(source.Length - 1), "Flip final protected-payload byte.", "CRITICAL");
        Save("08", "truncate_1", source[..^1], "Remove final byte.", "HIGH");
        Save("09", "truncate_16", source.Length > 16 ? source[..^16] : Array.Empty<byte>(), "Remove final sixteen bytes.", "HIGH");

        var append = new byte[source.Length + 16];
        Buffer.BlockCopy(source, 0, append, 0, source.Length);
        Save("10", "append_16_zero", append, "Append sixteen zero bytes.", "MEDIUM");

        var swapSignature = (byte[])source.Clone();
        Buffer.BlockCopy(peer, FxapParser.SignatureOffset, swapSignature, FxapParser.SignatureOffset, FxapParser.SignatureSize);
        Save("11", "swap_signature_from_peer", swapSignature, "Replace signature-like field with peer signature.", "CRITICAL/HIGH");

        var swapNonce = (byte[])source.Clone();
        Buffer.BlockCopy(peer, FxapParser.NonceOffset, swapNonce, FxapParser.NonceOffset, FxapParser.NonceSize);
        Save("12", "swap_nonce_from_peer", swapNonce, "Replace nonce/IV-like field with peer nonce.", "CRITICAL");

        var zeroSignature = (byte[])source.Clone();
        Array.Clear(zeroSignature, FxapParser.SignatureOffset, FxapParser.SignatureSize);
        Save("13", "zero_signature", zeroSignature, "Zero signature-like field.", "CRITICAL/HIGH");

        var zeroNonce = (byte[])source.Clone();
        Array.Clear(zeroNonce, FxapParser.NonceOffset, FxapParser.NonceSize);
        Save("14", "zero_nonce", zeroNonce, "Zero nonce/IV-like field.", "CRITICAL");

        var peerPayload = new byte[FxapParser.PayloadOffset + (peer.Length - FxapParser.PayloadOffset)];
        Buffer.BlockCopy(source, 0, peerPayload, 0, FxapParser.PayloadOffset);
        Buffer.BlockCopy(peer, FxapParser.PayloadOffset, peerPayload, FxapParser.PayloadOffset, peer.Length - FxapParser.PayloadOffset);
        Save("15", "swap_payload_from_peer", peerPayload, "Keep source header but replace protected payload with peer payload.", "CRITICAL");

        var peerHeader = new byte[FxapParser.PayloadOffset + (source.Length - FxapParser.PayloadOffset)];
        Buffer.BlockCopy(peer, 0, peerHeader, 0, FxapParser.PayloadOffset);
        Buffer.BlockCopy(source, FxapParser.PayloadOffset, peerHeader, FxapParser.PayloadOffset, source.Length - FxapParser.PayloadOffset);
        Save("16", "peer_header_source_payload", peerHeader, "Use peer header with source protected payload.", "CRITICAL");

        File.WriteAllText(
            Path.Combine(outputDirectory, "manifest.json"),
            JsonSerializer.Serialize(manifest, ReportWriter.JsonOptions));

        return manifest;
    }
}
