using CodeX.Core.Engine;
using CodeX.Games.GTA5.RSC7;
using System;
using System.Collections.Generic;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Normalizes RDR2 vertex semantics into GTA V's fixed GTAV1 declaration.
    ///
    /// Important cross-game rule:
    /// GTA V cannot directly encode every indexed RDR2 semantic. For example RDR2
    /// may contain TANGENT0 + TANGENT1 while GTAV1 has only one TANGENT slot.
    /// Unsupported extra semantics are preserved losslessly as auxiliary channels
    /// for later material/fur/baking translation; they are never silently re-labelled.
    ///
    /// RDR2 may also expose up to four BLENDWEIGHTS / BLENDINDICES sets. These are
    /// omitted from the raw copy and collapsed later into GTA's single skin set by
    /// the skin remapper/writer.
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
            var auxiliaries = new List<AuxiliaryVertexChannel>();
            var warnings = new List<string>();
            var sourceRunning = 0;
            var skinWeightSets = 0;
            var skinIndexSets = 0;

            for (var i = 0; i < sourceLayout.ElementCount; i++)
            {
                var semantic = (int)((sourceLayout.Semantics >> (i * 4)) & 0x7);
                var occurrence = counts[semantic]++;
                var sourceFormat = sourceLayout.GetElementFormat(i);
                var sourceSize = VertexElementFormats.GetSizeInBytes(sourceFormat);
                if (sourceFormat == VertexElementFormat.None || sourceSize <= 0)
                    throw new NotSupportedException(
                        $"Unsupported RDR2 vertex element format at element {i}: {sourceFormat}.");

                var sourceBaseOffset = sourceLayout.NonInterleaved
                    ? sourceRunning * source.VertexCount
                    : sourceRunning;
                sourceRunning += sourceSize;

                if (semantic == VertexSkinAccessor.BlendWeightsSemantic)
                {
                    skinWeightSets++;
                    continue;
                }

                if (semantic == VertexSkinAccessor.BlendIndicesSemantic)
                {
                    skinIndexSets++;
                    continue;
                }

                if (!TryGetGtaSlot(semantic, occurrence, out var gtaSlot))
                {
                    var auxiliary = CaptureAuxiliary(
                        source,
                        i,
                        semantic,
                        occurrence,
                        sourceFormat,
                        sourceSize,
                        sourceBaseOffset);

                    auxiliaries.Add(auxiliary);
                    warnings.Add(
                        $"RDR2 {SemanticName(semantic)}{occurrence} ({sourceFormat}) is not directly " +
                        $"representable by GTA V GTAV1; preserved as auxiliary channel for later translation.");
                    continue;
                }

                elements.Add(new ElementPlan
                {
                    SourceElementIndex = i,
                    Semantic = semantic,
                    Occurrence = occurrence,
                    SourceFormat = sourceFormat,
                    SourceSize = sourceSize,
                    SourceBaseOffset = sourceBaseOffset,
                    GtaSlot = gtaSlot,
                    TargetFormat = GetGtaFormat(gtaSlot),
                });
            }

            if (skinWeightSets > 0 || skinIndexSets > 0)
            {
                if (skinWeightSets == 0 || skinIndexSets == 0)
                    throw new InvalidOperationException(
                        $"RDR2 skin semantic mismatch: {skinWeightSets} weight set(s), {skinIndexSets} index set(s).");
                if (skinWeightSets != skinIndexSets)
                    throw new InvalidOperationException(
                        $"RDR2 skin set mismatch: {skinWeightSets} weight set(s), {skinIndexSets} index set(s).");
                if (skinWeightSets > 4)
                    throw new NotSupportedException(
                        $"RDR2 geometry exposes {skinWeightSets} skin sets; expected at most 4.");

                elements.Add(new ElementPlan
                {
                    SourceElementIndex = -1,
                    Semantic = VertexSkinAccessor.BlendWeightsSemantic,
                    Occurrence = 0,
                    IsSyntheticSkin = true,
                    GtaSlot = 1,
                    TargetFormat = GetGtaFormat(1),
                });
                elements.Add(new ElementPlan
                {
                    SourceElementIndex = -1,
                    Semantic = VertexSkinAccessor.BlendIndicesSemantic,
                    Occurrence = 0,
                    IsSyntheticSkin = true,
                    GtaSlot = 2,
                    TargetFormat = GetGtaFormat(2),
                });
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
                throw new InvalidOperationException(
                    $"GTA target layout stride mismatch: layout={targetLayout.Stride}, planned={targetRunning}.");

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
                if (e.IsSyntheticSkin) continue;

                var targetSize = VertexElementFormats.GetSizeInBytes(e.TargetFormat);
                for (var v = 0; v < source.VertexCount; v++)
                {
                    var text = source.GetVertexElementString(
                        v,
                        e.SourceSize,
                        e.SourceBaseOffset,
                        e.SourceFormat);

                    if (string.IsNullOrWhiteSpace(text))
                        throw new NotSupportedException(
                            $"Cannot decode RDR2 vertex element {e.SourceElementIndex} " +
                            $"({e.SourceFormat}) for semantic {e.Semantic}.");

                    targetMesh.SetVertexElementString(
                        v,
                        targetSize,
                        e.TargetOffset,
                        e.TargetFormat,
                        text);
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
                SourceSkinSetCount = skinWeightSets,
                AuxiliaryChannels = auxiliaries,
                Warnings = warnings,
            };
        }

        private static AuxiliaryVertexChannel CaptureAuxiliary(
            Mesh source,
            int sourceElementIndex,
            int semantic,
            int occurrence,
            VertexElementFormat sourceFormat,
            int sourceSize,
            int sourceBaseOffset)
        {
            var raw = new byte[source.VertexCount * sourceSize];

            for (var v = 0; v < source.VertexCount; v++)
            {
                var sourceOffset = source.VertexLayout.NonInterleaved
                    ? sourceBaseOffset + (v * sourceSize)
                    : sourceBaseOffset + (v * source.VertexStride);

                Buffer.BlockCopy(
                    source.VertexData,
                    sourceOffset,
                    raw,
                    v * sourceSize,
                    sourceSize);
            }

            return new AuxiliaryVertexChannel
            {
                SourceElementIndex = sourceElementIndex,
                Semantic = semantic,
                SemanticName = SemanticName(semantic),
                Occurrence = occurrence,
                Format = sourceFormat,
                ElementSize = sourceSize,
                VertexCount = source.VertexCount,
                RawData = raw,
            };
        }

        private static bool TryGetGtaSlot(int semantic, int occurrence, out int gtaSlot)
        {
            gtaSlot = -1;

            switch (semantic)
            {
                case 0 when occurrence == 0:
                    gtaSlot = 0;
                    return true;
                case 3 when occurrence == 0:
                    gtaSlot = 3;
                    return true;
                case 4 when occurrence < 2:
                    gtaSlot = 4 + occurrence;
                    return true;
                case 5 when occurrence < 8:
                    gtaSlot = 6 + occurrence;
                    return true;
                case 6 when occurrence == 0:
                    gtaSlot = 14;
                    return true;
                case 7 when occurrence == 0:
                    gtaSlot = 15;
                    return true;
                default:
                    return false;
            }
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

        private static string SemanticName(int semantic) => semantic switch
        {
            0 => "POSITION",
            1 => "BLENDWEIGHTS",
            2 => "BLENDINDICES",
            3 => "NORMAL",
            4 => "COLOR",
            5 => "TEXCOORD",
            6 => "TANGENT",
            7 => "BINORMAL",
            _ => "SEM" + semantic,
        };

        private sealed class ElementPlan
        {
            public int SourceElementIndex { get; set; }
            public int Semantic { get; set; }
            public int Occurrence { get; set; }
            public VertexElementFormat SourceFormat { get; set; }
            public int SourceSize { get; set; }
            public int SourceBaseOffset { get; set; }
            public bool IsSyntheticSkin { get; set; }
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
        public int SourceSkinSetCount { get; set; }

        /// <summary>
        /// RDR2 channels that GTAV1 cannot directly encode. Raw per-vertex data is
        /// preserved here so later material/fur translation can consume it.
        /// </summary>
        public List<AuxiliaryVertexChannel> AuxiliaryChannels { get; set; } = new();

        public List<string> Warnings { get; set; } = new();

        public bool RequiresMaterialAdaptation =>
            AuxiliaryChannels != null && AuxiliaryChannels.Count > 0;
    }

    public sealed class AuxiliaryVertexChannel
    {
        public int SourceElementIndex { get; set; }
        public int Semantic { get; set; }
        public string SemanticName { get; set; }
        public int Occurrence { get; set; }
        public VertexElementFormat Format { get; set; }
        public int ElementSize { get; set; }
        public int VertexCount { get; set; }
        public byte[] RawData { get; set; }

        public override string ToString() =>
            $"{SemanticName}{Occurrence}:{Format} ({VertexCount} vertices, {RawData?.Length ?? 0} bytes)";
    }
}
