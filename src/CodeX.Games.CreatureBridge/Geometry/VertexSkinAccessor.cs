using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Core.Utilities;
using System;
using System.Numerics;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Reads/writes BLENDWEIGHTS / BLENDINDICES semantics from CodeX Mesh data.
    /// RDR2 can expose indexed sets (0..3); GTA V GTAV1 exposes one set.
    /// </summary>
    public static class VertexSkinAccessor
    {
        public const int BlendWeightsSemantic = 1;
        public const int BlendIndicesSemantic = 2;

        public static int CountSemanticOccurrences(Mesh mesh, int semantic)
        {
            var layout = mesh?.VertexLayout;
            if (layout == null) return 0;
            var count = 0;
            for (var i = 0; i < layout.ElementCount; i++)
            {
                var semanticValue = (int)((layout.Semantics >> (i * 4)) & 0x7);
                if (semanticValue == semantic) count++;
            }
            return count;
        }

        public static bool TryFindSemantic(Mesh mesh, int semantic, out VertexElementRef element)
            => TryFindSemantic(mesh, semantic, 0, out element);

        public static bool TryFindSemantic(Mesh mesh, int semantic, int occurrence, out VertexElementRef element)
        {
            element = default;
            if (occurrence < 0) return false;
            var layout = mesh?.VertexLayout;
            if (layout == null) return false;

            var runningOffset = 0;
            var found = 0;
            for (var i = 0; i < layout.ElementCount; i++)
            {
                var semanticValue = (int)((layout.Semantics >> (i * 4)) & 0x7);
                var format = layout.GetElementFormat(i);
                var size = VertexElementFormats.GetSizeInBytes(format);
                if (semanticValue == semantic)
                {
                    if (found == occurrence)
                    {
                        element = new VertexElementRef
                        {
                            ElementIndex = i,
                            Semantic = semanticValue,
                            SemanticOccurrence = found,
                            Format = format,
                            ElementSize = size,
                            BaseOffset = layout.NonInterleaved ? runningOffset * mesh.VertexCount : runningOffset,
                        };
                        return true;
                    }
                    found++;
                }
                runningOffset += size;
            }
            return false;
        }

        public static Vector4 ReadWeights(Mesh mesh, int vertexIndex, int occurrence = 0)
        {
            if (!TryFindSemantic(mesh, BlendWeightsSemantic, occurrence, out var e))
                throw new InvalidOperationException($"Mesh has no BLENDWEIGHTS semantic occurrence {occurrence}.");
            var offset = GetVertexOffset(mesh, vertexIndex, e);
            return e.Format switch
            {
                VertexElementFormat.Colour => ToNormalized(BufferUtil.ReadStruct<Colour>(mesh.VertexData, offset)),
                VertexElementFormat.UByte4 => ToNormalized(BufferUtil.ReadStruct<Colour>(mesh.VertexData, offset)),
                VertexElementFormat.Float4 => BufferUtil.ReadVector4(mesh.VertexData, offset),
                VertexElementFormat.Half4 => (Vector4)BufferUtil.ReadStruct<Half4>(mesh.VertexData, offset),
                _ => throw new NotSupportedException($"Unsupported BLENDWEIGHTS format in set {occurrence}: {e.Format}."),
            };
        }

        public static Int4 ReadIndices(Mesh mesh, int vertexIndex, int occurrence = 0)
        {
            if (!TryFindSemantic(mesh, BlendIndicesSemantic, occurrence, out var e))
                throw new InvalidOperationException($"Mesh has no BLENDINDICES semantic occurrence {occurrence}.");
            var offset = GetVertexOffset(mesh, vertexIndex, e);
            switch (e.Format)
            {
                case VertexElementFormat.Colour:
                case VertexElementFormat.UByte4:
                    var c = BufferUtil.ReadStruct<Colour>(mesh.VertexData, offset);
                    return new Int4(c.R, c.G, c.B, c.A);
                case VertexElementFormat.UShort2:
                    return new Int4(
                        BufferUtil.ReadUshort(mesh.VertexData, offset),
                        BufferUtil.ReadUshort(mesh.VertexData, offset + 2), 0, 0);
                default:
                    throw new NotSupportedException($"Unsupported BLENDINDICES format in set {occurrence}: {e.Format}.");
            }
        }

        public static void WriteWeights(Mesh mesh, int vertexIndex, Vector4 weights)
        {
            if (!TryFindSemantic(mesh, BlendWeightsSemantic, 0, out var e))
                throw new InvalidOperationException("Mesh has no BLENDWEIGHTS semantic.");
            var offset = GetVertexOffset(mesh, vertexIndex, e);
            weights = ClampNonNegative(weights);
            switch (e.Format)
            {
                case VertexElementFormat.Colour:
                case VertexElementFormat.UByte4:
                    var q = QuantizeWeights255(weights);
                    var c = new Colour(q.X, q.Y, q.Z, q.W);
                    BufferUtil.WriteStruct(mesh.VertexData, offset, ref c);
                    break;
                case VertexElementFormat.Float4:
                    BufferUtil.WriteVector4(mesh.VertexData, offset, ref weights);
                    break;
                case VertexElementFormat.Half4:
                    var h = new Half4(weights.X, weights.Y, weights.Z, weights.W);
                    BufferUtil.WriteStruct(mesh.VertexData, offset, ref h);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported BLENDWEIGHTS format: {e.Format}.");
            }
        }

        public static void WriteIndices(Mesh mesh, int vertexIndex, Int4 indices)
        {
            if (!TryFindSemantic(mesh, BlendIndicesSemantic, 0, out var e))
                throw new InvalidOperationException("Mesh has no BLENDINDICES semantic.");
            var offset = GetVertexOffset(mesh, vertexIndex, e);
            switch (e.Format)
            {
                case VertexElementFormat.Colour:
                case VertexElementFormat.UByte4:
                    EnsureByte(indices.X); EnsureByte(indices.Y); EnsureByte(indices.Z); EnsureByte(indices.W);
                    var c = new Colour((byte)indices.X, (byte)indices.Y, (byte)indices.Z, (byte)indices.W);
                    BufferUtil.WriteStruct(mesh.VertexData, offset, ref c);
                    break;
                case VertexElementFormat.UShort2:
                    if (indices.Z != 0 || indices.W != 0)
                        throw new InvalidOperationException("UShort2 BLENDINDICES cannot encode more than two influences.");
                    BufferUtil.WriteUshort(mesh.VertexData, offset, checked((ushort)indices.X));
                    BufferUtil.WriteUshort(mesh.VertexData, offset + 2, checked((ushort)indices.Y));
                    break;
                default:
                    throw new NotSupportedException($"Unsupported BLENDINDICES format: {e.Format}.");
            }
        }

        private static int GetVertexOffset(Mesh mesh, int vertexIndex, VertexElementRef e)
        {
            if (mesh.VertexData == null) throw new InvalidOperationException("Mesh has no vertex data.");
            if ((uint)vertexIndex >= (uint)mesh.VertexCount) throw new ArgumentOutOfRangeException(nameof(vertexIndex));
            return mesh.VertexLayout.NonInterleaved
                ? e.BaseOffset + (e.ElementSize * vertexIndex)
                : e.BaseOffset + (mesh.VertexStride * vertexIndex);
        }

        private static Vector4 ToNormalized(Colour c) => new(c.R / 255.0f, c.G / 255.0f, c.B / 255.0f, c.A / 255.0f);

        private static Vector4 ClampNonNegative(Vector4 v) => new(
            MathF.Max(0, v.X), MathF.Max(0, v.Y), MathF.Max(0, v.Z), MathF.Max(0, v.W));

        private static Int4 QuantizeWeights255(Vector4 weights)
        {
            var sum = weights.X + weights.Y + weights.Z + weights.W;
            if (sum <= 1e-8f) return new Int4(255, 0, 0, 0);
            weights /= sum;

            var scaled = new[] { weights.X * 255f, weights.Y * 255f, weights.Z * 255f, weights.W * 255f };
            var q = new int[4];
            var remainders = new float[4];
            var used = 0;
            for (var i = 0; i < 4; i++)
            {
                q[i] = (int)MathF.Floor(scaled[i]);
                remainders[i] = scaled[i] - q[i];
                used += q[i];
            }
            for (var n = used; n < 255; n++)
            {
                var best = 0;
                for (var i = 1; i < 4; i++) if (remainders[i] > remainders[best]) best = i;
                q[best]++;
                remainders[best] = -1;
            }
            return new Int4(q[0], q[1], q[2], q[3]);
        }

        private static void EnsureByte(int value)
        {
            if ((uint)value > byte.MaxValue) throw new InvalidOperationException($"Bone palette index {value} exceeds byte range.");
        }
    }

    public struct VertexElementRef
    {
        public int ElementIndex;
        public int Semantic;
        public int SemanticOccurrence;
        public VertexElementFormat Format;
        public int ElementSize;
        public int BaseOffset;
    }

    public readonly struct Int4
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;
        public readonly int W;
        public Int4(int x, int y, int z, int w) { X = x; Y = y; Z = z; W = w; }
        public int this[int index] => index switch { 0 => X, 1 => Y, 2 => Z, 3 => W, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
    }
}
