using CodeX.Core.Engine;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Converts CodeX/RDR engine vertex semantics into GTA V's fixed GTAV1 declaration slots.
    /// RDR2 may use Half/Dec3N/etc. for a semantic that GTA stores as Float3/Float4/Float2.
    /// Skin weights and indices are intentionally left zero here because the GTA skin writer
    /// rewrites them after skeleton remapping.
    /// </summary>
    public static class GtaVertexLayoutAdapter
    {
        public static GtaVertexTranscodeResult Convert(Mesh source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (source.VertexLayout == null) throw new InvalidOperationException("Source mesh has no vertex layout.");
            if (source.VertexData == null) throw new InvalidOperationException("Source mesh has no vertex data.");

            var sourceLayout = source.VertexLayout;
            var counts = new int[8];
            var elements = new List<ElementPlan>();
            var sourceRunning = 0;

            for (var i = 0; i < sourceLayout.ElementCount; i++)
            {
                var semantic = (int)((sourceLayout.Semantics >> (i * 4)) & 0x7);
                var occurrence = counts[semantic]++;
                var sourceFormat = sourceLayout.GetElementFormat(i);
                var sourceSize = VertexElementFormats.GetSizeInBytes(sourceFormat);
                if (sourceFormat == VertexElementFormat.None || sourceSize <= 0)
                    throw new NotSupportedException($"Unsupported RDR2 vertex element format at element {i}: {sourceFormat}.");

                var gtaSlot = GetGtaSlot(semantic, occurrence);
                var targetFormat = GetGtaFormat(gtaSlot);
                elements.Add(new ElementPlan
                {
                    SourceElementIndex = i,
                    Semantic = semantic,
                    Occurrence = occurrence,
                    SourceFormat = sourceFormat,
                    SourceSize = sourceSize,
                    SourceBaseOffset = sourceLayout.NonInterleaved ? sourceRunning * source.VertexCount : sourceRunning,
                    GtaSlot = gtaSlot,
                    TargetFormat = targetFormat,
                });
                sourceRunning += sourceSize;
            }

            elements.Sort((a, b) => a.GtaSlot.CompareTo(b.GtaSlot));

            ulong formats = 0;
            ulong semantics = 0;
            uint declarationFlags = 0;
            var targetRunning = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                var e = elements[i];
                e.TargetElementIndex = i;
                e.TargetOffset = targetRunning;
                targetRunning += VertexElementFormats.GetSizeInBytes(e.TargetFormat);
                formats |= ((ulong)e.TargetFormat) << (i * 4);
                semantics |= ((ulong)e.Semantic) << (i * 4);
                declarationFlags |= 1u << e.GtaSlot;
            }

            var targetLayout = new VertexLayout(formats, semantics)
            {
                NonInterleaved = false,
            };
            if (targetLayout.Stride != targetRunning)
                throw new InvalidOperationException($"GTA target layout stride mismatch: layout={targetLayout.Stride}, planned={targetRunning}.");

            var output = new byte[source.VertexCount * targetLayout.Stride];
            var targetMesh = new Mesh
            {
                VertexLayout = targetLayout,
                VertexStride = targetLayout.Stride,
                VertexCount = source.VertexCount,
                VertexData = output,
                NonInterleaved = false,
            };

            foreach (var e in elements)
            {
                // These semantics are rewritten after source->target bone remapping.
                if (e.Semantic == VertexSkinAccessor.BlendWeightsSemantic ||
                    e.Semantic == VertexSkinAccessor.BlendIndicesSemantic)
                    continue;

                var targetSize = VertexElementFormats.GetSizeInBytes(e.TargetFormat);
                for (var v = 0; v < source.VertexCount; v++)
                {
                    var text = source.GetVertexElementString(v, e.SourceSize, e.SourceBaseOffset, e.SourceFormat);
                    if (string.IsNullOrWhiteSpace(text))
                        throw new NotSupportedException(
                            $"Cannot decode RDR2 vertex element {e.SourceElementIndex} ({e.SourceFormat}) for semantic {e.Semantic}.");
                    targetMesh.SetVertexElementString(v, targetSize, e.TargetOffset, e.TargetFormat, text);
                }
            }

            var declaration = new Rsc7VertexDeclaration
            {
                Flags = declarationFlags,
                Types = Rsc7VertexDeclarationTypes.GTAV1,
            };
            declaration.UpdateCountAndStride();

            var declarationLayout = declaration.GetEngineLayout();
            if (declarationLayout.Formats != targetLayout.Formats ||
                declarationLayout.Semantics != targetLayout.Semantics)
            {
                throw new InvalidOperationException(
                    $"Generated GTA declaration does not round-trip to the planned layout. " +
                    $"planned formats=0x{targetLayout.Formats:X}, semantics=0x{targetLayout.Semantics:X}; " +
                    $"actual formats=0x{declarationLayout.Formats:X}, semantics=0x{declarationLayout.Semantics:X}.");
            }

            return new GtaVertexTranscodeResult
            {
                VertexData = output,
                VertexLayout = targetLayout,
                Declaration = declaration,
                DeclarationFlags = declarationFlags,
            };
        }

        private static int GetGtaSlot(int semantic, int occurrence)
        {
            return semantic switch
            {
                0 when occurrence == 0 => 0,  // POSITION
                1 when occurrence == 0 => 1,  // BLENDWEIGHTS
                2 when occurrence == 0 => 2,  // BLENDINDICES
                3 when occurrence == 0 => 3,  // NORMAL
                4 when occurrence < 2 => 4 + occurrence, // COLOR0..1
                5 when occurrence < 8 => 6 + occurrence, // TEXCOORD0..7
                6 when occurrence == 0 => 14, // TANGENT
                7 when occurrence == 0 => 15, // BINORMAL
                _ => throw new NotSupportedException(
                    $"RDR2 semantic {semantic} occurrence {occurrence} exceeds GTA V GTAV1 declaration capacity."),
            };
        }

        private static VertexElementFormat GetGtaFormat(int gtaSlot)
        {
            return gtaSlot switch
            {
                0 => VertexElementFormat.Float3,
                1 or 2 or 4 or 5 => VertexElementFormat.Colour,
                3 => VertexElementFormat.Float3,
                >= 6 and <= 13 => VertexElementFormat.Float2,
                14 or 15 => VertexElementFormat.Float4,
                _ => throw new ArgumentOutOfRangeException(nameof(gtaSlot)),
            };
        }

        private sealed class ElementPlan
        {
            public int SourceElementIndex { get; set; }
            public int Semantic { get; set; }
            public int Occurrence { get; set; }
            public VertexElementFormat SourceFormat { get; set; }
            public int SourceSize { get; set; }
            public int SourceBaseOffset { get; set; }
            public int GtaSlot { get; set; }
            public VertexElementFormat TargetFormat { get; set; }
            public int TargetElementIndex { get; set; }
            public int TargetOffset { get; set; }
        }
    }

    public sealed class GtaVertexTranscodeResult
    {
        public byte[] VertexData { get; set; }
        public VertexLayout VertexLayout { get; set; }
        public Rsc7VertexDeclaration Declaration { get; set; }
        public uint DeclarationFlags { get; set; }
    }
}
