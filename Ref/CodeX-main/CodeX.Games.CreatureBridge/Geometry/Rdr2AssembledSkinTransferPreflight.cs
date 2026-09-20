using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using CodeX.Games.CreatureBridge.Validation;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Executes the full skin transfer pipeline over an already assembled RDR2 MetaPed Piece:
    /// RDR2 multi-set weights -> source skeleton -> source/target bone remap -> GTA geometry ->
    /// GTA local bone palette/weights -> decode -> round-trip validation.
    ///
    /// This is still an in-memory preflight. No game files are written.
    /// </summary>
    public sealed class Rdr2AssembledSkinTransferPreflight
    {
        public Rdr2AssembledSkinTransferReport Run(
            CodeX.Core.Engine.Piece piece,
            SkeletonIR sourceSkeleton,
            SkeletonIR targetSkeleton,
            SkeletonCompatibilityReport compatibility,
            Action<string> log = null)
        {
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (targetSkeleton == null) throw new ArgumentNullException(nameof(targetSkeleton));
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));

            var report = new Rdr2AssembledSkinTransferReport
            {
                SourceSkeletonBones = sourceSkeleton.Bones.Count,
                TargetSkeletonBones = targetSkeleton.Bones.Count,
            };

            var plan = new WeightRemapper().BuildPlan(
                compatibility,
                minimumConfidence: 70,
                allowAncestorFallback: true);

            report.DirectBoneMappings = plan.DirectMappings;
            report.AncestorBoneMappings = plan.AncestorFallbackMappings;
            report.UnresolvedBones = plan.UnresolvedBones.Count;

            var extractor = new Rdr2SkinWeightExtractor();
            var applier = new SkinWeightApplier();
            var converter = new Rdr2ToGtaGeometryConverter();
            var gtaWriter = new Gta5SkinWeightWriter();
            var gtaReader = new Gta5SkinWeightReader();

            var lods = piece.Lods;
            if (lods == null)
                throw new InvalidOperationException("Assembled MetaPed Piece has no LODs.");

            for (var lodIndex = 0; lodIndex < lods.Length; lodIndex++)
            {
                var lod = lods[lodIndex];
                if (lod == null) continue;
                report.Lods++;

                var models = lod.Models;
                if (models == null) continue;

                for (var modelIndex = 0; modelIndex < models.Length; modelIndex++)
                {
                    if (models[modelIndex] is not Rsc8DrawableModel model)
                    {
                        report.Errors.Add(
                            $"LOD{lodIndex} M{modelIndex}: expected Rsc8DrawableModel, got {models[modelIndex]?.GetType().FullName ?? "null"}.");
                        continue;
                    }

                    report.Models++;

                    if (model.HasSkin != 1)
                    {
                        report.UnskinnedModels++;
                        continue;
                    }

                    report.SkinnedModels++;
                    var geometries = model.Geometries.Items;
                    if (geometries == null) continue;

                    for (var geometryIndex = 0; geometryIndex < geometries.Length; geometryIndex++)
                    {
                        var geometry = geometries[geometryIndex];
                        if (geometry == null) continue;

                        report.Meshes++;
                        report.Vertices += geometry.VertexCount;

                        var item = new Rdr2AssembledSkinTransferItem
                        {
                            LodIndex = lodIndex,
                            ModelIndex = modelIndex,
                            MeshIndex = geometryIndex,
                            VertexCount = geometry.VertexCount,
                            IndexCount = geometry.Indices?.Length ?? 0,
                            SourceStride = geometry.VertexStride,
                            BoneMappingCount = model.BoneMapping.Items?.Length ?? 0,
                            SourceSkinSets = VertexSkinAccessor.CountSemanticOccurrences(
                                geometry,
                                VertexSkinAccessor.BlendWeightsSemantic),
                            ShaderId = geometry.ShaderID,
                            ShaderName = geometry.ShaderRef?.NameHash.ToString(),
                        };
                        report.Items.Add(item);

                        try
                        {
                            var sourceWeights = extractor.Extract(model, geometry, sourceSkeleton);
                            var remap = applier.Apply(sourceWeights, plan);

                            item.SourceZeroWeightVertices =
                                sourceWeights.Count(x => x.Influences.Count == 0);
                            item.TargetZeroWeightVertices =
                                remap.Vertices.Count(x => x.Influences.Count == 0);
                            item.InputInfluences = remap.InputInfluences;
                            item.OutputInfluences = remap.OutputInfluences;
                            item.CollapsedInfluences = remap.CollapsedInfluences;
                            item.DroppedInfluences = remap.DroppedInfluences;
                            item.UnresolvedInfluences = remap.UnresolvedInfluences;
                            item.UnresolvedWeight = remap.UnresolvedWeight;
                            item.Errors.AddRange(remap.Errors);

                            if (item.Errors.Count == 0)
                            {
                                var targetGeometry = converter.Convert(geometry);
                                item.TargetStride = targetGeometry.VertexStride;

                                if (targetGeometry.VertexCount != geometry.VertexCount)
                                    item.Errors.Add(
                                        $"Vertex count changed: {geometry.VertexCount} -> {targetGeometry.VertexCount}.");

                                var targetIndexCount = targetGeometry.Indices?.Length ?? 0;
                                if (targetIndexCount != item.IndexCount)
                                    item.Errors.Add(
                                        $"Index count changed: {item.IndexCount} -> {targetIndexCount}.");

                                if (item.Errors.Count == 0)
                                {
                                    var write = gtaWriter.Write(
                                        targetGeometry,
                                        remap.Vertices,
                                        targetSkeleton.Bones.Count);

                                    var decoded = gtaReader.Extract(targetGeometry);
                                    var roundTrip = SkinRoundTripValidator.Compare(
                                        remap.Vertices,
                                        decoded);

                                    item.GtaPaletteBoneCount = write.PaletteBoneCount;
                                    item.GtaVerticesWritten = write.VerticesWritten;
                                    item.GtaZeroWeightVertices = write.ZeroWeightVertices;
                                    item.MaxWeightRoundTripError = roundTrip.MaxWeightError;
                                    item.RoundTripSuccess = roundTrip.Success;
                                    item.Errors.AddRange(roundTrip.Errors);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            item.Errors.Add(ex.Message);
                        }

                        report.InputInfluences += item.InputInfluences;
                        report.OutputInfluences += item.OutputInfluences;
                        report.CollapsedInfluences += item.CollapsedInfluences;
                        report.DroppedInfluences += item.DroppedInfluences;
                        report.UnresolvedInfluences += item.UnresolvedInfluences;
                        report.UnresolvedWeight += item.UnresolvedWeight;
                        report.SourceZeroWeightVertices += item.SourceZeroWeightVertices;
                        report.TargetZeroWeightVertices += item.TargetZeroWeightVertices;
                        report.GtaZeroWeightVertices += item.GtaZeroWeightVertices;

                        if (item.Errors.Count == 0 && item.RoundTripSuccess)
                            report.SuccessfulMeshes++;
                        else
                            report.Errors.AddRange(
                                item.Errors.Select(x =>
                                    $"LOD{lodIndex} M{modelIndex} Mesh{geometryIndex}: {x}"));

                        log?.Invoke(
                            $"[FULL-SKIN] LOD{lodIndex} M{modelIndex} Mesh{geometryIndex}: " +
                            $"verts={item.VertexCount:N0}, palette={item.BoneMappingCount}, " +
                            $"skinSets={item.SourceSkinSets}, in={item.InputInfluences:N0}, " +
                            $"out={item.OutputInfluences:N0}, collapsed={item.CollapsedInfluences:N0}, " +
                            $"dropped={item.DroppedInfluences:N0}, unresolved={item.UnresolvedInfluences:N0}, " +
                            $"gtaPalette={item.GtaPaletteBoneCount}, zero={item.GtaZeroWeightVertices}, " +
                            $"maxErr={item.MaxWeightRoundTripError:0.000000}, " +
                            $"roundTrip={(item.RoundTripSuccess ? "YES" : "NO")}, errors={item.Errors.Count}");

                        if (item.Errors.Count > 0)
                        {
                            foreach (var error in item.Errors.Take(5))
                                log?.Invoke($"[FULL-SKIN]   ERROR: {error}");
                        }
                    }
                }
            }

            report.Success =
                report.Meshes > 0 &&
                report.SuccessfulMeshes == report.Meshes &&
                report.UnresolvedBones == 0 &&
                report.UnresolvedInfluences == 0 &&
                report.UnresolvedWeight <= 0.000001f &&
                report.SourceZeroWeightVertices == 0 &&
                report.TargetZeroWeightVertices == 0 &&
                report.GtaZeroWeightVertices == 0 &&
                report.Errors.Count == 0;

            log?.Invoke(
                $"[FULL-SKIN] Summary: lods={report.Lods:N0}, models={report.Models:N0}, " +
                $"skinnedModels={report.SkinnedModels:N0}, meshes={report.Meshes:N0}, " +
                $"successful={report.SuccessfulMeshes:N0}/{report.Meshes:N0}, vertices={report.Vertices:N0}, " +
                $"inputInfluences={report.InputInfluences:N0}, outputInfluences={report.OutputInfluences:N0}, " +
                $"collapsed={report.CollapsedInfluences:N0}, dropped={report.DroppedInfluences:N0}, " +
                $"unresolved={report.UnresolvedInfluences:N0}, unresolvedWeight={report.UnresolvedWeight:0.000000}, " +
                $"zeroWeights={report.GtaZeroWeightVertices:N0}, success={(report.Success ? "YES" : "NO")}");

            return report;
        }
    }

    public sealed class Rdr2AssembledSkinTransferReport
    {
        public int SourceSkeletonBones { get; set; }
        public int TargetSkeletonBones { get; set; }
        public int DirectBoneMappings { get; set; }
        public int AncestorBoneMappings { get; set; }
        public int UnresolvedBones { get; set; }
        public int Lods { get; set; }
        public int Models { get; set; }
        public int SkinnedModels { get; set; }
        public int UnskinnedModels { get; set; }
        public int Meshes { get; set; }
        public int SuccessfulMeshes { get; set; }
        public long Vertices { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int UnresolvedInfluences { get; set; }
        public float UnresolvedWeight { get; set; }
        public int SourceZeroWeightVertices { get; set; }
        public int TargetZeroWeightVertices { get; set; }
        public int GtaZeroWeightVertices { get; set; }
        public bool Success { get; set; }
        public List<Rdr2AssembledSkinTransferItem> Items { get; } = new();
        public List<string> Errors { get; } = new();
    }

    public sealed class Rdr2AssembledSkinTransferItem
    {
        public int LodIndex { get; set; }
        public int ModelIndex { get; set; }
        public int MeshIndex { get; set; }
        public int VertexCount { get; set; }
        public int IndexCount { get; set; }
        public int SourceStride { get; set; }
        public int TargetStride { get; set; }
        public int BoneMappingCount { get; set; }
        public int SourceSkinSets { get; set; }
        public ushort ShaderId { get; set; }
        public string ShaderName { get; set; }
        public int SourceZeroWeightVertices { get; set; }
        public int TargetZeroWeightVertices { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int UnresolvedInfluences { get; set; }
        public float UnresolvedWeight { get; set; }
        public int GtaPaletteBoneCount { get; set; }
        public int GtaVerticesWritten { get; set; }
        public int GtaZeroWeightVertices { get; set; }
        public float MaxWeightRoundTripError { get; set; }
        public bool RoundTripSuccess { get; set; }
        public List<string> Errors { get; } = new();
    }
}
