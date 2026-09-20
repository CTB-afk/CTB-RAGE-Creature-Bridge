using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using CodeX.Games.CreatureBridge.Validation;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Reads the real RDR2 skinned deer geometries, validates weight remapping,
    /// then performs the first in-memory RSC8 -> RSC7 geometry conversion and
    /// GTA skin write/read round-trip. No game files are modified.
    /// </summary>
    public sealed class GoldenDeerWeightPreflight
    {
        public GoldenDeerWeightPreflightReport Run(
            YftFile sourceYft,
            SkeletonIR sourceSkeleton,
            SkeletonIR targetSkeleton,
            SkeletonCompatibilityReport compatibility)
        {
            if (sourceYft == null) throw new ArgumentNullException(nameof(sourceYft));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (targetSkeleton == null) throw new ArgumentNullException(nameof(targetSkeleton));
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));

            var drawable = sourceYft.Fragment?.Drawable.Item;
            if (drawable == null)
                throw new InvalidOperationException("RDR2 seed YFT does not expose a drawable for weight preflight.");

            var report = new GoldenDeerWeightPreflightReport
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

            var lods = new (string Name, Rsc8DrawableLod Lod)[]
            {
                ("High", drawable.LodHigh.Item),
                ("Medium", drawable.LodMed.Item),
                ("Low", drawable.LodLow.Item),
                ("VeryLow", drawable.LodVlow.Item),
            };

            foreach (var lodInfo in lods)
            {
                if (lodInfo.Lod == null) continue;
                report.LodsPresent++;

                var models = lodInfo.Lod.ModelsData.Items;
                if (models == null) continue;

                for (var modelIndex = 0; modelIndex < models.Length; modelIndex++)
                {
                    var model = models[modelIndex];
                    if (model == null) continue;
                    report.ModelsScanned++;

                    if (model.HasSkin != 1)
                    {
                        report.UnskinnedModelsSkipped++;
                        continue;
                    }

                    report.SkinnedModels++;
                    var geometries = model.Geometries.Items;
                    if (geometries == null) continue;

                    for (var geometryIndex = 0; geometryIndex < geometries.Length; geometryIndex++)
                    {
                        var geometry = geometries[geometryIndex];
                        if (geometry == null) continue;

                        var item = new GoldenDeerGeometryWeightPreflight
                        {
                            Lod = lodInfo.Name,
                            ModelIndex = modelIndex,
                            GeometryIndex = geometryIndex,
                            VertexCount = geometry.VertexCount,
                            IndexCount = geometry.Indices?.Length ?? 0,
                            SourceVertexStride = geometry.VertexStride,
                            BonePaletteCount = model.BoneMapping.Items?.Length ?? 0,
                        };
                        report.Geometries.Add(item);
                        report.GeometriesScanned++;

                        try
                        {
                            var sourceWeights = extractor.Extract(model, geometry, sourceSkeleton);
                            var remap = applier.Apply(sourceWeights, plan);

                            item.SourceVerticesWithNoInfluences = sourceWeights.Count(x => x.Influences.Count == 0);
                            item.TargetVerticesWithNoInfluences = remap.Vertices.Count(x => x.Influences.Count == 0);
                            item.InputInfluences = remap.InputInfluences;
                            item.OutputInfluences = remap.OutputInfluences;
                            item.CollapsedInfluences = remap.CollapsedInfluences;
                            item.DroppedInfluences = remap.DroppedInfluences;
                            item.UnresolvedInfluences = remap.UnresolvedInfluences;
                            item.UnresolvedWeight = remap.UnresolvedWeight;
                            item.Errors.AddRange(remap.Errors);

                            if (item.Errors.Count == 0)
                            {
                                // First real in-memory RDR2 -> GTA V geometry conversion.
                                var targetGeometry = converter.Convert(geometry);
                                item.TargetVertexCount = targetGeometry.VertexCount;
                                item.TargetIndexCount = targetGeometry.Indices?.Length ?? 0;
                                item.TargetVertexStride = targetGeometry.VertexStride;

                                if (item.TargetVertexCount != item.VertexCount)
                                    item.Errors.Add($"Vertex count changed during RSC8->RSC7 conversion: {item.VertexCount} -> {item.TargetVertexCount}.");
                                if (item.TargetIndexCount != item.IndexCount)
                                    item.Errors.Add($"Index count changed during RSC8->RSC7 conversion: {item.IndexCount} -> {item.TargetIndexCount}.");

                                if (item.Errors.Count == 0)
                                {
                                    var write = gtaWriter.Write(targetGeometry, remap.Vertices, targetSkeleton.Bones.Count);
                                    var decoded = gtaReader.Extract(targetGeometry);
                                    var roundTrip = SkinRoundTripValidator.Compare(remap.Vertices, decoded);

                                    item.GtaPaletteBoneCount = write.PaletteBoneCount;
                                    item.GtaVerticesWritten = write.VerticesWritten;
                                    item.GtaZeroWeightVertices = write.ZeroWeightVertices;
                                    item.MaxWeightRoundTripError = roundTrip.MaxWeightError;
                                    item.GeometryConversionSuccess = roundTrip.Success;
                                    item.Errors.AddRange(roundTrip.Errors);
                                }
                            }

                            report.TotalVertices += geometry.VertexCount;
                            report.TotalIndices += geometry.Indices?.Length ?? 0;
                            report.SourceVerticesWithNoInfluences += item.SourceVerticesWithNoInfluences;
                            report.TargetVerticesWithNoInfluences += item.TargetVerticesWithNoInfluences;
                            report.InputInfluences += item.InputInfluences;
                            report.OutputInfluences += item.OutputInfluences;
                            report.CollapsedInfluences += item.CollapsedInfluences;
                            report.DroppedInfluences += item.DroppedInfluences;
                            report.UnresolvedInfluences += item.UnresolvedInfluences;
                            report.UnresolvedWeight += item.UnresolvedWeight;
                            report.Errors.AddRange(item.Errors.Select(x => $"{lodInfo.Name} M{modelIndex} G{geometryIndex}: {x}"));
                        }
                        catch (Exception ex)
                        {
                            item.Errors.Add(ex.Message);
                            report.Errors.Add($"{lodInfo.Name} M{modelIndex} G{geometryIndex}: {ex.Message}");
                        }
                    }
                }
            }

            report.SuccessfulGeometries = report.Geometries.Count(x => x.Errors.Count == 0);
            report.GeometryConversionsSucceeded = report.Geometries.Count(x => x.GeometryConversionSuccess && x.Errors.Count == 0);
            report.IsReadyForGeometryConversion =
                report.SkinnedModels > 0 &&
                report.SuccessfulGeometries > 0 &&
                report.SuccessfulGeometries == report.GeometriesScanned &&
                report.GeometryConversionsSucceeded == report.GeometriesScanned &&
                report.UnresolvedBones == 0 &&
                report.UnresolvedInfluences == 0 &&
                report.UnresolvedWeight <= 0.000001f &&
                report.Errors.Count == 0;

            return report;
        }
    }

    public sealed class GoldenDeerWeightPreflightReport
    {
        public int SourceSkeletonBones { get; set; }
        public int TargetSkeletonBones { get; set; }
        public int DirectBoneMappings { get; set; }
        public int AncestorBoneMappings { get; set; }
        public int UnresolvedBones { get; set; }
        public int LodsPresent { get; set; }
        public int ModelsScanned { get; set; }
        public int SkinnedModels { get; set; }
        public int UnskinnedModelsSkipped { get; set; }
        public int GeometriesScanned { get; set; }
        public int SuccessfulGeometries { get; set; }
        public int GeometryConversionsSucceeded { get; set; }
        public long TotalVertices { get; set; }
        public long TotalIndices { get; set; }
        public int SourceVerticesWithNoInfluences { get; set; }
        public int TargetVerticesWithNoInfluences { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int UnresolvedInfluences { get; set; }
        public float UnresolvedWeight { get; set; }
        public bool IsReadyForGeometryConversion { get; set; }
        public List<GoldenDeerGeometryWeightPreflight> Geometries { get; } = new();
        public List<string> Errors { get; } = new();

        public string ToJson(bool indented = true)
        {
            return JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = indented,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            });
        }
    }

    public sealed class GoldenDeerGeometryWeightPreflight
    {
        public string Lod { get; set; }
        public int ModelIndex { get; set; }
        public int GeometryIndex { get; set; }
        public int VertexCount { get; set; }
        public int IndexCount { get; set; }
        public int SourceVertexStride { get; set; }
        public int TargetVertexCount { get; set; }
        public int TargetIndexCount { get; set; }
        public int TargetVertexStride { get; set; }
        public int BonePaletteCount { get; set; }
        public int GtaPaletteBoneCount { get; set; }
        public int GtaVerticesWritten { get; set; }
        public int GtaZeroWeightVertices { get; set; }
        public float MaxWeightRoundTripError { get; set; }
        public bool GeometryConversionSuccess { get; set; }
        public int SourceVerticesWithNoInfluences { get; set; }
        public int TargetVerticesWithNoInfluences { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int UnresolvedInfluences { get; set; }
        public float UnresolvedWeight { get; set; }
        public List<string> Errors { get; } = new();
    }
}
