using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using CodeX.Games.RDR2.Files;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Executes the first real RDR2 -> GTA V geometry/skin conversion in memory.
    /// No GTA files are written yet; this validates that converted RSC7 geometry can
    /// carry the remapped skin weights and read them back within tolerance.
    /// </summary>
    public sealed class GoldenDeerGeometryRoundTrip
    {
        public GoldenDeerGeometryRoundTripReport Run(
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
                throw new InvalidOperationException("RDR2 seed YFT does not expose a drawable for geometry conversion.");

            var report = new GoldenDeerGeometryRoundTripReport();
            var pipeline = new GoldenDeerStaticPipeline();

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
                    if (model == null || model.HasSkin != 1) continue;
                    report.SkinnedModels++;

                    var geometries = model.Geometries.Items;
                    if (geometries == null) continue;

                    for (var geometryIndex = 0; geometryIndex < geometries.Length; geometryIndex++)
                    {
                        var sourceGeometry = geometries[geometryIndex];
                        if (sourceGeometry == null) continue;

                        var item = new GoldenDeerGeometryRoundTripItem
                        {
                            Lod = lodInfo.Name,
                            ModelIndex = modelIndex,
                            GeometryIndex = geometryIndex,
                            SourceVertexCount = sourceGeometry.VertexCount,
                            SourceIndexCount = sourceGeometry.Indices?.Length ?? 0,
                            SourceVertexStride = sourceGeometry.VertexStride,
                        };
                        report.Geometries.Add(item);
                        report.GeometriesAttempted++;

                        try
                        {
                            var converted = pipeline.ConvertGeometry(
                                model,
                                sourceGeometry,
                                sourceSkeleton,
                                targetSkeleton,
                                compatibility);

                            item.TargetVertexCount = converted.Geometry.VertexCount;
                            item.TargetIndexCount = converted.Geometry.Indices?.Length ?? 0;
                            item.TargetVertexStride = converted.Geometry.VertexStride;
                            item.TargetBonePaletteCount = converted.SkinWrite.PaletteBoneCount;
                            item.VerticesWritten = converted.SkinWrite.VerticesWritten;
                            item.ZeroWeightVertices = converted.SkinWrite.ZeroWeightVertices;
                            item.MaxWeightRoundTripError = converted.RoundTrip.MaxWeightError;
                            item.RoundTripSuccess = converted.RoundTrip.Success;
                            item.Errors.AddRange(converted.RoundTrip.Errors);

                            if (converted.Geometry.VertexCount != sourceGeometry.VertexCount)
                                item.Errors.Add($"Vertex count changed: {sourceGeometry.VertexCount} -> {converted.Geometry.VertexCount}.");
                            if ((converted.Geometry.Indices?.Length ?? 0) != (sourceGeometry.Indices?.Length ?? 0))
                                item.Errors.Add($"Index count changed: {sourceGeometry.Indices?.Length ?? 0} -> {converted.Geometry.Indices?.Length ?? 0}.");

                            if (item.Errors.Count == 0)
                            {
                                report.SuccessfulGeometries++;
                                report.TotalVertices += converted.Geometry.VertexCount;
                                report.TotalIndices += converted.Geometry.Indices?.Length ?? 0;
                            }
                        }
                        catch (Exception ex)
                        {
                            item.Errors.Add(ex.Message);
                        }

                        foreach (var error in item.Errors)
                            report.Errors.Add($"{item.Lod} M{item.ModelIndex} G{item.GeometryIndex}: {error}");
                    }
                }
            }

            report.Success = report.GeometriesAttempted > 0 &&
                             report.SuccessfulGeometries == report.GeometriesAttempted &&
                             report.Errors.Count == 0;
            return report;
        }
    }

    public sealed class GoldenDeerGeometryRoundTripReport
    {
        public int LodsPresent { get; set; }
        public int SkinnedModels { get; set; }
        public int GeometriesAttempted { get; set; }
        public int SuccessfulGeometries { get; set; }
        public long TotalVertices { get; set; }
        public long TotalIndices { get; set; }
        public bool Success { get; set; }
        public List<GoldenDeerGeometryRoundTripItem> Geometries { get; } = new();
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

    public sealed class GoldenDeerGeometryRoundTripItem
    {
        public string Lod { get; set; }
        public int ModelIndex { get; set; }
        public int GeometryIndex { get; set; }
        public int SourceVertexCount { get; set; }
        public int SourceIndexCount { get; set; }
        public int SourceVertexStride { get; set; }
        public int TargetVertexCount { get; set; }
        public int TargetIndexCount { get; set; }
        public int TargetVertexStride { get; set; }
        public int TargetBonePaletteCount { get; set; }
        public int VerticesWritten { get; set; }
        public int ZeroWeightVertices { get; set; }
        public float MaxWeightRoundTripError { get; set; }
        public bool RoundTripSuccess { get; set; }
        public List<string> Errors { get; } = new();
    }
}
