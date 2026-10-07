namespace CTB.FXAPLab;

internal static class KnownPlaintextAnalyzer
{
    public static KnownPlaintextInspection Analyze(string openPath, string protectedPath)
    {
        var open = File.ReadAllBytes(openPath);
        var protectedBytes = File.ReadAllBytes(protectedPath);
        if (protectedBytes.Length < FxapParser.PayloadOffset)
            throw new InvalidDataException("Protected sample is smaller than the inferred FXAP header.");

        var payload = protectedBytes.AsSpan(FxapParser.PayloadOffset);
        var sampleLimit = Math.Min(64 * 1024, Math.Min(open.Length, payload.Length));
        var bestEntropy = double.MaxValue;
        var bestOffset = 0;
        var bestUnique = 256;

        for (var offset = 0; offset <= 128; offset++)
        {
            if (offset >= payload.Length || sampleLimit == 0) break;
            var count = Math.Min(sampleLimit, Math.Min(payload.Length - offset, open.Length));
            if (count <= 0) continue;

            var xor = new byte[count];
            for (var i = 0; i < count; i++) xor[i] = (byte)(open[i] ^ payload[offset + i]);

            var entropy = Utility.ShannonEntropy(xor);
            if (entropy < bestEntropy)
            {
                bestEntropy = entropy;
                bestOffset = offset;
                var seen = new bool[256];
                var unique = 0;
                foreach (var b in xor)
                {
                    if (seen[b]) continue;
                    seen[b] = true;
                    unique++;
                }
                bestUnique = unique;
            }
        }

        var containsMagic = Utility.IndexOf(payload, "RSC7"u8) >= 0;
        var prefixLength = Math.Min(16, open.Length);
        var containsPrefix = prefixLength > 0 && Utility.IndexOf(payload, open.AsSpan(0, prefixLength)) >= 0;
        var assessment =
            containsMagic || containsPrefix ? "PLAINTEXT_PATTERN_LEAK_OBSERVED" :
            bestEntropy < 2.0 || bestUnique <= 16 ? "SIMPLE_XOR_OR_LOW_COMPLEXITY_TRANSFORM_SUSPECTED" :
            "NO_SIMPLE_STATIC_RELATION_FOUND";

        return new KnownPlaintextInspection
        {
            OpenSize = open.LongLength,
            ProtectedSize = protectedBytes.LongLength,
            SizeDelta = protectedBytes.LongLength - open.LongLength,
            ProtectedPayloadEqualsOpenLength = payload.Length == open.Length,
            ContainsRsc7MagicInProtectedPayload = containsMagic,
            ContainsOpenPrefixInProtectedPayload = containsPrefix,
            BestXorOffset = bestOffset,
            BestXorEntropyBitsPerByte = bestEntropy == double.MaxValue ? 0.0 : bestEntropy,
            BestXorUniqueByteCount = bestUnique,
            XorBytesSampled = sampleLimit,
            StaticAssessment = assessment
        };
    }
}
