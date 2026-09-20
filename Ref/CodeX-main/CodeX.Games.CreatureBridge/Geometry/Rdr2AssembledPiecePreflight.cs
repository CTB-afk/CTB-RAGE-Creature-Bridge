using CodeX.Core.Engine;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Diagnostic/validation pass for an assembled RDR2 MetaPed Piece.
    /// Unsupported GTAV1 channels such as RDR2 TANGENT1 are considered structurally
    /// convertible when they are preserved as auxiliary channels by the adapter.
    /// </summary>
    public sealed class Rdr2AssembledPiecePreflight
    {
        public Rdr2AssembledPiecePreflightReport Run(Piece piece, Action<string> log = null)
        {
            if (piece == null) throw new ArgumentNullException(nameof(piece));

            var report = new Rdr2AssembledPiecePreflightReport();
            var lods = piece.Lods;
            if (lods == null)
                throw new InvalidOperationException("Assembled MetaPed Piece has no LOD collection.");

            for (var lodIndex = 0; lodIndex < lods.Length; lodIndex++)
            {
                var lod = lods[lodIndex];
                if (lod == null) continue;
                report.Lods++;

                var models = lod.Models;
                if (models == null) continue;

                for (var modelIndex = 0; modelIndex < models.Length; modelIndex++)
                {
                    var model = models[modelIndex];
                    if (model == null) continue;
                    report.Models++;

                    var modelType = model.GetType().FullName ?? model.GetType().Name;
                    var hasSkin = TryReadScalar(model, "HasSkin");
                    var boneMappingCount = TryCountMember(model, "BoneMapping");
                    var boneIdsCount = TryCountMember(model, "BoneIds");

                    var meshes = model.Meshes;
                    if (meshes == null) continue;

                    for (var meshIndex = 0; meshIndex < meshes.Length; meshIndex++)
                    {
                        var mesh = meshes[meshIndex];
                        if (mesh == null) continue;

                        report.Meshes++;
                        report.Vertices += mesh.VertexCount;

                        var item = new Rdr2AssembledMeshProbe
                        {
                            LodIndex = lodIndex,
                            ModelIndex = modelIndex,
                            MeshIndex = meshIndex,
                            ModelRuntimeType = modelType,
                            MeshRuntimeType = mesh.GetType().FullName ?? mesh.GetType().Name,
                            VertexCount = mesh.VertexCount,
                            VertexStride = mesh.VertexStride,
                            ElementCount = mesh.VertexLayout?.ElementCount ?? 0,
                            ModelHasSkin = hasSkin,
                            BoneMappingCount = boneMappingCount,
                            BoneIdsCount = boneIdsCount,
                            BlendWeightSets = VertexSkinAccessor.CountSemanticOccurrences(
                                mesh, VertexSkinAccessor.BlendWeightsSemantic),
                            BlendIndexSets = VertexSkinAccessor.CountSemanticOccurrences(
                                mesh, VertexSkinAccessor.BlendIndicesSemantic),
                        };

                        if (mesh is Rsc8DrawableGeometry geometry)
                        {
                            item.ShaderId = geometry.ShaderID;
                            item.ShaderHash = geometry.ShaderRef?.NameHash.ToString();
                        }

                        item.Layout = DescribeLayout(mesh);
                        report.Items.Add(item);

                        try
                        {
                            var gta = GtaVertexLayoutAdapter.Convert(mesh);
                            item.GtaStride = gta.VertexLayout?.Stride ?? 0;
                            item.GtaDeclarationFlags = gta.DeclarationFlags;
                            item.SourceSkinSetCount = gta.SourceSkinSetCount;
                            item.AuxiliaryChannelCount = gta.AuxiliaryChannels?.Count ?? 0;
                            item.RequiresMaterialAdaptation = gta.RequiresMaterialAdaptation;
                            item.AuxiliaryChannels = gta.AuxiliaryChannels == null
                                ? null
                                : string.Join(", ", gta.AuxiliaryChannels.Select(x => x.ToString()));
                            item.TranscodeSuccess = true;

                            report.TranscodeSuccesses++;
                            report.AuxiliaryChannelsPreserved += item.AuxiliaryChannelCount;
                            if (item.RequiresMaterialAdaptation)
                                report.MeshesRequiringMaterialAdaptation++;
                        }
                        catch (Exception ex)
                        {
                            item.Error = ex.Message;
                            report.Errors.Add(
                                $"LOD{lodIndex} M{modelIndex} Mesh{meshIndex}: {ex.Message}");
                        }

                        log?.Invoke(
                            $"[ASSEMBLED] LOD{lodIndex} M{modelIndex} Mesh{meshIndex}: " +
                            $"verts={item.VertexCount:N0}, stride={item.VertexStride}, elems={item.ElementCount}, " +
                            $"skinSets={item.BlendWeightSets}/{item.BlendIndexSets}, " +
                            $"BoneMapping={FormatNullable(item.BoneMappingCount)}, " +
                            $"BoneIds={FormatNullable(item.BoneIdsCount)}, " +
                            $"shader={FormatShader(item)}, " +
                            $"modelType={ShortType(item.ModelRuntimeType)}, " +
                            $"transcode={(item.TranscodeSuccess ? "YES" : "NO")}");

                        log?.Invoke($"[ASSEMBLED]   layout: {item.Layout}");

                        if (item.TranscodeSuccess)
                        {
                            log?.Invoke(
                                $"[ASSEMBLED]   GTA: stride={item.GtaStride}, " +
                                $"flags=0x{item.GtaDeclarationFlags:X8}, " +
                                $"sourceSkinSets={item.SourceSkinSetCount}, " +
                                $"aux={item.AuxiliaryChannelCount}, " +
                                $"materialAdapt={(item.RequiresMaterialAdaptation ? "YES" : "NO")}");

                            if (item.AuxiliaryChannelCount > 0)
                                log?.Invoke(
                                    $"[ASSEMBLED]   AUX preserved: {item.AuxiliaryChannels}");
                        }
                        else
                        {
                            log?.Invoke($"[ASSEMBLED]   ERROR: {item.Error}");
                        }
                    }
                }
            }

            report.Success =
                report.Meshes > 0 &&
                report.TranscodeSuccesses == report.Meshes &&
                report.Errors.Count == 0;

            log?.Invoke(
                $"[ASSEMBLED] Summary: lods={report.Lods:N0}, models={report.Models:N0}, " +
                $"meshes={report.Meshes:N0}, vertices={report.Vertices:N0}, " +
                $"GTAV1-transcode={report.TranscodeSuccesses:N0}/{report.Meshes:N0}, " +
                $"aux-preserved={report.AuxiliaryChannelsPreserved:N0}, " +
                $"material-adapt-meshes={report.MeshesRequiringMaterialAdaptation:N0}, " +
                $"success={(report.Success ? "YES" : "NO")}");

            return report;
        }

        private static string DescribeLayout(Mesh mesh)
        {
            var layout = mesh.VertexLayout;
            if (layout == null) return "(no layout)";

            var occurrences = new int[8];
            var elements = new List<string>();

            for (var i = 0; i < layout.ElementCount; i++)
            {
                var semantic = (int)((layout.Semantics >> (i * 4)) & 0x7);
                var occurrence = occurrences[semantic]++;
                var format = layout.GetElementFormat(i);
                elements.Add($"{SemanticName(semantic)}{occurrence}:{format}");
            }

            return string.Join(", ", elements);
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

        private static string TryReadScalar(object obj, string memberName)
        {
            var value = TryGetMemberValue(obj, memberName);
            return value?.ToString();
        }

        private static int? TryCountMember(object obj, string memberName)
        {
            var value = TryGetMemberValue(obj, memberName);
            if (value == null) return null;

            var items = TryGetMemberValue(value, "Items");
            if (items != null) value = items;

            if (value is Array array) return array.Length;
            if (value is ICollection collection) return collection.Count;

            var countProp = value.GetType().GetProperty(
                "Count",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            if (countProp?.GetValue(value) is int count)
                return count;

            return null;
        }

        private static object TryGetMemberValue(object obj, string memberName)
        {
            if (obj == null) return null;

            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var type = obj.GetType();

            var prop = type.GetProperty(memberName, flags);
            if (prop != null)
            {
                try { return prop.GetValue(obj); }
                catch { }
            }

            var field = type.GetField(memberName, flags);
            if (field != null)
            {
                try { return field.GetValue(obj); }
                catch { }
            }

            return null;
        }

        private static string FormatNullable(int? value) =>
            value.HasValue ? value.Value.ToString() : "n/a";

        private static string ShortType(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "(unknown)";
            var index = value.LastIndexOf('.');
            return index >= 0 ? value.Substring(index + 1) : value;
        }

        private static string FormatShader(Rdr2AssembledMeshProbe item)
        {
            if (item.ShaderId == null) return "n/a";
            return string.IsNullOrWhiteSpace(item.ShaderHash)
                ? $"id:{item.ShaderId}"
                : $"id:{item.ShaderId}/{item.ShaderHash}";
        }
    }

    public sealed class Rdr2AssembledPiecePreflightReport
    {
        public int Lods { get; set; }
        public int Models { get; set; }
        public int Meshes { get; set; }
        public long Vertices { get; set; }
        public int TranscodeSuccesses { get; set; }
        public int AuxiliaryChannelsPreserved { get; set; }
        public int MeshesRequiringMaterialAdaptation { get; set; }
        public bool Success { get; set; }
        public List<Rdr2AssembledMeshProbe> Items { get; } = new();
        public List<string> Errors { get; } = new();
    }

    public sealed class Rdr2AssembledMeshProbe
    {
        public int LodIndex { get; set; }
        public int ModelIndex { get; set; }
        public int MeshIndex { get; set; }
        public string ModelRuntimeType { get; set; }
        public string MeshRuntimeType { get; set; }
        public int VertexCount { get; set; }
        public int VertexStride { get; set; }
        public int ElementCount { get; set; }
        public string ModelHasSkin { get; set; }
        public int? BoneMappingCount { get; set; }
        public int? BoneIdsCount { get; set; }
        public int BlendWeightSets { get; set; }
        public int BlendIndexSets { get; set; }
        public string Layout { get; set; }
        public ushort? ShaderId { get; set; }
        public string ShaderHash { get; set; }
        public int GtaStride { get; set; }
        public uint GtaDeclarationFlags { get; set; }
        public int SourceSkinSetCount { get; set; }
        public int AuxiliaryChannelCount { get; set; }
        public string AuxiliaryChannels { get; set; }
        public bool RequiresMaterialAdaptation { get; set; }
        public bool TranscodeSuccess { get; set; }
        public string Error { get; set; }
    }
}
