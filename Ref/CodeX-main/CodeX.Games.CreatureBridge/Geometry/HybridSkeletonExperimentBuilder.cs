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

namespace CodeX.Games.CreatureBridge.Geometry
{
    /// <summary>
    /// Experimental GTA+RDR hybrid skeleton builder.
    ///
    /// The first 75 GTA deer bones are preserved exactly. RDR2 bones that are actually
    /// referenced by the assembled deer skin and do not have a strong GTA destination are
    /// appended after the GTA skeleton. Parent-closure helper bones are added only when
    /// necessary to keep the RDR hierarchy connected to a mapped GTA ancestor.
    ///
    /// This is a research artifact, not yet a final runtime skeleton contract.
    /// </summary>
    public sealed class HybridSkeletonExperimentBuilder
    {
        public HybridSkeletonExperimentReport BuildAndSave(
            Piece sourcePiece,
            SkeletonIR sourceSkeleton,
            SkeletonIR gtaSkeletonIr,
            SkeletonCompatibilityReport compatibility,
            YftFile gtaHostYft,
            string outputPath,
            int gta75CollapsedInfluences,
            Action<string> log = null)
        {
            if (sourcePiece == null) throw new ArgumentNullException(nameof(sourcePiece));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (gtaSkeletonIr == null) throw new ArgumentNullException(nameof(gtaSkeletonIr));
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));
            if (gtaHostYft?.Fragment?.Drawable.Item == null)
                throw new InvalidOperationException("GTA host YFT does not expose a drawable.");

            var host = gtaHostYft.Fragment.Drawable.Item;
            var hostSkeleton = host.SkeletonRef.Item;
            if (hostSkeleton?.Bones == null || hostSkeleton.Bones.Length == 0)
                throw new InvalidOperationException("GTA host drawable does not expose a usable RSC7 skeleton.");

            var report = new HybridSkeletonExperimentReport
            {
                OutputPath = Path.GetFullPath(outputPath),
                GtaBaseBones = hostSkeleton.Bones.Length,
                Gta75CollapsedInfluences = gta75CollapsedInfluences,
            };

            var extractor = new Rdr2SkinWeightExtractor();
            var usedSourceBones = CollectUsedSourceBones(sourcePiece, sourceSkeleton, extractor, report);
            report.WeightedSourceBones = usedSourceBones.Count;

            log?.Invoke(
                $"[HYBRID] Weighted RDR source bones used by visible meshes: {usedSourceBones.Count:N0} / {sourceSkeleton.Bones.Count:N0}");

            var hybrid = BuildHybridSkeleton(
                sourceSkeleton,
                gtaSkeletonIr,
                compatibility,
                hostSkeleton,
                usedSourceBones,
                log);

            report.HybridBones = hybrid.Ir.Bones.Count;
            report.AddedBones = report.HybridBones - report.GtaBaseBones;
            report.WeightedExtraBones = hybrid.WeightedExtraSourceBones;
            report.SupportParentBones = hybrid.SupportParentSourceBones;
            report.SourceBonesMappedToGta = hybrid.SourceBonesMappedToGta;
            report.SourceBonesMappedToExtras = hybrid.SourceBonesMappedToExtras;

            log?.Invoke(
                $"[HYBRID] Skeleton plan: GTA base={report.GtaBaseBones:N0}, " +
                $"weightedExtras={report.WeightedExtraBones:N0}, supportParents={report.SupportParentBones:N0}, " +
                $"hybridTotal={report.HybridBones:N0}");

            if (report.HybridBones > 256)
                log?.Invoke(
                    $"[HYBRID] NOTE: global skeleton has {report.HybridBones:N0} bones. " +
                    "This is allowed by BoneIds storage, but every individual geometry must still stay <=256 local bones.");

            var shaderResolver = new HostShaderResolver(host);
            var applier = new SkinWeightApplier();
            var converter = new Rdr2ToGtaGeometryConverter();
            var writer = new Gta5SkinWeightWriter();
            var reader = new Gta5SkinWeightReader();

            var candidate = CreateCandidateShell(host, hybrid.Rsc7);
            var sourceLods = sourcePiece.Lods;
            var targetLods = new Rsc7DrawableLod[4];

            for (var lodIndex = 0; lodIndex < Math.Min(4, sourceLods?.Length ?? 0); lodIndex++)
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
                        var remap = applier.Apply(sourceWeights, hybrid.WeightPlan);

                        if (remap.Errors.Count != 0 ||
                            remap.UnresolvedInfluences != 0 ||
                            remap.UnresolvedWeight > 0.000001f)
                        {
                            throw new InvalidOperationException(
                                $"Hybrid LOD{lodIndex} M{modelIndex} G{geometryIndex} remap failed: " +
                                $"errors={remap.Errors.Count}, unresolved={remap.UnresolvedInfluences}, " +
                                $"weight={remap.UnresolvedWeight:0.000000}.");
                        }

                        var targetGeometry = converter.Convert(sourceGeometry);
                        var write = writer.Write(
                            targetGeometry,
                            remap.Vertices,
                            hybrid.Ir.Bones.Count);

                        var decoded = reader.Extract(targetGeometry);
                        var roundTrip = SkinRoundTripValidator.Compare(remap.Vertices, decoded);
                        if (!roundTrip.Success)
                            throw new InvalidOperationException(
                                $"Hybrid LOD{lodIndex} M{modelIndex} G{geometryIndex} skin round-trip failed: " +
                                string.Join(" | ", roundTrip.Errors.Take(3)));

                        var sourceShaderName = sourceGeometry.ShaderRef?.NameHash.ToString() ?? string.Empty;
                        var shaderId = shaderResolver.Resolve(sourceShaderName);
                        targetGeometry.ShaderID = (ushort)shaderId;
                        targetGeometry.ShaderRef = host.ShaderGroup.Item.Shaders.Items[shaderId];

                        targetGeometries.Add(targetGeometry);
                        report.Meshes++;
                        report.Vertices += targetGeometry.VertexCount;
                        report.InputInfluences += remap.InputInfluences;
                        report.OutputInfluences += remap.OutputInfluences;
                        report.CollapsedInfluences += remap.CollapsedInfluences;
                        report.DroppedInfluences += remap.DroppedInfluences;
                        report.MaxLocalPalette = Math.Max(report.MaxLocalPalette, write.PaletteBoneCount);
                        report.MaxWeightRoundTripError = Math.Max(
                            report.MaxWeightRoundTripError,
                            roundTrip.MaxWeightError);

                        log?.Invoke(
                            $"[HYBRID] LOD{lodIndex} M{modelIndex} G{geometryIndex}: " +
                            $"verts={targetGeometry.VertexCount:N0}, localPalette={write.PaletteBoneCount:N0}, " +
                            $"collapsed={remap.CollapsedInfluences:N0}, dropped={remap.DroppedInfluences:N0}, " +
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
            candidate.UpdateAllModels();

            var ydr = new YdrFile { Drawable = candidate };
            var bytes = ydr.Save();
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("Hybrid YDR writer returned no data.");

            var directory = Path.GetDirectoryName(report.OutputPath);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            File.WriteAllBytes(report.OutputPath, bytes);
            report.SerializedBytes = bytes.Length;

            report.CollapsedReduction =
                report.Gta75CollapsedInfluences - report.CollapsedInfluences;
            report.CollapsedReductionPercent = report.Gta75CollapsedInfluences <= 0
                ? 0
                : (100.0 * report.CollapsedReduction / report.Gta75CollapsedInfluences);

            report.Success =
                report.Meshes > 0 &&
                report.Vertices > 1000 &&
                report.SerializedBytes > 0 &&
                report.MaxLocalPalette <= 256;

            log?.Invoke(
                $"[HYBRID] Comparison: GTA75 collapsed={report.Gta75CollapsedInfluences:N0} -> " +
                $"Hybrid collapsed={report.CollapsedInfluences:N0} " +
                $"(reduced {report.CollapsedReduction:N0}, {report.CollapsedReductionPercent:0.0}%).");
            log?.Invoke(
                $"[HYBRID] Summary: bones={report.HybridBones:N0}, added={report.AddedBones:N0}, " +
                $"lods={report.Lods:N0}, models={report.Models:N0}, meshes={report.Meshes:N0}, " +
                $"vertices={report.Vertices:N0}, maxLocalPalette={report.MaxLocalPalette:N0}, " +
                $"dropped={report.DroppedInfluences:N0}, bytes={report.SerializedBytes:N0}, " +
                $"success={(report.Success ? "YES" : "NO")}");
            log?.Invoke($"[HYBRID] Saved candidate: {report.OutputPath}");
            log?.Invoke(
                "[HYBRID] IMPORTANT: this proves serialization/weight retention only. " +
                "GTA animation/IK/ragdoll compatibility is the next gate before adopting this skeleton.");

            return report;
        }

        private static HashSet<int> CollectUsedSourceBones(
            Piece piece,
            SkeletonIR sourceSkeleton,
            Rdr2SkinWeightExtractor extractor,
            HybridSkeletonExperimentReport report)
        {
            var used = new HashSet<int>();
            foreach (var lod in piece.Lods ?? Array.Empty<PieceLod>())
            {
                if (lod?.Models == null) continue;
                foreach (var rawModel in lod.Models)
                {
                    if (rawModel is not Rsc8DrawableModel model || model.HasSkin != 1) continue;
                    var geometries = model.Geometries.Items;
                    if (geometries == null) continue;
                    foreach (var geometry in geometries)
                    {
                        if (geometry == null) continue;
                        foreach (var vertex in extractor.Extract(model, geometry, sourceSkeleton))
                        {
                            foreach (var influence in vertex.Influences)
                            {
                                if (influence.Weight > 0.000001f)
                                    used.Add(influence.BoneIndex);
                            }
                        }
                    }
                }
            }
            return used;
        }

        private static HybridBuildResult BuildHybridSkeleton(
            SkeletonIR source,
            SkeletonIR gta,
            SkeletonCompatibilityReport compatibility,
            Rsc7Skeleton host,
            HashSet<int> usedSourceBones,
            Action<string> log)
        {
            var result = new HybridBuildResult();
            var sourceByIndex = source.BuildIndexMap();
            var gtaByTag = gta.Bones
                .Where(x => x.Tag != 0)
                .GroupBy(x => x.Tag)
                .ToDictionary(x => x.Key, x => x.First());

            var gtaByName = gta.Bones
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() == 1)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

            // Preserve GTA bones 1:1 in IR first.
            foreach (var b in gta.Bones.OrderBy(x => x.Index))
                result.Ir.Bones.Add(b.Clone());
            result.Ir.Name = "CTB GTA75 + RDR weighted extras";
            result.Ir.IsComposite = true;

            var sourceToTarget = new Dictionary<int, int>();

            // Exact tag/name identity is allowed many-to-one here. Composite RDR skeletons can
            // contain duplicate semantic bones from attached components; they should reuse the GTA bone.
            foreach (var sb in source.Bones)
            {
                if (sb.Tag != 0 && gtaByTag.TryGetValue(sb.Tag, out var byTag))
                {
                    sourceToTarget[sb.Index] = byTag.Index;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(sb.Name) && gtaByName.TryGetValue(sb.Name, out var byName))
                {
                    sourceToTarget[sb.Index] = byName.Index;
                    continue;
                }
            }

            foreach (var match in compatibility.Matches.Where(x => x.Confidence >= 70))
            {
                if (!sourceToTarget.ContainsKey(match.Source.Index))
                    sourceToTarget[match.Source.Index] = match.Target.Index;
            }

            result.SourceBonesMappedToGta = sourceToTarget.Count;

            // Parent closure for every weighted, currently-unmapped RDR bone.
            var extrasNeeded = new HashSet<int>();
            var weightedExtra = new HashSet<int>();
            foreach (var sourceIndex in usedSourceBones)
            {
                if (sourceToTarget.ContainsKey(sourceIndex)) continue;
                weightedExtra.Add(sourceIndex);

                var current = sourceIndex;
                var guard = 0;
                while (current >= 0 && guard++ < source.Bones.Count)
                {
                    if (sourceToTarget.ContainsKey(current)) break;
                    if (!sourceByIndex.TryGetValue(current, out var bone)) break;
                    extrasNeeded.Add(current);
                    current = bone.ParentIndex;
                }
            }

            result.WeightedExtraSourceBones = weightedExtra.Count;
            result.SupportParentSourceBones = extrasNeeded.Count - weightedExtra.Count;

            var extraByTag = new Dictionary<ushort, int>();
            var extraByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var usedTags = new HashSet<ushort>(result.Ir.Bones.Where(x => x.Tag != 0).Select(x => x.Tag));
            var usedNames = new HashSet<string>(
                result.Ir.Bones.Where(x => !string.IsNullOrWhiteSpace(x.Name)).Select(x => x.Name),
                StringComparer.OrdinalIgnoreCase);

            foreach (var sb in extrasNeeded
                .Select(x => sourceByIndex[x])
                .OrderBy(x => x.Depth)
                .ThenBy(x => x.Index))
            {
                if (sourceToTarget.ContainsKey(sb.Index)) continue;

                if (sb.Tag != 0 && extraByTag.TryGetValue(sb.Tag, out var sameTagTarget))
                {
                    sourceToTarget[sb.Index] = sameTagTarget;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(sb.Name) &&
                    extraByName.TryGetValue(sb.Name, out var sameNameTarget))
                {
                    sourceToTarget[sb.Index] = sameNameTarget;
                    continue;
                }

                var parentTarget = FindNearestMappedParent(sb, sourceByIndex, sourceToTarget);
                if (parentTarget < 0) parentTarget = 0;

                var name = MakeUniqueName(sb.Name, sb.Index, usedNames);
                var tag = MakeUniqueTag(sb.Tag, name, usedTags);
                var targetIndex = result.Ir.Bones.Count;

                var extra = sb.Clone();
                extra.Index = targetIndex;
                extra.OriginalIndex = sb.Index;
                extra.ParentIndex = parentTarget;
                extra.Name = name;
                extra.Tag = tag;
                extra.SourceSkeletonName = source.Name;
                result.Ir.Bones.Add(extra);

                sourceToTarget[sb.Index] = targetIndex;
                if (sb.Tag != 0) extraByTag[sb.Tag] = targetIndex;
                if (!string.IsNullOrWhiteSpace(sb.Name)) extraByName[sb.Name] = targetIndex;
            }

            result.SourceBonesMappedToExtras = sourceToTarget.Values.Count(x => x >= gta.Bones.Count);
            result.Ir.RebuildDerivedData();

            foreach (var pair in sourceToTarget)
            {
                result.WeightPlan.SourceToTarget[pair.Key] = new BoneWeightRemap
                {
                    SourceBoneIndex = pair.Key,
                    TargetBoneIndex = pair.Value,
                    Confidence = pair.Value < gta.Bones.Count ? 100 : 95,
                };
            }
            result.WeightPlan.DirectMappings = result.WeightPlan.SourceToTarget.Count;

            result.Rsc7 = BuildRsc7Skeleton(host, result.Ir, gta.Bones.Count);

            log?.Invoke(
                $"[HYBRID] Mapping table: source->GTA={sourceToTarget.Count(x => x.Value < gta.Bones.Count):N0}, " +
                $"source->extras={sourceToTarget.Count(x => x.Value >= gta.Bones.Count):N0}, " +
                $"extraBones={result.Ir.Bones.Count - gta.Bones.Count:N0}");

            return result;
        }

        private static int FindNearestMappedParent(
            BoneIR sourceBone,
            Dictionary<int, BoneIR> sourceByIndex,
            Dictionary<int, int> sourceToTarget)
        {
            var parent = sourceBone.ParentIndex;
            var guard = 0;
            while (parent >= 0 && guard++ < sourceByIndex.Count)
            {
                if (sourceToTarget.TryGetValue(parent, out var mapped)) return mapped;
                if (!sourceByIndex.TryGetValue(parent, out var pb)) break;
                parent = pb.ParentIndex;
            }
            return -1;
        }

        private static string MakeUniqueName(string sourceName, int sourceIndex, HashSet<string> used)
        {
            var baseName = string.IsNullOrWhiteSpace(sourceName)
                ? $"CTB_RDR_Bone_{sourceIndex}"
                : sourceName;
            var name = baseName;
            if (used.Add(name)) return name;

            name = $"{baseName}_RDR_{sourceIndex}";
            var suffix = 1;
            while (!used.Add(name))
                name = $"{baseName}_RDR_{sourceIndex}_{suffix++}";
            return name;
        }

        private static ushort MakeUniqueTag(ushort sourceTag, string name, HashSet<ushort> used)
        {
            if (sourceTag != 0 && used.Add(sourceTag)) return sourceTag;

            var tag = Rsc7Bone.CalculateBoneHash(name);
            var attempt = 0;
            while (tag == 0 || !used.Add(tag))
                tag = Rsc7Bone.CalculateBoneHash(name + "_" + (++attempt));
            return tag;
        }

        private static Rsc7Skeleton BuildRsc7Skeleton(
            Rsc7Skeleton host,
            SkeletonIR hybrid,
            int gtaBoneCount)
        {
            var hostBones = host.BonesRef.Item?.Items;
            if (hostBones == null || hostBones.Length < gtaBoneCount)
                throw new InvalidOperationException(
                    $"GTA host RSC7 skeleton exposes only {hostBones?.Length ?? 0} concrete bones; " +
                    $"expected at least {gtaBoneCount}.");

            var bones = new Rsc7Bone[hybrid.Bones.Count];

            for (var i = 0; i < gtaBoneCount; i++)
                bones[i] = CloneHostBone(hostBones[i]);

            for (var i = gtaBoneCount; i < hybrid.Bones.Count; i++)
            {
                var b = hybrid.Bones[i];
                bones[i] = new Rsc7Bone
                {
                    Name = b.Name,
                    NameRef = new Rsc7Str(b.Name),
                    Tag = b.Tag,
                    Index = i,
                    Index2 = (short)i,
                    ParentIndex = (short)b.ParentIndex,
                    NextSiblingIndex = -1,
                    Position = b.Position,
                    Rotation = b.Rotation,
                    Scale = b.Scale,
                    Unknown_2Ch = 1.0f,
                    Flags = (Rsc7BoneFlags)0,
                    TransformUnk = Vector4.Zero,
                };
            }

            var skeleton = new Rsc7Skeleton
            {
                VFT = host.VFT,
                Unknown_8h = host.Unknown_8h,
                Unknown_48h = host.Unknown_48h,
                Unknown_50h = host.Unknown_50h,
                Unknown_54h = host.Unknown_54h,
                Unknown_58h = host.Unknown_58h,
                Unknown_5Ch = host.Unknown_5Ch,
                Unknown_62h = host.Unknown_62h,
                Unknown_64h = host.Unknown_64h,
                Unknown_68h = host.Unknown_68h,
                BonesRef = new Rsc7Ptr<Rsc7SkeletonBonesBlock>(new Rsc7SkeletonBonesBlock(bones)),
                Bones = bones,
            };

            skeleton.BuildIndices();
            skeleton.AssignBoneParents();
            skeleton.BuildBoneTags();
            skeleton.BuildTransformations();
            skeleton.BuildBonesMap();
            return skeleton;
        }

        private static Rsc7Bone CloneHostBone(Rsc7Bone b)
        {
            return new Rsc7Bone
            {
                Rotation = b.Rotation,
                Position = b.Position,
                Unknown_1Ch = b.Unknown_1Ch,
                Scale = b.Scale,
                Unknown_2Ch = b.Unknown_2Ch,
                NextSiblingIndex = b.NextSiblingIndex,
                ParentIndex = b.ParentIndex,
                Unknown_34h = b.Unknown_34h,
                Name = b.Name,
                NameRef = new Rsc7Str(b.NameRef.Value),
                Flags = b.Flags,
                Index = b.Index,
                Tag = b.Tag,
                Index2 = b.Index2,
                Unknown_48h = b.Unknown_48h,
                TransformUnk = b.TransformUnk,
            };
        }

        private static Rsc7Drawable CreateCandidateShell(Rsc7FragDrawable host, Rsc7Skeleton skeleton)
        {
            return new Rsc7Drawable
            {
                NameRef = new Rsc7Str("ctb_rdr2_deer_hybrid"),
                Name = "ctb_rdr2_deer_hybrid",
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
                Joints = host.Joints,
                Unknown_98h = host.Unknown_98h,
                Unknown_9Ah = host.Unknown_9Ah,
                Unknown_9Ch = host.Unknown_9Ch,
                Bounds = host.Bounds,
            };
        }

        private static BoundingBox4[] BuildBoundsData(Rsc7DrawableGeometry[] geometries)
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
            for (var i = 0; i < geometries.Length; i++) result[i + 1] = geometries[i].AABB;
            return result;
        }

        private sealed class HostShaderResolver
        {
            private readonly Rsc7ShaderFX[] shaders;
            public HostShaderResolver(Rsc7FragDrawable host)
            {
                shaders = host.ShaderGroup.Item.Shaders.Items;
            }

            public int Resolve(string sourceShaderName)
            {
                var wantsFur = sourceShaderName?.IndexOf("fur", StringComparison.OrdinalIgnoreCase) >= 0;
                var ranked = Enumerable.Range(0, shaders.Length)
                    .Select(i => new
                    {
                        Index = i,
                        Name = shaders[i]?.Name.ToString() ?? string.Empty,
                    })
                    .OrderByDescending(x =>
                        (x.Name.IndexOf("fur", StringComparison.OrdinalIgnoreCase) >= 0) == wantsFur)
                    .ThenByDescending(x => x.Name.IndexOf("ped", StringComparison.OrdinalIgnoreCase) >= 0)
                    .ThenBy(x => x.Index)
                    .ToArray();
                if (ranked.Length == 0)
                    throw new InvalidOperationException("GTA host has no shaders.");
                return ranked[0].Index;
            }
        }

        private sealed class HybridBuildResult
        {
            public SkeletonIR Ir { get; } = new();
            public Rsc7Skeleton Rsc7 { get; set; }
            public WeightRemapPlan WeightPlan { get; } = new();
            public int WeightedExtraSourceBones { get; set; }
            public int SupportParentSourceBones { get; set; }
            public int SourceBonesMappedToGta { get; set; }
            public int SourceBonesMappedToExtras { get; set; }
        }
    }

    public sealed class HybridSkeletonExperimentReport
    {
        public string OutputPath { get; set; }
        public int GtaBaseBones { get; set; }
        public int HybridBones { get; set; }
        public int AddedBones { get; set; }
        public int WeightedSourceBones { get; set; }
        public int WeightedExtraBones { get; set; }
        public int SupportParentBones { get; set; }
        public int SourceBonesMappedToGta { get; set; }
        public int SourceBonesMappedToExtras { get; set; }
        public int Lods { get; set; }
        public int Models { get; set; }
        public int Meshes { get; set; }
        public long Vertices { get; set; }
        public int InputInfluences { get; set; }
        public int OutputInfluences { get; set; }
        public int CollapsedInfluences { get; set; }
        public int DroppedInfluences { get; set; }
        public int Gta75CollapsedInfluences { get; set; }
        public int CollapsedReduction { get; set; }
        public double CollapsedReductionPercent { get; set; }
        public int MaxLocalPalette { get; set; }
        public float MaxWeightRoundTripError { get; set; }
        public int SerializedBytes { get; set; }
        public bool Success { get; set; }
    }
}
