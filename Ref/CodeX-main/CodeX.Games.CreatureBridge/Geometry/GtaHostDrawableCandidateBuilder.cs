using CodeX.Core.Engine;
using CodeX.Core.Numerics;
using CodeX.Games.CreatureBridge.IR;
using CodeX.Games.CreatureBridge.Skeleton;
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
    /// Builds the first serializable GTA V drawable from the assembled RDR2 MetaPed.
    ///
    /// Strategy:
    /// - Keep GTA deer skeleton and temporary GTA deer shader group.
    /// - Convert every assembled RDR2 mesh to RSC7 GTAV1.
    /// - Transfer/remap skin weights to GTA deer bones.
    /// - Map RDR ped_standard / ped_standard_fur to the closest shader already used by
    ///   the GTA deer host. This is deliberately a temporary visual bridge; RDR textures
    ///   and material/fur translation are a later milestone.
    /// - Save as standalone YDR because CodeX's top-level GTA YFT Save() is incomplete.
    ///
    /// The GTA host YFT itself is never modified.
    /// </summary>
    public sealed class GtaHostDrawableCandidateBuilder
    {
        public GtaHostDrawableCandidateReport BuildAndSave(
            Piece sourcePiece,
            SkeletonIR sourceSkeleton,
            SkeletonIR targetSkeleton,
            SkeletonCompatibilityReport compatibility,
            YftFile gtaHostYft,
            string outputPath,
            Action<string> log = null)
        {
            if (sourcePiece == null) throw new ArgumentNullException(nameof(sourcePiece));
            if (sourceSkeleton == null) throw new ArgumentNullException(nameof(sourceSkeleton));
            if (targetSkeleton == null) throw new ArgumentNullException(nameof(targetSkeleton));
            if (compatibility == null) throw new ArgumentNullException(nameof(compatibility));
            if (gtaHostYft?.Fragment?.Drawable.Item == null)
                throw new InvalidOperationException("GTA host YFT does not expose a root drawable.");

            var host = gtaHostYft.Fragment.Drawable.Item;
            if (host.SkeletonRef.Item == null)
                throw new InvalidOperationException("GTA host drawable does not expose a skeleton.");
            if (host.ShaderGroup.Item?.Shaders.Items == null ||
                host.ShaderGroup.Item.Shaders.Items.Length == 0)
                throw new InvalidOperationException("GTA host drawable does not expose a shader group.");

            var report = new GtaHostDrawableCandidateReport
            {
                OutputPath = Path.GetFullPath(outputPath),
                HostSkeletonBones = host.SkeletonRef.Item.Bones?.Length ?? 0,
                HostShaderCount = host.ShaderGroup.Item.Shaders.Items.Length,
            };

            var shaderResolver = new HostShaderResolver(host);
            foreach (var shader in shaderResolver.Describe())
                log?.Invoke("[HOST-YDR] " + shader);

            var plan = new WeightRemapper().BuildPlan(
                compatibility,
                minimumConfidence: 70,
                allowAncestorFallback: true);

            if (plan.UnresolvedBones.Count != 0)
                log?.Invoke(
                    $"[HOST-YDR] Weight plan contains {plan.UnresolvedBones.Count:N0} source bone(s) " +
                    "without a destination; only actually-used unresolved influences would block a mesh.");

            var extractor = new Rdr2SkinWeightExtractor();
            var applier = new SkinWeightApplier();
            var converter = new Rdr2ToGtaGeometryConverter();
            var gtaWriter = new Gta5SkinWeightWriter();

            var candidate = CreateCandidateShell(host);
            var sourceLods = sourcePiece.Lods;
            if (sourceLods == null)
                throw new InvalidOperationException("Assembled RDR2 Piece has no LODs.");

            var targetLods = new Rsc7DrawableLod[4];

            for (var lodIndex = 0; lodIndex < Math.Min(4, sourceLods.Length); lodIndex++)
            {
                var sourceLod = sourceLods[lodIndex];
                if (sourceLod?.Models == null || sourceLod.Models.Length == 0)
                    continue;

                var targetModels = new List<Rsc7DrawableModel>();

                for (var modelIndex = 0; modelIndex < sourceLod.Models.Length; modelIndex++)
                {
                    if (sourceLod.Models[modelIndex] is not Rsc8DrawableModel sourceModel)
                        continue;

                    var sourceGeometries = sourceModel.Geometries.Items;
                    if (sourceGeometries == null || sourceGeometries.Length == 0)
                        continue;

                    var targetGeometries = new List<Rsc7DrawableGeometry>();

                    for (var geometryIndex = 0; geometryIndex < sourceGeometries.Length; geometryIndex++)
                    {
                        var sourceGeometry = sourceGeometries[geometryIndex];
                        if (sourceGeometry == null) continue;

                        var sourceWeights = extractor.Extract(
                            sourceModel,
                            sourceGeometry,
                            sourceSkeleton);

                        var remap = applier.Apply(sourceWeights, plan);
                        if (remap.Errors.Count != 0 ||
                            remap.UnresolvedInfluences != 0 ||
                            remap.UnresolvedWeight > 0.000001f)
                        {
                            throw new InvalidOperationException(
                                $"LOD{lodIndex} M{modelIndex} G{geometryIndex} skin remap is not clean: " +
                                $"errors={remap.Errors.Count}, unresolved={remap.UnresolvedInfluences}, " +
                                $"weight={remap.UnresolvedWeight:0.000000}.");
                        }

                        var targetGeometry = converter.Convert(sourceGeometry);
                        var write = gtaWriter.Write(
                            targetGeometry,
                            remap.Vertices,
                            targetSkeleton.Bones.Count);

                        var sourceShaderName =
                            sourceGeometry.ShaderRef?.NameHash.ToString() ?? string.Empty;
                        var hostShaderId = shaderResolver.Resolve(sourceShaderName);
                        var hostShader = host.ShaderGroup.Item.Shaders.Items[hostShaderId];

                        targetGeometry.ShaderID = (ushort)hostShaderId;
                        targetGeometry.ShaderRef = hostShader;

                        targetGeometries.Add(targetGeometry);
                        report.Meshes++;
                        report.Vertices += targetGeometry.VertexCount;
                        report.Indices += targetGeometry.Indices?.Length ?? 0;
                        report.GtaPaletteEntries += write.PaletteBoneCount;

                        if (sourceShaderName.IndexOf(
                            "fur",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                            report.FurMeshes++;

                        log?.Invoke(
                            $"[HOST-YDR] LOD{lodIndex} M{modelIndex} G{geometryIndex}: " +
                            $"verts={targetGeometry.VertexCount:N0}, gtaPalette={write.PaletteBoneCount}, " +
                            $"RDRshader={sourceShaderName}, GTAshader[{hostShaderId}]={hostShader.Name}");
                    }

                    if (targetGeometries.Count == 0)
                        continue;

                    var geometries = targetGeometries.ToArray();
                    var bounds = BuildBoundsData(geometries);
                    var shaderMapping = geometries.Select(x => x.ShaderID).ToArray();

                    var targetModel = new Rsc7DrawableModel
                    {
                        Geometries = new Rsc7PtrArr<Rsc7DrawableGeometry>(geometries),
                        BoundsData = new Rsc7RawArr<BoundingBox4>(bounds),
                        ShaderMapping = new Rsc7RawArr<ushort>(shaderMapping),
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
                    var lod = new Rsc7DrawableLod(targetModels.ToArray());
                    targetLods[lodIndex] = lod;
                    report.Lods++;
                }
            }

            candidate.LodHigh = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[0]);
            candidate.LodMed = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[1]);
            candidate.LodLow = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[2]);
            candidate.LodVlow = new Rsc7Ptr<Rsc7DrawableLod>(targetLods[3]);
            candidate.Lods = targetLods;

            if (host.LodDefault.Item != null)
                candidate.LodDefault = new Rsc7Ptr<Rsc7DrawableLod>(
                    targetLods.FirstOrDefault(x => x != null));

            candidate.UpdateAllModels();

            var ydr = new YdrFile { Drawable = candidate };
            var bytes = ydr.Save();
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("CodeX YDR writer returned no data.");

            var directory = Path.GetDirectoryName(report.OutputPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllBytes(report.OutputPath, bytes);
            report.SerializedBytes = bytes.Length;
            report.Success =
                report.Meshes > 0 &&
                report.Vertices > 1000 &&
                report.SerializedBytes > 0;

            log?.Invoke(
                $"[HOST-YDR] Summary: lods={report.Lods:N0}, models={report.Models:N0}, " +
                $"meshes={report.Meshes:N0}, vertices={report.Vertices:N0}, " +
                $"indices={report.Indices:N0}, furMeshes={report.FurMeshes:N0}, " +
                $"hostSkeleton={report.HostSkeletonBones:N0}, hostShaders={report.HostShaderCount:N0}, " +
                $"bytes={report.SerializedBytes:N0}, success={(report.Success ? "YES" : "NO")}");
            log?.Invoke($"[HOST-YDR] Saved candidate: {report.OutputPath}");
            log?.Invoke(
                "[HOST-YDR] NOTE: this candidate intentionally uses GTA deer shaders/textures. " +
                "It validates RSC7 serialization and GTA-host binding; final RDR materials/fur come later.");

            return report;
        }

        private static Rsc7Drawable CreateCandidateShell(Rsc7FragDrawable host)
        {
            return new Rsc7Drawable
            {
                NameRef = new Rsc7Str(
                    string.IsNullOrWhiteSpace(host.NameRef.Value)
                        ? "ctb_rdr2_deer_candidate"
                        : host.NameRef.Value + "_ctb_rdr2"),
                Name = string.IsNullOrWhiteSpace(host.Name)
                    ? "ctb_rdr2_deer_candidate"
                    : host.Name + "_ctb_rdr2",
                ShaderGroup = host.ShaderGroup,
                SkeletonRef = host.SkeletonRef,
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
            for (var i = 0; i < geometries.Length; i++)
                result[i + 1] = geometries[i].AABB;
            return result;
        }

        private sealed class HostShaderResolver
        {
            private readonly Rsc7ShaderFX[] shaders;
            private readonly Dictionary<int, int> useCounts = new();

            public HostShaderResolver(Rsc7FragDrawable host)
            {
                shaders = host.ShaderGroup.Item.Shaders.Items;

                foreach (var lod in host.Lods ?? Array.Empty<PieceLod>())
                {
                    if (lod?.Models == null) continue;
                    foreach (var model in lod.Models)
                    {
                        if (model?.Meshes == null) continue;
                        foreach (var mesh in model.Meshes)
                        {
                            if (mesh is not Rsc7DrawableGeometry geometry) continue;
                            var id = geometry.ShaderID;
                            useCounts[id] = useCounts.TryGetValue(id, out var count)
                                ? count + 1
                                : 1;
                        }
                    }
                }
            }

            public IEnumerable<string> Describe()
            {
                yield return $"GTA host shader group contains {shaders.Length:N0} shader(s).";
                for (var i = 0; i < shaders.Length; i++)
                {
                    var shader = shaders[i];
                    yield return
                        $"shader[{i}] name={shader?.Name.ToString() ?? "(null)"} " +
                        $"file={shader?.FileName.ToString() ?? "(null)"} " +
                        $"hostUses={(useCounts.TryGetValue(i, out var count) ? count : 0)}";
                }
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
                        Uses = useCounts.TryGetValue(i, out var count) ? count : 0,
                    })
                    .Select(x => new
                    {
                        x.Index,
                        x.Name,
                        x.Uses,
                        IsFur = x.Name.IndexOf(
                            "fur",
                            StringComparison.OrdinalIgnoreCase) >= 0,
                        IsPed = x.Name.IndexOf(
                            "ped",
                            StringComparison.OrdinalIgnoreCase) >= 0,
                    })
                    .OrderByDescending(x => x.IsFur == wantsFur)
                    .ThenByDescending(x => x.IsPed)
                    .ThenByDescending(x => x.Uses)
                    .ThenBy(x => x.Index)
                    .ToArray();

                if (ranked.Length == 0)
                    throw new InvalidOperationException("GTA host contains no usable shaders.");

                return ranked[0].Index;
            }
        }
    }

    public sealed class GtaHostDrawableCandidateReport
    {
        public string OutputPath { get; set; }
        public int Lods { get; set; }
        public int Models { get; set; }
        public int Meshes { get; set; }
        public long Vertices { get; set; }
        public long Indices { get; set; }
        public int FurMeshes { get; set; }
        public int GtaPaletteEntries { get; set; }
        public int HostSkeletonBones { get; set; }
        public int HostShaderCount { get; set; }
        public int SerializedBytes { get; set; }
        public bool Success { get; set; }
    }
}
