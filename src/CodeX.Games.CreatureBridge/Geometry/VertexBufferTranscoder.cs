using CodeX.Core.Engine;
using System;

namespace CodeX.Games.CreatureBridge.Geometry
{
    public static class VertexBufferTranscoder
    {
        /// <summary>
        /// Converts a CodeX mesh buffer to a GTA-friendly interleaved buffer while preserving
        /// canonical engine formats and semantics byte-for-byte per element.
        /// </summary>
        public static byte[] ToInterleaved(Mesh source, out VertexLayout targetLayout)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (source.VertexLayout == null) throw new InvalidOperationException("Source mesh has no vertex layout.");
            if (source.VertexData == null) throw new InvalidOperationException("Source mesh has no vertex data.");

            targetLayout = new VertexLayout(source.VertexLayout.Formats, source.VertexLayout.Semantics);
            targetLayout.NonInterleaved = false;
            var targetStride = targetLayout.Stride;
            var output = new byte[source.VertexCount * targetStride];

            var sourceRunning = 0;
            var targetRunning = 0;
            for (var e = 0; e < source.VertexLayout.ElementCount; e++)
            {
                var size = source.VertexLayout.GetElementStride(e);
                var sourceBase = source.VertexLayout.NonInterleaved ? sourceRunning * source.VertexCount : sourceRunning;
                var targetBase = targetRunning;
                for (var v = 0; v < source.VertexCount; v++)
                {
                    var src = source.VertexLayout.NonInterleaved
                        ? sourceBase + (v * size)
                        : sourceBase + (v * source.VertexStride);
                    var dst = targetBase + (v * targetStride);
                    Buffer.BlockCopy(source.VertexData, src, output, dst, size);
                }
                sourceRunning += size;
                targetRunning += size;
            }

            return output;
        }
    }
}
