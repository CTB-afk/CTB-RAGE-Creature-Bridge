using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
using CodeX.Games.CreatureBridge.Validation;
using CodeX.Games.GTA5.Files;
using CodeX.Games.GTA5.RSC7;
using CodeX.Games.RDR2.RSC8;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// RDR-first creature export experiment.
    ///
    /// Unlike the GTA75 and Hybrid paths, this exporter does NOT retarget the creature
    /// to the GTA deer skeleton. The assembled RDR2 runtime skeleton is serialized as an
    /// RSC7 skeleton and every source bone maps to the same exported bone index.
    ///
    /// GTA V's normal GTAV1 vertex declaration has exactly one BLENDWEIGHTS and one
    /// BLENDINDICES element, therefore standard RSC7 drawable skinning can encode at most
    /// four influences per vertex. We preserve the full skeleton, but reduce each RDR2
    /// vertex from its possible 8 influences to the strongest 4 and report the exact
    /// omitted source weight as a quality metric.
    ///
    /// Shader/material handling is still temporary and uses the GTA host shader group.
    /// </summary>
    public sealed class FullRdrSkeletonCandidateBuilder
    {
        public FullRdrSkeletonCandidateReport BuildAndSave(
            Piece sourcePiece,
            SkeletonIR sourceSkeleton,
            YftFile gtaHostYft,
            string outputPath,
            Action<string> log = null)
        {
            if (sourcePiece == null) throw new ArgumentNullException(nameof(sourcePiece));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (gtaHostYft?.Fragment?.Drawable.Item == null)
                throw new InvalidOperationException("GTA host YFT does not expose a drawable container.");

            var hostDrawable = gtaHostYft.Fragment.Drawable.Item;
            var hostSkeleton = hostDrawable.SkeletonRef.Item;
            if (hostSkeleton == null)
                throw new InvalidOperationException("GTA host drawable does not expose an RSC7 skeleton template.");

            if (sourceSkeleton.Bones.Count == 0)
                throw new InvalidOperationException("RDR assembled skeleton is empty.");

            var report = new FullRdrSkeletonCandidateReport
            {
                OutputPath = Path.GetFullPath(outputPath),
                SourceBones = sourceSkeleton.Bones.Count,
            };
            report.ManifestPath = Path.ChangeExtension(report.OutputPath, ".skeleton.json");

            var skeletonBuild = BuildFullRdrSkeleton(sourceSkeleton, hostSkeleton);
            report.ExportedBones = skeletonBuild.Skeleton.BonesRef.Item?.Items?.Length ?? 0;
            report.RetaggedBones = skeletonBuild.Manifest.Bones.Count(x => x.OriginalTag != x.ExportedTag);
            report.RenamedBones = skeletonBuild.Manifest.Bones.Count(x =>
                !string.Equals(x.OriginalName, x.ExportedName, StringComparison.Ordinal));

            log?.Invoke(
                $"[RDR-FULL] Skeleton: source={report.SourceBones:N0}, exported={report.ExportedBones:N0}, " +
                $"retaggedDuplicates={report.RetaggedBones:N0}, renamedDuplicates={report.RenamedBones:N0}");

            var identityPlan = new WeightRemapPlan();
            foreach (var bone in sourceSkeleton.Bones)
            {
                identityPlan.SourceToTarget[bone.Index] = new BoneWeightRemap
                {
                    SourceBoneIndex = bone.Index,
                    TargetBoneIndex = bone.Index,
                    Confidence = 100,
                };
            }
            identityPlan.DirectMappings = identityPlan.SourceToTarget.Count;

            var extractor = new Rdr2SkinWeightExtractor();
            var applier = new SkinWeightApplier();
            var converter = new Rdr2ToGtaGeometryConverter();
            var writer = new Gta5SkinWeightWriter();
            var reader = new Gta5SkinWeightReader();
            var shaderResolver = new HostShaderResolver(hostDrawable);

            var candidate = CreateCandidateShell(hostDrawable, skeletonBuild.Skeleton);
            var sourceLods = sourcePiece.Lods;
            if (sourceLods == null)
                throw new InvalidOperationException("Assembled RDR2 Piece has no LODs.");

            var targetLods = new Rsc7DrawableLod[4];

            for (var lodIndex = 0; lodIndex < Math.Min(4, sourceLods.Length); lodIndex++)
            {
                var sourceLod = sourceLods[lodIndex];
                if (sourceLod?.Models == null) continue;

                var targetModels = new List<Rsc7DrawableModel>();

                for (var modelIndex = 0; modelIndex < sourceLod.Models.Length; modelIndex++)
                {
                    if (sourceLod.Models[modelIndex] is not Rsc8DrawableModel sourceModel)
                        continue;

                    var sourceGeometries = sourceModel.Geometries.Items;
                    if (sourceGeometries == null) continue;
                    var targetGeometries = new List<Rsc7DrawableGeometry>();

                    for (var geometryIndex = 0; geometryIndex < sourceGeometries.Length; geometryIndex++)
                    {
                        var sourceGeometry = sourceGeometries[geometryIndex];
                        if (sourceGeometry == null) continue;

                        var sourceWeights = extractor.Extract(sourceModel, sourceGeometry, sourceSkeleton);
                        var loss = MeasureFourInfluenceLoss(sourceWeights);
                        var remap = applier.Apply(
                            sourceWeights,
                            identityPlan,
                            new WeightRemapSettings
                            {
                                MaxInfluencesPerVertex = 4,
                                MinimumWeight = 1.0f / 255.0f,
                                Renormalize = true,
                                KeepUnresolvedAsError = true,
                            });

                        if (remap.Errors.Count != 0 ||
                            remap.UnresolvedInfluences != 0 ||
                            remap.UnresolvedWeight > 0.000001f)
                        {
                            throw new InvalidOperationException(
                                $"RDR-FULL LOD{lodIndex} M{modelIndex} G{geometryIndex} identity skin pass failed: " +
                                $"errors={remap.Errors.Count}, unresolved={remap.UnresolvedInfluences}, " +
                                $"unresolvedWeight={remap.UnresolvedWeight:0.000000}.");
                        }

                        var targetGeometry = converter.Convert(sourceGeometry);
                        var write = writer.Write(
                            targetGeometry,
                            remap.Vertices,
                            sourceSkeleton.Bones.Count);

                        var decoded = reader.Extract(targetGeometry);
                        var roundTrip = SkinRoundTripValidator.Compare(remap.Vertices, decoded);
                        if (!roundTrip.Success)
                        {
                            throw new InvalidOperationException(
                                $"RDR-FULL LOD{lodIndex} M{modelIndex} G{geometryIndex} round-trip failed: " +
                                string.Join(" | ", roundTrip.Errors.Take(3)));
                        }

                        var sourceShaderName = sourceGeometry.ShaderRef?.NameHash.ToString() ?? string.Empty;
                        var hostShaderId = shaderResolver.Resolve(sourceShaderName);
                        targetGeometry.ShaderID = (ushort)hostShaderId;
                        targetGeometry.ShaderRef = hostDrawable.ShaderGroup.Item.Shaders.Items[hostShaderId];

                        targetGeometries.Add(targetGeometry);

                        report.Meshes++;
                        report.Vertices += targetGeometry.VertexCount;
                        report.InputInfluences += remap.InputInfluences;
                        report.OutputInfluences += remap.OutputInfluences;
                        report.DuplicateInfluencesMerged += remap.CollapsedInfluences;
                        report.DroppedInfluences += remap.DroppedInfluences;
                        report.VerticesOverFourInfluences += loss.VerticesOverFour;
                        report.TotalOmittedWeight += loss.TotalOmittedWeight;
                        report.MaxOmittedWeightPerVertex = Math.Max(
                            report.MaxOmittedWeightPerVertex,
                            loss.MaxOmittedWeightPerVertex);
                        report.MaxLocalPalette = Math.Max(
                            report.MaxLocalPalette,
                            write.PaletteBoneCount);
                        report.MaxWeightRoundTripError = Math.Max(
                            report.MaxWeightRoundTripError,
                            roundTrip.MaxWeightError);

                        log?.Invoke(
                            $"[RDR-FULL] LOD{lodIndex} M{modelIndex} G{geometryIndex}: " +
                            $"verts={targetGeometry.VertexCount:N0}, localPalette={write.PaletteBoneCount:N0}, " +
                            $"sourceInfluences={remap.InputInfluences:N0}, top4={remap.OutputInfluences:N0}, " +
                            $"duplicateMerged={remap.CollapsedInfluences:N0}, dropped={remap.DroppedInfluences:N0}, " +
                            $"vertices>4={loss.VerticesOverFour:N0}, omittedWeight={loss.TotalOmittedWeight:0.000000}, " +
                            $"maxVertexLoss={loss.MaxOmittedWeightPerVertex:0.000000}, " +
                            $"roundTripErr={roundTrip.MaxWeightError:0.000000}");
                    }

                    if (targetGeometries.Count == 0) continue;

                    var geometries = targetGeometries.ToArray();
                    var targetModel = new Rsc7DrawableModel
                    {
                        Geometries = new Rsc7PtrArr<Rsc7DrawableGeometry>(geometries),
                        BoundsData = new Rsc7RawArr<BoundingBox4>(BuildBoundsData(geometries)),
                        ShaderMapping = new Rsc7RawArr<ushort>(geometries.Select(x => x.ShaderID).ToArray()),
                        GeometriesCount3 = (ushort)geometries.Length,
                        Meshes = geometries,
                    };
                    targetModel.HasSkin = 1;
                    targetModel.BoneIndex = sourceModel.BoneIndex;
                    targetModel.RenderMask = sourceModel.Mask;
                    targetModel.Flags = sourceModel.Flags;

                    targetModels.Add(targetModel);
                    report.Models++;
                }

                if (targetModels.Count > 0)
                {
                    targetLods[lodIndex] = new Rsc7DrawableLod(targetModels.ToArray());
                    report.Lods++;
                }
            }

            candidate.LodHigh = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[0]);
            candidate.LodMed = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[1]);
            candidate.LodLow = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[2]);
            candidate.LodVlow = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[3]);
            candidate.Lods = targetLods;

            var firstLod = targetLods.FirstOrDefault(x => x != null);
            if (firstLod != null)
                candidate.LodDefault = new Rsc7Ptr<Rsc7DrawableLod>(firstLod);

            candidate.UpdateAllModels();

            var ydr = new YdrFile { Drawable = candidate };
            var bytes = ydr.Save();
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("RDR-FULL YDR writer returned no data.");

            var directory = Path.GetDirectoryName(report.OutputPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllBytes(report.OutputPath, bytes);
            report.SerializedBytes = bytes.Length;

            skeletonBuild.Manifest.YdrPath = report.OutputPath;
            skeletonBuild.Manifest.SourceBoneCount = sourceSkeleton.Bones.Count;
            skeletonBuild.Manifest.ExportedBoneCount = report.ExportedBones;
            skeletonBuild.Manifest.Note =
                "Source RDR2 runtime-composite bone index maps 1:1 to exported RSC7 bone index. " +
                "Duplicate names/tags may be renamed/retagged only for GTA-safe lookup; use OriginalTag/OriginalName " +
                "when converting RDR2 animation tracks.";
            File.WriteAllText(
                report.ManifestPath,
                JsonSerializer.Serialize(
                    skeletonBuild.Manifest,
                    new JsonSerializerOptions { WriteIndented = true }));

            report.Success =
                report.ExportedBones == sourceSkeleton.Bones.Count &&
                report.Meshes > 0 &&
                report.Vertices > 1000 &&
                report.MaxLocalPalette <= 256 &&
                report.SerializedBytes > 0;

            var averageOmittedPerVertex = report.Vertices <= 0
                ? 0.0
                : report.TotalOmittedWeight / report.Vertices;

            log?.Invoke(
                $"[RDR-FULL] Quality: fullSkeleton={report.ExportedBones:N0} bones, " +
                $"semanticCollapse=0, verticesOver4={report.VerticesOverFourInfluences:N0}/{report.Vertices:N0}, " +
                $"totalOmittedWeight={report.TotalOmittedWeight:0.000000}, " +
                $"avgOmittedPerVertex={averageOmittedPerVertex:0.000000}, " +
                $"maxVertexLoss={report.MaxOmittedWeightPerVertex:0.000000}");
            log?.Invoke(
                $"[RDR-FULL] Summary: lods={report.Lods:N0}, models={report.Models:N0}, meshes={report.Meshes:N0}, " +
                $"vertices={report.Vertices:N0}, maxLocalPalette={report.MaxLocalPalette:N0}, " +
                $"bytes={report.SerializedBytes:N0}, success={(report.Success ? "YES" : "NO")}");
            log?.Invoke($"[RDR-FULL] Saved YDR: {report.OutputPath}");
            log?.Invoke($"[RDR-FULL] Saved skeleton map: {report.ManifestPath}");
            log?.Invoke(
                "[RDR-FULL] NOTE: GTA GTAV1 has one BLENDWEIGHTS/BLENDINDICES pair (4 influences/vertex). " +
                "The full RDR skeleton is preserved; only per-vertex influences beyond the strongest four are reduced.");

            return report;
        }

        private static SkeletonBuild BuildFullRdrSkeleton(
            SkeletonIR source,
            Rsc7Skeleton hostTemplate)
        {
            var bones = new Rsc7Bone[source.Bones.Count];
            var manifest = new FullRdrSkeletonManifest();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedTags = new HashSet<ushort>();

            foreach (var sourceBone in source.Bones.OrderBy(x => x.Index))
            {
                if (sourceBone.Index < 0 || sourceBone.Index >= bones.Length)
                    throw new InvalidOperationException(
                        $"RDR source bone index {sourceBone.Index} is outside dense skeleton range 0..{bones.Length - 1}.");

                var exportedName = MakeUniqueName(
                    sourceBone.Name,
                    sourceBone.Index,
                    usedNames);

                var exportedTag = MakeUniqueTag(
                    sourceBone.Tag,
                    exportedName,
                    usedTags);

                var bone = new Rsc7Bone
                {
                    Name = exportedName,
                    NameRef = new Rsc7Str(exportedName),
                    Tag = exportedTag,
                    Index = sourceBone.Index,
                    Index2 = (short)sourceBone.Index,
                    ParentIndex = (short)sourceBone.ParentIndex,
                    NextSiblingIndex = -1,
                    Position = sourceBone.Position,
                    Rotation = sourceBone.Rotation,
                    Scale = sourceBone.Scale,
                    Unknown_2Ch = 1.0f,
                    TransformUnk = Vector4.Zero,
                };
                bones[sourceBone.Index] = bone;

                manifest.Bones.Add(new FullRdrSkeletonBoneMap
                {
                    SourceIndex = sourceBone.Index,
                    ExportedIndex = sourceBone.Index,
                    ParentIndex = sourceBone.ParentIndex,
                    OriginalName = sourceBone.Name,
                    ExportedName = exportedName,
                    OriginalTag = sourceBone.Tag,
                    ExportedTag = exportedTag,
                });
            }

            BuildNextSiblingIndices(bones);

            var skeleton = new Rsc7Skeleton
            {
                VFT = hostTemplate.VFT,
                Unknown_8h = hostTemplate.Unknown_8h,
                Unknown_48h = hostTemplate.Unknown_48h,
                Unknown_50h = hostTemplate.Unknown_50h,
                Unknown_54h = hostTemplate.Unknown_54h,
                Unknown_58h = hostTemplate.Unknown_58h,
                Unknown_5Ch = hostTemplate.Unknown_5Ch,
                Unknown_62h = hostTemplate.Unknown_62h,
                Unknown_64h = hostTemplate.Unknown_64h,
                Unknown_68h = hostTemplate.Unknown_68h,
                BonesRef = new Rsc7Ptr<Rsc7SkeletonBonesBlock>(
                    new Rsc7SkeletonBonesBlock(bones)),
                Bones = bones,
            };

            skeleton.BuildIndices();
            skeleton.AssignBoneParents();
            skeleton.BuildBoneTags();
            skeleton.BuildTransformations();
            skeleton.BuildBonesMap();

            return new SkeletonBuild
            {
                Skeleton = skeleton,
                Manifest = manifest,
            };
        }

        private static void BuildNextSiblingIndices(Rsc7Bone[] bones)
        {
            var groups = bones
                .Where(x => x != null)
                .GroupBy(x => x.ParentIndex);

            foreach (var group in groups)
            {
                var siblings = group.OrderBy(x => x.Index).ToArray();
                for (var i = 0; i < siblings.Length; i++)
                {
                    siblings[i].NextSiblingIndex =
                        i + 1 < siblings.Length
                            ? (short)siblings[i + 1].Index
                            : (short)-1;
                }
            }
        }

        private static InfluenceLoss MeasureFourInfluenceLoss(
            IEnumerable<SkinVertexIR> vertices)
        {
            var result = new InfluenceLoss();

            foreach (var vertex in vertices)
            {
                var combined = vertex.Influences
                    .Where(x => x != null && x.Weight > 0.000001f)
                    .GroupBy(x => x.BoneIndex)
                    .Select(x => x.Sum(y => y.Weight))
                    .OrderByDescending(x => x)
                    .ToArray();

                if (combined.Length <= 4) continue;

                var total = combined.Sum();
                if (total <= 1e-8f) continue;

                var omitted = combined.Skip(4).Sum() / total;
                result.VerticesOverFour++;
                result.TotalOmittedWeight += omitted;
                result.MaxOmittedWeightPerVertex = Math.Max(
                    result.MaxOmittedWeightPerVertex,
                    omitted);
            }

            return result;
        }

        private static string MakeUniqueName(
            string sourceName,
            int sourceIndex,
            HashSet<string> used)
        {
            var baseName = string.IsNullOrWhiteSpace(sourceName)
                ? $"CTB_RDR_Bone_{sourceIndex}"
                : sourceName;

            if (used.Add(baseName))
                return baseName;

            var candidate = $"{baseName}_RDR_{sourceIndex}";
            var suffix = 1;
            while (!used.Add(candidate))
                candidate = $"{baseName}_RDR_{sourceIndex}_{suffix++}";
            return candidate;
        }

        private static ushort MakeUniqueTag(
            ushort sourceTag,
            string exportedName,
            HashSet<ushort> used)
        {
            if (sourceTag != 0 && used.Add(sourceTag))
                return sourceTag;

            var candidate = Rsc7Bone.CalculateBoneHash(exportedName);
            var suffix = 0;
            while (candidate == 0 || !used.Add(candidate))
                candidate = Rsc7Bone.CalculateBoneHash(
                    exportedName + "_" + (++suffix));
            return candidate;
        }

        private static Rsc7Drawable CreateCandidateShell(
            Rsc7FragDrawable host,
            Rsc7Skeleton skeleton)
        {
            return new Rsc7Drawable
            {
                NameRef = new Rsc7Str("ctb_rdr2_creature_full_skeleton"),
                Name = "ctb_rdr2_creature_full_skeleton",
                ShaderGroup = host.ShaderGroup,
                SkeletonRef = new Rsc7Ptr<Rsc7Skeleton>(skeleton),
                BoundingSphereCenter = host.BoundingSphereCenter,
                BoundingSphereRadius = host.BoundingSphereRadius,
                BoundingBoxMin = host.BoundingBoxMin,
                BoundingBoxMax = host.BoundingBoxMax,
                LodDistHigh = host.LodDistHigh,
                LodDistMed = host.LodDistMed,
                LodDistLow = host.LodDistLow,
                LodDistVlow = host.LodDistVlow,
                RenderMaskFlagsHigh = host.RenderMaskFlagsHigh,
                RenderMaskFlagsMed = host.RenderMaskFlagsMed,
                RenderMaskFlagsLow = host.RenderMaskFlagsLow,
                RenderMaskFlagsVlow = host.RenderMaskFlagsVlow,
                Unknown_98h = host.Unknown_98h,
                Unknown_9Ah = host.Unknown_9Ah,
                Unknown_9Ch = host.Unknown_9Ch,
                Bounds = host.Bounds,
            };
        }

        private static BoundingBox4[] BuildBoundsData(
            Rsc7DrawableGeometry[] geometries)
        {
            if (geometries == null || geometries.Length == 0)
                return Array.Empty<BoundingBox4>();

            if (geometries.Length == 1)
                return new[] { geometries[0].AABB };

            var min = geometries[0].AABB.Min;
            var max = geometries[0].AABB.Max;
            for (var i = 1; i < geometries.Length; i++)
            {
                min = Vector4.Min(min, geometries[i].AABB.Min);
                max = Vector4.Max(max, geometries[i].AABB.Max);
            }

            var result = new BoundingBox4[geometries.Length + 1];
            result[0] = new BoundingBox4(min, max);
            for (var i = 0; i < geometries.Length; i++)
                result[i + 1] = geometries[i].AABB;
            return result;
        }

        private sealed class HostShaderResolver
        {
            private readonly Rsc7ShaderFX[] shaders;

            public HostShaderResolver(Rsc7FragDrawable host)
            {
                shaders = host.ShaderGroup.Item?.Shaders.Items;
                if (shaders == null || shaders.Length == 0)
                    throw new InvalidOperationException(
                        "GTA host has no shader group for temporary RDR-FULL visualization.");
            }

            public int Resolve(string sourceShaderName)
            {
                var wantsFur =
                    sourceShaderName?.IndexOf(
                        "fur",
                        StringComparison.OrdinalIgnoreCase) >= 0;

                var ranked = Enumerable.Range(0, shaders.Length)
                    .Select(i => new
                    {
                        Index = i,
                        Name = shaders[i]?.Name.ToString() ?? string.Empty,
                    })
                    .OrderByDescending(x =>
                        (x.Name.IndexOf(
                            "fur",
                            StringComparison.OrdinalIgnoreCase) >= 0) == wantsFur)
                    .ThenByDescending(x =>
                        x.Name.IndexOf(
                            "ped",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    .ThenBy(x => x.Index)
                    .ToArray();

                return ranked[0].Index;
            }
        }

        private sealed class SkeletonBuild
        {
            public Rsc7Skeleton Skeleton { get; set; }
            public FullRdrSkeletonManifest Manifest { get; set; }
        }

        private sealed class InfluenceLoss
        {
            public int VerticesOverFour { get; set; }
            public double TotalOmittedWeight { get; set; }
            public double MaxOmittedWeightPerVertex { get; set; }
        }
    }

    public sealed class FullRdrSkeletonCandidateReport
    {
        public string OutputPath { get; set; }
        public string ManifestPath { get; set; }
        public int SourceBones { get; set; }
        public int ExportedBones { get; set; }
        public int RetaggedBones { get; set; }
        public int RenamedBones { get; set; }
        public int Lods { get; set; }
        public int Models { get; set; }
        public int Meshes { get; set; }
        public long Vertices { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int DuplicateInfluencesMerged { get; set; }
        public int DroppedInfluences { get; set; }
        public int VerticesOverFourInfluences { get; set; }
        public double TotalOmittedWeight { get; set; }
        public double MaxOmittedWeightPerVertex { get; set; }
        public int MaxLocalPalette { get; set; }
        public float MaxWeightRoundTripError { get; set; }
        public int SerializedBytes { get; set; }
        public bool Success { get; set; }
    }

    public sealed class FullRdrSkeletonManifest
    {
        public string YdrPath { get; set; }
        public int SourceBoneCount { get; set; }
        public int ExportedBoneCount { get; set; }
        public string Note { get; set; }
        public List<FullRdrSkeletonBoneMap> Bones { get; set; } = new();
    }

    public sealed class FullRdrSkeletonBoneMap
    {
        public int SourceIndex { get; set; }
        public int ExportedIndex { get; set; }
        public int ParentIndex { get; set; }
        public string OriginalName { get; set; }
        public string ExportedName { get; set; }
        public ushort OriginalTag { get; set; }
        public ushort ExportedTag { get; set; }
    }
}
